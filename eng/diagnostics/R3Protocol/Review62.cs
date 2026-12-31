using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>
/// Review of the evidence returned by qualification 61. It reads the frozen records with its own limits and compares them
/// with evidence written by other programs; no plant step is executed.
/// </summary>
internal static class Review62
{
    private const string Qualification = "r3-confirmed-candidate-qualification61";
    private const string Folder = "eng/frozen-evidence/r3-confirmed-candidate-review62";
    private const string Decision = "eng/r3-confirmed-candidate-review62-decision.json";
    private const string Factory = "src/NuclearReactorSimulator.Application/Scenarios/Training/DesktopSustainedGenerationInitialConditionFactory.cs";
    private const string Method = "CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine";
    private const string Inherited = "eng/m10-final-vr2-r3-short-exact-v9-equivalent-shadow-composition-requalification2-contract.json";
    private const int Steps = 12_000;
    private const int IdentitySteps = 128;
    private static readonly string[] HistoricalBaselines =
    [
        "eng/frozen-evidence/ordinary/M10FinalVR2_R3_FailureDiagnostic1_ReturnedArtifacts/02-shadow-baseline-equivalence.csv",
        "eng/frozen-evidence/ordinary/M10FinalVR2_R3_Requalification2_FailureArtifacts/02-shadow-baseline-equivalence.csv",
    ];

    public static string Run(Evidence evidence, string stage)
    {
        byte[] decision = Json(Decide(evidence));
        if (stage == "record")
        {
            evidence.WriteNew(Decision, decision);
        }
        else
        {
            Require(stage == "review", "Unknown stage: " + stage);
            Require(evidence.Read(Decision).SequenceEqual(decision), "Decision drift");
        }

        JsonElement result = Parse(decision);
        return string.Join('\n', result.Items("checks").Select(c => $"PASS {c.Text("check")}: {c.Text("observed")}")) + $"\n{result.Text("decision")}\nzero runtime steps";
    }

    private static object Decide(Evidence evidence)
    {
        List<object> checks = [];
        void Check(bool condition, string check, string observed)
        {
            Require(condition, $"Review blocked by {check}: {observed}");
            checks.Add(new { check, observed });
        }

        Require(new Qualification61(evidence).Run("review").Contains("PASS-R3-QUALIFICATION-PENDING-REVIEW"), "Qualification outcome");
        Dictionary<string, byte[]> frozen = evidence.Frozen(Qualification);
        Check(true, "provenance", $"contract, trees, inputs and {frozen.Count} frozen files authentic; recorded judgement reproduced");

        JsonElement[] steps = ParseLines(frozen["run-1/04-candidate-health.jsonl"]);
        int violating = steps.Count(s => !Within(s));
        Check(steps.Length == Steps && violating == 0, "limits read independently", $"{steps.Length} steps, {violating} violations");

        JsonElement[] probe = ParseLines(evidence.Frozen("r3-repaired-long-probe58")["batch-001/03-measurements.jsonl"]).Where(l => l.TryGetProperty("Step", out _)).ToArray();
        string[] shared = ["PumpKgS", "DrumLevel", "Governor", "MoistureDrainKgS", "TransferMismatchKgS", "StageOwnershipW", "MassClosureKg", "EnergyClosureJ", "BalanceMassKgS", "BalancePowerW"];
        int equal = probe.Count(p => shared.All(name => p.Number(name).Equals(steps[p.GetProperty("Step").GetInt32() - 1].Number(name))));
        // The probe reads generator watts divided by a million, the gate the published megawatts: the last digit may round differently.
        int power = probe.Count(p => Math.Abs(p.Number("ElectricalMwe") - steps[p.GetProperty("Step").GetInt32() - 1].Number("ElectricalMwe")) <= Math.BitIncrement(5.0 - 1e-6) - (5.0 - 1e-6));
        Check(probe.Length == Steps - 1 && equal == probe.Length && power == probe.Length, "agreement with the separate probe 58", $"{equal} of {probe.Length} common steps identical in {shared.Length} quantities; electrical power within one unit of the last binary digit");

        string[] present = ParseLines(frozen["run-1/01-baseline-equivalence.jsonl"]).Select(r => r.Text("First").Split('/')[0]).ToArray();
        foreach (string path in HistoricalBaselines)
        {
            string[] past = Encoding.UTF8.GetString(evidence.Read(path)).Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l => l.Split(',')[1]).ToArray();
            Check(past.Length == IdentitySteps && past.SequenceEqual(present), "exact-v9 unchanged since " + path.Split('/')[3], $"{IdentitySteps} of {IdentitySteps} published fingerprints identical");
        }

        CheckSource(evidence, Check);

        int passed = 0;
        foreach (string log in new[] { "App", "Application0", "Application1", "Application2", "Application3", "Domain", "Infrastructure", "Simulation" })
        {
            string text = Text(evidence, $"{Folder}/ordinary-{log}.log.gz");
            Match total = Regex.Match(text, @"Total: (\d+), Errors: 0, Failed: 0, Skipped: 0, Not Run: (\d+)");
            Require(total.Success && text.TrimEnd().EndsWith("exit 0", StringComparison.Ordinal), "Ordinary suite: " + log);
            passed += int.Parse(total.Groups[1].Value) - int.Parse(total.Groups[2].Value);
        }

        Check(passed == 1411, "ordinary suite", $"{passed} passed, 0 failed");
        Check(Text(evidence, Folder + "/current-evidence.log.gz").Contains("[CI CURRENT EVIDENCE] PASSED."), "current evidence", "exact-v9 production audit and current contracts passed");

        return new
        {
            schema = "r3-confirmed-candidate-review62-v1",
            decision = "R3-PASS-REVIEWED",
            qualification_receipt_sha256 = Digest(evidence.Read($"eng/{Qualification}-returned.json")),
            checks,
            accepted_by_user = (string[])
            [
                "the starting point changes together with the thermodynamic closure; Requalification 2 changed only the closure",
                "the 75 diagnostic residuals are not limited by this gate; they reached 6.89 in probe 58 while the plant quantities stayed constant",
                "the outcome was already expected from probe 58; qualification 61 confirms it and is not a blind prediction",
            ],
            scope = "short qualification of the integrated candidate: 120 s at constant 5 MWe, 10 ms steps",
            r3 = "PASS",
            r4_planning_allowed = true,
            r4_execution_allowed = false,
            production_default_change_allowed = false,
            production_identity = "exact-v9",
            m10_closed = false,
            review_evidence = Directory.GetFiles(Path.Combine(evidence.Root, Folder)).Order(StringComparer.Ordinal).Select(p => new { file = Path.GetFileName(p), sha256 = Digest(File.ReadAllBytes(p)) }).ToArray(),
        };
    }

    /// <summary>The sources differ from the archived ones by one added method, which nothing in the product calls.</summary>
    private static void CheckSource(Evidence evidence, Action<bool, string, string> check)
    {
        using ZipArchive archive = ZipFile.OpenRead(Path.Combine(evidence.Root, BaselineCopy.Archive));
        Dictionary<string, byte[]> before = archive.Entries.Where(e => e.FullName.StartsWith("src/", StringComparison.Ordinal)).ToDictionary(e => e.FullName, e =>
        {
            using Stream stream = e.Open();
            using MemoryStream copy = new();
            stream.CopyTo(copy);
            return copy.ToArray();
        });
        string[] now = Directory.EnumerateFiles(Path.Combine(evidence.Root, "src"), "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(evidence.Root, p).Replace('\\', '/'))
            .Where(p => !p.Split('/').Any(part => part is "bin" or "obj")).ToArray();
        string[] changed = now.Where(p => !before.TryGetValue(p, out byte[]? old) || !old.SequenceEqual(evidence.Read(p))).ToArray();
        string source = Encoding.UTF8.GetString(evidence.Read(Factory));
        int end = source.IndexOf("    /// <summary>", source.IndexOf(Method, StringComparison.Ordinal), StringComparison.Ordinal);
        int start = source.LastIndexOf("    /// <summary>", source.IndexOf(Method, StringComparison.Ordinal), StringComparison.Ordinal);
        bool additive = source.Remove(start, end - start) == Encoding.UTF8.GetString(before[Factory]);
        check(now.Length == before.Count && changed.SequenceEqual([Factory]) && additive, "source change", $"{changed.Length} of {now.Length} files changed; without the new method it equals the archive");
        int mentions = now.Where(p => p.EndsWith(".cs", StringComparison.Ordinal)).Sum(p => Regex.Matches(Encoding.UTF8.GetString(evidence.Read(p)), Method).Count);
        check(mentions == 1, "candidate is not reachable from the product", "only its definition mentions it in src");

        JsonElement pins = evidence.Load(Inherited).GetProperty("baseline").GetProperty("exact_v9_provenance_files_sha256");
        string[] kept = ["exact_v9_descriptor", "production_policy", "historical_activation_test", "historical_activation_contract", "r2_focused_test"];
        check(kept.All(k => Digest(evidence.Read(pins.GetProperty(k).Text("path"))) == pins.GetProperty(k).Text("sha256")), "exact-v9 identity files", $"{kept.Length} files identical to Requalification 2; the two seed factories changed under later contracts and are covered by the fingerprints");
    }

    private static string Text(Evidence evidence, string path)
    {
        using GZipStream source = new(new MemoryStream(evidence.Read(path)), CompressionMode.Decompress);
        using StreamReader reader = new(source);
        return reader.ReadToEnd();
    }

    private static bool Within(JsonElement s) =>
        s.Number("ElectricalMwe") is >= 4.99 and <= 5.01 && s.Number("PumpKgS") is >= 99.9 and <= 100.1 && s.Number("DrumLevel") is >= 0.49 and <= 0.51 && s.Number("Governor") is >= 29.27 and <= 29.30
        && s.Number("MoistureDrainKgS") > 0 && s.Number("TransferMismatchKgS") is >= 0 and <= 1e-8 && s.Number("StageOwnershipW") is >= 0 and <= 1e-3 && s.Number("MassClosureKg") is >= 0 and <= 1e-6
        && s.Number("EnergyClosureJ") is >= 0 and <= 1e-2 && s.Number("BalanceMassKgS") is >= 0 and <= 1e-8 && s.Number("BalancePowerW") is >= 0 and <= 1e-3 && !s.Flag("Trip") && s.Flag("BreakerClosed")
        && s.Number("RollbackSteps") == 0 && s.Number("FallbackCommitViolations") == 0 && s.Number("UnsafeCommitViolations") == 0 && s.Number("UntargetedBranchDisagreementSteps") == 0;
}
