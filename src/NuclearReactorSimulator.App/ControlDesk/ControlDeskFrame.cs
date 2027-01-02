using System.Globalization;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the fixed strip, visible from every screen.</summary>
public sealed record ControlDeskFrame(
    DeskReading ThermalPower,
    DeskReading ElectricalPower,
    DeskReading TurbineSpeed,
    string TimeText,
    string AlarmText,
    bool HasUnacknowledgedAlarms,
    bool IsConnected,
    bool IsRunning,
    bool ScramActive,
    bool TurbineTripActive,
    bool GeneratorTripActive)
{
    public bool CanScram => IsConnected && !ScramActive;

    public bool IsPaused => IsConnected && !IsRunning;

    public static ControlDeskFrame From(ControlRoomSnapshot snapshot, TimeSpan? stepDuration) => new(
        DeskReading.From(snapshot.ReactorCore.ReactorThermalPower, 0d, 50d),
        DeskReading.From(snapshot.Electrical.GrossElectricalOutput, 0d, 10d),
        DeskReading.From(snapshot.TurbineSecondary.Rotors.Count == 0 ? null : snapshot.TurbineSecondary.Rotors[0].Speed, 0d, 3500d),
        DeskText.Time(snapshot.LogicalStep, stepDuration),
        snapshot.UnacknowledgedAlarmCount.ToString(CultureInfo.InvariantCulture),
        snapshot.UnacknowledgedAlarmCount > 0,
        snapshot.RunState != ControlRoomRunState.ShellOnly,
        snapshot.RunState == ControlRoomRunState.Running,
        snapshot.ReactorScramActive,
        snapshot.TurbineTripActive,
        snapshot.GeneratorTripActive);
}
