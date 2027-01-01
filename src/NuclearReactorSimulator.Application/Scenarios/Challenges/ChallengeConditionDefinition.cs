namespace NuclearReactorSimulator.Application.Scenarios.Challenges;

/// <summary>
/// Authored reference to one deterministic challenge condition. The definition describes intent; a scenario-owned
/// evaluator resolves it only from immutable snapshots and accepted operator-action history.
/// </summary>
public sealed record ChallengeConditionDefinition
{
    public ChallengeConditionDefinition(string conditionId, string title, string description, bool isLatched = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(conditionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ConditionId = conditionId.Trim();
        Title = title.Trim();
        Description = description.Trim();
        IsLatched = isLatched;
    }

    public string ConditionId { get; }
    public string Title { get; }
    public string Description { get; }

    /// <summary>
    /// True when reaching the condition once is enough: the tracker keeps the first satisfied observation until an explicit
    /// reset. Needed for an intermediate goal, such as a peak load, that no longer holds when the challenge completes.
    /// </summary>
    public bool IsLatched { get; }
}
