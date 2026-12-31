using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>Trial 30: how far coupled steps of increasing size stay predictive from the point of trial 29.</summary>
internal sealed class CoupledLadder30 : IMeasuredTrial
{
    private const string Basis = "r3-repaired-recentered-basis28";
    private const string Parent = "r3-repaired-recentered-step29";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string Volumes = "eng/m10-final-vr2-r3-reference-consistent-seed-integration-implementation1-contract.json";
    private const string Free = "free";
    private const string Held = "suction-held";
    private static readonly double[] Dampings = [0.3, 0.1, 0.03, 0.01, 0.003, 0.001];
    private static readonly double[] Fractions = [0.01, 0.03, 0.1, 0.3, 1.0];
    private static readonly string[] Names = ["historical", "center"];
    private readonly RecordAudit audit;
    private readonly JsonElement[] parents;
    private readonly JsonElement policy;
    private readonly BranchMap map;
    private readonly JsonElement[] steps;

    public CoupledLadder30(Evidence evidence)
    {
        audit = new RecordAudit(evidence.Load(Plan));
        Dictionary<string, JsonElement> records = ParseLines(evidence.Frozen(Parent)["03-measurements.jsonl"]).ById();
        parents = [records["historical/repeat/1"], records["proposal/1/repeat/1"]];
        map = new BranchMap(parents[0], evidence.Load(Volumes).GetProperty("candidate_node_volumes_cubic_metres"));
        Policy = new
        {
            maximum_recipes = 124,
            maximum_batches = 1,
            maximum_batch_recipes = 124,
            maximum_runtime_steps = 374,
            repeats = 2,
            families = "free: thirty directions; suction-held: the two suction directions removed",
            dampings = Dampings,
            step_fractions = Fractions,
            center = Parent + " proposal/1/repeat/1",
            column_source = Basis + " working_directions, measured around the previous center",
            formulation = "regularized least squares on 75 residuals (1e6 scaled), envelope distance from mid-range (half ranges), six thermal rates (100 W)",
            damping_unit = "measured amplitude of each direction",
            domain_center_coordinates = Center.Numbers("Coordinates"),
            domain_center_operating = Center.Numbers("OperatingPointFractions"),
            domain_fluid_radius = 0.02,
            domain_operating_radius = 0.5,
            operational_envelope = new Dictionary<string, double[]>
            {
                ["ElectricalMwe"] = [4.99, 5.01],
                ["PumpKgS"] = [99.9, 100.1],
                ["DrumLevel"] = [0.49, 0.51],
                ["Governor"] = [29.27, 29.30],
            },
            branch_policy = "points leaving a center resolver path are declared before measurement, measured, and never eligible",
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
        BoxedDirection[] directions = Parse(evidence.Frozen(Basis)["04-analysis.json"]).Items("working_directions").Select(d => new BoxedDirection(
            d.Text("label"), d.Number("lower"), d.Number("upper"), d.Numbers("coordinates"), d.Numbers("operating"),
            d.Numbers("weighted"), d.Numbers("capacities"), d.Numbers("envelope"))).ToArray();
        steps = new[] { (Family: Free, Directions: directions), (Family: Held, Directions: directions.Where(d => !d.label.StartsWith("suction:", StringComparison.Ordinal)).ToArray()) }
            .SelectMany(f =>
            {
                CoupledModel model = new(audit, policy.GetProperty("operational_envelope"), Center, f.Directions);
                return Dampings.Select(d => model.Solve(f.Family, d).ToElement());
            }).ToArray();
    }

    public string Protocol => "r3-repaired-coupled-ladder30";

    public string MeasurementConsole => "R3CoupledObservation";

    public object Policy { get; }

    public string[] ConsoleFiles =>
    [
        "BoxedModel", "BranchMap", "BranchModel", "CoupledLadder30", "CoupledModel", "Evidence", "JsonExtensions", "LinearProgram",
        "LocalModel", "Numerics", "ProposalJudge", "RecordAudit", "ResolverProbe",
    ];

    public string[] ParentProtocols => [Basis, Parent];

    public string[] InputFiles => [Plan, Volumes];

    private JsonElement Center => parents[1];

    public object[] Requests() =>
        Names.Zip(parents).Select(p => (Id: p.First, X: p.Second.Numbers("Coordinates"), Q: p.Second.Numbers("OperatingPointFractions")))
            .Concat(steps.SelectMany(s => Fractions.Select(f => (Id: PointId(s, f), X: Shift(s, "Coordinates", "coordinates", f), Q: Shift(s, "OperatingPointFractions", "operating", f)))))
            .SelectMany(p => Enumerable.Range(1, 2).Select(repeat => (object)new { Id = $"{p.Id}/repeat/{repeat}", Coordinates = p.X, OperatingPointFractions = p.Q }))
            .ToArray();

    public object Predictions()
    {
        BranchNode[] origin = map.Resolve(Center.Numbers("Coordinates"));
        return new
        {
            steps,
            points = steps.SelectMany(s => Fractions.Select(f =>
            {
                double[] Scale(string name) => s.Numbers(name).Select(v => f * v).ToArray();
                BranchNode[] raw = map.Resolve(Shift(s, "Coordinates", "coordinates", f));
                return new
                {
                    id = PointId(s, f),
                    family = s.Text("family"),
                    damping = s.Number("damping"),
                    step_fraction = f,
                    predicted_maximum_original = MaximumAbsolute(Center.Numbers("Residuals").Zip(Scale("predicted_original_change"), (a, b) => a + b)),
                    original_change = Scale("predicted_original_change"),
                    weighted_change = Scale("predicted_weighted_change"),
                    thermal_change_w = Scale("predicted_thermal_change_w"),
                    capacity_change = Scale("predicted_capacity_change"),
                    envelope_change = Scale("predicted_envelope_change"),
                    raw_nodes = raw,
                    branch_changes = raw.Zip(origin).Where(p => p.First.resolver_path != p.Second.resolver_path)
                        .Select(p => $"{p.First.id}: {p.Second.resolver_path} -> {p.First.resolver_path}").ToArray(),
                };
            })).ToArray(),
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
        List<JsonObject> results = [];
        foreach (JsonElement prediction in Predictions().ToElement().Items("points"))
        {
            JsonElement record = points[prediction.Text("id")];
            JsonObject result = judge.Judge(prediction, record);
            bool sameBranch = prediction.Items("branch_changes").Length == 0;
            bool exact = record.TryGetProperty("Raw", out _) && record.Items("Raw").Zip(prediction.Items("raw_nodes"))
                .All(p => !p.Second.IsNull("pressure_pa") && p.First.Number("Pressure") == p.Second.Number("pressure_pa"));
            result["id"] = prediction.Text("id");
            result["damping"] = prediction.Number("damping");
            result["branch_changes"] = JsonSerializer.SerializeToNode(prediction.GetProperty("branch_changes"));
            result["raw_pressures_exact"] = exact;
            foreach (string flag in (string[])["prediction_conforming", "eligible_for_later_review"])
            {
                result[flag] = sameBranch && exact && result[flag] is JsonNode value && value.GetValue<bool>();
            }

            results.Add(result);
        }

        JsonObject[] eligible = results.Where(r => (bool)r["eligible_for_later_review"]!).ToArray();
        return new
        {
            status = "PASS-REPAIRED-COUPLED-LADDER-30-EVIDENCE",
            recipes = records.Length,
            maximum_runtime_steps = 374,
            exact_repeats = true,
            parent_full_records_identical = true,
            maximum_global_energy_ledger_error_w = energyError,
            baseline_maximum_original = MaximumAbsolute(Center.Numbers("Residuals")),
            points = results,
            conforming_points = results.Count(r => (bool)r["prediction_conforming"]!),
            best_eligible_point = eligible.MinBy(r => (double)r["observed_maximum_original"]!)?["id"]?.GetValue<string>(),
            best_eligible_maximum_original = eligible.Length == 0 ? (double?)null : eligible.Min(r => (double)r["observed_maximum_original"]!),
            integrated_root_observed = points.Values.Any(r => RecordAudit.HasResiduals(r) && MaximumAbsolute(r.Numbers("Residuals")) <= 1),
            integrated_search_started = false,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "Columns were measured around the previous center and are extrapolated beyond their amplitudes",
                "A map of fixed steps, not an adaptive search; the best point is not accepted as a search update",
                "No seed installation, hundred-step confirmation or R3 qualification",
            ],
        }.ToElement();
    }

    public string Fixtures()
    {
        JsonElement[] requests = Requests().ToElement().EnumerateArray().ToArray();
        Require(requests.Length == 124 && 2 + (3 * 124) == 374 && requests.Select(r => r.Text("Id")).Distinct().Count() == 124, "Budget fixture");
        double[] exact = CoupledModel.LeastSquares([[1, 0, 1], [0, 2, 1]], [1, 2, 2]);
        Require(Math.Abs(exact[0] - 1) < 1e-14 && Math.Abs(exact[1] - 1) < 1e-14, "Least-squares fixture");
        Require(steps.All(s => MaximumAbsolute(s.Numbers("coordinates")) <= 0.02 && MaximumAbsolute(s.Numbers("operating")) <= 0.5), "Domain fixture");
        Require(steps.Zip(steps.Skip(1)).All(p => p.First.Text("family") != p.Second.Text("family") || p.First.Number("predicted_maximum_original") > p.Second.Number("predicted_maximum_original")), "Damping order fixture");
        Require(map.Resolve(Center.Numbers("Coordinates")).Zip(Center.Items("Raw")).All(p => p.First.pressure_pa == p.Second.Number("Pressure")), "Center resolver fixture");
        return "PASS-COUPLED-LADDER-30-FIXTURES";
    }

    public string Summary(JsonElement analysis)
    {
        StringBuilder text = new();
        double baseline = analysis.Number("baseline_maximum_original");
        foreach (JsonElement p in analysis.Items("points"))
        {
            text.Append(p.Text("id")).Append(' ');
            if (!p.TryGetProperty("observed_maximum_original", out JsonElement maximum))
            {
                text.AppendLine("REJECTED " + p.GetRawText());
                continue;
            }

            JsonElement guards = p.GetProperty("guards");
            text.AppendLine(
                $"max={maximum.GetDouble():F0} ({100 * ((maximum.GetDouble() / baseline) - 1):F1}%) predicted={p.Number("predicted_maximum_original"):F0} "
                + $"env={guards.Flag("in_envelope")} phases={guards.Items("phase_changes").Length} regimes={guards.Flag("same_hydraulic_and_cooling_regime")}/{guards.Flag("same_mechanical_regime")} "
                + $"branch={p.Items("branch_changes").Length} err={p.Number("relative_prediction_error_original_75"):F3}/{100 * p.Number("envelope_prediction_error_in_range_units"):F1}% "
                + $"thermal={p.Flag("thermal_constraints_conforming")} conforming={p.Flag("prediction_conforming")} eligible={p.Flag("eligible_for_later_review")}");
        }

        return text.Append($"best={analysis.GetProperty("best_eligible_point")} {analysis.GetProperty("best_eligible_maximum_original")}\n").Append(analysis.Text("status")).ToString();
    }

    /// <summary>Offline description; nothing is measured.</summary>
    public string Describe()
    {
        StringBuilder text = new();
        double[] capacities = RecordAudit.ReconstructCapacities(Center);
        double[] center = Center.Numbers("Coordinates");
        foreach (JsonElement s in steps)
        {
            double[] after = capacities.Zip(s.Numbers("predicted_capacity_change"), (a, b) => a + b).ToArray();
            double margin = Enumerable.Range(0, 15).Where(i => i % 5 != RecordAudit.Expansion)
                .Min(i => (after[i] - after[(i / 5 * 5) + RecordAudit.Expansion]) / (capacities[i] - capacities[(i / 5 * 5) + RecordAudit.Expansion]));
            text.AppendLine($"{s.Text("family")} damping={s.Number("damping")} predicted={s.Number("predicted_maximum_original"):F0} multiple={s.Number("largest_multiple_of_measured_amplitude"):F0} fluid={MaximumAbsolute(s.Numbers("coordinates")):G3} operating={MaximumAbsolute(s.Numbers("operating")):G3} margin={margin:F2}");
            foreach (double f in Fractions.Append(0.6).Order())
            {
                string[] changed = map.Resolve(Shift(s, "Coordinates", "coordinates", f)).Zip(map.Resolve(center)).Where(p => p.First.resolver_path != p.Second.resolver_path)
                    .Select(p => $"{p.First.id}->{p.First.resolver_path}").ToArray();
                text.AppendLine($"   {f}: {string.Join(" ", changed)}");
            }
        }

        return text.ToString();
    }

    private double[] Shift(JsonElement step, string field, string change, double f) =>
        Center.Numbers(field).Zip(step.Numbers(change), (a, v) => a + (f * v)).ToArray();

    private static string PointId(JsonElement step, double fraction) =>
        $"{step.Text("family")}/d{LocalModel.Label(step.Number("damping"))}/{ProposalJudge.Fraction(fraction)}";
}
