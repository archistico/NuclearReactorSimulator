using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using R3Protocol;
using static R3Protocol.Evidence;

namespace P3DriftOwner;

internal sealed class Judgement(Evidence evidence)
{
    private const string Id = "p3r1-drift-owner92";
    private const string Trial = "r4-materiality-recheck74";
    private const string Baseline = "vr4-decay-heat87";
    private const string Folder = "eng/diagnostics/P3DriftOwner/";
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string Output = $"artifacts/{Id}/";
    private const string OfflinePath = Output + "offline.json";
    private const string AnalysisPath = Output + "analysis.json";
    private const string Suction = "suction";
    private const string Header = "pressure";
    private const int From = 900, To = 3600;
    private const double OffsetKg = 5, FlowEffect = 2;
    private static readonly string[] Runs = ["same", "more", "less"];

    private static object Policy => new
    {
        interval_seconds = new[] { From, To },
        A = "suction mass identical in every recorded state of trial 74; node masses add up to the plant mass change within 1e-6 kg",
        B = "recorded pressures of suction and pressure given back by C4 within 1 Pa; suction pressure rise in IF97 within 5% of C4",
        C = "suction pressure contributes at least 90% of the pump flow change; pump boost at most 10%",
        D = "minutes identical to trial 74; recirculation equals pump flow within 1e-9 kg/s at every step, never inventory limited; suction energy change rebuilt within 1%",
        E = $"suction starts with {OffsetKg} kg more or less at equal specific energy; offset kept within 1e-6 kg in every minute; final flow at least {FlowEffect} kg/s higher with more, lower with less",
        rules = new[] { "ADR 0082: recirculated liquid equals pump flow", "ADR 0029: drum separation moves mass without creating it" },
        outcomes = new[] { "CANONICAL-CONTRACT-CONTRADICTION", "COHERENT-SLOW-REDISTRIBUTION", "INCONCLUSIVE" },
        plant_runs = Runs.Length,
        attempts = 1,
    };

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "offline" => Text(Offline()),
        "execute" => Execute(),
        "freeze" => Freeze(),
        _ => Review(),
    };

    public string Record(string name)
    {
        Authenticate(false);
        Require(Runs.Contains(name) && evidence.Exists(OfflinePath), "Runs start only from execute");
        using StreamWriter writer = new(new FileStream(Path.Combine(evidence.Root, Output + name + ".jsonl"), FileMode.CreateNew), new UTF8Encoding(false));
        new Plant(name == "more" ? OffsetKg : name == "less" ? -OffsetKg : 0).Record(writer, To);
        return "RECORDED " + name;
    }

    /// <summary>The flow is the root of (suction + boost - header) / resistance, so its change splits exactly, minute by minute.</summary>
    private static double[] Split(double[][] states, double resistance)
    {
        double[] parts = new double[3];
        for (int i = 1; i < states.Length; i++)
        {
            double Flow(double[] s) => Math.Sqrt(Math.Max(0, (s[0] + s[1] - s[2]) / resistance));
            double sum = resistance * (Flow(states[i]) + Flow(states[i - 1]));
            for (int k = 0; k < 3; k++)
            {
                parts[k] += (k == 2 ? -1 : 1) * (states[i][k] - states[i - 1][k]) / sum;
            }
        }

        return parts;
    }

    /// <summary>With the search up to the saturation boundary that judgement 76 introduced for trial 74.</summary>
    private static double If97(double volume, double energy)
    {
        IapwsIf97Reference.SearchToBoundary = true;
        return IapwsIf97Reference.TryResolveRegion1FromSpecificVolumeAndInternalEnergy(volume, energy, out var liquid) ? liquid.PressureMegapascals * 1e6
        : IapwsIf97Reference.TryResolveSaturatedMixtureFromSpecificVolumeAndInternalEnergy(volume, energy, out var mixture) ? mixture.PressureMegapascals * 1e6 : double.NaN;
    }

    private static JsonElement Node(JsonElement minute, string id) => minute.Items("Nodes").Single(n => n.Text("Id") == id);

    private static double[] Series(IEnumerable<JsonElement> minutes, string id, string quantity) => [.. minutes.Select(m => Node(m, id).Number(quantity))];

    private JsonElement[] Trial74() => ParseLines(evidence.Frozen(Trial)["run-1/candidate-load.jsonl"]);

    /// <summary>Parts A, B and C: only the records of trial 74.</summary>
    private JsonElement Offline()
    {
        JsonElement[] all = Trial74(), minutes = [.. all.Where(r => r.Text("Kind") == "minute")];
        JsonElement[] window = [.. minutes.Where(m => m.GetProperty("Elapsed").GetInt32() is >= From and <= To)];
        double[] masses = Series(all.Where(r => r.Text("Kind") is "minute" or "preparation-nodes"), Suction, "MassKg");
        var budget = window[0].Items("Nodes").Select(n => new { node = n.Text("Id"), change_kg = Node(window[^1], n.Text("Id")).Number("MassKg") - n.Number("MassKg") }).ToArray();
        double plant = all.Where(r => r.Text("Kind") == "second" && r.GetProperty("Elapsed").GetInt32() is From or To).Select(r => r.Numbers("Observables")[5]).ToArray() is [double first, double last] ? last - first : double.NaN;
        bool a = masses.Distinct().Count() == 1 && Math.Abs(budget.Sum(b => b.change_kg) - plant) <= 1e-6;

        ReferenceConsistentTabulatedInverseResolver c4 = new();
        double C4(double v, double u) => c4.TryResolve(v, u, out var state) ? state.PressureMegapascals * 1e6 : double.NaN;
        double Rebuilt(JsonElement n, Func<double, double, double> model) => model(n.Number("VolumeM3") / n.Number("MassKg"), n.Number("EnergyJ") / n.Number("MassKg"));
        double mismatch = window.SelectMany(m => new[] { Node(m, Suction), Node(m, Header) }).Max(n => Math.Abs(Rebuilt(n, C4) - n.Number("PressurePa")));
        double rise = Node(window[^1], Suction).Number("PressurePa") - Node(window[0], Suction).Number("PressurePa");
        double reference = Rebuilt(Node(window[^1], Suction), If97) - Rebuilt(Node(window[0], Suction), If97);
        bool b = mismatch <= 1 && Math.Abs(reference / rise - 1) <= 0.05;

        JsonElement pump = window[0].Items("Paths").Single(p => p.Text("Id") == "MCP");
        double[][] states = [.. window.Select(m => (double[])[Node(m, Suction).Number("PressurePa"), m.Items("Paths").Single(p => p.Text("Id") == "MCP").Number("BoostPa"), Node(m, Header).Number("PressurePa")])];
        double[] parts = Split(states, pump.Number("Resistance"));
        double change = window[^1].Items("Paths")[0].Number("FlowKgS") - window[0].Items("Paths")[0].Number("FlowKgS");
        bool c = change > 0 && parts[0] >= 0.9 * change && Math.Abs(parts[1]) <= 0.1 * change && Math.Abs(parts.Sum() - change) <= 0.05;
        double[] drum = Series(window, "drum", "PressurePa");
        return new
        {
            A = new { pass = a, suction_mass_kg = masses[0], recorded_states = masses.Length, distinct_values = masses.Distinct().Count(), plant_change_kg = plant, budget },
            B = new { pass = b, largest_c4_mismatch_pa = mismatch, suction_rise_pa = rise, suction_rise_if97_pa = reference, drum_rise_pa = drum[^1] - drum[0] },
            C = new { pass = c, flow_change_kg_s = change, from_suction_pressure = parts[0], from_pump_boost = parts[1], from_header_pressure = parts[2] },
            agree = a && b && c,
        }.ToElement();
    }

    /// <summary>Parts D and E: three new runs.</summary>
    private static JsonElement Online(JsonElement[] trial, JsonElement[][] runs)
    {
        JsonElement[][] minutes = [.. runs.Select(r => r.Where(l => l.Text("Kind") == "minute").ToArray())];
        JsonElement[] ends = [.. runs.Select(r => r[^1])];
        bool complete = ends.All(e => e.Text("Kind") == "end" && e.Flag("Completed")) && minutes.All(m => m.Length == 61);
        if (!complete)
        {
            return new { complete, ends, D = new { pass = false }, E = new { pass = false } }.ToElement();
        }

        JsonElement[] old = [.. trial.Where(r => r.Text("Kind") == "minute")];
        int identical = minutes[0].Zip(old).Count(p => p.First.GetProperty("LogicalStep").GetInt64() == p.Second.GetProperty("LogicalStep").GetInt64()
            && p.First.Items("Nodes").All(n => Node(p.Second, n.Text("Id")) is JsonElement o && new[] { "MassKg", "EnergyJ", "PressurePa", "TemperatureC" }.All(q => n.Number(q).Equals(o.Number(q))))
            && p.Second.Items("Paths").Take(3).All(path => p.First.GetProperty("Flows").Number(path.Text("Id")).Equals(path.Number("FlowKgS"))));
        JsonElement start = minutes[0].Single(m => m.GetProperty("Elapsed").GetInt32() == From), stop = minutes[0][^1];
        Dictionary<string, double> passed = Plant.Names.Zip(stop.Numbers("Totals").Zip(start.Numbers("Totals"), (x, y) => x - y)).ToDictionary(p => p.First, p => p.Second);
        double heated = Node(stop, Suction).Number("EnergyJ") - Node(start, Suction).Number("EnergyJ"), rebuilt = passed["RecirculationJ"] - passed["SuctionOutflowJ"];
        double drum = Node(stop, "drum").Number("MassKg") - Node(start, "drum").Number("MassKg");
        bool rule82 = ends[0].Number("LargestMismatchKgS") <= 1e-9 && ends[0].GetProperty("InventoryLimitedSteps").GetInt64() == 0, rule29 = ends[0].Number("LargestSeparationResidualKgS") <= 1e-9;
        bool d = identical == 61 && Math.Abs(rebuilt / heated - 1) <= 0.01;

        double[] mass = Series(minutes[0], Suction, "MassKg");
        double Drift(int run, double offset) => Series(minutes[run], Suction, "MassKg").Zip(mass, (x, y) => Math.Abs(x - y - offset)).Max();
        double[] flows = [.. minutes.Select(m => m[^1].GetProperty("Flows").Number("MCP"))];
        double kept = Math.Max(Drift(1, OffsetKg), Drift(2, -OffsetKg));
        bool e = kept <= 1e-6 && flows[1] - flows[0] >= FlowEffect && flows[0] - flows[2] >= FlowEffect;
        return new
        {
            complete,
            ends,
            D = new { pass = d, identical_minutes = identical, rule_0082_respected = rule82, rule_0029_respected = rule29, suction_heating_j = heated, suction_heating_rebuilt_j = rebuilt, passed, feedwater_into_drum_kg = drum + passed["RecirculationKg"] + passed["SteamKg"] - passed["ReturnKg"] },
            E = new
            {
                pass = e,
                largest_offset_change_kg = kept,
                final_flow_kg_s = flows,
                curves = new[] { 0, 5, 10, 15, 20, 30, 45, 60 }.Select(t => new { minute = t, suction_mpa = minutes.Select(m => Node(m[t], Suction).Number("PressurePa") / 1e6).ToArray(), drum_mpa = minutes.Select(m => Node(m[t], "drum").Number("PressurePa") / 1e6).ToArray(), flow_kg_s = minutes.Select(m => m[t].GetProperty("Flows").Number("MCP")).ToArray() }).ToArray(),
            },
        }.ToElement();
    }

    private static string Decide(bool offline, bool complete, bool d, bool e, bool rules) =>
        !(offline && complete && d && e) ? "INCONCLUSIVE" : rules ? "COHERENT-SLOW-REDISTRIBUTION" : "CANONICAL-CONTRACT-CONTRADICTION";

    private string Fixtures()
    {
        double[] parts = Split([[2e6, 1e6, 2.5e6], [3e6, 1e6, 2.6e6], [4e6, 1.5e6, 3e6]], 50);
        double change = Math.Sqrt(2.5e6 / 50) - Math.Sqrt(0.5e6 / 50);
        Require(Math.Abs(parts.Sum() - change) < 1e-9 && parts[0] > 0 && parts[1] > 0 && parts[2] < 0, "Flow split");
        Require(Math.Abs(If97(IapwsIf97Reference.Region1(550, 9).SpecificVolumeCubicMetresPerKilogram, IapwsIf97Reference.Region1(550, 9).SpecificInternalEnergyJoulesPerKilogram) - 9e6) < 10, "IF97 round trip");
        (string Expected, string Actual)[] cases =
        [
            ("COHERENT-SLOW-REDISTRIBUTION", Decide(true, true, true, true, true)), ("CANONICAL-CONTRACT-CONTRADICTION", Decide(true, true, true, true, false)), ("INCONCLUSIVE", Decide(false, true, true, true, true)),
            ("INCONCLUSIVE", Decide(true, false, true, true, true)), ("INCONCLUSIVE", Decide(true, true, false, true, false)), ("INCONCLUSIVE", Decide(true, true, true, false, true)),
        ];
        Require(cases.All(c => c.Expected == c.Actual), "Decision table");

        // The state that the original search missed, against the independent value of diagnosis 75.
        JsonElement[] trial = [.. Trial74().Where(l => l.Text("Kind") == "minute")];
        JsonElement missed = Node(trial.Single(m => m.GetProperty("LogicalStep").GetInt64() == 92787), Suction);
        Require(Math.Abs(If97(missed.Number("VolumeM3") / missed.Number("MassKg"), missed.Number("EnergyJ") / missed.Number("MassKg")) - 6356145.924) < 1, "IF97 near saturation");

        // The judge of the new runs, on invented ones: trial 74 copied, with the offset kept or slowly lost.
        double heat = Node(trial[^1], Suction).Number("EnergyJ") - Node(trial[15], Suction).Number("EnergyJ");
        JsonElement[] Invented(double offset, double flow, double kept = 1) =>
        [
            .. trial.Select((m, i) => new
            {
                Kind = "minute",
                Elapsed = m.GetProperty("Elapsed").GetInt32(),
                LogicalStep = m.GetProperty("LogicalStep").GetInt64(),
                Nodes = m.Items("Nodes").Select(n => new { Id = n.Text("Id"), VolumeM3 = n.Number("VolumeM3"), MassKg = n.Number("MassKg") + (n.Text("Id") == Suction ? offset * (i == 60 ? kept : 1) : 0), EnergyJ = n.Number("EnergyJ"), PressurePa = n.Number("PressurePa"), TemperatureC = n.Number("TemperatureC") }).ToArray(),
                Flows = m.Items("Paths").Take(3).ToDictionary(p => p.Text("Id"), p => p.Number("FlowKgS") + flow),
                Totals = Plant.Names.Select(name => name == "RecirculationJ" ? heat * (i - 15) / 45 : 0).ToArray(),
            }.ToElement()),
            new { Kind = "end", Completed = true, LargestMismatchKgS = 0, LargestSeparationResidualKgS = 0, InventoryLimitedSteps = 0 }.ToElement(),
        ];
        bool Passes(string part, params JsonElement[][] runs) => Online(trial, runs).GetProperty(part).Flag("pass");
        JsonElement[] same = Invented(0, 0), more = Invented(5, 3), less = Invented(-5, -3);
        Require(Passes("D", same, more, less) && Passes("E", same, more, less), "Judge of good runs");
        Require(!Passes("D", more, more, less) && !Passes("E", same, Invented(5, 3, 0.9), less) && !Passes("E", same, Invented(5, 1), less) && !Passes("E", same, more, Invented(-5, 3)), "Judge of bad runs");

        // Recorder check: one second at 5 MWe, without the load rise.
        foreach (double offset in new[] { 0, OffsetKg, -OffsetKg })
        {
            StringWriter writer = new();
            new Plant(offset).Record(writer, 1, loadRise: false);
            JsonElement[] rows = ParseLines(Encoding.UTF8.GetBytes(writer.ToString()));
            Require(rows is [_, _, var end] && end.Flag("Completed") && end.GetProperty("Steps").GetInt64() == 100 && rows[1].Numbers("Totals")[1] > 50, "Recorder: " + rows[^1].GetRawText());
        }

        return $"PASS-P3R1-FIXTURES {cases.Length} decisions; recorder checked for one second at 5 MWe, no load rise";
    }

    private string WriteContract()
    {
        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.Authenticate(Baseline);
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Policy,
            unchanged_baseline = evidence.Load($"eng/{Baseline}-contract.json").GetProperty("unchanged_baseline"),
            implementation_files = Pin([$"eng/contracts/{Id}.md", "eng/contracts/p3r1-drift-owner-planning91.md", "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs", "eng/diagnostics/R4Judgement76/IapwsIf97Reference.cs",
                .. new[] { "Judgement.cs", "Plant.cs", "Program.cs", "P3DriftOwner.csproj" }.Select(f => Folder + f)]),
            frozen_inputs = Pin("docs/adr/0082-steam-drum-liquid-recirculation-closes-on-circulation-demand.md", "docs/adr/0029-steam-drum-separation-is-staged-internal-transfer.md", $"eng/{Trial}-returned.json"),
        }));
        Authenticate(false);
        return "PASS-CONTRACT-WRITTEN " + Id;
    }

    private void Authenticate(bool returned) =>
        Require(JsonExtensions.Difference(evidence.Authenticate(Id, returned).GetProperty("policy"), Policy.ToElement()) is null, "Policy drift");

    private string Execute()
    {
        Authenticate(false);
        Require(!evidence.Exists(OfflinePath), "Existing execution retained");
        JsonElement offline = Offline();
        evidence.WriteNew(OfflinePath, Json(offline));
        if (offline.Flag("agree"))
        {
            Process[] started = [.. Runs.Select(name => Process.Start(new ProcessStartInfo(Environment.ProcessPath!, ["run", name]) { WorkingDirectory = evidence.Root }) ?? throw new IOException("Process " + name))];
            foreach (Process process in started)
            {
                process.WaitForExit();
            }
        }

        JsonElement analysis = Judge(name => evidence.Exists(Output + name) ? evidence.Read(Output + name) : null);
        evidence.WriteNew(AnalysisPath, Json(analysis));
        return Text(analysis);
    }

    private JsonElement Judge(Func<string, byte[]?> read)
    {
        JsonElement offline = Offline();
        byte[]?[] files = offline.Flag("agree") ? [.. Runs.Select(name => read(name + ".jsonl"))] : [];
        JsonElement? online = files.Length == Runs.Length && files.All(f => f is not null) ? Online(Trial74(), [.. files.Select(f => ParseLines(f!))]) : null;
        string outcome = online is JsonElement o
            ? Decide(true, o.Flag("complete"), o.GetProperty("D").Flag("pass"), o.GetProperty("E").Flag("pass"), o.Flag("complete") && o.GetProperty("D").Flag("rule_0082_respected") && o.GetProperty("D").Flag("rule_0029_respected"))
            : "INCONCLUSIVE";
        return new { outcome, offline, online, production_default_changed = false }.ToElement();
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
        foreach (string name in Runs.Select(r => r + ".jsonl").Where(n => evidence.Exists(Output + n)))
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
