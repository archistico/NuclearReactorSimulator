using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Damped least squares with Lawson reweighting: each round multiplies a residual weight by its predicted size, which
/// moves the step from the smallest sum of squares towards the smallest maximum.
/// Crossed limits become heavily weighted equalities and are released when the step pulls away from them.
/// The net energy stored by the whole circuit is a 76th residual, scaled to the center maximum, so both fall together.
/// Series margins may shrink to a tenth per step and the governor uses a wider search range with the official buffer.
/// SurplusSearchModel stays pinned by trial 38.
/// </summary>
internal sealed class OpenSearchModel
{
    private const double EnergyWeight = 1e6;
    private const double ThermalUnitW = 10;
    private const double ActiveWeight = 1e4;
    private const double RetainedMargin = 0.1;
    private const double EnvelopeBuffer = 0.1;
    private const double WeightFloor = 1e-9;
    private const double PressureTarget = 0.98;
    private const double PressureProbe = 1e-7;
    private const double BranchShare = 5.0 / 9;
    private const double SurplusFloorW = 0.1;
    private const int SettlingRounds = 15;
    private const int MaximumReleases = 4;
    private readonly BoxedDirection[] directions;
    private readonly double[] units;
    private readonly BranchMap map;
    private readonly double[] coordinates;
    private readonly double[] residuals;
    private readonly double[] weighted;
    private readonly double[] capacities;
    private readonly double[] envelope;
    private readonly double[] factors;
    private readonly double[][] ranges;
    private readonly double[] buffers;
    private readonly double residualUnit;
    private readonly PressureLimit[] limits;
    private readonly int[] energyRows;
    private readonly double surplus;
    private readonly double surplusUnit;

    /// <summary>In each direction, upper holds the fixed damping unit; lower is not used.</summary>
    public OpenSearchModel(RecordAudit audit, JsonElement searchEnvelope, JsonElement officialEnvelope, JsonElement center, BoxedDirection[] directions, BranchMap map, PressureLimit[] limits)
    {
        this.directions = directions;
        this.map = map;
        this.limits = limits;
        units = directions.Select(d => d.upper).ToArray();
        coordinates = center.Numbers("Coordinates");
        residuals = center.Numbers("Residuals");
        weighted = audit.WeightedVector(center);
        capacities = RecordAudit.ReconstructCapacities(center);
        envelope = RecordAudit.EnvelopeVector(center);
        ranges = Enumerable.Range(0, 12).Select(i => searchEnvelope.Numbers(RecordAudit.EnvelopeKeys[i % 4])).ToArray();
        buffers = Enumerable.Range(0, 12).Select(i => officialEnvelope.Numbers(RecordAudit.EnvelopeKeys[i % 4])).Select(r => EnvelopeBuffer * (r[1] - r[0])).ToArray();
        JsonElement unit = new { Residuals = Enumerable.Repeat(1.0, 75).ToArray() }.ToElement();
        factors = audit.PhysicalResiduals(unit).ToElement().EnumerateArray()
            .Select(r => (r.Text("kind") == "energy" ? EnergyWeight : 1.0) / r.Number("physical")).ToArray();
        residualUnit = MaximumAbsolute(residuals) / 5;
        energyRows = EnergyRows(audit);
        surplus = Surplus(weighted);
        surplusUnit = Math.Max(Math.Abs(surplus) / MaximumAbsolute(residuals), SurplusFloorW);
    }

    /// <summary>Energy rows of the twelve nodes at the first checkpoint, inside the 75 residuals.</summary>
    public static int[] EnergyRows(RecordAudit audit)
    {
        JsonElement[] rows = audit.PhysicalResiduals(new { Residuals = new double[75] }.ToElement()).ToElement().EnumerateArray().ToArray();
        string first = rows[0].Text("checkpoint");
        int[] energy = Enumerable.Range(0, 75).Where(i => rows[i].Text("checkpoint") == first && rows[i].Text("kind") == "energy").ToArray();
        Require(energy.Length == 12, "Energy rows");
        return energy;
    }

    /// <summary>Returns the step with the lowest predicted maximum among the rounds that respect every limit, or null.</summary>
    public SearchStep? Solve(int reweightings, double damping)
    {
        List<Active> active = [];
        Dictionary<string, int> releases = [];
        double[] weights = Enumerable.Repeat(1.0, 76).ToArray();
        SearchStep? best = null;
        double lowest = double.PositiveInfinity;
        for (int round = 0; round < reweightings + SettlingRounds; round++)
        {
            SearchStep step = Solve(damping, weights, active);
            List<Active> violated;
            try
            {
                violated = Violations(step);
            }
            catch (InvalidDataException)
            {
                return best;
            }

            double[] after = [.. residuals.Zip(step.original_change, (a, b) => Math.Abs(a + b)), Math.Abs(surplus + Surplus(step.weighted_change)) / surplusUnit];
            double peak = after.Max();
            if (violated.Count == 0 && peak < lowest)
            {
                (best, lowest) = (step, peak);
            }

            violated.RemoveAll(v => active.Any(a => a.Name == v.Name));
            int released = active.RemoveAll(a =>
            {
                bool inside = a.Side * (a.Value(step) - a.Target) / a.Scale < -1e-9;
                int count = releases.GetValueOrDefault(a.Name);
                releases[a.Name] = inside && count < MaximumReleases ? count + 1 : count;
                return inside && count < MaximumReleases;
            });
            if (violated.Count == 0 && released == 0 && round >= reweightings)
            {
                return best;
            }

            if (round < reweightings)
            {
                double[] raised = weights.Zip(after, (w, v) => Math.Max(WeightFloor, w * v / peak)).ToArray();
                double total = ExactSum(raised) / raised.Length;
                weights = raised.Select(w => w / total).ToArray();
            }

            active.AddRange(violated);
        }

        return best;
    }

    private double Surplus(double[] values) => ExactSum(energyRows.Select(i => values[i])) * EnergyWeight;

    private SearchStep Solve(double damping, double[] weights, List<Active> active)
    {
        double[] roots = weights.Select(Math.Sqrt).ToArray();
        double[][] columns = directions.Select((d, j) => (double[])
        [
            .. d.weighted[..75].Select((v, i) => roots[i] * v * factors[i] * units[j] / residualUnit),
            roots[75] * Surplus(d.weighted) * units[j] / (surplusUnit * residualUnit),
            .. d.weighted[75..].Select(v => v * EnergyWeight * units[j] / ThermalUnitW),
            .. directions.Select((_, k) => k == j ? damping : 0.0),
            .. active.Select(a => ActiveWeight * a.Row(d) * units[j] / a.Scale),
        ]).ToArray();
        double[] target =
        [
            .. residuals.Select((v, i) => -roots[i] * v / residualUnit),
            -roots[75] * surplus / (surplusUnit * residualUnit),
            .. weighted[75..].Select(v => -v * EnergyWeight / ThermalUnitW),
            .. directions.Select(_ => 0.0),
            .. active.Select(a => ActiveWeight * a.Target / a.Scale),
        ];
        double[] coefficients = CoupledModel.LeastSquares(columns, target).Zip(units, (x, u) => x * u).ToArray();
        double[] Compose(int length, Func<BoxedDirection, double[]> read) =>
            Enumerable.Range(0, length).Select(i => ExactSum(coefficients.Zip(directions, (c, d) => c * read(d)[i]))).ToArray();
        double[] change = Compose(81, d => d.weighted);
        return new SearchStep(
            damping, active.Select(a => a.Name).ToArray(), coefficients, change[..75].Select((v, i) => v * factors[i]).ToArray(), change,
            Compose(15, d => d.capacities), Compose(12, d => d.envelope), Compose(24, d => d.coordinates), Compose(6, d => d.operating));
    }

    private List<Active> Violations(SearchStep step)
    {
        List<Active> result = [];
        for (int i = 0; i < 12; i++)
        {
            int row = i;
            double width = buffers[i] / EnvelopeBuffer;
            double low = ranges[i][0] + buffers[i];
            double high = ranges[i][1] - buffers[i];
            double value = envelope[i] + step.envelope_change[i];
            if (value < low - (1e-3 * width) || value > high + (1e-3 * width))
            {
                result.Add(new Active($"envelope:{i}", d => d.envelope[row], (value < low ? low : high) - envelope[i], width, value < low ? -1 : 1, s => s.envelope_change[row]));
            }
        }

        for (int i = 0; i < 15; i++)
        {
            int competitor = i;
            int expansion = (i / 5 * 5) + RecordAudit.Expansion;
            if (i == expansion)
            {
                continue;
            }

            double gap = capacities[i] - capacities[expansion];
            Require(gap > 0, "Center lacks strict expansion margin");
            if (step.capacity_change[i] - step.capacity_change[expansion] < (RetainedMargin - 1.01) * gap)
            {
                result.Add(new Active($"capacity:{i}", d => d.capacities[competitor] - d.capacities[expansion], (RetainedMargin - 1) * gap, gap, -1, s => s.capacity_change[competitor] - s.capacity_change[expansion]));
            }
        }

        // The local slope of the resolver is enough to steer; the caller checks the exact pressure before measuring.
        BranchNode[] origin = map.Resolve(coordinates);
        BranchNode[] moved = map.Resolve(coordinates.Zip(step.coordinates, (a, b) => a + b).ToArray());
        foreach (PressureLimit limit in limits)
        {
            int index = Array.FindIndex(origin, n => n.id == limit.node);
            if (moved[index].pressure_pa is not { } pressure || pressure <= limit.maximum_pa)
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
            result.Add(new Active(
                $"pressure:{limit.node}", d => (mass * d.coordinates[m]) + (energy * d.coordinates[m + 1]), (PressureTarget * limit.maximum_pa) - start, limit.maximum_pa, 1,
                s => (mass * s.coordinates[m]) + (energy * s.coordinates[m + 1])));
        }

        // One boundary line per node and round: a node may need a new line after the step has turned.
        foreach (BranchCut cut in map.Crossings(coordinates, step.coordinates))
        {
            int m = 2 * cut.node_index;
            result.Add(new Active(
                $"branch:{cut.node}:{cut.mass_normal:F6}", d => (cut.mass_normal * d.coordinates[m]) + (cut.energy_normal * d.coordinates[m + 1]), BranchShare * cut.bound, cut.bound, 1,
                s => (cut.mass_normal * s.coordinates[m]) + (cut.energy_normal * s.coordinates[m + 1])));
        }

        return result;
    }

    /// <summary>Side is +1 when the value must not exceed the target and -1 when it must not fall below it.</summary>
    private sealed record Active(string Name, Func<BoxedDirection, double> Row, double Target, double Scale, int Side, Func<SearchStep, double> Value);
}
