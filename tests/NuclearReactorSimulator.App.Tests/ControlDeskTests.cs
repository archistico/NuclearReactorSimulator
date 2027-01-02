using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.App.Composition;
using NuclearReactorSimulator.App.ControlDesk;
using NuclearReactorSimulator.App.ViewModels;
using NuclearReactorSimulator.Application;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.OperatorComputer;
using NuclearReactorSimulator.Application.Scenarios.Challenges.Packs;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(NuclearReactorSimulator.App.Tests.ControlDeskTests))]

namespace NuclearReactorSimulator.App.Tests;

/// <summary>The new control desk: it shows what the plant publishes and sends the same requests as the previous window.</summary>
public sealed class ControlDeskTests
{
    [Fact]
    public void Reading_MissingValueNeverBecomesAZero()
    {
        var reading = DeskReading.From(ControlRoomValueSnapshot.Unavailable("MPa"), 0d, 10d);

        Assert.Equal("--", reading.Text);
        Assert.False(reading.IsAvailable);
        Assert.Equal(SignalQuality.Unavailable, reading.Quality);
        Assert.Equal(reading, DeskReading.From(null, 0d, 10d));
    }

    [Theory]
    [InlineData(0d, 120d, 0d, 120d, 13)]
    [InlineData(0d, 28d, 0d, 30d, 7)]
    [InlineData(0d, 40.7d, 0d, 45d, 10)]
    [InlineData(-10d, 10d, -10d, 10d, 11)]
    [InlineData(0d, 1d, 0d, 1d, 11)]
    public void Scale_IsWidenedToRoundNumbers(double minimum, double maximum, double expectedMinimum, double expectedMaximum, int ticks)
    {
        var scale = DeskReading.RoundScale(minimum, maximum);

        Assert.Equal(expectedMinimum, scale.Minimum, 9);
        Assert.Equal(expectedMaximum, scale.Maximum, 9);
        Assert.Equal(ticks, scale.MajorTicks);
    }

    [Fact]
    public void Startup_OpensTheDeskOnlyOnRequest()
    {
        Assert.False(ControlDeskStartup.IsRequested([]));
        Assert.True(ControlDeskStartup.IsRequested(["--nuova-interfaccia"]));
    }

    [Fact]
    public void Primary_ShowsThePublishedPlantValues()
    {
        var root = CompositionRoot.Create();
        using var desk = new ControlDeskViewModel(root.MainWindowViewModel, root.RuntimeCoordinator, root.RuntimeCoordinator.StepDuration);
        desk.Select(ControlDeskScreen.Primary);
        root.RuntimeCoordinator.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.SingleStep));
        var plant = root.RuntimeCoordinator.Current.PrimaryCircuit;

        Assert.Equal(plant.SteamDrums[0].Pressure.NumericValue, desk.Primary.DrumPressure.Value);
        Assert.Equal(plant.Pumps[0].MassFlow.ValueText, desk.Primary.PumpFlow.Text);
        Assert.Equal(EquipmentState.Running, desk.Primary.Pump.State);
        Assert.Equal(10d, desk.Primary.DrumLevel.LevelLimits!.LowLowLimit!.Value, 9);
        Assert.Equal(25d, desk.Primary.DrumLevel.LevelLimits.LowLimit!.Value, 9);
        Assert.Equal("00:00:00", desk.Frame.TimeText);
    }

    [Fact]
    public void Commands_SendTheSameRequestsAsThePreviousWindow()
    {
        var (desk, plant, dispatcher) = CreateDesk();
        using var disposable = desk;
        (ICommand Desk, ICommand Previous)[] pairs =
        [
            (desk.RunCommand, plant.RunCommand),
            (desk.PauseCommand, plant.PauseCommand),
            (desk.SingleStepCommand, plant.SingleStepCommand),
            (desk.ScramCommand, plant.ReactorScramCommand),
            (desk.ProtectionResetCommand, plant.ProtectionResetCommand),
            (desk.RodInsertCommand, plant.RodInsertCommand),
            (desk.RodHoldCommand, plant.RodHoldCommand),
            (desk.RodWithdrawCommand, plant.RodWithdrawCommand),
            (desk.PumpStartCommand, plant.PumpStartCommand),
            (desk.PumpStopCommand, plant.PumpStopCommand),
            (desk.TurbineTripCommand, plant.TurbineTripCommand),
            (desk.GeneratorTripCommand, plant.GeneratorTripCommand),
            (desk.BreakerCloseCommand, plant.GeneratorBreakerCloseCommand),
            (desk.BreakerOpenCommand, plant.GeneratorBreakerOpenCommand),
            (desk.SpeedRaiseCommand, plant.TurbineSpeedRaiseCommand),
            (desk.SpeedLowerCommand, plant.TurbineSpeedLowerCommand),
            (desk.LoadRaiseCommand, plant.GeneratorLoadRaiseCommand),
            (desk.LoadLowerCommand, plant.GeneratorLoadLowerCommand),
            (desk.AcknowledgeCommand, plant.AlarmAcknowledgeCommand),
            (desk.AlarmResetCommand, plant.AlarmResetCommand),
            (desk.AcknowledgeAllCommand, plant.AlarmAcknowledgeAllCommand),
            (desk.AlarmResetAllCommand, plant.AlarmResetAllCommand),
            (desk.StopValveOpenCommand, plant.TurbineStopValveOpenCommand),
            (desk.StopValveCloseCommand, plant.TurbineStopValveCloseCommand),
            (desk.AdmissionValveOpenCommand, plant.TurbineAdmissionValveOpenCommand),
            (desk.AdmissionValveCloseCommand, plant.TurbineAdmissionValveCloseCommand),
            (desk.ControlValveManualCommand, plant.TurbineControlValveManualModeCommand),
            (desk.ControlValveAutomaticCommand, plant.TurbineControlValveAutomaticModeCommand),
            (desk.ControlValveConfirmCommand, plant.ApplyTurbineControlValveManualDemandCommand),
        ];

        var kinds = new HashSet<ControlRoomCommandKind>();
        foreach (var (fromDesk, fromPrevious) in pairs)
        {
            dispatcher.Commands.Clear();
            fromDesk.Execute(null);
            fromPrevious.Execute(null);
            Assert.Equal(2, dispatcher.Commands.Count);
            Assert.Equal(dispatcher.Commands[1], dispatcher.Commands[0]);
            kinds.Add(dispatcher.Commands[0].Kind);
        }

        // Nothing the plant accepts is left without a place on the desk.
        Assert.Equal(Enum.GetValues<ControlRoomCommandKind>().Order(), kinds.Order());
    }

    [Fact]
    public void Load_ConfirmationIsMadeOfExistingStepsAndStopsWhenRefused()
    {
        var (desk, _, dispatcher) = CreateDesk();
        using var disposable = desk;
        desk.Select(ControlDeskScreen.Grid);

        desk.ChooseLoad(5.3d);
        Assert.Empty(dispatcher.Commands);
        desk.LoadConfirmCommand.Execute(null);
        Assert.Equal(3, dispatcher.Commands.Count);
        Assert.All(dispatcher.Commands, static command => Assert.Equal(ControlRoomCommandKind.GeneratorLoadRaise, command.Kind));

        // Until the plant publishes the new target a second confirmation would count the same steps twice.
        desk.LoadConfirmCommand.Execute(null);
        Assert.Equal(3, dispatcher.Commands.Count);

        var (refused, _, refusing) = CreateDesk(refuse: true);
        using var other = refused;
        refused.Select(ControlDeskScreen.Grid);
        refused.ChooseLoad(5.3d);
        refused.LoadConfirmCommand.Execute(null);
        Assert.Equal(1, refusing.Attempts);
        Assert.True(refused.IsMessageFault);
    }

    [Fact]
    public void ValveKnob_SendsNothingUntilConfirmed()
    {
        var (desk, _, dispatcher) = CreateDesk();
        using var disposable = desk;

        desk.ChooseControlValvePosition(42d);
        Assert.Empty(dispatcher.Commands);
        desk.ControlValveConfirmCommand.Execute(null);
        Assert.Equal(ControlRoomCommandKind.TurbineControlValveManualDemandSet, Assert.Single(dispatcher.Commands).Kind);
    }

    [Fact]
    public void Alarms_FollowThePlantAndTheChosenTile()
    {
        var root = CompositionRoot.Create();
        using var desk = new ControlDeskViewModel(root.MainWindowViewModel, root.RuntimeCoordinator, root.RuntimeCoordinator.StepDuration);
        desk.Select(ControlDeskScreen.Alarms);
        Assert.Equal("NESSUNO", desk.Alarms.FirstText);

        desk.ScramCommand.Execute(null);
        Step(root, 20);
        var scram = desk.AlarmTiles.Single(static tile => tile.State!.AlarmId == "scram-active");
        Assert.True(scram.State!.IsActive);
        Assert.False(scram.State.IsAcknowledged);
        Assert.Equal("SCRAM ATTIVO", desk.Alarms.FirstText);
        Assert.True(desk.Alarms.CanAcknowledgeAll);

        desk.ChooseAlarm(scram);
        Assert.Same(scram, desk.AlarmTiles.Single(static tile => tile.IsSelected));
        desk.AcknowledgeCommand.Execute(null);
        Step(root, 1);
        Assert.True(scram.State.IsAcknowledged);
        Assert.True(scram.State.IsActive);
    }

    [Fact]
    public void Signals_AreRecordedAlsoFromAnotherScreenAndKeepMissingValuesMissing()
    {
        var root = CompositionRoot.Create();
        using var desk = new ControlDeskViewModel(root.MainWindowViewModel, root.RuntimeCoordinator, root.RuntimeCoordinator.StepDuration);
        var steps = (int)Math.Round(5d / root.RuntimeCoordinator.StepDuration!.Value.TotalSeconds);
        Step(root, steps);

        Assert.Equal(11, desk.Recorder.Samples.Count);
        Assert.Equal(5d, desk.Recorder.Samples.Last().Seconds, 6);
        Assert.All(desk.Recorder.Samples.Last().Values, static value => Assert.True(value.IsAvailable));

        var empty = new SignalRecorder(TimeSpan.FromSeconds(0.01d));
        empty.Observe(ControlRoomSnapshot.ShellOnly);
        Assert.Empty(empty.Samples);
        Assert.All(SignalRecorder.Read(ControlRoomSnapshot.ShellOnly), static value => Assert.Equal("--", value.Text));
    }

    [Fact]
    public void Mission_ShowsTheChallengeInItalianAndOpensTheScreenOfAnEvent()
    {
        foreach (var pack in InitialOperationalChallengePack.All.Concat(ProductionOperationalChallengePack.All))
        {
            var title = CompositionRoot.CreateMissionChallenge(pack).MainWindowViewModel.MissionPerformance.Snapshot!.ObjectiveTitle;
            Assert.True(MissionDesk.HasObjective(title), $"{pack.ExactId}: {title}");
        }

        var root = CompositionRoot.CreateMissionChallenge(ProductionOperationalChallengePack.All[0]);
        using var desk = new ControlDeskViewModel(root.MainWindowViewModel, root.RuntimeCoordinator, root.RuntimeCoordinator.StepDuration);
        desk.Select(ControlDeskScreen.Mission);
        Step(root, 20);
        Assert.True(desk.Mission.HasMission);
        Assert.Equal("IN CORSO", desk.Mission.StateText);

        desk.ScramCommand.Execute(null);
        Step(root, 20);
        Assert.True(desk.Mission.IsFailed);
        var alarm = desk.Mission.Timeline.ToList().FindIndex(static item => MissionDesk.ScreenOf(item) is not null);
        Assert.True(alarm >= 0);
        desk.ClickEventRow(alarm + 2);
        Assert.True(desk.CanOpenEvent);
        desk.OpenEventCommand.Execute(null);
        Assert.NotEqual(ControlDeskScreen.Mission, desk.Selected.Screen);
    }

    [Fact]
    public void Computer_TranslatesEveryTextOfTheDesktopScenario()
    {
        var root = CompositionRoot.Create();
        using var desk = new ControlDeskViewModel(root.MainWindowViewModel, root.RuntimeCoordinator, root.RuntimeCoordinator.StepDuration);
        Step(root, 1);
        var snapshot = root.MainWindowViewModel.OperatorComputer.Snapshot;

        Assert.True(ComputerText.HasTitle(snapshot.Guidance!.ProcedureTitle));
        Assert.All(snapshot.Guidance.Steps, static step => Assert.True(ComputerText.HasTitle(step.Title) && ComputerText.HasInstruction(step.Title), step.Title));
        Assert.All(snapshot.Guidance.TrainingCheckpoints, static checkpoint => Assert.True(ComputerText.HasTitle(checkpoint.Title), checkpoint.Title));
        Assert.All(snapshot.Diagnostics!.Items, static item => Assert.True(ComputerText.HasTitle(item.Title), item.Title));
        Assert.All(snapshot.Information!.Sections, static section => Assert.True(ComputerText.HasTitle(section.Title), section.Title));
        Assert.All(
            snapshot.Information.Sections.SelectMany(static section => section.Items).Where(static item => item.Label is not ("FEEDWATER TOTAL" or "STEAM EXPORT TOTAL")),
            static item => Assert.True(ComputerText.HasTitle(item.Label), item.Label));
        Assert.All(snapshot.Modes!.PlantControlAuthority.ControllerModes, static mode => Assert.True(ComputerText.HasTitle(mode.ControllerId), mode.ControllerId));
        Assert.True(ComputerText.HasTitle(snapshot.Session!.ScenarioTitle), snapshot.Session.ScenarioTitle);
        Assert.All(
            snapshot.Commands!.Commands.Where(static command => !command.CanDispatch),
            static command => Assert.NotEqual(command.BlockReason, ComputerText.BlockReason(command)));
        Assert.All(Enum.GetValues<ControlRoomCommandKind>(), static kind => Assert.NotEqual(kind.ToString(), DeskText.Command(kind)));

        desk.Select(ControlDeskScreen.Computer);
        foreach (var page in desk.Computer.Pages)
        {
            page.Command.Execute(null);
            Assert.Equal(DeskTerminal.Rows, desk.Computer.Lines.Count);
            Assert.All(desk.Computer.Lines, static line => Assert.True(DeskTerminal.ToTerminalText(line.Text).Length <= DeskTerminal.Columns, line.Text));
            Assert.DoesNotContain(desk.Computer.Lines, static line => DeskTerminal.ToTerminalText(line.Text).Contains('?'));
        }
    }

    [Fact]
    public void Computer_ExecutesOnlyTheChosenCommand()
    {
        var (desk, _, dispatcher) = CreateDesk();
        using var disposable = desk;
        desk.Select(ControlDeskScreen.Computer);
        desk.Computer.Open(OperatorComputerPageId.Commands);
        desk.Computer.ExecuteCommand.Execute(null);
        var first = Assert.Single(dispatcher.Commands);
        Assert.Equal(ControlRoomCommandKind.Run, first.Kind);

        dispatcher.Commands.Clear();
        desk.Computer.Move(3);
        Assert.Empty(dispatcher.Commands);
        desk.Computer.ExecuteCommand.Execute(null);
        Assert.Equal(ControlRoomCommandKind.ReactorScram, Assert.Single(dispatcher.Commands).Kind);

        // On the other pages the same key does nothing.
        dispatcher.Commands.Clear();
        desk.Computer.Open(OperatorComputerPageId.Guidance);
        desk.Computer.ExecuteCommand.Execute(null);
        Assert.Empty(dispatcher.Commands);
    }

    [Theory]
    [InlineData(0, 0, 32, 14, 0)]
    [InlineData(0, 14, 32, 14, 1)]
    [InlineData(10, 3, 32, 14, 3)]
    [InlineData(18, 31, 32, 14, 18)]
    [InlineData(5, 0, 0, 14, 0)]
    public void List_KeepsTheSelectedRowInView(int offset, int selected, int count, int rows, int expected) =>
        Assert.Equal(expected, ComputerDesk.Window(offset, selected, count, rows));

    [Fact]
    public void Message_ReportsARefusedRequest()
    {
        var snapshot = CompositionRoot.Create().RuntimeCoordinator.Current;
        var source = new InMemoryControlRoomSnapshotSource(snapshot);
        var plant = new MainWindowViewModel(ApplicationDescriptor.Current, source, new RecordingDispatcher { Refuse = true });
        using var desk = new ControlDeskViewModel(plant, source, null);

        desk.PumpStopCommand.Execute(null);

        Assert.True(desk.IsMessageFault);
        Assert.StartsWith("ARRESTA POMPA PRINCIPALE: RIFIUTATO", desk.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Window_SendsOneRequestPerClickAndNoneOnRefresh()
    {
        // Shared and never disposed here: the continuation runs on the session's own thread, which cannot wait for itself.
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ControlDeskTests).Assembly);
        await session.Dispatch(() =>
        {
            var snapshot = CompositionRoot.Create().RuntimeCoordinator.Current;
            var source = new InMemoryControlRoomSnapshotSource(snapshot);
            var dispatcher = new RecordingDispatcher();
            using var desk = new ControlDeskViewModel(new MainWindowViewModel(ApplicationDescriptor.Current, source, dispatcher), source, null);
            var window = new ControlDeskWindow { WindowState = WindowState.Normal, Width = 1440, Height = 870, DataContext = desk };
            window.Show();
            (string Name, ControlRoomCommandKind Kind)[][] buttons =
            [
                [("Run", ControlRoomCommandKind.Run), ("Step", ControlRoomCommandKind.SingleStep), ("Scram", ControlRoomCommandKind.ReactorScram)],
                [("RodInsert", ControlRoomCommandKind.ControlRodInsert), ("RodWithdraw", ControlRoomCommandKind.ControlRodWithdraw)],
                [("PumpStop", ControlRoomCommandKind.MainCirculationPumpStop)],
                [("ControlValveManual", ControlRoomCommandKind.TurbineControlValveManualMode), ("StopValveClose", ControlRoomCommandKind.TurbineValveClose), ("TurbineTrip", ControlRoomCommandKind.TurbineTrip)],
                [],
                [("LoadRaise", ControlRoomCommandKind.GeneratorLoadRaise), ("BreakerOpen", ControlRoomCommandKind.GeneratorBreakerOpen), ("GeneratorTrip", ControlRoomCommandKind.GeneratorTrip)],
                [],
                [],
                [],
                [],
            ];
            for (var index = 0; index < buttons.Length; index++)
            {
                var key = Key.F1 + index;
                window.KeyPress(key, RawInputModifiers.None, PhysicalKey.F1 + index, null);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(desk.Screens[index], desk.Selected);

                dispatcher.Commands.Clear();
                source.Publish(snapshot);
                Dispatcher.UIThread.RunJobs();
                Assert.Empty(dispatcher.Commands);

                foreach (var (name, kind) in buttons[index])
                {
                    dispatcher.Commands.Clear();
                    Click(window, Named(window, name));
                    Assert.Equal(kind, Assert.Single(dispatcher.Commands).Kind);
                }
            }

            window.KeyPress(Key.F3, RawInputModifiers.None, PhysicalKey.F3, null);
            Dispatcher.UIThread.RunJobs();
            Assert.False(Named(window, "PumpStart").IsEnabled);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Window_ReplacesThePlantOnlyWhenTheOperationSucceeds()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ControlDeskTests).Assembly);
        await session.Dispatch(() =>
        {
            var root = CompositionRoot.Create();
            var window = new ControlDeskWindow { WindowState = WindowState.Normal, Width = 1440, Height = 870 };
            window.AttachRuntime(root.RuntimeCoordinator, root.MainWindowViewModel, static () =>
            {
                var next = CompositionRoot.Create();
                return (next.RuntimeCoordinator, next.MainWindowViewModel);
            });
            window.Show();
            var first = Desk(window);
            first.Select(ControlDeskScreen.Computer);
            first.Computer.Open(OperatorComputerPageId.Session);
            Step(root, 10);

            Press(window, "SessionRestart");
            var restarted = Desk(window);
            Assert.NotSame(first, restarted);
            Assert.Equal(ControlDeskScreen.Computer, restarted.Selected.Screen);
            Assert.Equal(0, restarted.Plant.OperatorComputer.Snapshot.RuntimeStatus.LogicalStep);

            restarted.Computer.Open(OperatorComputerPageId.Session);
            Press(window, "SessionRecord");
            var recorded = Desk(window);
            Assert.True(recorded.Computer.IsRecording);
            Assert.Equal(ControlDeskScreen.Computer, recorded.Selected.Screen);
            recorded.SingleStepCommand.Execute(null);
            recorded.SingleStepCommand.Execute(null);
            Press(window, "SessionCheckpoint");
            Assert.False(recorded.IsMessageFault, recorded.Message);
            recorded.SingleStepCommand.Execute(null);

            Press(window, "SessionRestore");
            var restored = Desk(window);
            Assert.NotSame(recorded, restored);
            Assert.False(restored.IsMessageFault, restored.Message);
            Assert.Equal(2, restored.Plant.OperatorComputer.Snapshot.RuntimeStatus.LogicalStep);

            // Without a recording there is nothing to restore: the plant in use stays.
            Press(window, "SessionRestart");
            var last = Desk(window);
            last.Computer.RestoreCommand.Execute(null);
            Assert.Same(last, Desk(window));
            Assert.True(last.IsMessageFault);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Terminal_MouseAndKeyboardChooseARowAndEnterExecutesIt()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ControlDeskTests).Assembly);
        await session.Dispatch(() =>
        {
            var (desk, _, dispatcher) = CreateDesk();
            using var disposable = desk;
            var window = new ControlDeskWindow { WindowState = WindowState.Normal, Width = 1440, Height = 870, DataContext = desk };
            window.Show();
            desk.Select(ControlDeskScreen.Computer);
            desk.Computer.Open(OperatorComputerPageId.Commands);
            Dispatcher.UIThread.RunJobs();
            var selected = () => desk.Computer.Lines.ToList().FindIndex(static line => line.Attributes == CrtCellAttributes.Inverse);
            Assert.Equal(2, selected());

            // The middle of the screen falls on the first rows below the list: a click higher up chooses a command.
            var terminal = window.GetVisualDescendants().OfType<CrtTerminal>().Single(static control => control.IsEffectivelyVisible);
            var point = terminal.TranslatePoint(new Point(terminal.Bounds.Width / 2d, terminal.Bounds.Height * 0.3d), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            var clicked = selected();
            Assert.InRange(clicked, 3, 14);
            Assert.Empty(dispatcher.Commands);

            window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(clicked + 1, selected());
            window.KeyPress(Key.Up, RawInputModifiers.None, PhysicalKey.ArrowUp, null);
            window.KeyPress(Key.PageUp, RawInputModifiers.None, PhysicalKey.PageUp, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, selected());
            Assert.Empty(dispatcher.Commands);

            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ControlRoomCommandKind.Run, Assert.Single(dispatcher.Commands).Kind);

            window.KeyPress(Key.F7, RawInputModifiers.None, PhysicalKey.F7, null);
            Assert.Equal(ControlDeskScreen.Alarms, desk.Selected.Screen);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Window_WithoutAPlantShowsMissingValuesOnEveryScreen()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(ControlDeskTests).Assembly);
        await session.Dispatch(() =>
        {
            var source = new InMemoryControlRoomSnapshotSource(ControlRoomSnapshot.ShellOnly);
            using var desk = new ControlDeskViewModel(new MainWindowViewModel(ApplicationDescriptor.Current, source, new RecordingDispatcher()), source, null);
            var window = new ControlDeskWindow { WindowState = WindowState.Normal, Width = 1100, Height = 640, DataContext = desk };
            window.Show();
            foreach (var entry in desk.Screens)
            {
                desk.Select(entry.Screen);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.Equal("--", desk.Primary.DrumPressure.Text);
            Assert.Equal("--", desk.Turbine.Speed.Text);
            Assert.Equal("--", desk.Grid.Requested.Text);
            Assert.Equal("--", desk.Reactor.ThermalPower.Text);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    private static (ControlDeskViewModel Desk, MainWindowViewModel Plant, RecordingDispatcher Dispatcher) CreateDesk(bool refuse = false)
    {
        var source = new InMemoryControlRoomSnapshotSource(CompositionRoot.Create().RuntimeCoordinator.Current);
        var dispatcher = new RecordingDispatcher { Refuse = refuse };
        var plant = new MainWindowViewModel(ApplicationDescriptor.Current, source, dispatcher);
        return (new ControlDeskViewModel(plant, source, null), plant, dispatcher);
    }

    private static void Step(ApplicationRoot root, int count)
    {
        for (var step = 0; step < count; step++)
        {
            root.RuntimeCoordinator.Dispatch(new ControlRoomCommand(ControlRoomCommandKind.SingleStep));
        }
    }

    private static ControlDeskViewModel Desk(Window window) => (ControlDeskViewModel)window.DataContext!;

    private static Control Named(Window window, string name) =>
        window.GetVisualDescendants().OfType<Control>().First(control => control.Name == name && control.IsEffectivelyVisible);

    private static void Press(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        Click(window, Named(window, name));
    }

    private static void Click(Window window, Control control)
    {
        var point = control.TranslatePoint(new Point(control.Bounds.Width / 2d, control.Bounds.Height / 2d), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class RecordingDispatcher : IControlRoomCommandDispatcher
    {
        public List<ControlRoomCommand> Commands { get; } = [];

        public bool Refuse { get; init; }

        public int Attempts { get; private set; }

        public void Dispatch(ControlRoomCommand command)
        {
            Attempts++;
            if (Refuse)
            {
                throw new InvalidOperationException("refused by the test");
            }

            Commands.Add(command);
        }
    }
}
