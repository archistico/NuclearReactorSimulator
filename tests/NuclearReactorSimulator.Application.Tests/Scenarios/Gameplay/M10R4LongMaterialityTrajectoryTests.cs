using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Control.Integration;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Plant;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// R4 trajectories: ten minutes at 5 MWe and the 5 to 6 MWe load rise followed by one hour. Exact-v9 rises with one command, as in
/// P1B and Materiality Diagnostic 1; the candidate with ten commands of 0.1 MWe. The test only runs the plant and records it; the R4 console compares the records with IAPWS-IF97.
/// </summary>
public sealed class M10R4LongMaterialityTrajectoryTests
{
    private const string OutputVariable = "NRS_R4_OUTPUT";
    private const string ContractVariable = "NRS_R4_CONTRACT_SHA256";
    private const string CandidateContract = "eng/r4-materiality-recheck110-contract.json";
    private const int StepsPerSecond = 100;
    private const int SampleSeconds = 60;
    private const int BackgroundSeconds = 600;
    private const int PreparationTimeoutSeconds = 60;
    private const int HoldSeconds = 3_600;
    private const double TargetMegawatts = 6d;
    private const int FineCommands = 10;
    private const int FineCommandSeconds = 60;
    private const double ReadinessToleranceMegawatts = 0.25d;
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);
    private static readonly JsonSerializerOptions Options = new() { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };

    [Fact(Explicit = true)]
    public void ExactV9_Background() => RecordBackground("exact-v9", ExactV9());

    [Fact(Explicit = true)]
    public void ExactV9_LoadRise() => RecordLoadRise("exact-v9", ExactV9());

    [Fact(Explicit = true)]
    public void Candidate_Background() => RecordBackground("candidate", Candidate());

    [Fact(Explicit = true)]
    public void Candidate_LoadRise() => RecordFineLoadRise("candidate", Candidate());

    private static IntegratedAutomaticOperationRuntimeEngine ExactV9() =>
        Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory().CreateRuntimeEngine());

    /// <summary>The candidate starts only with the digest of the contract that fixes its acceptance.</summary>
    private static IntegratedAutomaticOperationRuntimeEngine Candidate()
    {
        var path = Path.Combine(R3HFeasibilityHarness.Root, CandidateContract);
        Assert.True(File.Exists(path), "The R4 candidate has no contract yet.");
        Assert.Equal(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), Environment.GetEnvironmentVariable(ContractVariable));
        return Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep));
    }

    private static void RecordBackground(string subject, IntegratedAutomaticOperationRuntimeEngine engine)
    {
        Assert.Equal(RuntimeStep, engine.FixedDeltaTime);
        using var record = new Recorder(subject + "-background.jsonl", engine);
        engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
        engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldCurrentOperatingPoint());
        record.Hold(BackgroundSeconds);
    }

    private static void RecordLoadRise(string subject, IntegratedAutomaticOperationRuntimeEngine initial)
    {
        Assert.Equal(RuntimeStep, initial.FixedDeltaTime);
        var engine = WithOneMegawattLoadCommand(initial);
        engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
        var presentation = engine.CreatePresentationSnapshot(ControlRoomRunState.Paused);
        var generator = Assert.Single(presentation.Electrical.Generators);
        var targetThermal = presentation.ReactorCore.ReactorThermalPower.NumericValue!.Value / generator.RequestedElectricalPower.NumericValue!.Value * TargetMegawatts;
        engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(targetThermal * 1_000_000d));

        using var record = new Recorder(subject + "-load.jsonl", engine);
        for (var step = 0; step < PreparationTimeoutSeconds * StepsPerSecond; step++)
        {
            if (Ready(engine, targetThermal))
            {
                record.Write(new { Kind = "load-command", LogicalStep = engine.LogicalStep + 1, TargetThermalMw = targetThermal });
                engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadRaise, generator.GeneratorId, ControlRoomCommandTargetKind.Generator));
                record.Hold(HoldSeconds);
                return;
            }

            if (!record.Step())
            {
                return;
            }

            if ((step + 1) % StepsPerSecond == 0)
            {
                record.Preparation((step + 1) / StepsPerSecond);
            }
        }

        record.Stop("thermal preparation timed out");
    }

    /// <summary>The candidate's own 0.1 MWe command, one a minute after the reactor has reached each thermal target; the hour starts with the last.</summary>
    private static void RecordFineLoadRise(string subject, IntegratedAutomaticOperationRuntimeEngine engine)
    {
        Assert.Equal(RuntimeStep, engine.FixedDeltaTime);
        engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
        var presentation = engine.CreatePresentationSnapshot(ControlRoomRunState.Paused);
        var generator = Assert.Single(presentation.Electrical.Generators);
        var initialMegawatts = generator.RequestedElectricalPower.NumericValue!.Value;
        var thermalPerMegawatt = presentation.ReactorCore.ReactorThermalPower.NumericValue!.Value / initialMegawatts;
        using var record = new Recorder(subject + "-load.jsonl", engine);
        var elapsed = 0;

        bool OneSecond()
        {
            for (var step = 0; step < StepsPerSecond; step++)
            {
                if (!record.Step())
                {
                    return false;
                }
            }

            record.Ramp(++elapsed);
            return true;
        }

        for (var command = 1; command <= FineCommands; command++)
        {
            var targetThermal = thermalPerMegawatt * (initialMegawatts + ((TargetMegawatts - initialMegawatts) * command / FineCommands));
            engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(targetThermal * 1_000_000d));
            for (var waited = 0; !Ready(engine, targetThermal); waited++)
            {
                if (waited == PreparationTimeoutSeconds)
                {
                    record.Stop("thermal preparation timed out");
                    return;
                }

                if (!OneSecond())
                {
                    return;
                }
            }

            var last = command == FineCommands;
            record.Write(new { Kind = last ? "load-command" : "load-step", LogicalStep = engine.LogicalStep + 1, TargetThermalMw = targetThermal });
            engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadRaise, generator.GeneratorId, ControlRoomCommandTargetKind.Generator));
            for (var second = 0; second < FineCommandSeconds && !last; second++)
            {
                if (!OneSecond())
                {
                    return;
                }
            }
        }

        record.Hold(HoldSeconds);
    }

    private static bool Ready(IntegratedAutomaticOperationRuntimeEngine engine, double targetThermal)
    {
        var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
        var generator = Assert.Single(control.FullPlant.IntegratedCycle.Generators);
        return !Tripped(control.Protection) && generator.BreakerFinallyClosed && control.FullPlant.IntegratedCycle.PrimaryCircuit.HydraulicNumerics.Converged
            && control.FullPlant.ReactorThermalPower.Megawatts >= targetThermal - ReadinessToleranceMegawatts
            && Math.Abs(generator.FinalElectricalFrequency.Hertz - 50d) <= 0.1d;
    }

    private static bool Tripped(NuclearReactorSimulator.Simulation.Physics.Control.Protection.ProtectionSystemSnapshot protection) =>
        protection.ReactorScramActive || protection.TurbineTripActive || protection.GeneratorTripActive;

    /// <summary>P1B raises the load by one megawatt, while the desktop command raises it by five.</summary>
    private static IntegratedAutomaticOperationRuntimeEngine WithOneMegawattLoadCommand(IntegratedAutomaticOperationRuntimeEngine engine)
    {
        var solver = Assert.IsType<IntegratedAutomaticOperationSolver>(
            typeof(IntegratedAutomaticOperationRuntimeEngine).GetField("_solver", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(engine));
        return new(solver, engine.CurrentState, engine.PersistentInputs, engine.LatestCanonicalSnapshot, engine.FixedDeltaTime, engine.LogicalStep,
            new ControlRoomRuntimeCommandPolicy(ControlRoomRuntimeCommandPolicy.Default.TurbineSpeedSetpointIncrementRpm, 1_000_000d));
    }

    /// <summary>Audits every step, stops at the first failure and always leaves the evidence collected so far.</summary>
    private sealed class Recorder : IDisposable
    {
        private static readonly string[] Extremes = ["TransferMismatchKgS", "StageOwnershipW", "MassClosureKg", "EnergyClosureJ", "BalanceMassKgS", "BalancePowerW"];
        private readonly IntegratedAutomaticOperationRuntimeEngine engine;
        private readonly DesktopHydraulicProductionTelemetryProbe telemetry = new();
        private readonly StreamWriter writer;
        private readonly double[] maxima = new double[Extremes.Length];
        private double minimumMoistureDrain = double.PositiveInfinity;
        private double maximumPhaseRadians;
        private double minimumFrequency = double.PositiveInfinity;
        private double maximumFrequency = double.NegativeInfinity;
        private long steps;
        private string? failure;
        private bool completed;

        public Recorder(string file, IntegratedAutomaticOperationRuntimeEngine engine)
        {
            this.engine = engine;
            var output = Environment.GetEnvironmentVariable(OutputVariable);
            Assert.False(string.IsNullOrEmpty(output), $"Set {OutputVariable} only from the R4 console.");
            Directory.CreateDirectory(output!);
            writer = new StreamWriter(new FileStream(Path.Combine(output!, file), FileMode.CreateNew), new UTF8Encoding(false)) { NewLine = "\n" };
        }

        public void Write(object row) => writer.WriteLine(JsonSerializer.Serialize(row, Options));

        public void Stop(string reason) => failure ??= reason;

        /// <summary>The preparation is recorded apart: the judge reads only the observation that follows the load command.</summary>
        public void Preparation(int elapsed)
        {
            Second(elapsed, "preparation");
            Minute(elapsed, "preparation-nodes");
        }

        /// <summary>Between the first and the last of several load commands.</summary>
        public void Ramp(int elapsed)
        {
            Second(elapsed, "ramp");
            if (elapsed % SampleSeconds == 0)
            {
                Minute(elapsed, "ramp-nodes");
            }
        }

        public void Hold(int seconds)
        {
            Second(0);
            Minute(0);
            for (var step = 1; step <= seconds * StepsPerSecond; step++)
            {
                if (!Step())
                {
                    return;
                }

                if (step % StepsPerSecond == 0)
                {
                    Second(step / StepsPerSecond);
                }

                if (step % (SampleSeconds * StepsPerSecond) == 0)
                {
                    Minute(step / StepsPerSecond);
                }
            }

            completed = true;
        }

        public bool Step()
        {
            try
            {
                engine.Step(ControlRoomRunState.Running);
            }
            catch (Exception exception)
            {
                Stop($"{exception.GetType().Name}: {exception.Message}");
                return false;
            }

            steps++;
            telemetry.Observe(engine);
            var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var plant = control.FullPlant;
            var numerics = plant.IntegratedCycle.PrimaryCircuit.HydraulicNumerics;
            var stage = Assert.Single(plant.IntegratedCycle.TurbineExpansion.StageGroups);
            double[] values =
            [
                stage.TotalTransferredMassFlowRate.KilogramsPerSecond - stage.CommandedMassFlowRate.KilogramsPerSecond, stage.TurbineEnergyOwnershipResidual.Watts,
                plant.HeatBalance.MassClosureResidualKilograms, plant.HeatBalance.FullEnergyPathClosureResidualJoules,
                plant.IntegratedCycle.ThermofluidAudit.BalanceMassRateResidualKilogramsPerSecond, plant.IntegratedCycle.ThermofluidAudit.BalancePowerResidualWatts,
            ];
            for (var i = 0; i < values.Length; i++)
            {
                maxima[i] = double.IsNaN(values[i]) || double.IsNaN(maxima[i]) ? double.NaN : Math.Max(maxima[i], Math.Abs(values[i]));
            }

            minimumMoistureDrain = Math.Min(minimumMoistureDrain, stage.MoistureDrainMassFlowRate.KilogramsPerSecond);
            var generator = Assert.Single(plant.IntegratedCycle.Generators);
            var frequency = generator.FinalElectricalFrequency.Hertz;
            maximumPhaseRadians = Math.Max(maximumPhaseRadians, Math.Abs(PhaseLead(generator.FinalElectricalPhaseAngle.Radians, plant.IntegratedCycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians)));
            minimumFrequency = Math.Min(minimumFrequency, frequency);
            maximumFrequency = Math.Max(maximumFrequency, frequency);
            if (Tripped(control.Protection))
            {
                Stop("protection trip");
            }
            else if (!generator.BreakerFinallyClosed)
            {
                Stop("generator breaker open");
            }
            else if (!numerics.Converged || !double.IsFinite(numerics.MaximumRelativePressureResidual) || !double.IsFinite(numerics.MaximumAbsoluteFlowResidualKilogramsPerSecond))
            {
                Stop("hydraulics not converged");
            }
            else if (numerics.FourNodeBranchContinuity is { RollbackRequired: true })
            {
                Stop("hydraulic rollback");
            }

            return failure is null;
        }

        /// <summary>The 25 slow observables of P1B, in its order, and the published frequency.</summary>
        private void Second(int elapsed, string kind = "second")
        {
            var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var cycle = control.FullPlant.IntegratedCycle;
            var primary = cycle.PrimaryCircuit;
            var reactor = control.ReactorPrimary;
            var stage = Assert.Single(cycle.TurbineExpansion.StageGroups);
            var rotor = Assert.Single(cycle.TurbineExpansion.Rotors);
            var generator = Assert.Single(cycle.Generators);
            var drum = Assert.Single(primary.SteamDrums.Drums);
            var secondary = control.TurbineSecondary.ControlAndActuator.Controllers;
            var requested = generator.RequestedElectricalPower.Megawatts / cycle.Definition.GeneratorGridSystem.GetGenerator(generator.GeneratorId).Efficiency.Fraction;
            Write(new
            {
                Kind = kind,
                Elapsed = elapsed,
                engine.LogicalStep,
                FrequencyHz = generator.FinalElectricalFrequency.Hertz,
                PumpKgS = primary.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond,
                Observables = new[]
                {
                    reactor.TotalReactivityUsed.DeltaKOverK, reactor.PointKinetics.NeutronPopulation.Relative, reactor.FissionPower.TotalFissionThermalPower.Megawatts,
                    control.FullPlant.ReactorThermalPower.Megawatts, control.FullPlant.CandidatePlant.ThermalBodies.Sum(static b => b.StoredThermalEnergy.Joules),
                    primary.TotalPlantMass.Kilograms, primary.TotalStoredEnergy.Joules, drum.InventoryMass.Kilograms, drum.InventoryInternalEnergy.Joules, drum.LiquidLevelFraction.Fraction,
                    primary.MainCirculation.TotalChannelMassFlowRate.KilogramsPerSecond, primary.MainCirculation.TotalReturnMassFlowRate.KilogramsPerSecond,
                    stage.InletPressure.Megapascals, stage.EffectiveMassFlowRate.KilogramsPerSecond,
                    Assert.Single(cycle.TurbineExpansion.MainSteamNetwork.AdmissionTrains).ControlValve.EffectivePosition.Percent, rotor.ShaftPower.Megawatts, rotor.FinalKineticEnergy.Joules,
                    reactor.ControlAndActuator.Controllers.GetDiagnostic("flow-control").IntegralTerm, secondary.GetDiagnostic("speed-control").IntegralTerm,
                    secondary.GetDiagnostic("level-control").IntegralTerm, secondary.GetDiagnostic("hotwell-control").IntegralTerm,
                    generator.ElectricalOutputPower.Megawatts, generator.FinalElectricalFrequency.Hertz - cycle.GeneratorGrid.Grid.Frequency.Hertz,
                    PhaseLead(generator.FinalElectricalPhaseAngle.Radians, cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians),
                    rotor.ShaftPower.Megawatts - rotor.PassiveMechanicalLossPower.Megawatts - requested,
                },
            });
        }

        /// <summary>After a stop the engine still holds the last accepted step; the closing line must follow in any case.</summary>
        private void LastAcceptedState()
        {
            try
            {
                Second(-1, "stop");
                Minute(-1, "stop-nodes");
            }
            catch (Exception exception)
            {
                Write(new { Kind = "stop-unavailable", exception.Message });
            }
        }

        private static double PhaseLead(double generator, double grid)
        {
            var difference = (generator - grid + Math.PI) % (2d * Math.PI);
            return (difference < 0d ? difference + (2d * Math.PI) : difference) - Math.PI;
        }

        private void Minute(int elapsed, string kind = "minute")
        {
            var cycle = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle;
            var plant = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.CandidatePlant;
            var loop = Assert.Single(cycle.PrimaryCircuit.MainCirculation.Loops);
            var branch = Assert.Single(loop.Branches);
            var feedwater = plant.Definition.GetPump("feedwater-pump");
            var feedwaterFlow = new PumpFlowSolver().Solve(feedwater, plant.GetPump("feedwater-pump"), plant.GetFluidNode("feedwater-inventory"), plant.GetFluidNode("drum")).MassFlowRate.KilogramsPerSecond;
            Write(new
            {
                Kind = kind,
                Elapsed = elapsed,
                engine.LogicalStep,
                Nodes = plant.FluidNodes.Select(static n => new
                {
                    n.Id, VolumeM3 = n.Volume.CubicMetres, MassKg = n.Mass.Kilograms, EnergyJ = n.InternalEnergy.Joules, SpecificEnergy = n.SpecificInternalEnergy.JoulesPerKilogram,
                    PressurePa = n.Pressure.Pascals, TemperatureC = n.Temperature.DegreesCelsius, Phase = n.Phase.ToString(), Quality = n.VaporQuality?.Fraction,
                }),
                Paths = new[]
                {
                    Pump("MCP", "suction", "pressure", plant, plant.Definition.GetPump("pump"), loop.GetPump("pump").MassFlowRate.KilogramsPerSecond),
                    Pipe("CHANNEL", "pressure", "outlet", plant.Definition.GetPipe(branch.ChannelPipeId), branch.ChannelMassFlowRate.KilogramsPerSecond),
                    Pipe("RETURN", "outlet", "drum", plant.Definition.GetPipe(branch.ReturnPipeId), branch.ReturnMassFlowRate.KilogramsPerSecond),
                    Pump("FEEDWATER-PUMP", "feedwater-inventory", "drum", plant, feedwater, feedwaterFlow),
                },
            });
        }

        private static object Pipe(string id, string from, string to, PipeDefinition pipe, double flow) =>
            new { Id = id, From = from, To = to, Resistance = pipe.Resistance.PascalSecondsSquaredPerKilogramSquared, BoostPa = 0d, CheckValve = false, FlowKgS = flow };

        private static object Pump(string id, string from, string to, PlantSnapshot plant, PumpDefinition pump, double flow)
        {
            var state = plant.GetPump(pump.Id);
            var speed = state.IsRunning ? state.Speed.Fraction : 0d;
            return new
            {
                Id = id, From = from, To = to, Resistance = pump.Pipe.Resistance.PascalSecondsSquaredPerKilogramSquared + pump.InternalResistance.PascalSecondsSquaredPerKilogramSquared,
                BoostPa = pump.RatedPressureBoost.Pascals * speed * speed, CheckValve = pump.HasDischargeCheckValve, FlowKgS = flow,
            };
        }

        public void Dispose()
        {
            if (failure is not null)
            {
                LastAcceptedState();
            }

            var counters = telemetry.Snapshot();
            Write(new
            {
                Kind = "end",
                Completed = completed,
                Failure = failure,
                Steps = steps,
                engine.LogicalStep,
                Maxima = Extremes.Zip(maxima).ToDictionary(static p => p.First, static p => p.Second),
                MinimumMoistureDrainKgS = minimumMoistureDrain,
                MaximumPhaseRadians = maximumPhaseRadians,
                MinimumFrequencyHz = minimumFrequency,
                MaximumFrequencyHz = maximumFrequency,
                counters.RollbackSteps,
                counters.FallbackCommitViolations,
                counters.UnsafeCommitViolations,
                counters.UntargetedBranchDisagreementSteps,
            });
            writer.Dispose();
        }
    }
}
