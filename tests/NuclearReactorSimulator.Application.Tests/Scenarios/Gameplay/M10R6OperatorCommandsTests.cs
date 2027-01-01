using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// Trial 118: what an operator can press on the desktop. The test only runs the plant and records it; the R6 console judges the records.
/// Every action runs on its own engine. Wall times are kept apart, because they are the only part that two processes do not repeat.
/// </summary>
public sealed class M10R6OperatorCommandsTests
{
    private const string OutputVariable = "NRS_R6_OUTPUT";
    private const string ContractVariable = "NRS_R6_CONTRACT_SHA256";
    private const string ContractPath = "eng/r6-operator-commands118-contract.json";
    private const int StepsPerSecond = 100;
    private const int ParallelRuns = 7;
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);
    private static readonly JsonSerializerOptions Options = new() { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };

    private sealed record Scenario(string Name, int Seconds, int ShakedownSeconds, Action<Operator, int> Act);

    private static readonly Scenario[] Scenarios =
    [
        new("load-raise-spaced", 600, 30, static (o, s) => { if (s < 300 && s % 30 == 0) { o.Load(true); } }),
        new("load-raise-after-hold", 600, 30, static (o, s) => { if (s == 0) { o.Hold(); } if (s < 300 && s % 30 == 0) { o.Load(true); } }),
        new("load-and-reactor-at-once", 600, 30, static (o, s) => { if (s == 0) { o.Reactor(6d); } if (s < 10) { o.Load(true); } }),
        new("load-raise-to-ten", 600, 30, static (o, s) => { if (s < 50) { o.Load(true); } }),
        new("load-lower-to-zero", 600, 30, static (o, s) => { if (s < 50) { o.Load(false); } }),
        new("scram", 600, 60, static (o, s) => { if (s == 10) { o.Send(ControlRoomCommandKind.ReactorScram); } }),
        new("turbine-trip", 600, 60, static (o, s) => { if (s == 10) { o.Send(ControlRoomCommandKind.TurbineTrip); } }),
        new("generator-trip", 600, 60, static (o, s) => { if (s == 10) { o.Send(ControlRoomCommandKind.GeneratorTrip); } }),
        new("breaker-open", 600, 60, static (o, s) => { if (s == 10) { o.Breaker(close: false); } }),
        new("unload-open-scram", 600, 60, static (o, s) => { if (s < 50) { o.Load(false); } if (s == 120) { o.Breaker(close: false); } if (s == 150) { o.Send(ControlRoomCommandKind.ReactorScram); } }),
        new("pump-stop", 600, 20, static (o, s) => { if (s == 10) { o.StopPump(); } }),
        new("full-unload", 1_800, 30, static (o, s) => { if (s == 0) { o.Times(50, () => o.Load(false)); } }),
        new("trip-reset-reconnect", 900, 120, static (o, s) =>
        {
            if (s == 10) { o.Send(ControlRoomCommandKind.GeneratorTrip); }
            if (s == 60) { o.Times(60, () => o.Load(false)); }
            if (s == 70) { o.Send(ControlRoomCommandKind.ProtectionReset); }
            if (s >= 80 && !o.Connected) { o.Breaker(close: true); }
            if (s == 150) { o.Times(10, () => o.Load(true)); }
        }),
    ];

    [Fact(Explicit = true)]
    public void Candidate_EveryAction()
    {
        var path = Path.Combine(R3HFeasibilityHarness.Root, ContractPath);
        Assert.True(File.Exists(path), "The trial of the commands has no contract yet.");
        Assert.Equal(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), Environment.GetEnvironmentVariable(ContractVariable));
        Record(static () => DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep), static s => s.Seconds);
    }

    /// <summary>Trial of the recorder itself on exact-v9, shortened: it says nothing about the candidate.</summary>
    [Fact(Explicit = true)]
    public void ExactV9_RecorderShakedown() =>
        Record(static () => new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory().CreateRuntimeEngine(), static s => s.ShakedownSeconds);

    private static void Record(Func<IControlRoomRuntimeEngine> create, Func<Scenario, int> seconds)
    {
        var output = Environment.GetEnvironmentVariable(OutputVariable);
        Assert.False(string.IsNullOrEmpty(output), $"Set {OutputVariable} only from the R6 console.");
        Directory.CreateDirectory(output!);
        var wall = new double[Scenarios.Length];
        Parallel.For(0, Scenarios.Length, new ParallelOptions { MaxDegreeOfParallelism = ParallelRuns, CancellationToken = TestContext.Current.CancellationToken }, i =>
        {
            var engine = Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(create());
            Assert.Equal(RuntimeStep, engine.FixedDeltaTime);
            var clock = Stopwatch.StartNew();
            using (var run = new Run(Path.Combine(output!, Scenarios[i].Name + ".jsonl"), engine))
            {
                run.Whole(Scenarios[i], seconds(Scenarios[i]));
            }

            wall[i] = clock.Elapsed.TotalSeconds;
        });
        File.WriteAllText(Path.Combine(output!, "timing.json"), JsonSerializer.Serialize(Scenarios.Select((s, i) => new { s.Name, Simulated = seconds(s), Wall = wall[i] })) + "\n");
    }

    /// <summary>The buttons of the desktop, as commands to the engine.</summary>
    private sealed class Operator
    {
        private readonly IntegratedAutomaticOperationRuntimeEngine engine;
        private readonly string generatorId;
        private readonly string breakerId;
        private readonly string pumpId;
        private readonly double thermalPerMegawatt;

        public Operator(IntegratedAutomaticOperationRuntimeEngine engine)
        {
            this.engine = engine;
            var plant = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant;
            var generator = Assert.Single(plant.IntegratedCycle.Generators);
            (generatorId, breakerId) = (generator.GeneratorId, generator.BreakerId);
            pumpId = Assert.Single(Assert.Single(plant.IntegratedCycle.PrimaryCircuit.MainCirculation.Loops).Pumps).PumpId;
            thermalPerMegawatt = plant.ReactorThermalPower.Megawatts / generator.RequestedElectricalPower.Megawatts;
        }

        public bool Connected => Assert.Single(engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle.Generators).BreakerFinallyClosed;

        public void Times(int count, Action press)
        {
            for (var i = 0; i < count; i++)
            {
                press();
            }
        }

        public void Load(bool raise) => engine.QueueOperatorCommand(new ControlRoomCommand(raise ? ControlRoomCommandKind.GeneratorLoadRaise : ControlRoomCommandKind.GeneratorLoadLower, generatorId, ControlRoomCommandTargetKind.Generator));

        public void Breaker(bool close) => engine.QueueOperatorCommand(new ControlRoomCommand(close ? ControlRoomCommandKind.GeneratorBreakerClose : ControlRoomCommandKind.GeneratorBreakerOpen, breakerId, ControlRoomCommandTargetKind.Breaker));

        public void StopPump() => engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.MainCirculationPumpStop, pumpId, ControlRoomCommandTargetKind.Pump));

        public void Send(ControlRoomCommandKind kind) => engine.QueueOperatorCommand(new ControlRoomCommand(kind));

        public void Hold()
        {
            engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
            engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldCurrentOperatingPoint());
        }

        public void Reactor(double megawatts)
        {
            engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
            engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(thermalPerMegawatt * megawatts * 1_000_000d));
        }
    }

    /// <summary>Audits every step and goes on after trips, which are part of the trial; only an exception ends a run early.</summary>
    private sealed class Run : IDisposable
    {
        private static readonly string[] Extremes = ["TransferMismatchKgS", "StageOwnershipW", "MassClosureKg", "EnergyClosureJ", "BalanceMassKgS", "BalancePowerW"];
        private readonly IntegratedAutomaticOperationRuntimeEngine engine;
        private readonly DesktopHydraulicProductionTelemetryProbe telemetry = new();
        private readonly StreamWriter writer;
        private readonly double[] maxima = new double[Extremes.Length];
        private double maximumConnectedPhase;
        private double maximumRequest;
        private double minimumExhaust = double.PositiveInfinity;
        private double maximumFuel;
        private long unconverged;
        private long rollbacks;
        private long steps;
        private long? scramStep;
        private long? pumpStoppedStep;
        private string? failure;
        private bool completed;

        public Run(string path, IntegratedAutomaticOperationRuntimeEngine engine)
        {
            this.engine = engine;
            writer = new StreamWriter(new FileStream(path, FileMode.CreateNew), new UTF8Encoding(false)) { NewLine = "\n" };
        }

        public void Whole(Scenario scenario, int seconds)
        {
            try
            {
                var commands = new Operator(engine);
                Second(0);
                for (var second = 0; second < seconds; second++)
                {
                    scenario.Act(commands, second);
                    for (var step = 0; step < StepsPerSecond; step++)
                    {
                        engine.Step(ControlRoomRunState.Running);
                        steps++;
                        Audit();
                    }

                    Second(second + 1);
                }

                completed = true;
            }
            catch (Exception exception)
            {
                failure = $"{exception.GetType().Name}: {exception.Message}";
            }
        }

        private void Audit()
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
            if (generator.BreakerFinallyClosed && control.Protection is { ReactorScramActive: false, TurbineTripActive: false, GeneratorTripActive: false })
            {
                maximumConnectedPhase = Math.Max(maximumConnectedPhase, Math.Abs(Phase()));
            }

            maximumRequest = Math.Max(maximumRequest, generator.RequestedElectricalPower.Megawatts);
            minimumExhaust = Math.Min(minimumExhaust, plant.CandidatePlant.GetFluidNode("exhaust").Pressure.Pascals);
            maximumFuel = Math.Max(maximumFuel, plant.CandidatePlant.GetThermalBody("fuel").Temperature.DegreesCelsius);
            var numerics = cycle.PrimaryCircuit.HydraulicNumerics;
            unconverged += numerics.Converged && double.IsFinite(numerics.MaximumRelativePressureResidual) && double.IsFinite(numerics.MaximumAbsoluteFlowResidualKilogramsPerSecond) ? 0 : 1;
            rollbacks += numerics.FourNodeBranchContinuity is { RollbackRequired: true } ? 1 : 0;
            scramStep ??= control.Protection.ReactorScramActive ? steps : null;
            pumpStoppedStep ??= Assert.Single(Assert.Single(cycle.PrimaryCircuit.MainCirculation.Loops).Pumps).EffectiveSpeed.Fraction <= 0d ? steps : null;
        }

        private double Phase()
        {
            var cycle = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle;
            return Math.IEEERemainder(Assert.Single(cycle.Generators).FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2d * Math.PI);
        }

        private void Write(object row) => writer.WriteLine(JsonSerializer.Serialize(row, Options));

        private void Second(int elapsed)
        {
            var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var plant = control.FullPlant;
            var cycle = plant.IntegratedCycle;
            var generator = Assert.Single(cycle.Generators);
            var exhaust = plant.CandidatePlant.GetFluidNode("exhaust");
            Write(new
            {
                Kind = "second",
                Elapsed = elapsed,
                RequestedMwe = generator.RequestedElectricalPower.Megawatts,
                ElectricalMwe = generator.ElectricalOutputPower.Megawatts,
                FrequencyHz = generator.FinalElectricalFrequency.Hertz,
                PhaseRadians = Phase(),
                BreakerClosed = generator.BreakerFinallyClosed,
                Scram = control.Protection.ReactorScramActive,
                TurbineTrip = control.Protection.TurbineTripActive,
                GeneratorTrip = control.Protection.GeneratorTripActive,
                ThermalMw = plant.ReactorThermalPower.Megawatts,
                FuelCelsius = plant.CandidatePlant.GetThermalBody("fuel").Temperature.DegreesCelsius,
                DrumPressureMpa = plant.CandidatePlant.GetFluidNode("drum").Pressure.Megapascals,
                DrumLevel = Assert.Single(cycle.PrimaryCircuit.SteamDrums.Drums).LiquidLevelFraction.Fraction,
                PumpKgS = cycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond,
                ExhaustPa = exhaust.Pressure.Pascals,
                ExhaustPhase = exhaust.Phase.ToString(),
                State = elapsed % 60 == 0 ? R3HFeasibilityHarness.Hash(R3HFeasibilityHarness.StateJson(engine)) : null,
            });
        }

        public void Dispose()
        {
            var counters = telemetry.Snapshot();
            Write(new
            {
                Kind = "end",
                Completed = completed,
                Failure = failure,
                Steps = steps,
                Maxima = Extremes.Zip(maxima).ToDictionary(static p => p.First, static p => p.Second),
                MaximumConnectedPhaseRadians = maximumConnectedPhase,
                MaximumRequestMwe = maximumRequest,
                MinimumExhaustPa = minimumExhaust,
                MaximumFuelCelsius = maximumFuel,
                UnconvergedSteps = unconverged,
                RollbackRequiredSteps = rollbacks,
                ScramStep = scramStep,
                PumpStoppedStep = pumpStoppedStep,
                counters.RollbackSteps,
                counters.FallbackCommitViolations,
                counters.UnsafeCommitViolations,
                counters.UntargetedBranchDisagreementSteps,
            });
            writer.Dispose();
        }
    }
}
