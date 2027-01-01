namespace NuclearReactorSimulator.Domain.Physics.TurbineIsland.Condenser;

/// <summary>
/// Selects the steam-side temperature that drives the UA heat transfer of a surface condenser. The two modes agree for a
/// saturated mixture. For superheated vapor only the saturation mode stops condensing when the pressure reaches the
/// saturation pressure of the coolant temperature.
/// </summary>
public enum CondenserDrivingTemperatureMode
{
    SteamSpaceTemperature = 0,
    SaturationAtSteamSpacePressure = 1,
}
