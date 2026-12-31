using System.Reflection;
using NuclearReactorSimulator.Simulation.Physics.Fluids;

namespace R3Protocol;

/// <summary>Reads the internal C4 inverse resolver without changing it. Property evaluations only, no runtime steps.</summary>
internal sealed class ResolverProbe
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private readonly object resolver;
    private readonly MethodInfo resolve;

    public ResolverProbe()
    {
        Type type = typeof(SimplifiedWaterSteamThermodynamicModel).Assembly.GetType(
            "NuclearReactorSimulator.Simulation.Physics.Fluids.ReferenceConsistentTabulatedInverseResolver", true)!;
        resolver = Activator.CreateInstance(type, true)!;
        resolve = type.GetMethod("TryResolveWithPath", Hidden)!;
    }

    public (double PressurePascals, string Path) Resolve(double specificVolume, double specificEnergy)
    {
        object?[] arguments = [specificVolume, specificEnergy, null, null];
        Evidence.Require((bool)resolve.Invoke(resolver, arguments)!, "Unresolved suction state");
        object state = arguments[2]!;
        MethodInfo convert = state.GetType().GetMethod("ToFluidThermodynamicState", Hidden)!;
        object fluid = convert.Invoke(state, [])!;
        object pressure = fluid.GetType().GetProperty("Pressure")!.GetValue(fluid)!;
        return ((double)pressure.GetType().GetProperty("Pascals")!.GetValue(pressure)!, arguments[3]!.ToString()!);
    }
}
