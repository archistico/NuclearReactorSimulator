using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using R3Protocol;
using static R3Protocol.Evidence;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length is < 1 or > 2 || args[0] is not ("self-test" or "review62" or "qualification61" or "qualification72" or "qualification104" or "qualification109" or "qualification119" or "baseline-save" or "baseline-restore" or "baseline-restore-r3" or "baseline-restore-r4" or "baseline-restore-68" or "baseline-restore-94" or "baseline-restore-104" or "baseline-restore-106" or "baseline-restore-111" or "baseline-restore-113" or "baseline-restore-122" or "baseline-restore-124" or "verify" or "replay25" or "trial26" or "trial27" or "trial28" or "trial29" or "trial30" or "trial31" or "trial32" or "trial33" or "trial34" or "trial35" or "trial36" or "trial37" or "trial38" or "trial39" or "trial40" or "trial41" or "trial42" or "trial43" or "trial44" or "trial45" or "trial46" or "trial47" or "trial48" or "trial49" or "trial50" or "trial51" or "trial52" or "trial53" or "trial54" or "trial55" or "trial56" or "trial57" or "trial58"))
{
    Console.Error.WriteLine("Usage: R3Protocol self-test | review62 <record|review> | qualification61|qualification72|qualification104|qualification109|qualification119 <fixtures|contract|execute|freeze|review> | baseline-save <name> | baseline-restore|baseline-restore-r3|baseline-restore-r4|baseline-restore-68|baseline-restore-94|baseline-restore-104|baseline-restore-106|baseline-restore-111|baseline-restore-113|baseline-restore-122|baseline-restore-124 <new-folder> | verify <protocol-id> | replay25 | trial26|trial27|trial28|trial29|trial30|trial31|trial32|trial33|trial34|trial35|trial36|trial37|trial38|trial39|trial40|trial41|trial42|trial43|trial44|trial45|trial46|trial47|trial48|trial49|trial50|trial51|trial52|trial53|trial54|trial55|trial56|trial57|trial58 <fixtures|contract|preexecution|execute|freeze|review>   (run from the repository root)");
    return 2;
}

try
{
    Evidence evidence = new(Directory.GetCurrentDirectory());
    switch (args[0])
    {
        case "verify":
            Require(args.Length == 2, "Choose a protocol id");
            evidence.Authenticate(args[1]);
            Console.WriteLine($"PASS-EVIDENCE-IDENTITY {args[1]} payloads={evidence.Frozen(args[1]).Count}");
            break;
        case "qualification61":
            Require(args.Length == 2, "Choose a qualification stage");
            Console.WriteLine(new Qualification61(evidence).Run(args[1]));
            break;
        case "qualification72":
            Require(args.Length == 2, "Choose a qualification stage");
            Console.WriteLine(new Qualification72(evidence).Run(args[1]));
            break;
        case "qualification104":
            Require(args.Length == 2, "Choose a qualification stage");
            Console.WriteLine(new Qualification104(evidence).Run(args[1]));
            break;
        case "qualification109":
            Require(args.Length == 2, "Choose a qualification stage");
            Console.WriteLine(new Qualification109(evidence).Run(args[1]));
            break;
        case "qualification119":
            Require(args.Length == 2, "Choose a qualification stage");
            Console.WriteLine(new Qualification119(evidence).Run(args[1]));
            break;
        case "review62":
            Require(args.Length == 2, "Choose record or review");
            Console.WriteLine(Review62.Run(evidence, args[1]));
            break;
        case "baseline-save":
            Require(args.Length == 2, "Choose a baseline name");
            Console.WriteLine(BaselineCopy.Save(evidence, args[1]));
            break;
        case "baseline-restore" or "baseline-restore-r3" or "baseline-restore-r4" or "baseline-restore-68" or "baseline-restore-94" or "baseline-restore-104" or "baseline-restore-106" or "baseline-restore-111" or "baseline-restore-113" or "baseline-restore-122" or "baseline-restore-124":
            Require(args.Length == 2, "Choose a new folder");
            Console.WriteLine(BaselineCopy.Restore(evidence, args[1], args[0] == "baseline-restore" ? "58" : args[0]["baseline-restore-".Length..]));
            break;
        case "replay25":
            Replay(evidence);
            break;
        case "trial26":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new SuctionPair26(evidence).Run(args[1]));
            break;
        case "trial27":
            Require(args.Length == 2, "Choose a trial stage");
            SuctionBranchProposals27 trial = new(evidence);
            Console.WriteLine(args[1] == "describe" ? trial.Describe() : new ProtocolRun(evidence, trial).Run(args[1]));
            break;
        case "trial28":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new MeasuredRun(evidence, new RecenteredBasis28(evidence)).Run(args[1]));
            break;
        case "trial29":
            Require(args.Length == 2, "Choose a trial stage");
            RecenteredProposals29 step = new(evidence);
            Console.WriteLine(args[1] == "describe" ? step.Describe() : new MeasuredRun(evidence, step).Run(args[1]));
            break;
        case "trial30":
            Require(args.Length == 2, "Choose a trial stage");
            CoupledLadder30 ladder = new(evidence);
            Console.WriteLine(args[1] == "describe" ? ladder.Describe() : new MeasuredRun(evidence, ladder).Run(args[1]));
            break;
        case "trial31":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new SearchRun(evidence, new RecenteringSearch31(evidence)).Run(args[1]));
            break;
        case "trial32":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new MeasuredDecreaseSearch32(evidence)).Run(args[1]));
            break;
        case "trial33":
            Require(args.Length == 2, "Choose a trial stage");
            PeakSearch33 peak = new(evidence);
            Console.WriteLine(args[1] == "describe" ? peak.Describe(evidence) : new AdaptiveRun(evidence, peak).Run(args[1]));
            break;
        case "trial34":
            Require(args.Length == 2, "Choose a trial stage");
            PressureSearch34 limited = new(evidence);
            Console.WriteLine(args[1] == "describe" ? limited.Describe(evidence) : new AdaptiveRun(evidence, limited).Run(args[1]));
            break;
        case "trial35":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new BranchSearch35(evidence)).Run(args[1]));
            break;
        case "trial36":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new ThermalSearch36(evidence)).Run(args[1]));
            break;
        case "trial37":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new ClosedThermalSearch37(evidence)).Run(args[1]));
            break;
        case "trial38":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new SurplusSearch38(evidence)).Run(args[1]));
            break;
        case "trial39":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new OpenSearch39(evidence)).Run(args[1]));
            break;
        case "trial40":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new ExactSearch40(evidence)).Run(args[1]));
            break;
        case "trial41":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new WideSearch41(evidence)).Run(args[1]));
            break;
        case "trial42":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new StartSearch42(evidence)).Run(args[1]));
            break;
        case "trial43":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new PressureClosed43(evidence)).Run(args[1]));
            break;
        case "trial44":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new SteamClosed44(evidence)).Run(args[1]));
            break;
        case "trial45":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new SwitchSearch45(evidence)).Run(args[1]));
            break;
        case "trial46":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new PumpSearch46(evidence)).Run(args[1]));
            break;
        case "trial47":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new ReturnSearch47(evidence)).Run(args[1]));
            break;
        case "trial48":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new StageSearch48(evidence)).Run(args[1]));
            break;
        case "trial49":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new OutletSearch49(evidence)).Run(args[1]));
            break;
        case "trial50":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new CenterSearch50(evidence)).Run(args[1]));
            break;
        case "trial51":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new CenterSearch51(evidence)).Run(args[1]));
            break;
        case "trial52":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new PolishSearch52(evidence)).Run(args[1]));
            break;
        case "trial53":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new PolishSearch53(evidence)).Run(args[1]));
            break;
        case "trial54":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new GovernorSearch54(evidence)).Run(args[1]));
            break;
        case "trial55":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new GovernorSearch55(evidence)).Run(args[1]));
            break;
        case "trial56":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new FinalSearch56(evidence)).Run(args[1]));
            break;
        case "trial57":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new Confirmation57(evidence)).Run(args[1]));
            break;
        case "trial58":
            Require(args.Length == 2, "Choose a trial stage");
            Console.WriteLine(new AdaptiveRun(evidence, new LongProbe58(evidence)).Run(args[1]));
            break;
        default:
            SelfTest(evidence);
            break;
    }

    return 0;
}
catch (Exception failure) when (failure is InvalidDataException or IOException or JsonException or KeyNotFoundException)
{
    Console.Error.WriteLine("FAIL " + failure.Message);
    return 1;
}

static void Replay(Evidence evidence)
{
    JsonElement contract = evidence.Authenticate(SuctionReserve25Replay.Protocol);
    Dictionary<string, byte[]> frozen = evidence.Frozen(SuctionReserve25Replay.Protocol);
    JsonElement result = SuctionReserve25Replay.Analyze(evidence, contract, frozen);
    SuctionReserve25Replay.Compare(result, Parse(frozen["04-analysis.json"]));
    ProposalModel model = SuctionReserve25Replay.Reoptimize(evidence, contract, Parse(frozen["01-predictions.json"])[0]);
    Console.WriteLine($"reoptimized step: optimum={model.certificate.original_linear_optimum:F3} pivots={model.certificate.primary.pivots}+{model.certificate.secondary.pivots}");
    double baseline = result.Number("baseline_maximum_original");
    Console.WriteLine($"baseline maximum={baseline:F3}");
    foreach (JsonElement p in result.Items("proposals"))
    {
        double maximum = p.Number("observed_maximum_original");
        Console.WriteLine(
            $"step={p.Number("step_fraction")} maximum={maximum:F3} change={100 * ((maximum / baseline) - 1):F2}% "
            + $"envelope-error={100 * p.Number("envelope_prediction_error_in_range_units"):F2}% conforming={p.Flag("prediction_conforming")}");
    }

    Console.WriteLine($"energy ledger error={result.Number("maximum_global_energy_ledger_error_w"):G6} W");
    Console.WriteLine("PASS-REPLAY-25 exact match with the frozen analysis and reoptimized step (offline; zero runtime steps)");
}

static void SelfTest(Evidence evidence)
{
    LinearProgram.Fixtures();
    Require(Numerics.ExactSum([1e100, 1, -1e100]) == 1 && Numerics.ExactSum(Enumerable.Repeat(0.1, 10)) == 1, "Exact-sum fixture");
    Require(Numerics.ExactSum([1e16, 1, 1e-16]) == 10000000000000002, "Half-even rounding fixture");
    Require(Numerics.Deviation([0], [0], 1e-12) == 0 && Numerics.Deviation([3, 4], [0, 5]) == Math.Sqrt(10) / 5, "Deviation fixture");
    Require(JsonExtensions.Difference(Parse("[1.0]"u8.ToArray()), Parse("[1]"u8.ToArray())) is null, "Numeric identity fixture");
    Require(JsonExtensions.Difference(Parse("{\"a\":1}"u8.ToArray()), Parse("{\"b\":1}"u8.ToArray())) is not null, "Property mismatch fixture");

    // Each altered measurement must be rejected by the ledger that owns it.
    JsonElement contract = evidence.Load($"eng/{SuctionReserve25Replay.Protocol}-contract.json");
    Dictionary<string, byte[]> frozen = evidence.Frozen(SuctionReserve25Replay.Protocol);
    (string Expected, Action<JsonNode> Change)[] alterations =
    [
        ("Physical residual mismatch", r => r["Observations"]![0]!["Nodes"]![0]!["Mass"] = 2050.0),
        ("External power ownership", r => Add(r["Observations"]![0]!["CyclePower"]!, "NuclearW", 1)),
        ("Rotor torque ledger", r => Add(r["Observations"]![1]!["Extra"]!["Mechanical"]!, "LossTorqueNm", 1)),
        ("Exhaust mass ledger mismatch", r => Add(r["Observations"]![2]!["Extra"]!["Stage"]!, "VaporMassKgS", 1)),
        ("Repeatability drift", r => r["Observations"]![2]!["StateSha256"] = "altered"),
        ("Request/response drift", r => r["Coordinates"]![0] = 1.0),
    ];
    string[] lines = Encoding.UTF8.GetString(frozen["03-measurements.jsonl"]).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    foreach ((string expected, Action<JsonNode> change) in alterations)
    {
        JsonNode record = JsonNode.Parse(lines[^1])!;
        change(record);
        Dictionary<string, byte[]> altered = new(frozen)
        {
            ["03-measurements.jsonl"] = Encoding.UTF8.GetBytes(string.Join('\n', [.. lines[..^1], record.ToJsonString()])),
        };
        string? rejection = null;
        try
        {
            SuctionReserve25Replay.Analyze(evidence, contract, altered);
        }
        catch (InvalidDataException failure)
        {
            rejection = failure.Message;
        }

        Require(rejection?.StartsWith(expected, StringComparison.Ordinal) == true, $"Altered record: expected '{expected}', got '{rejection}'");
    }

    BoxedModelEquivalence(evidence);
    Console.WriteLine("PASS-R3-PROTOCOL-SELF-TEST");
}

static void Add(JsonNode node, string name, double amount) => node[name] = node[name]!.GetValue<double>() + amount;

// The asymmetric-box model must find the trial 27 optimum when given the trial 27 directions and bounds.
static void BoxedModelEquivalence(Evidence evidence)
{
    JsonElement plan = evidence.Load("eng/r3-equilibrium-reconstruction-planning1-contract.json");
    JsonElement envelope = evidence.Load("eng/r3-repaired-suction-branch27-contract.json").GetProperty("policy").GetProperty("operational_envelope");
    RecordAudit audit = new(plan);
    LocalModel local = new(evidence, audit, plan, envelope);
    Dictionary<string, JsonElement> records = Evidence.ParseLines(evidence.Frozen(SuctionPair26.Protocol)["03-measurements.jsonl"]).ById();
    double[] coordinates = new double[24];
    coordinates[20] = coordinates[21] = 1;
    Direction pair = local.OneSided("suction:pair", coordinates, records["pair/5e-07/repeat/1"], records["pair/1e-06/repeat/1"], 5e-7).Direction;
    BoxedDirection[] boxed = local.Directions.Where(d => d.Label != "suction:mass").Append(pair).Select(d => new BoxedDirection(
        d.Label, d == pair ? d.Amplitude * (1 - 1e-9) : d.OneSided ? 0 : -d.Amplitude, d.Amplitude,
        d.Coordinates, d.Operating, d.Weighted, d.Capacities, d.Envelope!)).ToArray();
    BoxedStep step = new BoxedModel(audit, envelope, local.Center).Solve(boxed);
    double expected = Parse(evidence.Frozen("r3-repaired-suction-branch27")["01-predictions.json"])
        .GetProperty("model").GetProperty("certificate").Number("original_linear_optimum");
    Require(Math.Abs(step.certificate.original_linear_optimum - expected) <= 1e-3, $"Boxed-model equivalence: {step.certificate.original_linear_optimum} / {expected}");
}
