using System.Globalization;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using R5Reentry;

// After trial 79: dense scan of superheated steam, to see whether its largest error lay between the sampled points.
// Diagnosis only; the recorded outcome does not change.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const double Low = 5e3, High = 10e6;
(double Kelvins, double Pascals, double Superheat, double Error, double Drift, bool Core)[] states = [.. Enumerable.Range(0, 1501).AsParallel().AsOrdered().SelectMany(i =>
{
    double celsius = 40 + (0.2 * i) + 0.0137, kelvins = celsius + 273.15, top = Math.Min(High, Reference.Saturation(kelvins));
    ReferenceConsistentTabulatedInverseResolver resolver = new();
    return Enumerable.Range(0, 1000).Select(j =>
    {
        double pascals = Low * Math.Pow(top / Low, j / 1000.0);
        WaterState water = Reference.Vapor(kelvins, pascals);
        double saturation = NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference.IapwsIf97Reference.SaturationTemperatureKelvins(pascals / 1e6);
        return resolver.TryResolve(water.Volume, water.Energy, out var state)
            ? (kelvins, pascals, kelvins - saturation, ((state.PressureMegapascals * 1e6) / pascals) - 1, state.TemperatureCelsius - celsius, celsius is >= 200 and <= 300)
            : (kelvins, pascals, kelvins - saturation, double.NaN, double.NaN, celsius is >= 200 and <= 300);
    }).ToArray();
})];

Report("all, 40-340 C", states);
Report("decisive, 200-300 C", [.. states.Where(s => s.Core)]);
foreach ((double from, double to) in new[] { (0.0, 1), (1, 3), (3, 10), (10, 30), (30, 100), (100, 400) })
{
    Report($"decisive, superheat {from}-{to} K", [.. states.Where(s => s.Core && s.Superheat >= from && s.Superheat < to)]);
}

foreach ((double from, double to) in new[] { (0.005, 0.1), (0.1, 1), (1, 3), (3, 5), (5, 10) })
{
    Report($"decisive, {from}-{to} MPa", [.. states.Where(s => s.Core && s.Pascals >= from * 1e6 && s.Pascals < to * 1e6)]);
}

static void Report(string name, (double Kelvins, double Pascals, double Superheat, double Error, double Drift, bool Core)[] rows)
{
    var solved = rows.Where(r => double.IsFinite(r.Error)).ToArray();
    if (solved.Length == 0)
    {
        return;
    }

    var worst = solved.MaxBy(r => Math.Abs(r.Error));
    double[] sorted = [.. solved.Select(r => Math.Abs(r.Error)).Order()];
    Console.WriteLine($"{name,-32}{rows.Length,8} states, unresolved {rows.Length - solved.Length}; median {sorted[sorted.Length / 2]:P2}, max {sorted[^1]:P2}, above 25% {solved.Count(r => Math.Abs(r.Error) > 0.25)}, above 10% {solved.Count(r => Math.Abs(r.Error) > 0.1)}; temperature max {solved.Max(r => Math.Abs(r.Drift)):F2} K; worst {worst.Kelvins - 273.15:F2} C {worst.Pascals / 1e6:G5} MPa superheat {worst.Superheat:F1} K");
}
