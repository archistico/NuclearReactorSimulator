using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the primary-circuit screen.</summary>
public sealed record PrimaryDesk(
    EquipmentSnapshot Pump,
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
    public static PrimaryDesk From(ControlRoomSnapshot snapshot, string selectedPumpId)
    {
        var primary = snapshot.PrimaryCircuit;
        var pump = primary.Pumps.FirstOrDefault(item => item.PumpId == selectedPumpId);
        var drum = primary.SteamDrums.Count == 0 ? null : primary.SteamDrums[0];
        var branch = primary.Loops.SelectMany(static loop => loop.Branches).FirstOrDefault();
        var zone = snapshot.ReactorCore.Zones.Count == 0 ? null : snapshot.ReactorCore.Zones[0];
        return new PrimaryDesk(
            DeskText.Pump(pump?.IsRunning, pump?.Speed.NumericValue),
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
            DeskReading.From(zone?.VoidPercent, "%", 0d, 100d));
    }
}
