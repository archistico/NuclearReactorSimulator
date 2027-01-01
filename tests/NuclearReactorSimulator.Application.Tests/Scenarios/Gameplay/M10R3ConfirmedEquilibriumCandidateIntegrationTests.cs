using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Domain.Physics.Control;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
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

    /// <summary>Document 114: after a trip the exhaust steam stops condensing at the saturation pressure of the 20 C coolant, 2.34 kPa.</summary>
    [Fact]
    public void Candidate_SurvivesGeneratorTripWithAPhysicalCondenserPressure()
    {
        var engine = CreateCandidate();
        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorTrip));
        var lowest = double.PositiveInfinity;
        for (var step = 1; step <= 6_000; step++)
        {
            engine.Step(ControlRoomRunState.Running);
            lowest = Math.Min(lowest, engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.CandidatePlant.GetFluidNode("exhaust").Pressure.Pascals);
        }

        Assert.InRange(lowest, 2_300d, 4_000d);
    }

    /// <summary>Document 115: impatient presses only move the target, which stops at 6 MWe; load and reactor rise together at 0.2 MWe a minute.</summary>
    [Fact]
    public void Candidate_TurnsImpatientLoadCommandsIntoOneSlowCommonRamp()
    {
        var engine = CreateCandidate();
        for (var press = 0; press < 15; press++)
        {
            Load(engine, ControlRoomCommandKind.GeneratorLoadRaise);
        }

        Assert.Equal(6_000_000d, engine.LoadTargetWatts!.Value, 3);
        Run(engine, 3_000);
        Assert.Equal(5.1d, RequestedMegawatts(engine), 9);
        Assert.Equal(5.1d * 6.782505d, engine.PersistentInputs.ReactorPrimaryInputs.Controllers.Controllers.Single(static input => input.ControllerId == "power-control").Setpoint / 1e6, 6);

        Load(engine, ControlRoomCommandKind.GeneratorLoadLower);
        Assert.Equal(5_900_000d, engine.LoadTargetWatts!.Value, 3);

        // Any explicit choice of the operator leaves the load where the ramp has brought it.
        engine.RequestPlantControlAuthority(PlantControlAuthorityMode.Manual);
        Assert.Null(engine.LoadTargetWatts);
        Run(engine, 500);
        Assert.Equal(5.1d, RequestedMegawatts(engine), 9);
    }

    [Fact]
    public void Candidate_InManualMovesOnlyTheLoad()
    {
        var engine = CreateCandidate();
        engine.RequestPlantControlAuthority(PlantControlAuthorityMode.Manual);
        Run(engine, 1);
        Load(engine, ControlRoomCommandKind.GeneratorLoadRaise);
        Run(engine, 3_100);

        Assert.Null(engine.LoadTargetWatts);
        Assert.Equal(5.1d, RequestedMegawatts(engine), 9);
        Assert.Equal(PlantControlAuthorityMode.Manual, engine.CreateAutomationSnapshot().EffectiveAuthority);
        Assert.Equal(ControllerMode.Manual, engine.PersistentInputs.ReactorPrimaryInputs.Controllers.Controllers.Single(static input => input.ControllerId == "power-control").Mode);
    }

    [Fact]
    public void Candidate_AfterATripStopsTheRampAndChangesTheRequestAtOnce()
    {
        var engine = CreateCandidate();
        Load(engine, ControlRoomCommandKind.GeneratorLoadRaise);
        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorTrip));
        Run(engine, 2);
        Assert.Null(engine.LoadTargetWatts);

        var before = RequestedMegawatts(engine);
        Load(engine, ControlRoomCommandKind.GeneratorLoadLower);
        Assert.Equal(before - 0.1d, RequestedMegawatts(engine), 9);
    }

    /// <summary>Document 115: the stopped pump trips the reactor and the flow settles near zero without work for the hydraulic corrector.</summary>
    [Fact]
    public void Candidate_ScramsAndStaysCalmWhenTheMainPumpStops()
    {
        var engine = CreateCandidate();
        Run(engine, 100);
        Assert.False(engine.LatestCanonicalSnapshot.Control.ProtectedControl.Protection.ReactorScramActive);

        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.MainCirculationPumpStop, "pump", ControlRoomCommandTargetKind.Pump));
        Run(engine, 5);
        Assert.True(engine.LatestCanonicalSnapshot.Control.ProtectedControl.Protection.ReactorScramActive);
        Run(engine, 100);
        for (var step = 0; step < 900; step++)
        {
            Run(engine, 1);
            var primary = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle.PrimaryCircuit;
            Assert.InRange(primary.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond, -2d, 2d);
            Assert.False(primary.HydraulicNumerics.FourNodeBranchContinuity!.ShadowCorrectionEvaluated);
        }
    }

    [Fact]
    public void Candidate_RejectsStepsThatDoNotDivideThePreconditioning()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () =>
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.Zero));
        Assert.Throws<ArgumentException>(static () =>
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(3d)));
    }

    private static void Load(IntegratedAutomaticOperationRuntimeEngine engine, ControlRoomCommandKind kind)
        => engine.QueueOperatorCommand(new ControlRoomCommand(kind, "generator", ControlRoomCommandTargetKind.Generator));

    private static void Run(IntegratedAutomaticOperationRuntimeEngine engine, int steps)
    {
        for (var step = 0; step < steps; step++)
        {
            engine.Step(ControlRoomRunState.Running);
        }
    }

    private static double RequestedMegawatts(IntegratedAutomaticOperationRuntimeEngine engine)
        => Assert.Single(engine.PersistentInputs.PlantInputs.GeneratorGridInputs.GeneratorInputs).RequestedElectricalPower.Megawatts;

    private static IntegratedAutomaticOperationRuntimeEngine CreateCandidate() =>
        Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep));
}
