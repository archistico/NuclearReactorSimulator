using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
using NuclearReactorSimulator.Simulation.Physics.Control.Integration;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Instrumentation;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// P4: the candidate from 5 to 6 MWe and back with its own 0.1 MWe load command. Part way through the hold at 6 MWe a second engine, with its own
/// solver, starts from the committed state and completes the same manoeuvre. The test only records; the P4 console judges the records.
/// </summary>
public sealed class M10P4LoadManoeuvreTests
{
    private const string OutputVariable = "NRS_P4_OUTPUT";
    private const string ContractVariable = "NRS_P4_CONTRACT_SHA256";
    private const string ContractPath = "eng/p4-load-manoeuvre121-contract.json";
    private const int StepsPerSecond = 100;
    private const int Commands = 10;
    private const int RampTimeoutSeconds = 600;
    private const double LoadStepMegawatts = 0.1d;
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);
    private static readonly JsonSerializerOptions Options = new() { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };

    /// <summary>Seconds of each part; the resumed engine starts that many seconds after the load has reached 6 MWe.</summary>
    private sealed record Plan(int Before, int Top, int ResumeAt, int After);

    [Fact(Explicit = true)]
    public void Candidate_FiveSixFive()
    {
        var path = Path.Combine(R3HFeasibilityHarness.Root, ContractPath);
        Assert.True(File.Exists(path), "P4 has no contract yet.");
        Assert.Equal(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), Environment.GetEnvironmentVariable(ContractVariable));
        Record(() => Typed(DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep)), WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain,
            new(Before: 600, Top: 5_400, ResumeAt: 1_800, After: 3_600));
    }

    /// <summary>Trial of the recorder itself on exact-v9, shortened: it says nothing about the candidate.</summary>
    [Fact(Explicit = true)]
    public void ExactV9_RecorderShakedown() =>
        Record(() => WithCommonRamp(Typed(new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory().CreateRuntimeEngine())), WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain,
            new(Before: 5, Top: 30, ResumeAt: 10, After: 15));

    private static IntegratedAutomaticOperationRuntimeEngine Typed(IControlRoomRuntimeEngine engine) => Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(engine);

    private static void Record(Func<IntegratedAutomaticOperationRuntimeEngine> create, WaterSteamThermodynamicClosureMode closure, Plan plan)
    {
        var output = Environment.GetEnvironmentVariable(OutputVariable);
        Assert.False(string.IsNullOrEmpty(output), $"Set {OutputVariable} only from the P4 console.");
        Directory.CreateDirectory(output!);
        var engine = create();
        Assert.Equal(RuntimeStep, engine.FixedDeltaTime);
        var presentation = engine.CreatePresentationSnapshot(ControlRoomRunState.Paused);
        var thermalPerMegawatt = presentation.ReactorCore.ReactorThermalPower.NumericValue!.Value / Assert.Single(presentation.Electrical.Generators).RequestedElectricalPower.NumericValue!.Value;
        Task? resumed = null;

        void Resume(int elapsed)
        {
            var copy = new IntegratedAutomaticOperationRuntimeEngine(NewSolver(engine.CurrentState, closure), engine.CurrentState, engine.PersistentInputs, engine.LatestCanonicalSnapshot,
                engine.FixedDeltaTime, engine.LogicalStep, Policy(engine));
            resumed = Task.Run(() =>
            {
                using var second = new Manoeuvre(Path.Combine(output!, "resumed.jsonl"), copy, plan, thermalPerMegawatt, elapsed, null);
                second.Resumed();
            }, TestContext.Current.CancellationToken);
        }

        using (var first = new Manoeuvre(Path.Combine(output!, "manoeuvre.jsonl"), engine, plan, thermalPerMegawatt, 0, Resume))
        {
            first.Whole();
        }

        resumed?.GetAwaiter().GetResult();
    }

    private static IntegratedAutomaticOperationSolver Solver(IntegratedAutomaticOperationRuntimeEngine engine) => Assert.IsType<IntegratedAutomaticOperationSolver>(Hidden(engine, "_solver"));

    /// <summary>A solver that has never stepped, with the definitions that own the state; nothing cached by the first one reaches the second.</summary>
    private static IntegratedAutomaticOperationSolver NewSolver(IntegratedAutomaticOperationState state, WaterSteamThermodynamicClosureMode closure) =>
        new(state.ReactorPrimaryControlState.Definition, state.TurbineSecondaryControlState.Definition, state.ProtectionState.Definition, state.AlarmState.Definition,
            new SimplifiedWaterSteamThermodynamicModel(closure), InstrumentSignalSourceCatalog.CreateFullPlantCatalog(state.PlantDefinition));

    private static ControlRoomRuntimeCommandPolicy Policy(IntegratedAutomaticOperationRuntimeEngine engine) => Assert.IsType<ControlRoomRuntimeCommandPolicy>(Hidden(engine, "_policy"));

    private static object Hidden(IntegratedAutomaticOperationRuntimeEngine engine, string field) =>
        typeof(IntegratedAutomaticOperationRuntimeEngine).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(engine)!;

    private static IntegratedAutomaticOperationRuntimeEngine WithCommonRamp(IntegratedAutomaticOperationRuntimeEngine engine) =>
        new(Solver(engine), engine.CurrentState, engine.PersistentInputs, engine.LatestCanonicalSnapshot, engine.FixedDeltaTime, engine.LogicalStep,
            new ControlRoomRuntimeCommandPolicy(Policy(engine).TurbineSpeedSetpointIncrementRpm, LoadStepMegawatts * 1_000_000d, new CoordinatedLoadPolicy(6_000_000d, 12_000_000d, 6.782505d)));

    /// <summary>Runs the manoeuvre, audits every step, stops at the first failure and always leaves the evidence collected so far.</summary>
    private sealed class Manoeuvre : IDisposable
    {
        private static readonly string[] Extremes = ["TransferMismatchKgS", "StageOwnershipW", "MassClosureKg", "EnergyClosureJ", "BalanceMassKgS", "BalancePowerW"];
        private readonly IntegratedAutomaticOperationRuntimeEngine engine;
        private readonly Plan plan;
        private readonly double thermalPerMegawatt;
        private readonly Action<int>? resume;
        private readonly string generatorId;
        private readonly DesktopHydraulicProductionTelemetryProbe telemetry = new();
        private readonly StreamWriter writer;
        private readonly double[] maxima = new double[Extremes.Length];
        private double maximumPhase;
        private double minimumFrequency = double.PositiveInfinity;
        private double maximumFrequency = double.NegativeInfinity;
        private double minimumMoistureDrain = double.PositiveInfinity;
        private int elapsed;
        private long steps;
        private string? failure;
        private bool completed;

        public Manoeuvre(string path, IntegratedAutomaticOperationRuntimeEngine engine, Plan plan, double thermalPerMegawatt, int elapsed, Action<int>? resume)
        {
            this.engine = engine;
            this.plan = plan;
            this.thermalPerMegawatt = thermalPerMegawatt;
            this.elapsed = elapsed;
            this.resume = resume;
            generatorId = Assert.Single(engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle.Generators).GeneratorId;
            writer = new StreamWriter(new FileStream(path, FileMode.CreateNew), new UTF8Encoding(false)) { NewLine = "\n" };
            engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
        }

        public void Whole() => Guard(() =>
        {
            Reactor(thermalPerMegawatt * 5_000_000d);
            Second("start");
            Minute();
            completed = Hold("before", plan.Before) && Move("raise", 1) && Hold("top", plan.ResumeAt) && StartSecondEngine() && Hold("top", plan.Top - plan.ResumeAt) && Descent();
        });

        public void Resumed() => Guard(() =>
        {
            // The same request, to the last digit, that the first engine holds.
            Reactor(engine.PersistentInputs.ReactorPrimaryInputs.Controllers.Controllers.Single(static input => input.ControllerId == "power-control").Setpoint);
            completed = Hold("top", plan.Top - plan.ResumeAt) && Descent();
        });

        private bool Descent() => Move("lower", -1) && Hold("after", plan.After);

        private bool StartSecondEngine()
        {
            Write(new { Kind = "resume-point", Elapsed = elapsed, engine.LogicalStep, State = State() });
            resume!(elapsed);
            return true;
        }

        private void Guard(Action run)
        {
            try
            {
                run();
            }
            catch (Exception exception)
            {
                failure ??= $"{exception.GetType().Name}: {exception.Message}";
            }
        }

        private void Reactor(double watts) => engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(watts));

        /// <summary>Ten presses at once, then the common ramp until the requested load has reached the target; the following hold starts there.</summary>
        private bool Move(string phase, int direction)
        {
            Write(new { Kind = "command", Phase = phase, Elapsed = elapsed, LogicalStep = engine.LogicalStep + 1, Presses = Commands });
            for (var press = 0; press < Commands; press++)
            {
                engine.QueueOperatorCommand(new ControlRoomCommand(direction > 0 ? ControlRoomCommandKind.GeneratorLoadRaise : ControlRoomCommandKind.GeneratorLoadLower, generatorId, ControlRoomCommandTargetKind.Generator));
            }

            for (var second = 0; engine.LoadTargetWatts is not null; second++)
            {
                if (second == RampTimeoutSeconds)
                {
                    failure ??= "load target not reached in time";
                    return false;
                }

                if (!OneSecond(phase))
                {
                    return false;
                }
            }

            Write(new { Kind = "target-reached", Phase = phase, Elapsed = elapsed, engine.LogicalStep });
            return true;
        }

        private bool Hold(string phase, int seconds)
        {
            for (var second = 0; second < seconds; second++)
            {
                if (!OneSecond(phase))
                {
                    return false;
                }
            }

            return true;
        }

        private bool OneSecond(string phase)
        {
            for (var step = 0; step < StepsPerSecond; step++)
            {
                engine.Step(ControlRoomRunState.Running);
                steps++;
                if (!Audit())
                {
                    return false;
                }
            }

            elapsed++;
            Second(phase);
            if (elapsed % 60 == 0)
            {
                Minute();
            }

            return true;
        }

        private bool Audit()
        {
            telemetry.Observe(engine);
            var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var plant = control.FullPlant;
            var cycle = plant.IntegratedCycle;
            var stage = Assert.Single(cycle.TurbineExpansion.StageGroups);
            double[] values =
            [
                stage.TotalTransferredMassFlowRate.KilogramsPerSecond - stage.CommandedMassFlowRate.KilogramsPerSecond, stage.TurbineEnergyOwnershipResidual.Watts,
                plant.HeatBalance.MassClosureResidualKilograms, plant.HeatBalance.FullEnergyPathClosureResidualJoules,
                cycle.ThermofluidAudit.BalanceMassRateResidualKilogramsPerSecond, cycle.ThermofluidAudit.BalancePowerResidualWatts,
            ];
            // Math.Max, unlike a comparison, keeps a value that is not a number.
            for (var i = 0; i < values.Length; i++)
            {
                maxima[i] = Math.Max(maxima[i], Math.Abs(values[i]));
            }

            var generator = Assert.Single(cycle.Generators);
            maximumPhase = Math.Max(maximumPhase, Math.Abs(Phase()));
            minimumFrequency = Math.Min(minimumFrequency, generator.FinalElectricalFrequency.Hertz);
            maximumFrequency = Math.Max(maximumFrequency, generator.FinalElectricalFrequency.Hertz);
            minimumMoistureDrain = Math.Min(minimumMoistureDrain, stage.MoistureDrainMassFlowRate.KilogramsPerSecond);
            var numerics = cycle.PrimaryCircuit.HydraulicNumerics;
            failure ??= control.Protection is { ReactorScramActive: false, TurbineTripActive: false, GeneratorTripActive: false } ? null : "protection trip";
            failure ??= generator.BreakerFinallyClosed ? null : "generator breaker open";
            failure ??= numerics.Converged && double.IsFinite(numerics.MaximumRelativePressureResidual) && double.IsFinite(numerics.MaximumAbsoluteFlowResidualKilogramsPerSecond) ? null : "hydraulics not converged";
            failure ??= numerics.FourNodeBranchContinuity is { RollbackRequired: true } ? "hydraulic rollback" : null;
            return failure is null;
        }

        /// <summary>Generator angle ahead of the grid, between minus and plus half a turn.</summary>
        private double Phase()
        {
            var cycle = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle;
            return Math.IEEERemainder(Assert.Single(cycle.Generators).FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2d * Math.PI);
        }

        private void Write(object row) => writer.WriteLine(JsonSerializer.Serialize(row, Options));

        private string State() => R3HFeasibilityHarness.Hash(R3HFeasibilityHarness.StateJson(engine));

        private void Second(string phase)
        {
            var plant = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant;
            var cycle = plant.IntegratedCycle;
            var generator = Assert.Single(cycle.Generators);
            var drum = Assert.Single(cycle.PrimaryCircuit.SteamDrums.Drums);
            var train = Assert.Single(cycle.TurbineExpansion.MainSteamNetwork.AdmissionTrains);
            Write(new
            {
                Kind = "second",
                Phase = phase,
                Elapsed = elapsed,
                engine.LogicalStep,
                RequestedMwe = generator.RequestedElectricalPower.Megawatts,
                ElectricalMwe = generator.ElectricalOutputPower.Megawatts,
                ThermalMw = plant.ReactorThermalPower.Megawatts,
                FrequencyHz = generator.FinalElectricalFrequency.Hertz,
                PhaseRadians = Phase(),
                PumpKgS = cycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond,
                DrumLevel = drum.LiquidLevelFraction.Fraction,
                DrumPressureMpa = drum.Pressure.Megapascals,
                StageInletPressureMpa = Assert.Single(cycle.TurbineExpansion.StageGroups).InletPressure.Megapascals,
                ValvePercent = train.ControlValve.EffectivePosition.Percent,
                SuctionSteamFraction = plant.CandidatePlant.GetFluidNode("suction").VaporQuality?.Fraction ?? 0d,
            });
        }

        private void Minute() => Write(new
        {
            Kind = "minute",
            Elapsed = elapsed,
            engine.LogicalStep,
            State = State(),
            Nodes = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.CandidatePlant.FluidNodes.Select(static n => new
            {
                n.Id, VolumeM3 = n.Volume.CubicMetres, MassKg = n.Mass.Kilograms, EnergyJ = n.InternalEnergy.Joules, SpecificEnergy = n.SpecificInternalEnergy.JoulesPerKilogram,
                PressurePa = n.Pressure.Pascals, TemperatureC = n.Temperature.DegreesCelsius, Phase = n.Phase.ToString(), Quality = n.VaporQuality?.Fraction,
            }),
        });

        public void Dispose()
        {
            if (failure is not null)
            {
                Second("stop");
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
                MaximumPhaseRadians = maximumPhase,
                MinimumFrequencyHz = minimumFrequency,
                MaximumFrequencyHz = maximumFrequency,
                MinimumMoistureDrainKgS = minimumMoistureDrain,
                counters.RollbackSteps,
                counters.FallbackCommitViolations,
                counters.UnsafeCommitViolations,
                counters.UntargetedBranchDisagreementSteps,
            });
            writer.Dispose();
        }
    }
}
