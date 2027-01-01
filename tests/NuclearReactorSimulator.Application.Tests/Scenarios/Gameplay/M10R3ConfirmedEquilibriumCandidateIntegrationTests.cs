using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Simulation.Plant;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// The opt-in candidate built from the equilibrium of trial 103. The ordinary test checks health, official
/// ranges and residuals; the explicit one requires the exact states of trial 103, which hold on the host that measured them.
/// Neither is the 120 s R3 qualification.
/// </summary>
public sealed class M10R3ConfirmedEquilibriumCandidateIntegrationTests
{
    private const int RunningSteps = 100;
    private const string Evidence = "eng/frozen-evidence/r3-balanced-equilibrium103/run-1.jsonl.gz";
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

    [Fact]
    public void Candidate_RejectsStepsThatDoNotDivideThePreconditioning()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () =>
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.Zero));
        Assert.Throws<ArgumentException>(static () =>
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(3d)));
    }

    [Fact(Explicit = true)]
    public void Candidate_ReproducesEveryStateOfTheConfirmation()
    {
        var expected = ReadExpected();
        Assert.Equal(RunningSteps + 1, expected.Count);
        var engine = CreateCandidate();
        Assert.Equal(expected[0], R3HFeasibilityHarness.Hash(R3HFeasibilityHarness.StateJson(engine)));
        for (var step = 1; step <= RunningSteps; step++)
        {
            engine.Step(ControlRoomRunState.Running);
            Assert.Equal((step, expected[step]), (step, R3HFeasibilityHarness.Hash(R3HFeasibilityHarness.StateJson(engine))));
        }
    }

    private static IntegratedAutomaticOperationRuntimeEngine CreateCandidate() =>
        Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(
            DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep));

    /// <summary>State hashes of the post-seed checkpoint and of Running steps 1 to 100.</summary>
    private static List<string> ReadExpected()
    {
        using var file = File.OpenRead(Path.Combine(R3HFeasibilityHarness.Root, Evidence));
        using var reader = new StreamReader(new GZipStream(file, CompressionMode.Decompress));
        List<string> hashes = [];
        while (reader.ReadLine() is { } line)
        {
            using var document = JsonDocument.Parse(line);
            if (document.RootElement.GetProperty("Step").GetInt32() >= 0)
            {
                hashes.Add(document.RootElement.GetProperty("StateSha256").GetString()!);
            }
        }

        return hashes;
    }
}
