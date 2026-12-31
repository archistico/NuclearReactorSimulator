using System.Globalization;
using System.Text.Json;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using R3Protocol;
using R4Materiality;

// Reads the frozen trial 74, finds the states its judge could not invert and solves them again with IF97 by bisection up to
// the saturation boundary. It never starts the plant and never changes the recorded outcome.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Evidence evidence = new(FindRoot());
Dictionary<string, byte[]> frozen = evidence.Frozen("r4-materiality-recheck74");
Trajectory background = new(frozen["run-1/candidate-background.jsonl"]), load = new(frozen["run-1/candidate-load.jsonl"]);
(NodeResult[] restNodes, PathResult[] rest) = Materiality.Compare("background", background.Minutes);
(NodeResult[] loadNodes, PathResult[] raised) = Materiality.Compare("load", load.Minutes);
double worst = 0;
int compared = 0;
foreach (NodeResult node in restNodes.Concat(loadNodes))
{
    JsonElement state = State(node);
    double volume = state.Number("VolumeM3") / state.Number("MassKg"), energy = state.Number("SpecificEnergy");
    Solution exact = Solve(volume, energy);
    if (node.Resolved)
    {
        compared++;
        worst = Math.Max(worst, Math.Abs(exact.Pascals - (node.ReferencePressure * 1e6)));
        continue;
    }

    Console.WriteLine($"UNRESOLVED {node.Probe} step {node.Step} {node.Node}: v={volume:R} u={energy:R} {node.Phase}, plant {node.Pressure:F3} Pa");
    Console.WriteLine($"  exact IF97 {exact.Phase} {exact.Pascals:F3} Pa at {exact.Kelvins - 273.15:F6} C, quality {exact.Quality:G6}; energy residual {exact.Residual:G3} J/kg; plant minus IF97 {node.Pressure - exact.Pascals:G5} Pa");
    Console.WriteLine($"  saturated liquid has this volume at {exact.Boundary - 273.15:F6} C: {exact.Boundary - exact.Kelvins:G4} K from the solution; scan points every 0.7 K (mixture) and 0.875 K (liquid)");
}

Console.WriteLine($"control: {compared} states the judge had resolved, largest pressure difference {worst:G4} Pa");
PathResult[] filledRest = [.. rest.Select(p => Fill(p, background))], filledRaised = [.. raised.Select(p => Fill(p, load))];
foreach ((PathResult before, PathResult after) in rest.Concat(raised).Zip(filledRest.Concat(filledRaised)).Where(p => !p.First.Resolved))
{
    Console.WriteLine($"path {after.Probe} {after.Elapsed} s {after.Path}: flow {after.Flow:F5}, IF97 {after.ReferenceFlow:F5} kg/s, sign change {after.SignChange}, in the last 1,200 s {after.Probe == "load" && after.Elapsed > 2400}");
}

WindowResult[] windows = Materiality.Late(filledRest, filledRaised);
PathResult[] all = [.. filledRest, .. filledRaised];
Console.WriteLine($"windows {windows.Length}: largest ratio {windows.Max(w => w.Ratio):G4}, with 0.01 kg/s added {windows.Max(w => (w.Shift + Materiality.FlowFloor) / w.Scale):G4}, limit {Materiality.NotExcluded}");
Console.WriteLine($"unchanged judge on the completed data: {Materiality.Classify(all, windows, w => w.Band)}; formula {Materiality.Classify(all, windows, w => w.FormulaBand)}; upper {Materiality.Classify(all, windows, w => w.UpperBand)}");
Console.WriteLine("recorded outcome stays R4-REFERENCE-GAP; diagnosis only");

JsonElement State(NodeResult node) => (node.Probe == "load" ? load : background).Minutes.Single(m => m.GetProperty("LogicalStep").GetInt64() == node.Step).Items("Nodes").Single(n => n.Text("Id") == node.Node);

PathResult Fill(PathResult path, Trajectory trajectory)
{
    if (path.Resolved)
    {
        return path;
    }

    JsonElement minute = trajectory.Minutes.Single(m => m.GetProperty("LogicalStep").GetInt64() == path.Step), row = minute.Items("Paths").Single(p => p.Text("Id") == path.Path);
    double Exact(string id)
    {
        JsonElement n = minute.Items("Nodes").Single(x => x.Text("Id") == id);
        return Solve(n.Number("VolumeM3") / n.Number("MassKg"), n.Number("SpecificEnergy")).Pascals;
    }

    double Plant(string id) => minute.Items("Nodes").Single(x => x.Text("Id") == id).Number("PressurePa");
    double driving = Exact(row.Text("From")) - Exact(row.Text("To")) + row.Number("BoostPa"), original = Plant(row.Text("From")) - Plant(row.Text("To")) + row.Number("BoostPa");
    double flow = Math.Sign(driving) * Math.Sqrt(Math.Abs(driving) / row.Number("Resistance"));
    return path with { ReferenceFlow = row.Flag("CheckValve") && flow < 0 ? 0 : flow, Resolved = true, SignChange = Math.Sign(driving) != Math.Sign(original) };
}

// Saturated liquid expands with temperature above 4 C, so one temperature has the wanted liquid volume. Below it the state
// is a mixture, above it liquid; the energy at that boundary says which.
static Solution Solve(double volume, double energy)
{
    double boundary = Bisect(277.2, 623.15, t => Liquid(t).SpecificVolumeCubicMetresPerKilogram - volume);
    bool mixture = volume > Liquid(623.15).SpecificVolumeCubicMetresPerKilogram || Liquid(boundary).SpecificInternalEnergyJoulesPerKilogram > energy;
    if (mixture)
    {
        double t = Bisect(273.16, boundary, x => Mixture(x, volume).Energy - energy);
        return new("SaturatedMixture", IapwsIf97Reference.SaturationPressureMegapascals(t) * 1e6, t, Mixture(t, volume).Quality, Mixture(t, volume).Energy - energy, boundary);
    }

    double Pressure(double t) => Bisect(IapwsIf97Reference.SaturationPressureMegapascals(t), 100, p => volume - IapwsIf97Reference.Region1(t, p).SpecificVolumeCubicMetresPerKilogram);
    double Energy(double t) => IapwsIf97Reference.Region1(t, Pressure(t)).SpecificInternalEnergyJoulesPerKilogram;
    double hot = Bisect(boundary, Math.Min(boundary + 20, 623.15), t => Energy(t) - energy);
    return new("SubcooledLiquid", Pressure(hot) * 1e6, hot, 0, Energy(hot) - energy, boundary);
}

static IapwsReferenceState Liquid(double t) => IapwsIf97Reference.Region1(t, IapwsIf97Reference.SaturationPressureMegapascals(t));

static (double Energy, double Quality) Mixture(double t, double volume)
{
    IapwsReferenceState f = Liquid(t), g = IapwsIf97Reference.Region2(t, IapwsIf97Reference.SaturationPressureMegapascals(t));
    double x = (volume - f.SpecificVolumeCubicMetresPerKilogram) / (g.SpecificVolumeCubicMetresPerKilogram - f.SpecificVolumeCubicMetresPerKilogram);
    return (f.SpecificInternalEnergyJoulesPerKilogram + (x * (g.SpecificInternalEnergyJoulesPerKilogram - f.SpecificInternalEnergyJoulesPerKilogram)), x);
}

static double Bisect(double low, double high, Func<double, double> rising)
{
    for (int i = 0; i < 200; i++)
    {
        double middle = 0.5 * (low + high);
        (low, high) = rising(middle) < 0 ? (middle, high) : (low, middle);
    }

    return high;
}

static string FindRoot()
{
    string folder = AppContext.BaseDirectory;
    while (!File.Exists(Path.Combine(folder, "NuclearReactorSimulator.sln")))
    {
        folder = Path.GetDirectoryName(folder)!;
    }

    return folder;
}

internal sealed record Solution(string Phase, double Pascals, double Kelvins, double Quality, double Residual, double Boundary);
