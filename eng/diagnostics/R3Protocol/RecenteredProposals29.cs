using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>Trial 29: the trial 28 basis with joint resolver-branch cuts. The step frozen by trial 28 leaves the steam branch offline.</summary>
internal sealed class RecenteredProposals29 : IMeasuredTrial
{
    private const string Basis = "r3-repaired-recentered-basis28";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string Volumes = "eng/m10-final-vr2-r3-reference-consistent-seed-integration-implementation1-contract.json";
    private static readonly double[] Fractions = [0.25, 0.5, 1.0];
    private static readonly string[] Names = ["historical", "center"];
    private readonly RecordAudit audit;
    private readonly JsonElement[] parents;
    private readonly JsonElement rejected;
    private readonly JsonElement step;
    private readonly List<BranchCut> cuts;
    private readonly BranchMap map;
    private readonly JsonElement policy;

    public RecenteredProposals29(Evidence evidence)
    {
        audit = new RecordAudit(evidence.Load(Plan));
        Dictionary<string, byte[]> basis = evidence.Frozen(Basis);
        Dictionary<string, JsonElement> records = ParseLines(basis["03-measurements.jsonl"]).ById();
        parents = Names.Select(n => records[n + "/repeat/1"]).ToArray();
        JsonElement analysis = Parse(basis["04-analysis.json"]);
        rejected = analysis.GetProperty("next_step");
        map = new BranchMap(parents[0], evidence.Load(Volumes).GetProperty("candidate_node_volumes_cubic_metres"));
        Policy = new
        {
            maximum_recipes = 10,
            maximum_batches = 1,
            maximum_batch_recipes = 10,
            maximum_runtime_steps = 32,
            repeats = 2,
            step_fractions = Fractions,
            step_source = Basis + " working_directions, amplitudes, objective and constraints unchanged; joint branch cuts added",
            domain_cuts = "every composed fluid coordinate within 0.000999 of the center",
            branch_cuts = "local boundary line of each crossed node from two rays at +/-0.01 rad; 90% of the distance admitted; repeated until no node crosses",
            domain_center_coordinates = Center.Numbers("Coordinates"),
            domain_center_operating = Center.Numbers("OperatingPointFractions"),
            domain_radius = 0.001,
            operational_envelope = new Dictionary<string, double[]>
            {
                ["ElectricalMwe"] = [4.99, 5.01],
                ["PumpKgS"] = [99.9, 100.1],
                ["DrumLevel"] = [0.49, 0.51],
                ["Governor"] = [29.27, 29.30],
            },
            branch_constraint = "all twelve raw nodes on the same resolver path as the center, evaluated offline before measurement",
            raw_pressure_identity = "exact binary64 equality between offline resolver and measured raw state for all twelve nodes",
            thermal_measurement_allowance_w = 1.0,
            relative_prediction_tolerance = 0.1,
            capacity_relative_tolerance = 0.1,
            capacity_prediction_norm_floor_kg_s = 1e-9,
            envelope_prediction_absolute_tolerance_in_range_units = 0.01,
            measured_minimum_margin_fraction = 0.5,
            original_maximum_must_decrease = true,
            energy_ledger_tolerance_w = 0.01,
            mass_ledger_tolerance_kg_s = 1e-6,
            torque_ledger_tolerance_nm = 1e-6,
            searches = 0,
            production_changes = 0,
            root_criterion_unchanged = true,
            seed_installation = false,
            r3_passed = false,
            m10_closed = false,
        };
        policy = Policy.ToElement();
        BoxedDirection[] directions = analysis.Items("working_directions").Select(d => new BoxedDirection(
            d.Text("label"), d.Number("lower"), d.Number("upper"), d.Numbers("coordinates"), d.Numbers("operating"),
            d.Numbers("weighted"), d.Numbers("capacities"), d.Numbers("envelope"))).ToArray();
        BranchModel model = new(audit, policy.GetProperty("operational_envelope"), Center);
        (BoxedStep solved, cuts) = map.Solve(model, directions, Center.Numbers("Coordinates"), 0.000999);
        step = solved.ToElement();
    }

    public string Protocol => "r3-repaired-recentered-step29";

    public string MeasurementConsole => "R3RecenteredObservation";

    public object Policy { get; }

    public string[] ConsoleFiles =>
        ["BoxedModel", "BranchMap", "BranchModel", "Evidence", "JsonExtensions", "LinearProgram", "LocalModel", "Numerics", "ProposalJudge", "RecenteredProposals29", "RecordAudit", "ResolverProbe"];

    public string[] ParentProtocols => ["r3-repaired-suction-branch27", Basis];

    public string[] InputFiles => [Plan, Volumes];

    private JsonElement Center => parents[1];

    public object[] Requests() =>
        Names.Zip(parents).Select(p => (Id: p.First, X: p.Second.Numbers("Coordinates"), Q: p.Second.Numbers("OperatingPointFractions")))
            .Concat(Fractions.Select(f => (Id: "proposal/" + ProposalJudge.Fraction(f), X: Shift("Coordinates", "coordinates", f), Q: Shift("OperatingPointFractions", "operating", f))))
            .SelectMany(p => Enumerable.Range(1, 2).Select(repeat => (object)new { Id = $"{p.Id}/repeat/{repeat}", Coordinates = p.X, OperatingPointFractions = p.Q }))
            .ToArray();

    public object Predictions()
    {
        double[] Scale(double f, string name) => step.Numbers(name).Select(v => f * v).ToArray();
        return new
        {
            rejected_trial_28_step = new
            {
                predicted_maximum_original = rejected.Number("predicted_maximum_original"),
                crossings = map.Crossings(Center.Numbers("Coordinates"), rejected.Numbers("coordinates")),
            },
            branch_cuts = cuts.Where(c => c.crossed_path != BranchMap.DomainCut).ToArray(),
            step,
            steps = Fractions.Select(f => new
            {
                step_fraction = f,
                predicted_maximum_original = MaximumAbsolute(Center.Numbers("Residuals").Zip(Scale(f, "predicted_original_change"), (a, b) => a + b)),
                original_change = Scale(f, "predicted_original_change"),
                weighted_change = Scale(f, "predicted_weighted_change"),
                thermal_change_w = Scale(f, "predicted_thermal_change_w"),
                capacity_change = Scale(f, "predicted_capacity_change"),
                envelope_change = Scale(f, "predicted_envelope_change"),
                raw_nodes = map.Resolve(Shift("Coordinates", "coordinates", f)),
            }).ToArray(),
        };
    }

    public JsonElement Analyze(JsonElement[] records)
    {
        Dictionary<string, JsonElement> points = audit.AuditPairs(records, Requests().ToElement().EnumerateArray().ToArray(), out double energyError);
        foreach ((string name, JsonElement parent) in Names.Zip(parents))
        {
            string? drift = JsonExtensions.Difference(points[name], parent, name, "Id");
            Require(drift is null, "Parent full-record drift: " + drift);
        }

        ProposalJudge judge = new(audit, policy, points["center"]);
        List<JsonObject> proposals = [];
        foreach (JsonElement prediction in Predictions().ToElement().Items("steps"))
        {
            JsonElement record = points["proposal/" + ProposalJudge.Fraction(prediction.Number("step_fraction"))];
            JsonObject result = judge.Judge(prediction, record);
            bool exact = record.TryGetProperty("Raw", out _) && record.Items("Raw").Zip(prediction.Items("raw_nodes"))
                .All(p => p.First.Text("Id") == p.Second.Text("id") && p.First.Number("Pressure") == p.Second.Number("pressure_pa"));
            result["raw_pressures_exact"] = exact;
            foreach (string flag in (string[])["prediction_conforming", "eligible_for_later_review"])
            {
                result[flag] = exact && result[flag] is JsonNode value && value.GetValue<bool>();
            }

            proposals.Add(result);
        }

        return new
        {
            status = "PASS-REPAIRED-RECENTERED-STEP-29-EVIDENCE",
            recipes = records.Length,
            maximum_runtime_steps = 32,
            exact_repeats = true,
            parent_full_records_identical = true,
            maximum_global_energy_ledger_error_w = energyError,
            baseline_maximum_original = MaximumAbsolute(Center.Numbers("Residuals")),
            proposals,
            all_predictions_conforming = proposals.All(p => (bool)p["prediction_conforming"]!),
            integrated_root_observed = points.Values.Any(r => RecordAudit.HasResiduals(r) && MaximumAbsolute(r.Numbers("Residuals")) <= 1),
            integrated_search_started = false,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "Three fractions of one composed step inside the amplitudes measured by trial 28; no multi-step search",
                "Branch identity is checked on the raw nodes; later checkpoints are covered by phase and regime guards only",
                "No seed installation, hundred-step confirmation or R3 qualification",
            ],
        }.ToElement();
    }

    public string Fixtures()
    {
        JsonElement[] requests = Requests().ToElement().EnumerateArray().ToArray();
        Require(requests.Length == 10 && 2 + (3 * 10) == 32 && requests.Select(r => r.Text("Id")).Distinct().Count() == 10, "Budget fixture");
        Require(step.Numbers("coordinates").Concat(step.Numbers("operating")).All(v => Math.Abs(v) <= 0.001), "Domain fixture");
        BranchNode[] center = map.Resolve(Center.Numbers("Coordinates"));
        Require(center.Zip(Center.Items("Raw")).All(p => p.First.pressure_pa == p.Second.Number("Pressure")), "Center resolver fixture");
        foreach (JsonElement request in requests.Skip(4))
        {
            string[] changed = map.Resolve(request.Numbers("Coordinates")).Zip(center).Where(p => p.First.resolver_path != p.Second.resolver_path)
                .Select(p => $"{p.First.id}: {p.Second.resolver_path} -> {p.First.resolver_path}").ToArray();
            Require(changed.Length == 0, $"Branch change at {request.Text("Id")}: {string.Join("; ", changed)}");
        }

        BranchCut[] crossed = map.Crossings(Center.Numbers("Coordinates"), rejected.Numbers("coordinates"));
        Require(crossed.Any(c => c.node == "steam") && cuts.Any(c => c.node == "steam"), "Rejected trial 28 step fixture");
        Require(step.Number("predicted_maximum_original") >= rejected.Number("predicted_maximum_original") - 1e-3, "Cuts cannot improve the optimum");
        return "PASS-RECENTERED-STEP-29-FIXTURES";
    }

    public string Summary(JsonElement analysis)
    {
        StringBuilder text = new();
        double baseline = analysis.Number("baseline_maximum_original");
        foreach (JsonElement p in analysis.Items("proposals"))
        {
            text.Append("step=").Append(ProposalJudge.Fraction(p.Number("step_fraction"))).Append(' ');
            if (!p.TryGetProperty("observed_maximum_original", out JsonElement maximum))
            {
                text.AppendLine("REJECTED " + p.GetRawText());
                continue;
            }

            text.AppendLine(
                $"maximum={maximum.GetDouble():F3} change={100 * ((maximum.GetDouble() / baseline) - 1):F2}% predicted={p.Number("predicted_maximum_original"):F3} "
                + $"available={p.GetProperty("guards").Flag("available")} envelope-error={100 * p.Number("envelope_prediction_error_in_range_units"):F3}% "
                + $"original-error={p.Number("relative_prediction_error_original_75"):E2} weighted-error={p.Number("relative_prediction_error_weighted_81"):E2} "
                + $"capacity-error={p.Number("relative_capacity_prediction_error"):E2} margin={p.Number("minimum_retained_capacity_margin_fraction"):F3} "
                + $"thermal={p.Flag("thermal_constraints_conforming")} exact={p.Flag("raw_pressures_exact")} conforming={p.Flag("prediction_conforming")} eligible={p.Flag("eligible_for_later_review")}");
        }

        return text.Append(analysis.Text("status")).ToString();
    }

    /// <summary>Offline description; nothing is measured.</summary>
    public string Describe()
    {
        BranchNode[] center = map.Resolve(Center.Numbers("Coordinates"));
        return $"predicted={step.Number("predicted_maximum_original"):F3} rejected={rejected.Number("predicted_maximum_original"):F3}\n"
            + string.Join('\n', cuts.Where(c => c.crossed_path != BranchMap.DomainCut).Select(c => c.ToString())) + "\nlimits: " + string.Join(' ', step.Items("at_amplitude_limit"))
            + "\n" + string.Join('\n', map.Resolve(Shift("Coordinates", "coordinates", 1)).Zip(center).Select(p => $"{p.First.id} dP={p.First.pressure_pa - p.Second.pressure_pa:F1} {p.Second.resolver_path} -> {p.First.resolver_path}"));
    }

    private double[] Shift(string field, string change, double f) => Center.Numbers(field).Zip(step.Numbers(change), (a, v) => a + (f * v)).ToArray();
}
