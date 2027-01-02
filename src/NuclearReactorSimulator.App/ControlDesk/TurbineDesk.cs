using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the turbine screen.</summary>
public sealed record TurbineDesk(
    DeskReading Speed,
    DeskReading ShaftPower,
    DeskReading InletPressure,
    DeskReading InletTemperature,
    DeskReading SteamFlow,
    DeskReading ExhaustFlow,
    DeskReading StopValve,
    DeskReading ControlValve,
    DeskReading ControlValveRequest,
    DeskReading AdmissionValve,
    bool IsTripped,
    bool IsOverspeed,
    string ValveText)
{
    public static TurbineDesk From(ControlRoomSnapshot snapshot, int selectedTrainIndex)
    {
        var secondary = snapshot.TurbineSecondary;
        var train = secondary.AdmissionTrains.ElementAtOrDefault(selectedTrainIndex);
        var rotor = secondary.Rotors.ElementAtOrDefault(0);
        return new TurbineDesk(
            DeskReading.From(rotor?.Speed, 0d, 3500d),
            DeskReading.From(rotor?.ShaftPower, 0d, 10d),
            DeskReading.From(train?.TurbineInletPressure, 0d, 10d),
            DeskReading.From(train?.TurbineInletTemperature, 0d, 400d),
            DeskReading.From(train?.AdmissionFlow, 0d, 30d),
            DeskReading.From(secondary.StageGroups.ElementAtOrDefault(0)?.SteamFlow, 0d, 30d),
            DeskReading.From(train?.StopValvePosition, 0d, 100d),
            DeskReading.From(train?.ControlValvePosition, 0d, 100d),
            DeskReading.From(train?.ControlValveRequestedPosition, 0d, 100d),
            DeskReading.From(train?.AdmissionValvePosition, 0d, 100d),
            secondary.TurbineTripActive,
            rotor?.OverspeedDetected == true,
            train is null ? "VALVOLE NON DISPONIBILI"
                : secondary.TurbineTripActive ? "APERTURA BLOCCATA: SCATTO TURBINA ATTIVO"
                : train.TurbineAdmissionOpeningInhibited ? "APERTURA BLOCCATA DALLA PROTEZIONE"
                : "COMANDI DISPONIBILI");
    }
}
