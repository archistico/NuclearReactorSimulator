namespace NuclearReactorSimulator.Domain.Physics.Reactor.PrimaryCircuit.SteamDrums;

/// <summary>
/// Selects how the aggregated steam-drum model closes the liquid-recirculation mass balance.
/// LegacyReturnSplit preserves the historical M3.6 zero-residence split for compatibility only.
/// CirculationDemandBalanced uses committed main-circulation pump demand as the liquid downcomer/recirculation outflow,
/// allowing drum inventory to respond to feedwater-versus-steam imbalance instead of becoming a monotonic feedwater accumulator.
/// PressureBalancedCirculation adds to the same pump demand a flow proportional to drum pressure plus 1 kPa minus suction pressure, so that the
/// suction inventory is no longer locked and its pressure follows the drum (ADR 0216).
/// </summary>
public enum SteamDrumLiquidRecirculationMode
{
    LegacyReturnSplit = 0,
    CirculationDemandBalanced = 1,
    PressureBalancedCirculation = 2,
}
