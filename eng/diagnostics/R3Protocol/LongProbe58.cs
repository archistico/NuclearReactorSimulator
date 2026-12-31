using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Trial 58: the point confirmed by trial 57 runs for 12,000 steps without corrections. The probe reads every quantity of
/// the official 120 s gate, but it is not that gate: the point is not integrated in the production factory.
/// </summary>
internal sealed class LongProbe58 : IAdaptiveSearch
{
    private const string Parent = "r3-repaired-confirmation57";
    private const int LastStep = 12_000;
    private const int Compared = 100;
    private const int NodeStride = 100;
    private const double Criterion = 1;
    private static readonly (string Name, double Low, double High)[] Ranges =
    [
        ("ElectricalMwe", 4.99, 5.01), ("PumpKgS", 99.9, 100.1), ("DrumLevel", 0.49, 0.51), ("Governor", 29.27, 29.30),
    ];
    private static readonly (string Name, double Limit)[] Limits =
    [
        ("TransferMismatchKgS", 1e-8), ("StageOwnershipW", 1e-3), ("MassClosureKg", 1e-6), ("EnergyClosureJ", 1e-2), ("BalanceMassKgS", 1e-8), ("BalancePowerW", 1e-3),
    ];
    private static readonly string[] Counters = ["RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps"];
    private readonly JsonElement[] confirmed;

    public LongProbe58(Evidence evidence)
    {
        Dictionary<string, byte[]> parent = evidence.Frozen(Parent);
        Require(Parse(parent["04-analysis.json"]).Text("outcome") == "CANDIDATE-CONFIRMED-100-STEPS", "Parent confirmation");
        confirmed = ParseLines(parent["batch-001/03-measurements.jsonl"]);
        Policy = new
        {
            runs = 1,
            running_steps = LastStep,
            step_seconds = 0.01,
            maximum_batches = 1,
            maximum_batch_recipes = 1,
            maximum_runtime_steps = LastStep + 4,
            recipe = "point confirmed by " + Parent + ", unchanged; no input, correction or tuning",
            ranges = Ranges.Select(r => new { quantity = r.Name, low = r.Low, high = r.High }).ToArray(),
            limits = Limits.Select(l => new { quantity = l.Name, maximum = l.Limit }).ToArray(),
            zero_counters = Counters,
            other_conditions = "finite, no trip, breaker closed, moisture drain above zero",
            source = "every-step limits of the R3 short requalification contract, unchanged",
            residuals = "maximum reported at every step against the root criterion; it does not decide, because the gate does not limit it",
            identity = $"state hash and residuals of the first {Compared} steps equal those of the parent",
            continuation = "the probe continues to the last step after a violation, unless the runtime rejects the state",
            node_stride = NodeStride,
            outcomes = (string[])["PROBE-MEETS-GATE-LIMITS-120-S", "PROBE-OUTSIDE-GATE-LIMITS"],
            domain_center_coordinates = confirmed[0].Numbers("Coordinates"),
            domain_center_operating = confirmed[0].Numbers("OperatingPointFractions"),
            domain_fluid_radius = 1e-9,
            domain_operating_radius = 1e-9,
            official_gate = false,
            tuning = false,
            production_changes = 0,
            seed_installation = false,
            r3_passed = false,
            m10_closed = false,
        };
    }

    public string Protocol => "r3-repaired-long-probe58";

    public string MeasurementConsole => "R3LongObservation";

    public object Policy { get; }

    public string[] ParentProtocols => [Parent];

    public string[] InputFiles => [];

    public string[] ConsoleFiles => ["AdaptiveRun", "Evidence", "JsonExtensions", "LongProbe58", "Numerics"];

    public JsonElement Run(MeasureBatch measure)
    {
        JsonElement[] lines = measure(1, [new { Id = "long/1", Coordinates = confirmed[0].Numbers("Coordinates"), OperatingPointFractions = confirmed[0].Numbers("OperatingPointFractions") }],
            new { outcome = "unknown; no prediction beyond one simulated second" });
        string? moved = JsonExtensions.Difference(lines[0], confirmed[0], ignoredRootProperty: "Id");
        Require(moved is null, "First checkpoints differ from the parent: " + moved);
        JsonElement[] steps = Steps(lines);
        foreach ((JsonElement now, JsonElement before) in steps.Zip(confirmed.Skip(1)))
        {
            JsonElement observation = before.GetProperty("Observation");
            Require(now.GetProperty("Step").GetInt32() == before.GetProperty("Step").GetInt32() && now.Text("StateSha256") == observation.Text("StateSha256")
                && now.Numbers("ScaledResiduals").SequenceEqual(observation.Numbers("ScaledResiduals")), "Identity with the confirmation");
        }

        return Judge(lines);
    }

    private static JsonElement[] Steps(JsonElement[] lines) => lines.Skip(1).Where(l => l.TryGetProperty("Step", out _)).ToArray();

    private static string[] Violations(JsonElement step) =>
    [
        .. Ranges.Where(r => !(step.Number(r.Name) >= r.Low && step.Number(r.Name) <= r.High)).Select(r => r.Name),
        .. Limits.Where(l => !(step.Number(l.Name) <= l.Limit)).Select(l => l.Name),
        .. Counters.Where(c => step.Number(c) != 0),
        .. new[] { ("Trip", step.Flag("Trip")), ("Breaker", !step.Flag("BreakerClosed")), ("MoistureDrain", !(step.Number("MoistureDrainKgS") > 0)), ("Health", !step.Flag("Healthy")) }
            .Where(c => c.Item2).Select(c => c.Item1),
    ];

    private static JsonElement Judge(JsonElement[] lines)
    {
        JsonElement[] steps = Steps(lines);
        Require(steps.Select(s => s.GetProperty("Step").GetInt32()).SequenceEqual(Enumerable.Range(2, steps.Length)), "Step order");
        JsonElement? stopped = lines.Skip(1).Where(l => !l.TryGetProperty("Step", out _)).Select(l => (JsonElement?)l).SingleOrDefault();
        (int Step, string[] Names)[] broken = steps.Select(s => (s.GetProperty("Step").GetInt32(), Violations(s))).Where(v => v.Item2.Length > 0).ToArray();
        double[] maxima = steps.Select(s => MaximumAbsolute(s.Numbers("ScaledResiduals"))).ToArray();
        int above = Array.FindIndex(maxima, m => m > Criterion);
        bool complete = stopped is null && steps.Length == LastStep - 1;
        bool first = lines[0].Items("Observations").All(o => o.Flag("Healthy") && o.Flag("InEnvelope"));
        JsonElement[] nodes = [lines[0].Items("Observations")[2], .. steps.Where(s => s.GetProperty("Nodes").ValueKind == JsonValueKind.Array)];
        return new
        {
            status = "PASS-LONG-PROBE-58-EVIDENCE",
            outcome = complete && first && broken.Length == 0 ? "PROBE-MEETS-GATE-LIMITS-120-S" : "PROBE-OUTSIDE-GATE-LIMITS",
            batches = 1,
            recipes = 1,
            running_steps = steps.Length + 1,
            interrupted = stopped?.Text("Reason"),
            violating_steps = broken.Length,
            first_violations = broken.SelectMany(b => b.Names.Select(n => (b.Step, n))).GroupBy(v => v.n).Select(g => new { quantity = g.Key, first_step = g.First().Step, steps = g.Count() }).ToArray(),
            ranges = Ranges.Select(r => new { quantity = r.Name, low = steps.Min(s => s.Number(r.Name)), high = steps.Max(s => s.Number(r.Name)), last = steps[^1].Number(r.Name) }).ToArray(),
            limits = Limits.Select(l => new { quantity = l.Name, maximum = steps.Max(s => s.Number(l.Name)) }).ToArray(),
            minimum_moisture_drain_kg_s = steps.Min(s => s.Number("MoistureDrainKgS")),
            maximum_residual = maxima.Max(),
            maximum_residual_step = Array.IndexOf(maxima, maxima.Max()) + 2,
            first_step_above_criterion = above < 0 ? (int?)null : above + 2,
            last_maximum_residual = maxima[^1],
            trajectory = steps.Where(s => s.GetProperty("Step").GetInt32() is var n && (n == 2 || n % 100 == 0)).Select(s => new
            {
                step = s.GetProperty("Step").GetInt32(),
                maximum_residual = MaximumAbsolute(s.Numbers("ScaledResiduals")),
                row = Row(s.Numbers("ScaledResiduals")),
                values = Ranges.Select(r => s.Number(r.Name)).ToArray(),
            }).ToArray(),
            pressure_change_pa = nodes[^1].Items("Nodes").Zip(nodes[0].Items("Nodes"), (b, a) => new { node = b.Text("Id"), change = b.Number("Pressure") - a.Number("Pressure") }).ToArray(),
            phases_unchanged = nodes.All(n => n.Items("Nodes").Select(p => p.Text("Phase")).SequenceEqual(nodes[0].Items("Nodes").Select(p => p.Text("Phase")))),
            identical_to_confirmation_steps = Compared,
            official_gate = false,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
        }.ToElement();
    }

    private static int Row(double[] residuals) => Enumerable.Range(0, residuals.Length).MaxBy(i => Math.Abs(residuals[i]));

    public string Fixtures()
    {
        JsonObject Quiet(int step) => new()
        {
            ["Step"] = step, ["ScaledResiduals"] = new JsonArray([.. Enumerable.Repeat(0.1, 25).Select(v => (JsonNode)v)]), ["Healthy"] = true, ["InEnvelope"] = true,
            ["ElectricalMwe"] = 5.0, ["PumpKgS"] = 100.0, ["DrumLevel"] = 0.5, ["Governor"] = 29.285, ["Trip"] = false, ["BreakerClosed"] = true, ["MoistureDrainKgS"] = 1.0,
            ["TransferMismatchKgS"] = 0.0, ["StageOwnershipW"] = 0.0, ["MassClosureKg"] = 0.0, ["EnergyClosureJ"] = 0.0, ["BalanceMassKgS"] = 0.0, ["BalancePowerW"] = 0.0,
            ["RollbackSteps"] = 0, ["FallbackCommitViolations"] = 0, ["UnsafeCommitViolations"] = 0, ["UntargetedBranchDisagreementSteps"] = 0, ["StateSha256"] = "", ["Nodes"] = null,
        };
        Require(Violations(Quiet(2).ToElement()).Length == 0, "Quiet fixture");
        foreach ((string name, JsonNode value) in new (string, JsonNode)[]
        {
            ("ElectricalMwe", 5.02), ("PumpKgS", 99.8), ("DrumLevel", 0.52), ("Governor", 29.31), ("Trip", true), ("BreakerClosed", false), ("MoistureDrainKgS", 0.0), ("TransferMismatchKgS", 1e-7),
            ("StageOwnershipW", 1e-2), ("MassClosureKg", 1e-5), ("EnergyClosureJ", 0.1), ("BalanceMassKgS", 1e-7), ("BalancePowerW", 1e-2), ("RollbackSteps", 1), ("UntargetedBranchDisagreementSteps", 1), ("Healthy", false),
        })
        {
            JsonObject altered = Quiet(2);
            altered[name] = value;
            Require(Violations(altered.ToElement()).Length == 1, "Limit fixture: " + name);
        }

        JsonElement[] Lines(int last) => [confirmed[0], .. Enumerable.Range(2, last - 1).Select(s => Quiet(s).ToElement())];
        Require(Judge(Lines(LastStep)).Text("outcome") == "PROBE-MEETS-GATE-LIMITS-120-S" && Judge(Lines(500)).Text("outcome") == "PROBE-OUTSIDE-GATE-LIMITS", "Length fixture");
        return "PASS-LONG-PROBE-58-FIXTURES";
    }

    public string Summary(JsonElement analysis) =>
        string.Join('\n', analysis.Items("trajectory").Where(t => t.GetProperty("step").GetInt32() is 2 or 100 or 200 or 500 || t.GetProperty("step").GetInt32() % 1000 == 0).Select(t =>
            $"{t.GetProperty("step").GetInt32() / 100.0,6:F2} s: max={t.Number("maximum_residual"):G6} row={t.GetProperty("row").GetInt32()} MWe={t.Numbers("values")[0]:F6} pump={t.Numbers("values")[1]:F5} level={t.Numbers("values")[2]:F6} governor={t.Numbers("values")[3]:F5}"))
        + "\n" + string.Join(' ', analysis.Items("first_violations").Select(v => $"{v.Text("quantity")}@{v.GetProperty("first_step").GetInt32()}x{v.GetProperty("steps").GetInt32()}"))
        + $"\n{analysis.Text("outcome")} steps={analysis.GetProperty("running_steps").GetInt32()} violating={analysis.GetProperty("violating_steps").GetInt32()} max={analysis.Number("maximum_residual"):G6}@{analysis.GetProperty("maximum_residual_step").GetInt32()} "
        + $"first-above-1={analysis.GetProperty("first_step_above_criterion")} last={analysis.Number("last_maximum_residual"):G6} phases-unchanged={analysis.Flag("phases_unchanged")} interrupted={analysis.GetProperty("interrupted")}\n{analysis.Text("status")}";
}
