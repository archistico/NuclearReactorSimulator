using System.Globalization;
using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>One sampled direction with its measured derivatives per unit fraction.</summary>
internal sealed record Direction(
    string Label, double Amplitude, bool OneSided, double[] Coordinates, double[] Operating,
    double[] Weighted, double[] Capacities, double[]? Envelope);

/// <summary>Measured local linear model around center 19 and its constrained minimax step (formulation of trial 25).</summary>
internal sealed class LocalModel
{
    public const string Basis = "r3-repaired-local-basis20";
    public const string Refinement = "r3-repaired-local-refinement21";
    private const double EnergyWeight = 1e6;
    private readonly RecordAudit audit;
    private readonly double[] scales;
    private readonly double[] envelopeWidths;
    private readonly double[][] envelopeRanges;

    public LocalModel(Evidence evidence, RecordAudit audit, JsonElement plan, JsonElement envelopePolicy)
    {
        this.audit = audit;
        double Scale(JsonElement row, string name) => double.Parse(row.Text(name), CultureInfo.InvariantCulture);
        scales = [.. plan.Items("residual_scales").SelectMany(r => new[] { Scale(r, "mass_scale_kg_s"), Scale(r, "energy_scale_w") }), Scale(plan, "rotor_torque_scale_nm")];
        envelopeRanges = Enumerable.Range(0, 12).Select(i => envelopePolicy.Numbers(RecordAudit.EnvelopeKeys[i % 4])).ToArray();
        envelopeWidths = envelopeRanges.Select(r => r[1] - r[0]).ToArray();

        Dictionary<string, byte[]> basis = evidence.Frozen(Basis);
        Dictionary<string, byte[]> refinement = evidence.Frozen(Refinement);
        Dictionary<string, JsonElement> basisRecords = ParseLines(basis["03-measurements.jsonl"]).ById();
        Dictionary<string, JsonElement> refinementRecords = ParseLines(refinement["03-measurements.jsonl"]).ById();
        Center = basisRecords["center/repeat/1"];
        Historical = basisRecords["historical/repeat/1"];
        JsonElement analysis = Parse(refinement["04-analysis.json"]);
        Dictionary<string, JsonElement> basisSelected = Selected(Parse(basis["04-analysis.json"]));
        Dictionary<string, JsonElement> refinementSelected = Selected(analysis);
        List<Direction> directions = [];
        foreach (JsonProperty property in analysis.GetProperty("working_directions").EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            string label = property.Name;
            bool refined = refinementSelected.ContainsKey(label);
            directions.Add(new Direction(
                label,
                property.Value.Number("sampled_amplitude"),
                property.Value.Text("coefficient_sign") == "nonnegative",
                property.Value.Numbers("coordinates"),
                property.Value.Numbers("operating"),
                analysis.GetProperty("working_weighted_81_columns").Numbers(label),
                analysis.GetProperty("working_capacity_columns").Numbers(label),
                EnvelopeColumn(label, property.Value.Number("sampled_amplitude"), refined, refined ? refinementSelected[label] : basisSelected[label], refined ? refinementRecords : basisRecords)));
        }

        Directions = [.. directions];
        Require(Directions.Length == 30, "Remeasured basis incomplete");
    }

    public JsonElement Center { get; }

    public JsonElement Historical { get; }

    public Direction[] Directions { get; }

    /// <summary>Second-order one-sided column from responses at h and 2h, checked against the plain secant at 2h.</summary>
    public (Direction Direction, double[] Deviations) OneSided(string label, double[] coordinates, JsonElement atStep, JsonElement atDouble, double step)
    {
        double[] Column(Func<JsonElement, double[]> read) => Oriented(read(Center), read(atStep), read(atDouble), step);
        double[] Secant(Func<JsonElement, double[]> read) => Subtract(read(atDouble), read(Center)).Select(v => v / (2 * step)).ToArray();
        double[] weighted = Column(audit.WeightedVector);
        double[] envelope = Column(RecordAudit.EnvelopeVector);
        double[] deviations =
        [
            Deviation(weighted, Secant(audit.WeightedVector)),
            Deviation(Normalize(envelope), Normalize(Secant(RecordAudit.EnvelopeVector)), 1),
        ];
        Require(deviations.All(d => d <= 0.1), "Nonlinear direction: " + label);
        return (new Direction(label, 2 * step, true, coordinates, new double[6], weighted, Column(RecordAudit.ReconstructCapacities), envelope), deviations);
    }

    /// <summary>Solves the trial 25 formulation. Directions named in <paramref name="pinned"/> keep a unit normalized coefficient.</summary>
    public ProposalModel Solve(Direction[] directions, string[] pinned)
    {
        Direction[] ordered = directions.OrderBy(d => d.Label, StringComparer.Ordinal).ToArray();
        double[] residuals = Center.Numbers("Residuals");
        double[] weighted = audit.WeightedVector(Center);
        double[] capacities = RecordAudit.ReconstructCapacities(Center);
        double[] envelope = RecordAudit.EnvelopeVector(Center);
        double[] factors = Enumerable.Range(0, 75).Select(i => (i % 25 < 24 && i % 25 % 2 == 1 ? EnergyWeight : 1.0) / scales[i % 25]).ToArray();
        double[][] weightedMatrix = Matrix(81, ordered, d => d.Weighted);
        double[][] original = weightedMatrix[..75].Select((row, i) => row.Select(v => v * factors[i]).ToArray()).ToArray();
        double[] thermal = weighted[75..].Select(v => v * EnergyWeight).ToArray();
        double[][] thermalMatrix = weightedMatrix[75..].Select(row => row.Select(v => v * EnergyWeight).ToArray()).ToArray();
        double[] thermalLimits = thermal.Select(v => Math.Max(Math.Abs(v) - 10, 1)).ToArray();
        double[][] capacityMatrix = Matrix(15, ordered, d => d.Capacities);
        double[][] envelopeMatrix = Matrix(12, ordered, d => d.Envelope ?? new double[12]);

        List<(double[] Row, double Bound)> auxiliary = [];
        for (int i = 0; i < 6; i++)
        {
            auxiliary.Add((thermalMatrix[i], thermalLimits[i] - thermal[i]));
            auxiliary.Add((Negate(thermalMatrix[i]), thermalLimits[i] + thermal[i]));
        }

        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 5; j++)
            {
                if (j != RecordAudit.Expansion)
                {
                    int a = (5 * i) + RecordAudit.Expansion;
                    int b = (5 * i) + j;
                    double gap = capacities[b] - capacities[a];
                    Require(gap > 0, "Center lacks strict expansion margin");
                    auxiliary.Add((Subtract(capacityMatrix[a], capacityMatrix[b]), 0.5 * gap));
                }
            }
        }

        double[][] envelopeBounds = envelopeRanges.Select(r => new[] { r[0] + (0.1 * (r[1] - r[0])), r[1] - (0.1 * (r[1] - r[0])) }).ToArray();
        for (int i = 0; i < 12; i++)
        {
            auxiliary.Add((envelopeMatrix[i], envelopeBounds[i][1] - envelope[i]));
            auxiliary.Add((Negate(envelopeMatrix[i]), envelope[i] - envelopeBounds[i][0]));
        }

        double[] lower = ordered.Select(d => d.Envelope is null || d.OneSided ? 0.0 : -1.0).ToArray();
        double[] upper = ordered.Select(d => d.Envelope is null ? 0.0 : 1.0).ToArray();
        foreach (string name in pinned)
        {
            int j = Array.FindIndex(ordered, d => d.Label == name);
            Require(j >= 0 && ordered[j].Envelope is not null && ordered[j].Amplitude == 1e-6, "Declared suction reserve unavailable");
            lower[j] = upper[j] = 1;
        }

        (double[] step, LinearProgram.StepCertificate certificate) = LinearProgram.ConstrainedMinimax(original, residuals, lower, upper, [.. auxiliary]);
        double[] coefficients = step.Zip(ordered, (v, d) => v * d.Amplitude).ToArray();
        double[] Multiply(double[][] matrix) => matrix.Select(row => ExactSum(row.Zip(step, (v, c) => v * c))).ToArray();
        double[] Compose(int length, Func<Direction, double[]> read) =>
            Enumerable.Range(0, length).Select(i => ExactSum(coefficients.Zip(ordered, (v, d) => v * read(d)[i]))).ToArray();
        double[] fluid = Compose(24, d => d.Coordinates);
        double[] operating = Compose(6, d => d.Operating);
        Require(fluid.Concat(operating).All(v => Math.Abs(v) <= 0.0002 + 1e-15), "Aggregate outside diagnostic domain");
        double[] change = Multiply(original);
        Require(MaximumAbsolute(residuals.Zip(change, (a, b) => a + b)) < MaximumAbsolute(residuals), "No predicted original-criterion reduction");
        return new ProposalModel(
            ordered.Select(d => d.Label).ToArray(), step, coefficients, certificate, residuals, weighted, thermal,
            thermal.Select(v => Math.Max(Math.Abs(v), 1)).ToArray(), thermalLimits, capacities, envelope, envelopeBounds,
            change, Multiply(weightedMatrix), Multiply(thermalMatrix), Multiply(capacityMatrix), Multiply(envelopeMatrix), fluid, operating,
            auxiliary.Select(x => x.Bound - ExactSum(x.Row.Zip(step, (v, c) => v * c))).ToArray());
    }

    /// <summary>Python's %g formatting, used by the frozen record identifiers.</summary>
    public static string Label(double value) => value.ToString("G6", CultureInfo.InvariantCulture).ToLowerInvariant();

    private static Dictionary<string, JsonElement> Selected(JsonElement analysis) => analysis.Items("directions")
        .Where(d => !d.IsNull("selected"))
        .ToDictionary(d => d.Text("direction"), d => d.GetProperty("selected"));

    private double[]? EnvelopeColumn(string label, double high, bool refined, JsonElement selected, Dictionary<string, JsonElement> records)
    {
        double low = refined ? selected.Number("reference_amplitude") : 0.5 * high;
        bool central = !selected.TryGetProperty("stencil", out JsonElement stencil) || stencil.GetString() == "central";
        int orientation = selected.TryGetProperty("orientation", out JsonElement sign) ? sign.GetInt32() : 1;
        double[] Read(string tag, double h) => RecordAudit.EnvelopeVector(records[$"{label}/{tag}/{Label(h)}/repeat/1"]);
        double[] Derivative(double h)
        {
            if (central)
            {
                return Read("plus", h).Zip(Read("minus", h), (a, b) => (a - b) / (2 * h)).ToArray();
            }

            string tag = orientation == 1 ? "plus" : "minus";
            return Oriented(RecordAudit.EnvelopeVector(Center), Read(tag, h), Read(tag, 2 * h), h);
        }

        double[] reference = Derivative(low);
        double[] derivative = Derivative(high);
        return Deviation(Normalize(derivative), Normalize(reference), 1) <= 0.1 ? derivative : null;
    }

    private double[] Normalize(double[] envelope) => envelope.Zip(envelopeWidths, (v, w) => v / w).ToArray();

    private static double[] Oriented(double[] origin, double[] first, double[] second, double h) =>
        origin.Select((b, i) => ((4 * (first[i] - b)) - (second[i] - b)) / (2 * h)).ToArray();

    private static double[][] Matrix(int rows, Direction[] directions, Func<Direction, double[]> read) =>
        Enumerable.Range(0, rows).Select(i => directions.Select(d => read(d)[i] * d.Amplitude).ToArray()).ToArray();

    private static double[] Negate(double[] row) => row.Select(v => -v).ToArray();
}

/// <summary>Composed step and its predictions. Lower-case names are the serialized evidence schema.</summary>
internal sealed record ProposalModel(
    string[] labels, double[] normalized_coefficients, double[] coefficients, LinearProgram.StepCertificate certificate,
    double[] baseline_original_75, double[] baseline_weighted_81, double[] baseline_thermal_w, double[] thermal_limits_w,
    double[] predicted_thermal_limits_w, double[] baseline_capacities, double[] baseline_envelope, double[][] predicted_envelope_bounds,
    double[] predicted_original_change, double[] predicted_weighted_change, double[] predicted_thermal_change_w,
    double[] predicted_capacity_change, double[] predicted_envelope_change, double[] coordinates, double[] operating,
    double[] auxiliary_slacks);
