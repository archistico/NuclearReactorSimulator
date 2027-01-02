using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using NuclearReactorSimulator.App.Runtime;
using NuclearReactorSimulator.App.ViewModels;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class ControlDeskWindow : Window
{
    private const double DesignWidth = 1600d;
    private const double DesignHeight = 880d;
    private static readonly TimeSpan RuntimePumpInterval = TimeSpan.FromMilliseconds(50d);
    private DispatcherTimer? _runtimeTimer;

    public ControlDeskWindow()
    {
        InitializeComponent();
        SizeChanged += (_, e) =>
        {
            var scale = Math.Min(e.NewSize.Width / DesignWidth, e.NewSize.Height / DesignHeight);
            Scaler.LayoutTransform = new ScaleTransform(scale, scale);
        };
        AddHandler(KeyDownEvent, OnFunctionKey, RoutingStrategies.Tunnel);
        Closed += (_, _) =>
        {
            _runtimeTimer?.Stop();
            (DataContext as ControlDeskViewModel)?.Dispose();
        };
    }

    internal void AttachRuntime(ControlRoomRuntimeCoordinator coordinator, MainWindowViewModel plant)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        var viewModel = new ControlDeskViewModel(plant, coordinator, coordinator.StepDuration);
        DataContext = viewModel;
        var pump = new DesktopControlRoomRuntimePump(coordinator, viewModel.ReportHostFailure);
        _runtimeTimer = new DispatcherTimer { Interval = RuntimePumpInterval };
        _runtimeTimer.Tick += (_, _) => pump.Tick();
        _runtimeTimer.Start();
    }

    private void OnNavigate(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: ControlDeskScreenEntry entry } && DataContext is ControlDeskViewModel desk)
        {
            desk.Select(entry.Screen);
        }
    }

    private void OnFunctionKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.None && e.Key is >= Key.F1 and <= Key.F10 && DataContext is ControlDeskViewModel desk)
        {
            desk.Select(desk.Screens[e.Key - Key.F1].Screen);
            e.Handled = true;
        }
    }
}
