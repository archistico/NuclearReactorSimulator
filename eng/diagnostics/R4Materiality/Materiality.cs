using System.Text.Json;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R4Materiality;

internal sealed record NodeResult(string Probe, long Step, string Node, string Phase, double Pressure, bool Resolved, string ReferencePhase, double ReferencePressure);

internal sealed record PathResult(string Probe, long Step, double Elapsed, string Path, double Flow, double FormulaFlow, double ReferenceFlow, bool Resolved, bool SignChange);

internal sealed record WindowResult(string Path, int Window, double BackgroundMean, double ProductionMean, double ReferenceMean, double Shift, double FormulaShift, double Scale, double Ratio, bool SignChange, string Band, string FormulaBand, string UpperBand);

internal sealed record TrendResult(string Domain, string Observable, double ReferenceMean, double ReferenceSlope, double Guard, double[] Slopes, bool LoadSpecific);

/// <summary>One recorded trajectory: samples and the closing line that says whether the run arrived at its end.</summary>
internal sealed class Trajectory
{
    public Trajectory(byte[] data)
    {
        JsonElement[] lines = ParseLines(data);
        Seconds = lines.Where(l => l.Text("Kind") == "second").ToArray();
        Minutes = lines.Where(l => l.Text("Kind") == "minute").ToArray();
        Command = lines.Where(l => l.Text("Kind") == "load-command").Select(l => (JsonElement?)l).SingleOrDefault();
        End = lines[^1];
        Require(End.Text("Kind") == "end", "Trajectory without its closing line");
    }

    public JsonElement[] Seconds { get; }

    public JsonElement[] Minutes { get; }

    public JsonElement? Command { get; }

    public JsonElement End { get; }

    public bool Arrived(int seconds) =>
        End.Flag("Completed") && End.IsNull("Failure") && Seconds.Select(Elapsed).SequenceEqual(Enumerable.Range(0, seconds + 1)) && Minutes.Select(Elapsed).SequenceEqual(Enumerable.Range(0, (seconds / 60) + 1).Select(m => m * 60));

    public static int Elapsed(JsonElement row) => row.GetProperty("Elapsed").GetInt32();
}

/// <summary>
/// The analysis of Materiality Diagnostic 1 and the trends of P1B. The committed inventories are read again with
/// IAPWS-IF97 and only the end pressures of each hydraulic path are replaced; the plant never sees the reference.
/// </summary>
internal static class Materiality
{
    public const int BackgroundSeconds = 600;
    public const int HoldSeconds = 3_600;
    public const int WindowSeconds = 300;
    public const int Windows = 4;
    public const int Persistent = 3;
    public const double FlowFloor = 0.01;
    public const double Confirmed = 1;
    public const double NotExcluded = 0.1;
    public const double TrendMultiplier = 10;
    public const double TrendGuard = 1e-12;
    public static readonly string[] Paths = ["MCP", "CHANNEL", "RETURN", "FEEDWATER-PUMP"];
    public static readonly string[] Nodes = ["suction", "pressure", "outlet", "drum", "feedwater-inventory"];
    public static readonly (string Domain, string Observable)[] Observables =
    [
        .. new[] { "total-reactivity", "neutron-population", "fission-power", "reactor-thermal-power", "thermal-body-stored-energy" }.Select(o => ("NEUTRONICS-THERMAL-SOURCE", o)),
        .. new[] { "total-plant-mass", "thermofluid-stored-energy", "drum-mass", "drum-internal-energy", "drum-level", "primary-channel-flow", "primary-return-flow" }.Select(o => ("PRIMARY-INVENTORY-HYDRAULIC", o)),
        .. new[] { "turbine-inlet-pressure", "stage-steam-flow", "control-valve-position", "shaft-power", "rotor-kinetic-energy" }.Select(o => ("STEAM-PATH-TURBINE", o)),
        .. new[] { "flow-controller-integral", "speed-controller-integral", "level-controller-integral", "hotwell-controller-integral" }.Select(o => ("CONTROL-ACTUATOR-MEMORY", o)),
        .. new[] { "electrical-output", "frequency-slip", "phase-lead", "dispatch-adequacy" }.Select(o => ("ELECTROMECHANICAL-GRID", o)),
    ];

    public static (NodeResult[] Nodes, PathResult[] Paths) Compare(string probe, JsonElement[] minutes)
    {
        List<NodeResult> nodes = [];
        List<PathResult> paths = [];
        foreach (JsonElement minute in minutes)
        {
            long step = minute.GetProperty("LogicalStep").GetInt64();
            Dictionary<string, JsonElement> states = minute.Items("Nodes").ById();
            Dictionary<string, NodeResult> read = Nodes.ToDictionary(id => id, id => Read(probe, step, states[id]));
            nodes.AddRange(read.Values);
            foreach (JsonElement path in minute.Items("Paths"))
            {
                NodeResult from = read[path.Text("From")];
                NodeResult to = read[path.Text("To")];
                double boost = path.Number("BoostPa");
                double driving = from.Pressure - to.Pressure + boost;
                double reference = ((from.ReferencePressure - to.ReferencePressure) * 1_000_000) + boost;
                bool resolved = from.Resolved && to.Resolved;
                paths.Add(new(probe, step, Trajectory.Elapsed(minute), path.Text("Id"), path.Number("FlowKgS"), Flow(driving, path), resolved ? Flow(reference, path) : double.NaN, resolved,
                    resolved && Math.Sign(driving) != Math.Sign(reference) && Math.Abs(driving) > 1e-9 && Math.Abs(reference) > 1e-9));
            }
        }

        return ([.. nodes], [.. paths]);
    }

    private static NodeResult Read(string probe, long step, JsonElement node)
    {
        double volume = node.Number("VolumeM3") / node.Number("MassKg");
        double energy = node.Number("SpecificEnergy");
        bool mixture = node.Text("Phase") == "SaturatedMixture";
        NodeResult Result(bool resolved, string phase, double pressure) => new(probe, step, node.Text("Id"), node.Text("Phase"), node.Number("PressurePa"), resolved, phase, pressure);
        if (mixture && IapwsIf97Reference.TryResolveSaturatedMixtureFromSpecificVolumeAndInternalEnergy(volume, energy, out IapwsInverseReferenceState first))
        {
            return Result(true, "SaturatedMixture", first.PressureMegapascals);
        }

        if (IapwsIf97Reference.TryResolveRegion1FromSpecificVolumeAndInternalEnergy(volume, energy, out IapwsInverseReferenceState liquid))
        {
            return Result(true, "SubcooledLiquid", liquid.PressureMegapascals);
        }

        return !mixture && IapwsIf97Reference.TryResolveSaturatedMixtureFromSpecificVolumeAndInternalEnergy(volume, energy, out IapwsInverseReferenceState second)
            ? Result(true, "SaturatedMixture", second.PressureMegapascals)
            : Result(false, "Unspecified", double.NaN);
    }

    private static double Flow(double driving, JsonElement path)
    {
        if (Math.Abs(driving) <= 1e-15)
        {
            return 0;
        }

        double flow = Math.Sign(driving) * Math.Sqrt(Math.Abs(driving) / path.Number("Resistance"));
        return path.Flag("CheckValve") && flow < 0 ? 0 : flow;
    }

    public static WindowResult[] Late(PathResult[] background, PathResult[] load) =>
        Paths.SelectMany(path =>
        {
            double rest = background.Where(p => p.Path == path && p.Elapsed > BackgroundSeconds - WindowSeconds).Average(p => p.Flow);
            return Enumerable.Range(0, Windows).Select(index =>
            {
                int start = HoldSeconds - ((Windows - index) * WindowSeconds);
                PathResult[] rows = load.Where(p => p.Path == path && p.Elapsed > start && p.Elapsed <= start + WindowSeconds).ToArray();
                Require(rows.Length == WindowSeconds / 60, "Late window rows");
                double mean = rows.Average(r => r.Flow);
                double scale = Math.Max(FlowFloor, Math.Max(Math.Abs(mean - rest), Math.Abs(rows[^1].Flow - rows[0].Flow)));
                double shift = rows.Average(r => Math.Abs(r.ReferenceFlow - r.Flow));
                double formula = rows.Average(r => Math.Abs(r.ReferenceFlow - r.FormulaFlow));
                bool sign = rows.Any(r => r.SignChange);
                return new WindowResult(path, index + 1, rest, mean, rows.Average(r => r.ReferenceFlow), shift, formula, scale, shift / scale, sign,
                    Band(shift / scale, sign), Band(formula / scale, sign), Band((shift + FlowFloor) / scale, sign));
            });
        }).ToArray();

    private static string Band(double ratio, bool sign) =>
        !double.IsFinite(ratio) ? "REFERENCE-INVERSION-GAP" : sign || ratio >= Confirmed ? "CONFIRMED" : ratio >= NotExcluded ? "NOT-EXCLUDED" : "NOT-DEMONSTRATED";

    public static string Classify(IEnumerable<PathResult> paths, WindowResult[] windows, Func<WindowResult, string> band)
    {
        if (paths.Any(p => !p.Resolved))
        {
            return "REFERENCE-INVERSION-GAP";
        }

        bool Lasting(params string[] bands) => Paths.Any(path => windows.Count(w => w.Path == path && bands.Contains(band(w))) >= Persistent);
        return Lasting("CONFIRMED") ? "HYDRAULIC-MATERIALITY-CONFIRMED" : Lasting("CONFIRMED", "NOT-EXCLUDED") ? "HYDRAULIC-MATERIALITY-NOT-EXCLUDED" : "HYDRAULIC-MATERIALITY-NOT-DEMONSTRATED";
    }

    public static TrendResult[] Trends(JsonElement[] background, JsonElement[] load)
    {
        (double Time, double[] Values)[] Rows(JsonElement[] rows, Func<int, bool> keep) => rows.Where(r => keep(Trajectory.Elapsed(r))).Select(r => ((double)Trajectory.Elapsed(r), r.Numbers("Observables"))).ToArray();
        var rest = Rows(background, t => t >= BackgroundSeconds - WindowSeconds);
        var late = Enumerable.Range(0, Windows).Select(i => HoldSeconds - ((Windows - i) * WindowSeconds)).Select(start => Rows(load, t => t > start && t <= start + WindowSeconds)).ToArray();
        return Observables.Select((observable, i) =>
        {
            double mean = rest.Average(r => r.Values[i]);
            double slope = Slope(rest, i);
            double guard = Math.Max(Math.Abs(slope) * TrendMultiplier, TrendGuard * Math.Max(1, Math.Abs(mean)));
            double[] slopes = late.Select(w => Slope(w, i)).ToArray();
            double[] sorted = slopes.Select(Math.Abs).Order().ToArray();
            bool lasting = Math.Max(slopes.Count(s => s > guard), slopes.Count(s => s < -guard)) >= Persistent;
            return new TrendResult(observable.Domain, observable.Observable, mean, slope, guard, slopes, lasting && 0.5 * (sorted[1] + sorted[2]) > guard);
        }).ToArray();
    }

    private static double Slope((double Time, double[] Values)[] rows, int column)
    {
        double time = rows.Average(r => r.Time);
        double value = rows.Average(r => r.Values[column]);
        return rows.Sum(r => (r.Time - time) * (r.Values[column] - value)) / rows.Sum(r => (r.Time - time) * (r.Time - time));
    }
}
