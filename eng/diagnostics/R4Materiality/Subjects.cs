using System.Globalization;
using System.Text;
using System.Text.Json;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R4Materiality;

/// <summary>What is run, which files fix its criteria and how its records are judged.</summary>
internal interface ISubject
{
    string Id { get; }

    string File { get; }

    string Tests { get; }

    int Processes { get; }

    string[] Inputs { get; }

    object Policy { get; }

    JsonElement Judge(Func<string, byte[]> read);

    string Summary(JsonElement analysis);
}

/// <summary>Exact-v9 through the new recorder and judge must give back the archived P1B and Materiality Diagnostic 1 results.</summary>
internal sealed class Calibration(Evidence evidence) : ISubject
{
    private const string Archive = "eng/frozen-evidence/ordinary/M10FinalPhysicalReferenceVR2MaterialityDiagnostic1_Attempt5_Artifacts/";
    private const string Trends = "eng/frozen-evidence/ordinary/M10FinalReplacementLongClosurePlan1_P1B_LateWindowTrends.csv";
    private const string P1B = "eng/m10-final-replacement-long-closure-plan1-p1b-contract.json";
    private const double Tolerance = 1e-9;
    private const double SlopeTolerance = 1e-6;

    public string Id => "r4-materiality-calibration63";

    public string File => "exact-v9";

    public string Tests => "ExactV9_*";

    public int Processes => 1;

    public string[] Inputs => [P1B, Archive + "02-p1b-checkpoint-reproduction.csv", Archive + "03-node-if97-inverse-map.csv", Archive + "04-hydraulic-path-counterfactual.csv", Archive + "05-late-window-materiality.csv", Trends];

    public object Policy => new
    {
        subject = "canonical exact-v9",
        purpose = "check recorder and judge against archived results before the candidate runs",
        relative_tolerance = Tolerance,
        slope_relative_tolerance_of_active_trends = SlopeTolerance,
        required = (string[])["both runs complete", "load command at step 2785", "3 checkpoints within the P1B tolerances", "360 node rows", "288 path rows", "16 windows", "25 trend labels", "classification HYDRAULIC-MATERIALITY-CONFIRMED"],
        candidate_executed = false,
    };

    public JsonElement Judge(Func<string, byte[]> read)
    {
        Trajectory background = new(read("run-1/exact-v9-background.jsonl"));
        Trajectory load = new(read("run-1/exact-v9-load.jsonl"));
        bool arrived = background.Arrived(Materiality.BackgroundSeconds) && load.Arrived(Materiality.HoldSeconds);
        Require(arrived, $"Calibration run incomplete: {background.End} {load.End}");
        (NodeResult[] restNodes, PathResult[] restPaths) = Materiality.Compare("background-reference", background.Minutes);
        (NodeResult[] loadNodes, PathResult[] loadPaths) = Materiality.Compare("exact-v9-5-to-6mwe", load.Minutes);
        WindowResult[] windows = Materiality.Late(restPaths, loadPaths);
        PathResult[] paths = [.. restPaths, .. loadPaths];

        int nodes = Match(Csv(Archive + "03-node-if97-inverse-map.csv"), [.. restNodes, .. loadNodes], (old, now) =>
            old[0] == now.Probe && old[1] == Text(now.Step) && old[3] == now.Node && old[4] == now.Phase && Close(now.Pressure / 1e6, old[9]) && now.Resolved && old[12] == now.ReferencePhase && Close(now.ReferencePressure, old[14]));
        int flows = Match(Csv(Archive + "04-hydraulic-path-counterfactual.csv"), paths, (old, now) =>
            old[0] == now.Probe && old[1] == Text(now.Step) && old[3] == now.Path && Close(now.Flow, old[10]) && Close(now.FormulaFlow, old[11]) && Close(now.ReferenceFlow, old[12]) && bool.Parse(old[14]) == now.SignChange);
        int late = Match(Csv(Archive + "05-late-window-materiality.csv"), windows, (old, now) => old[0] == now.Path && old[1] == Text(now.Window) && Close(now.Ratio, old[13]) && old[15] == now.Band);
        TrendResult[] trends = Materiality.Trends(background.Seconds, load.Seconds);
        int labels = Match(Csv(Trends), trends, (old, now) => old[1] == now.Observable && bool.Parse(old[11]) == now.LoadSpecific
            && (!now.LoadSpecific || now.Slopes.Select((s, i) => Math.Abs(s - Number(old[6 + i])) <= SlopeTolerance * Math.Abs(s)).All(ok => ok)));

        JsonElement contract = evidence.Load(P1B);
        JsonElement allowed = contract.GetProperty("CheckpointTolerances");
        int checkpoints = contract.Items("RequiredCheckpoints").Count(point =>
        {
            JsonElement row = load.Seconds.Single(s => Trajectory.Elapsed(s) == point.GetProperty("HoldSeconds").GetInt32());
            double[] v = row.Numbers("Observables");
            bool Near(double value, string name, string tolerance) => Math.Abs(value - point.Number(name)) <= allowed.Number(tolerance);
            return row.GetProperty("LogicalStep").GetInt64() == point.GetProperty("ExpectedLogicalStep").GetInt64() && Near(v[21], "OutputMegawatts", "PowerMegawatts") && Near(v[3], "ThermalMegawatts", "ThermalMegawatts")
                && Near(v[15], "ShaftMegawatts", "PowerMegawatts") && Near(row.Number("FrequencyHz"), "FrequencyHertz", "FrequencyHertz") && Near(v[24], "DispatchAdequacyMegawatts", "PowerMegawatts")
                && Near(v[13], "FlowKilogramsPerSecond", "FlowKilogramsPerSecond") && Near(v[12], "InletPressureMegapascals", "PressureMegapascals");
        });
        string classification = Materiality.Classify(paths, windows, w => w.Band);
        long command = load.Command!.Value.GetProperty("LogicalStep").GetInt64();
        bool pass = checkpoints == 3 && command == contract.GetProperty("ExpectedLoadCommandLogicalStep").GetInt64() && nodes == 360 && flows == 288 && late == 16 && labels == 25 && classification == "HYDRAULIC-MATERIALITY-CONFIRMED";
        return new
        {
            outcome = pass ? "PASS-R4-CALIBRATION" : "R4-CALIBRATION-MISMATCH",
            load_command_step = command,
            checkpoints_matched = checkpoints,
            node_rows_matched = nodes,
            path_rows_matched = flows,
            windows_matched = late,
            trends_matched = labels,
            classification,
            formula_classification = Materiality.Classify(paths, windows, w => w.FormulaBand),
            maximum_flow_minus_formula_kg_s = paths.Max(p => Math.Abs(p.Flow - p.FormulaFlow)),
            ends = new[] { background.End, load.End },
            pump_flow_kg_s = Points(load),
            candidate_executed = false,
        }.ToElement();
    }

    public static object[] Points(Trajectory load) =>
        load.Seconds.Where(s => Trajectory.Elapsed(s) is 0 or 900 or 1800 or 2700 or 3600).Select(s => (object)new { elapsed = Trajectory.Elapsed(s), pump = s.Number("PumpKgS"), output_mwe = s.Numbers("Observables")[21], level = s.Numbers("Observables")[9] }).ToArray();

    private static int Match<T>(string[][] old, T[] now, Func<string[], T, bool> same)
    {
        Require(old.Length == now.Length, $"Archived row count {old.Length} against {now.Length}");
        return old.Zip(now).Count(pair => same(pair.First, pair.Second));
    }

    private string[][] Csv(string path) =>
        Encoding.UTF8.GetString(evidence.Read(path)).Replace("\r", "").Replace("\"", "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(line => line.Split(',')).ToArray();

    private static bool Close(double now, string old) => Math.Abs(now - Number(old)) <= Tolerance * Math.Max(1, Math.Abs(now));

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);

    public string Summary(JsonElement a) =>
        $"load command {a.GetProperty("load_command_step")}; checkpoints {a.GetProperty("checkpoints_matched")}/3; nodes {a.GetProperty("node_rows_matched")}/360; paths {a.GetProperty("path_rows_matched")}/288; windows {a.GetProperty("windows_matched")}/16; trends {a.GetProperty("trends_matched")}/25\n"
        + $"{a.Text("classification")} (formula flow: {a.Text("formula_classification")}); committed minus formula flow {a.Number("maximum_flow_minus_formula_kg_s"):G4} kg/s\n"
        + string.Join('\n', a.Items("pump_flow_kg_s").Select(p => $"{p.GetProperty("elapsed"),5} s pump={p.Number("pump"):F3} MWe={p.Number("output_mwe"):F4} level={p.Number("level"):F4}"))
        + "\n" + string.Join('\n', a.Items("ends").Select(e => e.ToString())) + "\n" + a.Text("outcome");
}

/// <summary>The integrated R3 candidate on the same two trajectories.</summary>
internal sealed class CandidateRecheck : ISubject
{
    private const string CalibrationId = "r4-materiality-calibration63";
    public static readonly (string Name, double Limit)[] Limits =
        [("TransferMismatchKgS", 1e-8), ("StageOwnershipW", 1e-3), ("MassClosureKg", 1e-6), ("EnergyClosureJ", 1e-2), ("BalanceMassKgS", 1e-8), ("BalancePowerW", 1e-3)];
    private static readonly string[] Counters = ["RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps"];

    public string Id => "r4-materiality-recheck64";

    public string File => "candidate";

    public string Tests => "Candidate_*";

    public int Processes => 2;

    public string[] Inputs =>
    [
        $"eng/{CalibrationId}-contract.json", $"eng/{CalibrationId}-returned.json", $"eng/frozen-evidence/{CalibrationId}/manifest.json",
        "eng/r3-confirmed-candidate-review62-decision.json", "eng/contracts/r4-materiality-calibration63.md",
    ];

    public object Policy => new
    {
        subject = "CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine",
        trajectory = "600 s at 5 MWe; preparation up to 60 s, one megawatt of load, 3600 s of observation; 10 ms steps",
        stop = "first protection trip, open breaker, hydraulic non-convergence, hydraulic rollback, runtime rejection or preparation timeout",
        every_step_limits = Limits.Select(l => new { quantity = l.Name, maximum = l.Limit }).ToArray(),
        zero_counters = Counters,
        moisture_drain = "above zero",
        bands = new { confirmed = Materiality.Confirmed, not_excluded = Materiality.NotExcluded, flow_floor_kg_s = Materiality.FlowFloor, windows = Materiality.Windows, persistent = Materiality.Persistent },
        outcomes = (string[])["R4-PASS-PENDING-REVIEW", "R4-NUMERICAL-FLOOR-REVIEW", "R4-MATERIALITY-BLOCKING", "R4-REFERENCE-GAP", "R4-TRAJECTORY-BLOCKING"],
        reported_only = "load command step, pump flow, 25 slow trends and difference from exact-v9",
        processes = Processes,
        attempts = 1,
        production_default_change = false,
        r4_passed_before_review = false,
    };

    /// <summary>The order matters: a run that did not arrive cannot be judged on its pressures.</summary>
    public static string Decide(bool identical, bool arrived, bool withinLimits, string published, string formula, string upper) =>
        !identical || !arrived || !withinLimits ? "R4-TRAJECTORY-BLOCKING"
        : published == "REFERENCE-INVERSION-GAP" ? "R4-REFERENCE-GAP"
        : published == "HYDRAULIC-MATERIALITY-NOT-DEMONSTRATED" && upper == published ? "R4-PASS-PENDING-REVIEW"
        : formula == "HYDRAULIC-MATERIALITY-NOT-DEMONSTRATED" ? "R4-NUMERICAL-FLOOR-REVIEW"
        : "R4-MATERIALITY-BLOCKING";

    public static string[] Violations(JsonElement end) =>
    [
        .. Limits.Where(l => !(end.GetProperty("Maxima").GetProperty(l.Name) is { ValueKind: JsonValueKind.Number } value && value.GetDouble() <= l.Limit)).Select(l => l.Name),
        .. Counters.Where(c => end.Number(c) != 0),
        .. end.GetProperty("MinimumMoistureDrainKgS") is { ValueKind: JsonValueKind.Number } drain && drain.GetDouble() > 0 ? Array.Empty<string>() : ["MoistureDrain"],
    ];

    public JsonElement Judge(Func<string, byte[]> read)
    {
        Trajectory background = new(read("run-1/candidate-background.jsonl"));
        Trajectory load = new(read("run-1/candidate-load.jsonl"));
        bool identical = new[] { "background", "load" }.All(part => read($"run-1/candidate-{part}.jsonl").SequenceEqual(read($"run-2/candidate-{part}.jsonl")));
        bool arrived = background.Arrived(Materiality.BackgroundSeconds) && load.Arrived(Materiality.HoldSeconds);
        string[] violations = [.. Violations(background.End).Select(v => "background " + v), .. Violations(load.End).Select(v => "load " + v)];
        PathResult[] rest = Materiality.Compare("background", background.Minutes).Paths;
        PathResult[] raised = Materiality.Compare("load", load.Minutes).Paths;
        PathResult[] paths = [.. rest, .. raised];
        WindowResult[] windows = arrived ? Materiality.Late(rest, raised) : [];
        string Class(Func<WindowResult, string> band) => arrived ? Materiality.Classify(paths, windows, band) : "NOT-EVALUATED";
        TrendResult[] trends = arrived ? Materiality.Trends(background.Seconds, load.Seconds) : [];
        return new
        {
            outcome = Decide(identical, arrived, violations.Length == 0, Class(w => w.Band), Class(w => w.FormulaBand), Class(w => w.UpperBand)),
            processes_identical = identical,
            arrived,
            limit_violations = violations,
            classification = Class(w => w.Band),
            formula_classification = Class(w => w.FormulaBand),
            upper_classification = Class(w => w.UpperBand),
            unresolved_paths = paths.Count(p => !p.Resolved),
            sign_changes = paths.Count(p => p.SignChange),
            windows = windows.Where(w => double.IsFinite(w.Ratio)).ToArray(),
            load_command_step = load.Command?.GetProperty("LogicalStep").GetInt64(),
            points = Calibration.Points(load),
            active_trends = trends.Where(t => t.LoadSpecific).Select(t => t.Observable).ToArray(),
            ends = new[] { background.End, load.End },
            r4_passed_before_review = false,
            production_default_changed = false,
        }.ToElement();
    }

    public string Summary(JsonElement a) =>
        string.Join('\n', a.Items("windows").Select(w => $"{w.Text("Path"),-15}{w.GetProperty("Window")} flow={w.Number("ProductionMean"):F4} if97={w.Number("ReferenceMean"):F4} shift={w.Number("Shift"):G4} scale={w.Number("Scale"):G4} ratio={w.Number("Ratio"):G4} {w.Text("Band")} upper={w.Text("UpperBand")}"))
        + "\n" + string.Join('\n', a.Items("points").Select(p => $"{p.GetProperty("elapsed"),5} s pump={p.Number("pump"):F3} MWe={p.Number("output_mwe"):F4} level={p.Number("level"):F4}"))
        + $"\nactive trends {a.Items("active_trends").Length}/25; violations {string.Join(' ', a.Items("limit_violations"))}; identical={a.Flag("processes_identical")} arrived={a.Flag("arrived")}\n{string.Join('\n', a.Items("ends"))}\n{a.Text("classification")}\n{a.Text("outcome")}";
}
