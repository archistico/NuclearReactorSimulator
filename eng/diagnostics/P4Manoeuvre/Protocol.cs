using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using R3Protocol;
using static R3Protocol.Evidence;

namespace P4Manoeuvre;

/// <summary>Contract, single acquisition in two simultaneous processes, freeze and offline review.</summary>
internal sealed class Protocol(Evidence evidence)
{
    private const string Id = "p4-load-manoeuvre113";
    private const string Output = "artifacts/" + Id;
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string Tested = "tests/NuclearReactorSimulator.Application.Tests/bin/Release/net10.0/";
    private const string Method = "NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.M10P4LoadManoeuvreTests.Candidate_FiveSixFive";
    private static readonly string[] Files = [.. Judge.Runs.SelectMany(run => Judge.Records.Append("execution.log").Select(name => $"{run}/{name}"))];

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures.Run(),
        "contract" => WriteContract(),
        "ready" => Ready(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        "review" => Review(),
        _ => throw new InvalidDataException("Unknown stage: " + stage),
    };

    private string WriteContract()
    {
        object Tree(string directory)
        {
            string[] files = Sources(directory).Order(StringComparer.Ordinal).ToArray();
            return new { file_count = files.Length, tree_sha256 = Digest(Encoding.UTF8.GetBytes(string.Concat(files.Select(path => $"{path}|{Digest(evidence.Read(path))}\n")))) };
        }

        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Judge.Policy,
            unchanged_baseline = new { src = Tree("src"), tests = Tree("tests") },
            output = Output,
            implementation_files = Pin(["Directory.Build.props", "Directory.Packages.props", $"eng/contracts/{Id}.md", "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs",
                .. new[] { "Fixtures.cs", "Judge.cs", "P4Manoeuvre.csproj", "Program.cs", "Protocol.cs" }.Select(f => "eng/diagnostics/P4Manoeuvre/" + f)]),
            frozen_inputs = Pin("eng/contracts/p4-pressure-hold-design112.md", "eng/contracts/p4-load-control-design108.md", "eng/r3-confirmed-candidate-qualification109-contract.json", "eng/r3-confirmed-candidate-qualification109-returned.json",
                "eng/r4-materiality-recheck110-contract.json", "eng/r4-materiality-recheck110-returned.json", "eng/r5-vr2-reentry111-contract.json", "eng/r5-vr2-reentry111-returned.json"),
        }));
        Authenticate(false);
        return "PASS-CONTRACT-WRITTEN " + Id;
    }

    private IEnumerable<string> Sources(string directory) =>
        Directory.EnumerateFiles(Path.Combine(evidence.Root, directory), "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(evidence.Root, path).Replace('\\', '/'))
            .Where(path => !path.Split('/').Any(part => part is "bin" or "obj"));

    private void Authenticate(bool returned) =>
        Require(JsonExtensions.Difference(evidence.Authenticate(Id, returned).GetProperty("policy"), Judge.Policy.ToElement()) is null, "Policy drift");

    /// <summary>Everything that can be checked without starting the plant.</summary>
    private string Ready()
    {
        Authenticate(false);
        Fixtures.Run();
        JsonElement envelope = evidence.Load("eng/m10-final-vr2-r3-short-exact-v9-equivalent-shadow-composition-requalification2-contract.json").GetProperty("execution").GetProperty("inherited_exact_v9_health_envelope");
        double[] inherited = [.. new[] { "maximum_commanded_transfer_mismatch_kg_s", "maximum_stage_energy_ownership_residual_w", "maximum_mass_closure_residual_kg", "maximum_full_energy_closure_residual_j", "maximum_balance_mass_rate_residual_kg_s", "maximum_balance_power_residual_w" }
            .Select(name => envelope.Number(name))];
        Require(inherited.SequenceEqual(Judge.Policy.ToElement().GetProperty("every_step").Items("conservation").Select(c => c.Number("maximum"))), "Conservation limits differ from R3");
        Require(!evidence.Exists(Output), "The single attempt has already been used");
        foreach (string project in new[] { "Application", "Domain", "Simulation" })
        {
            string file = $"NuclearReactorSimulator.{project}.dll";
            Require(Digest(evidence.Read(Tested + file)) == Digest(evidence.Read($"src/NuclearReactorSimulator.{project}/bin/Release/net10.0/{file}")), "Test folder holds another build of " + file);
        }

        DateTime newest = new[] { "src", "tests" }.SelectMany(Sources).Where(path => path.EndsWith(".cs", StringComparison.Ordinal)).Max(path => File.GetLastWriteTimeUtc(Path.Combine(evidence.Root, path)));
        Require(File.GetLastWriteTimeUtc(Path.Combine(evidence.Root, Tested, "NuclearReactorSimulator.Application.Tests.dll")) >= newest, "Sources newer than the build");
        return "PASS-READY contract, fixtures, R3 limits, unused attempt and builds; plant not started";
    }

    private string Execute()
    {
        Ready();
        evidence.WriteNew(Output + "/00-preexecution.json", Json(new
        {
            status = "PASS-PREEXECUTION",
            contract_sha256 = Digest(evidence.Read(ContractPath)),
            assemblies = Directory.GetFiles(Path.Combine(evidence.Root, Tested), "NuclearReactorSimulator.*.dll").Order(StringComparer.Ordinal).Select(p => new { file = Path.GetFileName(p), sha256 = Digest(File.ReadAllBytes(p)) }).ToArray(),
        }));
        Task.WaitAll([.. Judge.Runs.Select(run => Task.Run(() => evidence.WriteNew($"{Output}/{run}/execution.log", Encoding.UTF8.GetBytes(Record(run)))))]);
        JsonElement analysis = Judged(name => evidence.Read(Output + "/" + name));
        evidence.WriteNew(Output + "/06-analysis.json", Json(analysis));
        return Judge.Summary(analysis);
    }

    private string Record(string run)
    {
        ProcessStartInfo start = new(Path.Combine(evidence.Root, Tested, "NuclearReactorSimulator.Application.Tests.exe")) { WorkingDirectory = evidence.Root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in (string[])["-method", Method, "-explicit", "only", "-parallel", "none"])
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["NRS_P4_OUTPUT"] = Path.Combine(evidence.Root, Output, run);
        start.Environment["NRS_P4_CONTRACT_SHA256"] = Digest(evidence.Read(ContractPath));
        using Process process = Process.Start(start)!;
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return $"{text}{errors.Result}exit={process.ExitCode}\n";
    }

    private static JsonElement Judged(Func<string, byte[]> read)
    {
        foreach (string run in Judge.Runs)
        {
            string log = Encoding.UTF8.GetString(read(run + "/execution.log"));
            Require(log.Contains("exit=0") && log.Contains("Total: 1, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0"), $"Recorder failed in {run}: {log}");
        }

        return Judge.Run(read);
    }

    private string Freeze()
    {
        Authenticate(false);
        Replay(name => evidence.Read(Output + "/" + name));
        List<object> files = [];
        foreach (string name in Files.Prepend("00-preexecution.json").Append("06-analysis.json"))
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
        return Judge.Summary(Replay(name => frozen[name])) + "\noffline review; zero runtime steps";
    }

    private JsonElement Replay(Func<string, byte[]> read)
    {
        Require(Parse(read("00-preexecution.json")).Text("contract_sha256") == Digest(evidence.Read(ContractPath)), "Prospective contract drift");
        JsonElement analysis = Judged(read);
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
}
