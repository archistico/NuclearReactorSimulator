using System.Globalization;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using After = NuclearReactorSimulator.Simulation.Physics.Fluids.ReferenceConsistentTabulatedInverseResolver;
using Before = C4LiquidRepair.Before.ReferenceConsistentTabulatedInverseResolver;

// Repair of the C4 liquid seam: the closure before and after, its continuity, and both against IAPWS-IF97.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Before before = new();
After after = new();
const int OldFormula = (int)Before.ResolutionPath.C2NearBoundaryLiquidPrefix;
object gate = new();

(int Path, FluidPhase Phase, double Celsius, double Megapascals) Old(double volume, double energy) =>
    before.TryResolveWithPath(volume, energy, out var state, out var path) ? ((int)path, state.Phase, state.TemperatureCelsius, state.PressureMegapascals) : (0, default, double.NaN, double.NaN);
(int Path, FluidPhase Phase, double Celsius, double Megapascals) New(double volume, double energy) =>
    after.TryResolveWithPath(volume, energy, out var state, out var path) ? ((int)path, state.Phase, state.TemperatureCelsius, state.PressureMegapascals) : (0, default, double.NaN, double.NaN);
double[] Grid(double from, double to, int count) => [.. Enumerable.Range(0, count).Select(i => from * Math.Pow(to / from, i / (count - 1d)))];

// 1. Only answers of the replaced formula may change; nothing may lose its answer.
long compared = 0, replaced = 0, kept = 0, elsewhere = 0, lost = 0, phase = 0;
Parallel.ForEach([.. Grid(9e-4, 400, 2_000), .. Grid(9.9e-4, 0.0018, 2_000)], volume =>
{
    long c = 0, r = 0, k = 0, e = 0, l = 0, p = 0;
    for (double energy = -20_000; energy <= 4_000_000; energy += 3_331)
    {
        var x = Old(volume, energy);
        var y = New(volume, energy);
        c++;
        if (x == y || (x.Path == 0 && y.Path == 0)) { k += x.Path == OldFormula ? 1 : 0; continue; }
        if (y.Path == 0) { l++; }
        if (x.Path != OldFormula) { e++; } else { r++; }
        if (y.Phase != FluidPhase.SubcooledLiquid) { p++; }
    }

    lock (gate) { compared += c; replaced += r; kept += k; elsewhere += e; lost += l; phase += p; }
});
Console.WriteLine($"states compared {compared}; replaced {replaced}; still on the old formula {kept}; changed elsewhere {elsewhere}; lost {lost}; wrong phase {phase}");

// 2. Largest pressure and temperature jump wherever the answering branch changes, along energy and along volume.
double Start(double volume)
{
    double low = 0, high = 1_670_000;
    for (int i = 0; i < 60; i++)
    {
        double middle = 0.5 * (low + high);
        var state = Old(volume, middle);
        (low, high) = state.Path != 0 && state.Phase == FluidPhase.SaturatedMixture ? (middle, high) : (low, middle);
    }

    return high;
}

double[] volumes = Grid(0.00100025, 0.00174, 3_000);
Dictionary<string, (double Kpa, double Kelvin, double Volume, double Energy, int Count)> Jumps(string name, Func<double, double, (int Path, FluidPhase Phase, double Celsius, double Megapascals)> read)
{
    Dictionary<string, (double Kpa, double Kelvin, double Volume, double Energy, int Count)> worst = [];
    void Note(string axis, (int Path, FluidPhase Phase, double Celsius, double Megapascals) a, (int Path, FluidPhase Phase, double Celsius, double Megapascals) b, double volume, double energy)
    {
        if (a.Path == 0 || b.Path == 0) { lock (gate) { string hole = axis + " HOLE"; worst.TryGetValue(hole, out var h); worst[hole] = (0, 0, volume, energy, h.Count + 1); } return; }
        double kpa = Math.Abs(a.Megapascals - b.Megapascals) * 1e3, kelvin = Math.Abs(a.Celsius - b.Celsius);
        string key = $"{axis} {Math.Min(a.Path, b.Path)}-{Math.Max(a.Path, b.Path)}";
        lock (gate)
        {
            worst.TryGetValue(key, out var w);
            worst[key] = kpa > w.Kpa ? (kpa, Math.Max(kelvin, w.Kelvin), volume, energy, w.Count + 1) : (w.Kpa, Math.Max(kelvin, w.Kelvin), w.Volume, w.Energy, w.Count + 1);
        }
    }

    Parallel.ForEach(volumes, volume =>
    {
        double start = Start(volume) - 50;
        for (int i = 0; i < 1_200; i++)
        {
            double a = start + (i * 10), b = a + 10;
            if (read(volume, a).Path == read(volume, b).Path) { continue; }
            for (int n = 0; n < 45; n++) { double m = 0.5 * (a + b); if (read(volume, m).Path == read(volume, a).Path) { a = m; } else { b = m; } }
            Note("energy", read(volume, a), read(volume, b), volume, b);
        }

        // Four energies above saturation, crossing the branches along volume.
        foreach (double margin in new[] { 200d, 1_000, 2_500, 6_000 })
        {
            double energy = start + 50 + margin, a = volume, b = volume * 1.0002;
            if (read(a, energy).Path == read(b, energy).Path) { continue; }
            for (int n = 0; n < 45; n++) { double m = 0.5 * (a + b); if (read(m, energy).Path == read(a, energy).Path) { a = m; } else { b = m; } }
            Note("volume", read(a, energy), read(b, energy), b, energy);
        }
    });
    Console.WriteLine(name + ": branch pair, crossings, largest jump");
    foreach (var (key, w) in worst.OrderBy(w => w.Key, StringComparer.Ordinal)) { Console.WriteLine($"  {key,-14}{w.Count,6}  {w.Kpa:G4} kPa  {w.Kelvin:G3} K  at v={w.Volume:G7} u={w.Energy:F1}"); }
    return worst;
}

Jumps("before", Old);
var jumps = Jumps("after", New);
var leftovers = volumes.AsParallel().SelectMany(volume =>
{
    double start = Start(volume);
    return Enumerable.Range(1, 1_200).Select(i => (Volume: volume, State: New(volume, start + (i * 10)))).Where(x => x.State.Path == OldFormula).Take(1);
}).ToArray();
double coldest = leftovers.Length == 0 ? double.PositiveInfinity : leftovers.Min(x => x.State.Celsius);
Console.WriteLine($"volumes still using the old formula within 12 kJ/kg of saturation: {leftovers.Length} of {volumes.Length}, from {leftovers.Select(x => x.Volume).DefaultIfEmpty(double.NaN).Min():G6} m3/kg, never below {coldest:F2} C");

// 3. Accuracy on IF97 liquid states of the same volumes that the old formula answered.
double[] pressures = [0.1, 1, 15, 100];
var errors = pressures.ToDictionary(p => p, _ => (Old: 0d, OldShare: 0d, New: 0d, NewShare: 0d, OldKelvin: 0d, NewKelvin: 0d, Count: 0));
Parallel.ForEach(volumes, volume =>
{
    double high = Start(volume);
    for (int i = 1; i < 60; i++)
    {
        double energy = high + (i * 100);
        var x = Old(volume, energy);
        if (x.Path != OldFormula || !IapwsIf97Reference.TryResolveRegion1FromSpecificVolumeAndInternalEnergy(volume, energy, out IapwsInverseReferenceState exact)) { continue; }
        var y = New(volume, energy);
        double p = exact.PressureMegapascals, band = pressures.First(limit => p <= limit);
        lock (gate)
        {
            var e = errors[band];
            errors[band] = (Math.Max(e.Old, Math.Abs(x.Megapascals - p) * 1e3), Math.Max(e.OldShare, Math.Abs((x.Megapascals / p) - 1)), Math.Max(e.New, Math.Abs(y.Megapascals - p) * 1e3), Math.Max(e.NewShare, Math.Abs((y.Megapascals / p) - 1)),
                Math.Max(e.OldKelvin, Math.Abs(x.Celsius + 273.15 - exact.TemperatureKelvins)), Math.Max(e.NewKelvin, Math.Abs(y.Celsius + 273.15 - exact.TemperatureKelvins)), e.Count + 1);
        }
    }
});
foreach (var (limit, e) in errors) { Console.WriteLine($"IF97 up to {limit} MPa, {e.Count} states: before {e.Old:F2} kPa {e.OldShare:P2} {e.OldKelvin:G3} K; after {e.New:F2} kPa {e.NewShare:P2} {e.NewKelvin:G3} K"); }

// 4. No allocation, on the state that stopped the second R4 run.
const double Volume = 10 / 7509.308278259127, Energy = 1227435.4797100287 - 100;
after.TryResolve(Volume, Energy, out _);
long allocated = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 10_000; i++) { after.TryResolve(Volume, Energy, out _); }
allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
Console.WriteLine($"R4 stop volume, 100 J/kg below: {Old(Volume, Energy).Megapascals:F4} -> {New(Volume, Energy).Megapascals:F4} MPa (path {New(Volume, Energy).Path}); allocated bytes {allocated}");
bool joined = jumps.Any(j => j.Key.EndsWith("-8", StringComparison.Ordinal)) && jumps.Where(j => j.Key.EndsWith("-8", StringComparison.Ordinal)).All(j => j.Value.Kpa <= 0.01);
bool accurate = errors.Where(e => e.Key <= 15).All(e => e.Value.Count > 0 && e.Value.New <= Math.Min(10, e.Value.Old) && e.Value.NewKelvin <= 0.01);
bool pass = replaced > 0 && elsewhere == 0 && lost == 0 && phase == 0 && joined && coldest >= 345 && accurate && allocated == 0;
Console.WriteLine(pass ? "PASS-C4-LIQUID-REPAIR" : "C4-LIQUID-REPAIR-NOT-MET");
return pass ? 0 : 1;
