using System.Reflection;
using System.Text.Json;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>
/// Net power of the two solid bodies at the first checkpoint, computed without derivatives: nuclear heat minus conductance
/// times the difference between the body and the outlet temperature given by the resolver.
/// </summary>
internal sealed class ThermalClosure
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] Bodies = ["fuel", "structure"];
    private readonly object resolver;
    private readonly MethodInfo resolve;
    private readonly int outlet;
    private readonly double mass;
    private readonly double energy;
    private readonly double volume;
    private readonly int neutron;
    private readonly Body[] bodies;

    /// <summary>Temperatures and nuclear heat are linear in the operating fractions; two measured records give the slopes.</summary>
    public ThermalClosure(JsonElement historical, JsonElement reference, double outletVolume, int neutronIndex, int fuelIndex, int structureIndex)
    {
        Type type = typeof(SimplifiedWaterSteamThermodynamicModel).Assembly.GetType(
            "NuclearReactorSimulator.Simulation.Physics.Fluids.ReferenceConsistentTabulatedInverseResolver", true)!;
        resolver = Activator.CreateInstance(type, true)!;
        resolve = type.GetMethod("TryResolveWithPath", Hidden)!;
        JsonElement[] raw = historical.Items("Raw");
        outlet = Array.FindIndex(raw, n => n.Text("Id") == "outlet");
        (mass, energy, volume, neutron) = (raw[outlet].Number("Mass"), raw[outlet].Number("Energy"), outletVolume, neutronIndex);
        double[] fractions = reference.Numbers("OperatingPointFractions");
        int[] own = [fuelIndex, structureIndex];
        Require(historical.Numbers("OperatingPointFractions").All(v => v == 0) && own.Append(neutronIndex).All(i => fractions[i] != 0), "Thermal slopes");
        bodies = Bodies.Select((id, i) =>
        {
            (double heat0, double temperature0, double conductance) = Read(historical, id, i);
            (double heat1, double temperature1, _) = Read(reference, id, i);
            return new Body(own[i], heat0, (heat1 - heat0) / fractions[neutronIndex], temperature0, (temperature1 - temperature0) / fractions[own[i]], conductance);
        }).ToArray();
    }

    /// <summary>Net powers in watts of fuel and structure at the first checkpoint.</summary>
    public double[] Rates(double[] coordinates, double[] operating)
    {
        double sink = OutletTemperature(coordinates);
        return bodies.Select(b => b.Heat + (b.HeatSlope * operating[neutron]) - (b.Conductance * (b.Temperature + (b.TemperatureSlope * operating[b.Index]) - sink))).ToArray();
    }

    /// <summary>Same operating point with the two solid temperatures that make both powers zero.</summary>
    public double[] Close(double[] coordinates, double[] operating)
    {
        double sink = OutletTemperature(coordinates);
        double[] closed = (double[])operating.Clone();
        foreach (Body b in bodies)
        {
            closed[b.Index] = (((b.Heat + (b.HeatSlope * operating[neutron])) / b.Conductance) + sink - b.Temperature) / b.TemperatureSlope;
        }

        return closed;
    }

    private double OutletTemperature(double[] coordinates)
    {
        double m = mass * (1 + coordinates[2 * outlet]);
        double u = energy * (1 + coordinates[(2 * outlet) + 1]);
        object?[] arguments = [volume / m, u / m, null, null];
        Require((bool)resolve.Invoke(resolver, arguments)!, "Unresolved outlet state");
        object fluid = arguments[2]!.GetType().GetMethod("ToFluidThermodynamicState", Hidden)!.Invoke(arguments[2], [])!;
        object temperature = fluid.GetType().GetProperty("Temperature")!.GetValue(fluid)!;
        return (double)temperature.GetType().GetProperty("Kelvins")!.GetValue(temperature)!;
    }

    private static (double Heat, double Temperature, double Conductance) Read(JsonElement record, string id, int index)
    {
        JsonElement extra = record.Items("Observations")[0].GetProperty("Extra");
        JsonElement transfer = extra.Items("HeatTransfers").Single(h => h.Text("FromDomainId") == id);
        Require(transfer.Text("ToDomainId") == "outlet", "Solid body cooled by another node");
        return (extra.Items("ChannelHeat").Single().Number(index == 0 ? "FuelW" : "StructureW"), transfer.Number("FromK"), transfer.Number("ConductanceWK"));
    }

    private sealed record Body(int Index, double Heat, double HeatSlope, double Temperature, double TemperatureSlope, double Conductance);
}
