using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Certified linear program for the step: the smallest predicted maximum of the 75 residuals and of the scaled energy
/// surplus, inside a box and under every linear limit. The two solid temperatures are eliminated with the exact thermal
/// closure, which also keeps the program well scaled. A solution without its certificate is not used.
/// </summary>
internal sealed class ExactStepModel
{
    private const double EnergyWeight = 1e6;
    private const double EnvelopeBuffer = 0.1;
    private const double RetainedMargin = 0.1;
    private const double BranchShare = 5.0 / 9;
    private const double PressureTarget = 0.98;
    private const double PressureProbe = 1e-7;
    private const double SurplusFloorW = 0.1;
    private const double ThermalDriftW = 15;
    private const int MaximumRounds = 12;
    private static readonly double[] BoxShares = [1, 0.9, 0.8, 0.7];
    private readonly BoxedDirection[] columns;
    private readonly BranchMap map;
    private readonly PressureLimit[] limits;
    private readonly double[] coordinates;
    private readonly double[] residuals;
    private readonly double[] weighted;
    private readonly double[] capacities;
    private readonly double[] envelope;
    private readonly double[] factors;
    private readonly double[][] ranges;
    private readonly int[] energyRows;
    private readonly double maximum;
    private readonly double surplus;
    private readonly double surplusUnit;

    public ExactStepModel(RecordAudit audit, JsonElement envelopePolicy, JsonElement center, BoxedDirection[] directions, BranchMap map, PressureLimit[] limits)
    {
        this.map = map;
        this.limits = limits;
        columns = Eliminate(directions);
        coordinates = center.Numbers("Coordinates");
        residuals = center.Numbers("Residuals");
        weighted = audit.WeightedVector(center);
        capacities = RecordAudit.ReconstructCapacities(center);
        envelope = RecordAudit.EnvelopeVector(center);
        ranges = Enumerable.Range(0, 12).Select(i => envelopePolicy.Numbers(RecordAudit.EnvelopeKeys[i % 4])).ToArray();
        JsonElement unit = new { Residuals = Enumerable.Repeat(1.0, 75).ToArray() }.ToElement();
        factors = audit.PhysicalResiduals(unit).ToElement().EnumerateArray()
            .Select(r => (r.Text("kind") == "energy" ? EnergyWeight : 1.0) / r.Number("physical")).ToArray();
        energyRows = SurplusSearchModel.EnergyRows(audit);
        maximum = MaximumAbsolute(residuals);
        surplus = Surplus(weighted);
        surplusUnit = Math.Max(Math.Abs(surplus) / maximum, SurplusFloorW);
    }

    /// <summary>Index of the smallest series flow at each checkpoint.</summary>
    public static int[] Limiting(double[] capacities) =>
        Enumerable.Range(0, 3).Select(k => Enumerable.Range(0, 5).MinBy(j => capacities[(5 * k) + j])).ToArray();

    /// <summary>Null without a certificate or without settled limits. A held step keeps the limiting element of the center.</summary>
    public SearchStep? Solve(double box, bool held)
    {
        if (columns.Length == 0)
        {
            return null;
        }

        foreach (double share in BoxShares)
        {
            if (Solve(box * share, held, box) is { } step)
            {
                return step;
            }
        }

        return null;
    }

    private SearchStep? Solve(double box, bool held, double label)
    {
        double[] amplitude = columns.Select(d => d.upper * box).ToArray();
        double[][] objective =
        [
            .. Enumerable.Range(0, 75).Select(i => columns.Select((d, j) => d.weighted[i] * factors[i] * amplitude[j] / maximum).ToArray()),
            columns.Select((d, j) => Surplus(d.weighted) * amplitude[j] / (surplusUnit * maximum)).ToArray(),
        ];
        double[] value = [.. residuals.Select(v => v / maximum), surplus / (surplusUnit * maximum)];
        List<(string Name, double[] Row, double Bound)> rows = [];
        void AtMost(string name, Func<BoxedDirection, double> read, double bound)
        {
            double[] row = columns.Select((d, j) => read(d) * amplitude[j]).ToArray();
            double scale = MaximumAbsolute(row);
            if (row.Select(Math.Abs).Sum() > bound)
            {
                rows.Add((name, row.Select(v => v / scale).ToArray(), bound / scale));
            }
        }

        for (int i = 0; i < 12; i++)
        {
            int row = i;
            double buffer = EnvelopeBuffer * (ranges[i][1] - ranges[i][0]);
            AtMost($"envelope:{i}", d => d.envelope[row], Math.Max(0, ranges[i][1] - buffer - envelope[i]));
            AtMost($"envelope:{i}", d => -d.envelope[row], Math.Max(0, envelope[i] - ranges[i][0] - buffer));
        }

        for (int i = 77; i < 81; i++)
        {
            int row = i;
            double drift = (weighted[i] - weighted[75 + ((i - 75) % 2)]) * EnergyWeight;
            AtMost($"thermal:{i - 75}", d => d.weighted[row] * EnergyWeight, Math.Max(0, ThermalDriftW - drift));
            AtMost($"thermal:{i - 75}", d => -d.weighted[row] * EnergyWeight, Math.Max(0, ThermalDriftW + drift));
        }

        int[] limiting = Limiting(capacities);
        for (int k = 0; held && k < 3; k++)
        {
            int smallest = (5 * k) + limiting[k];
            foreach (int other in Enumerable.Range(5 * k, 5).Where(i => i != smallest))
            {
                AtMost($"capacity:{other}", d => d.capacities[smallest] - d.capacities[other], (1 - RetainedMargin) * (capacities[other] - capacities[smallest]));
            }
        }

        for (int round = 0; round < MaximumRounds; round++)
        {
            if (Optimum(objective, value, rows) is not { } solution)
            {
                return null;
            }

            double[] step = solution.Select((v, j) => v * amplitude[j]).ToArray();
            double[] Compose(int length, Func<BoxedDirection, double[]> read) =>
                Enumerable.Range(0, length).Select(i => ExactSum(step.Zip(columns, (c, d) => c * read(d)[i]))).ToArray();
            double[] moved = Compose(24, d => d.coordinates);
            int before = rows.Count;
            try
            {
                foreach (BranchCut cut in map.Crossings(coordinates, moved))
                {
                    int m = 2 * cut.node_index;
                    AtMost($"branch:{cut.node}", d => (cut.mass_normal * d.coordinates[m]) + (cut.energy_normal * d.coordinates[m + 1]), BranchShare * cut.bound);
                }
            }
            catch (InvalidDataException)
            {
                return null;
            }

            AddPressures(moved, AtMost);
            if (rows.Count > before)
            {
                continue;
            }

            double[] change = Compose(81, d => d.weighted);
            double[] original = change[..75].Select((v, i) => v * factors[i]).ToArray();
            Require(MaximumAbsolute(residuals.Zip(original, (a, b) => a + b)) <= maximum * (1 + 1e-6), "Certified step raises the maximum");
            string[] active = rows.Where(r => r.Bound - ExactSum(r.Row.Zip(solution, (a, b) => a * b)) <= 1e-7 * Math.Max(1, r.Bound)).Select(r => r.Name).Distinct().ToArray();
            return new SearchStep(label, active, step, original, change, Compose(15, d => d.capacities), Compose(12, d => d.envelope), moved, Compose(6, d => d.operating));
        }

        return null;
    }

    private void AddPressures(double[] moved, Action<string, Func<BoxedDirection, double>, double> atMost)
    {
        BranchNode[] origin = map.Resolve(coordinates);
        BranchNode[] target = map.Resolve(coordinates.Zip(moved, (a, b) => a + b).ToArray());
        foreach (PressureLimit limit in limits)
        {
            int index = Array.FindIndex(origin, n => n.id == limit.node);
            if (target[index].pressure_pa is not { } pressure || pressure <= limit.maximum_pa)
            {
                continue;
            }

            double start = origin[index].pressure_pa!.Value;
            double Slope(int coordinate)
            {
                double[] shifted = (double[])coordinates.Clone();
                shifted[coordinate] += PressureProbe;
                return (map.Resolve(shifted)[index].pressure_pa!.Value - start) / PressureProbe;
            }

            int m = 2 * index;
            double mass = Slope(m);
            double energy = Slope(m + 1);
            atMost($"pressure:{limit.node}", d => (mass * d.coordinates[m]) + (energy * d.coordinates[m + 1]), Math.Max(0, (PressureTarget * limit.maximum_pa) - start));
        }
    }

    /// <summary>Variables x in [-1, 1] and the maximum t, solved in the nonnegative form of the certified simplex.</summary>
    private static double[]? Optimum(double[][] objective, double[] value, List<(string Name, double[] Row, double Bound)> rows)
    {
        int n = objective[0].Length;
        double[] shifted = value.Zip(objective, (v, row) => v - ExactSum(row)).ToArray();
        double[][] matrix =
        [
            .. objective.Select(row => (double[])[.. row, -1]),
            .. objective.Select(row => (double[])[.. row.Select(v => -v), -1]),
            .. rows.Select(r => (double[])[.. r.Row, 0]),
            .. Enumerable.Range(0, n).Select(j => Enumerable.Range(0, n + 1).Select(i => i == j ? 1.0 : 0.0).ToArray()),
        ];
        double[] bounds = [.. shifted.Select(v => -v), .. shifted, .. rows.Select(r => r.Bound + ExactSum(r.Row)), .. Enumerable.Repeat(2.0, n)];
        try
        {
            LinearProgram.Solution solution = LinearProgram.Maximize(matrix, bounds, [.. new double[n], -1]);
            return solution.Audit is null ? null : solution.Primal[..n].Select(v => Math.Clamp(v - 1, -1, 1)).ToArray();
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private double Surplus(double[] values) => ExactSum(energyRows.Select(i => values[i])) * EnergyWeight;

    /// <summary>Every other direction carries the solid temperatures that keep both powers unchanged at the first checkpoint.</summary>
    private static BoxedDirection[] Eliminate(BoxedDirection[] directions)
    {
        BoxedDirection? fuel = directions.SingleOrDefault(d => d.label == "fuel-temperature-celsius");
        BoxedDirection? structure = directions.SingleOrDefault(d => d.label == "structure-temperature-celsius");
        if (fuel is null || structure is null)
        {
            return [];
        }

        return directions.Where(d => d != fuel && d != structure).Select(d =>
        {
            double a = d.weighted[75] / fuel.weighted[75];
            double b = d.weighted[76] / structure.weighted[76];
            double[] Mix(Func<BoxedDirection, double[]> read) => read(d).Select((v, i) => v - (a * read(fuel)[i]) - (b * read(structure)[i])).ToArray();
            return new BoxedDirection(d.label, d.lower, d.upper, Mix(x => x.coordinates), Mix(x => x.operating), Mix(x => x.weighted), Mix(x => x.capacities), Mix(x => x.envelope));
        }).ToArray();
    }
}
