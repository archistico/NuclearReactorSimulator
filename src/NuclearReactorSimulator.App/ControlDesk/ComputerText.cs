using System.Globalization;
using System.Text.RegularExpressions;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.OperatorComputer;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>
/// Italian pages of the computer. The facts come from the snapshot of the existing operator computer; only the wording is here.
/// A text that has no translation is shown as the simulator publishes it.
/// </summary>
internal static partial class ComputerText
{
    public const int Width = 78;

    private static readonly IReadOnlyDictionary<string, string> Titles = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // Procedure of the desktop scenario.
        ["POWER MANOEUVRING / NORMAL SHUTDOWN"] = "VARIAZIONE DI POTENZA E SPEGNIMENTO NORMALE",
        ["Verify M7.5 handoff"] = "Verifica la partenza",
        ["Raise electrical load deliberately"] = "Aumenta il carico elettrico",
        ["Observe thermal/void feedback"] = "Osserva temperature e vuoto",
        ["Reduce load for shutdown"] = "Riduci il carico",
        ["Unload generator"] = "Porta il generatore a zero",
        ["Open generator breaker"] = "Apri l'interruttore",
        ["Complete controlled reactor shutdown"] = "Spegni il reattore",
        ["Establish post-shutdown cooling"] = "Raffredda dopo lo spegnimento",

        // Training checkpoints.
        ["Generator disconnected"] = "Generatore staccato",
        ["Generator unloaded"] = "Generatore a zero",
        ["Deliberate load increase"] = "Carico aumentato",
        ["Post-shutdown circulation"] = "Circolazione dopo lo spegnimento",
        ["Reactor shutdown"] = "Reattore spento",
        ["Controlled load reduction"] = "Carico ridotto",
        ["Stable low-load handoff"] = "Partenza stabile a basso carico",
        ["Temperature feedback observed"] = "Effetto delle temperature osservato",
        ["Void feedback observed"] = "Effetto del vuoto osservato",
        ["Xenon boundary respected"] = "Limite sullo xeno rispettato",

        // Diagnostic checks.
        ["Instrumentation healthy"] = "Strumenti in ordine",
        ["Protection clear"] = "Nessuna protezione scattata",
        ["Main circulation established"] = "Circolazione principale attiva",
        ["Generator paralleled"] = "Generatore in parallelo",
        ["Stable low-load parallel operation"] = "Parallelo stabile a basso carico",
        ["Load increase established"] = "Carico aumentato",
        ["Load reduced"] = "Carico ridotto",
        ["Temperature feedback observable"] = "Temperature visibili",
        ["Void feedback observable"] = "Vuoto visibile",
        ["Xenon boundary explicit"] = "Limite sullo xeno dichiarato",
        ["Reactor shutdown established"] = "Reattore spento",
        ["Post-shutdown cooling established"] = "Raffreddamento dopo lo spegnimento",

        // Measured values.
        ["REACTOR"] = "REATTORE",
        ["PRIMARY"] = "PRIMARIO",
        ["TURBINE / SECONDARY"] = "TURBINA E CONDENSATORE",
        ["ELECTRICAL"] = "RETE ELETTRICA",
        ["PROTECTION / SIGNAL HEALTH"] = "PROTEZIONI E SEGNALI",
        ["THERMAL POWER"] = "Potenza termica",
        ["REACTOR PERIOD"] = "Periodo",
        ["TOTAL REACTIVITY"] = "Reattività totale",
        ["ROD WITHDRAWAL"] = "Barre estratte",
        ["XENON REACTIVITY"] = "Reattività dello xeno",
        ["PRIMARY INVENTORY"] = "Massa nel primario",
        ["TURBINE SHAFT POWER"] = "Potenza all'albero",
        ["STEAM FLOW"] = "Portata di vapore",
        ["CONDENSER HEAT REJECTION"] = "Calore ceduto",
        ["GROSS OUTPUT"] = "Potenza elettrica",
        ["GRID FREQUENCY"] = "Frequenza di rete",
        ["GRID VOLTAGE"] = "Tensione di rete",
        ["GRID PHASE"] = "Angolo di rete",
        ["REACTOR SCRAM"] = "SCRAM",
        ["TURBINE TRIP"] = "Scatto turbina",
        ["GENERATOR TRIP"] = "Scatto generatore",
        ["MEASURED SIGNALS"] = "Segnali validi",
        ["ACTIVE"] = "ATTIVO",
        ["CLEAR"] = "NO",

        // Values watched after a command.
        ["RUNTIME STATE"] = "Simulazione",
        ["LOGICAL STEP"] = "Passo",
        ["GROSS ELECTRICAL OUTPUT"] = "Potenza elettrica",
        ["REACTOR THERMAL POWER"] = "Potenza termica",
        ["TURBINE ROTOR SPEED"] = "Giri turbina",
        ["AVERAGE ROD WITHDRAWAL"] = "Barre estratte",
        ["CONTROL-VALVE MANUAL DEMAND"] = "Posizione chiesta alla valvola",
        ["TURBINE ADMISSION TRAIN VALVE POSITION"] = "Posizione della valvola",
        ["EFFECTIVE TURBINE STEAM FLOW"] = "Vapore in turbina",
        ["ALARM STATE"] = "Stato degli allarmi",
        ["ALARM ACKNOWLEDGEMENT STATE"] = "Allarme tacitato",
        ["ALARM ANNUNCIATOR STATE"] = "Allarme acceso",
        ["GENERATOR BREAKER STATE"] = "Interruttore chiuso",
        ["MCP RUN/STOP STATE"] = "Pompa in marcia",
        ["CONTROL-VALVE MODE"] = "Valvola in manuale",

        // Trends, controllers and scenarios.
        ["Reactor thermal power"] = "Potenza termica",
        ["Turbine shaft power"] = "Potenza all'albero",
        ["Gross grid exchange"] = "Potenza in rete",
        ["flow-control"] = "Portata primaria",
        ["power-control"] = "Potenza reattore",
        ["hotwell-control"] = "Pozzo caldo",
        ["level-control"] = "Livello corpo cilindrico",
        ["pressure-control"] = "Pressione vapore",
        ["speed-control"] = "Giri turbina",
        ["Integrated Normal Operations Training — Exact-v10 Production"] = "Esercizio normale completo, versione 10",
        ["Cold Shutdown & Pre-Startup"] = "Impianto freddo e preparazione all'avvio",
        ["Grid Synchronization & Load Increase"] = "Sincronismo con la rete e primo carico",
        ["Power Manoeuvring & Normal Shutdown"] = "Variazione di potenza e spegnimento normale",
        ["Generator Trip / Load Rejection"] = "Scatto del generatore e perdita del carico",
    };

    private static readonly IReadOnlyDictionary<string, string> Instructions = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Verify M7.5 handoff"] = "Controlla che il generatore sia in parallelo a basso carico, senza scatti e con la pompa in marcia.",
        ["Raise electrical load deliberately"] = "Nella schermata RETE scegli il carico e premi CONFERMA. Massimo 6 MWe; reattore e turbina seguono a 0,2 MWe al minuto.",
        ["Observe thermal/void feedback"] = "Tieni fermo il carico e guarda temperature e vuoto nella schermata REATTORE. Lo xeno non è disponibile.",
        ["Reduce load for shutdown"] = "Nella schermata RETE abbassa il carico: il reattore lo segue. SCRAM e scatti non servono per uno spegnimento normale.",
        ["Unload generator"] = "Porta il carico a zero e aspetta che la potenza consegnata sia quasi nulla.",
        ["Open generator breaker"] = "Con il generatore a zero premi APRI nella schermata RETE.",
        ["Complete controlled reactor shutdown"] = "Inserisci le barre e poi fermale, finché la potenza termica è quasi nulla. Tieni SCRAM per le emergenze.",
        ["Establish post-shutdown cooling"] = "Lascia la pompa principale in marcia e controlla le temperature. I giri della turbina scendono da soli.",
    };

    /// <summary>Phrases of the diagnostic observations: the numbers between them stay those of the simulator.</summary>
    private static readonly (string Published, string Italian)[] ObservationPhrases =
    [
        ("Measured signals: ", "segnali "),
        (" valid", " validi"),
        ("One or more protection trips are active", "almeno uno scatto attivo"),
        ("No reactor/turbine/generator trip active", "nessuno scatto attivo"),
        ("Main-circulation pumps running: ", "pompe in marcia "),
        ("Closed generator breakers: ", "interruttori chiusi "),
        ("Open generator breakers: ", "interruttori aperti "),
        ("Parallel low load ", "carico "),
        ("speed stable=True", "giri stabili"),
        ("speed stable=False", "giri non stabili"),
        ("Low-load electrical output unavailable", "potenza elettrica non disponibile"),
        ("Declared-field top gross electrical load: ", "carico "),
        ("Increased gross electrical load: ", "carico "),
        ("Reduced gross electrical load: ", "carico "),
        ("Gross electrical output unavailable", "potenza elettrica non disponibile"),
        ("Gross electrical output: ", "potenza elettrica "),
        ("No core-zone temperature diagnostics published", "temperature non disponibili"),
        ("Core-zone temperatures observable across 1 zone(s); fuel ", "combustibile "),
        ("Core-zone void diagnostics unavailable", "vuoto non disponibile"),
        ("Core-zone void observable: ", "vuoto "),
        ("Xenon reactivity remains explicitly unavailable at the M5.7 operational snapshot boundary", "xeno non disponibile, come dichiarato"),
        ("Unexpected quantitative xenon value published", "valore di xeno inatteso"),
        ("Reactor shutdown state unavailable", "stato del reattore non disponibile"),
        ("Post-shutdown cooling state unavailable", "raffreddamento non disponibile"),
        ("Post-shutdown cooling: reactor ", "reattore "),
        ("Reactor ", "reattore "),
        ("maximum rod withdrawal ", "barre estratte "),
        ("MCP ", "pompe "),
        ("MWth", "MW"),
        ("breakers open=True", "interruttore aperto"),
        ("breakers open=False", "interruttore chiuso"),
    ];

    public static string Title(string published) => Titles.GetValueOrDefault(published, published);

    public static bool HasTitle(string published) => Titles.ContainsKey(published);

    public static string Instruction(string title, string published) => Instructions.GetValueOrDefault(title, published);

    public static bool HasInstruction(string title) => Instructions.ContainsKey(title);

    public static string Observation(string published) =>
        LongNumber().Replace(
            ObservationPhrases.Aggregate(published, static (text, phrase) => text.Replace(phrase.Published, phrase.Italian, StringComparison.Ordinal)),
            static number => double.Parse(number.Value, CultureInfo.InvariantCulture).ToString("0.0", CultureInfo.InvariantCulture));

    public static string PageTitle(OperatorComputerPageId page) => page switch
    {
        OperatorComputerPageId.Guidance => "GUIDA",
        OperatorComputerPageId.Info => "VALORI",
        OperatorComputerPageId.Alarms => "ALLARMI",
        OperatorComputerPageId.Commands => "COMANDI",
        OperatorComputerPageId.Modes => "MODI",
        OperatorComputerPageId.Diagnostics => "DIAGNOSI",
        OperatorComputerPageId.Log => "REGISTRO",
        OperatorComputerPageId.Session => "SESSIONE",
        _ => page.ToString(),
    };

    public static List<string> Guidance(OperatorComputerGuidanceSnapshot? guidance, TimeSpan? stepDuration)
    {
        if (guidance is null)
        {
            return ["Questo esercizio non ha una guida passo per passo."];
        }

        var lines = new List<string> { Title(guidance.ProcedureTitle), $"Aiuto: {Assistance(guidance.GuidanceMode)}" };
        if (guidance.GuidanceMode == TrainingGuidanceMode.Hidden)
        {
            lines.Add(string.Empty);
            lines.Add("La guida è nascosta. Si riattiva dalla pagina MODI.");
        }

        if (guidance.IsStepByStepVisible)
        {
            foreach (var step in guidance.Steps)
            {
                lines.Add(string.Empty);
                lines.Add($"{(step.State switch { OperatorComputerGuidanceStepState.Completed => "[FATTO]", OperatorComputerGuidanceStepState.Current => "[ ORA ]", _ => "[     ]" })} {step.Sequence}. {Title(step.Title)}");
                lines.AddRange(Wrap(Instruction(step.Title, step.Instruction), "        "));
            }
        }

        if (guidance.IsChecklistVisible && guidance.TrainingCheckpoints.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("TAPPE");
            lines.AddRange(guidance.TrainingCheckpoints.Select(checkpoint =>
                $"{(checkpoint.IsSatisfied ? "[FATTO]" : "[     ]")} {Title(checkpoint.Title)}"
                + (checkpoint.FirstSatisfiedLogicalStep is { } step ? $", alle {DeskText.Time(step, stepDuration)}" : string.Empty)));
            if (guidance.TrainingScoreText is { } score)
            {
                lines.Add(score.Replace("SCORE", "Punti", StringComparison.Ordinal).Replace("PENALTIES", "penalità", StringComparison.Ordinal));
            }
        }

        return lines;
    }

    public static List<string> Information(OperatorComputerInformationSnapshot? information)
    {
        if (information is null)
        {
            return ["Valori non disponibili."];
        }

        var lines = new List<string>();
        foreach (var section in information.Sections)
        {
            if (lines.Count > 0)
            {
                lines.Add(string.Empty);
            }

            lines.Add(Title(section.Title));

            // The two published totals stay at zero whatever the plant does: the real flows are on the plant screens.
            lines.AddRange(section.Items.Where(static item => item.Label is not ("FEEDWATER TOTAL" or "STEAM EXPORT TOTAL")).Select(static item =>
                $"  {DeskTerminal.ToTerminalText(Title(item.Label)),-24}{(item.Provenance == OperatorComputerInformationProvenance.Unavailable ? DeskReading.MissingText : Value(item.ValueText)),12} {DeskTerminal.ToTerminalText(Unit(item.Unit)),-8}{Provenance(item.Provenance)}"));
        }

        return lines;
    }

    public static List<string> Alarms(OperatorComputerAlarmSnapshot? alarms, TimeSpan? stepDuration)
    {
        if (alarms is null)
        {
            return ["Allarmi non disponibili."];
        }

        var lines = new List<string> { $"Accesi {alarms.AnnunciatedCount}, da tacitare {alarms.UnacknowledgedCount}", string.Empty };
        lines.AddRange(alarms.Alarms.Select(static alarm =>
            $"  {DeskText.Alarm(alarm.AlarmId, alarm.Title)}{(alarm.CanAcknowledge ? ", da tacitare" : alarm.CanReset ? ", da ripristinare" : string.Empty)}{(alarm.IsFirstOut ? ", primo" : string.Empty)}"));
        if (alarms.Alarms.Count == 0)
        {
            lines.Add("  Nessun allarme acceso.");
        }

        lines.Add(string.Empty);
        lines.Add("ULTIMI EVENTI");
        lines.AddRange(alarms.RecentEvents.Select(item => AlarmEvent(item.LogicalStep, item.AlarmId, item.AlarmTitle, item.Kind, stepDuration)));
        if (alarms.RecentEvents.Count == 0)
        {
            lines.Add("  Nessun evento.");
        }

        return lines;
    }

    public static string AlarmEvent(long step, string id, string title, string kind, TimeSpan? stepDuration) =>
        $"{DeskText.Time(step, stepDuration)}  {DeskText.Alarm(id, title),-34}{DeskText.AlarmEvent(kind)}";

    public static List<string> Modes(OperatorComputerModesSnapshot? modes)
    {
        if (modes is null)
        {
            return ["Modi non disponibili."];
        }

        var automation = modes.PlantControlAuthority;
        var lines = new List<string>
        {
            "AIUTO",
            $"  {Assistance(modes.TrainingAssistance)}",
            "  Cambia solo ciò che il computer mostra: impianto e punteggio non cambiano.",
            string.Empty,
            "CHI COMANDA L'IMPIANTO",
            $"  Chiesto   {Authority(automation.RequestedAuthority)}",
            $"  In atto   {Authority(automation.EffectiveAuthority)}",
            $"  Stato     {Health(automation.Health)}",
            $"  Obiettivo {Objective(automation.ObjectiveText)}",
        };
        if (automation.DegradationReason is { } reason)
        {
            lines.AddRange(Wrap($"Motivo    {DegradationReason(reason)}", "  "));
        }

        lines.Add(string.Empty);
        lines.AddRange(Wrap("MANUALE: i regolatori passano a te. ASSISTITO: restano come li hai messi. AUTOMATICO: il supervisore tiene un obiettivo. MANTIENI prende come obiettivo potenza e giri attuali e passa in automatico.", "  "));
        lines.Add(string.Empty);
        lines.Add("REGOLATORI");
        lines.AddRange(automation.ControllerModes.Select(static controller =>
            $"  {Title(controller.ControllerId),-26}{Mode(controller.Mode),-12}{(controller.Mode == ControllerMode.Automatic ? "tiene " + Setpoint(controller.Setpoint, controller.SetpointUnit) : string.Empty)}"));
        return lines;
    }

    public static List<string> Diagnostics(OperatorComputerDiagnosticsSnapshot? diagnostics)
    {
        if (diagnostics is null)
        {
            return ["Questo esercizio non ha controlli di diagnosi."];
        }

        var lines = new List<string>
        {
            Title(diagnostics.Title),
            $"Controlli soddisfatti {diagnostics.SatisfiedCount} su {diagnostics.Items.Count}. Alcuni valgono solo in certe fasi.",
            string.Empty,
        };
        foreach (var item in diagnostics.Items)
        {
            lines.AddRange(Wrap($"{(item.IsSatisfied ? "[SI]" : "[NO]")} {Title(item.Title)}: {Observation(item.Observation)}", string.Empty, "     "));
        }

        return lines;
    }

    public static List<string> Log(OperatorComputerLogSnapshot? log, TimeSpan? stepDuration)
    {
        if (log is null)
        {
            return ["Registro non disponibile."];
        }

        var lines = new List<string> { "ANDAMENTI RECENTI                  ORA             MINIMO          MASSIMO" };
        lines.AddRange(log.LiveTrends.Where(static trend => trend.SourceId is not (ControlRoomTrendSourceCatalog.PrimaryFeedwaterFlow or ControlRoomTrendSourceCatalog.PrimarySteamExportFlow))
            .Select(static trend => $"  {Title(trend.Title),-32} {Megawatts(trend.Current),-16}{Megawatts(trend.Minimum),-16}{Megawatts(trend.Maximum)}"));
        lines.Add(string.Empty);
        lines.Add("ALLARMI");
        lines.AddRange(log.LiveEvents.Select(item => AlarmEvent(item.LogicalStep, item.AlarmId, item.AlarmTitle, item.Kind, stepDuration)));
        if (log.LiveEvents.Count == 0)
        {
            lines.Add("  Nessun evento.");
        }

        lines.Add(string.Empty);
        lines.Add("SESSIONE REGISTRATA");
        if (!log.SessionEvidenceAvailable)
        {
            lines.Add("  La registrazione non è attiva: si avvia dalla pagina SESSIONE.");
        }
        else if (log.SessionEvents.Count == 0)
        {
            lines.Add("  Nessun evento registrato.");
        }

        lines.AddRange(log.SessionEvents.Select(item => $"{DeskText.Time(item.LogicalStep, stepDuration)}  {RecordedEvent(item.Kind, item.SourceId, item.Detail)}"));
        if (log.Incident is { } incident)
        {
            lines.Add(string.Empty);
            lines.Add($"ANALISI DELL'EVENTO {incident.AnchorText}");
            lines.AddRange(incident.MetricLines.Select(static line => "  " + line));
            lines.AddRange(incident.Timeline.Select(item => $"{DeskText.Time(item.LogicalStep, stepDuration)}  {RecordedEvent(item.Kind, item.SourceId, item.Detail)}"));
        }

        return lines;
    }

    public static List<string> Session(OperatorComputerSessionSnapshot? session, TimeSpan? stepDuration)
    {
        if (session is null)
        {
            return ["Sessione non disponibile."];
        }

        var lines = new List<string>
        {
            $"Esercizio      {Title(session.ScenarioTitle)}",
            $"Tempo          {DeskText.Time(session.LogicalStep, stepDuration)}",
            $"Registrazione  {(session.RecorderActive ? "ATTIVA" : "SPENTA")}",
            string.Empty,
        };
        lines.AddRange(Wrap(session.RecorderActive
            ? "PUNTO segna il momento attuale. SALVA scrive la sessione in un file. Prima metti in PAUSA. Alla ripresa il simulatore ricalcola tutto e controlla che il risultato sia identico."
            : "Per salvare serve una sessione registrata: REGISTRA riparte dall'inizio con la registrazione attiva. CARICA apre una sessione già salvata.", string.Empty));
        lines.Add(string.Empty);
        lines.Add($"PUNTI SALVATI  {session.Checkpoints.Count}");
        return lines;
    }

    public static string Checkpoint(OperatorComputerSessionCheckpointSnapshot checkpoint, TimeSpan? stepDuration) =>
        $"{DeskText.Time(checkpoint.LogicalStep, stepDuration)}  {checkpoint.CheckpointId}";

    public static string CommandName(OperatorComputerCommandSnapshot command) =>
        DeskText.Command(command.Command.Kind)
        + (command.Command is { TargetKind: ControlRoomCommandTargetKind.Alarm, TargetId: { } alarm } ? ": " + DeskText.Alarm(alarm, alarm) : string.Empty);

    /// <summary>Why the console does not offer a command. The plant still has the last word on every request.</summary>
    public static string BlockReason(OperatorComputerCommandSnapshot command) => command.BlockReason switch
    {
        null => string.Empty,
        "No integrated runtime is attached." => "nessun impianto collegato",
        "Runtime is already running." => "la simulazione è già in marcia",
        "Runtime is already paused." => "la simulazione è già in pausa",
        "Pause the runtime before requesting a single deterministic step." => "prima serve la pausa",
        "Reactor SCRAM is already latched." => "SCRAM già attivo",
        "No latched trip is active." => "nessuno scatto da ripristinare",
        "Turbine trip is already latched." or "Turbine trip is active." => "scatto turbina attivo",
        "Generator trip is already latched." or "Generator trip is active." => "scatto generatore attivo",
        "Pump is already running." => "la pompa è già in marcia",
        "Pump is already stopped." => "la pompa è già ferma",
        "Generator breaker is open; electrical load control is unavailable." => "interruttore aperto",
        "Breaker is already closed." => "interruttore già chiuso",
        "Breaker is already open." => "interruttore già aperto",
        "Synchronization permissive is not satisfied." => "non in sincronismo",
        "Alarm is not currently acknowledgeable." or "No annunciated alarm is currently acknowledgeable." => "niente da tacitare",
        "Alarm reset conditions are not satisfied." or "No alarm currently satisfies canonical reset conditions." => "niente da ripristinare",
        _ => command.Command.Kind switch
        {
            ControlRoomCommandKind.ProtectionReset => "la causa dello scatto non è ancora rientrata",
            ControlRoomCommandKind.ControlRodWithdraw => "estrazione bloccata dalla protezione",
            _ => command.BlockReason,
        },
    };

    /// <summary>What a command does and what to watch afterwards. It never predicts a number.</summary>
    public static string CommandEffect(ControlRoomCommandKind kind) => kind switch
    {
        ControlRoomCommandKind.Run => "fa avanzare il tempo simulato. Guarda l'orologio in alto.",
        ControlRoomCommandKind.Pause => "ferma il tempo simulato. L'impianto resta com'è.",
        ControlRoomCommandKind.SingleStep => "calcola un solo passo di simulazione.",
        ControlRoomCommandKind.ReactorScram => "inserisce subito tutte le barre. Guarda potenza termica e reattività.",
        ControlRoomCommandKind.ProtectionReset => "libera gli scatti, se la causa è rientrata. Non riavvia le macchine.",
        ControlRoomCommandKind.ControlRodInsert => "abbassa le barre: la potenza scende. Guarda reattività e potenza termica.",
        ControlRoomCommandKind.ControlRodHold => "ferma le barre dove sono.",
        ControlRoomCommandKind.ControlRodWithdraw => "alza le barre: la potenza sale. Guarda reattività e potenza termica.",
        ControlRoomCommandKind.MainCirculationPumpStart => "avvia la circolazione dell'acqua nei canali. Guarda la portata.",
        ControlRoomCommandKind.MainCirculationPumpStop => "toglie circolazione ai canali e provoca lo SCRAM.",
        ControlRoomCommandKind.TurbineTrip => "chiude il vapore alla turbina. Guarda giri e pressione del corpo cilindrico.",
        ControlRoomCommandKind.GeneratorTrip => "stacca il generatore dalla rete. Guarda giri e potenza in rete.",
        ControlRoomCommandKind.GeneratorBreakerClose => "collega il generatore alla rete, solo in sincronismo.",
        ControlRoomCommandKind.GeneratorBreakerOpen => "stacca il generatore dalla rete. Prima porta il carico a zero.",
        ControlRoomCommandKind.TurbineSpeedRaise => "alza i giri chiesti al regolatore. Guarda giri e frequenza.",
        ControlRoomCommandKind.TurbineSpeedLower => "abbassa i giri chiesti al regolatore. Guarda giri e frequenza.",
        ControlRoomCommandKind.GeneratorLoadRaise => "chiede più potenza alla rete. La potenza arriva con la rampa.",
        ControlRoomCommandKind.GeneratorLoadLower => "chiede meno potenza. La potenza scende con la rampa.",
        ControlRoomCommandKind.AlarmAcknowledge or ControlRoomCommandKind.AlarmAcknowledgeAll => "dice che hai visto l'allarme. La causa resta.",
        ControlRoomCommandKind.AlarmReset or ControlRoomCommandKind.AlarmResetAll => "spegne un allarme tacitato e rientrato.",
        _ => "invia la richiesta all'impianto.",
    };

    public static List<string> Response(OperatorComputerCommandObservedResponseSnapshot response, TimeSpan? stepDuration)
    {
        if (!response.HasEvidence || response.Command is not { } command)
        {
            return ["ULTIMO COMANDO DATO DA QUI: nessuno"];
        }

        var lines = new List<string>
        {
            $"ULTIMO COMANDO DATO DA QUI: {DeskText.Command(command.Kind)}, {(response.Status == OperatorComputerCommandDispatchObservationStatus.Rejected ? "RIFIUTATO" : $"accettato alle {DeskText.Time(response.DispatchLogicalStep, stepDuration)}")}",
        };
        if (response.Status != OperatorComputerCommandDispatchObservationStatus.Rejected)
        {
            lines.AddRange(response.MonitorDeltas.Select(static delta =>
                $"  {Title(delta.Baseline.Target.Label),-32}{Sample(delta.Baseline)} -> {Sample(delta.Latest)}"));
        }

        return lines;
    }

    public static string RecordedEvent(string kind, string source, string detail) => kind.ToUpperInvariant() switch
    {
        "OPERATORACTION" => "COMANDO " + (Enum.TryParse<ControlRoomCommandKind>(detail, out var command) ? DeskText.Command(command) : detail),
        "ALARM" when detail.Split(':', 2) is [var change, var title] => $"ALLARME {DeskText.Alarm(source, title)}: {DeskText.AlarmEvent(change)}",
        "PROTECTIONTRANSITION" => $"{(source switch { "reactor-scram" => "SCRAM", "turbine-trip" => "SCATTO TURBINA", "generator-trip" => "SCATTO GENERATORE", _ => source })}: {(detail == "Active" ? "ATTIVO" : "RIPRISTINATO")}",
        "FAULTTRANSITION" => $"GUASTO {source}: {(detail == "Active" ? "ATTIVO" : detail == "Cleared" ? "RIENTRATO" : detail)}",
        _ => $"{kind} {source}: {detail}",
    };

    /// <summary>Splits a text on spaces so that each row fits the screen.</summary>
    public static List<string> Wrap(string text, string indent, string? nextIndent = null)
    {
        var lines = new List<string>();
        var line = indent;
        var isEmpty = true;
        foreach (var word in DeskTerminal.ToTerminalText(text).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!isEmpty && line.Length + 1 + word.Length > Width)
            {
                lines.Add(line);
                line = nextIndent ?? indent;
                isEmpty = true;
            }

            line += isEmpty ? word : " " + word;
            isEmpty = false;
        }

        lines.Add(line);
        return lines;
    }

    private static string Megawatts(string published) => published.Replace("MWth", "MW", StringComparison.Ordinal);

    /// <summary>Set points are published in base units: watts, pascals and fractions.</summary>
    private static string Setpoint(double value, string unit) => unit switch
    {
        "W" => FormattableString.Invariant($"{value / 1e6:0.0} MW"),
        "Pa" => FormattableString.Invariant($"{value / 1e6:0.00} MPa"),
        "fraction" => FormattableString.Invariant($"{value * 100d:0.#} %"),
        _ => FormattableString.Invariant($"{value:0.#} {Unit(unit)}"),
    };

    /// <summary>Published as "HOLD … · value unit · value unit".</summary>
    private static string Objective(string published)
    {
        if (published.StartsWith("NONE", StringComparison.Ordinal))
        {
            return "nessuno";
        }

        var targets = published.Split(" · ").Skip(1).Select(static part => part.Split(' ')).ToArray();
        return targets.Length > 0 && targets.All(static part => part.Length == 2)
            ? "mantenere " + string.Join(" e ", targets.Select(static part => TryNumber(part[0]) is { } value ? Setpoint(value, part[1]) : string.Join(' ', part)))
            : published;
    }

    /// <summary>The set point is formatted by the simulator with the separator of the computer in use.</summary>
    private static double? TryNumber(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
        || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : null;

    private static string DegradationReason(string published)
    {
        const string Protection = "Supervisory decisions suspended by canonical protection: ";
        const string Signal = "Required measured signal '";
        return published.StartsWith(Protection, StringComparison.Ordinal)
            ? "scatto attivo: " + published[Protection.Length..].Replace("reactor SCRAM", "SCRAM", StringComparison.Ordinal)
                .Replace("turbine trip", "turbina", StringComparison.Ordinal).Replace("generator trip", "generatore", StringComparison.Ordinal)
            : published.StartsWith(Signal, StringComparison.Ordinal)
                ? $"manca la misura {published[Signal.Length..].Split('\'')[0]}"
                : published;
    }

    [GeneratedRegex(@"\d+\.\d{2,}")]
    private static partial Regex LongNumber();

    private static string Sample(OperatorComputerCommandObservationSample sample) =>
        !sample.IsAvailable ? DeskReading.MissingText
        : sample.BooleanValue is { } flag ? flag ? "sì" : "no"
        : $"{Value(sample.ValueText)} {Unit(sample.Unit)}".TrimEnd();

    private static string Value(string published) => published switch
    {
        "RUNNING" => "in marcia",
        "PAUSED" => "in pausa",
        _ => Title(published.Replace(" VALID", string.Empty, StringComparison.Ordinal)),
    };

    private static string Unit(string published) => published switch
    {
        "MWth" => "MW",
        "% withdrawn" or "% rated" or "% open" => "%",
        "rpm" => "giri/min",
        "°" => "gradi",
        _ => published,
    };

    private static string Provenance(OperatorComputerInformationProvenance provenance) => provenance switch
    {
        OperatorComputerInformationProvenance.Measured => "misurato",
        OperatorComputerInformationProvenance.ModelDiagnostic => "calcolato",
        OperatorComputerInformationProvenance.Unavailable => "non disponibile",
        _ => string.Empty,
    };

    private static string Assistance(TrainingGuidanceMode mode) => mode switch
    {
        TrainingGuidanceMode.Hidden => "NESSUNO",
        TrainingGuidanceMode.ChecklistOnly => "SOLO TAPPE",
        TrainingGuidanceMode.Guided => "GUIDATO",
        _ => mode.ToString(),
    };

    private static string Authority(PlantControlAuthorityMode mode) => mode switch
    {
        PlantControlAuthorityMode.Manual => "MANUALE",
        PlantControlAuthorityMode.Assisted => "ASSISTITO",
        PlantControlAuthorityMode.SupervisoryAutomatic => "AUTOMATICO",
        _ => mode.ToString(),
    };

    private static string Health(PlantControlAuthorityHealth health) => health switch
    {
        PlantControlAuthorityHealth.Normal => "normale",
        PlantControlAuthorityHealth.Degraded => "ridotto",
        PlantControlAuthorityHealth.SuspendedByProtection => "sospeso dalle protezioni",
        _ => health.ToString(),
    };

    private static string Mode(ControllerMode mode) => mode switch
    {
        ControllerMode.Manual => "manuale",
        ControllerMode.Automatic => "automatico",
        _ => mode.ToString().ToLower(CultureInfo.InvariantCulture),
    };
}
