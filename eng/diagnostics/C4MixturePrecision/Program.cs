using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using After = NuclearReactorSimulator.Simulation.Physics.Fluids.ReferenceConsistentTabulatedInverseResolver;
using Before = C4MixturePrecision.Before.ReferenceConsistentTabulatedInverseResolver;

// Repair 102: the mixture search of C4 before and after, on the acceptance limits of its contract.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Before before = new();
After after = new();
object gate = new();
(int Path, FluidPhase Phase, double Celsius, double Megapascals, double? Quality) Old(double v, double u) =>
    before.TryResolveWithPath(v, u, out var s, out var path) ? ((int)path, s.Phase, s.TemperatureCelsius, s.PressureMegapascals, s.VaporQuality) : default;
(int Path, FluidPhase Phase, double Celsius, double Megapascals, double? Quality) New(double v, double u) =>
    after.TryResolveWithPath(v, u, out var s, out var path) ? ((int)path, s.Phase, s.TemperatureCelsius, s.PressureMegapascals, s.VaporQuality) : default;

// 1. The whole domain: only mixture answers may move, by at most one part in a billion.
double[] volumes = [.. new[] { (9e-4, 400d), (9.9e-4, 0.0018) }.SelectMany(r => Enumerable.Range(0, 2_000).Select(i => r.Item1 * Math.Pow(r.Item2 / r.Item1, i / 1_999d)))];
long compared = 0, moved = 0, elsewhere = 0, branch = 0;
double largest = 0;
Parallel.ForEach(volumes, volume =>
{
    long c = 0, m = 0, e = 0, b = 0;
    double w = 0;
    for (double energy = -20_000; energy <= 4_000_000; energy += 3_331)
    {
        var x = Old(volume, energy);
        var y = New(volume, energy);
        c++;
        if (x == y) { continue; }
        if (x.Path != y.Path || x.Phase != y.Phase) { b++; }
        else if (x.Phase != FluidPhase.SaturatedMixture) { e++; }
        else { m++; w = Math.Max(w, Math.Abs((y.Megapascals / x.Megapascals) - 1)); }
    }

    lock (gate) { compared += c; moved += m; elsewhere += e; branch += b; largest = Math.Max(largest, w); }
});
Console.WriteLine($"states {compared}; mixture answers moved {moved}, at most {largest:E2} of the pressure; other answers changed {elsewhere}; branch or phase changed {branch}");

// 2. Pressure steps at the nodes of point 101.
using JsonDocument volumesFile = JsonDocument.Parse(File.ReadAllText("eng/diagnostics/C4MixturePrecision/volumes.json"));
Dictionary<string, double> size = volumesFile.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDouble());
using JsonDocument point = JsonDocument.Parse(File.ReadAllText("eng/frozen-evidence/r3-balanced-equilibrium101/point.json"));
double worst = 0;
List<(double V, double U)> nodes = [];
foreach (JsonElement n in point.RootElement.GetProperty("Nodes").EnumerateArray())
{
    double v = size[n.GetProperty("Id").GetString()!] / n.GetProperty("Mass").GetDouble(), u = n.GetProperty("Energy").GetDouble() / n.GetProperty("Mass").GetDouble();
    nodes.Add((v, u));
    if (n.GetProperty("Phase").GetString() != "SaturatedMixture") { continue; }
    double Step(Func<double, double> pressure) { double[] p = [.. Enumerable.Range(-2_000, 4_001).Select(i => pressure(u * (1 + (i * 1e-13))))]; return p.Zip(p.Skip(1), (a, b) => Math.Abs(b - a)).Max() * 1e6; }
    double old = Step(e => Old(v, e).Megapascals), now = Step(e => New(v, e).Megapascals);
    worst = Math.Max(worst, now);
    Console.WriteLine($"  {n.GetProperty("Id").GetString(),-15} step {old:E2} -> {now:E2} Pa");
}

// 3. Time on the twelve nodes, and memory.
double Time(Action action) { action(); double best = double.PositiveInfinity; for (int r = 0; r < 15; r++) { long t = Stopwatch.GetTimestamp(); action(); best = Math.Min(best, Stopwatch.GetElapsedTime(t).TotalNanoseconds); } return best / (2_000 * nodes.Count); }
double slowOld = Time(() => { for (int i = 0; i < 2_000; i++) { foreach (var (v, u) in nodes) { before.TryResolve(v, u, out _); } } });
double slowNew = Time(() => { for (int i = 0; i < 2_000; i++) { foreach (var (v, u) in nodes) { after.TryResolve(v, u, out _); } } });
long allocated = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 10_000; i++) { after.TryResolve(nodes[1].V, nodes[1].U, out _); }
allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
Console.WriteLine($"mean time {slowOld:F0} -> {slowNew:F0} ns per state; allocated bytes {allocated}");
bool pass = moved > 0 && elsewhere == 0 && branch == 0 && largest <= 1e-9 && worst <= 3e-5 && allocated == 0;
Console.WriteLine(pass ? "PASS-C4-MIXTURE-PRECISION" : "C4-MIXTURE-PRECISION-NOT-MET");
return pass ? 0 : 1;
