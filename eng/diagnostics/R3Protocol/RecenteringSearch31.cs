using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>Trial 31: bounded multi-step search that remeasures its basis at every center.</summary>
internal sealed class RecenteringSearch31
{
    public const string Protocol = "r3-repaired-recentering-search31";
    public const string MeasurementConsole = "R3SearchObservation";
    private const string Basis = "r3-repaired-recentered-basis28";
    private const string Parent = "r3-repaired-coupled-ladder30";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string Volumes = "eng/m10-final-vr2-r3-reference-consistent-seed-integration-implementation1-contract.json";
    private const int MaximumIterations = 20;
    private const int StallLimit = 2;
    private const double StallReduction = 0.01;
    private const double Tolerance = 0.1;
    private const double FluidRadius = 0.02;
    private const double OperatingRadius = 0.5;
    private static readonly double[] BasisFactors = [0.1, 0.3];
    private static readonly double[] Dampings = [3, 1, 0.3, 0.1, 0.03, 0.01, 0.003, 0.001];
    private static readonly double[] Fractions = [1, 0.3, 0.1];
    private readonly RecordAudit audit;
    private readonly BranchMap map;
    private readonly JsonElement historical;
    private readonly JsonElement start;
    private readonly JsonElement policy;
    private readonly (string Label, double Unit, double[] Coordinates, double[] Operating)[] directions;

    public RecenteringSearch31(Evidence evidence)
    {
        audit = new RecordAudit(evidence.Load(Plan));
        Dictionary<string, byte[]> parent = evidence.Frozen(Parent);
        Dictionary<string, JsonElement> records = ParseLines(parent["03-measurements.jsonl"]).ById();
        historical = records["historical/repeat/1"];
        start = records[Parse(parent["04-analysis.json"]).Text("best_eligible_point") + "/repeat/1"];
        map = new BranchMap(historical, evidence.Load(Volumes).GetProperty("candidate_node_volumes_cubic_metres"));
        directions = Parse(evidence.Frozen(Basis)["04-analysis.json"]).Items("working_directions").Select(d =>
            (d.Text("label"), Math.Max(-d.Number("lower"), d.Number("upper")), d.Numbers("coordinates"), d.Numbers("operating"))).ToArray();
        Policy = new
        {
            maximum_iterations = MaximumIterations,
            maximum_batches = 2 * MaximumIterations,
            maximum_batch_recipes = 244,
            maximum_recipes = MaximumIterations * (242 + 48) + 2,
            maximum_runtime_steps = (3 * ((MaximumIterations * (242 + 48)) + 2)) + (2 * 2 * MaximumIterations),
            repeats = 2,
            start = Parent + " best_eligible_point",
            direction_source = Basis + " working_directions; vectors and largest measured amplitudes only",
            basis_factors = BasisFactors,
            basis_selection = "column at the smaller amplitude, central or else one-sided, agreeing with the larger one within tolerance",
            dampings = Dampings,
            step_fractions = Fractions,
            step = "least squares on 75 residuals (unit: center maximum / 5), six thermal rates (10 W) and damping; crossed limits become equalities of weight 100",
            step_limits = "10% envelope buffer, 60% of each capacity margin, 90% of the distance to a resolver-branch boundary",
            unmeasured_candidates = "outside the domain, on another resolver path or without settled limits",
            acceptance = "lowest observed maximum among eligible candidates",
            stops = "root; no eligible candidate; two consecutive reductions below 1%; iteration budget",
            rotor_reference_rule = "TorqueReferenceAboveRated may differ from the center only when every other guard and every prediction threshold holds; approved before this trial, not applied to earlier ones",
            domain_center_coordinates = start.Numbers("Coordinates"),
            domain_center_operating = start.Numbers("OperatingPointFractions"),
            domain_fluid_radius = FluidRadius,
            domain_operating_radius = OperatingRadius,
            operational_envelope = new Dictionary<string, double[]>
            {
                ["ElectricalMwe"] = [4.99, 5.01],
                ["PumpKgS"] = [99.9, 100.1],
                ["DrumLevel"] = [0.49, 0.51],
                ["Governor"] = [29.27, 29.30],
            },
            thermal_measurement_allowance_w = 1.0,
            relative_prediction_tolerance = Tolerance,
            capacity_relative_tolerance = 0.1,
            capacity_prediction_norm_floor_kg_s = 1e-9,
            envelope_prediction_absolute_tolerance_in_range_units = 0.01,
            measured_minimum_margin_fraction = 0.5,
            original_maximum_must_decrease = true,
            energy_ledger_tolerance_w = 0.01,
            mass_ledger_tolerance_kg_s = 1e-6,
            torque_ledger_tolerance_nm = 1e-6,
            production_changes = 0,
            root_criterion_unchanged = true,
            seed_installation = false,
            r3_passed = false,
            m10_closed = false,
        };
        policy = Policy.ToElement();
    }

    /// <summary>Freezes requests and predictions, then returns the measured records of one batch.</summary>
    public delegate JsonElement[] Measure(int batch, object[] requests, object predictions);

    public object Policy { get; }

    public static string[] ParentProtocols => [Basis, Parent];

    public static string[] InputFiles => [Plan, Volumes];

    public static string[] ConsoleFiles =>
    [
        "BoxedModel", "BranchMap", "BranchModel", "CoupledModel", "Evidence", "JsonExtensions", "LinearProgram", "LocalModel", "Numerics",
        "ProposalJudge", "ProtocolRun", "RecenteringSearch31", "RecordAudit", "ResolverProbe", "SearchModel", "SearchRun",
    ];

    /// <summary>The same code drives the acquisition and its offline review; only the source of the records differs.</summary>
    public JsonElement Run(Measure measure)
    {
        JsonElement center = start;
        List<object> iterations = [];
        double energyError = 0;
        int recipes = 0;
        int batch = 0;
        int stalled = 0;
        string? stop = null;
        Dictionary<string, JsonElement> Acquire(object[] requests, object predictions)
        {
            recipes += requests.Length;
            Dictionary<string, JsonElement> points = audit.AuditPairs(measure(++batch, requests, predictions), requests.ToElement().EnumerateArray().ToArray(), out double error);
            energyError = Math.Max(energyError, error);
            return points;
        }

        for (int iteration = 1; stop is null; iteration++)
        {
            Dictionary<string, JsonElement> samples = Acquire(BasisRequests(center, iteration == 1), new { center_maximum_original = Maximum(center) });
            Same(samples["center"], center);
            if (iteration == 1)
            {
                Same(samples["historical"], historical);
            }

            (BoxedDirection[] columns, Dictionary<string, string> stencils) = Columns(center, samples);
            Candidate[] candidates = Candidates(center, columns);
            double before = Maximum(center);
            JsonElement? accepted = null;
            string? acceptedId = null;
            List<JsonObject> results = [];
            if (candidates.Length > 0)
            {
                Dictionary<string, JsonElement> points = Acquire(Pairs(candidates.Select(c => (c.id, c.coordinates, c.operating))), candidates);
                results = candidates.Select(c => Judge(c, points[c.id], center)).ToList();
                JsonObject? best = results.Where(r => (bool)r["eligible"]!).MinBy(r => (double)r["observed_maximum_original"]!);
                if (best is not null)
                {
                    acceptedId = (string)best["id"]!;
                    accepted = points[acceptedId];
                }
            }

            double after = accepted is { } record ? Maximum(record) : before;
            iterations.Add(new
            {
                iteration,
                center_maximum_original = before,
                accepted = acceptedId,
                accepted_maximum_original = after,
                unavailable_directions = stencils.Where(s => s.Value == "unavailable").Select(s => s.Key).ToArray(),
                one_sided_directions = stencils.Where(s => s.Value.StartsWith("one-sided", StringComparison.Ordinal)).Select(s => s.Key).ToArray(),
                candidates = results,
            });
            stalled = after > (1 - StallReduction) * before ? stalled + 1 : 0;
            center = accepted ?? center;
            stop = accepted is null ? "NO-ELIGIBLE-CANDIDATE"
                : after <= 1 ? "ROOT-OBSERVED"
                : stalled >= StallLimit ? "STALLED"
                : iteration == MaximumIterations ? "ITERATION-BUDGET"
                : null;
        }

        return new
        {
            status = "PASS-REPAIRED-RECENTERING-SEARCH-31-EVIDENCE",
            stop,
            recipes,
            runtime_steps = (3 * recipes) + (2 * batch),
            batches = batch,
            exact_repeats = true,
            maximum_global_energy_ledger_error_w = energyError,
            start_maximum_original = Maximum(start),
            final_maximum_original = Maximum(center),
            integrated_root_observed = Maximum(center) <= 1,
            final_coordinates = center.Numbers("Coordinates"),
            final_operating = center.Numbers("OperatingPointFractions"),
            final_envelope = RecordAudit.EnvelopeVector(center),
            final_thermal_w = audit.WeightedVector(center)[75..].Select(v => v * 1e6).ToArray(),
            final_physical_residuals = audit.PhysicalResiduals(center),
            iterations,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "Diagnostic search inside a declared neighbourhood; its final point is not a qualified equilibrium",
                "Phase persistence is observed over three checkpoints only",
                "No seed installation, hundred-step confirmation or R3 qualification",
            ],
        }.ToElement();
    }

    public string Fixtures()
    {
        Require(directions.Length == 30 && BasisRequests(start, true).Length == 244 && BasisRequests(start, false).Length == 242, "Basis budget fixture");
        Require(Dampings.Length * Fractions.Length * 2 == 48, "Candidate budget fixture");
        Require(map.Resolve(start.Numbers("Coordinates")).Zip(start.Items("Raw")).All(p => p.First.pressure_pa == p.Second.Number("Pressure")), "Center resolver fixture");

        // The rotor rule hides one flag only: every other mechanical flag must still be seen by the guards.
        foreach ((string flag, bool available) in new[] { ("TorqueReferenceAboveRated", true), ("ThermodynamicWorkLimited", false) })
        {
            JsonNode altered = JsonSerializer.SerializeToNode(start)!;
            JsonNode mechanical = altered["Observations"]![1]!["Extra"]!["Mechanical"]!;
            mechanical[flag] = !(bool)mechanical[flag]!;
            JsonElement record = altered.ToElement();
            Require(!RecordAudit.Guards(record, start).Flag("available") && RotorChanged(record, start) == available, "Rotor flag fixture");
            Require(RecordAudit.Guards(WithRotorReference(record, start), start).Flag("available") == available, "Rotor rule fixture");
        }

        return "PASS-RECENTERING-SEARCH-31-FIXTURES";
    }

    public static string Summary(JsonElement analysis)
    {
        StringBuilder text = new();
        foreach (JsonElement i in analysis.Items("iterations"))
        {
            JsonElement[] candidates = i.Items("candidates");
            text.AppendLine(
                $"{i.GetProperty("iteration")}: {i.Number("center_maximum_original"):F0} -> {i.Number("accepted_maximum_original"):G9} via {i.GetProperty("accepted")} "
                + $"eligible={candidates.Count(c => c.Flag("eligible"))}/{candidates.Length} unavailable=[{string.Join(' ', i.Items("unavailable_directions"))}]");
        }

        return text.Append($"{analysis.Text("stop")} start={analysis.Number("start_maximum_original"):F3} final={analysis.Number("final_maximum_original"):G9} recipes={analysis.GetProperty("recipes")} steps={analysis.GetProperty("runtime_steps")} ledger={analysis.Number("maximum_global_energy_ledger_error_w"):G3} W\n")
            .Append(analysis.Text("status")).ToString();
    }

    private object[] BasisRequests(JsonElement center, bool withHistorical)
    {
        List<(string, double[], double[])> points = [("center", center.Numbers("Coordinates"), center.Numbers("OperatingPointFractions"))];
        if (withHistorical)
        {
            points.Insert(0, ("historical", historical.Numbers("Coordinates"), historical.Numbers("OperatingPointFractions")));
        }

        foreach ((string label, double unit, double[] fluid, double[] controls) in directions)
        {
            foreach (double factor in BasisFactors)
            {
                foreach (int sign in (int[])[1, -1])
                {
                    points.Add((SampleId(label, sign, factor), Shift(center, "Coordinates", fluid, sign * factor * unit), Shift(center, "OperatingPointFractions", controls, sign * factor * unit)));
                }
            }
        }

        return Pairs(points);
    }

    private (BoxedDirection[] Columns, Dictionary<string, string> Stencils) Columns(JsonElement center, Dictionary<string, JsonElement> samples)
    {
        string[] paths = map.Resolve(center.Numbers("Coordinates")).Select(n => n.resolver_path).ToArray();
        double[][] origin = Vectors(center);
        List<BoxedDirection> columns = [];
        Dictionary<string, string> stencils = [];
        foreach ((string label, double unit, double[] fluid, double[] controls) in directions)
        {
            double[][]? Secant(int sign, double factor)
            {
                JsonElement record = samples[SampleId(label, sign, factor)];
                double h = sign * factor * unit;
                if (!RecordAudit.HasResiduals(record) || !RecordAudit.Guards(WithRotorReference(record, center), center).Flag("available")
                    || !map.Resolve(record.Numbers("Coordinates")).Select(n => n.resolver_path).SequenceEqual(paths))
                {
                    return null;
                }

                return Vectors(record).Zip(origin, (a, b) => Subtract(a, b).Select(v => v / h).ToArray()).ToArray();
            }

            double[][]? Central(double factor) => Secant(1, factor) is { } plus && Secant(-1, factor) is { } minus
                ? plus.Zip(minus, (a, b) => a.Zip(b, (x, y) => 0.5 * (x + y)).ToArray()).ToArray()
                : null;
            stencils[label] = "unavailable";
            foreach ((string stencil, Func<double, double[][]?> read) in new (string, Func<double, double[][]?>)[]
            {
                ("central", Central), ("one-sided-plus", f => Secant(1, f)), ("one-sided-minus", f => Secant(-1, f)),
            })
            {
                if (read(BasisFactors[0]) is { } near && read(BasisFactors[1]) is { } far
                    && Deviation(far[0], near[0]) <= Tolerance && Deviation(far[1], near[1], 1e-12) <= Tolerance)
                {
                    stencils[label] = stencil;
                    columns.Add(new BoxedDirection(label, 0, unit, fluid, controls, near[0], near[1], near[2]));
                    break;
                }
            }
        }

        return ([.. columns], stencils);
    }

    private Candidate[] Candidates(JsonElement center, BoxedDirection[] columns)
    {
        if (columns.Length == 0)
        {
            return [];
        }

        SearchModel model = new(audit, policy.GetProperty("operational_envelope"), center, columns, map);
        string[] paths = map.Resolve(center.Numbers("Coordinates")).Select(n => n.resolver_path).ToArray();
        double[] fluidOrigin = start.Numbers("Coordinates");
        double[] controlOrigin = start.Numbers("OperatingPointFractions");
        List<Candidate> result = [];
        foreach (SearchStep step in Dampings.Select(model.Solve).OfType<SearchStep>())
        {
            foreach (double f in Fractions)
            {
                double[] Scale(double[] values) => values.Select(v => f * v).ToArray();
                double[] coordinates = Shift(center, "Coordinates", step.coordinates, f);
                double[] operating = Shift(center, "OperatingPointFractions", step.operating, f);
                BranchNode[] raw = map.Resolve(coordinates);
                if (raw.Select(n => n.resolver_path).SequenceEqual(paths)
                    && MaximumAbsolute(Subtract(coordinates, fluidOrigin)) <= FluidRadius && MaximumAbsolute(Subtract(operating, controlOrigin)) <= OperatingRadius)
                {
                    result.Add(new Candidate(
                        $"d{LocalModel.Label(step.damping)}/{ProposalJudge.Fraction(f)}", f, step.active_limits,
                        MaximumAbsolute(center.Numbers("Residuals").Zip(step.original_change, (a, b) => a + (f * b))),
                        Scale(step.original_change), Scale(step.weighted_change), Scale(step.capacity_change), Scale(step.envelope_change),
                        coordinates, operating, raw.Select(n => n.pressure_pa!.Value).ToArray()));
                }
            }
        }

        return [.. result];
    }

    private JsonObject Judge(Candidate candidate, JsonElement record, JsonElement center)
    {
        JsonObject full = new ProposalJudge(audit, policy, center).Judge(candidate.ToElement(), WithRotorReference(record, center));
        bool exact = record.TryGetProperty("Raw", out _) && record.Items("Raw").Zip(candidate.raw_pressures_pa).All(p => p.First.Number("Pressure") == p.Second);
        JsonObject result = new()
        {
            ["id"] = candidate.id,
            ["eligible"] = exact && (bool)full["eligible_for_later_review"]!,
            ["raw_pressures_exact"] = exact,
            ["rotor_reference_changed"] = RotorChanged(record, center),
        };

        // The complete judgement is recomputed by the review; the evidence keeps only its scalar findings.
        foreach (string key in (string[])
        [
            "guards", "prediction_conforming", "observed_maximum_original", "predicted_maximum_original", "relative_prediction_error_original_75",
            "relative_prediction_error_weighted_81", "relative_capacity_prediction_error", "envelope_prediction_error_in_range_units",
            "minimum_retained_capacity_margin_fraction", "observed_winners", "thermal_constraints_conforming", "reduces_original_maximum", "capacity_failure",
        ])
        {
            if (full[key] is { } value)
            {
                result[key] = value.DeepClone();
            }
        }

        return result;
    }

    private double[][] Vectors(JsonElement record) => [audit.WeightedVector(record), RecordAudit.ReconstructCapacities(record), RecordAudit.EnvelopeVector(record)];

    private static bool RotorChanged(JsonElement record, JsonElement center) =>
        RecordAudit.HasResiduals(record) && !RotorReference(record).SequenceEqual(RotorReference(center));

    private static bool[] RotorReference(JsonElement record) =>
        record.Items("Observations").Select(o => o.GetProperty("Extra").GetProperty("Mechanical").Flag("TorqueReferenceAboveRated")).ToArray();

    /// <summary>Copy used by the regime guard only; ledgers and residuals always read the original record.</summary>
    private static JsonElement WithRotorReference(JsonElement record, JsonElement center)
    {
        if (!RotorChanged(record, center))
        {
            return record;
        }

        JsonNode copy = JsonSerializer.SerializeToNode(record)!;
        bool[] reference = RotorReference(center);
        for (int i = 0; i < reference.Length; i++)
        {
            copy["Observations"]![i]!["Extra"]!["Mechanical"]!["TorqueReferenceAboveRated"] = reference[i];
        }

        return copy.ToElement();
    }

    private static void Same(JsonElement actual, JsonElement expected)
    {
        string? drift = JsonExtensions.Difference(actual, expected, "center", "Id");
        Require(drift is null, "Center full-record drift: " + drift);
    }

    private static object[] Pairs(IEnumerable<(string Id, double[] Coordinates, double[] Operating)> points) =>
        points.SelectMany(p => Enumerable.Range(1, 2).Select(repeat => (object)new
        {
            Id = $"{p.Id}/repeat/{repeat}",
            p.Coordinates,
            OperatingPointFractions = p.Operating,
        })).ToArray();

    private static double[] Shift(JsonElement center, string field, double[] change, double f) =>
        center.Numbers(field).Zip(change, (a, v) => a + (f * v)).ToArray();

    private static double Maximum(JsonElement record) => MaximumAbsolute(record.Numbers("Residuals"));

    private static string SampleId(string label, int sign, double factor) => $"{label}/{(sign > 0 ? "plus" : "minus")}/x{LocalModel.Label(factor)}";

    private sealed record Candidate(
        string id, double step_fraction, string[] active_limits, double predicted_maximum_original, double[] original_change, double[] weighted_change,
        double[] capacity_change, double[] envelope_change, double[] coordinates, double[] operating, double[] raw_pressures_pa);
}
