using System.IO.Compression;
using System.Text;
using System.Text.Json;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R5Reentry;

/// <summary>Fixtures, contract, one execution, freeze and offline review of the R5 comparison, repeated on the states of trial 120.</summary>
internal sealed class Reentry(Evidence evidence)
{
    private const string Id = "r5-vr2-reentry122";
    private const string Trial = "r4-materiality-recheck120";
    private const string Folder = "eng/diagnostics/R5FourthRun/";
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string AnalysisPath = $"artifacts/{Id}/analysis.json";
    private const string RowsPath = $"artifacts/{Id}/rows.csv";
    private const double Blocking = 0.25;
    private const WaterSteamThermodynamicClosureMode Candidate = WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain;
    private const WaterSteamThermodynamicClosureMode ExactV9 = WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain;

    private static object Policy => new
    {
        bands = new { quantitative = 0.02, bounded = 0.10, qualitative = Blocking },
        core_celsius = new[] { 200, 300 },
        self_check = 1e-8,
        phase_margin_kelvin = 0.05,
        phase_margin_quality = 1e-4,
        fraction_floor = 0.01,
        exact_v9_control = new { rows = 79, core_rows = 42, maximum = 7.472383651819435, pascals = new[] { 9842528.006210257, 40865454.12157356, 84723836.51819435 } },
        grid = "113 temperatures from 20.37 C every 2.83 C; 40 liquid, 30 mixture and up to 40 vapor states each; transport properties at the same temperatures",
        outcomes = new[] { "R5-PASS-PENDING-REVIEW", "R5-MODEL-DISCREPANCY-BLOCKING", "R5-REFERENCE-HARNESS-FAIL" },
        plant_steps = 0,
        attempts = 1,
        production_default_change = false,
        r5_passed_before_review = false,
    };

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        _ => Review(),
    };

    private static string Fixtures()
    {
        Require(Reference.SelfCheck() <= 1e-8, "IF97 self-check");
        string? control = Control([.. new Measure(ExactV9).Original()]);
        Require(control is null, "Exact-V9 control: " + control);

        double worst = 0;
        int states = 0;
        for (double kelvins = 295.3; kelvins < 610; kelvins += 7.9)
        {
            double saturation = Reference.Saturation(kelvins);
            foreach (WaterState known in new[] { Reference.Liquid(kelvins, saturation + 2e6), Reference.Mixture(kelvins, 1e-5), Reference.Mixture(kelvins, 0.9), Reference.Vapor(kelvins, saturation * 0.7), Reference.Vapor(kelvins, saturation * 0.99) })
            {
                WaterState? found = Reference.Invert(known.Volume, known.Energy);
                Require(found is { } f && f.Phase == known.Phase, $"IF97 inverse at {known}");
                worst = Math.Max(worst, Reference.Relative(found!.Value.Pascals, known.Pascals));
                states++;
            }
        }

        Require(worst <= 1e-5, $"IF97 inverse error {worst}");

        Row Good(string part, double error, bool decisive, string fault = "") => new(part, "x", "pressure", "p", 1, 1, error, decisive, fault);
        (string Expected, Row[] Rows)[] cases =
        [
            ("R5-PASS-PENDING-REVIEW", [Good("A", 0.25, true), Good("C", 0.9, false), Good("C", double.NaN, false, "UNRESOLVED"), Good("D", double.NaN, false, "PHASE")]),
            ("R5-MODEL-DISCREPANCY-BLOCKING", [Good("E", 0.2501, true)]), ("R5-MODEL-DISCREPANCY-BLOCKING", [Good("A", double.NaN, true, "UNRESOLVED")]),
            ("R5-MODEL-DISCREPANCY-BLOCKING", [Good("C", double.NaN, true, "PHASE")]), ("R5-MODEL-DISCREPANCY-BLOCKING", [Good("C", double.NaN, false, "NONFINITE")]),
            ("R5-REFERENCE-HARNESS-FAIL", [Good("D", double.NaN, true, "IF97-UNRESOLVED")]),
        ];
        foreach (var item in cases)
        {
            Require(Decide(item.Rows, 0, null, true) == item.Expected, "Judge fixture " + item.Expected);
        }

        Require(Decide([], 1e-7, null, true) == "R5-REFERENCE-HARNESS-FAIL" && Decide([], 0, "x", true) == "R5-REFERENCE-HARNESS-FAIL" && Decide([], 0, null, false) == "R5-MODEL-DISCREPANCY-BLOCKING", "Judge fixture harness");
        return $"PASS-R5-FIXTURES IF97 self-check {Reference.SelfCheck():G4}; inverse on {states} known states, largest pressure error {worst:G3}; Exact-V9 gives back VR2; {cases.Length + 3} judge cases";
    }

    private static string? Control(Row[] rows)
    {
        Row[] core = [.. rows.Where(r => r.Decisive)];
        double[] pressures = [.. rows.Where(r => r.Group == "liquid" && r.Quantity == "pressure" && r.Decisive).Select(r => r.Actual)];
        double maximum = core.Max(r => r.Error);
        return rows.Length != 79 || core.Length != 42 ? $"{rows.Length} rows, {core.Length} core"
            : Reference.Relative(maximum, 7.472383651819435) > 1e-12 ? $"maximum {maximum:R}"
            : !pressures.Zip([9842528.006210257, 40865454.12157356, 84723836.51819435]).All(p => Reference.Relative(p.First, p.Second) <= 1e-12) ? "pressures " + string.Join(' ', pressures)
            : null;
    }

    private static bool Blocks(Row row) =>
        row.Fault == "NONFINITE" || (row.Decisive && (row.Fault != "" || !(row.Error <= Blocking)));

    private static string Decide(Row[] rows, double selfCheck, string? control, bool repeated) =>
        !(selfCheck <= 1e-8) || control is not null || rows.Any(r => r.Fault == "IF97-UNRESOLVED") ? "R5-REFERENCE-HARNESS-FAIL"
        : !repeated || rows.Any(Blocks) ? "R5-MODEL-DISCREPANCY-BLOCKING"
        : "R5-PASS-PENDING-REVIEW";

    private string WriteContract()
    {
        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.Authenticate(Trial);
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Policy,
            unchanged_baseline = evidence.Load($"eng/{Trial}-contract.json").GetProperty("unchanged_baseline"),
            implementation_files = Pin([$"eng/contracts/{Id}.md", "eng/contracts/r5-vr2-reentry-planning78.md", "eng/diagnostics/R4Judgement76/IapwsIf97Reference.cs", "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs",
                "eng/diagnostics/R5Reentry/Measure.cs", "eng/diagnostics/R5Reentry/Reference.cs", .. new[] { "Program.cs", "R5FourthRun.csproj", "Reentry.cs" }.Select(f => Folder + f)]),
            frozen_inputs = Pin($"eng/{Trial}-contract.json", $"eng/{Trial}-returned.json", "eng/m10-final-physical-reference-vr2-contract.json", "eng/contracts/r6-phase-b117.md", "eng/r5-vr2-reentry111-contract.json", "eng/r5-vr2-reentry111-returned.json", "eng/r5-vr2-reentry79-contract.json", "eng/r5-vr2-reentry79-returned.json"),
        }));
        Require(JsonExtensions.Difference(evidence.Load("eng/r5-vr2-reentry79-contract.json").GetProperty("policy"), Policy.ToElement()) is null, "Policy differs from contract 79");
        Authenticate(false);
        return "PASS-CONTRACT-WRITTEN " + Id;
    }

    private void Authenticate(bool returned) =>
        Require(JsonExtensions.Difference(evidence.Authenticate(Id, returned).GetProperty("policy"), Policy.ToElement()) is null, "Policy drift");

    private string Execute()
    {
        Authenticate(false);
        Require(!evidence.Exists(AnalysisPath), "Existing execution retained");
        string fixtures = Fixtures();
        (JsonElement analysis, byte[] rows) = Judge();
        evidence.WriteNew(RowsPath, rows);
        evidence.WriteNew(AnalysisPath, Json(analysis));
        return fixtures + "\n" + Summary(analysis);
    }

    private (JsonElement Analysis, byte[] Rows) Judge()
    {
        Dictionary<string, byte[]> trial = evidence.Frozen(Trial);
        JsonElement[] Minutes(string part) => [.. ParseLines(trial[$"run-1/candidate-{part}.jsonl"]).Where(l => l.Text("Kind") == "minute")];
        JsonElement[] background = Minutes("background"), load = Minutes("load");
        Row[] Measured()
        {
            Measure c4 = new(Candidate);
            return [.. c4.Original(), .. c4.OriginalTransport(), .. c4.Grid(), .. c4.Visited(background, "5 MWe"), .. c4.Visited(load, "6 MWe")];
        }

        Task<Row[]> again = Task.Run(Measured);
        Row[] rows = Measured();
        bool repeated = rows.SequenceEqual(again.Result);
        string? control = Control([.. new Measure(ExactV9).Original()]);
        double selfCheck = Reference.SelfCheck();
        byte[] csv = Encoding.UTF8.GetBytes("part,group,quantity,point,reference,actual,error,decisive,fault\n" + string.Concat(rows.Select(r => $"{r.Part},{r.Group},{r.Quantity},{r.Point},{r.Reference:R},{r.Actual:R},{r.Error:R},{r.Decisive},{r.Fault}\n")));
        JsonElement analysis = new
        {
            outcome = Decide(rows, selfCheck, control, repeated),
            self_check = selfCheck,
            exact_v9_control = control ?? "VR2 reproduced",
            repeated_identical = repeated,
            rows = rows.Length,
            rows_sha256 = Digest(csv),
            visited_states = rows.Count(r => r.Part == "D" && r.Quantity == "pressure"),
            blocking = rows.Count(Blocks),
            blocking_examples = rows.Where(Blocks).OrderByDescending(r => double.IsFinite(r.Error) ? r.Error : double.MaxValue).Take(20).Select(Describe).ToArray(),
            faults = rows.Where(r => r.Fault != "").GroupBy(r => $"{r.Part} {r.Group} {r.Fault}{(r.Decisive ? " decisive" : "")}").Select(g => new { fault = g.Key, count = g.Count(), first = g.First().Point, last = g.Last().Point }).ToArray(),
            summary = rows.Where(r => double.IsFinite(r.Error)).GroupBy(r => (r.Part, r.Group, r.Quantity, r.Decisive)).Select(g =>
            {
                Row worst = g.MaxBy(r => r.Error)!;
                double[] sorted = [.. g.Select(r => r.Error).Order()];
                return new { part = g.Key.Part, group = g.Key.Group, quantity = g.Key.Quantity, decisive = g.Key.Decisive, count = sorted.Length, median = sorted[sorted.Length / 2], p95 = sorted[(int)Math.Ceiling(0.95 * sorted.Length) - 1], maximum = worst.Error, band = Band(worst.Error), worst = Describe(worst) };
            }).ToArray(),
            plant_steps = 0,
            r5_passed_before_review = false,
            production_default_changed = false,
        }.ToElement();
        return (analysis, csv);
    }

    private static string Band(double error) => error <= 0.02 ? "QUANTITATIVE" : error <= 0.10 ? "BOUNDED" : error <= Blocking ? "QUALITATIVE" : "BEYOND-25-PERCENT";

    private static string Describe(Row r) => $"{r.Part} {r.Group} {r.Quantity} {r.Point}: IF97 {r.Reference:G8}, closure {r.Actual:G8} {r.Fault}".TrimEnd();

    private static string Summary(JsonElement a) =>
        string.Join('\n', a.Items("summary").Select(s => $"{s.Text("part")} {(s.Flag("decisive") ? "decisive" : "reported"),-9}{s.Text("group"),-25}{s.Text("quantity"),-20}{s.GetProperty("count"),6}  median {s.Number("median"),-10:G3} p95 {s.Number("p95"),-10:G3} max {s.Number("maximum"),-10:G3} {s.Text("band"),-18}{s.Text("worst")}"))
        + "\n" + string.Join('\n', a.Items("faults")) + "\nblocking " + a.GetProperty("blocking") + "\n" + string.Join('\n', a.Items("blocking_examples"))
        + $"\nself-check {a.Number("self_check"):G4}; Exact-V9 control: {a.Text("exact_v9_control")}; repeated identical={a.Flag("repeated_identical")}; rows {a.GetProperty("rows")}; visited states {a.GetProperty("visited_states")}\n{a.Text("outcome")}";

    private string Freeze()
    {
        Authenticate(false);
        byte[] analysis = evidence.Read(AnalysisPath), rows = evidence.Read(RowsPath);
        Same(Parse(analysis), rows);
        using MemoryStream target = new();
        using (GZipStream gzip = new(target, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gzip.Write(rows);
        }

        byte[] packed = target.ToArray();
        evidence.WriteNew($"eng/frozen-evidence/{Id}/analysis.json", analysis);
        evidence.WriteNew($"eng/frozen-evidence/{Id}/rows.csv.gz", packed);
        object File(string file, string stored, byte[] data, byte[] bytes) => new { file, stored, bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(bytes) };
        byte[] manifest = Json(new { schema = Id + "-frozen-v1", files = new[] { File("analysis.json", "analysis.json", analysis, analysis), File("rows.csv", "rows.csv.gz", rows, packed) } });
        evidence.WriteNew($"eng/frozen-evidence/{Id}/manifest.json", manifest);
        evidence.WriteNew($"eng/{Id}-returned.json", Json(new { schema = Id + "-returned-v1", contract_sha256 = Digest(evidence.Read(ContractPath)), manifest_sha256 = Digest(manifest) }));
        return "PASS-FROZEN " + Id;
    }

    private string Review()
    {
        Authenticate(true);
        Dictionary<string, byte[]> frozen = evidence.Frozen(Id);
        JsonElement analysis = Parse(frozen["analysis.json"]);
        Same(analysis, frozen["rows.csv"]);
        return Summary(analysis) + "\noffline review; zero runtime steps";
    }

    private void Same(JsonElement analysis, byte[] rows)
    {
        (JsonElement again, byte[] csv) = Judge();
        string? drift = JsonExtensions.Difference(again, analysis);
        Require(drift is null && csv.SequenceEqual(rows), "Analysis drift: " + drift);
    }
}
