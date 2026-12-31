using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Second-order correction: a small extra step, in the same measured basis, that cancels the thermal rates observed at a
/// candidate while holding its residuals and its operating envelope.
/// </summary>
internal sealed class ThermalCorrection
{
    public const double ThermalUnitW = 0.1;
    public const double EnvelopeUnit = 0.02;
    public const double Damping = 0.3;
    private const double EnergyWeight = 1e6;
    private readonly BoxedDirection[] directions;
    private readonly double[][] rows;
    private readonly double[] factors;

    public ThermalCorrection(RecordAudit audit, JsonElement envelopePolicy, JsonElement center, BoxedDirection[] directions)
    {
        this.directions = directions;
        JsonElement unit = new { Residuals = Enumerable.Repeat(1.0, 75).ToArray() }.ToElement();
        factors = audit.PhysicalResiduals(unit).ToElement().EnumerateArray()
            .Select(r => (r.Text("kind") == "energy" ? EnergyWeight : 1.0) / r.Number("physical")).ToArray();
        double residualUnit = MaximumAbsolute(center.Numbers("Residuals")) / 5;
        double[] widths = Enumerable.Range(0, 12).Select(i => envelopePolicy.Numbers(RecordAudit.EnvelopeKeys[i % 4])).Select(r => r[1] - r[0]).ToArray();
        rows = directions.Select((d, j) => (double[])
        [
            .. d.weighted[..75].Select((v, i) => v * factors[i] * d.upper / residualUnit),
            .. d.weighted[75..].Select(v => v * EnergyWeight * d.upper / ThermalUnitW),
            .. d.envelope.Select((v, i) => v * d.upper / (EnvelopeUnit * widths[i])),
            .. directions.Select((_, k) => k == j ? Damping : 0.0),
        ]).ToArray();
    }

    /// <summary>Extra change that brings the six observed rates, given in watts, to zero in the linear model.</summary>
    public CorrectionStep Solve(double[] observedRatesW)
    {
        double[] target = [.. new double[75], .. observedRatesW.Select(v => -v / ThermalUnitW), .. new double[12 + directions.Length]];
        double[] coefficients = CoupledModel.LeastSquares(rows, target).Zip(directions, (x, d) => x * d.upper).ToArray();
        double[] Compose(int length, Func<BoxedDirection, double[]> read) =>
            Enumerable.Range(0, length).Select(i => ExactSum(coefficients.Zip(directions, (c, d) => c * read(d)[i]))).ToArray();
        double[] change = Compose(81, d => d.weighted);
        return new CorrectionStep(
            change[..75].Select((v, i) => v * factors[i]).ToArray(), change, Compose(15, d => d.capacities), Compose(12, d => d.envelope),
            Compose(24, d => d.coordinates), Compose(6, d => d.operating));
    }
}

internal sealed record CorrectionStep(
    double[] original_change, double[] weighted_change, double[] capacity_change, double[] envelope_change, double[] coordinates, double[] operating);
