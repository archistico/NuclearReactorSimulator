using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;

// Reads the C4 closure around the liquid states of the second R4 stop. No plant is created and nothing is changed.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
ReferenceConsistentTabulatedInverseResolver resolver = new();
const int Half = 4000;
const double Span = 400;
const string Frozen = "eng/frozen-evidence/r4-materiality-recheck68/run-1.candidate-";
JsonElement[] Rows(string part)
{
    using StreamReader reader = new(new GZipStream(File.OpenRead(Frozen + part + ".jsonl.gz"), CompressionMode.Decompress));
    return [.. reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement)];
}

JsonElement[] load = Rows("load");
JsonElement stop = load.Single(row => row.GetProperty("Kind").GetString() == "stop-nodes");
(string Path, double Pa, double Celsius) Read(double volume, double energy) =>
    resolver.TryResolveWithPath(volume, energy, out var state, out var path) ? ($"{path}/{state.Phase}", state.PressureMegapascals * 1e6, state.TemperatureCelsius) : ("UNRESOLVED", double.NaN, double.NaN);

Console.WriteLine("Closure at the last accepted state, and jumps along energy at constant volume (+-400 J/kg, 0.1 J/kg steps)");
foreach (JsonElement node in stop.GetProperty("Nodes").EnumerateArray())
{
    double volume = node.GetProperty("VolumeM3").GetDouble() / node.GetProperty("MassKg").GetDouble();
    double energy = node.GetProperty("SpecificEnergy").GetDouble();
    var at = Read(volume, energy);
    Console.WriteLine($"{node.GetProperty("Id").GetString(),-20}{at.Path} {at.Pa:F1} Pa (recorded {node.GetProperty("PressurePa").GetDouble():F1})");
    var before = Read(volume, energy - Span);
    for (int i = -Half + 1; i <= Half; i++)
    {
        double offset = i * Span / Half;
        var now = Read(volume, energy + offset);
        if (now.Path != before.Path)
        {
            Console.WriteLine($"    at {offset,8:F1} J/kg: {before.Path} -> {now.Path}; pressure {before.Pa:F0} -> {now.Pa:F0} Pa ({now.Pa - before.Pa:F0}); temperature {now.Celsius - before.Celsius:F4} K");
        }

        before = now;
    }
}

double Reference(double volume, double energy) =>
    IapwsIf97Reference.TryResolveRegion1FromSpecificVolumeAndInternalEnergy(volume, energy, out IapwsInverseReferenceState liquid) ? liquid.PressureMegapascals * 1e6 : double.NaN;

JsonElement held = stop.GetProperty("Nodes").EnumerateArray().Single(node => node.GetProperty("Id").GetString() == "pressure");
double heldVolume = held.GetProperty("VolumeM3").GetDouble() / held.GetProperty("MassKg").GetDouble();
double heldEnergy = held.GetProperty("SpecificEnergy").GetDouble();
Console.WriteLine("Node pressure at its stop volume: C4 against IAPWS-IF97 region 1");
foreach (double offset in new[] { -400d, -300, -200, -100, -60, -56, -30, 0, 50, 100, 200, 400 })
{
    var c4 = Read(heldVolume, heldEnergy + offset);
    double exact = Reference(heldVolume, heldEnergy + offset);
    Console.WriteLine($"{offset,6} J/kg {c4.Path,-46} C4 {c4.Pa / 1e6:F4} IF97 {exact / 1e6:F4} MPa error {(c4.Pa - exact) / 1e3:F1} kPa");
}

Console.WriteLine("Same formula change at other liquid volumes: jump, and IF97 error on each side");
foreach (double volume in new[] { 0.00101, 0.00105, 0.0011, 0.00115, 0.0012, 0.00125, 0.0013, 0.001325, heldVolume, 0.00134, 0.00136, 0.0014 })
{
    (string Path, double Pa, double Celsius) last = ("", double.NaN, 0);
    for (double energy = 100_000; energy < 1_500_000; energy += 5)
    {
        var now = Read(volume, energy);
        if (last.Path.StartsWith("C2NearBoundaryLiquid", StringComparison.Ordinal) && now.Path.StartsWith("C2LiquidTable", StringComparison.Ordinal))
        {
            double exact = Reference(volume, energy);
            Console.WriteLine($"v={volume:F7} u={energy:F0}: {last.Pa / 1e6:F4} -> {now.Pa / 1e6:F4} MPa, jump {(now.Pa - last.Pa) / 1e3:F1} kPa; errors {(last.Pa - exact) / 1e3:F1} / {(now.Pa - exact) / 1e3:F1} kPa");
        }

        last = now;
    }
}

Console.WriteLine("Distance of the pressure node from the change along the recorded load rise");
foreach (JsonElement row in load.Where(row => row.GetProperty("Kind").GetString() is "preparation-nodes" or "minute" or "stop-nodes"))
{
    if (row.GetProperty("Kind").GetString() == "preparation-nodes" && row.GetProperty("Elapsed").GetInt32() % 9 != 0)
    {
        continue;
    }

    JsonElement node = row.GetProperty("Nodes").EnumerateArray().Single(n => n.GetProperty("Id").GetString() == "pressure");
    double volume = node.GetProperty("VolumeM3").GetDouble() / node.GetProperty("MassKg").GetDouble();
    double energy = node.GetProperty("SpecificEnergy").GetDouble();
    string path = Read(volume, energy).Path;
    double distance = double.NaN;
    for (int i = 1; i <= 100_000 && double.IsNaN(distance); i++)
    {
        distance = Read(volume, energy - i * 0.1).Path != path ? -i * 0.1 : Read(volume, energy + i * 0.1).Path != path ? i * 0.1 : double.NaN;
    }

    Console.WriteLine($"step {row.GetProperty("LogicalStep").GetInt64(),6} {path,-46} nearest change {distance:F1} J/kg");
}

// Feasibility only: pressure linear in energy at constant volume, from saturated liquid to the first answer of the liquid table.
(double Energy, double Pa)? Edge(double volume, double below, double above, Func<string, bool> isAbove)
{
    if (isAbove(Read(volume, below).Path) || !isAbove(Read(volume, above).Path))
    {
        return null;
    }

    for (int i = 0; i < 60; i++)
    {
        double middle = 0.5 * (below + above);
        (below, above) = isAbove(Read(volume, middle).Path) ? (below, middle) : (middle, above);
    }

    return (above, Read(volume, above).Pa);
}

double? Bridge(double volume, double energy)
{
    double low = energy, high = energy;
    while (energy - low < 20_000 && !Read(volume, low).Path.Contains("Mixture")) { low -= 20; }
    while (high - energy < 20_000 && !Read(volume, high).Path.StartsWith("C2LiquidTable")) { high += 20; }
    var start = Edge(volume, low, energy, path => path.Contains("Liquid"));
    var end = Edge(volume, energy, high, path => path.StartsWith("C2LiquidTable"));
    return start is { } a && end is { } b ? a.Pa + (b.Pa - a.Pa) * (energy - a.Energy) / (b.Energy - a.Energy) : null;
}

Console.WriteLine("Feasibility of a constant-volume bridge over the near-saturation liquid formula, error against IF97");
double[] volumes = [.. Enumerable.Range(0, 79).Select(i => 0.00101 + i * 0.000005)];
double worstOld = 0, worstNew = 0, worstOldShare = 0, worstNewShare = 0;
int points = 0;
foreach (double volume in volumes)
{
    double previous = 0;
    for (double energy = 100_000; energy < 1_500_000; energy += 50)
    {
        var now = Read(volume, energy);
        if (now.Path.StartsWith("C2NearBoundaryLiquid") && energy - previous > 150 && Bridge(volume, energy) is { } bridge && double.IsFinite(Reference(volume, energy)))
        {
            double exact = Reference(volume, energy);
            previous = energy;
            points++;
            worstOld = Math.Max(worstOld, Math.Abs(now.Pa - exact));
            worstNew = Math.Max(worstNew, Math.Abs(bridge - exact));
            worstOldShare = Math.Max(worstOldShare, Math.Abs(now.Pa / exact - 1));
            worstNewShare = Math.Max(worstNewShare, Math.Abs(bridge / exact - 1));
        }
    }
}

Console.WriteLine($"{points} states: worst error now {worstOld / 1e3:F1} kPa ({worstOldShare:P2}), bridged {worstNew / 1e3:F1} kPa ({worstNewShare:P2})");
Console.WriteLine("Nodes of the 5 MWe equilibrium (first and last minute) that use that formula today");
JsonElement[] background = Rows("background").Where(row => row.GetProperty("Kind").GetString() == "minute").ToArray();
foreach (JsonElement row in new[] { background[0], background[^1] })
{
    foreach (JsonElement node in row.GetProperty("Nodes").EnumerateArray())
    {
        double volume = node.GetProperty("VolumeM3").GetDouble() / node.GetProperty("MassKg").GetDouble();
        double energy = node.GetProperty("SpecificEnergy").GetDouble();
        var now = Read(volume, energy);
        if (now.Path.Contains("Liquid"))
        {
            string change = now.Path.StartsWith("C2NearBoundaryLiquid") && Bridge(volume, energy) is { } bridge ? $"would become {bridge:F1} Pa" : "unchanged";
            Console.WriteLine($"{row.GetProperty("Elapsed").GetInt32(),4} s {node.GetProperty("Id").GetString(),-20}{now.Path,-46} {now.Pa:F1} Pa, IF97 {Reference(volume, energy):F1}, {change}");
        }
    }
}
