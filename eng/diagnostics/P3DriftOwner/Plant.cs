using System.Reflection;
using System.Text;
using System.Text.Json;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Plant;
using NuclearReactorSimulator.Simulation.Physics.Control.Integration;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.Integration;
using static R3Protocol.Evidence;

namespace P3DriftOwner;

/// <summary>The load rise of R4 trial 74 on candidate C4, with the flows and energies of the suction node accumulated at every step.</summary>
internal sealed class Plant
{
    private const int StepsPerSecond = 100;
    private const string Suction = "suction";
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(10);
    private readonly ReferenceConsistentTabulatedInverseResolver resolver = new();
    private readonly IntegratedAutomaticOperationRuntimeEngine engine;
    private readonly double[] totals = new double[Names.Length];
    private double largestMismatch, largestSeparation;
    private long limited, held;
    private string? failure;

    /// <summary>Integrals since the load command: kilograms, then joules.</summary>
    public static readonly string[] Names = ["RecirculationKg", "PumpKg", "ReturnKg", "SteamKg", "RecirculationJ", "SuctionOutflowJ", "NuclearJ", "PumpWorkJ", "CondenserJ", "ShaftJ", "ConditioningJ"];

    /// <summary>The offset is added to the suction mass of the finished starting state, at unchanged specific energy.</summary>
    public Plant(double offsetKilograms)
    {
        IntegratedAutomaticOperationRuntimeEngine made = (IntegratedAutomaticOperationRuntimeEngine)DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(Step);
        IntegratedAutomaticOperationSolver solver = (IntegratedAutomaticOperationSolver)typeof(IntegratedAutomaticOperationRuntimeEngine).GetField("_solver", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(made)!;
        engine = new(solver, offsetKilograms == 0 ? made.CurrentState : Offset(made.CurrentState, offsetKilograms), made.PersistentInputs, made.LatestCanonicalSnapshot, made.FixedDeltaTime, made.LogicalStep,
            new ControlRoomRuntimeCommandPolicy(ControlRoomRuntimeCommandPolicy.Default.TurbineSpeedSetpointIncrementRpm, 1_000_000d));
    }

    private IntegratedAutomaticOperationState Offset(IntegratedAutomaticOperationState s, double kilograms)
    {
        PlantState p = s.PlantState.PlantState;
        FluidNodeState old = p.GetFluidNode(Suction);
        double mass = old.Mass.Kilograms + kilograms, specific = old.SpecificInternalEnergy.JoulesPerKilogram;
        Require(resolver.TryResolve(old.Volume.CubicMetres / mass, specific, out var resolved), "Offset state unresolved");
        FluidNodeState changed = new(old.Definition, new FluidNodeInventory(Mass.FromKilograms(mass), Energy.FromJoules(mass * specific)), resolved.ToFluidThermodynamicState());
        PlantState next = new(p.Definition, p.FluidNodes.Select(n => n.Id == Suction ? changed : n), p.Valves, p.Pumps, p.ThermalBodies, p.HeatSources);
        FullPlantState full = new(s.PlantState.Definition, next, s.PlantState.TurbineState, s.PlantState.ElectricalState);
        return new(s.PlantDefinition, s.InstrumentationDefinition, full, s.InstrumentationState, s.MeasuredSignals, s.ReactorPrimaryControlState, s.TurbineSecondaryControlState, s.ProtectionState, s.AlarmState);
    }

    /// <summary>Same commands, order and stops as trial 74. A short run without the load command is used only to test this recorder.</summary>
    public void Record(TextWriter writer, int seconds, bool loadRise = true)
    {
        void Write(object row) => writer.Write(JsonSerializer.Serialize(row) + "\n");
        engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
        bool commanded = !loadRise;
        if (loadRise)
        {
            ControlRoomSnapshot view = engine.CreatePresentationSnapshot(ControlRoomRunState.Paused);
            var generator = view.Electrical.Generators.Single();
            double target = view.ReactorCore.ReactorThermalPower.NumericValue!.Value / generator.RequestedElectricalPower.NumericValue!.Value * 6;
            engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(target * 1_000_000d));
            for (int step = 0; step <= 60 * StepsPerSecond && failure is null && !commanded; step++)
            {
                if (Ready(target))
                {
                    Write(new { Kind = "load-command", LogicalStep = engine.LogicalStep + 1 });
                    engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadRaise, generator.GeneratorId, ControlRoomCommandTargetKind.Generator));
                    commanded = true;
                }
                else
                {
                    Advance(false);
                }
            }
        }

        if (commanded)
        {
            Write(Minute(0));
            for (int step = 1; step <= seconds * StepsPerSecond && Advance(true); step++)
            {
                if (step % (60 * StepsPerSecond) == 0 || step == seconds * StepsPerSecond)
                {
                    Write(Minute(step / StepsPerSecond));
                }
            }
        }

        Write(new { Kind = "end", Completed = commanded && failure is null && held == (long)seconds * StepsPerSecond, Failure = failure ?? "", Steps = held, engine.LogicalStep, LargestMismatchKgS = largestMismatch, LargestSeparationResidualKgS = largestSeparation, InventoryLimitedSteps = limited });
    }

    private bool Ready(double target)
    {
        FullPlantSnapshot plant = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant;
        var generator = plant.IntegratedCycle.Generators.Single();
        return generator.BreakerFinallyClosed && plant.IntegratedCycle.PrimaryCircuit.HydraulicNumerics.Converged && plant.ReactorThermalPower.Megawatts >= target - 0.25 && Math.Abs(generator.FinalElectricalFrequency.Hertz - 50) <= 0.1;
    }

    private bool Advance(bool count)
    {
        FluidNodeState before = engine.CurrentState.PlantState.PlantState.GetFluidNode(Suction);
        try
        {
            engine.Step(ControlRoomRunState.Running);
        }
        catch (Exception exception)
        {
            failure = $"{exception.GetType().Name}: {exception.Message}";
            return false;
        }

        var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
        IntegratedSecondaryCycleSnapshot cycle = control.FullPlant.IntegratedCycle;
        var numerics = cycle.PrimaryCircuit.HydraulicNumerics;
        failure = control.Protection.ReactorScramActive || control.Protection.TurbineTripActive || control.Protection.GeneratorTripActive ? "protection trip"
            : !cycle.Generators.Single().BreakerFinallyClosed ? "generator breaker open"
            : !numerics.Converged ? "hydraulics not converged"
            : numerics.FourNodeBranchContinuity is { RollbackRequired: true } ? "hydraulic rollback" : null;
        if (count)
        {
            held++;
            var drum = cycle.PrimaryCircuit.SteamDrums.Drums.Single();
            var loop = cycle.PrimaryCircuit.MainCirculation.Loops.Single();
            double pump = loop.TotalPumpMassFlowRate.KilogramsPerSecond, back = drum.RecirculatedLiquidMassFlowRate.KilogramsPerSecond;
            double carried = before.SpecificInternalEnergy.JoulesPerKilogram + (drum.EnergyTransportMode == FluidEnergyTransportMode.SpecificEnthalpy ? before.Pressure.Pascals / before.Density.KilogramsPerCubicMetre : 0);
            SecondaryCycleHeatBalanceAudit heat = cycle.HeatBalance;
            double[] rates = [back, pump, loop.TotalReturnMassFlowRate.KilogramsPerSecond, drum.SeparatedSteamMassFlowRate.KilogramsPerSecond, drum.LiquidEnergyRate.Watts, pump * carried, heat.NuclearHeatInputPower.Watts, heat.PumpHydraulicPowerExchange.Watts, heat.CondenserHeatRejectionPower.Watts, heat.TurbineShaftPower.Watts, heat.FeedwaterConditioningPower.Watts];
            for (int i = 0; i < rates.Length; i++)
            {
                totals[i] += rates[i] / StepsPerSecond;
            }

            largestMismatch = Math.Max(largestMismatch, Math.Abs(back - pump));
            largestSeparation = Math.Max(largestSeparation, Math.Abs(drum.SeparationMassResidualKilogramsPerSecond));
            limited += drum.LiquidRecirculationInventoryLimited ? 1 : 0;
        }

        return failure is null;
    }

    private object Minute(int elapsed)
    {
        FullPlantSnapshot full = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant;
        var loop = full.IntegratedCycle.PrimaryCircuit.MainCirculation.Loops.Single();
        var branch = loop.Branches.Single();
        return new
        {
            Kind = "minute",
            Elapsed = elapsed,
            engine.LogicalStep,
            Nodes = full.CandidatePlant.FluidNodes.Select(n => new { n.Id, VolumeM3 = n.Volume.CubicMetres, MassKg = n.Mass.Kilograms, EnergyJ = n.InternalEnergy.Joules, PressurePa = n.Pressure.Pascals, TemperatureC = n.Temperature.DegreesCelsius }).ToArray(),
            Flows = new { MCP = loop.TotalPumpMassFlowRate.KilogramsPerSecond, CHANNEL = branch.ChannelMassFlowRate.KilogramsPerSecond, RETURN = branch.ReturnMassFlowRate.KilogramsPerSecond },
            Totals = totals.ToArray(),
        };
    }
}
