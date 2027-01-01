using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Turbine;
using NuclearReactorSimulator.Simulation.Physics.Control.Protection;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Training;

/// <summary>Document 127: the opt-in candidate with the cone law. These are integration checks, not its qualification.</summary>
public sealed class ConeLawTurbineCandidateTests
{
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);

    [Fact]
    public void Candidate_ChangesOnlyTheTurbineLawAndTheTwoSteamMassesBeforeTheTurbine()
    {
        var current = Current();
        var candidate = Candidate();

        Assert.Null(Stage(current).ConeLaw);
        Assert.NotNull(Stage(current).ExpansionResistance);
        Assert.Null(Stage(candidate).ExpansionResistance);
        Assert.Equal(2d, Stage(candidate).ConeLaw!.MaximumAdmissionFlowRatio);
        foreach (var before in current.CurrentState.PlantState.PlantState.FluidNodes)
        {
            var after = candidate.CurrentState.PlantState.PlantState.GetFluidNode(before.Id);
            var scale = before.Id is "control-out" or "turbine-inlet" ? 0.1d : 1d;
            Assert.Equal(before.Volume.CubicMetres * scale, after.Volume.CubicMetres, 9);
            Assert.InRange(after.Mass.Kilograms / (before.Mass.Kilograms * scale), 1d - 1e-6d, 1d + 1e-6d);
            Assert.InRange(after.Pressure.Pascals / before.Pressure.Pascals, 1d - 1e-6d, 1d + 1e-6d);
        }
    }

    [Fact]
    public void Candidate_StaysAtTheSameFiveMegawattPoint()
    {
        var candidate = Candidate();
        var start = candidate.CurrentState.PlantState.PlantState;
        for (var step = 0; step < 2_000; step++)
        {
            candidate.Step(ControlRoomRunState.Running);
            Assert.InRange(Cycle(candidate).Generators.Single().ElectricalOutputPower.Megawatts, 5d - 1e-5d, 5d + 1e-5d);
        }

        var inlet = candidate.CurrentState.PlantState.PlantState.GetFluidNode("turbine-inlet");
        Assert.InRange(inlet.Pressure.Pascals / start.GetFluidNode("turbine-inlet").Pressure.Pascals, 1d - 1e-5d, 1d + 1e-5d);
    }

    [Fact]
    public void Candidate_StoredSteamDoesNotTripTheTurbineWhenTheBreakerOpens()
    {
        var candidate = Candidate();
        candidate.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorBreakerOpen, Cycle(candidate).Generators.Single().BreakerId, ControlRoomCommandTargetKind.Breaker));
        var fastest = 0d;
        for (var step = 0; step < 1_500; step++)
        {
            candidate.Step(ControlRoomRunState.Running);
            fastest = Math.Max(fastest, Cycle(candidate).TurbineExpansion.Rotors.Single().FinalAngularSpeed.RevolutionsPerMinute);
        }

        Assert.InRange(fastest, 3_010d, 3_150d);
        Assert.False(Control(candidate).Protection.TurbineTripActive);
    }

    [Fact]
    public void Candidate_IsNotTheDesktopDefault()
    {
        var decision = DesktopHydraulicProductionPolicySelector.Resolve(DesktopHydraulicProductionPolicySelector.AuthoritativeDefaultPolicy);

        Assert.Equal(10, decision.InitialCondition.Version);
        Assert.Null(Stage(Typed(DesktopHydraulicProductionPolicySelector.CreateFactory(decision).CreateRuntimeEngine())).ConeLaw);
    }

    private static TurbineStageGroupDefinition Stage(IntegratedAutomaticOperationRuntimeEngine engine) => Assert.Single(Cycle(engine).TurbineExpansion.Definition.StageGroups);

    private static ProtectedAutomaticControlSnapshot Control(IntegratedAutomaticOperationRuntimeEngine engine) => engine.LatestCanonicalSnapshot.Control.ProtectedControl;

    private static Simulation.Physics.TurbineIsland.Integration.IntegratedSecondaryCycleSnapshot Cycle(IntegratedAutomaticOperationRuntimeEngine engine) => Control(engine).FullPlant.IntegratedCycle;

    private static IntegratedAutomaticOperationRuntimeEngine Current() => Typed(DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep));

    private static IntegratedAutomaticOperationRuntimeEngine Candidate() => Typed(DesktopSustainedGenerationInitialConditionFactory.CreateConeLawTurbineCandidateRuntimeEngine(RuntimeStep));

    private static IntegratedAutomaticOperationRuntimeEngine Typed(IControlRoomRuntimeEngine engine) => Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(engine);
}
