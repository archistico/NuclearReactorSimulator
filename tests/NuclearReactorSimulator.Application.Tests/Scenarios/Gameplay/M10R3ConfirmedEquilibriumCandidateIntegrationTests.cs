using System.Globalization;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Simulation.Plant;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// The opt-in candidate built from the equilibrium of trial 103. These tests check health, official
/// ranges, residuals and one load command. The starting point is compared with trial 103 by the R3 qualification, which also holds 120 s.
/// </summary>
public sealed class M10R3ConfirmedEquilibriumCandidateIntegrationTests
{
    private const int RunningSteps = 100;
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);

    [Fact]
    public void Candidate_KeepsHundredRunningStepsHealthyStationaryAndInsideOfficialRanges()
    {
        var harness = new R3HFeasibilityHarness();
        var engine = CreateCandidate();
        var previous = harness.Observe("post-seed", engine, harness.Evaluate(new double[24]).Raw).Nodes;

        for (var step = 1; step <= RunningSteps; step++)
        {
            engine.Step(ControlRoomRunState.Running);
            var observation = harness.Observe(step.ToString(CultureInfo.InvariantCulture), engine, previous);
            Assert.True(observation.Healthy, $"Unhealthy at step {step}");
            Assert.True(observation.InEnvelope, $"Outside the official ranges at step {step}");
            if (R3HFeasibilityHarness.Checkpoints.Contains(step))
            {
                Assert.All(observation.ScaledResiduals, residual => Assert.InRange(Math.Abs(residual), 0d, 1d));
            }

            previous = observation.Nodes;
        }
    }

    /// <summary>Document 108: one load command is 0.1 MWe and the turbine follows it without losing step with the grid.</summary>
    [Fact]
    public void Candidate_FollowsOneFineLoadCommandInStepWithTheGrid()
    {
        var engine = CreateCandidate();
        var generator = Assert.Single(engine.CreatePresentationSnapshot(ControlRoomRunState.Paused).Electrical.Generators);
        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadRaise, generator.GeneratorId, ControlRoomCommandTargetKind.Generator));
        for (var step = 1; step <= 3_000; step++)
        {
            engine.Step(ControlRoomRunState.Running);
            var cycle = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle;
            var phase = Assert.Single(cycle.Generators).FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians;
            Assert.InRange(Math.Abs(Math.IEEERemainder(phase, 2d * Math.PI)), 0d, 0.5d);
        }

        var output = Assert.Single(engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle.Generators);
        Assert.Equal(5.1d, output.RequestedElectricalPower.Megawatts, 9);
        Assert.InRange(output.ElectricalOutputPower.Megawatts, 5.05d, 5.15d);
    }

    [Fact]
    public void Candidate_RejectsStepsThatDoNotDivideThePreconditioning()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () =>
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.Zero));
        Assert.Throws<ArgumentException>(static () =>
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(3d)));
    }

    private static IntegratedAutomaticOperationRuntimeEngine CreateCandidate() =>
        Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep));
}
