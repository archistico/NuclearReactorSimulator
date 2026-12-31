using System.Text.Json;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Last refinement near the criterion. The resolver returns the pressure of a two-phase node on a fixed grid of about 0.001
/// to 0.003 Pa, worth several residual units. The linear model is completed with the offline difference between resolved and
/// linear pressure, times the measured effect of one pascal on residuals and flows, and the grid combination with the lowest
/// prediction is chosen. The smallest flow of the turbine line follows <see cref="SeriesSwitch"/>.
/// </summary>
internal sealed class SeriesPolish
{
    public static readonly string[] GridNodes = ["outlet", "drum", "steam", "header", "stop-out", "control-out", "turbine-inlet"];
    public const double ShiftPa = 0.004;
    public static readonly double[] Dampings = [0.1, 1, 10, 100];
    private const int Rounds = 5;
    private readonly BranchMap map;
    private readonly PumpCurve pumps;
    private readonly BoxedDirection[] columns;
    private readonly double[][] pressures;
    private readonly double[] factors;
    private readonly double[][] effect;
    private readonly int[] nodes;
    private static readonly PressureTarget[] Liquid = [new("hotwell", false, 5e-5), new("feedwater-inventory", false, 5e-5)];
    private readonly PressureTargets liquid;
    private readonly int[] smooth;
    private readonly SeriesSwitch flows;
    private readonly double[][] states;

    public SeriesPolish(BranchMap map, PumpCurve pumps, SeriesSwitch flows, BoxedDirection[] all, double[][] pressures, double[] factors, double[][] effect)
    {
        this.map = map;
        this.pumps = pumps;
        this.pressures = pressures;
        this.factors = factors;
        this.flows = flows;
        liquid = new PressureTargets(map, Liquid);
        columns = Closed(all);
        states = columns.Select(SeriesSwitch.State).ToArray();
        this.effect = effect;
        string[] ids = map.Resolve(new double[24]).Select(n => n.id).ToArray();
        nodes = GridNodes.Select(n => Array.IndexOf(ids, n)).ToArray();
        smooth = Enumerable.Range(0, columns.Length).Where(j => !nodes.Contains(Owner(columns[j]))).ToArray();
    }

    /// <summary>One refined point: position, summed weighted change from its origin and predicted maximum.</summary>
    public sealed record Point(double[] coordinates, double[] operating, double[] weighted_change, double[] capacity_change, double[] envelope_change, int[] pattern, double predicted);

    /// <summary>
    /// Change of the first-checkpoint state for one pascal in each node. It needs a mass and an energy
    /// column of every node, so it comes from a basis without missing directions.
    /// </summary>
    public static double[][] PascalEffect(BoxedDirection[] all, double[][] pressures)
    {
        BoxedDirection[] columns = Closed(all);
        return Enumerable.Range(0, 12).Select(i => Effect(columns, pressures, i, Enumerable.Range(0, columns.Length).Where(j => Owner(columns[j]) == i).ToArray())).ToArray();
    }

    /// <summary>
    /// The refined points with the lowest predictions. Every chain starts from the least-squares step, with one of the dampings, shifts the grid nodes
    /// at random and then keeps single-node shifts that lower the prediction; the other columns compensate each time.
    /// </summary>
    public Point[] Refine(JsonElement origin, double[] measured, int chains, int moves, int keep, int seed)
    {
        double[] residuals = origin.Numbers("Residuals");
        double[] unit = columns.Select(c => c.upper).ToArray();
        double[] raw = origin.Items("Raw").Select(n => n.Number("Pressure")).ToArray();
        double[] speeds = origin.Numbers("OperatingPointFractions");

        // The pump law has its own slope at the origin, which can lie several kilopascal away from the center.
        double[][] bent = columns.Select((c, j) => pumps.Change(pumps.Slope(raw, speeds, pressures[j], c.operating), new double[PumpCurve.Pumps])).ToArray();
        System.Collections.Concurrent.ConcurrentDictionary<string, double[][]> patterns = new();
        double[][] Rows(int[] pattern) => patterns.GetOrAdd(string.Join(' ', pattern), _ =>
            flows.Columns(columns, pattern).Select((c, j) => c.weighted.Select((v, i) => v + bent[j][i]).ToArray()).ToArray());
        double[][] goals = Dampings.Select(d => Adjust(residuals, new double[columns.Length], Enumerable.Range(0, columns.Length).ToArray(), unit, Rows(flows.Pattern(measured)), d)).ToArray();
        double[] slopes = Slopes(origin.Numbers("Coordinates"));
        return Enumerable.Range(0, chains).AsParallel().AsOrdered().Select(chain =>
        {
            Random random = new(seed + chain);
            double[] shift = nodes.Select(_ => chain < Dampings.Length ? 0 : ((2 * random.NextDouble()) - 1) * ShiftPa).ToArray();
            Point? best = Settle(origin, measured, residuals, goals[chain % Dampings.Length], shift, slopes, unit, Rows, Dampings[chain % Dampings.Length]);
            for (int move = 0; move < moves; move++)
            {
                double[] trial = (double[])shift.Clone();
                trial[random.Next(nodes.Length)] += ((2 * random.NextDouble()) - 1) * ShiftPa;
                if (Settle(origin, measured, residuals, goals[chain % Dampings.Length], trial, slopes, unit, Rows, Dampings[chain % Dampings.Length]) is { } point && (best is null || point.predicted < best.predicted))
                {
                    best = point;
                    shift = trial;
                }
            }

            return best;
        }).OfType<Point>().OrderBy(p => p.predicted).DistinctBy(p => string.Join(' ', map.Resolve(p.coordinates).Where(n => GridNodes.Contains(n.id)).Select(n => n.pressure_pa!.Value.ToString("R")))).Take(keep).ToArray();
    }

    private Point? Settle(JsonElement origin, double[] measured, double[] residuals, double[] goal, double[] shift, double[] slopes, double[] unit, Func<int[], double[][]> rows, double damping)
    {
        double[] step = goal;
        Point? best = null;
        for (int round = 0; round < Rounds; round++)
        {
            if (Predict(origin, measured, step, shift.Zip(slopes, (s, k) => s / k).ToArray()) is not { } point)
            {
                break;
            }

            best = best is null || point.predicted < best.predicted ? point : best;
            step = Adjust(residuals.Select((r, i) => r + (point.weighted_change[i] * factors[i])).ToArray(), step, smooth, unit, rows(point.pattern), damping);
        }

        return best;
    }

    /// <summary>Pressure slope of each grid node against a common factor on its mass and energy.</summary>
    private double[] Slopes(double[] coordinates) =>
        nodes.Select(i => (map.Resolve(Scaled(coordinates, i, 1e-6))[i].pressure_pa!.Value - map.Resolve(coordinates)[i].pressure_pa!.Value) / 1e-6).ToArray();

    private static double[] Scaled(double[] coordinates, int node, double value)
    {
        double[] result = (double[])coordinates.Clone();
        result[2 * node] = ((1 + coordinates[2 * node]) * (1 + value)) - 1;
        result[(2 * node) + 1] = ((1 + coordinates[(2 * node) + 1]) * (1 + value)) - 1;
        return result;
    }

    /// <summary>Prediction at a step from a measured origin, with the pressures that the resolver really returns.</summary>
    public Point? Predict(JsonElement origin, double[] measured, double[] step, double[] scales)
    {
        double[] Sum(int length, Func<BoxedDirection, double[]> read) => Enumerable.Range(0, length).Select(i => ExactSum(step.Zip(columns, (s, c) => s * read(c)[i]))).ToArray();
        double[] coordinates = Add(origin.Numbers("Coordinates"), Sum(24, c => c.coordinates));
        for (int g = 0; g < nodes.Length; g++)
        {
            coordinates = Scaled(coordinates, nodes[g], scales[g]);
        }

        double[] operating = Add(origin.Numbers("OperatingPointFractions"), Sum(6, c => c.operating));
        double[] before = origin.Items("Raw").Select(n => n.Number("Pressure")).ToArray();
        double[] linear = before.Select((p, i) => p + ExactSum(step.Zip(pressures, (s, c) => s * c[i]))).ToArray();

        // Nearly liquid nodes: their pressure slope changes over a few kilopascal, so the pressure itself is imposed.
        if (liquid.Close(coordinates, linear) is not { } settled)
        {
            return null;
        }

        coordinates = settled;
        double?[] resolved = map.Resolve(coordinates).Select(n => n.pressure_pa).ToArray();
        if (resolved.Any(p => p is null))
        {
            return null;
        }

        double[] after = resolved.Select(p => p!.Value).ToArray();
        if (pumps.Bend(after, operating) is not { } bend || pumps.Bend(before, origin.Numbers("OperatingPointFractions")) is not { } bent)
        {
            return null;
        }

        double[] off = after.Select((p, i) => p - linear[i]).ToArray();
        double[] curve = pumps.Change(bend, bent);
        double[] change = Enumerable.Range(0, SeriesSwitch.Rows).Select(i => ExactSum(step.Zip(states, (s, c) => s * c[i])) + ExactSum(off.Zip(effect, (d, e) => d * e[i]))).ToArray();
        double[] reached = flows.Reach(measured, change);
        double[] moved = reached.Select((v, i) => v - measured[i] + (i < 81 ? curve[i] : 0)).ToArray();
        double predicted = MaximumAbsolute(origin.Numbers("Residuals").Select((r, i) => r + (moved[i] * factors[i])).ToArray());
        return new Point(coordinates, operating, moved[..81], moved[81..96], moved[96..], flows.Pattern(reached), predicted);
    }

    /// <summary>Regularized least squares on scaled columns, by Householder reflections.</summary>
    private double[] Adjust(double[] residuals, double[] step, int[] free, double[] unit, double[][] own, double damping)
    {
        int n = free.Length;
        int m = residuals.Length + n;
        double[][] a = new double[m][];
        for (int i = 0; i < m; i++)
        {
            a[i] = new double[n + 1];
            for (int k = 0; k < n; k++)
            {
                a[i][k] = i < residuals.Length ? own[free[k]][i] * factors[i] * unit[free[k]] : i - residuals.Length == k ? damping : 0;
            }

            a[i][n] = i < residuals.Length ? -residuals[i] : 0;
        }

        for (int k = 0; k < n; k++)
        {
            double norm = Math.Sqrt(Enumerable.Range(k, m - k).Sum(i => a[i][k] * a[i][k]));
            double alpha = a[k][k] > 0 ? -norm : norm;
            double[] v = Enumerable.Range(k, m - k).Select(i => a[i][k] - (i == k ? alpha : 0)).ToArray();
            double square = v.Sum(x => x * x);
            for (int c = k; c <= n; c++)
            {
                double share = 2 * Enumerable.Range(k, m - k).Sum(i => v[i - k] * a[i][c]) / square;
                for (int i = k; i < m; i++)
                {
                    a[i][c] -= share * v[i - k];
                }
            }
        }

        double[] solution = new double[n];
        for (int k = n - 1; k >= 0; k--)
        {
            solution[k] = (a[k][n] - Enumerable.Range(k + 1, n - k - 1).Sum(c => a[k][c] * solution[c])) / a[k][k];
        }

        double[] result = (double[])step.Clone();
        for (int k = 0; k < n; k++)
        {
            result[free[k]] += solution[k] * unit[free[k]];
        }

        return result;
    }

    /// <summary>Response of the common factor on mass and energy of a node, divided by its pressure change.</summary>
    private static double[] Effect(BoxedDirection[] columns, double[][] pressures, int node, int[] own)
    {
        double[]? best = null;
        double Mass(int j) => columns[j].coordinates[2 * node];
        double Energy(int j) => columns[j].coordinates[(2 * node) + 1];
        foreach ((int a, int b) in from a in Enumerable.Range(0, own.Length) from b in Enumerable.Range(a + 1, own.Length - a - 1) select (a, b))
        {
            double determinant = (Mass(own[a]) * Energy(own[b])) - (Mass(own[b]) * Energy(own[a]));
            if (Math.Abs(determinant) > 1e-3 * Math.Max(Math.Abs(Mass(own[a]) * Energy(own[b])), Math.Abs(Mass(own[b]) * Energy(own[a]))))
            {
                best = new double[own.Length];
                best[a] = (Energy(own[b]) - Mass(own[b])) / determinant;
                best[b] = (Mass(own[a]) - Energy(own[a])) / determinant;
                break;
            }
        }

        if (best is null)
        {
            throw new InvalidDataException("Pascal effect without two columns of a node");
        }

        double slope = ExactSum(best.Select((v, k) => v * pressures[own[k]][node]));
        double[] first = Enumerable.Range(0, SeriesSwitch.Rows).Select(i => ExactSum(best.Select((v, k) => v * SeriesSwitch.State(columns[own[k]])[i])) / slope).ToArray();
        return Enumerable.Range(0, SeriesSwitch.Rows).Select(i => i < 75 ? first[i % 25] : i is >= 81 and < 96 ? first[81 + ((i - 81) % 5)] : 0).ToArray();
    }

    /// <summary>Node moved by a column, or -1 when it moves an operating fraction or several nodes.</summary>
    private static int Owner(BoxedDirection column)
    {
        int[] moved = Enumerable.Range(0, 24).Where(i => column.coordinates[i] != 0).Select(i => i / 2).Distinct().ToArray();
        return moved.Length == 1 ? moved[0] : -1;
    }

    /// <summary>Every direction carries the solid temperatures that keep both thermal powers unchanged at the first checkpoint.</summary>
    private static BoxedDirection[] Closed(BoxedDirection[] all)
    {
        BoxedDirection fuel = all.Single(d => d.label == "fuel-temperature-celsius");
        BoxedDirection structure = all.Single(d => d.label == "structure-temperature-celsius");
        return all.Where(d => d != fuel && d != structure).Select(d =>
        {
            double a = d.weighted[75] / fuel.weighted[75];
            double b = d.weighted[76] / structure.weighted[76];
            double[] Mix(Func<BoxedDirection, double[]> read) => read(d).Select((v, i) => v - (a * read(fuel)[i]) - (b * read(structure)[i])).ToArray();
            return new BoxedDirection(d.label, d.lower, d.upper, Mix(x => x.coordinates), Mix(x => x.operating), Mix(x => x.weighted), Mix(x => x.capacities), Mix(x => x.envelope));
        }).ToArray();
    }

    private static double[] Add(double[] a, double[] b) => a.Zip(b, (x, y) => x + y).ToArray();
}
