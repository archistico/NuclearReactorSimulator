using System.Text;
using System.Text.Json;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R6PhaseB;

/// <summary>P4 with the common ramp: the criteria of trial 113, applied to the records alone. A value that is not a number never satisfies a limit.</summary>
internal sealed class ManoeuvreTrial : ITrial
{
    public string Id => "p4-load-manoeuvre121";

    public string Method => "NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.M10P4LoadManoeuvreTests.Candidate_FiveSixFive";

    public string OutputVariable => "NRS_P4_OUTPUT";

    public string ContractVariable => "NRS_P4_CONTRACT_SHA256";

    public string[] Records => Names;

    public string[] Inputs => ["eng/contracts/p4-pressure-hold-design112.md", "eng/p4-load-manoeuvre113-contract.json", "eng/p4-load-manoeuvre113-returned.json", "eng/r4-materiality-recheck120-contract.json", "eng/r4-materiality-recheck120-returned.json"];

    public string Fixtures() => ManoeuvreFixtures.Run();

    public string Shakedown(string folder) => ManoeuvreFixtures.Shakedown(folder);

    public const string Passed = "P4-PASS-PENDING-REVIEW";
    public const string Blocked = "P4-BLOCKING";
    public const int Before = 600, Top = 5_400, ResumeAt = 1_800, After = 3_600, Presses = 10, RampSeconds = 300, RampTolerance = 2, FinalWindow = 1_200;
    private const double PhaseLimit = Math.PI / 2, FrequencyLow = 49.9, FrequencyHigh = 50.1, PumpLow = 95, PumpHigh = 105, LevelLow = 0.45, LevelHigh = 0.55;
    private const double PowerTolerance = 0.05, PressureChange = 0.05, LevelChange = 0.005;
    private static readonly string[] Runs = Protocol.Runs;
    public static readonly string[] Names = ["manoeuvre.jsonl", "resumed.jsonl"];
    private static readonly string[] Counters = ["RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps"];

    /// <summary>The conservation limits of R3.</summary>
    private static readonly (string Name, double Limit)[] Conservation =
        [("TransferMismatchKgS", 1e-8), ("StageOwnershipW", 1e-3), ("MassClosureKg", 1e-6), ("EnergyClosureJ", 1e-2), ("BalanceMassKgS", 1e-8), ("BalancePowerW", 1e-3)];

    public object Policy => new
    {
        candidate = "CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine",
        manoeuvre = new { before_seconds = Before, presses_each_way = Presses, press_mwe = 0.1, ramp_seconds = RampSeconds, ramp_tolerance_seconds = RampTolerance, top_seconds = Top, after_seconds = After, step_seconds = 0.01 },
        every_step = new { trips_breaker_hydraulics = "none", zero_counters = Counters, maximum_absolute_phase_radians = PhaseLimit, frequency_hz = new[] { FrequencyLow, FrequencyHigh } },
        conservation = Conservation.Select(c => new { quantity = c.Name, maximum = c.Limit }).ToArray(),
        every_second = new { pump_kg_s = new[] { PumpLow, PumpHigh }, drum_level = new[] { LevelLow, LevelHigh } },
        final_window_at_6_and_at_5_mwe = new { seconds = FinalWindow, power_tolerance_mwe = PowerTolerance, drum_pressure_change_mpa = PressureChange, drum_level_change = LevelChange, change = "highest minus lowest value" },
        repeat = "two processes write identical records",
        resume = new { seconds_after_reaching_6_mwe = ResumeAt, rule = "a second engine with a new solver starts from the committed state and writes the same remaining records" },
        reported_only = "valve position, steam at the pump suction, moisture drain",
        removed_from_document_108 = "the valve returns near its initial value",
        attempts = 1,
        outcomes = (string[])[Passed, Blocked],
        production_default_change = false,
        m10_closed = false,
    };

    public JsonElement Judge(Func<string, byte[]> read)
    {
        List<string> failures = [];
        void Check(bool holds, string name)
        {
            if (!holds && !failures.Contains(name)) { failures.Add(name); }
        }

        Check(Names.All(name => read($"{Runs[0]}/{name}").SequenceEqual(read($"{Runs[1]}/{name}"))), "two identical processes");
        string[] text = Lines(read($"{Runs[0]}/{Names[0]}")), resumedText = Lines(read($"{Runs[0]}/{Names[1]}"));
        JsonElement[] lines = [.. text.Select(One)];
        JsonElement end = lines[^1], resumedEnd = resumedText.Length == 0 ? default : One(resumedText[^1]);
        JsonElement[] seconds = [.. lines.Where(l => l.Text("Kind") == "second" && l.Text("Phase") is not ("start" or "stop"))];
        JsonElement[] Of(string phase) => [.. seconds.Where(s => s.Text("Phase") == phase)];

        int resume = Array.FindIndex(lines, l => l.Text("Kind") == "resume-point");
        Check(resume >= 0 && resumedText.Length > 1 && text[(resume + 1)..^1].SequenceEqual(resumedText[..^1]), "identical resumption");
        Check(Completed(end) && Completed(resumedEnd), "no trip, open breaker or unconverged hydraulics");
        int[] At(string kind, string phase) => [.. lines.Where(l => l.Text("Kind") == kind && l.Text("Phase") == phase).Select(l => l.GetProperty("Elapsed").GetInt32())];
        bool Ramped(string phase) => At("command", phase) is [int pressed] && At("target-reached", phase) is [int reached] && Math.Abs(reached - pressed - RampSeconds) <= RampTolerance && Of(phase).Length == reached - pressed
            && lines.Where(l => l.Text("Kind") == "command").All(l => l.GetProperty("Presses").GetInt32() == Presses);
        Check(Of("before").Length == Before && Of("top").Length == Top && Of("after").Length == After && Ramped("raise") && Ramped("lower")
            && seconds.Select(s => s.GetProperty("Elapsed").GetInt32()).SequenceEqual(Enumerable.Range(1, seconds.Length))
            && resume >= 0 && lines[resume].GetProperty("Elapsed").GetInt32() == At("target-reached", "raise").FirstOrDefault() + ResumeAt, "complete manoeuvre");

        foreach (JsonElement closing in new[] { end, resumedEnd }.Where(e => e.ValueKind == JsonValueKind.Object))
        {
            Check(Value(closing, "MaximumPhaseRadians") < PhaseLimit, "synchronism");
            Check(Value(closing, "MinimumFrequencyHz") >= FrequencyLow && Value(closing, "MaximumFrequencyHz") <= FrequencyHigh, "frequency");
            Check(Conservation.All(c => Value(closing.GetProperty("Maxima"), c.Name) <= c.Limit), "conservation");
            Check(Counters.All(c => Value(closing, c) == 0), "no trip, open breaker or unconverged hydraulics");
        }

        Check(seconds.All(s => Value(s, "PumpKgS") is >= PumpLow and <= PumpHigh), "pump");
        Check(seconds.All(s => Value(s, "DrumLevel") is >= LevelLow and <= LevelHigh), "drum level");
        object Final(string phase, double megawatts)
        {
            JsonElement[] window = Of(phase).TakeLast(FinalWindow).ToArray();
            double[] power = Column(window, "ElectricalMwe"), pressure = Column(window, "DrumPressureMpa"), level = Column(window, "DrumLevel");
            Check(power.All(p => Math.Abs(p - megawatts) <= PowerTolerance) && window.All(s => Math.Abs(Value(s, "RequestedMwe") - megawatts) <= 1e-6), $"final power at {megawatts:F0} MWe");
            Check(pressure.Max() - pressure.Min() <= PressureChange, $"final pressure at {megawatts:F0} MWe");
            Check(level.Max() - level.Min() <= LevelChange, $"final level at {megawatts:F0} MWe");
            return new { mwe = megawatts, power_low = Shown(power.Min()), power_high = Shown(power.Max()), pressure_change_mpa = Shown(pressure.Max() - pressure.Min()), level_change = Shown(level.Max() - level.Min()),
                last_pressure_mpa = Shown(pressure[^1]), last_level = Shown(level[^1]), last_valve_percent = Shown(Column(window, "ValvePercent")[^1]) };
        }

        object[] finals = [Final("top", 6), Final("after", 5)];
        double[] steam = Column(seconds, "SuctionSteamFraction"), valve = Column(seconds, "ValvePercent"), pump = Column(seconds, "PumpKgS"), drum = Column(seconds, "DrumLevel"), all = Column(seconds, "DrumPressureMpa");
        return new
        {
            status = "P4-MANOEUVRE-121-EVIDENCE",
            outcome = failures.Count == 0 ? Passed : Blocked,
            failures,
            stop = end.TryGetProperty("Failure", out JsonElement failure) ? failure.GetString() : "no closing line",
            steps = end.GetProperty("Steps").GetInt64(),
            maximum_phase_radians = Shown(Value(end, "MaximumPhaseRadians")),
            frequency_hz = new[] { Shown(Value(end, "MinimumFrequencyHz")), Shown(Value(end, "MaximumFrequencyHz")) },
            pump_kg_s = new[] { Shown(pump.Min()), Shown(pump.Max()) },
            drum_level = new[] { Shown(drum.Min()), Shown(drum.Max()) },
            drum_pressure_mpa = new[] { Shown(all.Min()), Shown(all.Max()) },
            conservation = Conservation.Select(c => new { quantity = c.Name, maximum = Shown(Value(end.GetProperty("Maxima"), c.Name)), allowed = c.Limit }).ToArray(),
            finals,
            resumed_records = Math.Max(0, resumedText.Length - 1),
            reported = new
            {
                valve_percent = new[] { Shown(valve.Min()), Shown(valve.Max()) },
                seconds_with_valve_above_99_percent = valve.Count(v => v > 99),
                maximum_suction_steam_mass_fraction = Shown(steam.Max()),
                seconds_with_suction_steam = steam.Count(s => s > 0),
                last_second_with_suction_steam = Array.FindLastIndex(steam, s => s > 0) + 1,
                minimum_moisture_drain_kg_s = Shown(Value(end, "MinimumMoistureDrainKgS")),
            },
            production_default_changed = false,
            m10_closed = false,
        }.ToElement();
    }

    private static string[] Lines(byte[] data) => Encoding.UTF8.GetString(data).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static JsonElement One(string line) => Parse(Encoding.UTF8.GetBytes(line));

    private static bool Completed(JsonElement end) =>
        end.ValueKind == JsonValueKind.Object && end.Text("Kind") == "end" && end.Flag("Completed") && end.IsNull("Failure");

    /// <summary>Not-a-number and infinity are written as text by the recorder.</summary>
    private static double Value(JsonElement row, string name) => row.GetProperty(name) is { ValueKind: JsonValueKind.Number } value ? value.GetDouble() : double.NaN;

    /// <summary>An empty column becomes not-a-number, which no limit accepts.</summary>
    private static double[] Column(JsonElement[] rows, string name) => [.. rows.Select(r => Value(r, name)).DefaultIfEmpty(double.NaN)];

    private static double? Shown(double value) => double.IsFinite(value) ? value : null;

    public string Summary(JsonElement a) =>
        $"phase {a.GetProperty("maximum_phase_radians")} rad; frequency {a.GetProperty("frequency_hz")} Hz; pump {a.GetProperty("pump_kg_s")} kg/s; level {a.GetProperty("drum_level")}; pressure {a.GetProperty("drum_pressure_mpa")} MPa\n"
        + string.Join('\n', a.Items("conservation").Select(c => $"{c.Text("quantity")} {c.GetProperty("maximum")} <= {c.GetProperty("allowed")}"))
        + "\n" + string.Join('\n', a.Items("finals").Select(f => f.ToString())) + $"\nreported {a.GetProperty("reported")}\nresumed records {a.GetProperty("resumed_records")}; steps {a.GetProperty("steps")}; stop {a.GetProperty("stop")}"
        + $"\nfailures {a.GetProperty("failures")}\n{a.Text("outcome")}";
}
