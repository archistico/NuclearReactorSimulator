using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.Application.Scenarios.Training;

/// <summary>
/// Exact-v10 desktop plant: the C4 equilibrium on the reference-consistent water/steam closure, with the coordinated
/// 0.1 MWe load command. Qualified at 5 MWe and for the 5 to 6 MWe field (contracts 118-122, review 123) and activated
/// as the desktop default by ADR 0220. Exact versions 2 to 9 are unchanged.
/// </summary>
public sealed class DesktopSustainedGenerationReferenceConsistentInitialConditionFactory : IVersionedInitialConditionFactory
{
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);

    public static InitialConditionReference Reference { get; } = new("integrated-operations-desktop-stable", 10);

    public InitialConditionDescriptor Descriptor { get; } = new(
        Reference,
        "Integrated Operations Sustained Generation Runtime v10 — Reference-Consistent Equilibrium",
        "Desktop plant on the reference-consistent tabulated water/steam closure, at its confirmed 5 MWe equilibrium. The load command moves a target by 0.1 MWe and reactor and turbine reach it together at 0.2 MWe per minute. The declared field is 5 to 6 MWe; 6 MWe is the highest load a command can request.");

    public IControlRoomRuntimeEngine CreateRuntimeEngine()
        => DesktopSustainedGenerationInitialConditionFactory
            .CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep);
}
