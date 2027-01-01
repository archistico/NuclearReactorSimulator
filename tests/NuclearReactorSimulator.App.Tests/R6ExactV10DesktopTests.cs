using NuclearReactorSimulator.App.Composition;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.Challenges.Packs;
using NuclearReactorSimulator.Application.Scenarios.Recording;
using NuclearReactorSimulator.Application.Scenarios.Training;
using Xunit;

namespace NuclearReactorSimulator.App.Tests;

/// <summary>R6 phase C seen from the desktop: new session, its texts, and save/reread of a new and of an earlier session.</summary>
public sealed class R6ExactV10DesktopTests
{
    [Fact]
    public void Desktop_DescribesTheCommandOfTheLoadedVersion()
    {
        var root = CompositionRoot.Create();
        var viewModel = root.MainWindowViewModel;
        try
        {
            Assert.Contains("LOAD ± moves the load target by 0.1 MWe per accepted press, up to 6 MWe", viewModel.GeneratorSetpointStepSummaryText, StringComparison.Ordinal);
            Assert.Contains("10 rpm", viewModel.GeneratorSetpointStepSummaryText, StringComparison.Ordinal);
            Assert.Equal("NO RAMP · MAX 6 MWe", viewModel.SelectedGeneratorLoadTargetText);

            Assert.Contains("REACTOR FOLLOWS THE LOAD", viewModel.StartupToPowerCommandPathText, StringComparison.Ordinal);
            Assert.DoesNotContain("CONTROL ROD WITHDRAW/HOLD", viewModel.StartupToPowerCommandPathText, StringComparison.Ordinal);
            Assert.Equal("ASSISTED", viewModel.ControlAuthorityText);

            var notified = new HashSet<string?>();
            viewModel.PropertyChanged += (_, change) => notified.Add(change.PropertyName);
            viewModel.RunCommand.Execute(null);
            notified.Clear();
            viewModel.GeneratorLoadRaiseCommand.Execute(null);
            _ = root.RuntimeCoordinator.AdvanceRunning(stepCount: 4, publicationStride: 1);
            Assert.Equal("5.1 MWe · MAX 6", viewModel.SelectedGeneratorLoadTargetText);
            Assert.Equal("SUPERVISORY", viewModel.ControlAuthorityText);
            Assert.Contains(nameof(viewModel.ControlAuthorityText), notified);
        }
        finally
        {
            viewModel.DetachRuntimeSubscriptions();
        }

        var historical = CompositionRoot.CreateMissionChallenge(ProductionOperationalChallengePack.BoundedDemandFollowing).MainWindowViewModel;
        try
        {
            Assert.Contains("LOAD ± changes requested electrical load by 5 MWe per accepted press.", historical.GeneratorSetpointStepSummaryText, StringComparison.Ordinal);
            Assert.Equal("NO RAMP · MAX 10 MWe", historical.SelectedGeneratorLoadTargetText);
        }
        finally
        {
            historical.DetachRuntimeSubscriptions();
        }
    }

    [Fact]
    public void NewSession_IsSavedAndRereadAsExactV10WithTheRampStillRunning()
        => SaveAndReread(
            CompositionRoot.Create(enableSessionRecording: true),
            DesktopIntegratedOperationsProductionProgram.ExactV10ProductionScenario.ScenarioId,
            "5.1 MWe · MAX 6");

    [Fact]
    public void ExactV9Session_IsRereadAsExactV9()
        => SaveAndReread(
            CompositionRoot.CreateMissionChallenge(ProductionOperationalChallengePack.BoundedDemandFollowing, enableSessionRecording: true),
            DesktopIntegratedOperationsProductionProgram.M10FinalExactV9ProductionScenario.ScenarioId,
            "NO RAMP · MAX 10 MWe");

    private static void SaveAndReread(ApplicationRoot root, string scenarioId, string loadTarget)
    {
        root.MainWindowViewModel.RunCommand.Execute(null);
        root.MainWindowViewModel.GeneratorLoadRaiseCommand.Execute(null);
        _ = root.RuntimeCoordinator.AdvanceRunning(stepCount: 200, publicationStride: 1);
        root.MainWindowViewModel.PauseCommand.Execute(null);
        var expected = ControlRoomSnapshotFingerprint.Compute(root.RuntimeCoordinator.Current);
        var archive = root.MainWindowViewModel.OperatorComputer.ExportSessionArchive();
        root.MainWindowViewModel.DetachRuntimeSubscriptions();

        Assert.Contains(scenarioId, archive, StringComparison.Ordinal);
        var restored = CompositionRoot.CreateFromSessionArchive(archive);
        try
        {
            Assert.Equal(200, restored.RuntimeCoordinator.Current.LogicalStep);
            Assert.Equal(expected, ControlRoomSnapshotFingerprint.Compute(restored.RuntimeCoordinator.Current));
            Assert.Equal(loadTarget, restored.MainWindowViewModel.SelectedGeneratorLoadTargetText);
        }
        finally
        {
            restored.MainWindowViewModel.DetachRuntimeSubscriptions();
        }
    }
}
