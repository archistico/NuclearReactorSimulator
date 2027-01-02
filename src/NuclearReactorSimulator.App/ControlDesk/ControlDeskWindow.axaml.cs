using System.ComponentModel;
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
    private readonly Dictionary<ControlDeskScreen, Control> _screens = [];
    private DispatcherTimer? _runtimeTimer;
    private ControlDeskViewModel? _desk;
    private Func<(ControlRoomRuntimeCoordinator Coordinator, MainWindowViewModel Plant)>? _runtimeFactory;

    public ControlDeskWindow()
    {
        InitializeComponent();
        SizeChanged += (_, e) =>
        {
            var scale = Math.Min(e.NewSize.Width / DesignWidth, e.NewSize.Height / DesignHeight);
            Scaler.LayoutTransform = new ScaleTransform(scale, scale);
        };
        DataContextChanged += (_, _) => AttachDesk(DataContext as ControlDeskViewModel);
        AddHandler(KeyDownEvent, OnFunctionKey, RoutingStrategies.Tunnel);
        Closed += (_, _) =>
        {
            _runtimeTimer?.Stop();
            _desk?.Dispose();
            AttachDesk(null);
        };
    }

    internal void AttachRuntime(
        ControlRoomRuntimeCoordinator coordinator,
        MainWindowViewModel plant,
        Func<(ControlRoomRuntimeCoordinator Coordinator, MainWindowViewModel Plant)> runtimeFactory)
    {
        _runtimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
        ReplaceRuntime(coordinator, plant);
    }

    /// <summary>Puts another plant behind the same window. The screen in view does not change.</summary>
    private void ReplaceRuntime(ControlRoomRuntimeCoordinator coordinator, MainWindowViewModel plant)
    {
        _runtimeTimer?.Stop();
        var previous = _desk;
        var viewModel = new ControlDeskViewModel(plant, coordinator, coordinator.StepDuration);
        if (previous is not null)
        {
            viewModel.Select(previous.Selected.Screen);
        }

        DataContext = viewModel;
        previous?.Dispose();
        var pump = new DesktopControlRoomRuntimePump(coordinator, viewModel.ReportHostFailure);
        _runtimeTimer = new DispatcherTimer { Interval = RuntimePumpInterval };
        _runtimeTimer.Tick += (_, _) => pump.Tick();
        _runtimeTimer.Start();
    }

    private void AttachDesk(ControlDeskViewModel? desk)
    {
        if (_desk is not null)
        {
            _desk.PropertyChanged -= OnDeskPropertyChanged;
            _desk.Computer.SessionRequested -= OnSessionRequested;
        }

        _desk = desk;
        if (desk is not null)
        {
            desk.PropertyChanged += OnDeskPropertyChanged;
            desk.Computer.SessionRequested += OnSessionRequested;
            ShowSelectedScreen(desk);
        }
    }

    private void OnDeskPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ControlDeskViewModel.Selected))
        {
            ShowSelectedScreen((ControlDeskViewModel)sender!);
        }
    }

    /// <summary>A screen is built the first time it is opened. Only the visible one is in the window, so the others cost nothing.</summary>
    private void ShowSelectedScreen(ControlDeskViewModel desk)
    {
        var screen = desk.Selected.Screen;
        if (!_screens.TryGetValue(screen, out var view))
        {
            view = screen switch
            {
                ControlDeskScreen.Plant => new PlantScreen(),
                ControlDeskScreen.Reactor => new ReactorScreen(),
                ControlDeskScreen.Primary => new PrimaryScreen(),
                ControlDeskScreen.Turbine => new TurbineScreen(),
                ControlDeskScreen.Condensate => new CondensateScreen(),
                ControlDeskScreen.Grid => new GridScreen(),
                ControlDeskScreen.Alarms => new AlarmsScreen(),
                ControlDeskScreen.Signals => new SignalsScreen(),
                ControlDeskScreen.Mission => new MissionScreen(),
                ControlDeskScreen.Computer => new ComputerScreen(),
                _ => throw new ArgumentOutOfRangeException(nameof(desk), screen, "Unknown control desk screen."),
            };
            _screens.Add(screen, view);
        }

        ScreenHost.Content = view;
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
