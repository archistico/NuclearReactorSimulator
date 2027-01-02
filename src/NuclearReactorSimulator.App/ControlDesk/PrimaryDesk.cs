using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the primary-circuit screen.</summary>
public sealed record PrimaryDesk(
    EquipmentSnapshot Pump,
    string PumpStateText,
    DeskReading PumpSpeed,
    DeskReading PumpFlow,
    DeskReading PumpBoost,
    DeskReading DrumPressure,
    DeskReading DrumLevel,
    DeskReading DrumTemperature,
    DeskReading DrumSteamFlow,
    DeskReading Recirculation,
    DeskReading ChannelFlow,
    DeskReading ChannelPressureDrop,
    DeskReading ChannelVoid)
{
    /// <summary>A stopped pump still turning faster than this is shown as coasting down.</summary>
    private const double CoastingSpeedPercent = 1d;

    public static PrimaryDesk From(ControlRoomSnapshot snapshot, string selectedPumpId)
    {
        var primary = snapshot.PrimaryCircuit;
        var pump = primary.Pumps.FirstOrDefault(item => item.PumpId == selectedPumpId);
        var drum = primary.SteamDrums.Count == 0 ? null : primary.SteamDrums[0];
        var branch = primary.Loops.SelectMany(static loop => loop.Branches).FirstOrDefault();
        var zone = snapshot.ReactorCore.Zones.Count == 0 ? null : snapshot.ReactorCore.Zones[0];
        var state = pump switch
        {
            null => EquipmentState.Unknown,
            { IsRunning: true } => EquipmentState.Running,
            { Speed.NumericValue: > CoastingSpeedPercent } => EquipmentState.Stopping,
            _ => EquipmentState.Stopped,
        };

        // The plant publishes the pump speed in per cent of rated, not in rpm: it is shown beside the symbol instead.
        return new PrimaryDesk(
            new EquipmentSnapshot(state, pump is null ? SignalQuality.Unavailable : SignalQuality.Good, null, SignalQuality.Unavailable),
            state switch
            {
                EquipmentState.Running => "IN MARCIA",
                EquipmentState.Stopping => "IN RALLENTAMENTO",
                EquipmentState.Stopped => "FERMA",
                _ => "NON DISPONIBILE",
            },
            DeskReading.From(pump?.Speed, 0d, 120d),
            DeskReading.From(pump?.MassFlow, 0d, 120d),
            DeskReading.From(pump?.PressureBoost, 0d, 2d),
            DeskReading.From(drum?.Pressure, 0d, 10d),
            DeskReading.From(drum?.Level, 0d, 100d),
            DeskReading.From(drum?.Temperature, 0d, 350d),
            DeskReading.From(drum?.SteamFlow, 0d, 30d),
            DeskReading.From(drum?.RecirculationFlow, 0d, 120d),
            DeskReading.From(branch?.ChannelFlow, 0d, 120d),
            DeskReading.From(branch?.ChannelPressureDifference, 0d, 1d),
            DeskReading.From(Percent(zone?.VoidPercent), 0d, 100d));
    }

    private static ControlRoomValueSnapshot? Percent(double? value) => value is { } number
        ? new ControlRoomValueSnapshot(number.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), "%", number, ControlRoomVisualState.Normal)
        : null;
}
