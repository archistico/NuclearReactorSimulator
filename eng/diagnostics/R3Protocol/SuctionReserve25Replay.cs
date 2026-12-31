using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Offline replay of trial 25 from its frozen measurements. The step chosen by the linear programs and the
/// predicted changes are frozen inputs: they are not re-optimized here.
/// </summary>
internal static class SuctionReserve25Replay
{
    public const string Protocol = "r3-repaired-suction-reserve25";
    private const string Parent = "r3-repaired-local-basis20";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";

    public static JsonElement Analyze(Evidence evidence, JsonElement contract, Dictionary<string, byte[]> frozen)
    {
        JsonElement policy = contract.GetProperty("policy");
        JsonElement[] predictions = Parse(frozen["01-predictions.json"]).EnumerateArray().ToArray();
        JsonElement model = predictions[0];
        JsonElement[] steps = predictions[1].EnumerateArray().ToArray();
        JsonElement[] requests = Parse(frozen["01-requests.json"]).EnumerateArray().ToArray();
        JsonElement[] records = ParseLines(frozen["03-measurements.jsonl"]);
        Dictionary<string, JsonElement> parents = ParseLines(evidence.Frozen(Parent)["03-measurements.jsonl"]).ById();
        RecordAudit audit = new(evidence.Load(Plan));
        Require(records.Length == 8, "Batch response count drift");
        Require(steps.Select(s => s.Number("step_fraction")).SequenceEqual(policy.Numbers("step_fractions")), "Step fraction drift");

        Dictionary<string, JsonElement> points = audit.AuditPairs(records, requests, out double energyError);
        JsonElement center = points["center"];
        foreach (string name in (string[])["historical", "center"])
        {
            string? drift = JsonExtensions.Difference(points[name], parents[name + "/repeat/1"], name, "Id");
            Require(drift is null, "Parent full-record drift: " + drift);
        }

        // Baselines and requests are recomputed from the center instead of being trusted from the model.
        double[] baseline = center.Numbers("Residuals");
        double[] weighted = audit.WeightedVector(center);
        double[] capacities = RecordAudit.ReconstructCapacities(center);
        double[] envelope = RecordAudit.EnvelopeVector(center);
        double[] thermalLimits = weighted[75..].Select(v => Math.Max(Math.Abs(v * 1e6), 1.0)).ToArray();
        Require(baseline.SequenceEqual(model.Numbers("baseline_original_75")), "Original baseline drift");
        Require(weighted.SequenceEqual(model.Numbers("baseline_weighted_81")), "Weighted baseline drift");
        Require(capacities.SequenceEqual(model.Numbers("baseline_capacities")), "Capacity baseline drift");
        Require(envelope.SequenceEqual(model.Numbers("baseline_envelope")), "Envelope baseline drift");
        Require(thermalLimits.SequenceEqual(model.Numbers("thermal_limits_w")), "Thermal limit drift");
        VerifyRequests(requests, points, model, steps);
        VerifyPredictionScaling(model, steps);

        ProposalJudge judge = new(audit, policy, center);
        double baselineMaximum = MaximumAbsolute(baseline);
        JsonObject[] proposals = steps.Select(step =>
            judge.Judge(step, points["proposal/" + Text(step.Number("step_fraction"))])).ToArray();
        return new
        {
            recipes = records.Length,
            exact_repeats = true,
            parent_full_records_identical = true,
            baseline_maximum_original = baselineMaximum,
            proposals,
            both_predictions_conforming = proposals.All(p => (bool)p["prediction_conforming"]!),
            both_proposals_eligible_for_later_review = proposals.All(p => (bool)p["eligible_for_later_review"]!),
            maximum_global_energy_ledger_error_w = energyError,
            integrated_root_observed = points.Values.Any(r => RecordAudit.HasResiduals(r) && MaximumAbsolute(r.Numbers("Residuals")) <= 1),
        }.ToElement();
    }

    /// <summary>Rebuilds the trial 25 step from observations 20-21 and compares it with the frozen model.</summary>
    public static ProposalModel Reoptimize(Evidence evidence, JsonElement contract, JsonElement frozenModel)
    {
        JsonElement plan = evidence.Load(Plan);
        LocalModel local = new(evidence, new RecordAudit(plan), plan, contract.GetProperty("policy").GetProperty("operational_envelope"));
        ProposalModel model = local.Solve(local.Directions, ["suction:energy", "suction:mass"]);
        foreach (JsonProperty property in model.ToElement().EnumerateObject())
        {
            string? drift = JsonExtensions.Difference(property.Value, frozenModel.GetProperty(property.Name), property.Name);
            Require(drift is null, "Reoptimized model drift: " + drift);
        }

        return model;
    }

    /// <summary>Every recomputed field must equal the frozen Python analysis exactly.</summary>
    public static void Compare(JsonElement recomputed, JsonElement frozenAnalysis)
    {
        foreach (JsonProperty property in recomputed.EnumerateObject())
        {
            string? drift = JsonExtensions.Difference(property.Value, frozenAnalysis.GetProperty(property.Name), property.Name);
            Require(drift is null, "Frozen analysis drift: " + drift);
        }
    }

    private static void VerifyRequests(JsonElement[] requests, Dictionary<string, JsonElement> points, JsonElement model, JsonElement[] steps)
    {
        JsonElement center = points["center"];
        foreach (JsonElement step in steps)
        {
            double fraction = step.Number("step_fraction");
            foreach ((string field, string direction) in new[] { ("Coordinates", "coordinates"), ("OperatingPointFractions", "operating") })
            {
                double[] expected = center.Numbers(field).Zip(model.Numbers(direction), (a, v) => a + (fraction * v)).ToArray();
                JsonElement[] matching = requests.Where(r => r.Text("Id").StartsWith($"proposal/{Text(fraction)}/", StringComparison.Ordinal)).ToArray();
                Require(matching.Length == 2 && matching.All(r => r.Numbers(field).SequenceEqual(expected)), "Frozen request drift");
            }
        }
    }

    private static void VerifyPredictionScaling(JsonElement model, JsonElement[] steps)
    {
        foreach (JsonElement step in steps)
        {
            foreach (string name in (string[])["original_change", "weighted_change", "thermal_change_w", "capacity_change", "envelope_change"])
            {
                IEnumerable<double> expected = model.Numbers("predicted_" + name).Select(v => step.Number("step_fraction") * v);
                Require(step.Numbers(name).SequenceEqual(expected), "Prediction scaling drift: " + name);
            }
        }
    }

    private static string Text(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
