using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Italian wording of states that the simulator publishes as codes. An unknown code is shown as it is, never hidden.</summary>
internal static class DeskText
{
    /// <summary>A stopped machine still turning faster than this is shown as coasting down.</summary>
    private const double CoastingSpeedPercent = 1d;

    public static string RodMotion(string? motion) => motion switch
    {
        "INSERT" => "IN INSERIMENTO",
        "HOLD" => "FERME",
        "WITHDRAW" => "IN ESTRAZIONE",
        null or "UNAVAILABLE" => "NON DISPONIBILE",
        _ => motion,
    };

    public static string ProtectionReset(ProtectionResetPresentationSnapshot reset) => reset switch
    {
        { AnyTripActive: false } => "NESSUNO SCATTO DA RIPRISTINARE",
        { CanResetNow: true } => "RIPRISTINO POSSIBILE",
        _ => "NON ANCORA POSSIBILE: " + string.Join(", ", reset.Blockers.Select(static blocker => ProtectionFunction(blocker.Split(':')[0])).Distinct()),
    };

    /// <summary>The plant publishes pump speeds in per cent of rated, not in rpm: the speed is shown beside the symbol instead.</summary>
    public static EquipmentSnapshot Pump(bool? isRunning, double? speedPercent)
    {
        var state = (isRunning, speedPercent) switch
        {
            (null, _) => EquipmentState.Unknown,
            (true, _) => EquipmentState.Running,
            (_, > CoastingSpeedPercent) => EquipmentState.Stopping,
            _ => EquipmentState.Stopped,
        };
        return new EquipmentSnapshot(state, isRunning is null ? SignalQuality.Unavailable : SignalQuality.Good, null, SignalQuality.Unavailable);
    }

    public static string Alarm(string id, string title) => id switch
    {
        "condenser-backpressure-high" => "PRESSIONE CONDENSATORE ALTA",
        "generator-trip-active" => "SCATTO GENERATORE",
        "pressure-high" => "PRESSIONE CORPO CILINDRICO ALTA",
        "scram-active" => "SCRAM ATTIVO",
        "steam-drum-level-low" => "LIVELLO CORPO CILINDRICO BASSO",
        "turbine-trip-active" => "SCATTO TURBINA",
        _ => title.ToUpperInvariant(),
    };

    public static string AlarmEvent(string kind) => kind.ToUpperInvariant() switch
    {
        "ACTIVATED" => "ATTIVATO",
        "CLEARED" => "RIENTRATO",
        "ACKNOWLEDGED" => "TACITATO",
        "RESET" => "RIPRISTINATO",
        _ => kind,
    };

    public static string Command(ControlRoomCommandKind kind) => kind switch
    {
        ControlRoomCommandKind.Run => "MARCIA",
        ControlRoomCommandKind.Pause => "PAUSA",
        ControlRoomCommandKind.SingleStep => "PASSO SINGOLO",
        ControlRoomCommandKind.ReactorScram => "SCRAM",
        ControlRoomCommandKind.ProtectionReset => "RIPRISTINO PROTEZIONI",
        ControlRoomCommandKind.ControlRodInsert => "INSERISCI BARRE",
        ControlRoomCommandKind.ControlRodHold => "FERMA BARRE",
        ControlRoomCommandKind.ControlRodWithdraw => "ESTRAI BARRE",
        ControlRoomCommandKind.MainCirculationPumpStart => "AVVIA POMPA PRINCIPALE",
        ControlRoomCommandKind.MainCirculationPumpStop => "ARRESTA POMPA PRINCIPALE",
        ControlRoomCommandKind.TurbineTrip => "SCATTO TURBINA",
        ControlRoomCommandKind.GeneratorTrip => "SCATTO GENERATORE",
        ControlRoomCommandKind.GeneratorBreakerClose => "CHIUDI INTERRUTTORE",
        ControlRoomCommandKind.GeneratorBreakerOpen => "APRI INTERRUTTORE",
        ControlRoomCommandKind.TurbineSpeedRaise => "AUMENTA GIRI",
        ControlRoomCommandKind.TurbineSpeedLower => "RIDUCI GIRI",
        ControlRoomCommandKind.GeneratorLoadRaise => "AUMENTA CARICO",
        ControlRoomCommandKind.GeneratorLoadLower => "RIDUCI CARICO",
        ControlRoomCommandKind.AlarmAcknowledge => "TACITA ALLARME",
        ControlRoomCommandKind.AlarmReset => "RIPRISTINA ALLARME",
        ControlRoomCommandKind.AlarmAcknowledgeAll => "TACITA TUTTI GLI ALLARMI",
        ControlRoomCommandKind.AlarmResetAll => "RIPRISTINA TUTTI GLI ALLARMI",
        ControlRoomCommandKind.TurbineValveOpen => "APRI VALVOLA VAPORE",
        ControlRoomCommandKind.TurbineValveClose => "CHIUDI VALVOLA VAPORE",
        ControlRoomCommandKind.TurbineControlValveManualMode => "REGOLAZIONE IN MANUALE",
        ControlRoomCommandKind.TurbineControlValveAutomaticMode => "REGOLAZIONE IN AUTOMATICO",
        ControlRoomCommandKind.TurbineControlValveManualDemandSet => "POSIZIONE DELLA VALVOLA",
        _ => kind.ToString(),
    };

    public static string Time(long steps, TimeSpan? stepDuration)
    {
        if (stepDuration is not { } duration)
        {
            return DeskReading.MissingText;
        }

        var time = TimeSpan.FromTicks(duration.Ticks * steps);
        return FormattableString.Invariant($"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}");
    }

    private static string ProtectionFunction(string id) => id switch
    {
        "very-high-pressure" => "pressione corpo cilindrico",
        "turbine-overspeed" => "sovravelocità turbina",
        "condenser-high-backpressure" => "pressione condensatore",
        "generator-overfrequency" => "sovrafrequenza",
        "steam-drum-low-low-level" => "livello corpo cilindrico",
        "generator-reverse-power" => "ritorno di potenza",
        "generator-underfrequency" => "sottofrequenza",
        "generator-loss-of-synchronism" => "perdita di sincronismo",
        "main-circulation-pump-stopped" => "pompa principale ferma",
        _ => id,
    };
}
