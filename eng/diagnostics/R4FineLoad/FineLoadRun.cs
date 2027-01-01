using System.Text.Json;
using System.Text.Json.Nodes;
using R3Protocol;
using R4Materiality;
using static R3Protocol.Evidence;

namespace R4FineLoad;

/// <summary>
/// Trial 105 on the candidate whose governor follows the requested power, with ten load commands of 0.1 MWe. One rule approved before the run
/// is added: the generator never leaves the stable side of the synchronising curve. The pump rule also covers the ramp.
/// </summary>
internal sealed class FineLoadRun : ISubject
{
    private const string Previous = "r4-materiality-recheck105";
    private const double PhaseLimit = Math.PI / 2;
    private const double PumpLow = 95;
    private const double PumpHigh = 105;
    private const int PhaseLead = 23;
    private const string Trajectory = "600 s at 5 MWe; ten load commands of 0.1 MWe, each after the reactor has reached its thermal target (up to 60 s) and 60 s apart; 3600 s of observation after the last; 10 ms steps";
    private readonly R4FourthRun.FourthRun judge = new();

    public string Id => "r4-materiality-recheck110";

    public string File => judge.File;

    public string Tests => judge.Tests;

    public int Processes => judge.Processes;

    public string[] Inputs =>
    [
        .. judge.Inputs, $"eng/{Previous}-contract.json", $"eng/{Previous}-returned.json", "eng/contracts/p4-load-control-design108.md",
        "eng/r3-confirmed-candidate-qualification109-contract.json", "eng/r3-confirmed-candidate-qualification109-returned.json",
        .. new[] { "FineLoadRun.cs", "Program.cs", "R4FineLoad.csproj" }.Select(file => "eng/diagnostics/R4FineLoad/" + file),
    ];

    public object Policy
    {
        get
        {
            JsonObject policy = JsonSerializer.SerializeToNode(judge.Policy)!.AsObject();
            policy["trajectory"] = Trajectory;
            policy["synchronism"] = new JsonObject { ["maximum_absolute_phase_radians"] = PhaseLimit, ["when"] = "every step of both trajectories", ["outcome"] = "R4-SYNCHRONISM-BLOCKING" };
            policy["pump_stability_during_ramp"] = new JsonObject { ["low_kg_s"] = PumpLow, ["high_kg_s"] = PumpHigh };
            return policy;
        }
    }

    public JsonElement Judge(Func<string, byte[]> read) =>
        Apply(judge.Judge(read), ParseLines(read("run-1/candidate-background.jsonl")), ParseLines(read("run-1/candidate-load.jsonl")));

    /// <summary>The order matters: a stopped or unresolved run keeps its own outcome.</summary>
    private static JsonElement Apply(JsonElement analysis, JsonElement[] background, JsonElement[] load)
    {
        double phase = Math.Max(Phase(background), Phase(load));
        double[] ramp = [.. load.Where(l => l.Text("Kind") == "ramp").Select(l => l.Number("PumpKgS"))];
        bool inStep = phase < PhaseLimit, rampSteady = ramp.All(flow => flow is >= PumpLow and <= PumpHigh);
        string outcome = analysis.Text("outcome");
        JsonObject result = JsonNode.Parse(analysis.GetRawText())!.AsObject();
        result["synchronism"] = new JsonObject { ["maximum_absolute_phase_radians"] = phase, ["kept"] = inStep };
        result["ramp_pump"] = new JsonObject { ["seconds"] = ramp.Length, ["low_kg_s"] = ramp.DefaultIfEmpty(0).Min(), ["high_kg_s"] = ramp.DefaultIfEmpty(0).Max(), ["steady"] = rampSteady };
        result["outcome"] = outcome is "R4-TRAJECTORY-BLOCKING" or "R4-REFERENCE-GAP" ? outcome
            : !inStep ? "R4-SYNCHRONISM-BLOCKING"
            : !rampSteady ? "R4-STABILITY-BLOCKING"
            : outcome;
        return result.ToElement();
    }

    /// <summary>The closing line has the extreme of every step; the older records only have one phase each second.</summary>
    private static double Phase(JsonElement[] lines)
    {
        double seconds = lines.Where(l => l.Text("Kind") is "second" or "ramp" or "preparation").Select(l => Math.Abs(l.Items("Observables")[PhaseLead].GetDouble())).DefaultIfEmpty(0).Max();
        return lines[^1].TryGetProperty("MaximumPhaseRadians", out JsonElement every) ? Math.Max(seconds, every.GetDouble()) : seconds;
    }

    public string Summary(JsonElement a) => judge.Summary(a) + $"\nsynchronism {a.GetProperty("synchronism")}\nramp pump {a.GetProperty("ramp_pump")}\n{a.Text("outcome")}";

    /// <summary>Known answers: trial 105 passed every older rule and lost synchronism; then the order of the outcomes.</summary>
    public static string Rehearse(Evidence evidence)
    {
        Dictionary<string, byte[]> frozen = evidence.Frozen(Previous);
        JsonElement previous = new FineLoadRun().Judge(name => frozen[name]), archived = Parse(frozen["06-analysis.json"]);
        Require(archived.Text("outcome") == "R4-PASS-PENDING-REVIEW" && previous.Text("outcome") == "R4-SYNCHRONISM-BLOCKING", "Rehearsal on trial 105: " + previous.Text("outcome"));
        JsonObject rest = JsonNode.Parse(previous.GetRawText())!.AsObject();
        Require(rest.Remove("synchronism") && rest.Remove("ramp_pump"), "Missing added results");
        rest["outcome"] = archived.Text("outcome");
        Require(JsonExtensions.Difference(rest.ToElement(), archived) is null, "The older rules differ from trial 105");

        const string Pass = "R4-PASS-PENDING-REVIEW";
        (string Expected, string Before, double Phase, double EveryStep, double Ramp)[] cases =
        [
            (Pass, Pass, 0.4, 0.5, 100), (Pass, Pass, 1.0, 1.57, 105), ("R4-SYNCHRONISM-BLOCKING", Pass, 0.4, 1.58, 100), ("R4-SYNCHRONISM-BLOCKING", Pass, -1.6, 0.5, 100),
            ("R4-STABILITY-BLOCKING", Pass, 0.4, 0.5, 105.1), ("R4-STABILITY-BLOCKING", Pass, 0.4, 0.5, 94.9), ("R4-SYNCHRONISM-BLOCKING", "R4-MATERIALITY-BLOCKING", 0.4, 3.0, 100),
            ("R4-MATERIALITY-BLOCKING", "R4-MATERIALITY-BLOCKING", 0.4, 0.5, 100), ("R4-TRAJECTORY-BLOCKING", "R4-TRAJECTORY-BLOCKING", 0.4, 3.0, 100), ("R4-REFERENCE-GAP", "R4-REFERENCE-GAP", 0.4, 3.0, 100),
        ];
        foreach (var item in cases)
        {
            double[] observables = new double[25];
            observables[PhaseLead] = item.Phase;
            JsonElement quiet = new { Kind = "end", MaximumPhaseRadians = 0.0 }.ToElement();
            string observed = Apply(new { outcome = item.Before }.ToElement(), [quiet], [new { Kind = "ramp", PumpKgS = item.Ramp, Observables = observables }.ToElement(), new { Kind = "end", MaximumPhaseRadians = item.EveryStep }.ToElement()]).Text("outcome");
            Require(observed == item.Expected, $"Synchronism fixture: {observed} instead of {item.Expected}");
        }

        return $"PASS-R4-110-REHEARSAL trial 105 keeps its older results and fails the new rule; {cases.Length} cases";
    }

    /// <summary>Everything that can be checked without starting the plant.</summary>
    public static string Ready(Evidence evidence)
    {
        FineLoadRun subject = new();
        JsonObject policy = JsonNode.Parse(evidence.Authenticate(subject.Id, false).GetProperty("policy").GetRawText())!.AsObject();
        JsonElement previous = evidence.Load($"eng/{Previous}-contract.json").GetProperty("policy");
        Require(policy.Remove("synchronism") && policy.Remove("pump_stability_during_ramp"), "Missing approved rule");
        policy["trajectory"] = previous.Text("trajectory");
        Require(JsonExtensions.Difference(policy.ToElement(), previous) is null, "Policy differs from trial 105 beyond the approved rules");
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
