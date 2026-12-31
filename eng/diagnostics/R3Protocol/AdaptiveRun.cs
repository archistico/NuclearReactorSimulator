using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>Freezes requests and predictions, then returns the measured records of one batch.</summary>
internal delegate JsonElement[] MeasureBatch(int batch, object[] requests, object predictions);

/// <summary>A search whose acquisition and offline review share one code path.</summary>
internal interface IAdaptiveSearch
{
    string Protocol { get; }

    string MeasurementConsole { get; }

    object Policy { get; }

    string[] ParentProtocols { get; }

    string[] InputFiles { get; }

    string[] ConsoleFiles { get; }

    JsonElement Run(MeasureBatch measure);

    string Fixtures();

    string Summary(JsonElement analysis);
}

/// <summary>
/// Contract, single adaptive acquisition, freeze and offline review of trials 32 and later. Requests and predictions of
/// every batch are written before that batch is measured. SearchRun stays pinned by trial 31.
/// </summary>
internal sealed class AdaptiveRun(Evidence evidence, IAdaptiveSearch search)
{
    private static readonly string[] BatchFiles = ["01-predictions.json", "01-requests.json", "02-preexecution.json", "03-measurements.jsonl", "execution.log"];

    private string Protocol => search.Protocol;

    private string ConsoleFolder => "eng/diagnostics/" + search.MeasurementConsole;

    private string Binary => $"{ConsoleFolder}/bin/Release/net10.0/{search.MeasurementConsole}.dll";

    private string Output => "artifacts/" + Protocol;

    private string ContractPath => $"eng/{Protocol}-contract.json";

    public string Run(string stage) => stage switch
    {
        "fixtures" => search.Fixtures(),
        "contract" => WriteContract(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        "review" => Review(),
        _ => throw new InvalidDataException("Unknown stage: " + stage),
    };

    private string WriteContract()
    {
        string[] implementation =
        [
            "Directory.Build.props", "Directory.Packages.props", $"eng/contracts/{Protocol}.md",
            ConsoleFolder + "/Program.cs", $"{ConsoleFolder}/{search.MeasurementConsole}.csproj",
            .. search.ConsoleFiles.Select(name => $"eng/diagnostics/R3Protocol/{name}.cs"), "eng/diagnostics/R3Protocol/R3Protocol.csproj",
        ];
        string[] inputs =
        [
            .. search.InputFiles,
            .. search.ParentProtocols.SelectMany(id => new[] { $"eng/{id}-contract.json", $"eng/{id}-returned.json", $"eng/frozen-evidence/{id}/manifest.json" }),
        ];
        object[] Pin(string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Protocol + "-v1",
            policy = search.Policy,
            unchanged_baseline = evidence.Load($"eng/{search.ParentProtocols[^1]}-contract.json").GetProperty("unchanged_baseline"),
            output = Output,
            incoming_commit = "unavailable: source archive without git history; identity given by the pinned trees and files",
            implementation_files = Pin(implementation),
            frozen_inputs = Pin(inputs),
        }));
        Authenticate();
        return "PASS-CONTRACT-WRITTEN " + Protocol;
    }

    private string Execute()
    {
        Authenticate();
        Require(!evidence.Exists(Output), "Existing execution retained");
        Require(evidence.Exists(Binary), "Build the measurement console first");
        evidence.WriteNew(Output + "/00-domain-fixtures.log", RunConsole("--self-test"));
        string fixtures = search.Fixtures();
        string contract = Digest(evidence.Read(ContractPath));
        object[] assemblies = Directory.GetFiles(Path.GetDirectoryName(Path.Combine(evidence.Root, Binary))!, "*.dll").Order(StringComparer.Ordinal)
            .Select(path => (object)new { file = Path.GetFileName(path), sha256 = Digest(File.ReadAllBytes(path)) }).ToArray();
        JsonElement analysis = search.Run((batch, requested, predicted) =>
        {
            string folder = $"{Output}/batch-{batch:D3}";
            byte[] requests = Json(requested);
            byte[] predictions = Json(predicted);
            evidence.WriteNew(folder + "/01-predictions.json", predictions);
            evidence.WriteNew(folder + "/01-requests.json", requests);
            evidence.WriteNew(folder + "/02-preexecution.json", Json(new
            {
                status = "PASS-PREEXECUTION",
                contract_sha256 = contract,
                fixtures,
                batch,
                recipes = requested.Length,
                predictions_sha256 = Digest(predictions),
                requests_sha256 = Digest(requests),
                assemblies,
            }));
            evidence.WriteNew(folder + "/execution.log", RunConsole(evidence.Root, Protocol, $"{batch}"));
            return ParseLines(evidence.Read(folder + "/03-measurements.jsonl"));
        });
        evidence.WriteNew(Output + "/04-analysis.json", Json(analysis));
        return search.Summary(analysis);
    }

    private string Freeze()
    {
        Authenticate();
        Replay(name => evidence.Read(Output + "/" + name));
        int batches = Parse(evidence.Read(Output + "/04-analysis.json")).GetProperty("batches").GetInt32();
        string folder = "eng/frozen-evidence/" + Protocol;
        List<object> files = [];
        foreach (string name in Enumerable.Range(1, batches).SelectMany(b => BatchFiles.Select(f => $"batch-{b:D3}/{f}")).Prepend("00-domain-fixtures.log").Append("04-analysis.json"))
        {
            byte[] data = evidence.Read(Output + "/" + name);
            bool compress = data.Length > 100_000;
            string flat = name.Replace('/', '.');
            byte[] stored = compress ? Compress(data) : data;
            evidence.WriteNew($"{folder}/{flat}{(compress ? ".gz" : "")}", stored);
            files.Add(new { file = name, stored = flat + (compress ? ".gz" : ""), bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(stored) });
        }

        byte[] manifest = Json(new { schema = Protocol + "-frozen-v1", files });
        evidence.WriteNew(folder + "/manifest.json", manifest);
        evidence.WriteNew($"eng/{Protocol}-returned.json", Json(new
        {
            schema = Protocol + "-returned-v1",
            contract_sha256 = Digest(evidence.Read(ContractPath)),
            manifest_sha256 = Digest(manifest),
        }));
        return "PASS-FROZEN " + Protocol;
    }

    private string Review()
    {
        Authenticate(returned: true);
        Dictionary<string, byte[]> frozen = evidence.Frozen(Protocol);
        return search.Summary(Replay(name => frozen[name])) + "\noffline review; zero runtime steps";
    }

    /// <summary>Runs the search again on stored records and requires identical requests, predictions and analysis.</summary>
    private JsonElement Replay(Func<string, byte[]> read)
    {
        JsonElement analysis = search.Run((batch, requested, predicted) =>
        {
            string folder = $"batch-{batch:D3}/";
            byte[] requests = read(folder + "01-requests.json");
            byte[] predictions = read(folder + "01-predictions.json");
            JsonElement token = Parse(read(folder + "02-preexecution.json"));
            Require(token.Text("requests_sha256") == Digest(requests) && token.Text("predictions_sha256") == Digest(predictions), "Prospective identity drift");
            string? change = JsonExtensions.Difference(Parse(requests), requested.ToElement()) ?? JsonExtensions.Difference(Parse(predictions), predicted.ToElement());
            Require(change is null, $"Prospective input drift in batch {batch}: {change}");
            return ParseLines(read(folder + "03-measurements.jsonl"));
        });
        string? drift = JsonExtensions.Difference(analysis, Parse(read("04-analysis.json")));
        Require(drift is null, "Analysis drift: " + drift);
        return analysis;
    }

    private void Authenticate(bool returned = false) =>
        Require(JsonExtensions.Difference(evidence.Authenticate(Protocol, returned).GetProperty("policy"), search.Policy.ToElement()) is null, "Policy drift");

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
