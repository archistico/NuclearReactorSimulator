using System.Text.Json;
using System.Text.Json.Nodes;
using R3Protocol;
using R4Materiality;
using R4Recheck;
using static R3Protocol.Evidence;

namespace R4FourthRun;

/// <summary>
/// Trial 74 on the candidate with the repaired recirculation. Two rules approved before the run are added: where a flow changes by less than one
/// percent the pressure effect is compared with the flow itself, and the main pump must stay steady after the load command.
/// </summary>
internal sealed class FourthRun : ISubject
{
    private const string First = "r4-materiality-recheck64";
    private const double SmallChange = 0.01;
    private const double SteadyLimit = 0.01;
    private const double PumpLow = 95;
    private const double PumpHigh = 105;
    private const double FinalRange = 0.5;
    private const int FinalSeconds = 1_800;
    private readonly CorrectedRecheck judge = new();

    public string Id => "r4-materiality-recheck105";

    public string File => judge.File;

    public string Tests => judge.Tests;

    public int Processes => judge.Processes;

    public string[] Inputs =>
    [
        .. judge.Inputs, $"eng/{First}-contract.json", $"eng/{First}-returned.json",
        "eng/r4-materiality-recheck74-contract.json", "eng/r4-materiality-recheck74-returned.json", "eng/r4-materiality-judgement76-contract.json", "eng/r4-materiality-judgement76-returned.json",
        "eng/contracts/r3-confirmed-candidate-review104.md", "eng/r3-confirmed-candidate-qualification104-contract.json", "eng/r3-confirmed-candidate-qualification104-returned.json",
        "eng/diagnostics/R4Judgement76/IapwsIf97Reference.cs", .. new[] { "FourthRun.cs", "Program.cs", "R4FourthRun.csproj" }.Select(file => "eng/diagnostics/R4FourthRun/" + file),
    ];

    /// <summary>The policy of trial 64 with the approved additions; nothing else differs.</summary>
    public object Policy
    {
        get
        {
            JsonObject policy = JsonSerializer.SerializeToNode(judge.Policy)!.AsObject();
            policy["reference_search"] = "IF97 mixture search to the saturation boundary, as in judgement 76";
            policy["steady_flow_rule"] = new JsonObject { ["applies_below_relative_change"] = SmallChange, ["maximum_effect_relative_to_flow"] = SteadyLimit, ["original_ratio"] = "reported for every window" };
            policy["pump_stability"] = new JsonObject { ["low_kg_s"] = PumpLow, ["high_kg_s"] = PumpHigh, ["final_seconds"] = FinalSeconds, ["final_range_kg_s"] = FinalRange };
            policy["added_outcome"] = "R4-STABILITY-BLOCKING";
            return policy;
        }
    }

    public JsonElement Judge(Func<string, byte[]> read)
    {
        JsonElement original = judge.Judge(read);
        Trajectory load = new(read("run-1/candidate-load.jsonl"));
        return Apply(original, [.. load.Seconds.Select(s => (Trajectory.Elapsed(s), s.Number("PumpKgS")))]);
    }

    private static JsonElement Apply(JsonElement original, (int Elapsed, double Flow)[] pump)
    {
        bool arrived = original.Flag("arrived");
        WindowResult[] windows = original.GetProperty("windows").Deserialize<WindowResult[]>()!.Select(Rescale).ToArray();
        string Class(string source, Func<WindowResult, string> band) =>
            !arrived || original.Text(source) == "REFERENCE-INVERSION-GAP" ? original.Text(source) : Materiality.Classify([], windows, band);
        string published = Class("classification", w => w.Band), formula = Class("formula_classification", w => w.FormulaBand), upper = Class("upper_classification", w => w.UpperBand);
        double[] all = [.. pump.Select(p => p.Flow)], last = [.. pump.Where(p => p.Elapsed >= Materiality.HoldSeconds - FinalSeconds).Select(p => p.Flow)];
        double low = all.DefaultIfEmpty(0).Min(), high = all.DefaultIfEmpty(0).Max(), range = last.Length == 0 ? -1 : last.Max() - last.Min();
        bool steady = last.Length > 0 && low >= PumpLow && high <= PumpHigh && range <= FinalRange;
        string outcome = CandidateRecheck.Decide(original.Flag("processes_identical"), arrived, original.Items("limit_violations").Length == 0, published, formula, upper);
        JsonObject result = JsonNode.Parse(original.GetRawText())!.AsObject();
        result["original_rule"] = new JsonObject { ["outcome"] = original.Text("outcome"), ["classification"] = original.Text("classification") };
        result["classification"] = published;
        result["formula_classification"] = formula;
        result["upper_classification"] = upper;
        result["steady_windows"] = new JsonArray([.. windows.Select(w => (JsonNode)new JsonObject { ["path"] = w.Path, ["window"] = w.Window, ["small_change"] = Small(w), ["effect_relative_to_flow"] = w.Shift / Math.Abs(w.ProductionMean), ["band"] = w.Band, ["upper_band"] = w.UpperBand })]);
        result["pump_stability"] = new JsonObject { ["low_kg_s"] = low, ["high_kg_s"] = high, ["final_range_kg_s"] = range, ["steady"] = steady };
        result["outcome"] = outcome is "R4-TRAJECTORY-BLOCKING" or "R4-REFERENCE-GAP" || steady ? outcome : "R4-STABILITY-BLOCKING";
        return result.ToElement();
    }

    /// <summary>The recorded scale is the larger of 0.01 kg/s and the flow change, and every flow here is far above 1 kg/s.</summary>
    private static bool Small(WindowResult w) => w.Scale < SmallChange * Math.Abs(w.ProductionMean);

    private static WindowResult Rescale(WindowResult w)
    {
        if (!Small(w))
        {
            return w;
        }

        double allowed = SteadyLimit * Math.Abs(w.ProductionMean);
        string Band(double effect) => w.SignChange ? "CONFIRMED" : effect >= allowed ? "NOT-EXCLUDED" : "NOT-DEMONSTRATED";
        return w with { Band = Band(w.Shift), FormulaBand = Band(w.FormulaShift), UpperBand = Band(w.Shift + Materiality.FlowFloor) };
    }

    public string Summary(JsonElement a) =>
        judge.Summary(a) + "\n" + string.Join('\n', a.Items("steady_windows").Select(w => $"{w.Text("path"),-15}{w.GetProperty("window")} small change={w.Flag("small_change")} effect={w.Number("effect_relative_to_flow"):P3} of flow {w.Text("band")} upper={w.Text("upper_band")}"))
        + $"\noriginal rule alone: {a.GetProperty("original_rule")}\npump after command {a.GetProperty("pump_stability")}\n{a.Text("outcome")}";

    public static string Fixtures()
    {
        const string Pass = "R4-PASS-PENDING-REVIEW", Blocking = "R4-MATERIALITY-BLOCKING", Unsteady = "R4-STABILITY-BLOCKING";
        static double Flat(int second) => 100.05;
        (string Expected, string Name, double Shift, double Formula, double Scale, int Bad, bool Sign, string Class, bool Arrived, Func<int, double> Pump)[] cases =
        [
            (Pass, "steady flow with the old effect", 0.5, 0.5, 0.03, 4, false, "", true, Flat),
            (Blocking, "steady flow with an effect above one percent", 1.2, 1.2, 0.03, 4, false, "", true, Flat),
            (Blocking, "three bad windows", 1.2, 1.2, 0.03, 3, false, "", true, Flat),
            (Pass, "two bad windows", 1.2, 1.2, 0.03, 2, false, "", true, Flat),
            (Blocking, "reversed driving pressure", 0.001, 0.001, 0.03, 4, true, "", true, Flat),
            ("R4-NUMERICAL-FLOOR-REVIEW", "only the solver tolerance", 0.995, 0.995, 0.03, 4, false, "", true, Flat),
            (Blocking, "original rule above one percent of change", 0.2, 0.2, 1.5, 4, false, "", true, Flat),
            (Pass, "original rule met", 0.1, 0.1, 1.5, 4, false, "", true, Flat),
            (Unsteady, "one second above 105", 0.5, 0.5, 0.03, 4, false, "", true, s => s == 700 ? 105.1 : 100),
            (Unsteady, "one second below 95", 0.5, 0.5, 0.03, 4, false, "", true, s => s == 700 ? 94.9 : 100),
            (Unsteady, "slow final drift", 0.5, 0.5, 0.03, 4, false, "", true, s => 99 + (s * 0.51 / 1800)),
            (Pass, "slower final drift", 0.5, 0.5, 0.03, 4, false, "", true, s => 99 + (s * 0.49 / 1800)),
            (Pass, "early settling", 0.5, 0.5, 0.03, 4, false, "", true, s => s < 1800 ? 98 : 100),
            ("R4-REFERENCE-GAP", "unresolved reference", 0.5, 0.5, 0.03, 4, false, "REFERENCE-INVERSION-GAP", true, Flat),
            ("R4-TRAJECTORY-BLOCKING", "stopped run", 0.5, 0.5, 0.03, 4, false, "NOT-EVALUATED", false, s => 150),
        ];
        foreach (var item in cases)
        {
            WindowResult[] windows = [.. Materiality.Paths.SelectMany(path => Enumerable.Range(1, Materiality.Windows).Select(index =>
            {
                bool bad = path == "CHANNEL" && index <= item.Bad;
                double shift = bad ? item.Shift : 0, formula = bad ? item.Formula : 0, scale = path == "CHANNEL" ? item.Scale : 0.03;
                string Old(double effect) => effect / scale >= 1 ? "CONFIRMED" : effect / scale >= 0.1 ? "NOT-EXCLUDED" : "NOT-DEMONSTRATED";
                return new WindowResult(path, index, 100, 100, 100 + shift, shift, formula, scale, shift / scale, bad && item.Sign, Old(shift), Old(formula), Old(shift + 0.01));
            }))];
            string old = item.Class.Length == 0 ? "ORIGINAL" : item.Class;
            JsonElement analysis = new { outcome = "ORIGINAL", processes_identical = true, arrived = item.Arrived, limit_violations = Array.Empty<string>(), classification = old, formula_classification = old, upper_classification = old, windows = item.Arrived ? windows : [] }.ToElement();
            string observed = Apply(analysis, [.. Enumerable.Range(0, Materiality.HoldSeconds + 1).Select(s => (s, item.Pump(s)))]).Text("outcome");
            Require(observed == item.Expected, $"Fixture '{item.Name}': {observed} instead of {item.Expected}");
        }

        return $"PASS-R4-105-FIXTURES {cases.Length} cases";
    }

    /// <summary>The whole judge on two complete hours with known answers: Exact-V9 and the candidate that still drifted.</summary>
    public static string Rehearse(Evidence evidence)
    {
        FourthRun subject = new();
        Dictionary<string, byte[]> exact = evidence.Frozen("r4-materiality-calibration63"), drifting = evidence.Frozen("r4-materiality-recheck74");
        JsonElement first = subject.Judge(name => exact["run-1/exact-v9-" + (name.EndsWith("background.jsonl", StringComparison.Ordinal) ? "background.jsonl" : "load.jsonl")]);
        Require(first.Flag("arrived") && first.Text("classification") == "HYDRAULIC-MATERIALITY-CONFIRMED" && first.Text("outcome") == "R4-STABILITY-BLOCKING", "Rehearsal on Exact-V9: " + first.Text("outcome"));
        JsonElement second = subject.Judge(name => drifting[name]), judged = Parse(evidence.Frozen("r4-materiality-judgement76")["analysis.json"]).GetProperty("judged");
        Require(JsonExtensions.Difference(second.GetProperty("windows"), judged.GetProperty("windows")) is null && second.GetProperty("original_rule").Text("outcome") == judged.Text("outcome"), "The original rule differs from judgement 76");
        Require(second.Text("classification") == "HYDRAULIC-MATERIALITY-NOT-DEMONSTRATED" && second.Text("outcome") == "R4-STABILITY-BLOCKING", "Rehearsal on trial 74: " + second.Text("outcome"));
        Require(subject.Summary(second).Length > 0, "Empty summary");
        return "PASS-REHEARSAL exact-v9: confirmed effect and unsteady pump; trial 74: windows of judgement 76 and unsteady pump";
    }

    /// <summary>Everything that can be checked without starting the plant.</summary>
    public static string Ready(Evidence evidence)
    {
        FourthRun subject = new();
        JsonObject policy = JsonNode.Parse(evidence.Authenticate(subject.Id, false).GetProperty("policy").GetRawText())!.AsObject();
        foreach (string added in new[] { "reference_search", "steady_flow_rule", "pump_stability", "added_outcome" })
        {
            Require(policy.Remove(added), "Missing approved rule " + added);
        }

        Require(JsonExtensions.Difference(policy.ToElement(), evidence.Load($"eng/{First}-contract.json").GetProperty("policy")) is null, "Policy differs from trial 64 beyond the approved rules");
        Require(!evidence.Exists("artifacts/" + subject.Id), "The single attempt has already been used");
        const string Tested = "tests/NuclearReactorSimulator.Application.Tests/bin/Release/net10.0/";
        foreach (string project in new[] { "Application", "Domain", "Simulation" })
        {
            string file = $"NuclearReactorSimulator.{project}.dll";
            Require(Digest(evidence.Read(Tested + file)) == Digest(evidence.Read($"src/NuclearReactorSimulator.{project}/bin/Release/net10.0/{file}")), "Test folder holds another build of " + file);
        }

        DateTime newest = new[] { "src", "tests" }.SelectMany(tree => Directory.EnumerateFiles(Path.Combine(evidence.Root, tree), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Replace('\\', '/').Split('/').Any(part => part is "bin" or "obj")).Max(System.IO.File.GetLastWriteTimeUtc);
        Require(System.IO.File.GetLastWriteTimeUtc(Path.Combine(evidence.Root, Tested, "NuclearReactorSimulator.Application.Tests.dll")) >= newest, "Sources newer than the build");
        return "PASS-READY contract, approved rules only, unused attempt and builds; plant not started";
    }
}
