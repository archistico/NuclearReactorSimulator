using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Regularized least-squares step over all directions at once. Residuals, operating envelope and thermal rates are fitted
/// together, so directions may cancel each other instead of being limited one by one.
/// </summary>
internal sealed class CoupledModel
{
    private const double EnergyWeight = 1e6;
    private const double ResidualUnit = 1e6;
    private const double ThermalUnitW = 100;
    private readonly BoxedDirection[] directions;
    private readonly double[] amplitude;
    private readonly double[] residuals;
    private readonly double[] weighted;
    private readonly double[] envelope;
    private readonly double[] factors;
    private readonly double[][] ranges;

    public CoupledModel(RecordAudit audit, JsonElement envelopePolicy, JsonElement center, BoxedDirection[] directions)
    {
        this.directions = directions.OrderBy(d => d.label, StringComparer.Ordinal).ToArray();
        amplitude = this.directions.Select(d => Math.Max(-d.lower, d.upper)).ToArray();
        residuals = center.Numbers("Residuals");
        weighted = audit.WeightedVector(center);
        envelope = RecordAudit.EnvelopeVector(center);
        ranges = Enumerable.Range(0, 12).Select(i => envelopePolicy.Numbers(RecordAudit.EnvelopeKeys[i % 4])).ToArray();
        JsonElement unit = new { Residuals = Enumerable.Repeat(1.0, 75).ToArray() }.ToElement();
        factors = audit.PhysicalResiduals(unit).ToElement().EnumerateArray()
            .Select(r => (r.Text("kind") == "energy" ? EnergyWeight : 1.0) / r.Number("physical")).ToArray();
    }

    /// <summary>Damping is expressed in multiples of each direction's measured amplitude.</summary>
    public CoupledStep Solve(string family, double damping)
    {
        double Half(int i) => 0.5 * (ranges[i % 12][1] - ranges[i % 12][0]);
        double[][] columns = directions.Select((d, j) => (double[])
        [
            .. d.weighted[..75].Select((v, i) => v * factors[i] * amplitude[j] / ResidualUnit),
            .. d.envelope.Select((v, i) => v * amplitude[j] / Half(i)),
            .. d.weighted[75..].Select(v => v * EnergyWeight * amplitude[j] / ThermalUnitW),
            .. directions.Select((_, k) => k == j ? damping : 0.0),
        ]).ToArray();
        double[] target =
        [
            .. residuals.Select(v => -v / ResidualUnit),
            .. envelope.Select((v, i) => ((0.5 * (ranges[i][0] + ranges[i][1])) - v) / Half(i)),
            .. weighted[75..].Select(v => -v * EnergyWeight / ThermalUnitW),
            .. directions.Select(_ => 0.0),
        ];
        double[] coefficients = LeastSquares(columns, target).Zip(amplitude, (x, a) => x * a).ToArray();
        double[] Compose(int length, Func<BoxedDirection, double[]> read) =>
            Enumerable.Range(0, length).Select(i => ExactSum(coefficients.Zip(directions, (c, d) => c * read(d)[i]))).ToArray();
        double[] change = Compose(81, d => d.weighted);
        double[] original = change[..75].Select((v, i) => v * factors[i]).ToArray();
        return new CoupledStep(
            family, damping, directions.Select(d => d.label).ToArray(), coefficients,
            coefficients.Zip(amplitude, (c, a) => Math.Abs(c) / a).Max(),
            MaximumAbsolute(residuals.Zip(original, (a, b) => a + b)), original, change,
            change[75..].Select(v => v * EnergyWeight).ToArray(), Compose(15, d => d.capacities), Compose(12, d => d.envelope),
            Compose(24, d => d.coordinates), Compose(6, d => d.operating));
    }

    /// <summary>Twice-reorthogonalized Gram-Schmidt QR; the damping rows keep every pivot away from zero.</summary>
    public static double[] LeastSquares(double[][] columns, double[] target)
    {
        int n = columns.Length;
        double[][] basis = new double[n][];
        double[,] upper = new double[n, n];
        double[] projection = new double[n];
        double[] rest = target;
        for (int j = 0; j < n; j++)
        {
            double[] vector = columns[j];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int q = 0; q < j; q++)
                {
                    double dot = ExactSum(basis[q].Zip(vector, (a, b) => a * b));
                    upper[q, j] += dot;
                    vector = vector.Zip(basis[q], (a, b) => a - (dot * b)).ToArray();
                }
            }

            double length = Norm(vector);
            Require(length > 0, "Dependent least-squares column");
            upper[j, j] = length;
            basis[j] = vector.Select(v => v / length).ToArray();
            for (int pass = 0; pass < 2; pass++)
            {
                double dot = ExactSum(basis[j].Zip(rest, (a, b) => a * b));
                projection[j] += dot;
                double[] direction = basis[j];
                rest = rest.Zip(direction, (a, b) => a - (dot * b)).ToArray();
            }
        }

        double[] solution = new double[n];
        for (int j = n - 1; j >= 0; j--)
        {
            solution[j] = (projection[j] - ExactSum(Enumerable.Range(j + 1, n - j - 1).Select(k => upper[j, k] * solution[k]))) / upper[j, j];
        }

        return solution;
    }
}

/// <summary>Lower-case names are the serialized evidence schema.</summary>
internal sealed record CoupledStep(
    string family, double damping, string[] labels, double[] coefficients, double largest_multiple_of_measured_amplitude, double predicted_maximum_original,
    double[] predicted_original_change, double[] predicted_weighted_change, double[] predicted_thermal_change_w,
    double[] predicted_capacity_change, double[] predicted_envelope_change, double[] coordinates, double[] operating);
