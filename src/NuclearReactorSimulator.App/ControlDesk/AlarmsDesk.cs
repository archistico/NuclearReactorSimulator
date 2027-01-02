using System.ComponentModel;
using System.Runtime.CompilerServices;
using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>One alarm window. Its light follows the annunciator of the simulator, never the click.</summary>
public sealed class AlarmTile : INotifyPropertyChanged
{
    private ControlRoomAlarmPresentationSnapshot? _published;
    private bool _isSelected;
    private long _revision;

    public event PropertyChangedEventHandler? PropertyChanged;

    public AlarmSnapshot? State { get; private set; }

    public bool IsSelected
    {
        get => _isSelected;
        internal set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                Notify();
            }
        }
    }

    internal void Update(ControlRoomAlarmPresentationSnapshot alarm)
    {
        if (alarm == _published)
        {
            return;
        }

        // The indicator only accepts increasing revisions, so an old state can never overwrite a new one.
        _published = alarm;
        State = new AlarmSnapshot(
            alarm.AlarmId,
            0,
            ++_revision,
            DateTimeOffset.UnixEpoch,
            alarm.Severity switch { ControlRoomAlarmSeverity.Trip => AlarmPriority.Critical, ControlRoomAlarmSeverity.Warning => AlarmPriority.Warning, _ => AlarmPriority.Advisory },
            DeskText.Alarm(alarm.AlarmId, alarm.Title),
            alarm.ConditionActive,
            alarm.IsAnnunciated,
            alarm.IsAcknowledged,
            CanAcknowledge: false,
            CanReset: false);
        Notify(nameof(State));
    }

    private void Notify([CallerMemberName] string? property = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

/// <summary>Values of the alarm screen.</summary>
public sealed record AlarmsDesk(
    string FirstText,
    string SelectedText,
    bool CanAcknowledge,
    bool CanReset,
    bool CanAcknowledgeAll,
    bool CanResetAll,
    bool CanResetProtection,
    string ProtectionText,
    IReadOnlyList<DeskTerminalLine> Events)
{
    public static AlarmsDesk From(
        ControlRoomSnapshot snapshot,
        ControlRoomOperationalHistorySnapshot history,
        int selectedAlarmIndex,
        TimeSpan? stepDuration)
    {
        var alarms = snapshot.AlarmEvents.Alarms;
        var selected = alarms.ElementAtOrDefault(selectedAlarmIndex);
        return new AlarmsDesk(
            First(alarms),
            selected is null ? "NESSUN ALLARME" : $"{DeskText.Alarm(selected.AlarmId, selected.Title)}: {State(selected)}",
            selected?.CanAcknowledge == true,
            selected?.CanReset == true,
            alarms.Any(static alarm => alarm.CanAcknowledge),
            alarms.Any(static alarm => alarm.CanReset),
            snapshot.ProtectionReset.CanResetNow,
            DeskText.ProtectionReset(snapshot.ProtectionReset),
            BuildEvents(history, stepDuration));
    }

    /// <summary>The group marked by the simulator, or the oldest activation among the alarms still on.</summary>
    private static string First(IReadOnlyList<ControlRoomAlarmPresentationSnapshot> alarms)
    {
        var first = alarms.Where(static alarm => alarm.IsAnnunciated && alarm.ActivationSequence is not null)
            .OrderByDescending(static alarm => alarm.IsFirstOut)
            .ThenBy(static alarm => alarm.ActivationSequence)
            .FirstOrDefault();
        return first is null ? "NESSUNO" : DeskText.Alarm(first.AlarmId, first.Title);
    }

    private static string State(ControlRoomAlarmPresentationSnapshot alarm) => alarm.AnnunciatorState switch
    {
        ControlRoomAlarmAnnunciatorState.ActiveUnacknowledged => "attivo, da tacitare",
        ControlRoomAlarmAnnunciatorState.ActiveAcknowledged => "attivo, tacitato",
        ControlRoomAlarmAnnunciatorState.ReturnedUnacknowledged => "rientrato, da tacitare",
        ControlRoomAlarmAnnunciatorState.ReturnedAcknowledged => "rientrato, da ripristinare",
        _ => "spento",
    };

    private static List<DeskTerminalLine> BuildEvents(ControlRoomOperationalHistorySnapshot history, TimeSpan? stepDuration)
    {
        var lines = new List<DeskTerminalLine>
        {
            new(" CRONOLOGIA DEGLI ALLARMI, DAL PIÙ RECENTE", CrtCellAttributes.Intense),
            new(new string('─', DeskTerminal.Columns)),
        };
        if (history.Events.Count == 0)
        {
            lines.Add(new DeskTerminalLine(" Nessun evento dall'inizio della sessione."));
        }

        lines.AddRange(history.Events.Take(DeskTerminal.Rows - lines.Count).Select(item => new DeskTerminalLine(
            " " + ComputerText.AlarmEvent(item.LogicalStep, item.AlarmId, item.AlarmTitle, item.Kind.ToString(), stepDuration),
            item.Kind == ControlRoomAlarmEventKind.Activated ? CrtCellAttributes.Intense : CrtCellAttributes.None)));
        return lines;
    }
}
