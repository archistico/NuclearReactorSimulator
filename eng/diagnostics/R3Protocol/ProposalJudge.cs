using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>Judges a measured proposal against its frozen prediction with the thresholds of the contract (trial 25 rules).</summary>
internal sealed class ProposalJudge
{
    private readonly RecordAudit audit;
    private readonly JsonElement policy;
    private readonly JsonElement center;
    private readonly double[] baseline;
    private readonly double[] weighted;
    private readonly double[] capacities;
    private readonly double[] envelope;
    private readonly double[] thermalLimits;
    private readonly double[] widths;

    public ProposalJudge(RecordAudit audit, JsonElement policy, JsonElement center)
    {
        this.audit = audit;
        this.policy = policy;
        this.center = center;
        baseline = center.Numbers("Residuals");
        weighted = audit.WeightedVector(center);
        capacities = RecordAudit.ReconstructCapacities(center);
        envelope = RecordAudit.EnvelopeVector(center);
        thermalLimits = weighted[75..].Select(v => Math.Max(Math.Abs(v * 1e6), 1.0)).ToArray();
        widths = Enumerable.Range(0, 12).Select(i =>
        {
            double[] range = policy.GetProperty("operational_envelope").Numbers(RecordAudit.EnvelopeKeys[i % 4]);
            return range[1] - range[0];
        }).ToArray();
    }

    public static string Fraction(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    public JsonObject Judge(JsonElement step, JsonElement record)
    {
        JsonElement guards = RecordAudit.Guards(record, center);
        Dictionary<string, object> result = new()
        {
            ["step_fraction"] = step.Number("step_fraction"),
            ["guards"] = guards,
            ["prediction_conforming"] = false,
            ["reduces_original_maximum"] = false,
            ["eligible_for_later_review"] = false,
        };
        if (RecordAudit.HasResiduals(record))
        {
            double[] residuals = record.Numbers("Residuals");
            double[] observedWeighted = audit.WeightedVector(record);
            double[] thermal = observedWeighted[75..].Select(v => v * 1e6).ToArray();
            double[] change = Subtract(residuals, baseline);
            double[] predicted = step.Numbers("original_change");
            double[] observedEnvelope = RecordAudit.EnvelopeVector(record);
            double[] envelopeChange = step.Numbers("envelope_change");
            double originalError = Deviation(change, predicted);
            double weightedError = Deviation(Subtract(observedWeighted, weighted), step.Numbers("weighted_change"));
            double envelopeError = Enumerable.Range(0, 12).Max(i => Math.Abs(observedEnvelope[i] - envelope[i] - envelopeChange[i]) / widths[i]);
            double maximum = MaximumAbsolute(residuals);
            bool reduces = maximum < MaximumAbsolute(baseline);
            bool thermalConforming = thermal.Zip(thermalLimits).All(p => Math.Abs(p.First) <= p.Second + policy.Number("thermal_measurement_allowance_w"));
            result["relative_prediction_error_original_75"] = originalError;
            result["relative_prediction_error_weighted_81"] = weightedError;
            result["envelope_prediction_error_in_range_units"] = envelopeError;
            result["observed_envelope"] = observedEnvelope;
            result["observed_maximum_original"] = maximum;
            result["predicted_maximum_original"] = MaximumAbsolute(baseline.Zip(predicted, (a, b) => a + b));
            result["observed_original_change"] = change;
            result["observed_thermal_w"] = thermal;
            result["thermal_constraints_conforming"] = thermalConforming;
            result["reduces_original_maximum"] = reduces;
            result["physical_residuals"] = audit.PhysicalResiduals(record);
            result["cycle_powers"] = record.Items("Observations").Select(o => o.GetProperty("CyclePower")).ToArray();

            // A reconstruction failure rejects the proposal, as in the original protocol, and stays visible.
            try
            {
                double[] observed = RecordAudit.ReconstructCapacities(record);
                double capacityError = Deviation(Subtract(observed, capacities), step.Numbers("capacity_change"), policy.Number("capacity_prediction_norm_floor_kg_s"));
                int[] winners = Enumerable.Range(0, 3).Select(i => Enumerable.Range(0, 5).MinBy(j => observed[(5 * i) + j])).ToArray();
                double retained = (from i in Enumerable.Range(0, 3)
                                   from j in Enumerable.Range(0, 5)
                                   where j != RecordAudit.Expansion
                                   select Gap(observed, i, j) / Gap(capacities, i, j)).Min();
                double tolerance = policy.Number("relative_prediction_tolerance");
                bool conforming = guards.Flag("available") && originalError <= tolerance && weightedError <= tolerance
                    && capacityError <= policy.Number("capacity_relative_tolerance")
                    && envelopeError <= policy.Number("envelope_prediction_absolute_tolerance_in_range_units")
                    && winners.All(w => w == RecordAudit.Expansion) && retained >= policy.Number("measured_minimum_margin_fraction");
                result["relative_capacity_prediction_error"] = capacityError;
                result["observed_winners"] = winners.Select(w => RecordAudit.Capacities[w]).ToArray();
                result["minimum_retained_capacity_margin_fraction"] = retained;
                result["prediction_conforming"] = conforming;
                result["eligible_for_later_review"] = conforming && thermalConforming && reduces;
            }
            catch (InvalidDataException failure)
            {
                result["capacity_failure"] = failure.Message;
            }
        }

        return JsonSerializer.SerializeToNode(result)!.AsObject();
    }

    private static double Gap(double[] capacities, int checkpoint, int competitor) =>
        capacities[(5 * checkpoint) + competitor] - capacities[(5 * checkpoint) + RecordAudit.Expansion];
}
