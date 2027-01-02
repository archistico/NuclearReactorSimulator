using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using NuclearReactorSimulator.App.Commands;
using NuclearReactorSimulator.App.ViewModels;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.MissionPerformance;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>
/// Presentation of the new control desk. It reads published snapshots and forwards every plant command to the commands of
/// <see cref="MainWindowViewModel"/>, so both windows send exactly the same requests.
/// </summary>
public sealed class ControlDeskViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly MainWindowViewModel _plant;
    private readonly IControlRoomSnapshotSource _source;
    private readonly TimeSpan? _stepDuration;
    private ControlDeskScreenEntry _selected;
    private string? _selectedComponentId = PlantDiagram.FirstComponentId;
    private double? _loadDemand;
    private bool _isLoadAwaitingPlant;
    private int _selectedEvent;
    private int _eventOffset;

    public ControlDeskViewModel(MainWindowViewModel plant, IControlRoomSnapshotSource source, TimeSpan? stepDuration)
    {
        _plant = plant ?? throw new ArgumentNullException(nameof(plant));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _stepDuration = stepDuration;
        _selected = Screens[0];
        _selected.IsSelected = true;
        Frame = ControlDeskFrame.From(source.Current, stepDuration);
        Reactor = ReactorDesk.From(source.Current, plant.SelectedRodId);
        Primary = PrimaryDesk.From(source.Current, plant.SelectedPumpId);
        Turbine = TurbineDesk.From(source.Current, plant.SelectedTurbineAdmissionTrainIndex);
        Condensate = CondensateDesk.From(source.Current);
        Grid = GridDesk.From(source.Current, plant.SelectedGeneratorIndex);
        PlantDiagram.Update(source.Current);
        SteamPath.Update(Turbine);
        Recorder = new SignalRecorder(stepDuration);
        Recorder.Observe(source.Current);
        Signals = SignalsDesk.From(source.Current);
        AlarmTiles = [.. source.Current.AlarmEvents.Alarms.Select(static _ => new AlarmTile())];
        Alarms = RefreshAlarms(source.Current);
        Mission = MissionDesk.From(plant.MissionPerformance.Snapshot, stepDuration);
        MissionEvents = Mission.BuildTimeline(_selectedEvent, _eventOffset, stepDuration);
        Computer = new ComputerDesk(plant.OperatorComputer, stepDuration, SetMessage);

        RunCommand = Forward("MARCIA", plant.RunCommand);
        PauseCommand = Forward("PAUSA", plant.PauseCommand);
        SingleStepCommand = Forward("PASSO SINGOLO", plant.SingleStepCommand);
        ScramCommand = Forward("SCRAM", plant.ReactorScramCommand);
        ProtectionResetCommand = Forward("RIPRISTINO PROTEZIONI", plant.ProtectionResetCommand);
        AcknowledgeAllCommand = Forward("TACITA ALLARMI", plant.AlarmAcknowledgeAllCommand);
        AcknowledgeCommand = Forward("TACITA ALLARME SCELTO", plant.AlarmAcknowledgeCommand);
        AlarmResetCommand = Forward("RIPRISTINA ALLARME SCELTO", plant.AlarmResetCommand);
        AlarmResetAllCommand = Forward("RIPRISTINA ALLARMI", plant.AlarmResetAllCommand);
        RodInsertCommand = Forward("INSERISCI BARRE", plant.RodInsertCommand);
        RodHoldCommand = Forward("FERMA BARRE", plant.RodHoldCommand);
        RodWithdrawCommand = Forward("ESTRAI BARRE", plant.RodWithdrawCommand);
        PumpStartCommand = Forward("AVVIA POMPA PRINCIPALE", plant.PumpStartCommand);
        PumpStopCommand = Forward("ARRESTA POMPA PRINCIPALE", plant.PumpStopCommand);
        StopValveOpenCommand = Forward("APRI VALVOLA DI ARRESTO", plant.TurbineStopValveOpenCommand);
        StopValveCloseCommand = Forward("CHIUDI VALVOLA DI ARRESTO", plant.TurbineStopValveCloseCommand);
        AdmissionValveOpenCommand = Forward("APRI VALVOLA DI AMMISSIONE", plant.TurbineAdmissionValveOpenCommand);
        AdmissionValveCloseCommand = Forward("CHIUDI VALVOLA DI AMMISSIONE", plant.TurbineAdmissionValveCloseCommand);
        ControlValveAutomaticCommand = Forward("REGOLAZIONE IN AUTOMATICO", plant.TurbineControlValveAutomaticModeCommand);
        ControlValveManualCommand = Forward("REGOLAZIONE IN MANUALE", plant.TurbineControlValveManualModeCommand);
        ControlValveConfirmCommand = Forward("POSIZIONE DELLA VALVOLA", plant.ApplyTurbineControlValveManualDemandCommand);
        TurbineTripCommand = Forward("SCATTO TURBINA", plant.TurbineTripCommand);
        GeneratorTripCommand = Forward("SCATTO GENERATORE", plant.GeneratorTripCommand);
        BreakerCloseCommand = Forward("CHIUDI INTERRUTTORE", plant.GeneratorBreakerCloseCommand);
        BreakerOpenCommand = Forward("APRI INTERRUTTORE", plant.GeneratorBreakerOpenCommand);
        SpeedRaiseCommand = Forward("AUMENTA GIRI", plant.TurbineSpeedRaiseCommand);
        SpeedLowerCommand = Forward("RIDUCI GIRI", plant.TurbineSpeedLowerCommand);
        LoadRaiseCommand = new DelegateCommand(() => StepLoad("AUMENTA CARICO", plant.GeneratorLoadRaiseCommand));
        LoadLowerCommand = new DelegateCommand(() => StepLoad("RIDUCI CARICO", plant.GeneratorLoadLowerCommand));
        LoadConfirmCommand = new DelegateCommand(ConfirmLoad);
        OpenComponentCommand = new DelegateCommand(() =>
        {
            if (PlantDiagram.Describe(_selectedComponentId) is { } component)
            {
                Select(component.Screen);
            }
        });

        OpenEventCommand = new DelegateCommand(OpenEvent);

        source.SnapshotChanged += OnSnapshotChanged;
        plant.PropertyChanged += OnPlantPropertyChanged;
        plant.MissionPerformance.PropertyChanged += OnMissionPropertyChanged;
        plant.OperatorComputer.PropertyChanged += OnComputerPropertyChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<ControlDeskScreenEntry> Screens { get; } =
    [
        new(ControlDeskScreen.Plant, "F1", "IMPIANTO", "Sta funzionando tutto?"),
        new(ControlDeskScreen.Reactor, "F2", "REATTORE", "Quanto calore produco e come lo controllo?"),
        new(ControlDeskScreen.Primary, "F3", "PRIMARIO", "L'acqua circola e il corpo cilindrico è pieno?"),
        new(ControlDeskScreen.Turbine, "F4", "TURBINA", "Quanto vapore entra e quanta potenza ne ricavo?"),
        new(ControlDeskScreen.Condensate, "F5", "CONDENSATO", "Il vapore torna acqua?"),
        new(ControlDeskScreen.Grid, "F6", "RETE", "Sono agganciato e quanto consegno?"),
        new(ControlDeskScreen.Alarms, "F7", "ALLARMI", "Che cosa è successo per primo?"),
        new(ControlDeskScreen.Signals, "F8", "SEGNALI", "Come sta cambiando?"),
        new(ControlDeskScreen.Mission, "F9", "MISSIONE", "Che cosa mi chiede l'esercizio?"),
        new(ControlDeskScreen.Computer, "F10", "COMPUTER", "Mi serve aiuto o voglio salvare?"),
    ];

    public ControlDeskFrame Frame { get; private set; }

    /// <summary>The models shared with the previous window: state of the commands, targets and pages.</summary>
    public MainWindowViewModel Plant => _plant;

    public PlantDiagram PlantDiagram { get; } = new();

    public SteamPathDiagram SteamPath { get; } = new();

    public ReactorDesk Reactor { get; private set; }

    public PrimaryDesk Primary { get; private set; }

    public TurbineDesk Turbine { get; private set; }

    public CondensateDesk Condensate { get; private set; }

    public GridDesk Grid { get; private set; }

    public IReadOnlyList<AlarmTile> AlarmTiles { get; }

    public AlarmsDesk Alarms { get; private set; }

    public SignalRecorder Recorder { get; }

    public SignalsDesk Signals { get; private set; }

    public MissionDesk Mission { get; private set; }

    public IReadOnlyList<DeskTerminalLine> MissionEvents { get; private set; }

    public bool CanOpenEvent => SelectedEvent is { } item && MissionDesk.ScreenOf(item) is not null;

    public ComputerDesk Computer { get; }

    public ICommand RunCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand SingleStepCommand { get; }
    public ICommand ScramCommand { get; }
    public ICommand AcknowledgeAllCommand { get; }
    public ICommand AcknowledgeCommand { get; }
    public ICommand AlarmResetCommand { get; }
    public ICommand AlarmResetAllCommand { get; }
    public ICommand PumpStartCommand { get; }
    public ICommand PumpStopCommand { get; }
    public ICommand ProtectionResetCommand { get; }
    public ICommand RodInsertCommand { get; }
    public ICommand RodHoldCommand { get; }
    public ICommand RodWithdrawCommand { get; }
    public ICommand StopValveOpenCommand { get; }
    public ICommand StopValveCloseCommand { get; }
    public ICommand AdmissionValveOpenCommand { get; }
    public ICommand AdmissionValveCloseCommand { get; }
    public ICommand ControlValveAutomaticCommand { get; }
    public ICommand ControlValveManualCommand { get; }
    public ICommand ControlValveConfirmCommand { get; }
    public ICommand TurbineTripCommand { get; }
    public ICommand GeneratorTripCommand { get; }
    public ICommand BreakerCloseCommand { get; }
    public ICommand BreakerOpenCommand { get; }
    public ICommand SpeedRaiseCommand { get; }
    public ICommand SpeedLowerCommand { get; }
    public ICommand LoadRaiseCommand { get; }
    public ICommand LoadLowerCommand { get; }
    public ICommand LoadConfirmCommand { get; }
    public ICommand OpenComponentCommand { get; }
    public ICommand OpenEventCommand { get; }

    /// <summary>Result of the last request, or a failure reported by the simulator.</summary>
    public string Message { get; private set; } = "PRONTO: PREMERE MARCIA PER AVVIARE LA SIMULAZIONE";

    public bool IsMessageFault { get; private set; }

    public ControlDeskScreenEntry Selected => _selected;

    public string? SelectedComponentId
    {
        get => _selectedComponentId;
        set
        {
            // Pipes and the empty background have nothing to open: the last component stays described.
            if (PlantDiagram.Describe(value) is not null)
            {
                _selectedComponentId = value;
            }

            Notify();
            NotifyComponent();
        }
    }

    public string ComponentTitle => PlantDiagram.Describe(_selectedComponentId)?.Title ?? string.Empty;

    public string ComponentDescription => PlantDiagram.Describe(_selectedComponentId)?.Description ?? string.Empty;

    public bool CanStepLoad => _plant.GeneratorLoadCommandState == ControlRoomVisualState.Normal;

    public bool CanChangeSpeed => _plant.TurbineSpeedCommandState == ControlRoomVisualState.Normal;

    /// <summary>
    /// Load chosen with the knob. Nothing is sent until it is confirmed. After any load request the knob waits for the
    /// plant to publish the new target, because the confirmation is made of steps relative to it.
    /// </summary>
    public double LoadDemand => _loadDemand ?? Grid.LoadReference;

    public DeskReading LoadDemandReading => DeskReading.From(Grid.Requested.IsAvailable ? LoadDemand : null, "MWe", 0d, 10d);

    public DeskReading ControlValveDemand => DeskReading.From(Turbine.ControlValve.IsAvailable ? _plant.TurbineControlValveManualDemandPercent : null, "%", 0d, 100d);

    public bool CanChooseLoad => CanStepLoad && !_isLoadAwaitingPlant;

    public bool CanConfirmLoad => CanChooseLoad && LoadSteps != 0;

    private int LoadSteps => (int)Math.Round((LoadDemand - Grid.LoadReference) / Grid.LoadStep);

    public void ChooseLoad(double megawatts)
    {
        _loadDemand = Math.Clamp(megawatts, 0d, Grid.MaximumLoad);
        NotifyLoad();
    }

    public void ChooseControlValvePosition(double percent)
    {
        _plant.TurbineControlValveManualDemandPercent = percent;
        Notify(nameof(ControlValveDemand));
    }

    public void Select(ControlDeskScreen screen)
    {
        _selected.IsSelected = false;
        _selected = Screens.Single(entry => entry.Screen == screen);
        _selected.IsSelected = true;
        RefreshSelectedScreen(_source.Current);
        Notify(nameof(Selected));
    }

    public void ChooseAlarm(AlarmTile tile)
    {
        _plant.SelectedAlarmIndex = AlarmTiles.ToList().IndexOf(tile);
        Alarms = RefreshAlarms(_source.Current);
        Notify(nameof(Alarms));
    }

    /// <summary>Moves the selection along the events of the mission.</summary>
    public void MoveEvent(int rows) => ChooseEvent(_selectedEvent + rows);

    public void ClickEventRow(int row) => ChooseEvent(MissionDesk.EventAtRow(row, _eventOffset));

    public void Dispose()
    {
        _source.SnapshotChanged -= OnSnapshotChanged;
        _plant.PropertyChanged -= OnPlantPropertyChanged;
        _plant.MissionPerformance.PropertyChanged -= OnMissionPropertyChanged;
        _plant.OperatorComputer.PropertyChanged -= OnComputerPropertyChanged;
        _plant.DetachRuntimeSubscriptions();
    }

    internal void ReportHostFailure(string message) => _plant.ReportRuntimeHostFailure(message);

    private DelegateCommand Forward(string name, ICommand command) => new(() => Send(name, command));

    private bool Send(string name, ICommand command)
    {
        command.Execute(null);

        // Both window models mark a refused request in the same way: nothing was dispatched.
        var status = _plant.CommandStatus;
        var refused = status.StartsWith("Command blocked", StringComparison.Ordinal) || status.Contains("not dispatched", StringComparison.Ordinal);
        SetMessage(refused ? $"{name}: RIFIUTATO. {status}" : $"{name}: RICHIESTA INVIATA", refused);
        return !refused;
    }

    private bool StepLoad(string name, ICommand command)
    {
        var accepted = Send(name, command);
        _isLoadAwaitingPlant |= accepted;
        NotifyLoad();
        return accepted;
    }

    /// <summary>The plant only knows relative load commands, so the chosen load becomes that many existing requests.</summary>
    private void ConfirmLoad()
    {
        if (!CanConfirmLoad)
        {
            return;
        }

        var steps = LoadSteps;
        var name = FormattableString.Invariant($"CARICO A {LoadDemand:0.0} MWe");
        var command = steps > 0 ? _plant.GeneratorLoadRaiseCommand : _plant.GeneratorLoadLowerCommand;
        for (var step = 0; step < Math.Abs(steps); step++)
        {
            if (!StepLoad(name, command))
            {
                break;
            }
        }
    }

    private void OnSnapshotChanged(object? sender, ControlRoomSnapshotChangedEventArgs e)
    {
        Frame = ControlDeskFrame.From(e.Snapshot, _stepDuration);
        Notify(nameof(Frame));
        Recorder.Observe(e.Snapshot);
        if (_isLoadAwaitingPlant)
        {
            _isLoadAwaitingPlant = false;
            _loadDemand = null;
        }

        // The computer is redrawn when its own model has been updated.
        if (_selected.Screen != ControlDeskScreen.Computer)
        {
            RefreshSelectedScreen(e.Snapshot);
        }
    }

    /// <summary>Only the visible screen is recalculated; the others catch up when they are opened.</summary>
    private void RefreshSelectedScreen(ControlRoomSnapshot snapshot)
    {
        switch (_selected.Screen)
        {
            case ControlDeskScreen.Plant:
                PlantDiagram.Update(snapshot);
                NotifyComponent();
                break;
            case ControlDeskScreen.Reactor:
                Reactor = ReactorDesk.From(snapshot, _plant.SelectedRodId);
                Notify(nameof(Reactor));
                break;
            case ControlDeskScreen.Primary:
                Primary = PrimaryDesk.From(snapshot, _plant.SelectedPumpId);
                Notify(nameof(Primary));
                break;
            case ControlDeskScreen.Turbine:
                Turbine = TurbineDesk.From(snapshot, _plant.SelectedTurbineAdmissionTrainIndex);
                SteamPath.Update(Turbine);
                Notify(nameof(Turbine));
                Notify(nameof(ControlValveDemand));
                break;
            case ControlDeskScreen.Condensate:
                Condensate = CondensateDesk.From(snapshot);
                Notify(nameof(Condensate));
                break;
            case ControlDeskScreen.Grid:
                Grid = GridDesk.From(snapshot, _plant.SelectedGeneratorIndex);
                Notify(nameof(Grid));
                Notify(nameof(CanStepLoad));
                Notify(nameof(CanChangeSpeed));
                NotifyLoad();
                break;
            case ControlDeskScreen.Alarms:
                Alarms = RefreshAlarms(snapshot);
                Notify(nameof(Alarms));
                break;
            case ControlDeskScreen.Signals:
                Signals = SignalsDesk.From(snapshot);
                Notify(nameof(Signals));
                break;
            case ControlDeskScreen.Mission:
                RefreshMission();
                break;
            case ControlDeskScreen.Computer:
                Computer.Refresh();
                break;
        }
    }

    private AlarmsDesk RefreshAlarms(ControlRoomSnapshot snapshot)
    {
        var alarms = snapshot.AlarmEvents.Alarms;
        for (var index = 0; index < AlarmTiles.Count && index < alarms.Count; index++)
        {
            AlarmTiles[index].Update(alarms[index]);
            AlarmTiles[index].IsSelected = index == _plant.SelectedAlarmIndex;
        }

        return AlarmsDesk.From(snapshot, _plant.OperationalHistory, _plant.SelectedAlarmIndex, _stepDuration);
    }

    private MissionPerformanceTimelineEntrySnapshot? SelectedEvent => Mission.Timeline.ElementAtOrDefault(_selectedEvent);

    private void ChooseEvent(int index)
    {
        _selectedEvent = Math.Clamp(index, 0, Math.Max(0, Mission.Timeline.Count - 1));
        NotifyEvents();
    }

    /// <summary>New events arrive on top: the selection stays on the event chosen by the operator.</summary>
    private void RefreshMission()
    {
        var chosen = SelectedEvent;
        Mission = MissionDesk.From(_plant.MissionPerformance.Snapshot, _stepDuration);
        _selectedEvent = chosen is null || _selectedEvent == 0 ? 0 : Math.Max(0, Mission.Timeline.ToList().IndexOf(chosen));
        Notify(nameof(Mission));
        NotifyEvents();
    }

    private void NotifyEvents()
    {
        _eventOffset = ComputerDesk.Window(_eventOffset, _selectedEvent, Mission.Timeline.Count, MissionDesk.VisibleEvents);
        MissionEvents = Mission.BuildTimeline(_selectedEvent, _eventOffset, _stepDuration);
        Notify(nameof(MissionEvents));
        Notify(nameof(CanOpenEvent));
    }

    private void OpenEvent()
    {
        if (SelectedEvent is not { } item || MissionDesk.ScreenOf(item) is not { } screen)
        {
            return;
        }

        if (item.DrillDownTarget?.OperatorComputerPageId is { } page)
        {
            Computer.Open(page);
        }

        Select(screen);
    }

    /// <summary>The mission and the computer also change without a new plant snapshot, for example when a page or a mode changes.</summary>
    private void OnMissionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MissionPerformanceViewModel.PresentationRevision) && _selected.Screen == ControlDeskScreen.Mission)
        {
            RefreshMission();
        }
    }

    private void OnComputerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OperatorComputerViewModel.RuntimeStateText) && _selected.Screen == ControlDeskScreen.Computer)
        {
            Computer.Refresh();
        }
    }

    private void NotifyComponent()
    {
        Notify(nameof(ComponentTitle));
        Notify(nameof(ComponentDescription));
    }

    private void NotifyLoad()
    {
        Notify(nameof(LoadDemand));
        Notify(nameof(LoadDemandReading));
        Notify(nameof(CanChooseLoad));
        Notify(nameof(CanConfirmLoad));
    }

    private void OnPlantPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.CommandStatus)
            && _plant.CommandStatus.StartsWith("Runtime paused", StringComparison.Ordinal))
        {
            SetMessage($"SIMULAZIONE FERMATA DA UN ERRORE. {_plant.CommandStatus}", fault: true);
        }
    }

    internal void SetMessage(string message, bool fault)
    {
        Message = message;
        IsMessageFault = fault;
        Notify(nameof(Message));
        Notify(nameof(IsMessageFault));
    }

    private void Notify([CallerMemberName] string? property = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
