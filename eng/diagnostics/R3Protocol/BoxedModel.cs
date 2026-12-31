using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>A measured direction with separate admitted amplitudes for negative and positive steps.</summary>
internal sealed record BoxedDirection(
    string label, double lower, double upper, double[] coordinates, double[] operating,
    double[] weighted, double[] capacities, double[] envelope);

/// <summary>Constrained minimax step around an arbitrary measured center. Same objective and constraints as trial 25.</summary>
internal sealed class BoxedModel
{
    private const double EnergyWeight = 1e6;
    private readonly RecordAudit audit;
    private readonly JsonElement center;
    private readonly double[] factors;
    private readonly double[][] envelopeRanges;

    public BoxedModel(RecordAudit audit, JsonElement envelopePolicy, JsonElement center)
    {
        this.audit = audit;
        this.center = center;
        JsonElement[] physical = audit.PhysicalResiduals(center).ToElement().EnumerateArray().ToArray();
        Require(physical.Length == 75, "Residual layout drift");

        // Weight/scale per row, recovered from the audited layout so that scales have a single owner.
        JsonElement unit = new { Residuals = Enumerable.Repeat(1.0, 75).ToArray() }.ToElement();
        factors = audit.PhysicalResiduals(unit).ToElement().EnumerateArray()
            .Select(r => (r.Text("kind") == "energy" ? EnergyWeight : 1.0) / r.Number("physical")).ToArray();
        envelopeRanges = Enumerable.Range(0, 12).Select(i => envelopePolicy.Numbers(RecordAudit.EnvelopeKeys[i % 4])).ToArray();
    }

    /// <summary>Largest box multiplier 1 is a measured trust region; anything larger is extrapolation.</summary>
    public BoxedStep Solve(BoxedDirection[] directions, double multiplier = 1, bool operatingConstraints = true)
    {
        BoxedDirection[] ordered = directions.Where(d => d.upper > d.lower).OrderBy(d => d.label, StringComparer.Ordinal).ToArray();
        double[] amplitude = ordered.Select(d => multiplier * Math.Max(-d.lower, d.upper)).ToArray();
        double[][] Matrix(int rows, Func<BoxedDirection, double[]> read) =>
            Enumerable.Range(0, rows).Select(i => ordered.Select((d, j) => read(d)[i] * amplitude[j]).ToArray()).ToArray();

        double[] residuals = center.Numbers("Residuals");
        double[] weighted = audit.WeightedVector(center);
        double[] capacities = RecordAudit.ReconstructCapacities(center);
        double[] envelope = RecordAudit.EnvelopeVector(center);
        double[][] weightedMatrix = Matrix(81, d => d.weighted);
        double[][] original = weightedMatrix[..75].Select((row, i) => row.Select(v => v * factors[i]).ToArray()).ToArray();
        double[][] capacityMatrix = Matrix(15, d => d.capacities);
        double[][] envelopeMatrix = Matrix(12, d => d.envelope);
        List<(double[] Row, double Bound)> auxiliary = [];
        void Between(double[] row, double value, double low, double high)
        {
            auxiliary.Add((row, high - value));
            auxiliary.Add((row.Select(v => -v).ToArray(), value - low));
        }

        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 5; j++)
            {
                if (j != RecordAudit.Expansion)
                {
                    int a = (5 * i) + RecordAudit.Expansion;
                    int b = (5 * i) + j;
                    Require(capacities[b] > capacities[a], "Center lacks strict expansion margin");
                    auxiliary.Add((Subtract(capacityMatrix[a], capacityMatrix[b]), 0.5 * (capacities[b] - capacities[a])));
                }
            }
        }

        if (operatingConstraints)
        {
            for (int i = 0; i < 6; i++)
            {
                double rate = weighted[75 + i] * EnergyWeight;
                double limit = Math.Max(Math.Abs(rate) - 10, 1);
                Between(weightedMatrix[75 + i].Select(v => v * EnergyWeight).ToArray(), rate, -limit, limit);
            }

            for (int i = 0; i < 12; i++)
            {
                double margin = 0.1 * (envelopeRanges[i][1] - envelopeRanges[i][0]);
                Between(envelopeMatrix[i], envelope[i], envelopeRanges[i][0] + margin, envelopeRanges[i][1] - margin);
            }
        }

        double[] lower = ordered.Select((d, j) => multiplier * d.lower / amplitude[j]).ToArray();
        double[] upper = ordered.Select((d, j) => multiplier * d.upper / amplitude[j]).ToArray();
        (double[] step, LinearProgram.StepCertificate certificate) = LinearProgram.ConstrainedMinimax(original, residuals, lower, upper, [.. auxiliary]);
        double[] coefficients = step.Zip(amplitude, (v, a) => v * a).ToArray();
        double[] Multiply(double[][] matrix) => matrix.Select(row => ExactSum(row.Zip(step, (v, c) => v * c))).ToArray();
        double[] Compose(int length, Func<BoxedDirection, double[]> read) =>
            Enumerable.Range(0, length).Select(i => ExactSum(coefficients.Zip(ordered, (v, d) => v * read(d)[i]))).ToArray();
        double[] change = Multiply(original);
        return new BoxedStep(
            ordered.Select(d => d.label).ToArray(), coefficients,
            ordered.Where((_, j) => step[j] <= lower[j] + 1e-9 || step[j] >= upper[j] - 1e-9).Select(d => d.label).ToArray(),
            certificate, MaximumAbsolute(residuals), MaximumAbsolute(residuals.Zip(change, (a, b) => a + b)), change,
            Multiply(weightedMatrix), Multiply(weightedMatrix[75..]).Select(v => v * EnergyWeight).ToArray(),
            Multiply(capacityMatrix), Multiply(envelopeMatrix), Compose(24, d => d.coordinates), Compose(6, d => d.operating));
    }
}

/// <summary>Lower-case names are the serialized evidence schema.</summary>
internal sealed record BoxedStep(
    string[] labels, double[] coefficients, string[] at_amplitude_limit, LinearProgram.StepCertificate certificate,
    double baseline_maximum_original, double predicted_maximum_original, double[] predicted_original_change,
    double[] predicted_weighted_change, double[] predicted_thermal_change_w, double[] predicted_capacity_change,
    double[] predicted_envelope_change, double[] coordinates, double[] operating);
