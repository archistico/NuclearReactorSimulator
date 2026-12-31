using System.Text.Json;
using R3Protocol;
using R4Materiality;
using R4Recheck;
using static R3Protocol.Evidence;

namespace R4ThirdRun;

/// <summary>Trial 64 repeated after the liquid repair of the C4 closure and the new R3 point: same trajectory, judge, limits and stops, under a new identity.</summary>
internal sealed class ThirdRun : ISubject
{
    private const string First = "r4-materiality-recheck64";
    private readonly CorrectedRecheck judge = new();

    public string Id => "r4-materiality-recheck74";

    public string File => judge.File;

    public string Tests => judge.Tests;

    public int Processes => judge.Processes;

    public string[] Inputs =>
    [
        .. judge.Inputs, $"eng/{First}-contract.json", $"eng/{First}-returned.json", $"eng/contracts/{First}-review.md",
        "eng/r4-materiality-recheck68-contract.json", "eng/r4-materiality-recheck68-returned.json", "eng/contracts/r4-materiality-recheck68-review.md",
        "eng/contracts/c4-liquid-seam-repair70.md", "eng/frozen-evidence/c4-liquid-seam-repair70/result.txt", "eng/frozen-evidence/r3-seam-equilibrium71/point.json",
        "eng/r3-confirmed-candidate-qualification72-contract.json", "eng/r3-confirmed-candidate-qualification72-returned.json",
        .. new[] { "Program.cs", "R4ThirdRun.csproj", "ThirdRun.cs" }.Select(file => "eng/diagnostics/R4ThirdRun/" + file),
    ];

    /// <summary>Exactly the policy of trial 64: only the closure under test has changed.</summary>
    public object Policy => judge.Policy;

    public JsonElement Judge(Func<string, byte[]> read) => judge.Judge(read);

    public string Summary(JsonElement analysis) => judge.Summary(analysis);

    /// <summary>
    /// The whole judge on a complete hour with a known answer: the archived Exact-V9 calibration, presented as if it were the
    /// candidate. It must accept the trajectory, dry steam included, and block on the known pressure error.
    /// </summary>
    public static string Rehearse(Evidence evidence)
    {
        Dictionary<string, byte[]> frozen = evidence.Frozen("r4-materiality-calibration63");
        ThirdRun subject = new();
        JsonElement analysis = subject.Judge(name => frozen["run-1/exact-v9-" + (name.EndsWith("background.jsonl", StringComparison.Ordinal) ? "background.jsonl" : "load.jsonl")]);
        Require(analysis.Flag("arrived") && analysis.Items("limit_violations").Length == 0 && analysis.Items("windows").Length == 16
            && analysis.Text("classification") == "HYDRAULIC-MATERIALITY-CONFIRMED" && analysis.Text("outcome") == "R4-MATERIALITY-BLOCKING", "Rehearsal on Exact-V9: " + analysis.Text("outcome"));
        Require(subject.Summary(analysis).Length > 0, "Empty summary");
        return "PASS-REHEARSAL exact-v9 complete hour: R4-MATERIALITY-BLOCKING as known";
    }

    /// <summary>Everything that can be checked without starting the plant.</summary>
    public static string Ready(Evidence evidence)
    {
        ThirdRun subject = new();
        JsonElement contract = evidence.Authenticate(subject.Id, false);
        Require(JsonExtensions.Difference(contract.GetProperty("policy"), evidence.Load($"eng/{First}-contract.json").GetProperty("policy")) is null, "Policy differs from trial 64");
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
        return "PASS-READY contract, policy of trial 64, unused attempt and builds; plant not started";
    }
}
