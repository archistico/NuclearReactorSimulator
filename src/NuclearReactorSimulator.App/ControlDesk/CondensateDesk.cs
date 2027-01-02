using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the condensate and feedwater screen.</summary>
public sealed record CondensateDesk(
    DeskReading Pressure,
    DeskReading HeatRejection,
    DeskReading CondensationFlow,
    DeskReading HotwellMass,
    DeskReading HotwellTemperature,
    EquipmentSnapshot CondensatePump,
    DeskReading CondensatePumpSpeed,
    DeskReading CondensatePumpFlow,
    DeskReading CondensatePumpBoost,
    EquipmentSnapshot FeedwaterPump,
    DeskReading FeedwaterPumpSpeed,
    DeskReading FeedwaterPumpFlow,
    DeskReading FeedwaterPumpBoost)
{
    public static CondensateDesk From(ControlRoomSnapshot snapshot)
    {
        var condenser = snapshot.TurbineSecondary.Condensers.ElementAtOrDefault(0);
        var train = snapshot.TurbineSecondary.FeedwaterTrains.ElementAtOrDefault(0);
        return new CondensateDesk(
            DeskReading.From(condenser?.Pressure, 0d, 40d),
            DeskReading.From(condenser?.HeatRejectionPower, 0d, 50d),
            DeskReading.From(condenser?.CondensationFlow, 0d, 30d),
            DeskReading.From(condenser?.HotwellMass, 0d, 20_000d),
            DeskReading.From(condenser?.HotwellTemperature, 0d, 100d),
            DeskText.Pump(train?.CondensatePump.IsRunning, train?.CondensatePump.Speed.NumericValue),
            DeskReading.From(train?.CondensatePump.Speed, 0d, 120d),
            DeskReading.From(train?.CondensatePump.MassFlow, 0d, 30d),
            DeskReading.From(train?.CondensatePump.PressureBoost, 0d, 1d),
            DeskText.Pump(train?.FeedwaterPump.IsRunning, train?.FeedwaterPump.Speed.NumericValue),
            DeskReading.From(train?.FeedwaterPump.Speed, 0d, 120d),
            DeskReading.From(train?.FeedwaterPump.MassFlow, 0d, 30d),
            DeskReading.From(train?.FeedwaterPump.PressureBoost, 0d, 10d));
    }
}
