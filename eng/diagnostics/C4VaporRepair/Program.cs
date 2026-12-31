using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using R3Protocol;
using static R3Protocol.Evidence;
using After = NuclearReactorSimulator.Simulation.Physics.Fluids.ReferenceConsistentTabulatedInverseResolver;
using Before = C4VaporRepair.Before.ReferenceConsistentTabulatedInverseResolver;

// Compares the C4 closure before and after the repair, and the repaired interval with IAPWS-IF97. No plant is created.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const string SourceBefore = "EED188B6B8C8C9BF447E7F6E3CC0F050AB755B75F883BF5B672FA183A273DF81";
const double StoppedVolume = 0.030223667080057422;
const double StoppedEnergy = 2586561.5151841207;
const double PressureErrorLimit = 1e-3;
const double TemperatureErrorLimitKelvins = 0.1;
const double StepLimit = 1e-5;
const int Volumes = 1_200;
const int Reach = 6_000;

string root = Directory.GetCurrentDirectory();
string old = File.ReadAllText(Path.Combine(root, "eng/diagnostics/C4VaporRepair/ResolverBefore.cs")).Replace("namespace C4VaporRepair.Before;", "namespace NuclearReactorSimulator.Simulation.Physics.Fluids;");
Require(Digest(Encoding.UTF8.GetBytes(old)) == SourceBefore, "The reference copy is not the closure used by trials 61 and 64");

Before before = new();
After after = new();
MethodInfo boundary = typeof(Before).GetMethod("TryInterpolateSaturationByVaporVolume", BindingFlags.NonPublic | BindingFlags.Instance)!;
(double Energy, double Kelvins) Dry(double volume)
{
    object?[] arguments = [volume, null];
    Require((bool)boundary.Invoke(before, arguments)!, "Volume outside the saturation table");
    Type type = arguments[1]!.GetType();
    return ((double)type.GetProperty("VaporSpecificEnergy")!.GetValue(arguments[1])!, (double)type.GetProperty("TemperatureKelvins")!.GetValue(arguments[1])!);
}

double[] Grid(double from, double to, int count) => Enumerable.Range(0, count).Select(i => from * Math.Pow(to / from, i / (count - 1d))).ToArray();
bool Inside(double volume)
{
    object?[] arguments = [volume, null];
    return (bool)boundary.Invoke(before, arguments)!;
}

double[] candidates = Grid(1e-3, 300, 200_000).Where(Inside).ToArray();
double[] volumes = Grid(candidates[0], candidates[^1], Volumes);
volumes[^1] = candidates[^1];
volumes[0] = candidates[0];

// 1. Every state resolved before must return the same bits; only the two known intervals may change.
long compared = 0, changed = 0, added = 0, misplaced = 0;
void Same(double volume, double energy, double dry)
{
    bool was = before.TryResolveWithPath(volume, energy, out var x, out var from);
    bool now = after.TryResolveWithPath(volume, energy, out var y, out var to);
    Interlocked.Increment(ref compared);
    if (was)
    {
        bool same = now && (int)from == (int)to && x.Phase == y.Phase && Bits(x.TemperatureCelsius) == Bits(y.TemperatureCelsius) && Bits(x.PressureMegapascals) == Bits(y.PressureMegapascals)
            && x.VaporQuality.HasValue == y.VaporQuality.HasValue && Bits(x.VaporQuality ?? 0) == Bits(y.VaporQuality ?? 0);
        if (!same)
        {
            Interlocked.Increment(ref changed);
        }
    }
    else if (now)
    {
        Interlocked.Increment(ref added);
        double margin = energy - dry;
        if (!(Math.Abs(margin) <= 0.0500001 || (margin > 99.9999 && margin <= Reach)))
        {
            Interlocked.Increment(ref misplaced);
        }
    }
}

double[] wide = [.. Grid(9e-4, 400, 1_500), .. Grid(0.0009, 0.002, 500)];
Parallel.ForEach(wide, volume =>
{
    double dry = Inside(volume) ? Dry(volume).Energy : double.NaN;
    for (double energy = -20_000; energy <= 4_000_000; energy += 9_973)
    {
        Same(volume, energy, dry);
    }
});

// 2. No unanswered energy around dry saturated steam; pressure continuous and never falling with energy in the repaired part.
ConcurrentBag<double> steps = [];
long unanswered = 0, falling = 0, wrongPhase = 0;
double[] margins = [.. Enumerable.Range(-200, 401).Select(i => i * 0.001), .. Enumerable.Range(-100, Reach + 101).Select(i => (double)i), 99.99, 100.0001, 100.05];
Array.Sort(margins);
Parallel.ForEach(volumes, volume =>
{
    double dry = Dry(volume).Energy;
    double previous = double.NaN, previousMargin = double.NaN;
    bool previousNew = false;
    double worst = 0;
    foreach (double margin in margins)
    {
        Same(volume, dry + margin, dry);
        if (!after.TryResolve(volume, dry + margin, out var state))
        {
            Interlocked.Increment(ref unanswered);
            previous = double.NaN;
            continue;
        }

        bool isNew = !before.TryResolve(volume, dry + margin, out _);
        if (isNew && state.Phase != (margin < 0 ? FluidPhase.SaturatedMixture : FluidPhase.SuperheatedVapor) && Math.Abs(margin) > 1e-6)
        {
            Interlocked.Increment(ref wrongPhase);
        }

        if ((isNew || previousNew) && double.IsFinite(previous) && margin > previousMargin)
        {
            double change = (state.PressureMegapascals - previous) / state.PressureMegapascals;
            worst = Math.Max(worst, Math.Abs(change));
            if (change < -1e-12)
            {
                Interlocked.Increment(ref falling);
            }
        }

        (previous, previousMargin, previousNew) = (state.PressureMegapascals, margin, isNew);
    }

    steps.Add(worst);
});

// 3. Accuracy: IF97 states on the same volume, from dry steam to four kelvins above it.
ConcurrentBag<(bool New, double Pressure, double Kelvins)> errors = [];
Parallel.ForEach(volumes, volume =>
{
    double dry = Dry(volume).Kelvins;
    for (int i = 1; i <= 80; i++)
    {
        double kelvins = dry + (i * 0.05);
        if (kelvins > 623.15)
        {
            break;
        }

        double low = 1e-6, high = IapwsIf97Reference.SaturationPressureMegapascals(kelvins);
        if (IapwsIf97Reference.Region2(kelvins, high).SpecificVolumeCubicMetresPerKilogram > volume)
        {
            continue;
        }

        for (int n = 0; n < 100; n++)
        {
            double middle = 0.5 * (low + high);
            (low, high) = IapwsIf97Reference.Region2(kelvins, middle).SpecificVolumeCubicMetresPerKilogram > volume ? (middle, high) : (low, middle);
        }

        double energy = IapwsIf97Reference.Region2(kelvins, high).SpecificInternalEnergyJoulesPerKilogram;
        if (after.TryResolve(volume, energy, out var state) && state.Phase == FluidPhase.SuperheatedVapor)
        {
            errors.Add((!before.TryResolve(volume, energy, out _), Math.Abs((state.PressureMegapascals / high) - 1), Math.Abs(state.TemperatureCelsius + 273.15 - kelvins)));
        }
    }
});

// 4. No allocation while resolving.
after.TryResolve(StoppedVolume, StoppedEnergy, out _);
long allocated = GC.GetAllocatedBytesForCurrentThread();
bool stopped = false;
for (int i = 0; i < 10_000; i++)
{
    stopped = after.TryResolve(StoppedVolume, StoppedEnergy, out _);
}

allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
after.TryResolve(StoppedVolume, StoppedEnergy, out var solved);
var repaired = errors.Where(e => e.New).ToArray();
var existing = errors.Where(e => !e.New).ToArray();
double pressureError = repaired.Select(e => e.Pressure).DefaultIfEmpty(double.NaN).Max();
double temperatureError = repaired.Select(e => e.Kelvins).DefaultIfEmpty(double.NaN).Max();
Console.WriteLine($"volumes {volumes[0]:G6}..{volumes[^1]:G6} m3/kg; states compared {compared}; changed {changed}; added {added}; added elsewhere {misplaced}");
Console.WriteLine($"unanswered {unanswered}; wrong phase {wrongPhase}; falling pressure {falling}; largest relative pressure step {steps.Max():G4} (limit {StepLimit:G2})");
Console.WriteLine($"IF97 repaired states {repaired.Length}: pressure error {pressureError:G4} (limit {PressureErrorLimit:G2}), temperature error {temperatureError:G4} K (limit {TemperatureErrorLimitKelvins:G2})");
Console.WriteLine($"IF97 states already resolved {existing.Length}: pressure error {existing.Max(e => e.Pressure):G4}, temperature error {existing.Max(e => e.Kelvins):G4} K");
Console.WriteLine($"R4 stop resolved={stopped} {solved.Phase} {solved.PressureMegapascals:F6} MPa {solved.TemperatureCelsius:F4} C; allocated bytes {allocated}");
bool pass = changed == 0 && added > 0 && misplaced == 0 && unanswered == 0 && wrongPhase == 0 && falling == 0 && steps.Max() <= StepLimit
    && pressureError <= PressureErrorLimit && temperatureError <= TemperatureErrorLimitKelvins && stopped && allocated == 0;
Console.WriteLine(pass ? "PASS-C4-VAPOR-REPAIR" : "C4-VAPOR-REPAIR-NOT-MET");
return pass ? 0 : 1;

static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
