using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Damped least-squares step whose crossed limits (envelope, capacity margin, resolver branch) become heavily weighted
/// equalities. CoupledModel stays pinned by trial 30.
/// </summary>
internal sealed class SearchModel
{
    private const double EnergyWeight = 1e6;
    private const double ThermalUnitW = 10;
    private const double ActiveWeight = 100;
    private const double RetainedMargin = 0.6;
    private const double EnvelopeBuffer = 0.1;
    private const int Rounds = 12;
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
    private readonly double residualUnit;

    /// <summary>In each direction, upper holds the fixed damping unit; lower is not used.</summary>
    public SearchModel(RecordAudit audit, JsonElement envelopePolicy, JsonElement center, BoxedDirection[] directions, BranchMap map)
    {
        this.directions = directions;
        this.map = map;
        units = directions.Select(d => d.upper).ToArray();
        coordinates = center.Numbers("Coordinates");
        residuals = center.Numbers("Residuals");
        weighted = audit.WeightedVector(center);
        capacities = RecordAudit.ReconstructCapacities(center);
        envelope = RecordAudit.EnvelopeVector(center);
        ranges = Enumerable.Range(0, 12).Select(i => envelopePolicy.Numbers(RecordAudit.EnvelopeKeys[i % 4])).ToArray();
        JsonElement unit = new { Residuals = Enumerable.Repeat(1.0, 75).ToArray() }.ToElement();
        factors = audit.PhysicalResiduals(unit).ToElement().EnumerateArray()
            .Select(r => (r.Text("kind") == "energy" ? EnergyWeight : 1.0) / r.Number("physical")).ToArray();
        residualUnit = MaximumAbsolute(residuals) / 5;
    }

    /// <summary>Returns null when the active limits do not settle within the declared rounds.</summary>
    public SearchStep? Solve(double damping)
    {
        List<Active> active = [];
        for (int round = 0; round < Rounds; round++)
        {
            SearchStep step = Solve(damping, active);
            List<Active> violated;
            try
            {
                violated = Violations(step);
            }
            catch (InvalidDataException)
            {
                return null;
            }

            violated.RemoveAll(v => active.Any(a => a.Name == v.Name));
            if (violated.Count == 0)
            {
                return step;
            }

            active.AddRange(violated);
        }

        return null;
    }

    private SearchStep Solve(double damping, List<Active> active)
    {
        double[][] columns = directions.Select((d, j) => (double[])
        [
            .. d.weighted[..75].Select((v, i) => v * factors[i] * units[j] / residualUnit),
            .. d.weighted[75..].Select(v => v * EnergyWeight * units[j] / ThermalUnitW),
            .. directions.Select((_, k) => k == j ? damping : 0.0),
            .. active.Select(a => ActiveWeight * a.Row(d) * units[j] / a.Scale),
        ]).ToArray();
        double[] target =
        [
            .. residuals.Select(v => -v / residualUnit),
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
            double width = ranges[i][1] - ranges[i][0];
            double low = ranges[i][0] + (EnvelopeBuffer * width);
            double high = ranges[i][1] - (EnvelopeBuffer * width);
            double value = envelope[i] + step.envelope_change[i];
            if (value < low - (1e-3 * width) || value > high + (1e-3 * width))
            {
                result.Add(new Active($"envelope:{i}", d => d.envelope[row], (value < low ? low : high) - envelope[i], width));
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
                result.Add(new Active($"capacity:{i}", d => d.capacities[competitor] - d.capacities[expansion], (RetainedMargin - 1) * gap, gap));
            }
        }

        // One boundary line per node and round: a node may need a new line after the step has turned.
        foreach (BranchCut cut in map.Crossings(coordinates, step.coordinates))
        {
            int m = 2 * cut.node_index;
            result.Add(new Active(
                $"branch:{cut.node}:{cut.mass_normal:F6}", d => (cut.mass_normal * d.coordinates[m]) + (cut.energy_normal * d.coordinates[m + 1]), cut.bound, cut.bound));
        }

        return result;
    }

    private sealed record Active(string Name, Func<BoxedDirection, double> Row, double Target, double Scale);
}

/// <summary>Lower-case names are the serialized evidence schema.</summary>
internal sealed record SearchStep(
    double damping, string[] active_limits, double[] coefficients, double[] original_change, double[] weighted_change,
    double[] capacity_change, double[] envelope_change, double[] coordinates, double[] operating);
