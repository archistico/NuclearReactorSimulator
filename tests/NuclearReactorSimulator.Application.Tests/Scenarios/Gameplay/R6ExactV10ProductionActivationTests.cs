using System.Globalization;
using System.Text;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.MissionPerformance;
using NuclearReactorSimulator.Application.Scenarios;
using NuclearReactorSimulator.Application.Scenarios.Challenges;
using NuclearReactorSimulator.Application.Scenarios.Challenges.Packs;
using NuclearReactorSimulator.Application.Scenarios.Operations;
using NuclearReactorSimulator.Application.Scenarios.Recording;
using NuclearReactorSimulator.Application.Scenarios.Training;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// R6 phase C: exact-v10 is the desktop default, the earlier versions stay readable and selectable, and the 5-6-5 mission
/// can be completed only by really reaching 6 MWe. The physics was qualified by contracts 118-122 and is not judged again.
/// </summary>
public sealed class R6ExactV10ProductionActivationTests
{
    private const int StepsPerSecond = 100;
    private const int HealthSeconds = 120;
    private const int DeterminismSteps = 128;
    private const int MissionLimitSeconds = 1_500;

    [Fact]
    public void ExactV10_IsTheDefaultAndEarlierVersionsRemainSelectable()
    {
        var current = DesktopHydraulicProductionPolicySelector.Resolve(DesktopHydraulicProductionPolicySelector.AuthoritativeDefaultPolicy);
        Assert.Equal(DesktopHydraulicProductionPolicy.ReferenceConsistentExactV10, current.EffectivePolicy);
        Assert.Equal(new InitialConditionReference("integrated-operations-desktop-stable", 10), current.InitialCondition);
        Assert.IsType<DesktopSustainedGenerationReferenceConsistentInitialConditionFactory>(
            DesktopHydraulicProductionPolicySelector.CreateFactory(current));

        var killed = DesktopHydraulicProductionPolicySelector.Resolve(
            DesktopHydraulicProductionPolicySelector.AuthoritativeDefaultPolicy,
            explicitKillRequested: true);
        Assert.Equal(2, killed.InitialCondition.Version);
        Assert.True(killed.ExplicitKillApplied);

        foreach (var (policy, version) in new[]
        {
            (DesktopHydraulicProductionPolicy.ExplicitCommittedState, 2),
            (DesktopHydraulicProductionPolicy.H29FourNodeCorrectedCommitCandidate, 3),
            (DesktopHydraulicProductionPolicy.I5RepairedFourNodeCorrectedCommit, 4),
            (DesktopHydraulicProductionPolicy.M10FinalExactV9QualifiedCandidate, 9),
        })
        {
            Assert.Equal(version, DesktopHydraulicProductionPolicySelector.Resolve(policy).InitialCondition.Version);
            Assert.Equal(version, DesktopIntegratedOperationsProductionProgram.ResolveScenario(policy).InitialCondition.Version);
        }

        var scenario = DesktopIntegratedOperationsProductionProgram.Scenario;
        Assert.Same(DesktopIntegratedOperationsProductionProgram.ExactV10ProductionScenario, scenario);
        Assert.Equal("integrated-normal-operations-training-r6-v10-production", scenario.ScenarioId);
        Assert.Equal(10, scenario.InitialCondition.Version);
        Assert.True(DesktopIntegratedOperationsProductionProgram.IsDesktopTrainingScenario(scenario.ScenarioId));
        Assert.Equal(scenario.ScenarioId, DesktopIntegratedOperationsProductionProgram.ResolveTrainingPlan(scenario.ScenarioId).ScenarioId);
    }

    [Fact]
    public void TrainingGuidance_AsksForSixMegawattsOnlyOnExactV10()
    {
        static PowerManoeuvringCheckCondition IncreasedLoad(ScenarioDefinition scenario)
            => DesktopIntegratedOperationsProductionProgram.ResolveProcedureGuidance(scenario.ScenarioId)
                .Checks.Single(static check => check.CheckId == "load-increased").Condition;

        Assert.Equal(
            PowerManoeuvringCheckCondition.DeclaredFieldTopLoadEstablished,
            IncreasedLoad(DesktopIntegratedOperationsProductionProgram.ExactV10ProductionScenario));
        Assert.Equal(
            PowerManoeuvringCheckCondition.IncreasedElectricalLoadEstablished,
            IncreasedLoad(DesktopIntegratedOperationsProductionProgram.M10FinalExactV9ProductionScenario));

        var v10 = DesktopFineLoadOperationsGuidance.Plan;
        Assert.Equal(PowerManoeuvringNormalShutdownProgram.Guidance.Steps.Select(static step => step.StepId), v10.Steps.Select(static step => step.StepId));
        Assert.DoesNotContain(v10.Steps, static step => step.Instruction.Contains("5 MWe request increments", StringComparison.Ordinal));
    }

    [Fact]
    public void LoadCommand_PublishesTheIncrementsOfTheLoadedVersion()
    {
        var v10 = new DesktopSustainedGenerationReferenceConsistentInitialConditionFactory().CreateRuntimeEngine();
        var generator = Assert.Single(v10.CreatePresentationSnapshot(ControlRoomRunState.Paused).Electrical.Generators);
        Assert.Equal(new GeneratorLoadCommandPresentation(10d, 0.1d, 6d, 0.2d, null), generator.LoadCommand);

        v10.QueueOperatorCommand(new ControlRoomCommand(
            ControlRoomCommandKind.GeneratorLoadRaise,
            generator.GeneratorId,
            ControlRoomCommandTargetKind.Generator));
        var during = Assert.Single(v10.Step(ControlRoomRunState.Running).Electrical.Generators);
        Assert.Equal(5.1d, during.LoadCommand!.TargetLoadMegawatts!.Value, 9);

        var v9 = new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory().CreateRuntimeEngine();
        Assert.Equal(
            new GeneratorLoadCommandPresentation(10d, 5d, 10d, null, null),
            Assert.Single(v9.CreatePresentationSnapshot(ControlRoomRunState.Paused).Electrical.Generators).LoadCommand);
    }

    [Fact]
    public void Mission565_IsNewAndLeavesTheHistoricalPacksUnchanged()
    {
        var pack = ProductionOperationalChallengePack.DeclaredFieldDemandFollowing;
        Assert.Equal("bounded-demand-following-5-6-5@1", pack.ExactId);
        Assert.Same(DesktopIntegratedOperationsProductionProgram.ExactV10ProductionScenario, pack.Scenario);
        Assert.Equal(
            new[] { "bounded-demand-following-5-10-5@2", "bounded-demand-following-5-10-5@3", "bounded-demand-following-5-6-5@1" },
            ProductionOperationalChallengePack.All.Select(static item => item.ExactId));

        var demand = pack.Challenge.ExternalDemandProfile!;
        Assert.Equal(5d, demand.Evaluate(0).DemandMegawatts);
        Assert.Equal(5.1d, demand.Evaluate(60 * StepsPerSecond).DemandMegawatts);
        Assert.Equal(6d, demand.Evaluate(330 * StepsPerSecond).DemandMegawatts);
        Assert.Equal(6d, demand.Evaluate((900 * StepsPerSecond) - 1).DemandMegawatts);
        Assert.Equal(5d, demand.Evaluate(1_170 * StepsPerSecond).DemandMegawatts);

        var latched = Assert.Single(pack.Challenge.RequiredObservations, static item => item.IsLatched);
        Assert.Equal("demand:six-mwe-reached", latched.ConditionId);
        foreach (var historical in InitialOperationalChallengePack.All.Concat(ProductionOperationalChallengePack.All).Where(item => item != pack))
        {
            Assert.DoesNotContain(historical.Challenge.RequiredObservations.Concat(historical.Challenge.CompletionConditions), static item => item.IsLatched);
        }
    }

    [Fact]
    public void Mission565_RaisingAndLoweringWithoutReachingSixDoesNotComplete()
    {
        var pack = ProductionOperationalChallengePack.DeclaredFieldDemandFollowing;
        var session = Load(pack.Scenario);
        using var tracker = ScenarioChallengeTracker.Attach(session, pack.Challenge, pack.ConditionEvaluator);
        session.CommandDispatcher.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.Run));
        Press(session, ControlRoomCommandKind.GeneratorLoadRaise);
        Advance(session, 2);
        Press(session, ControlRoomCommandKind.GeneratorLoadLower);
        Advance(session, 3);

        Assert.Equal(ChallengeLifecycleState.Active, tracker.Snapshot.State);
        Assert.True(Observation(tracker, "demand:raise-and-lower-actions-observed").IsSatisfied);
        Assert.True(Observation(tracker, "demand:return-from-six-to-five-mwe-stable").IsSatisfied);
        Assert.False(Observation(tracker, "demand:six-mwe-reached").IsSatisfied);
    }

    [Fact(Explicit = true)]
    [Trait("Category", "R6ExactV10Production")]
    public void ExactV10_DefaultPathIsHealthyAndIdenticalToTheQualifiedPlant()
    {
        var decision = DesktopHydraulicProductionPolicySelector.Resolve(DesktopHydraulicProductionPolicySelector.AuthoritativeDefaultPolicy);
        Assert.Equal(10, decision.InitialCondition.Version);
        var engine = DesktopHydraulicProductionPolicySelector.CreateFactory(decision).CreateRuntimeEngine();
        var qualified = DesktopSustainedGenerationInitialConditionFactory
            .CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(10d));

        var minimum = double.PositiveInfinity;
        var maximum = double.NegativeInfinity;
        for (var step = 1; step <= HealthSeconds * StepsPerSecond; step++)
        {
            var snapshot = engine.Step(ControlRoomRunState.Running);
            if (step <= DeterminismSteps)
            {
                Assert.Equal(
                    ControlRoomSnapshotFingerprint.Compute(qualified.Step(ControlRoomRunState.Running)),
                    ControlRoomSnapshotFingerprint.Compute(snapshot));
            }

            var generator = Assert.Single(snapshot.Electrical.Generators);
            var output = generator.ElectricalOutput.NumericValue ?? double.NaN;
            Assert.True(double.IsFinite(output) && generator.BreakerClosed && !snapshot.AnyTripActive, $"step {step}: output {output}");
            minimum = Math.Min(minimum, output);
            maximum = Math.Max(maximum, output);
        }

        Assert.InRange(minimum, 4.99d, 5.01d);
        Assert.InRange(maximum, 4.99d, 5.01d);
        Write("01-v10-production.summary.txt", FormattableString.Invariant(
            $"default=@{decision.InitialCondition.Version}; scenario={DesktopIntegratedOperationsProductionProgram.Scenario.ScenarioId}; seconds={HealthSeconds}; output={minimum:R}..{maximum:R} MWe; trips=0; selector-equals-qualified-plant={DeterminismSteps} steps; kill=@2; PASS"));
    }

    /// <summary>A player that only follows the published demand: one load command for each 0.1 MWe demand change.</summary>
    [Fact(Explicit = true)]
    [Trait("Category", "GameplayLong")]
    public void Mission565_IsCompletedByFollowingTheDemandWithTheLoadCommand()
    {
        var pack = ProductionOperationalChallengePack.DeclaredFieldDemandFollowing;
        var session = Load(pack.Scenario);
        using var source = new MissionPerformanceLiveSnapshotSource(session, pack, TrainingGuidanceMode.Guided);
        using var tracker = ScenarioChallengeTracker.Attach(session, pack.Challenge, pack.ConditionEvaluator);
        session.CommandDispatcher.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.Run));

        var report = new StringBuilder("second,demand_mwe,output_mwe,state\n");
        var followed = 5d;
        var peak = 0d;
        for (var second = 0; second < MissionLimitSeconds && tracker.Snapshot.State == ChallengeLifecycleState.Active; second++)
        {
            var demand = pack.Challenge.ExternalDemandProfile!.Evaluate(second * StepsPerSecond).DemandMegawatts;
            if (Math.Abs(demand - followed) > 0.05d)
            {
                Press(session, demand > followed ? ControlRoomCommandKind.GeneratorLoadRaise : ControlRoomCommandKind.GeneratorLoadLower);
                followed = demand;
            }

            Advance(session, 1);
            var output = session.Coordinator.Current.Electrical.GrossElectricalOutput.NumericValue ?? double.NaN;
            peak = Math.Max(peak, output);
            Assert.False(session.Coordinator.Current.AnyTripActive, $"trip at second {second}");
            if (second % 10 == 0)
            {
                report.Append(CultureInfo.InvariantCulture, $"{second},{demand:0.0},{output:0.0000},{tracker.Snapshot.State}\n");
            }
        }

        var end = tracker.Snapshot;
        report.Append(CultureInfo.InvariantCulture, $"end: {end.State} at step {end.TerminalLogicalStep}; six reached at step {Observation(tracker, "demand:six-mwe-reached").LogicalStep}; peak {peak:0.0000} MWe; score {source.Current.Score.FinalScore}\n");
        Write("02-mission-5-6-5.txt", report.ToString());

        Assert.Equal(ChallengeLifecycleState.Completed, end.State);
        Assert.InRange(end.TerminalLogicalStep!.Value, end.TargetWindowStartLogicalStep!.Value, end.TargetWindowEndLogicalStep!.Value);
        Assert.InRange(peak, 5.9d, 6.1d);
        Assert.True(source.Current.Score.FinalScore >= 90m, $"score {source.Current.Score.FinalScore}");
    }

    private static ScenarioSession Load(ScenarioDefinition scenario)
        => new ScenarioSessionFactory(new VersionedInitialConditionRegistry(new IVersionedInitialConditionFactory[]
        {
            new DesktopSustainedGenerationReferenceConsistentInitialConditionFactory(),
        })).Load(scenario);

    private static void Press(ScenarioSession session, ControlRoomCommandKind kind)
        => session.CommandDispatcher.Dispatch(new ControlRoomCommand(
            kind,
            Assert.Single(session.Coordinator.Current.Electrical.Generators).GeneratorId,
            ControlRoomCommandTargetKind.Generator));

    private static void Advance(ScenarioSession session, int seconds)
    {
        for (var second = 0; second < seconds; second++)
        {
            Assert.Equal(StepsPerSecond, session.Coordinator.AdvanceRunning(StepsPerSecond, publicationStride: StepsPerSecond).ExecutedStepCount);
        }
    }

    private static ChallengeConditionObservation Observation(ScenarioChallengeTracker tracker, string id)
        => tracker.Snapshot.Observations.Single(item => item.ConditionId == id);

    private static void Write(string name, string text)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NuclearReactorSimulator.sln")))
        {
            directory = directory.Parent;
        }

        var output = Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found."), "artifacts", "r6-v10-production");
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output, name), text.EndsWith('\n') ? text : text + "\n");
    }
}
