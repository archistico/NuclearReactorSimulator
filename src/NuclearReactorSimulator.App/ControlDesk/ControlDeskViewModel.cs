using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using NuclearReactorSimulator.App.Commands;
using NuclearReactorSimulator.App.ViewModels;
using NuclearReactorSimulator.Application.ControlRoom;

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

    public ControlDeskViewModel(MainWindowViewModel plant, IControlRoomSnapshotSource source, TimeSpan? stepDuration)
    {
        _plant = plant ?? throw new ArgumentNullException(nameof(plant));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _stepDuration = stepDuration;
        _selected = Screens.Single(static entry => entry.Screen == ControlDeskScreen.Primary);
        _selected.IsSelected = true;
        Frame = ControlDeskFrame.From(source.Current, stepDuration);
        Primary = PrimaryDesk.From(source.Current, plant.SelectedPumpId);

        RunCommand = Forward("MARCIA", plant.RunCommand);
        PauseCommand = Forward("PAUSA", plant.PauseCommand);
        SingleStepCommand = Forward("PASSO SINGOLO", plant.SingleStepCommand);
        ScramCommand = Forward("SCRAM", plant.ReactorScramCommand);
        AcknowledgeAllCommand = Forward("TACITA ALLARMI", plant.AlarmAcknowledgeAllCommand);
        PumpStartCommand = Forward("AVVIA POMPA PRINCIPALE", plant.PumpStartCommand);
        PumpStopCommand = Forward("ARRESTA POMPA PRINCIPALE", plant.PumpStopCommand);

        source.SnapshotChanged += OnSnapshotChanged;
        plant.PropertyChanged += OnPlantPropertyChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<ControlDeskScreenEntry> Screens { get; } =
    [
        new(ControlDeskScreen.Plant, "F1", "IMPIANTO", "Sta funzionando tutto?", false),
        new(ControlDeskScreen.Reactor, "F2", "REATTORE", "Quanto calore produco e come lo controllo?", false),
        new(ControlDeskScreen.Primary, "F3", "PRIMARIO", "L'acqua circola e il corpo cilindrico è pieno?", true),
        new(ControlDeskScreen.Turbine, "F4", "TURBINA", "Quanto vapore entra e quanta potenza ne ricavo?", false),
        new(ControlDeskScreen.Condensate, "F5", "CONDENSATO", "Il vapore torna acqua?", false),
        new(ControlDeskScreen.Grid, "F6", "RETE", "Sono agganciato e quanto consegno?", false),
        new(ControlDeskScreen.Alarms, "F7", "ALLARMI", "Che cosa è successo per primo?", false),
        new(ControlDeskScreen.Signals, "F8", "SEGNALI", "Come sta cambiando?", false),
        new(ControlDeskScreen.Mission, "F9", "MISSIONE", "Che cosa mi chiede l'esercizio?", false),
        new(ControlDeskScreen.Computer, "F10", "COMPUTER", "Mi serve aiuto o voglio salvare", false),
    ];

    public ControlDeskFrame Frame { get; private set; }

    public PrimaryDesk Primary { get; private set; }

    public ICommand RunCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand SingleStepCommand { get; }
    public ICommand ScramCommand { get; }
    public ICommand AcknowledgeAllCommand { get; }
    public ICommand PumpStartCommand { get; }
    public ICommand PumpStopCommand { get; }

    /// <summary>Result of the last request, or a failure reported by the simulator.</summary>
    public string Message { get; private set; } = "PRONTO: PREMERE MARCIA PER AVVIARE LA SIMULAZIONE";

    public bool IsMessageFault { get; private set; }

    public ControlDeskScreenEntry Selected => _selected;

    public bool IsPrimarySelected => _selected.Screen == ControlDeskScreen.Primary;

    public bool IsPlaceholderSelected => !_selected.IsReady;

    public bool CanStartPump => _plant.PumpStartCommandEnabled;

    public bool CanStopPump => _plant.PumpStopCommandEnabled;

    public bool IsPumpRunning => _plant.PumpStartCommandActive;

    public bool IsPumpStopped => _plant.PumpStopCommandActive;

    public void Select(ControlDeskScreen screen)
    {
        _selected.IsSelected = false;
        _selected = Screens.Single(entry => entry.Screen == screen);
        _selected.IsSelected = true;
        Notify(nameof(Selected));
        Notify(nameof(IsPrimarySelected));
        Notify(nameof(IsPlaceholderSelected));
    }

    public void Dispose()
    {
        _source.SnapshotChanged -= OnSnapshotChanged;
        _plant.PropertyChanged -= OnPlantPropertyChanged;
        _plant.DetachRuntimeSubscriptions();
    }

    internal void ReportHostFailure(string message) => _plant.ReportRuntimeHostFailure(message);

    private DelegateCommand Forward(string name, ICommand command) => new(() =>
    {
        command.Execute(null);

        // Both window models mark a refused request in the same way: nothing was dispatched.
        var status = _plant.CommandStatus;
        var refused = status.StartsWith("Command blocked", StringComparison.Ordinal) || status.Contains("not dispatched", StringComparison.Ordinal);
        SetMessage(refused ? $"{name}: RIFIUTATO. {status}" : $"{name}: RICHIESTA INVIATA", refused);
    });

    private void OnSnapshotChanged(object? sender, ControlRoomSnapshotChangedEventArgs e)
    {
        Frame = ControlDeskFrame.From(e.Snapshot, _stepDuration);
        Primary = PrimaryDesk.From(e.Snapshot, _plant.SelectedPumpId);
        Notify(nameof(Frame));
        Notify(nameof(Primary));
        Notify(nameof(CanStartPump));
        Notify(nameof(CanStopPump));
        Notify(nameof(IsPumpRunning));
        Notify(nameof(IsPumpStopped));
    }

    private void OnPlantPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.CommandStatus)
            && _plant.CommandStatus.StartsWith("Runtime paused", StringComparison.Ordinal))
        {
            SetMessage($"SIMULAZIONE FERMATA DA UN ERRORE. {_plant.CommandStatus}", fault: true);
        }
    }

    private void SetMessage(string message, bool fault)
    {
        Message = message;
        IsMessageFault = fault;
        Notify(nameof(Message));
        Notify(nameof(IsMessageFault));
    }

    private void Notify([CallerMemberName] string? property = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
