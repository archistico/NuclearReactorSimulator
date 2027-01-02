using System.Globalization;
using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.MissionPerformance;
using NuclearReactorSimulator.Application.Scenarios.Challenges;
using NuclearReactorSimulator.Application.Scenarios.Challenges.Scoring;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the mission screen. Scores and states are those of the challenge, only the wording is here.</summary>
public sealed record MissionDesk(
    bool HasMission,
    string Title,
    string Description,
    string StateText,
    bool IsFailed,
    string TimeText,
    string NextDemandText,
    DeskReading Demand,
    DeskReading Requested,
    DeskReading Output,
    CounterSnapshot Score,
    string GradeText,
    bool HasSafetyFailure,
    string DimensionsText,
    IReadOnlyList<MissionPerformanceTimelineEntrySnapshot> Timeline)
{
    private const int FirstEventRow = 2;

    private static readonly IReadOnlyDictionary<string, (string Title, string Description)> Objectives = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        ["Prepare main circulation"] = ("Prepara la circolazione principale", "Avvia la pompa principale tenendo il reattore spento e le valvole chiuse."),
        ["Stabilize low-load operation"] = ("Stabilizza il basso carico", "Collega il generatore alla rete e raggiungi un basso carico stabile."),
        ["Manoeuvre power deliberately"] = ("Segui la richiesta della rete", "Aumenta e poi riduci il carico seguendo la domanda, con i comandi della schermata RETE."),
        ["Observe plant feedback"] = ("Osserva la risposta dell'impianto", "Dopo la variazione di carico guarda temperature e vuoto finché l'impianto è stabile."),
        ["Perform normal shutdown"] = ("Spegni normalmente", "Porta il carico a zero, apri l'interruttore, inserisci le barre e lascia la pompa in marcia. Senza SCRAM."),
        ["Observe load rejection"] = ("Gestisci la perdita del carico", "Il generatore è scattato: controlla interruttore, giri e potenza, poi riporta l'impianto in ordine."),
    };

    public static MissionDesk From(MissionPerformanceSnapshot? mission, TimeSpan? stepDuration)
    {
        if (mission is null)
        {
            return new MissionDesk(
                false,
                "NESSUNA MISSIONE",
                "L'impianto è in esercizio libero. Una missione si sceglie all'avvio del programma.",
                DeskReading.MissingText,
                false,
                DeskReading.MissingText,
                DeskReading.MissingText,
                DeskReading.Missing,
                DeskReading.Missing,
                DeskReading.Missing,
                CounterSnapshot.Empty,
                DeskReading.MissingText,
                false,
                string.Empty,
                []);
        }

        var (title, description) = Objectives.GetValueOrDefault(mission.ObjectiveTitle, (mission.ObjectiveTitle, mission.ObjectiveDescription));
        var score = mission.Score;
        return new MissionDesk(
            true,
            title,
            description,
            Lifecycle(mission.LifecycleState.ToString()),
            mission.LifecycleState == ChallengeLifecycleState.Failed,
            RemainingTime(mission, stepDuration),
            mission.Demand is { NextScheduledDemandChangeLogicalStep: { } next, NextScheduledDemandMegawatts: { } demand }
                ? FormattableString.Invariant($"Alle {DeskText.Time(next, stepDuration)} la rete chiederà {demand:0.0} MWe")
                : "Nessun cambio di richiesta previsto",
            DeskReading.From(mission.Demand.ExternalDemandAvailable ? mission.Demand.ExternalDemandMegawatts : null, "MWe", 0d, 10d),
            DeskReading.From(mission.Demand.RequestedGeneratorLoadMegawatts, "MWe", 0d, 10d),
            DeskReading.From(mission.Demand.ActualElectricalOutputMegawatts, "MWe", 0d, 10d),
            new CounterSnapshot(
                new CounterReading(score.FinalPercentage is { } value ? Math.Round(value, 1) : null, score.FinalPercentage is null ? SignalQuality.Unavailable : SignalQuality.Good),
                CounterSnapshot.Empty.Partial),
            Grade(score.Grade),
            score.DominanceOutcome == ChallengeScoreDominanceOutcome.CriticalSafetyFailure || mission.RecentEvents.Any(static item => item.IsCritical),
            string.Join(Environment.NewLine, score.Dimensions.Select(static item => FormattableString.Invariant($"{Dimension(item.Kind)}: {item.AwardedPoints:0.#} su {item.MaximumPoints:0.#}") + (item.IsEvidenceAvailable ? string.Empty : ", non ancora valutato"))),
            [.. mission.Timeline.OrderByDescending(static item => item.LogicalStep).ThenByDescending(static item => item.SourceSequence ?? long.MinValue)]);
    }

    /// <summary>Terminal page of the events; the selected one is highlighted.</summary>
    public IReadOnlyList<DeskTerminalLine> BuildTimeline(int selected, int offset, TimeSpan? stepDuration)
    {
        var lines = new List<DeskTerminalLine>
        {
            new(" EVENTI DELLA MISSIONE, DAL PIÙ RECENTE", CrtCellAttributes.Intense),
            new(new string('─', DeskTerminal.Columns)),
        };
        if (Timeline.Count == 0)
        {
            lines.Add(new DeskTerminalLine(HasMission ? " Nessun evento." : " Nessuna missione in corso."));
        }

        lines.AddRange(Timeline.Skip(offset).Take(VisibleEvents).Select((item, row) => new DeskTerminalLine(
            $" {DeskText.Time(item.LogicalStep, stepDuration)}  {Describe(item)}",
            row + offset == selected ? CrtCellAttributes.Inverse : item.IsCritical ? CrtCellAttributes.Intense : CrtCellAttributes.None)));
        return lines;
    }

    public const int VisibleEvents = DeskTerminal.Rows - FirstEventRow;

    public static int EventAtRow(int row, int offset) => row - FirstEventRow + offset;

    /// <summary>Screen of the desk that shows the matter of an event, when there is one.</summary>
    public static ControlDeskScreen? ScreenOf(MissionPerformanceTimelineEntrySnapshot item) => item.DrillDownTarget?.WorkspaceId switch
    {
        ControlRoomWorkspaceId.Overview => ControlDeskScreen.Plant,
        ControlRoomWorkspaceId.Reactor => ControlDeskScreen.Reactor,
        ControlRoomWorkspaceId.PrimaryCircuit => ControlDeskScreen.Primary,
        ControlRoomWorkspaceId.TurbineSecondary => ControlDeskScreen.Turbine,
        ControlRoomWorkspaceId.Electrical => ControlDeskScreen.Grid,
        ControlRoomWorkspaceId.AlarmsEvents => ControlDeskScreen.Alarms,
        ControlRoomWorkspaceId.OperatorComputer => ControlDeskScreen.Computer,
        ControlRoomWorkspaceId.MissionPerformance => ControlDeskScreen.Mission,
        _ => null,
    };

    internal static bool HasObjective(string title) => Objectives.ContainsKey(title);

    private static string Describe(MissionPerformanceTimelineEntrySnapshot item) => item.Kind switch
    {
        // Published as "From -> To: reason".
        MissionPerformanceTimelineEntryKind.Objective when item.Summary.Split(" -> ", 2) is [_, var rest] => $"MISSIONE {Lifecycle(rest.Split(':')[0])}",
        MissionPerformanceTimelineEntryKind.Demand => "LA RETE CHIEDE " + item.Summary.Replace("External grid demand -> ", string.Empty, StringComparison.Ordinal).TrimEnd('.'),
        MissionPerformanceTimelineEntryKind.Scoring => "PUNTEGGIO " + item.Summary.Split(' ')[0].Replace("Score=", string.Empty, StringComparison.Ordinal),
        MissionPerformanceTimelineEntryKind.OperatorAction => ComputerText.RecordedEvent("OperatorAction", item.SourceId, item.Summary),
        MissionPerformanceTimelineEntryKind.Alarm => ComputerText.RecordedEvent("Alarm", item.SourceId, item.Summary),
        MissionPerformanceTimelineEntryKind.Protection => ComputerText.RecordedEvent("ProtectionTransition", item.SourceId, item.Summary),
        MissionPerformanceTimelineEntryKind.Fault => ComputerText.RecordedEvent("FaultTransition", item.SourceId, item.Summary),
        _ => item.Summary,
    };

    private static string RemainingTime(MissionPerformanceSnapshot mission, TimeSpan? stepDuration) => mission switch
    {
        { TerminalLogicalStep: { } end } => $"Conclusa alle {DeskText.Time(end, stepDuration)}",
        { TargetWindowStartLogicalStep: { } start } when mission.LogicalStep < start => $"Da concludere tra {DeskText.Time(start, stepDuration)} e {(mission.TargetWindowEndLogicalStep is { } end ? DeskText.Time(end, stepDuration) : DeskReading.MissingText)}",
        { TargetWindowEndLogicalStep: { } end } => $"Tempo rimasto {DeskText.Time(Math.Max(0, end - mission.LogicalStep), stepDuration)}",
        _ => "Senza limite di tempo",
    };

    private static string Lifecycle(string state) => state switch
    {
        nameof(ChallengeLifecycleState.NotStarted) => "NON INIZIATA",
        nameof(ChallengeLifecycleState.Ready) => "PRONTA",
        nameof(ChallengeLifecycleState.Active) => "IN CORSO",
        nameof(ChallengeLifecycleState.Completed) => "COMPLETATA",
        nameof(ChallengeLifecycleState.Failed) => "FALLITA",
        nameof(ChallengeLifecycleState.Cancelled) => "ANNULLATA",
        _ => state,
    };

    private static string Grade(ChallengeScoreGrade? grade) => grade switch
    {
        null => DeskReading.MissingText,
        ChallengeScoreGrade.IncompleteEvidence => "PROVVISORIO",
        ChallengeScoreGrade.Unsafe => "NON SICURO",
        ChallengeScoreGrade.ProcedureFailure => "PROCEDURA NON RISPETTATA",
        ChallengeScoreGrade.NeedsImprovement => "DA MIGLIORARE",
        ChallengeScoreGrade.Satisfactory => "SUFFICIENTE",
        ChallengeScoreGrade.Proficient => "BUONO",
        ChallengeScoreGrade.Excellent => "OTTIMO",
        _ => grade.Value.ToString().ToUpper(CultureInfo.InvariantCulture),
    };

    private static string Dimension(ChallengeScoreDimensionKind kind) => kind switch
    {
        ChallengeScoreDimensionKind.SafetyProtectionDiscipline => "Sicurezza",
        ChallengeScoreDimensionKind.ProcedureRequiredActions => "Procedura",
        ChallengeScoreDimensionKind.StabilityOperatingQuality => "Stabilità",
        ChallengeScoreDimensionKind.DemandTracking => "Richiesta seguita",
        ChallengeScoreDimensionKind.LogicalTimeCompletionEfficiency => "Tempo",
        _ => kind.ToString(),
    };
}
