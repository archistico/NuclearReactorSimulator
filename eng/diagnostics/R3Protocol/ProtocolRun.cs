using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>What a trial must declare. Requests and predictions must be deterministic functions of frozen inputs.</summary>
internal interface ITrial
{
    string Protocol { get; }

    object Policy { get; }

    /// <summary>Files of the C# console whose identity is part of the contract, without folder or extension.</summary>
    string[] ConsoleFiles { get; }

    /// <summary>Frozen protocols used as inputs, plus single files.</summary>
    string[] ParentProtocols { get; }

    string[] InputFiles { get; }

    object[] Requests();

    object Predictions();

    string Fixtures();

    JsonElement Analyze(JsonElement[] records);

    string Summary(JsonElement analysis);
}

/// <summary>Contract, preflight, single execution, freeze and offline review shared by trials 27 and later.</summary>
internal sealed class ProtocolRun
{
    private const string ConsoleFolder = "eng/diagnostics/R3LocalBasisObservation";
    private const string Binary = ConsoleFolder + "/bin/Release/net10.0/R3LocalBasisObservation.dll";
    private static readonly string[] Payloads =
    [
        "00-domain-fixtures.log", "01-predictions.json", "01-requests.json", "02-preexecution.json",
        "03-measurements.jsonl", "04-analysis.json", "execution.log",
    ];

    private readonly Evidence evidence;
    private readonly ITrial trial;
    private readonly string output;
    private readonly string contractPath;

    public ProtocolRun(Evidence evidence, ITrial trial)
    {
        this.evidence = evidence;
        this.trial = trial;
        output = "artifacts/" + trial.Protocol;
        contractPath = $"eng/{trial.Protocol}-contract.json";
    }

    public string Run(string stage) => stage switch
    {
        "fixtures" => trial.Fixtures(),
        "contract" => WriteContract(),
        "preexecution" => Preexecute(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        "review" => Review(),
        _ => throw new InvalidDataException("Unknown stage: " + stage),
    };

    private string WriteContract()
    {
        string[] implementation =
        [
            "Directory.Build.props", "Directory.Packages.props", $"eng/contracts/{trial.Protocol}.md",
            ConsoleFolder + "/Program.cs", ConsoleFolder + "/R3LocalBasisObservation.csproj",
            .. trial.ConsoleFiles.Append("ProtocolRun").Order(StringComparer.Ordinal).Select(name => $"eng/diagnostics/R3Protocol/{name}.cs"),
            "eng/diagnostics/R3Protocol/R3Protocol.csproj",
        ];
        string[] inputs =
        [
            .. trial.InputFiles,
            .. trial.ParentProtocols.SelectMany(id => new[]
            {
                $"eng/{id}-contract.json", $"eng/{id}-returned.json", $"eng/frozen-evidence/{id}/manifest.json",
            }),
        ];
        object[] Pin(string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.WriteNew(contractPath, Json(new
        {
            schema = trial.Protocol + "-v1",
            policy = trial.Policy,
            unchanged_baseline = evidence.Load($"eng/{trial.ParentProtocols[^1]}-contract.json").GetProperty("unchanged_baseline"),
            output,
            incoming_commit = "unavailable: source archive without git history; identity given by the pinned trees and files",
            implementation_files = Pin(implementation),
            frozen_inputs = Pin(inputs),
        }));
        Authenticate();
        return "PASS-CONTRACT-WRITTEN " + trial.Protocol;
    }

    private void Authenticate(bool returned = false)
    {
        JsonElement contract = evidence.Authenticate(trial.Protocol, returned);
        Require(JsonExtensions.Difference(contract.GetProperty("policy"), trial.Policy.ToElement()) is null, "Policy drift");
    }

    private string Preexecute()
    {
        Authenticate();
        Require(!evidence.Exists(output + "/batch-001") && !evidence.Exists(output + "/03-measurements.jsonl"), "Existing execution retained");
        Require(evidence.Exists(Binary), "Build the local-basis console first");
        evidence.Write(output + "/00-domain-fixtures.log", RunConsole("--self-test"));
        object[] requested = trial.Requests();
        byte[] predictions = Json(trial.Predictions());
        byte[] requests = Json(requested);
        evidence.Write(output + "/01-predictions.json", predictions);
        byte[] token = Json(new
        {
            status = "PASS-PREEXECUTION",
            contract_sha256 = Digest(evidence.Read(contractPath)),
            fixtures = trial.Fixtures(),
            runtime_steps = 0,
            recipes = requested.Length,
            predictions_sha256 = Digest(predictions),
            assemblies = Assemblies(),
            requests_sha256 = Digest(requests),
        });
        foreach (string folder in (string[])[output, output + "/batch-001"])
        {
            evidence.Write(folder + "/01-requests.json", requests);
            evidence.Write(folder + "/02-preexecution.json", token);
        }

        return Encoding.UTF8.GetString(RunConsole(evidence.Root, trial.Protocol, "1", "--validate-only")).Trim();
    }

    private string Execute()
    {
        Authenticate();
        Require(!evidence.Exists(output + "/batch-001/03-measurements.jsonl"), "Existing execution retained");
        VerifyProspectiveInputs(name => evidence.Read(output + "/" + name));
        evidence.WriteNew(output + "/execution.log", RunConsole(evidence.Root, trial.Protocol, "1"));
        byte[] measurements = evidence.Read(output + "/batch-001/03-measurements.jsonl");
        evidence.WriteNew(output + "/03-measurements.jsonl", measurements);
        JsonElement analysis = trial.Analyze(ParseLines(measurements));
        evidence.WriteNew(output + "/04-analysis.json", Json(analysis));
        return trial.Summary(analysis);
    }

    private string Freeze()
    {
        Authenticate();
        VerifyProspectiveInputs(name => evidence.Read(output + "/" + name));
        VerifyAnalysis(name => evidence.Read(output + "/" + name));
        string folder = "eng/frozen-evidence/" + trial.Protocol;
        List<object> files = [];
        foreach (string name in Payloads)
        {
            byte[] data = evidence.Read(output + "/" + name);
            bool compress = name.EndsWith(".jsonl", StringComparison.Ordinal);
            string storedName = compress ? name + ".gz" : name;
            byte[] stored = compress ? Compress(data) : data;
            evidence.WriteNew(folder + "/" + storedName, stored);
            files.Add(new { file = name, stored = storedName, bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(stored) });
        }

        byte[] manifest = Json(new { schema = trial.Protocol + "-frozen-v1", files });
        evidence.WriteNew(folder + "/manifest.json", manifest);
        evidence.WriteNew($"eng/{trial.Protocol}-returned.json", Json(new
        {
            schema = trial.Protocol + "-returned-v1",
            contract_sha256 = Digest(evidence.Read(contractPath)),
            manifest_sha256 = Digest(manifest),
        }));
        return "PASS-FROZEN " + trial.Protocol;
    }

    private string Review()
    {
        Authenticate(returned: true);
        Dictionary<string, byte[]> frozen = evidence.Frozen(trial.Protocol);
        VerifyProspectiveInputs(name => frozen[name]);
        return trial.Summary(VerifyAnalysis(name => frozen[name])) + "\noffline review; zero runtime steps";
    }

    private JsonElement VerifyAnalysis(Func<string, byte[]> read)
    {
        JsonElement analysis = Parse(read("04-analysis.json"));
        string? drift = JsonExtensions.Difference(trial.Analyze(ParseLines(read("03-measurements.jsonl"))), analysis);
        Require(drift is null, "Analysis drift: " + drift);
        return analysis;
    }

    private void VerifyProspectiveInputs(Func<string, byte[]> read)
    {
        string? drift = JsonExtensions.Difference(Parse(read("01-predictions.json")), trial.Predictions().ToElement())
            ?? JsonExtensions.Difference(Parse(read("01-requests.json")), trial.Requests().ToElement());
        Require(drift is null, "Prospective input drift: " + drift);
    }

    private object[] Assemblies() =>
        Directory.GetFiles(Path.GetDirectoryName(Path.Combine(evidence.Root, Binary))!, "*.dll")
            .Order(StringComparer.Ordinal)
            .Select(path => (object)new { file = Path.GetFileName(path), sha256 = Digest(File.ReadAllBytes(path)) })
            .ToArray();

    private byte[] RunConsole(params string[] arguments)
    {
        ProcessStartInfo start = new("dotnet") { WorkingDirectory = evidence.Root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in (string[])[Path.Combine(evidence.Root, Binary), .. arguments])
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Require(process.ExitCode == 0, "Measurement console failed: " + errors.Result);
        return Encoding.UTF8.GetBytes(text);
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
