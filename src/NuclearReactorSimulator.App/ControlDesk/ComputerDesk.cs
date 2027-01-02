using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.App.Commands;
using NuclearReactorSimulator.App.ViewModels;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.OperatorComputer;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Session operations that replace the running plant or need a file: the window carries them out.</summary>
public enum DeskSessionRequest
{
    Restart,
    StartRecorded,
    Save,
    Load,
    RestoreCheckpoint,
}

/// <summary>
/// Computer screen: the eight pages of the existing operator computer on a CRT. Selection, requests and modes stay those of
/// <see cref="OperatorComputerViewModel"/>.
/// </summary>
public sealed class ComputerDesk : INotifyPropertyChanged
{
    private const int BodyRows = DeskTerminal.Rows - 4;
    private const int FirstBodyRow = 2;
    private const int CommandRows = 14;
    private static readonly string Rule = new('─', DeskTerminal.Columns);
    private readonly OperatorComputerViewModel _computer;
    private readonly TimeSpan? _stepDuration;
    private readonly Action<string, bool> _report;
    private int _offset;
    private int _listRow;
    private int _listCount;

    public ComputerDesk(OperatorComputerViewModel computer, TimeSpan? stepDuration, Action<string, bool> report)
    {
        _computer = computer;
        _stepDuration = stepDuration;
        _report = report;
        Pages = [.. Enum.GetValues<OperatorComputerPageId>().Select(page => new DeskPageKey(page, ComputerText.PageTitle(page), new DelegateCommand(() => Open(page))))];
        ExecuteCommand = new DelegateCommand(Execute);
        TrainingNoneCommand = Mode("AIUTO NASCOSTO", computer.SetTrainingNoneCommand);
        TrainingChecklistCommand = Mode("AIUTO SOLO TAPPE", computer.SetTrainingChecklistCommand);
        TrainingGuidedCommand = Mode("AIUTO GUIDATO", computer.SetTrainingGuidedCommand);
        PlantManualCommand = Mode("COMANDO MANUALE", computer.SetPlantManualCommand);
        PlantAssistedCommand = Mode("COMANDO ASSISTITO", computer.SetPlantAssistedCommand);
        PlantSupervisoryCommand = Mode("COMANDO AUTOMATICO", computer.SetPlantSupervisoryCommand);
        HoldPointCommand = Mode("MANTIENI IL PUNTO ATTUALE", computer.HoldCurrentOperatingPointCommand);
        CheckpointCommand = Session("PUNTO", computer.CreateSessionCheckpointCommand);
        VerifyCommand = Session("VERIFICA DELLA SESSIONE", computer.VerifySessionReplayCommand);
        RestartCommand = Request(DeskSessionRequest.Restart);
        StartRecordedCommand = Request(DeskSessionRequest.StartRecorded);
        SaveCommand = Request(DeskSessionRequest.Save);
        LoadCommand = Request(DeskSessionRequest.Load);
        RestoreCommand = Request(DeskSessionRequest.RestoreCheckpoint);
        Refresh();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event Action<DeskSessionRequest>? SessionRequested;

    public IReadOnlyList<DeskPageKey> Pages { get; }

    public IReadOnlyList<DeskTerminalLine> Lines { get; private set; } = [];

    public ICommand ExecuteCommand { get; }
    public ICommand TrainingNoneCommand { get; }
    public ICommand TrainingChecklistCommand { get; }
    public ICommand TrainingGuidedCommand { get; }
    public ICommand PlantManualCommand { get; }
    public ICommand PlantAssistedCommand { get; }
    public ICommand PlantSupervisoryCommand { get; }
    public ICommand HoldPointCommand { get; }
    public ICommand CheckpointCommand { get; }
    public ICommand VerifyCommand { get; }
    public ICommand RestartCommand { get; }
    public ICommand StartRecordedCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand RestoreCommand { get; }

    public bool IsCommandsPage => _computer.IsCommandsPageSelected;

    public bool IsModesPage => _computer.IsModesPageSelected;

    public bool IsSessionPage => _computer.IsSessionPageSelected;

    public bool IsReadingPage => !IsCommandsPage && !IsModesPage && !IsSessionPage;

    public bool CanExecute => SelectedCommand?.CanDispatch == true;

    public bool IsTrainingNone => Snapshot.Modes?.TrainingAssistance == TrainingGuidanceMode.Hidden;

    public bool IsTrainingChecklist => Snapshot.Modes?.TrainingAssistance == TrainingGuidanceMode.ChecklistOnly;

    public bool IsTrainingGuided => Snapshot.Modes?.TrainingAssistance == TrainingGuidanceMode.Guided;

    public bool IsPlantManual => EffectiveAuthority == PlantControlAuthorityMode.Manual;

    public bool IsPlantAssisted => EffectiveAuthority == PlantControlAuthorityMode.Assisted;

    public bool IsPlantSupervisory => EffectiveAuthority == PlantControlAuthorityMode.SupervisoryAutomatic;

    public bool IsRecording => Snapshot.Session?.RecorderActive == true;

    public bool CanRestore => IsRecording && _computer.SelectedSessionCheckpoint is not null;

    private OperatorComputerSnapshot Snapshot => _computer.Snapshot;

    private PlantControlAuthorityMode? EffectiveAuthority => Snapshot.Modes is { PlantControlAuthority.IsAvailable: true } modes ? modes.PlantControlAuthority.EffectiveAuthority : null;

    /// <summary>The list keeps the command as it was when chosen: its availability is read from the current one.</summary>
    private OperatorComputerCommandSnapshot? SelectedCommand => _computer.SelectedCommand is not { } selected ? null
        : Snapshot.Commands?.Commands.FirstOrDefault(command => command.EntryId == selected.EntryId) ?? selected;

    public void Open(OperatorComputerPageId page)
    {
        _computer.SelectPage(page);
        _offset = 0;
        Refresh();
    }

    /// <summary>Moves the selection of a list page, or scrolls a page that is only read.</summary>
    public void Move(int rows)
    {
        if (IsCommandsPage)
        {
            SelectCommand(CommandIndex() + rows);
        }
        else if (IsSessionPage && _computer.SessionCheckpoints.Count > 0)
        {
            SelectCheckpoint(CheckpointIndex() + rows);
        }
        else
        {
            _offset = Math.Max(0, _offset + rows);
        }

        Refresh();
    }

    public void ClickRow(int row)
    {
        var index = row - _listRow;
        if (index < 0 || index >= _listCount)
        {
            return;
        }

        if (IsCommandsPage)
        {
            SelectCommand(index + _offset);
        }
        else
        {
            SelectCheckpoint(index + _offset);
        }

        Refresh();
    }

    public void Refresh()
    {
        foreach (var key in Pages)
        {
            key.IsSelected = key.Page == _computer.SelectedPage.Id;
        }

        var lines = new List<DeskTerminalLine>(DeskTerminal.Rows)
        {
            new($" COMPUTER DI SALA   {ComputerText.PageTitle(_computer.SelectedPage.Id),-38}{DeskText.Time(Snapshot.RuntimeStatus.LogicalStep, _stepDuration)}  {RunState(),-9}", CrtCellAttributes.Intense),
            new(Rule),
        };
        var hint = IsCommandsPage ? BuildCommands(lines) : IsSessionPage ? BuildSession(lines) : BuildText(lines);
        while (lines.Count < DeskTerminal.Rows - 2)
        {
            lines.Add(new DeskTerminalLine(string.Empty));
        }

        lines.Add(new DeskTerminalLine(Rule));
        lines.Add(new DeskTerminalLine(" " + hint));
        Lines = lines;
        Notify(string.Empty);
    }

    private string BuildText(List<DeskTerminalLine> lines)
    {
        _listCount = 0;
        var text = _computer.SelectedPage.Id switch
        {
            OperatorComputerPageId.Guidance => ComputerText.Guidance(Snapshot.Guidance, _stepDuration),
            OperatorComputerPageId.Info => ComputerText.Information(Snapshot.Information),
            OperatorComputerPageId.Alarms => ComputerText.Alarms(Snapshot.Alarms, _stepDuration),
            OperatorComputerPageId.Modes => ComputerText.Modes(Snapshot.Modes),
            OperatorComputerPageId.Diagnostics => ComputerText.Diagnostics(Snapshot.Diagnostics),
            _ => ComputerText.Log(Snapshot.Log, _stepDuration),
        };
        _offset = Math.Clamp(_offset, 0, Math.Max(0, text.Count - BodyRows));
        lines.AddRange(text.Skip(_offset).Take(BodyRows).Select(static line => new DeskTerminalLine(" " + line, line.StartsWith("[ ORA ]", StringComparison.Ordinal) ? CrtCellAttributes.Intense : CrtCellAttributes.None)));
        return text.Count <= BodyRows ? "FINE DELLA PAGINA" : $"RIGHE {_offset + 1}-{Math.Min(text.Count, _offset + BodyRows)} DI {text.Count}   FRECCE O SU/GIU PER SCORRERE";
    }

    private string BuildCommands(List<DeskTerminalLine> lines)
    {
        var commands = _computer.CommandEntries;
        var selected = CommandIndex();
        _offset = Window(_offset, selected, commands.Count, CommandRows);
        _listRow = FirstBodyRow;
        _listCount = Math.Min(CommandRows, commands.Count - _offset);
        for (var index = _offset; index < _offset + _listCount; index++)
        {
            lines.Add(new DeskTerminalLine(
                $" {(commands[index].CanDispatch ? "PRONTO    " : "BLOCCATO  ")}{ComputerText.CommandName(commands[index])}",
                index == selected ? CrtCellAttributes.Inverse : CrtCellAttributes.None));
        }

        while (lines.Count < FirstBodyRow + CommandRows)
        {
            lines.Add(new DeskTerminalLine(string.Empty));
        }

        lines.Add(new DeskTerminalLine(Rule));
        if (SelectedCommand is { } command)
        {
            lines.Add(new DeskTerminalLine(" " + ComputerText.CommandName(command) + (command.CanDispatch ? ": PRONTO" : ": BLOCCATO, " + ComputerText.BlockReason(command)), CrtCellAttributes.Intense));
            lines.AddRange(ComputerText.Wrap("Effetto: " + ComputerText.CommandEffect(command.Command.Kind), " ").Select(static line => new DeskTerminalLine(line)));
        }

        lines.Add(new DeskTerminalLine(string.Empty));
        lines.AddRange(ComputerText.Response(_computer.LastCommandObservedResponse, _stepDuration)
            .Take(Math.Max(0, DeskTerminal.Rows - 2 - lines.Count)).Select(static line => new DeskTerminalLine(" " + line)));
        return commands.Count == 0 ? "NESSUN COMANDO" : $"COMANDO {selected + 1} DI {commands.Count}   FRECCE: SCEGLI   INVIO: ESEGUI";
    }

    private string BuildSession(List<DeskTerminalLine> lines)
    {
        lines.AddRange(ComputerText.Session(Snapshot.Session, _stepDuration).Select(static line => new DeskTerminalLine(" " + line)));
        var checkpoints = _computer.SessionCheckpoints;
        var selected = CheckpointIndex();
        var room = DeskTerminal.Rows - 2 - lines.Count;
        _offset = Window(_offset, selected, checkpoints.Count, room);
        _listRow = lines.Count;
        _listCount = Math.Min(room, checkpoints.Count - _offset);
        for (var index = _offset; index < _offset + _listCount; index++)
        {
            lines.Add(new DeskTerminalLine("   " + ComputerText.Checkpoint(checkpoints[index], _stepDuration), index == selected ? CrtCellAttributes.Inverse : CrtCellAttributes.None));
        }

        return checkpoints.Count == 0 ? "NESSUN PUNTO SALVATO" : $"PUNTO {selected + 1} DI {checkpoints.Count}   FRECCE: SCEGLI   RIPRENDI: TORNA A QUEL PUNTO";
    }

    /// <summary>First row to show so that the selected one stays visible.</summary>
    internal static int Window(int offset, int selected, int count, int rows) =>
        Math.Clamp(Math.Clamp(offset, selected - rows + 1, Math.Max(0, selected)), 0, Math.Max(0, count - rows));

    private int CommandIndex()
    {
        for (var index = 0; index < _computer.CommandEntries.Count; index++)
        {
            if (_computer.CommandEntries[index].EntryId == _computer.SelectedCommand?.EntryId)
            {
                return index;
            }
        }

        return 0;
    }

    private void SelectCommand(int index)
    {
        if (_computer.CommandEntries.Count > 0)
        {
            _computer.SelectedCommand = _computer.CommandEntries[Math.Clamp(index, 0, _computer.CommandEntries.Count - 1)];
        }
    }

    private int CheckpointIndex()
    {
        for (var index = 0; index < _computer.SessionCheckpoints.Count; index++)
        {
            if (_computer.SessionCheckpoints[index] == _computer.SelectedSessionCheckpoint)
            {
                return index;
            }
        }

        return 0;
    }

    private void SelectCheckpoint(int index)
    {
        if (_computer.SessionCheckpoints.Count > 0)
        {
            _computer.SelectedSessionCheckpoint = _computer.SessionCheckpoints[Math.Clamp(index, 0, _computer.SessionCheckpoints.Count - 1)];
        }
    }

    private void Execute()
    {
        if (!IsCommandsPage || SelectedCommand is not { } command)
        {
            return;
        }

        var name = ComputerText.CommandName(command);
        _computer.ExecuteSelectedCommandCommand.Execute(null);
        var accepted = _computer.LastCommandObservedResponse.Status == OperatorComputerCommandDispatchObservationStatus.Accepted;
        _report(accepted ? $"{name}: RICHIESTA INVIATA"
            : $"{name}: RIFIUTATO. {(command.CanDispatch ? _computer.CommandConsoleStatus : ComputerText.BlockReason(command))}", !accepted);
        Refresh();
    }

    private DelegateCommand Mode(string name, ICommand command) => new(() =>
    {
        command.Execute(null);
        var status = _computer.ModesStatus;
        var refused = status.Contains("NOT CHANGED", StringComparison.Ordinal) || status.Contains("BLOCKED", StringComparison.Ordinal);
        _report(refused ? $"{name}: RIFIUTATO. {status}" : $"{name}: RICHIESTA INVIATA", refused);
        Refresh();
    });

    private DelegateCommand Session(string name, ICommand command) => new(() =>
    {
        command.Execute(null);
        var status = _computer.SessionStatus;
        var refused = status.Contains("BLOCKED", StringComparison.Ordinal);
        _report(refused ? $"{name}: NON RIUSCITO. {SessionReason(status)}" : $"{name}: FATTO", refused);
        Refresh();
    });

    private DelegateCommand Request(DeskSessionRequest request) => new(() => SessionRequested?.Invoke(request));

    internal static string SessionReason(string reason) =>
        reason.Contains("Pause the runtime", StringComparison.Ordinal) ? "PRIMA METTI IN PAUSA"
        : reason.Contains("recorder is not active", StringComparison.Ordinal) ? "LA REGISTRAZIONE NON È ATTIVA: PREMI REGISTRA"
        : reason.Contains("Select a replay-backed checkpoint", StringComparison.Ordinal) ? "NESSUN PUNTO SCELTO"
        : reason;

    private string RunState() => Snapshot.RuntimeStatus.RunState switch
    {
        ControlRoomRunState.Running => "IN MARCIA",
        ControlRoomRunState.Paused => "IN PAUSA",
        _ => string.Empty,
    };

    private void Notify([CallerMemberName] string? property = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

/// <summary>One page key of the computer. Its lamp follows <see cref="IsSelected"/>.</summary>
public sealed class DeskPageKey(OperatorComputerPageId page, string title, ICommand command) : INotifyPropertyChanged
{
    private bool _isSelected;

    public event PropertyChangedEventHandler? PropertyChanged;

    public OperatorComputerPageId Page { get; } = page;

    public string Title { get; } = title;

    public ICommand Command { get; } = command;

    public bool IsSelected
    {
        get => _isSelected;
        internal set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }
    }
}
