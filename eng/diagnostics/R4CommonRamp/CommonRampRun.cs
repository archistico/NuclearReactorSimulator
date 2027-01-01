using System.Text.Json;
using System.Text.Json.Nodes;
using R3Protocol;
using R4FineLoad;
using R4Materiality;
using static R3Protocol.Evidence;

namespace R4CommonRamp;

/// <summary>Trial 110 with the load command of document 116: ten presses at once, then one common ramp. Judge and limits are those of trial 110.</summary>
internal sealed class CommonRampRun : ISubject
{
    private const string Previous = "r4-materiality-recheck110";
    private const string Trajectory = "600 s at 5 MWe; ten load presses of 0.1 MWe at once, then the common ramp of load and reactor at 0.2 MWe a minute; 3600 s of observation after the requested load has reached 6 MWe; 10 ms steps";
    private readonly FineLoadRun judge = new();

    public string Id => "r4-materiality-recheck120";

    public string File => judge.File;

    public string Tests => judge.Tests;

    public int Processes => judge.Processes;

    public string[] Inputs =>
    [
        .. judge.Inputs, $"eng/{Previous}-contract.json", $"eng/{Previous}-returned.json", "eng/contracts/r6-phase-b117.md",
        "eng/r3-confirmed-candidate-qualification119-contract.json", "eng/r3-confirmed-candidate-qualification119-returned.json",
        .. new[] { "CommonRampRun.cs", "Program.cs", "R4CommonRamp.csproj" }.Select(file => "eng/diagnostics/R4CommonRamp/" + file),
    ];

    public object Policy
    {
        get
        {
            JsonObject policy = JsonSerializer.SerializeToNode(judge.Policy)!.AsObject();
            policy["trajectory"] = Trajectory;
            return policy;
        }
    }

    public JsonElement Judge(Func<string, byte[]> read) => judge.Judge(read);

    public string Summary(JsonElement a) => judge.Summary(a);

    /// <summary>Known answer: the judge gives back the whole analysis of trial 110.</summary>
    public static string Rehearse(Evidence evidence)
    {
        Dictionary<string, byte[]> frozen = evidence.Frozen(Previous);
        string? drift = JsonExtensions.Difference(new CommonRampRun().Judge(name => frozen[name]), Parse(frozen["06-analysis.json"]));
        Require(drift is null, "Rehearsal on trial 110: " + drift);
        return "PASS-R4-120-REHEARSAL trial 110 reproduced";
    }

    /// <summary>Everything that can be checked without starting the plant.</summary>
    public static string Ready(Evidence evidence)
    {
        CommonRampRun subject = new();
        JsonObject policy = JsonNode.Parse(evidence.Authenticate(subject.Id, false).GetProperty("policy").GetRawText())!.AsObject();
        JsonElement previous = evidence.Load($"eng/{Previous}-contract.json").GetProperty("policy");
        policy["trajectory"] = previous.Text("trajectory");
        Require(JsonExtensions.Difference(policy.ToElement(), previous) is null, "Policy differs from trial 110 beyond the load command");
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
        return "PASS-READY contract, limits of trial 110, unused attempt and builds; plant not started";
    }
}
