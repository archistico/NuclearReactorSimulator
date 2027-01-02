using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the reactor screen.</summary>
public sealed record ReactorDesk(
    DeskReading ThermalPower,
    DeskReading Reactivity,
    DeskReading Period,
    DeskReading FuelTemperature,
    DeskReading CoolantTemperature,
    DeskReading Void,
    DeskReading RodPosition,
    string RodMotionText,
    bool IsScramActive,
    bool IsWithdrawalPermitted,
    string WithdrawalText,
    string ResetText,
    string XenonText)
{
    public static ReactorDesk From(ControlRoomSnapshot snapshot, string selectedRodTargetId)
    {
        var core = snapshot.ReactorCore;
        var zone = core.Zones.Count == 0 ? null : core.Zones[0];
        var target = core.RodTargets.FirstOrDefault(item => item.TargetId == selectedRodTargetId);
        var permitted = target is not null && !core.RodWithdrawalInhibited && !core.ReactorScramActive;
        return new ReactorDesk(
            DeskReading.From(core.ReactorThermalPower, 0d, 50d),
            DeskReading.From(core.TotalReactivity, -50d, 50d),
            DeskReading.From(core.ReactorPeriod, 0d, 100d),
            DeskReading.From(zone?.FuelTemperatureCelsius, "°C", 0d, 1000d),
            DeskReading.From(zone?.CoolantTemperatureCelsius, "°C", 0d, 400d),
            DeskReading.From(zone?.VoidPercent, "%", 0d, 100d),
            DeskReading.From(core.AverageRodWithdrawal, 0d, 100d),
            DeskText.RodMotion(target?.EffectiveMotion),
            core.ReactorScramActive,
            permitted,
            permitted ? "ESTRAZIONE CONSENTITA" : core.ReactorScramActive ? "ESTRAZIONE BLOCCATA: SCRAM ATTIVO" : "ESTRAZIONE BLOCCATA DALLA PROTEZIONE",
            DeskText.ProtectionReset(snapshot.ProtectionReset),
            core.XenonReactivity.State == ControlRoomVisualState.Unavailable
                ? "Xeno: non disponibile in questa versione."
                : $"Xeno: {core.XenonReactivity.ValueText} {core.XenonReactivity.Unit}.");
    }
}
