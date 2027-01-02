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
        var snapshot = CompositionRoot.Create().RuntimeCoordinator.Current;
        var dispatcher = new RecordingDispatcher();
        var plant = new MainWindowViewModel(ApplicationDescriptor.Current, new InMemoryControlRoomSnapshotSource(snapshot), dispatcher);
        using var desk = new ControlDeskViewModel(plant, new InMemoryControlRoomSnapshotSource(snapshot), null);
        (ICommand Desk, ICommand Previous)[] pairs =
        [
            (desk.RunCommand, plant.RunCommand),
            (desk.PauseCommand, plant.PauseCommand),
            (desk.SingleStepCommand, plant.SingleStepCommand),
            (desk.ScramCommand, plant.ReactorScramCommand),
            (desk.AcknowledgeAllCommand, plant.AlarmAcknowledgeAllCommand),
            (desk.PumpStartCommand, plant.PumpStartCommand),
            (desk.PumpStopCommand, plant.PumpStopCommand),
        ];

        foreach (var (fromDesk, fromPrevious) in pairs)
        {
            dispatcher.Commands.Clear();
            fromDesk.Execute(null);
            fromPrevious.Execute(null);
            Assert.Equal(2, dispatcher.Commands.Count);
            Assert.Equal(dispatcher.Commands[1], dispatcher.Commands[0]);
        }
    }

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
    public async Task Window_NavigatesAndSendsOneRequestPerClickAndNoneOnRefresh()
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
            Dispatcher.UIThread.RunJobs();

            source.Publish(snapshot);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(dispatcher.Commands);

            foreach (var (name, kind) in new[] { ("PumpStop", ControlRoomCommandKind.MainCirculationPumpStop), ("Scram", ControlRoomCommandKind.ReactorScram) })
            {
                dispatcher.Commands.Clear();
                Click(window, window.GetVisualDescendants().OfType<IlluminatedPushButton>().Single(button => button.Name == name));
                Assert.Equal(kind, Assert.Single(dispatcher.Commands).Kind);
            }

            Assert.False(window.GetVisualDescendants().OfType<IlluminatedPushButton>().Single(static button => button.Name == "PumpStart").IsEnabled);
            window.KeyPress(Key.F4, RawInputModifiers.None, PhysicalKey.F4, null);
            Assert.Equal(ControlDeskScreen.Turbine, desk.Selected.Screen);
            window.KeyPress(Key.F3, RawInputModifiers.None, PhysicalKey.F3, null);
            Assert.True(desk.IsPrimarySelected);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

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

        public void Dispatch(ControlRoomCommand command)
        {
            if (Refuse)
            {
                throw new InvalidOperationException("refused by the test");
            }

            Commands.Add(command);
        }
    }
}
