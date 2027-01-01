using NuclearReactorSimulator.Application.Scenarios;
using NuclearReactorSimulator.Application.Scenarios.Challenges;
using NuclearReactorSimulator.Application.Scenarios.Challenges.Demand;
using NuclearReactorSimulator.Application.Scenarios.Challenges.Scoring;
using NuclearReactorSimulator.Application.Scenarios.Training;

namespace NuclearReactorSimulator.Application.Scenarios.Challenges.Packs;

/// <summary>
/// Production-safe exact challenge bindings introduced after integrated validation exposed that the historical @1
/// power-manoeuvring seed still uses the pre-I.5 thermodynamic/hydraulic runtime. Historical packs remain immutable
/// and replayable; these exact versions change only the composed scenario/initial-condition identity.
/// </summary>
public static class ProductionOperationalChallengePack
{
    /// <summary>
    /// Historical production pack introduced against the I.5 exact-v4 production scenario. It remains immutable and
    /// replayable after M10 Final exact-v9 activation.
    /// </summary>
    public static OperationalChallengePackDefinition BoundedDemandFollowingV2 { get; } = RebindToProductionScenario(
        InitialOperationalChallengePack.BoundedDemandFollowing,
        DesktopIntegratedOperationsProductionProgram.RepairedProductionScenario);

    /// <summary>
    /// Historical production pack rebound to the M10 Final exact-v9 production scenario. Version 3 changes
    /// only the exact composed scenario identity; challenge semantics, scoring and external-demand profile are retained.
    /// </summary>
    public static OperationalChallengePackDefinition BoundedDemandFollowing { get; } = RebindToProductionScenario(
        BoundedDemandFollowingV2,
        DesktopIntegratedOperationsProductionProgram.M10FinalExactV9ProductionScenario);

    /// <summary>
    /// Current production pack on the exact-v10 desktop plant, inside its declared 5 to 6 MWe field. Unlike the historical
    /// 5-10-5 packs it completes only if the output really reached 6 MWe. Each demand change is worth one load command.
    /// </summary>
    public static OperationalChallengePackDefinition DeclaredFieldDemandFollowing { get; } = CreateDeclaredFieldDemandFollowing();

    public static IReadOnlyList<OperationalChallengePackDefinition> All { get; } = new[]
    {
        BoundedDemandFollowingV2,
        BoundedDemandFollowing,
        DeclaredFieldDemandFollowing,
    };

    private static OperationalChallengePackDefinition CreateDeclaredFieldDemandFollowing()
    {
        const string id = "bounded-demand-following-5-6-5";
        const long stepsPerSecond = 100;
        const int changes = 10;
        var historical = InitialOperationalChallengePack.BoundedDemandFollowing;
        var scenario = DesktopIntegratedOperationsProductionProgram.ExactV10ProductionScenario;

        // One 0.1 MWe change every 30 s: up from 60 s to 330 s, six megawatts until 900 s, back to five at 1,170 s.
        var demand = new List<ExternalEnergyDemandControlPoint> { new(0, 5d) };
        demand.AddRange(Enumerable.Range(1, changes).Select(index =>
            new ExternalEnergyDemandControlPoint((60 + ((index - 1) * 30)) * stepsPerSecond, (50 + index) / 10d)));
        demand.AddRange(Enumerable.Range(1, changes).Select(index =>
            new ExternalEnergyDemandControlPoint((900 + ((index - 1) * 30)) * stepsPerSecond, (60 - index) / 10d)));

        return new OperationalChallengePackDefinition(
            id,
            1,
            scenario,
            new ChallengeDefinition(
                id,
                1,
                scenario.ScenarioId,
                historical.Challenge.ObjectiveId,
                "Follow a Bounded 5→6→5 MWe Demand Profile",
                "Follow a slow external demand reference from 5 to 6 MWe and back through the 0.1 MWe load command. The output must really reach 6 MWe before it returns to 5. External demand remains training evidence and never writes generator requested load.",
                historical.Challenge.ActivationCondition,
                new[]
                {
                    historical.Challenge.RequiredObservations.Single(),
                    new ChallengeConditionDefinition("demand:six-mwe-reached", "6 MWe reached", "Gross output has reached the 5.9 to 6.1 MWe band with synchronous-speed stability, closed breaker and no trip. Reaching it once is enough.", isLatched: true),
                },
                new[] { new ChallengeConditionDefinition("demand:return-from-six-to-five-mwe-stable", "Return to stable 5 MWe operation", "Gross output is in the 4.9 to 5.1 MWe band with synchronous-speed stability, closed breaker and no trip.") },
                historical.Challenge.FailureConditions,
                new ChallengeLogicalTimeContract(0, 1_080 * stepsPerSecond, 1_500 * stepsPerSecond, null),
                historical.Challenge.AssistancePolicy,
                ExternalEnergyDemandProfileDefinition.Piecewise("bounded-demand-5-6-5", 1, 0d, 6d, demand, exposeNextScheduledChange: true)),
            historical.ConditionEvaluator,
            StandardChallengeScoringPolicies.DemandFollowingV1,
            historical.ScoreEvidenceBindings);
    }

    private static OperationalChallengePackDefinition RebindToProductionScenario(
        OperationalChallengePackDefinition historical,
        ScenarioDefinition scenario)
    {
        ArgumentNullException.ThrowIfNull(historical);
        ArgumentNullException.ThrowIfNull(scenario);

        var source = historical.Challenge;
        var challenge = new ChallengeDefinition(
            source.ChallengeId,
            source.Version + 1,
            scenario.ScenarioId,
            source.ObjectiveId,
            source.Title,
            source.Description,
            source.ActivationCondition,
            source.RequiredObservations,
            source.CompletionConditions,
            source.FailureConditions,
            source.LogicalTime,
            source.AssistancePolicy,
            source.ExternalDemandProfile);

        return new OperationalChallengePackDefinition(
            historical.PackId,
            historical.Version + 1,
            scenario,
            challenge,
            historical.ConditionEvaluator,
            historical.ScoringPolicy,
            historical.ScoreEvidenceBindings);
    }
}
