using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Trial 27: the trial 25 formulation with the additive suction columns replaced by the pair measured in trial 26.
/// Every node of the composed points must stay on the resolver branch of the center.
/// </summary>
internal sealed class SuctionBranchProposals27 : ITrial
{
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string Volumes = "eng/m10-final-vr2-r3-reference-consistent-seed-integration-implementation1-contract.json";
    private const string Pair = "suction:pair";
    private const string Energy = "suction:energy";
    private static readonly double[] Fractions = [0.5, 1.0];
    private static readonly string[] Names = ["historical", "center"];
    private readonly Evidence evidence;
    private readonly RecordAudit audit;
    private readonly LocalModel local;
    private readonly Direction pair;
    private readonly double[] pairDeviations;
    private readonly ProposalModel model;
    private readonly JsonElement policy;

    public SuctionBranchProposals27(Evidence evidence)
    {
        this.evidence = evidence;
        policy = Policy.ToElement();
        JsonElement plan = evidence.Load(Plan);
        audit = new RecordAudit(plan);
        local = new LocalModel(evidence, audit, plan, policy.GetProperty("operational_envelope"));
        Dictionary<string, JsonElement> records = ParseLines(evidence.Frozen(SuctionPair26.Protocol)["03-measurements.jsonl"]).ById();
        double[] coordinates = new double[24];
        coordinates[20] = coordinates[21] = 1;
        (pair, pairDeviations) = local.OneSided(Pair, coordinates, records["pair/5e-07/repeat/1"], records["pair/1e-06/repeat/1"], 5e-7);
        model = local.Solve([.. local.Directions.Where(d => d.Label != "suction:mass"), pair], [Pair]);
    }

    public string Protocol => "r3-repaired-suction-branch27";

    public object Policy { get; } = new
    {
        maximum_recipes = 8,
        maximum_batches = 1,
        maximum_batch_recipes = 8,
        maximum_runtime_steps = 26,
        repeats = 2,
        step_fractions = Fractions,
        formulation = "trial 25 objective, box, thermal, capacity and envelope constraints, unchanged",
        suction_directions = "measured pair of trial 26 fixed at +1e-6 for the full step; suction:energy free in [0,+1e-6]; suction:mass column removed",
        pair_column = "one-sided second-order stencil at 5e-7 and 1e-6; the rejected 2e-6 probe is not used",
        operational_envelope = new Dictionary<string, double[]>
        {
            ["ElectricalMwe"] = [4.99, 5.01],
            ["PumpKgS"] = [99.9, 100.1],
            ["DrumLevel"] = [0.49, 0.51],
            ["Governor"] = [29.27, 29.30],
        },
        predicted_envelope_buffer_fraction = 0.1,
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

    public string[] ConsoleFiles =>
    [
        "Evidence", "JsonExtensions", "LinearProgram", "LocalModel", "Numerics", "ProposalJudge", "RecordAudit", "ResolverProbe",
        "SuctionBranchProposals27",
    ];

    public string[] ParentProtocols => [LocalModel.Basis, LocalModel.Refinement, "r3-repaired-suction-reserve25", SuctionPair26.Protocol];

    public string[] InputFiles => [Plan, Volumes];

    public object[] Requests()
    {
        List<(string Id, double[] Coordinates, double[] Operating)> points = [];
        foreach ((string name, JsonElement record) in Names.Zip([local.Historical, local.Center]))
        {
            points.Add((name, record.Numbers("Coordinates"), record.Numbers("OperatingPointFractions")));
        }

        foreach (double f in Fractions)
        {
            double[] Shift(string field, double[] step) => local.Center.Numbers(field).Zip(step, (a, v) => a + (f * v)).ToArray();
            points.Add(("proposal/" + ProposalJudge.Fraction(f), Shift("Coordinates", model.coordinates), Shift("OperatingPointFractions", model.operating)));
        }

        return points.SelectMany(p => Enumerable.Range(1, 2).Select(repeat => (object)new
        {
            Id = $"{p.Id}/repeat/{repeat}",
            p.Coordinates,
            OperatingPointFractions = p.Operating,
        })).ToArray();
    }

    public object Predictions()
    {
        double[] Scale(double f, double[] values) => values.Select(v => f * v).ToArray();
        return new
        {
            pair_column_deviations = pairDeviations,
            model,
            steps = Fractions.Select(f => new
            {
                step_fraction = f,
                predicted_maximum_original = MaximumAbsolute(model.baseline_original_75.Zip(Scale(f, model.predicted_original_change), (a, b) => a + b)),
                original_change = Scale(f, model.predicted_original_change),
                weighted_change = Scale(f, model.predicted_weighted_change),
                thermal_change_w = Scale(f, model.predicted_thermal_change_w),
                capacity_change = Scale(f, model.predicted_capacity_change),
                envelope_change = Scale(f, model.predicted_envelope_change),
                raw_nodes = RawNodes(local.Center.Numbers("Coordinates").Zip(model.coordinates, (a, v) => a + (f * v)).ToArray()),
            }).ToArray(),
        };
    }

    public JsonElement Analyze(JsonElement[] records)
    {
        JsonElement[] steps = Predictions().ToElement().Items("steps");
        JsonElement[] requests = Requests().ToElement().EnumerateArray().ToArray();
        Dictionary<string, JsonElement> points = audit.AuditPairs(records, requests, out double energyError);
        foreach ((string name, JsonElement parent) in Names.Zip([local.Historical, local.Center]))
        {
            string? drift = JsonExtensions.Difference(points[name], parent, name, "Id");
            Require(drift is null, "Parent full-record drift: " + drift);
        }

        ProposalJudge judge = new(audit, policy, points["center"]);
        List<JsonObject> proposals = [];
        foreach (JsonElement step in steps)
        {
            JsonElement record = points["proposal/" + ProposalJudge.Fraction(step.Number("step_fraction"))];
            JsonObject result = judge.Judge(step, record);
            bool exact = record.Items("Raw").Zip(step.Items("raw_nodes"))
                .All(p => p.First.Text("Id") == p.Second.Text("id") && p.First.Number("Pressure") == p.Second.Number("pressure_pa"));
            result["raw_pressures_exact"] = exact;
            result["prediction_conforming"] = (bool)result["prediction_conforming"]! && exact;
            result["eligible_for_later_review"] = (bool)result["eligible_for_later_review"]! && exact;
            proposals.Add(result);
        }

        return new
        {
            status = "PASS-REPAIRED-SUCTION-BRANCH-27-EVIDENCE",
            recipes = records.Length,
            maximum_runtime_steps = 26,
            exact_repeats = true,
            parent_full_records_identical = true,
            maximum_global_energy_ledger_error_w = energyError,
            baseline_maximum_original = MaximumAbsolute(local.Center.Numbers("Residuals")),
            proposals,
            both_predictions_conforming = proposals.All(p => (bool)p["prediction_conforming"]!),
            both_proposals_eligible_for_later_review = proposals.All(p => (bool)p["eligible_for_later_review"]!),
            integrated_root_observed = points.Values.Any(r => RecordAudit.HasResiduals(r) && MaximumAbsolute(r.Numbers("Residuals")) <= 1),
            integrated_search_started = false,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "Two fractions of one composed step inside the sampled amplitudes; no multi-step search",
                "The suction reserve is initial inventory only and does not prove phase persistence beyond three checkpoints",
                "Branch identity is checked on the raw nodes; later checkpoints are covered by phase and regime guards only",
                "No seed installation, hundred-step confirmation or R3 qualification",
            ],
        }.ToElement();
    }

    public string Fixtures()
    {
        JsonElement[] requests = Requests().ToElement().EnumerateArray().ToArray();
        Require(requests.Length == 8 && requests.Select(r => r.Text("Id")).Distinct().Count() == 8, "Budget fixture");
        int index = Array.IndexOf(model.labels, Pair);
        Require(!model.labels.Contains("suction:mass") && model.labels.Length == 30 && model.normalized_coefficients[index] == 1, "Suction replacement fixture");
        Require(model.coordinates[20] == 1e-6 && model.coordinates[21] >= 1e-6 && model.coordinates[21] <= 2e-6, "Table-branch cone fixture");
        double[] envelope = model.baseline_envelope.Zip(model.predicted_envelope_change, (a, b) => a + b).ToArray();
        Require(envelope.Zip(model.predicted_envelope_bounds).All(p => p.First >= p.Second[0] - 1e-8 && p.First <= p.Second[1] + 1e-8), "Buffered envelope fixture");

        // The resolver must reproduce the measured center, and the composed points must not change branch anywhere.
        Node[] center = RawNodes(local.Center.Numbers("Coordinates"));
        Require(center.Zip(local.Center.Items("Raw")).All(p => p.First.id == p.Second.Text("Id") && p.First.pressure_pa == p.Second.Number("Pressure")), "Center resolver fixture");
        foreach (JsonElement request in requests.Skip(4))
        {
            string[] changed = RawNodes(request.Numbers("Coordinates")).Zip(center).Where(p => p.First.resolver_path != p.Second.resolver_path)
                .Select(p => $"{p.First.id}: {p.Second.resolver_path} -> {p.First.resolver_path}").ToArray();
            Require(changed.Length == 0, $"Branch change at {request.Text("Id")}: {string.Join("; ", changed)}");
        }

        return "PASS-SUCTION-BRANCH-27-FIXTURES";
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
                text.AppendLine("REJECTED");
                continue;
            }

            text.AppendLine(
                $"maximum={maximum.GetDouble():F3} change={100 * ((maximum.GetDouble() / baseline) - 1):F2}% predicted={p.Number("predicted_maximum_original"):F3} "
                + $"available={p.GetProperty("guards").Flag("available")} envelope-error={100 * p.Number("envelope_prediction_error_in_range_units"):F3}% "
                + $"original-error={p.Number("relative_prediction_error_original_75"):E2} thermal={p.Flag("thermal_constraints_conforming")} "
                + $"conforming={p.Flag("prediction_conforming")} eligible={p.Flag("eligible_for_later_review")}");
        }

        return text.Append(analysis.Text("status")).ToString();
    }

    /// <summary>Offline description used while preparing the contract; nothing is measured.</summary>
    public string Describe()
    {
        StringBuilder text = new();
        text.AppendLine($"optimum={model.certificate.original_linear_optimum:F3} pair-deviations={string.Join(",", pairDeviations.Select(d => d.ToString("E2")))}");
        text.AppendLine(string.Join(" ", model.labels.Zip(model.normalized_coefficients, (l, v) => $"{l}={v:F3}")));
        text.AppendLine("envelope " + string.Join(" ", model.baseline_envelope.Zip(model.predicted_envelope_change, (a, b) => (a + b).ToString("F5"))));
        Node[] center = RawNodes(local.Center.Numbers("Coordinates"));
        foreach (JsonElement request in Requests().ToElement().EnumerateArray().Skip(4).Where(r => r.Text("Id").EndsWith("/1", StringComparison.Ordinal)))
        {
            foreach ((Node now, Node before) in RawNodes(request.Numbers("Coordinates")).Zip(center))
            {
                text.AppendLine($"{request.Text("Id")} {now.id} dP={now.pressure_pa - before.pressure_pa:F1} {before.resolver_path} -> {now.resolver_path}");
            }
        }

        return text.ToString();
    }

    private Node[] RawNodes(double[] coordinates)
    {
        ResolverProbe resolver = new();
        JsonElement volumes = evidence.Load(Volumes).GetProperty("candidate_node_volumes_cubic_metres");
        return local.Historical.Items("Raw").Select((node, i) =>
        {
            string id = node.Text("Id");
            double mass = node.Number("Mass") * (1 + coordinates[2 * i]);
            double energy = node.Number("Energy") * (1 + coordinates[(2 * i) + 1]);
            (double pressure, string path) = resolver.Resolve(volumes.Number(id) / mass, energy / mass);
            return new Node(id, path, pressure);
        }).ToArray();
    }

    private sealed record Node(string id, string resolver_path, double pressure_pa);
}
