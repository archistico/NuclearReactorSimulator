using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using R3Protocol;
using static R3Protocol.Evidence;

namespace P5Campaign;

/// <summary>Contract, single acquisition (each leg in two simultaneous runs, one process for each), freeze and offline review.</summary>
internal sealed class Protocol(Evidence evidence)
{
    private const string Id = "m10-final-campaign124", Output = "artifacts/" + Id, ContractPath = "eng/" + Id + "-contract.json";
    private const string Limits = "eng/m10-final-vr2-r3-short-exact-v9-equivalent-shadow-composition-requalification2-contract.json";
    private const string Tested = "tests/NuclearReactorSimulator.Application.Tests/bin/Release/net10.0/";
    private const string Method = "NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.M10P5FinalCampaignTests.Desktop_Leg";
    private static readonly string[] Own = ["Fixtures.cs", "Judge.cs", "P5Campaign.csproj", "Program.cs", "Protocol.cs"];
    private static readonly string[] Inputs = ["eng/contracts/r6-phase-b123-review.md", "eng/p4-load-manoeuvre121-contract.json", "eng/p4-load-manoeuvre121-returned.json", "eng/r6-operator-commands118-contract.json", "eng/r6-operator-commands118-returned.json", "docs/adr/0220-exact-v10-desktop-production-activation.md"];

    private static IEnumerable<string> Files(string[] legs) => Judge.Runs.SelectMany(run => legs.SelectMany(leg => Judge.Files(leg).Append(leg + ".timing.json").Append(leg + ".log").Select(name => $"{run}/{name}")));

    public string Run(string stage) => stage switch
    {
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
                .. Own.Select(f => "eng/diagnostics/P5Campaign/" + f)]),
            frozen_inputs = Pin([Limits, .. Inputs]),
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
        _ = Fixtures.Run();
        JsonElement envelope = evidence.Load(Limits).GetProperty("execution").GetProperty("inherited_exact_v9_health_envelope");
        double[] inherited = [.. new[] { "maximum_commanded_transfer_mismatch_kg_s", "maximum_stage_energy_ownership_residual_w", "maximum_mass_closure_residual_kg", "maximum_full_energy_closure_residual_j", "maximum_balance_mass_rate_residual_kg_s", "maximum_balance_power_residual_w" }
            .Select(name => envelope.Number(name))];
        Require(inherited.SequenceEqual(Judge.Policy.ToElement().GetProperty("every_step").Items("conservation").Select(c => c.Number("maximum"))), "Conservation limits differ from R3");
        Require(!evidence.Exists(Output), "The single attempt has already been used");
        foreach (string project in new[] { "Application", "Domain", "Infrastructure", "Simulation" })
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
        // Asks Windows not to suspend the computer while this process runs; no setting is changed.
        if (OperatingSystem.IsWindows())
        {
            _ = SetThreadExecutionState(0x80000001);
        }

        bool longLegs = false;
        foreach (string[] legs in new[] { Judge.Short, Judge.Long })
        {
            longLegs = legs == Judge.Long;
            Console.WriteLine($"{DateTime.Now:HH:mm:ss} {string.Join(", ", legs)}");
            Task.WaitAll([.. Judge.Runs.SelectMany(run => legs.Select(leg => Task.Factory.StartNew(() => evidence.WriteNew($"{Output}/{run}/{leg}.log", Encoding.UTF8.GetBytes(Record(run, leg))), TaskCreationOptions.LongRunning)))]);
            if (Judged(name => evidence.Read(Output + "/" + name), longLegs).Items("failures").Length > 0)
            {
                break;
            }
        }

        JsonElement analysis = Judged(name => evidence.Read(Output + "/" + name), longLegs);
        evidence.WriteNew(Output + "/06-analysis.json", Json(analysis));
        return $"{DateTime.Now:HH:mm:ss}\n" + Judge.Summary(analysis);
    }

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    private string Record(string run, string leg)
    {
        ProcessStartInfo start = new(Path.Combine(evidence.Root, Tested, "NuclearReactorSimulator.Application.Tests.exe")) { WorkingDirectory = evidence.Root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in (string[])["-method", Method, "-explicit", "only", "-parallel", "none"])
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["NRS_P5_OUTPUT"] = Path.Combine(evidence.Root, Output, run);
        start.Environment["NRS_P5_LEG"] = leg;
        start.Environment["NRS_P5_CONTRACT_SHA256"] = Digest(evidence.Read(ContractPath));
        using Process process = Process.Start(start)!;
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return $"{text}{errors.Result}exit={process.ExitCode}\n";
    }

    private static JsonElement Judged(Func<string, byte[]> read, bool longLegs)
    {
        foreach (string name in Files(longLegs ? [.. Judge.Short, .. Judge.Long] : Judge.Short).Where(f => f.EndsWith(".log", StringComparison.Ordinal)))
        {
            string log = Encoding.UTF8.GetString(read(name));
            Require(log.Contains("exit=0") && log.Contains("Total: 1, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0"), $"Recorder failed in {name}: {log}");
        }

        return Judge.Whole(read, longLegs);
    }

    private string Freeze()
    {
        Authenticate(false);
        JsonElement analysis = Replay(name => evidence.Read(Output + "/" + name));
        string[] legs = analysis.Flag("long_legs_run") ? [.. Judge.Short, .. Judge.Long] : Judge.Short;
        List<object> files = [];
        Dictionary<string, string> kept = [];
        foreach (string name in Files(legs).Prepend("00-preexecution.json").Append("06-analysis.json"))
        {
            byte[] data = evidence.Read(Output + "/" + name);
            bool compress = data.Length > 100_000;
            string stored = name.Replace('/', '.') + (compress ? ".gz" : "");
            byte[] bytes = compress ? Compress(data) : data;
            // Identical records are kept once; the manifest names every one of them.
            if (kept.TryGetValue(Digest(data), out string? first))
            {
                stored = first;
            }
            else
            {
                evidence.WriteNew($"eng/frozen-evidence/{Id}/{stored}", bytes);
                kept.Add(Digest(data), stored);
            }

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
        JsonElement analysis = Judged(read, Parse(read("06-analysis.json")).Flag("long_legs_run"));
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
