using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R4Materiality;

/// <summary>Contract, single acquisition, freeze and offline review, common to calibration and candidate.</summary>
internal sealed class Protocol(Evidence evidence, ISubject subject)
{
    private const string Project = "tests/NuclearReactorSimulator.Application.Tests";
    private const string TestClass = "NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.M10R4LongMaterialityTrajectoryTests";
    private static readonly string[] Parts = ["background", "load"];

    private string Output => "artifacts/" + subject.Id;

    private string ContractPath => $"eng/{subject.Id}-contract.json";

    private IEnumerable<string> Records => Enumerable.Range(1, subject.Processes).SelectMany(run => Parts.SelectMany(part => new[] { $"run-{run}/{subject.File}-{part}.jsonl", $"run-{run}/{part}.log" }));

    public string Run(string stage) => stage switch
    {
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
            return new { file_count = files.Length, tree_sha256 = Digest(Encoding.UTF8.GetBytes(string.Concat(files.Select(path => $"{path}|{Digest(evidence.Read(path))}\n")))) };
        }

        object[] Pin(IEnumerable<string> paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = subject.Id + "-v1",
            policy = subject.Policy,
            unchanged_baseline = new { src = Tree("src"), tests = Tree("tests") },
            output = Output,
            implementation_files = Pin(["Directory.Build.props", "Directory.Packages.props", $"eng/contracts/{subject.Id}.md", "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs",
                .. new[] { "Fixtures.cs", "Materiality.cs", "Program.cs", "Protocol.cs", "Subjects.cs", "R4Materiality.csproj" }.Select(f => "eng/diagnostics/R4Materiality/" + f)]),
            frozen_inputs = Pin(subject.Inputs),
        }));
        Authenticate(false);
        return "PASS-CONTRACT-WRITTEN " + subject.Id;
    }

    private void Authenticate(bool returned) =>
        Require(JsonExtensions.Difference(evidence.Authenticate(subject.Id, returned).GetProperty("policy"), subject.Policy.ToElement()) is null, "Policy drift");

    private string Execute()
    {
        Authenticate(false);
        Fixtures.Run();
        Require(!evidence.Exists(Output), "Existing execution retained");
        string binary = Path.Combine(evidence.Root, Project, "bin", "Release", "net10.0");
        evidence.WriteNew(Output + "/00-preexecution.json", Json(new
        {
            status = "PASS-PREEXECUTION",
            contract_sha256 = Digest(evidence.Read(ContractPath)),
            assemblies = Directory.GetFiles(binary, "NuclearReactorSimulator.*.dll").Order(StringComparer.Ordinal).Select(p => new { file = Path.GetFileName(p), sha256 = Digest(File.ReadAllBytes(p)) }).ToArray(),
        }));
        Task.WaitAll(Enumerable.Range(1, subject.Processes).SelectMany(run => Parts.Select(part => Task.Run(() =>
            evidence.WriteNew($"{Output}/run-{run}/{part}.log", Encoding.UTF8.GetBytes(RunTest(binary, $"run-{run}", part)))))).ToArray());
        JsonElement analysis = subject.Judge(name => evidence.Read(Output + "/" + name));
        evidence.WriteNew(Output + "/06-analysis.json", Json(analysis));
        return subject.Summary(analysis);
    }

    private string RunTest(string binary, string run, string part)
    {
        ProcessStartInfo start = new(Path.Combine(binary, "NuclearReactorSimulator.Application.Tests.exe")) { WorkingDirectory = evidence.Root, RedirectStandardOutput = true, RedirectStandardError = true };
        string method = subject.Tests.Replace("*", part == "load" ? "LoadRise" : "Background");
        foreach (string argument in (string[])["-method", $"{TestClass}.{method}", "-explicit", "only", "-parallel", "none"])
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["NRS_R4_OUTPUT"] = Path.Combine(evidence.Root, Output, run);
        start.Environment["NRS_R4_CONTRACT_SHA256"] = Digest(evidence.Read(ContractPath));
        using Process process = Process.Start(start)!;
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Require(process.ExitCode == 0 && text.Contains("Total: 1, Errors: 0, Failed: 0"), $"Recorder failed for {run} {part}: {text}{errors.Result}");
        return text;
    }

    private string Freeze()
    {
        Authenticate(false);
        Replay(name => evidence.Read(Output + "/" + name));
        List<object> files = [];
        foreach (string name in Records.Prepend("00-preexecution.json").Append("06-analysis.json"))
        {
            byte[] data = evidence.Read(Output + "/" + name);
            bool compress = data.Length > 100_000;
            string stored = name.Replace('/', '.') + (compress ? ".gz" : "");
            byte[] bytes = compress ? Compress(data) : data;
            evidence.WriteNew($"eng/frozen-evidence/{subject.Id}/{stored}", bytes);
            files.Add(new { file = name, stored, bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(bytes) });
        }

        byte[] manifest = Json(new { schema = subject.Id + "-frozen-v1", files });
        evidence.WriteNew($"eng/frozen-evidence/{subject.Id}/manifest.json", manifest);
        evidence.WriteNew($"eng/{subject.Id}-returned.json", Json(new { schema = subject.Id + "-returned-v1", contract_sha256 = Digest(evidence.Read(ContractPath)), manifest_sha256 = Digest(manifest) }));
        return "PASS-FROZEN " + subject.Id;
    }

    private string Review()
    {
        Authenticate(true);
        Dictionary<string, byte[]> frozen = evidence.Frozen(subject.Id);
        return subject.Summary(Replay(name => frozen[name])) + "\noffline review; zero runtime steps";
    }

    private JsonElement Replay(Func<string, byte[]> read)
    {
        Require(Parse(read("00-preexecution.json")).Text("contract_sha256") == Digest(evidence.Read(ContractPath)), "Prospective contract drift");
        JsonElement analysis = subject.Judge(read);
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
