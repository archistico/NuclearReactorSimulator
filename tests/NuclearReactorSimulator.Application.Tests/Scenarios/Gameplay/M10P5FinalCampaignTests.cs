using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.ControlRoom.MissionPerformance;
using NuclearReactorSimulator.Application.Scenarios;
using NuclearReactorSimulator.Application.Scenarios.Challenges.Packs;
using NuclearReactorSimulator.Application.Scenarios.Faults;
using NuclearReactorSimulator.Application.Scenarios.Faults.InstrumentationControl;
using NuclearReactorSimulator.Application.Scenarios.Recording;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
using NuclearReactorSimulator.Infrastructure.Scenarios.Recording;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// P5, contract 124: the long campaign on the desktop plant. One process runs one leg, chosen by the P5 console, and only records it; the console judges
/// the records. Wall times and memory are kept in a separate file, because they are the only part that two processes do not repeat.
/// </summary>
public sealed class M10P5FinalCampaignTests
{
    private const string OutputVariable = "NRS_P5_OUTPUT";
    private const string LegVariable = "NRS_P5_LEG";
    private const string ContractVariable = "NRS_P5_CONTRACT_SHA256";
    private const string ContractPath = "eng/m10-final-campaign124-contract.json";
    private const int StepsPerSecond = 100;
    private const int Presses = 10;
    private const int RampTimeoutSeconds = 600;
    private const string CheckpointId = "p5-mid-ramp";
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);
    private static readonly JsonSerializerOptions Options = new() { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };

    /// <summary>All times in simulated seconds.</summary>
    private sealed record Plan(
        int Mission, int TimingWindow, int FaultAt, int FaultClear, int FaultEnd, int ScramAt, int RodsAt, int ManualAt, int ProtectionEnd,
        int SaveRaiseAt, int SaveCheckpointAt, int SaveEnd, int Five, int Six, int Before, int Cycles, int Hold, bool StopOnTrip);

    private sealed record Plant(
        Func<IVersionedInitialConditionFactory> Factory, Func<IntegratedAutomaticOperationRuntimeEngine, IntegratedAutomaticOperationRuntimeEngine> Ramp, ScenarioDefinition Scenario, OperationalChallengePackDefinition Mission);

    [Fact(Explicit = true)]
    public void Desktop_Leg()
    {
        var path = Path.Combine(R3HFeasibilityHarness.Root, ContractPath);
        Assert.True(File.Exists(path), "P5 has no contract yet.");
        Assert.Equal(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), Environment.GetEnvironmentVariable(ContractVariable));
        var decision = DesktopHydraulicProductionPolicySelector.Resolve(DesktopHydraulicProductionPolicySelector.AuthoritativeDefaultPolicy);
        Assert.Equal(10, decision.InitialCondition.Version);
        Record(
            new(() => DesktopHydraulicProductionPolicySelector.CreateFactory(decision), static engine => engine, DesktopIntegratedOperationsProductionProgram.Scenario, ProductionOperationalChallengePack.DeclaredFieldDemandFollowing),
            new(Mission: 3_600, TimingWindow: 300, FaultAt: 300, FaultClear: 600, FaultEnd: 900, ScramAt: 300, RodsAt: 330, ManualAt: 600, ProtectionEnd: 900,
                SaveRaiseAt: 10, SaveCheckpointAt: 60, SaveEnd: 120, Five: 28_800, Six: 28_800, Before: 600, Cycles: 4, Hold: 5_400, StopOnTrip: true));
    }

    /// <summary>Trial of the recorder itself on exact-v9, shortened: it says nothing about the desktop plant.</summary>
    [Fact(Explicit = true)]
    public void ExactV9_RecorderShakedown() =>
        Record(
            new(static () => new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory(), WithCommonRamp, DesktopIntegratedOperationsProductionProgram.M10FinalExactV9ProductionScenario, ProductionOperationalChallengePack.BoundedDemandFollowing),
            new(Mission: 120, TimingWindow: 10, FaultAt: 5, FaultClear: 10, FaultEnd: 20, ScramAt: 5, RodsAt: 8, ManualAt: 12, ProtectionEnd: 20,
                SaveRaiseAt: 2, SaveCheckpointAt: 6, SaveEnd: 12, Five: 30, Six: 20, Before: 5, Cycles: 2, Hold: 10, StopOnTrip: false));

    private static void Record(Plant plant, Plan plan)
    {
        var output = Environment.GetEnvironmentVariable(OutputVariable);
        var leg = Environment.GetEnvironmentVariable(LegVariable);
        Assert.False(string.IsNullOrEmpty(output), $"Set {OutputVariable} only from the P5 console.");
        Directory.CreateDirectory(output!);
        string PathOf(string suffix) => Path.Combine(output!, leg + suffix);
        var clock = Stopwatch.StartNew();
        List<double> windows = [];
        switch (leg)
        {
            case "mission": Mission(plant, plan, PathOf(".jsonl"), clock, windows); break;
            case "degraded": Degraded(plant, plan, PathOf(".jsonl")); break;
            case "protection": Protection(plant, plan, PathOf(".jsonl")); break;
            case "save": Save(plant, plan, PathOf); break;
            case "five": Plain(plant, plan, PathOf(".jsonl"), log => log.Hold("hold", plan.Five)); break;
            case "six": Plain(plant, plan, PathOf(".jsonl"), log => log.Move("raise", up: true) && log.Hold("top", plan.Six)); break;
            case "cycles": Plain(plant, plan, PathOf(".jsonl"), log => log.Hold("before", plan.Before) && Enumerable.Range(1, plan.Cycles).All(i =>
                log.Move($"raise-{i}", up: true) && log.Hold($"top-{i}", plan.Hold) && log.Move($"lower-{i}", up: false) && log.Hold($"after-{i}", plan.Hold))); break;
            default: Assert.Fail("Unknown leg: " + leg); break;
        }

        clock.Stop();
        File.WriteAllText(PathOf(".timing.json"), JsonSerializer.Serialize(new { Wall = clock.Elapsed.TotalSeconds, WindowWall = windows, PeakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64 }) + "\n");
    }

    private static void Plain(Plant plant, Plan plan, string path, Func<Log, bool> run)
    {
        var engine = plant.Ramp(Typed(plant.Factory().CreateRuntimeEngine()));
        using var log = new Log(path, engine, () => engine.Step(ControlRoomRunState.Running), null, null) { TripsExpected = !plan.StopOnTrip };
        log.Guard(() => run(log));
    }

    private static void Mission(Plant plant, Plan plan, string path, Stopwatch clock, List<double> windows)
    {
        var session = Load(plant, plant.Mission.Scenario);
        using var source = new MissionPerformanceLiveSnapshotSource(session, plant.Mission, TrainingGuidanceMode.Guided);
        using var log = Watched(path, session, source, plan);
        log.Guard(() =>
        {
            var followed = 5d;
            var window = clock.Elapsed.TotalSeconds;
            for (var second = 0; second < plan.Mission; second++)
            {
                var demand = plant.Mission.Challenge.ExternalDemandProfile!.Evaluate(second * StepsPerSecond).DemandMegawatts;
                if (Math.Abs(demand - followed) > 0.05d)
                {
                    log.Press(demand > followed);
                    followed = demand;
                }

                if (!log.OneSecond("mission"))
                {
                    return false;
                }

                if ((second + 1) % plan.TimingWindow == 0)
                {
                    windows.Add(clock.Elapsed.TotalSeconds - window);
                    window = clock.Elapsed.TotalSeconds;
                }
            }

            return true;
        });
    }

    private static void Degraded(Plant plant, Plan plan, string path)
    {
        var source = plant.Scenario;
        var scenario = new ScenarioDefinition("m10-p5-degraded-measurement", "M10 P5 degraded measurement", "Validation only: the power measurement is missing for a while.",
            source.InitialCondition, source.Objectives, source.AllowedOperatorActions,
            [new ScenarioFaultDefinition("m10-p5-power-unavailable", InstrumentationControlFaultTypeIds.SensorUnavailable, "power",
                ScenarioFaultTriggerDefinition.AtLogicalStep(plan.FaultAt * StepsPerSecond), ScenarioFaultTriggerDefinition.AtLogicalStep(plan.FaultClear * StepsPerSecond))]);
        var session = Load(plant, scenario);
        Supervise(session);
        using var log = Watched(path, session, null, plan);
        log.Guard(() => log.Hold("degraded", plan.FaultEnd));
    }

    private static void Protection(Plant plant, Plan plan, string path)
    {
        var session = Load(plant, plant.Scenario);
        Supervise(session);
        using var log = Watched(path, session, null, plan);
        log.TripsExpected = true;
        log.Guard(() =>
        {
            if (!log.Hold("before", plan.ScramAt))
            {
                return false;
            }

            session.CommandDispatcher.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.ReactorScram));
            log.Command("scram");
            if (!log.Hold("scram", plan.RodsAt - plan.ScramAt))
            {
                return false;
            }

            session.CommandDispatcher.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.ControlRodWithdraw, "regulating", ControlRoomCommandTargetKind.ControlRodGroup));
            log.Command("rods");
            if (!log.Hold("rods", plan.ManualAt - plan.RodsAt))
            {
                return false;
            }

            session.PlantControlAuthority.RequestAuthority(PlantControlAuthorityMode.Manual);
            log.Command("manual");
            return log.Hold("manual", plan.ProtectionEnd - plan.ManualAt);
        });
    }

    /// <summary>Records, writes the archive to a file, reads it back, replays it whole and resumes it from the checkpoint taken during the ramp.</summary>
    private static void Save(Plant plant, Plan plan, Func<string, string> pathOf)
    {
        var scenario = plant.Mission.Scenario;
        var serializer = new JsonScenarioSessionArchiveSerializer();
        var runner = new ScenarioFullReplayRunner(Sessions(plant));
        using var log = Watched(pathOf(".jsonl"), Load(plant, scenario), null, plan);
        log.Guard(() =>
        {
            using (var recorder = new ScenarioRecorder(log.Session!))
            {
                if (!log.Hold("before", plan.SaveRaiseAt))
                {
                    return false;
                }

                log.Command("raise");
                log.Times(Presses, () => log.Press(true));
                if (!log.Hold("ramp", plan.SaveCheckpointAt - plan.SaveRaiseAt))
                {
                    return false;
                }

                _ = recorder.CreateCheckpoint(CheckpointId);
                if (!log.Hold("ramp", plan.SaveEnd - plan.SaveCheckpointAt))
                {
                    return false;
                }

                var recording = recorder.Complete();
                Streams(pathOf(".original.txt"), recording);
                var archive = ScenarioSessionArchive.FromRecording("m10-p5-save", scenario, recording);
                File.WriteAllText(pathOf(".session.json"), serializer.Serialize(archive), new UTF8Encoding(false));
                log.Write(new { Kind = "sizes", Full = new FileInfo(pathOf(".session.json")).Length, Half = Encoding.UTF8.GetByteCount(serializer.Serialize(archive.ThroughLogicalStep(plan.SaveCheckpointAt * StepsPerSecond))), Frames = archive.Frames.Count });
            }

            var reread = serializer.Deserialize(File.ReadAllText(pathOf(".session.json")));
            Streams(pathOf(".replayed.txt"), runner.ReplayAndVerify(reread).ReplayedRecording);
            var restored = runner.SeekAndVerify(reread, CheckpointId);
            using var continuation = new ScenarioRecorder(restored.Session, restored.ReplayedRecording);
            restored.Session.CommandDispatcher.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.Run));
            log.Write(new { Kind = "resumed", restored.Session.Coordinator.Current.LogicalStep, LoadTargetMwe = Engine(restored.Session).LoadTargetWatts / 1_000_000d });
            for (var step = plan.SaveCheckpointAt * StepsPerSecond; step < plan.SaveEnd * StepsPerSecond; step++)
            {
                restored.Session.Coordinator.AdvanceRunning(1);
            }

            Streams(pathOf(".continued.txt"), continuation.Complete());
            return true;
        });
    }

    /// <summary>Everything a recording holds, one line per item, so that two recordings can be compared outside this program.</summary>
    private static void Streams(string path, ScenarioRecording recording)
    {
        using var writer = new StreamWriter(new FileStream(path, FileMode.CreateNew), new UTF8Encoding(false)) { NewLine = "\n" };
        foreach (var frame in recording.Frames)
        {
            writer.WriteLine($"frame|{frame.LogicalStep}|{frame.SnapshotFingerprint}|{frame.FirstEventSequence}|{frame.LastEventSequence}");
        }

        foreach (var item in recording.OperatorActions.Cast<object>().Concat(recording.AutomationIntents).Concat(recording.Events).Concat(recording.Checkpoints))
        {
            writer.WriteLine($"{item.GetType().Name}|{JsonSerializer.Serialize(item, item.GetType(), Options)}");
        }
    }

    private static ScenarioSessionFactory Sessions(Plant plant) => new(new VersionedInitialConditionRegistry([plant.Factory()]));

    private static ScenarioSession Load(Plant plant, ScenarioDefinition scenario)
    {
        var session = Sessions(plant).Load(scenario);
        session.CommandDispatcher.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.Run));
        return session;
    }

    private static void Supervise(ScenarioSession session)
    {
        session.PlantControlAuthority.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldCurrentOperatingPoint());
        session.PlantControlAuthority.RequestAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
    }

    private static Log Watched(string path, ScenarioSession session, MissionPerformanceLiveSnapshotSource? mission, Plan plan) =>
        new(path, Engine(session), () => Assert.Equal(1, session.Coordinator.AdvanceRunning(1).ExecutedStepCount), session, mission) { TripsExpected = !plan.StopOnTrip };

    private static IntegratedAutomaticOperationRuntimeEngine Engine(ScenarioSession session) =>
        Hidden(session.Coordinator, "_engine") is var engine && engine is ScenarioFaultRuntimeEngine ? Typed(Hidden(engine, "_inner")) : Typed(engine);

    private static IntegratedAutomaticOperationRuntimeEngine Typed(object engine) => Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(engine);

    private static object Hidden(object owner, string field) => owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;

    /// <summary>Exact-v9 with the load command of the desktop plant, only to try the recorder.</summary>
    private static IntegratedAutomaticOperationRuntimeEngine WithCommonRamp(IntegratedAutomaticOperationRuntimeEngine engine) =>
        new((Simulation.Physics.Control.Integration.IntegratedAutomaticOperationSolver)Hidden(engine, "_solver"), engine.CurrentState, engine.PersistentInputs, engine.LatestCanonicalSnapshot, engine.FixedDeltaTime, engine.LogicalStep,
            new ControlRoomRuntimeCommandPolicy(((ControlRoomRuntimeCommandPolicy)Hidden(engine, "_policy")).TurbineSpeedSetpointIncrementRpm, 100_000d, new CoordinatedLoadPolicy(6_000_000d, 12_000_000d, 6.782505d)));

    /// <summary>Audits every step, writes every second and every change of protection, authority, faults and mission. Always leaves the evidence collected so far.</summary>
    private sealed class Log : IDisposable
    {
        private static readonly string[] Conserved = ["TransferMismatchKgS", "StageOwnershipW", "MassClosureKg", "EnergyClosureJ", "BalanceMassKgS", "BalancePowerW"];
        private readonly IntegratedAutomaticOperationRuntimeEngine engine;
        private readonly Action advance;
        private readonly MissionPerformanceLiveSnapshotSource? mission;
        private readonly string generatorId;
        private readonly DesktopHydraulicProductionTelemetryProbe telemetry = new();
        private readonly StreamWriter writer;
        private readonly double[] maxima = new double[Conserved.Length];
        private readonly Dictionary<string, object> last = [];
        private double maximumPhase;
        private (double Low, double High) frequency = (double.PositiveInfinity, double.NegativeInfinity);
        private (double Low, double High) pump = (double.PositiveInfinity, double.NegativeInfinity);
        private (double Low, double High) level = (double.PositiveInfinity, double.NegativeInfinity);
        private double minimumExhaust = double.PositiveInfinity;
        private long unconverged;
        private long rollbacks;
        private long nonFinite;
        private long steps;
        private int lifecycleRows;
        private int recentRows;
        private int duplicateRows;
        private int elapsed;
        private string? failure;
        private bool completed;

        public Log(string path, IntegratedAutomaticOperationRuntimeEngine engine, Action advance, ScenarioSession? session, MissionPerformanceLiveSnapshotSource? mission)
        {
            (this.engine, this.advance, Session, this.mission) = (engine, advance, session, mission);
            Assert.Equal(RuntimeStep, engine.FixedDeltaTime);
            generatorId = Assert.Single(engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle.Generators).GeneratorId;
            writer = new StreamWriter(new FileStream(path, FileMode.CreateNew), new UTF8Encoding(false)) { NewLine = "\n" };
            Changes();
            Second("start");
            Minute();
        }

        public ScenarioSession? Session { get; }

        /// <summary>Trips end every leg except the one that asks for them.</summary>
        public bool TripsExpected { get; set; }

        public void Guard(Func<bool> run)
        {
            try
            {
                completed = run();
            }
            catch (Exception exception)
            {
                failure ??= $"{exception.GetType().Name}: {exception.Message}";
            }
        }

        public void Times(int count, Action action)
        {
            for (var i = 0; i < count; i++)
            {
                action();
            }
        }

        public void Press(bool up)
        {
            var command = new ControlRoomCommand(up ? ControlRoomCommandKind.GeneratorLoadRaise : ControlRoomCommandKind.GeneratorLoadLower, generatorId, ControlRoomCommandTargetKind.Generator);
            if (Session is null)
            {
                engine.QueueOperatorCommand(command);
            }
            else
            {
                Session.CommandDispatcher.Dispatch(command);
            }
        }

        public void Command(string name) => Write(new { Kind = "command", Name = name, Elapsed = elapsed, engine.LogicalStep });

        /// <summary>Ten presses at once, then the common ramp until the requested load has reached the target; the following hold starts there.</summary>
        public bool Move(string phase, bool up)
        {
            Command(phase);
            Times(Presses, () => Press(up));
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

            return true;
        }

        public bool Hold(string phase, int seconds)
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

        public bool OneSecond(string phase)
        {
            for (var step = 0; step < StepsPerSecond; step++)
            {
                advance();
                steps++;
                Audit();
                if (failure is not null)
                {
                    Second("stop");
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

        private void Audit()
        {
            telemetry.Observe(engine);
            var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var plant = control.FullPlant;
            var cycle = plant.IntegratedCycle;
            var stage = Assert.Single(cycle.TurbineExpansion.StageGroups);
            var generator = Assert.Single(cycle.Generators);
            double[] values =
            [
                stage.TotalTransferredMassFlowRate.KilogramsPerSecond - stage.CommandedMassFlowRate.KilogramsPerSecond, stage.TurbineEnergyOwnershipResidual.Watts,
                plant.HeatBalance.MassClosureResidualKilograms, plant.HeatBalance.FullEnergyPathClosureResidualJoules,
                cycle.ThermofluidAudit.BalanceMassRateResidualKilogramsPerSecond, cycle.ThermofluidAudit.BalancePowerResidualWatts,
                generator.FinalElectricalFrequency.Hertz, cycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond, Assert.Single(cycle.PrimaryCircuit.SteamDrums.Drums).LiquidLevelFraction.Fraction,
                plant.CandidatePlant.GetFluidNode("exhaust").Pressure.Pascals, generator.ElectricalOutputPower.Megawatts, plant.ReactorThermalPower.Megawatts,
            ];
            nonFinite += values.All(double.IsFinite) ? 0 : 1;
            // Math.Max and Math.Min, unlike a comparison, keep a value that is not a number.
            for (var i = 0; i < maxima.Length; i++)
            {
                maxima[i] = Math.Max(maxima[i], Math.Abs(values[i]));
            }

            static (double, double) Widen((double Low, double High) range, double value) => (Math.Min(range.Low, value), Math.Max(range.High, value));
            (frequency, pump, level, minimumExhaust) = (Widen(frequency, values[6]), Widen(pump, values[7]), Widen(level, values[8]), Math.Min(minimumExhaust, values[9]));
            var tripped = control.Protection is not { ReactorScramActive: false, TurbineTripActive: false, GeneratorTripActive: false } || !generator.BreakerFinallyClosed;
            if (!tripped)
            {
                maximumPhase = Math.Max(maximumPhase, Math.Abs(Phase()));
            }

            var numerics = cycle.PrimaryCircuit.HydraulicNumerics;
            unconverged += numerics.Converged && double.IsFinite(numerics.MaximumRelativePressureResidual) && double.IsFinite(numerics.MaximumAbsoluteFlowResidualKilogramsPerSecond) ? 0 : 1;
            rollbacks += numerics.FourNodeBranchContinuity is { RollbackRequired: true } ? 1 : 0;
            Changes();
            failure ??= tripped && !TripsExpected ? "protection trip or open breaker" : null;
        }

        private double Phase()
        {
            var cycle = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle;
            return Math.IEEERemainder(Assert.Single(cycle.Generators).FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2d * Math.PI);
        }

        private void Changes()
        {
            var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var protection = (Scram: control.Protection.ReactorScramActive, TurbineTrip: control.Protection.TurbineTripActive, GeneratorTrip: control.Protection.GeneratorTripActive, BreakerClosed: Assert.Single(control.FullPlant.IntegratedCycle.Generators).BreakerFinallyClosed);
            OnChange("protection", protection, () => new { Kind = "protection", engine.LogicalStep, protection.Scram, protection.TurbineTrip, protection.GeneratorTrip, protection.BreakerClosed });
            if (Session is null)
            {
                return;
            }

            var automation = Session.PlantControlAuthority.CurrentAutomation;
            OnChange("authority", (automation.RequestedAuthority, automation.EffectiveAuthority, automation.Health),
                () => new { Kind = "authority", engine.LogicalStep, Requested = automation.RequestedAuthority.ToString(), Effective = automation.EffectiveAuthority.ToString(), Health = automation.Health.ToString() });
            var faults = Session.Coordinator.Current.Faults.ActiveCount;
            OnChange("faults", faults, () => new { Kind = "faults", engine.LogicalStep, Active = faults });
            if (mission is not null)
            {
                var state = mission.Current.LifecycleState;
                OnChange("mission", state, () => new { Kind = "mission", engine.LogicalStep, State = state.ToString(), Terminal = mission.Current.TerminalLogicalStep });
            }
        }

        private void OnChange(string name, object value, Func<object> row)
        {
            if (!last.TryGetValue(name, out var before) || !before.Equals(value))
            {
                last[name] = value;
                Write(row());
            }
        }

        public void Write(object row) => writer.WriteLine(JsonSerializer.Serialize(row, Options));

        private void Second(string phase)
        {
            var plant = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant;
            var cycle = plant.IntegratedCycle;
            var generator = Assert.Single(cycle.Generators);
            var drum = Assert.Single(cycle.PrimaryCircuit.SteamDrums.Drums);
            Write(new
            {
                Kind = "second",
                Phase = phase,
                Elapsed = elapsed,
                RequestedMwe = generator.RequestedElectricalPower.Megawatts,
                ElectricalMwe = generator.ElectricalOutputPower.Megawatts,
                ThermalMw = plant.ReactorThermalPower.Megawatts,
                PumpKgS = cycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond,
                DrumLevel = drum.LiquidLevelFraction.Fraction,
                DrumPressureMpa = drum.Pressure.Megapascals,
                ExhaustPa = plant.CandidatePlant.GetFluidNode("exhaust").Pressure.Pascals,
                ValvePercent = Assert.Single(cycle.TurbineExpansion.MainSteamNetwork.AdmissionTrains).ControlValve.EffectivePosition.Percent,
                SuctionSteamFraction = plant.CandidatePlant.GetFluidNode("suction").VaporQuality?.Fraction ?? 0d,
            });
            if (mission is not null)
            {
                var current = mission.Current;
                lifecycleRows = Math.Max(lifecycleRows, current.LifecycleSpine.Count);
                recentRows = Math.Max(recentRows, current.RecentOperationalEvidence.Count);
                duplicateRows += current.Timeline.Count - current.Timeline.Select(static item => (item.LogicalStep, item.Kind, item.SourceId, item.SourceSequence)).Distinct().Count();
            }
        }

        private void Minute() => Write(new
        {
            Kind = "minute",
            Elapsed = elapsed,
            State = R3HFeasibilityHarness.Hash(R3HFeasibilityHarness.StateJson(engine)),
            Nodes = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.CandidatePlant.FluidNodes.Select(static n => new
            {
                n.Id, VolumeM3 = n.Volume.CubicMetres, MassKg = n.Mass.Kilograms, EnergyJ = n.InternalEnergy.Joules, SpecificEnergy = n.SpecificInternalEnergy.JoulesPerKilogram,
                PressurePa = n.Pressure.Pascals, TemperatureC = n.Temperature.DegreesCelsius, Phase = n.Phase.ToString(), Quality = n.VaporQuality?.Fraction,
            }),
        });

        public void Dispose()
        {
            var counters = telemetry.Snapshot();
            Write(new
            {
                Kind = "end",
                Completed = completed,
                Failure = failure,
                Steps = steps,
                Maxima = Conserved.Zip(maxima).ToDictionary(static p => p.First, static p => p.Second),
                MaximumPhaseRadians = maximumPhase,
                MinimumFrequencyHz = frequency.Low,
                MaximumFrequencyHz = frequency.High,
                MinimumPumpKgS = pump.Low,
                MaximumPumpKgS = pump.High,
                MinimumDrumLevel = level.Low,
                MaximumDrumLevel = level.High,
                MinimumExhaustPa = minimumExhaust,
                NonFiniteSteps = nonFinite,
                UnconvergedSteps = unconverged,
                RollbackRequiredSteps = rollbacks,
                counters.RollbackSteps,
                counters.FallbackCommitViolations,
                counters.UnsafeCommitViolations,
                counters.UntargetedBranchDisagreementSteps,
                LifecycleRows = lifecycleRows,
                RecentRows = recentRows,
                DuplicateRows = duplicateRows,
                Score = mission?.Current.Score.FinalScore,
            });
            writer.Dispose();
        }
    }
}
