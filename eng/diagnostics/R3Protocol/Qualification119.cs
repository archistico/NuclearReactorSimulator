using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>
/// R3 qualification of the candidate after phase A of R6, with the judge and limits of qualification 109. Two processes run the same explicit test class; this judge reads the limits
/// from the contract of Requalification 2 and decides from every recorded step, not from the result of the tests.
/// </summary>
internal sealed class Qualification119
{
    private const string Id = "r3-confirmed-candidate-qualification119";
    private const string Inherited = "eng/m10-final-vr2-r3-short-exact-v9-equivalent-shadow-composition-requalification2-contract.json";
    private const string Project = "tests/NuclearReactorSimulator.Application.Tests";
    private const string TestClass = "NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.M10R3ConfirmedCandidateQualificationTests";
    private const string TestFile = Project + "/Scenarios/Gameplay/M10R3ConfirmedCandidateQualificationTests.cs";
    private const string Output = "artifacts/" + Id;
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string Control = "05-previous-candidate-control.jsonl";
    private const string Health = "04-candidate-health.jsonl";
    private const string Passed = "PASS-R3-QUALIFICATION-PENDING-REVIEW";
    private static readonly string[] Identities = ["01-baseline-equivalence.jsonl", "02-candidate-composition.jsonl", "03-deterministic-repeat.jsonl"];
    private static readonly string[] Records = [.. Identities, Health, Control];
    private static readonly string[] Runs = ["run-1", "run-2"];
    private static readonly string[] Counters = ["RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps"];
    private readonly Evidence evidence;
    private readonly (string Name, double Low, double High)[] ranges;
    private readonly (string Name, double Limit)[] limits;
    private readonly int identitySteps;
    private readonly int healthSteps;

    public Qualification119(Evidence evidence)
    {
        this.evidence = evidence;
        JsonElement execution = evidence.Load(Inherited).GetProperty("execution");
        JsonElement envelope = execution.GetProperty("inherited_exact_v9_health_envelope");
        ranges = new[] { ("ElectricalMwe", "electrical_export_mwe"), ("PumpKgS", "primary_pump_mass_flow_kg_s"), ("DrumLevel", "drum_level_fraction"), ("Governor", "governor_output_percent") }
            .Select(r => (r.Item1, envelope.GetProperty(r.Item2).Number("minimum"), envelope.GetProperty(r.Item2).Number("maximum"))).ToArray();
        limits = new[]
        {
            ("TransferMismatchKgS", "maximum_commanded_transfer_mismatch_kg_s"), ("StageOwnershipW", "maximum_stage_energy_ownership_residual_w"), ("MassClosureKg", "maximum_mass_closure_residual_kg"),
            ("EnergyClosureJ", "maximum_full_energy_closure_residual_j"), ("BalanceMassKgS", "maximum_balance_mass_rate_residual_kg_s"), ("BalancePowerW", "maximum_balance_power_residual_w"),
        }.Select(l => (l.Item1, envelope.Number(l.Item2))).ToArray();
        identitySteps = execution.GetProperty("baseline_equivalence_steps").GetInt32();
        healthSteps = execution.GetProperty("mode2_shadow_steps").GetInt32();
    }

    private object Policy => new
    {
        candidate = "CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine",
        limits_source = Inherited,
        ranges = ranges.Select(r => new { quantity = r.Name, low = r.Low, high = r.High }).ToArray(),
        limits = limits.Select(l => new { quantity = l.Name, maximum = l.Limit }).ToArray(),
        zero_counters = Counters,
        other_conditions = "finite, no trip, breaker closed, moisture drain above zero",
        identity_steps = identitySteps,
        health_steps = healthSteps,
        step_seconds = 0.01,
        checks = (string[])
        [
            "composition with exact-v9 inputs equals canonical exact-v9",
            "composition with closure mode 2, pressure-balanced recirculation, requested-power governor, saturation-driven condenser, linear low flow, pump-stop trip and the declared starting point equals the integrated candidate",
            "two candidates evolve identically",
            "every candidate step satisfies every inherited limit",
            "the same limits reject the previous candidate",
            "two separate processes write identical evidence",
        ],
        difference_from_requalification2 = "the starting point, the drum-to-suction recirculation, the governor integral reference and the options of phase A change together with the closure, as approved by the user; the second check bounds that difference",
        residuals = "not limited by this gate, as in Requalification 2",
        ordinary_suite_required = true,
        attempts = 1,
        previous_attempt = "r3-confirmed-candidate-qualification109: PASS before the condenser, pump-stop and load-command changes",
        outcomes = (string[])[Passed, "R3-QUALIFICATION-BLOCKING"],
        r3_passed_before_review = false,
        production_default_change = false,
        m10_closed = false,
    };

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        "review" => Review(),
        _ => throw new InvalidDataException("Unknown stage: " + stage),
    };

    private string WriteContract()
    {
        object Tree(string directory)
        {
            string[] files = Directory.EnumerateFiles(Path.Combine(evidence.Root, directory), "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(evidence.Root, path).Replace('\\', '/'))
                .Where(path => !path.Split('/').Any(part => part is "bin" or "obj")).Order(StringComparer.Ordinal).ToArray();
            string rows = string.Concat(files.Select(path => $"{path}|{Digest(evidence.Read(path))}\n"));
            return new { file_count = files.Length, tree_sha256 = Digest(Encoding.UTF8.GetBytes(rows)) };
        }

        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Policy,
            unchanged_baseline = new { src = Tree("src"), tests = Tree("tests") },
            output = Output,
            implementation_files = Pin("Directory.Build.props", "Directory.Packages.props", $"eng/contracts/{Id}.md", TestFile,
                "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs", "eng/diagnostics/R3Protocol/Qualification119.cs", "eng/diagnostics/R3Protocol/R3Protocol.csproj"),
            frozen_inputs = Pin(Inherited, "eng/r3-confirmed-candidate-qualification109-contract.json", "eng/r3-confirmed-candidate-qualification109-returned.json", "eng/contracts/r6-phase-b117.md", "eng/r6-operator-commands118-contract.json", "eng/r6-operator-commands118-returned.json",
                "eng/contracts/r3-balanced-equilibrium103.md", "eng/frozen-evidence/r3-balanced-equilibrium103/point.json", "eng/frozen-evidence/r3-balanced-equilibrium103/result.txt", "eng/frozen-evidence/r3-balanced-equilibrium103/run-1.jsonl.gz"),
        }));
        Authenticate(false);
        return "PASS-CONTRACT-WRITTEN " + Id;
    }

    private void Authenticate(bool returned) =>
        Require(JsonExtensions.Difference(evidence.Authenticate(Id, returned).GetProperty("policy"), Policy.ToElement()) is null, "Policy drift");

    private string Execute()
    {
        Authenticate(false);
        Fixtures();
        Require(!evidence.Exists(Output), "Existing execution retained");
        string binary = Path.Combine(evidence.Root, Project, "bin", "Release", "net10.0");
        evidence.WriteNew(Output + "/00-preexecution.json", Json(new
        {
            status = "PASS-PREEXECUTION",
            contract_sha256 = Digest(evidence.Read(ContractPath)),
            assemblies = Directory.GetFiles(binary, "NuclearReactorSimulator.*.dll").Order(StringComparer.Ordinal).Select(p => new { file = Path.GetFileName(p), sha256 = Digest(File.ReadAllBytes(p)) }).ToArray(),
        }));
        string[] logs = Task.WhenAll(Runs.Select(run => Task.Run(() => RunTests(binary, run)))).Result;
        for (int i = 0; i < Runs.Length; i++)
        {
            evidence.WriteNew($"{Output}/{Runs[i]}/execution.log", Encoding.UTF8.GetBytes(logs[i]));
        }

        JsonElement analysis = Judge(name => evidence.Read(Output + "/" + name));
        evidence.WriteNew(Output + "/06-analysis.json", Json(analysis));
        return Summary(analysis);
    }

    private string RunTests(string binary, string run)
    {
        ProcessStartInfo start = new(Path.Combine(binary, "NuclearReactorSimulator.Application.Tests.exe")) { WorkingDirectory = evidence.Root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in (string[])["-class", TestClass, "-explicit", "only", "-parallel", "none"])
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["NRS_R3_QUALIFICATION119_OUTPUT"] = Path.Combine(evidence.Root, Output, run);
        using Process process = Process.Start(start)!;
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return $"{text}{errors.Result}exit={process.ExitCode}\n";
    }

    private JsonElement Judge(Func<string, byte[]> read)
    {
        string[] different = Records.Where(name => !read($"{Runs[0]}/{name}").SequenceEqual(read($"{Runs[1]}/{name}"))).ToArray();
        var identities = Identities.Select(name =>
        {
            JsonElement[] rows = ParseLines(read($"{Runs[0]}/{name}"));
            Require(rows.Select(r => r.GetProperty("Step").GetInt32()).SequenceEqual(Enumerable.Range(1, identitySteps)), "Identity steps: " + name);
            return new { check = name, steps = rows.Length, mismatches = rows.Count(r => r.Text("First") != r.Text("Second") || r.Text("First").Length != 129), last = rows[^1].Text("First") };
        }).ToArray();
        JsonElement[] health = Steps(read($"{Runs[0]}/{Health}"));
        (int Step, string[] Names)[] broken = Broken(health);
        (int Step, string[] Names)[] control = Broken(Steps(read($"{Runs[0]}/{Control}")));
        bool testsPassed = Runs.All(run => Encoding.UTF8.GetString(read(run + "/execution.log")) is var log && log.Contains("exit=0") && log.Contains("Total: 5, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0"));
        bool pass = testsPassed && different.Length == 0 && identities.All(i => i.mismatches == 0) && broken.Length == 0 && control.Length > 0;
        return new
        {
            status = "R3-QUALIFICATION-119-EVIDENCE",
            outcome = pass ? Passed : "R3-QUALIFICATION-BLOCKING",
            tests_passed = testsPassed,
            files_different_between_processes = different,
            identities,
            health_steps = health.Length,
            violating_steps = broken.Length,
            first_violations = First(broken),
            ranges = ranges.Select(r => new { quantity = r.Name, low = Finite(health, r.Name).Min(), high = Finite(health, r.Name).Max() }).ToArray(),
            limits = limits.Select(l => new { quantity = l.Name, maximum = Finite(health, l.Name).Max(), allowed = l.Limit }).ToArray(),
            minimum_moisture_drain_kg_s = Finite(health, "MoistureDrainKgS").Min(),
            control_violating_steps = control.Length,
            control_first_violations = First(control),
            r3_passed_before_review = false,
            production_default_changed = false,
            m10_closed = false,
        }.ToElement();
    }

    private JsonElement[] Steps(byte[] data)
    {
        JsonElement[] steps = ParseLines(data);
        Require(steps.Select(s => s.GetProperty("Step").GetInt32()).SequenceEqual(Enumerable.Range(1, healthSteps)), "Health steps");
        return steps;
    }

    private static object[] First((int Step, string[] Names)[] broken) =>
        broken.SelectMany(b => b.Names.Select(n => (b.Step, Name: n))).GroupBy(v => v.Name).Select(g => (object)new { quantity = g.Key, first_step = g.First().Step, steps = g.Count() }).ToArray();

    private (int Step, string[] Names)[] Broken(JsonElement[] steps) =>
        steps.Select(s => (s.GetProperty("Step").GetInt32(), Violations(s))).Where(v => v.Item2.Length > 0).ToArray();

    /// <summary>A value that is not a finite number is written as text by the test and never satisfies a limit.</summary>
    private static double Value(JsonElement step, string name) =>
        step.GetProperty(name) is { ValueKind: JsonValueKind.Number } value ? value.GetDouble() : double.NaN;

    /// <summary>Extremes of the summary; steps that are not finite are already counted as violations.</summary>
    private static double[] Finite(JsonElement[] steps, string name) => steps.Select(s => Value(s, name)).Where(double.IsFinite).DefaultIfEmpty(0).ToArray();

    private string[] Violations(JsonElement step) =>
    [
        .. ranges.Where(r => !(Value(step, r.Name) >= r.Low && Value(step, r.Name) <= r.High)).Select(r => r.Name),
        .. limits.Where(l => !(Value(step, l.Name) <= l.Limit)).Select(l => l.Name),
        .. Counters.Where(c => Value(step, c) != 0),
        .. new[] { ("Trip", step.Flag("Trip")), ("Breaker", !step.Flag("BreakerClosed")), ("MoistureDrain", !(Value(step, "MoistureDrainKgS") > 0)) }.Where(c => c.Item2).Select(c => c.Item1),
    ];

    private string Freeze()
    {
        Authenticate(false);
        Replay(name => evidence.Read(Output + "/" + name));
        List<object> files = [];
        foreach (string name in Runs.SelectMany(r => Records.Append("execution.log").Select(f => $"{r}/{f}")).Prepend("00-preexecution.json").Append("06-analysis.json"))
        {
            byte[] data = evidence.Read(Output + "/" + name);
            bool compress = data.Length > 100_000;
            string stored = name.Replace('/', '.') + (compress ? ".gz" : "");
            byte[] bytes = compress ? Compress(data) : data;
            evidence.WriteNew($"eng/frozen-evidence/{Id}/{stored}", bytes);
            files.Add(new { file = name, stored, bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(bytes) });
        }

        byte[] manifest = Json(new { schema = Id + "-frozen-v1", files });
        evidence.WriteNew($"eng/frozen-evidence/{Id}/manifest.json", manifest);
        evidence.WriteNew($"eng/{Id}-returned.json", Json(new { schema = Id + "-returned-v1", contract_sha256 = Digest(evidence.Read(ContractPath)), manifest_sha256 = Digest(manifest) }));
        return "PASS-FROZEN " + Id;
    }

    private string Review()
    {
        Authenticate(true);
        Dictionary<string, byte[]> frozen = evidence.Frozen(Id);
        return Summary(Replay(name => frozen[name])) + "\noffline review; zero runtime steps";
    }

    private JsonElement Replay(Func<string, byte[]> read)
    {
        Require(Parse(read("00-preexecution.json")).Text("contract_sha256") == Digest(evidence.Read(ContractPath)), "Prospective contract drift");
        JsonElement analysis = Judge(read);
        string? drift = JsonExtensions.Difference(analysis, Parse(read("06-analysis.json")));
        Require(drift is null, "Analysis drift: " + drift);
        return analysis;
    }

    private static byte[] Compress(byte[] data)
    {
        using MemoryStream target = new();
        using (GZipStream gzip = new(target, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(data);
        }

        return target.ToArray();
    }

    private string Fixtures()
    {
        Require(ranges is [("ElectricalMwe", 4.99, 5.01), ("PumpKgS", 99.9, 100.1), ("DrumLevel", 0.49, 0.51), ("Governor", 29.27, 29.3)] && limits.Select(l => l.Limit).SequenceEqual([1e-8, 1e-3, 1e-6, 1e-2, 1e-8, 1e-3])
            && identitySteps == 128 && healthSteps == 12_000, "Inherited limits");
        const string Log = "Total: 5, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0\nexit=0\n";
        JsonObject Quiet(int step) => new()
        {
            ["Step"] = step, ["ElectricalMwe"] = 5.0, ["PumpKgS"] = 100.0, ["DrumLevel"] = 0.5, ["Governor"] = 29.285, ["MoistureDrainKgS"] = 1.0, ["TransferMismatchKgS"] = 0.0, ["StageOwnershipW"] = 0.0,
            ["MassClosureKg"] = 0.0, ["EnergyClosureJ"] = 0.0, ["BalanceMassKgS"] = 0.0, ["BalancePowerW"] = 0.0, ["Trip"] = false, ["BreakerClosed"] = true,
            ["RollbackSteps"] = 0, ["FallbackCommitViolations"] = 0, ["UnsafeCommitViolations"] = 0, ["UntargetedBranchDisagreementSteps"] = 0,
        };
        byte[] Lines(int count, Func<int, JsonObject> row) => Encoding.UTF8.GetBytes(string.Concat(Enumerable.Range(1, count).Select(i => row(i).ToJsonString() + "\n")));
        Dictionary<string, byte[]> Case(string? field = null, JsonNode? value = null, bool mismatch = false, bool control = true, string log = Log, bool drift = false)
        {
            string mark = new('A', 129);
            byte[] same = Lines(identitySteps, i => new() { ["Step"] = i, ["First"] = mark, ["Second"] = mismatch && i == 77 ? new string('B', 129) : mark });
            byte[] health = Lines(healthSteps, i => { JsonObject row = Quiet(i); if (field is not null && i == 9_876) { row[field] = value!.DeepClone(); } return row; });
            byte[] rejected = Lines(healthSteps, i => { JsonObject row = Quiet(i); row["PumpKgS"] = control && i > 21 ? 100.2 : 100.0; return row; });
            Dictionary<string, byte[]> files = [];
            foreach (string run in Runs)
            {
                foreach (string name in Identities) { files[$"{run}/{name}"] = same; }
                files[$"{run}/{Health}"] = health;
                files[$"{run}/{Control}"] = rejected;
                files[$"{run}/execution.log"] = Encoding.UTF8.GetBytes(log);
            }

            if (drift) { files[$"{Runs[1]}/{Health}"] = Lines(healthSteps, i => { JsonObject row = Quiet(i); row["Governor"] = 29.2850001; return row; }); }
            return files;
        }

        bool Accepts(Dictionary<string, byte[]> files) => Judge(name => files[name]).Text("outcome") == Passed;
        Require(Accepts(Case()), "Passing fixture");
        foreach ((string field, JsonNode value) in new (string, JsonNode)[]
        {
            ("ElectricalMwe", 5.02), ("PumpKgS", 99.8), ("DrumLevel", 0.52), ("Governor", 29.31), ("Governor", "NaN"), ("MoistureDrainKgS", 0.0), ("TransferMismatchKgS", 1e-7), ("StageOwnershipW", 1e-2), ("MassClosureKg", 1e-5),
            ("EnergyClosureJ", 0.1), ("BalanceMassKgS", 1e-7), ("BalancePowerW", 1e-2), ("Trip", true), ("BreakerClosed", false), ("RollbackSteps", 1), ("FallbackCommitViolations", 1), ("UnsafeCommitViolations", 1), ("UntargetedBranchDisagreementSteps", 1),
        })
        {
            Require(!Accepts(Case(field, value)), "Single-step fixture: " + field);
        }

        Require(!Accepts(Case(mismatch: true)) && !Accepts(Case(control: false)) && !Accepts(Case(log: Log.Replace("exit=0", "exit=1"))) && !Accepts(Case(drift: true)), "Rejection fixtures");
        return "PASS-QUALIFICATION-119-FIXTURES";
    }

    private static string Summary(JsonElement a) =>
        string.Join('\n', a.Items("identities").Select(i => $"{i.Text("check")}: steps={i.GetProperty("steps").GetInt32()} mismatches={i.GetProperty("mismatches").GetInt32()}"))
        + "\n" + string.Join('\n', a.Items("ranges").Select(r => $"{r.Text("quantity")}: {r.Number("low"):R} .. {r.Number("high"):R}"))
        + "\n" + string.Join('\n', a.Items("limits").Select(l => $"{l.Text("quantity")}: {l.Number("maximum"):G4} <= {l.Number("allowed"):G4}"))
        + $"\ncontrol violating={a.GetProperty("control_violating_steps").GetInt32()} {string.Join(' ', a.Items("control_first_violations").Select(v => $"{v.Text("quantity")}@{v.GetProperty("first_step").GetInt32()}"))}"
        + $"\n{a.Text("outcome")} steps={a.GetProperty("health_steps").GetInt32()} violating={a.GetProperty("violating_steps").GetInt32()} tests={a.Flag("tests_passed")} files-different={a.GetProperty("files_different_between_processes").GetArrayLength()}";
}
