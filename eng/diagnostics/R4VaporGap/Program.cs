using System.Globalization;
using System.Reflection;
using NuclearReactorSimulator.Simulation.Physics.Fluids;

// Reads the C4 closure around the steam state that stopped R4. No plant is created and nothing is changed.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const double Volume = 0.030223667080057422;
const double Energy = 2586561.5151841207;
const int Reach = 40_000;
ReferenceConsistentTabulatedInverseResolver resolver = new();
MethodInfo boundary = typeof(ReferenceConsistentTabulatedInverseResolver).GetMethod("TryInterpolateSaturationByVaporVolume", BindingFlags.NonPublic | BindingFlags.Instance)!;

double DrySteamEnergy(double volume)
{
    object?[] arguments = [volume, null];
    return (bool)boundary.Invoke(resolver, arguments)! ? (double)arguments[1]!.GetType().GetProperty("VaporSpecificEnergy")!.GetValue(arguments[1])! : double.NaN;
}

string Describe(double margin) => resolver.TryResolveWithPath(Volume, DrySteamEnergy(Volume) + margin, out var state, out var path) ? $"{path} {state.Phase} {state.PressureMegapascals:F4} MPa" : "UNRESOLVED";

Console.WriteLine($"R4 stop: energy above dry saturated steam {Energy - DrySteamEnergy(Volume):F4} J/kg; resolved={resolver.TryResolve(Volume, Energy, out _)}");
foreach (double margin in new[] { -1, -0.06, -0.04, 0, 0.04, 0.06, 1, 99, 101, 200, 300, 1000, 3000 })
{
    Console.WriteLine($"{margin,8} J/kg {Describe(margin)}");
}

Console.WriteLine("m3/kg    unresolved energies above dry saturated steam, J/kg, 1 J/kg steps");
foreach (double volume in new[] { 0.025, 0.028, 0.03, Volume, 0.0305, 0.031, 0.032, 0.034, 0.036, 0.038, 0.04, 0.045, 0.05, 0.06, 0.08, 0.1, 0.2, 0.5, 1, 5, 10 })
{
    double dry = DrySteamEnergy(volume);
    int[] missing = Enumerable.Range(1, Reach).Where(margin => !resolver.TryResolve(volume, dry + margin, out _)).ToArray();
    Console.WriteLine(missing.Length == 0 ? $"{volume,-9:G4}none" : $"{volume,-9:G4}{missing[0]}..{missing[^1]} ({missing.Length} points)");
}
