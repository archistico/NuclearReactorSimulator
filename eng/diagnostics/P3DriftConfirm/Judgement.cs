using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using R3Protocol;
using static R3Protocol.Evidence;

namespace P3DriftConfirm;

internal sealed class Judgement(Evidence evidence)
{
    private const string Id = "p3r1-drift-confirm94";
    private const string Previous = "p3r1-drift-owner92";
    private const string Folder = "eng/diagnostics/P3DriftConfirm/";
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string Output = $"artifacts/{Id}/";
    private const string StartedPath = Output + "started.json";
    private const string AnalysisPath = Output + "analysis.json";
    private const string Suction = "suction";
    private const double Kept = 0.999, FlowEffect = 4;
    private static readonly (string Name, double OffsetKg, int Seconds)[] Runs = [("origin", 5, 60), ("more", 10, 3600), ("less", -10, 3600)];

    private static object Policy => new
    {
        origin = "5 kg more, first minute: both minutes identical to run more of 92; steps replaced by the corrected solution account for the suction mass change within 1%",
        causal = $"10 kg more and 10 kg less, one hour: between {Kept} and {2 - Kept} of the offset at every minute; final flow at least {FlowEffect} kg/s higher with more, lower with less; reference is run same of 92",
        rule_0082 = "reported, not decisive: suction mass change of every step is recirculation minus applied pump flow",
        outcomes = new[] { "CAUSE-CONFIRMED-PENDING-REVIEW", "INCONCLUSIVE" },
        plant_runs = Runs.Length,
        attempts = 1,
    };

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        _ => Review(),
    };

    public string Record(string name)
    {
        Authenticate(false);
        Require(Runs.Any(r => r.Name == name) && evidence.Exists(StartedPath), "Runs start only from execute");
        (_, double offset, int seconds) = Runs.Single(r => r.Name == name);
        using StreamWriter writer = new(new FileStream(Path.Combine(evidence.Root, Output + name + ".jsonl"), FileMode.CreateNew), new UTF8Encoding(false));
        new Plant(offset).Record(writer, seconds, everyStep: name == "origin");
        return "RECORDED " + name;
    }

    private static JsonElement[] Minutes(JsonElement[] run) => [.. run.Where(l => l.Text("Kind") == "minute")];

    private static double Mass(JsonElement minute) => minute.Items("Nodes").Single(n => n.Text("Id") == Suction).Number("MassKg");

    private static double Flow(JsonElement minute) => minute.GetProperty("Flows").Number("MCP");

    private static JsonElement Compare(JsonElement[] same, JsonElement[] oldMore, JsonElement[] origin, JsonElement[] more, JsonElement[] less)
    {
        JsonElement[] ends = [origin[^1], more[^1], less[^1]];
        JsonElement[] reference = Minutes(same), first = Minutes(origin), up = Minutes(more), down = Minutes(less);
        if (!ends.All(e => e.Text("Kind") == "end" && e.Flag("Completed")) || first.Length != 2 || up.Length != 61 || down.Length != 61)
        {
            return new { outcome = "INCONCLUSIVE", ends }.ToElement();
        }

        bool repeated = first.Zip(Minutes(oldMore)).All(p => new[] { "Nodes", "Flows", "LogicalStep" }.All(q => JsonExtensions.Difference(p.First.GetProperty(q), p.Second.GetProperty(q)) is null));
        double change = Mass(first[1]) - Mass(first[0]), explained = ends[0].Number("CorrectedChangeKg");
        bool originPass = repeated && change != 0 && Math.Abs((explained / change) - 1) <= 0.01;

        double[] Shares(JsonElement[] run, double offset) => [.. run.Zip(reference, (m, r) => (Mass(m) - Mass(r)) / offset)];
        double[] shares = [.. Shares(up, 10), .. Shares(down, -10)];
        double[] flows = [Flow(reference[^1]), Flow(up[^1]), Flow(down[^1])];
        bool causalPass = shares.All(s => s >= Kept && s <= 2 - Kept) && flows[1] - flows[0] >= FlowEffect && flows[0] - flows[2] >= FlowEffect;
        return new
        {
            outcome = originPass && causalPass ? "CAUSE-CONFIRMED-PENDING-REVIEW" : "INCONCLUSIVE",
            origin = new { pass = originPass, repeated, change_kg = change, in_corrected_steps_kg = explained, steps = origin.Count(l => l.Text("Kind") == "step") },
            causal = new { pass = causalPass, smallest_share = shares.Min(), largest_share = shares.Max(), final_flow_kg_s = flows },
            ends,
            production_default_changed = false,
        }.ToElement();
    }

    private string Fixtures()
    {
        Dictionary<string, byte[]> frozen = evidence.Frozen(Previous);
        JsonElement[] same = ParseLines(frozen["same.jsonl"]), old = ParseLines(frozen["more.jsonl"]);
        JsonElement End(double corrected) => new { Kind = "end", Completed = true, CorrectedChangeKg = corrected }.ToElement();
        JsonElement[] Invented(double offset, double flow, double kept = 1) => [.. Minutes(same).Select((m, i) => new
        {
            Kind = "minute",
            Nodes = new[] { new { Id = Suction, MassKg = Mass(m) + (offset * (i == 30 ? kept : 1)) } },
            Flows = new { MCP = Flow(m) + flow },
        }.ToElement()), End(0)];
        double change = Mass(Minutes(old)[1]) - Mass(Minutes(old)[0]);
        JsonElement[] origin = [.. Minutes(old).Take(2), End(change)], more = Invented(10, 6), less = Invented(-10, -6);
        string Outcome(JsonElement[] o, JsonElement[] m, JsonElement[] l) => Compare(same, old, o, m, l).Text("outcome");
        Require(Outcome(origin, more, less) == "CAUSE-CONFIRMED-PENDING-REVIEW", "Good runs");
        JsonElement[][][] bad =
        [
            [[.. Minutes(old).Take(2), End(change * 0.9)], more, less], [[.. Minutes(same).Take(2), End(change)], more, less], [origin, Invented(10, 6, 0.998), less], [origin, Invented(10, 6, 1.002), less],
            [origin, more, Invented(-10, 6)], [origin, Invented(10, 3), less], [origin, more[..^5], less],
        ];
        Require(bad.All(b => Outcome(b[0], b[1], b[2]) == "INCONCLUSIVE"), "Bad runs");
        foreach (double offset in new[] { 5d, 10, -10 })
        {
            StringWriter writer = new();
            new Plant(offset).Record(writer, 1, everyStep: true, loadRise: false);
            JsonElement[] rows = ParseLines(Encoding.UTF8.GetBytes(writer.ToString()));
            Require(rows[^1].Flag("Completed") && rows[^1].GetProperty("Steps").GetInt64() == 100 && Minutes(rows).Length == 2, "Recorder: " + rows[^1].GetRawText());
        }

        return "PASS-P3R1-CONFIRM-FIXTURES 1 good and 7 bad cases; recorder checked for one second at 5 MWe, no load rise";
    }

    private string WriteContract()
    {
        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.Authenticate(Previous);
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Policy,
            unchanged_baseline = evidence.Load($"eng/{Previous}-contract.json").GetProperty("unchanged_baseline"),
            implementation_files = Pin([$"eng/contracts/{Id}.md", "eng/contracts/p3r1-drift-owner-review93.md", "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs",
                .. new[] { "Judgement.cs", "Plant.cs", "Program.cs", "P3DriftConfirm.csproj" }.Select(f => Folder + f)]),
            frozen_inputs = Pin($"eng/{Previous}-returned.json"),
        }));
        Authenticate(false);
        return "PASS-CONTRACT-WRITTEN " + Id;
    }

    private void Authenticate(bool returned) =>
        Require(JsonExtensions.Difference(evidence.Authenticate(Id, returned).GetProperty("policy"), Policy.ToElement()) is null, "Policy drift");

    private string Execute()
    {
        Authenticate(false);
        Require(!evidence.Exists(StartedPath), "Existing execution retained");
        evidence.WriteNew(StartedPath, Json(new { schema = Id + "-started-v1" }));
        Process[] started = [.. Runs.Select(run => Process.Start(new ProcessStartInfo(Environment.ProcessPath!, ["run", run.Name]) { WorkingDirectory = evidence.Root }) ?? throw new IOException("Process " + run.Name))];
        foreach (Process process in started)
        {
            process.WaitForExit();
        }

        JsonElement analysis = Judge(name => evidence.Exists(Output + name) ? evidence.Read(Output + name) : null);
        evidence.WriteNew(AnalysisPath, Json(analysis));
        return Text(analysis);
    }

    private JsonElement Judge(Func<string, byte[]?> read)
    {
        byte[]?[] files = [.. Runs.Select(run => read(run.Name + ".jsonl"))];
        if (files.Any(f => f is null or { Length: 0 }))
        {
            return new { outcome = "INCONCLUSIVE", missing = Runs.Zip(files).Where(p => p.Second is null or { Length: 0 }).Select(p => p.First.Name) }.ToElement();
        }

        Dictionary<string, byte[]> frozen = evidence.Frozen(Previous);
        JsonElement[][] runs = [.. files.Select(f => ParseLines(f!))];
        return Compare(ParseLines(frozen["same.jsonl"]), ParseLines(frozen["more.jsonl"]), runs[0], runs[1], runs[2]);
    }

    private static string Text(JsonElement a) => JsonSerializer.Serialize(a, new JsonSerializerOptions { WriteIndented = true });

    private string Freeze()
    {
        Authenticate(false);
        byte[] analysis = evidence.Read(AnalysisPath);
        List<object> files = [];
        void Add(string file, byte[] data, bool pack)
        {
            byte[] stored = data;
            if (pack)
            {
                using MemoryStream target = new();
                using (GZipStream gzip = new(target, CompressionLevel.SmallestSize, leaveOpen: true))
                {
                    gzip.Write(data);
                }

                stored = target.ToArray();
            }

            string name = file + (pack ? ".gz" : "");
            evidence.WriteNew($"eng/frozen-evidence/{Id}/{name}", stored);
            files.Add(new { file, stored = name, bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(stored) });
        }

        Require(JsonExtensions.Difference(Judge(name => evidence.Exists(Output + name) ? evidence.Read(Output + name) : null), Parse(analysis)) is null, "Analysis drift");
        Add("analysis.json", analysis, false);
        foreach (string name in Runs.Select(r => r.Name + ".jsonl").Where(n => evidence.Exists(Output + n)))
        {
            Add(name, evidence.Read(Output + name), true);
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
        JsonElement analysis = Parse(frozen["analysis.json"]);
        string? drift = JsonExtensions.Difference(Judge(name => frozen.GetValueOrDefault(name)), analysis);
        Require(drift is null, "Analysis drift: " + drift);
        return $"{analysis.Text("outcome")}\noffline review; zero plant steps";
    }
}
