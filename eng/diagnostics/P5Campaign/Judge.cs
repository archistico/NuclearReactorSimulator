using System.Text.Json;
using R3Protocol;
using static R3Protocol.Evidence;

namespace P5Campaign;

/// <summary>The criteria of contract 124, applied to the records alone. A value that is not a number never satisfies a limit.</summary>
internal static class Judge
{
    public const string Passed = "P5-PASS-PENDING-REVIEW";
    public const string Blocked = "P5-BLOCKING";
    public static readonly string[] Runs = ["run-1", "run-2"];
    public static readonly string[] Short = ["mission", "degraded", "protection", "save"];
    public static readonly string[] Long = ["five", "six", "cycles"];
    public static readonly string[] SaveFiles = ["save.original.txt", "save.replayed.txt", "save.continued.txt", "save.session.json"];
    private const int StepsPerSecond = 100, Ramp = 300, RampTolerance = 2, Hold = 5_400, FinalWindow = 1_200, Cycles = 4, Before = 600, LongHold = 28_800;
    private const double PhaseLimit = 1.571, FrequencyLow = 49.9, FrequencyHigh = 50.1, PumpLow = 95, PumpHigh = 105, LevelLow = 0.45, LevelHigh = 0.55, ExhaustLimit = 2_339.3 * 0.99;
    private const double PowerTolerance = 0.05, PressureChange = 0.05, LevelChange = 0.005, SizeRatio = 2.25, SlowDown = 2;
    private const int LifecycleCap = 32, RecentCap = 100;
    private static readonly string[] Counters = ["NonFiniteSteps", "UnconvergedSteps", "RollbackRequiredSteps", "RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps"];

    /// <summary>The conservation limits of R3.</summary>
    private static readonly (string Name, double Limit)[] Conservation =
        [("TransferMismatchKgS", 1e-8), ("StageOwnershipW", 1e-3), ("MassClosureKg", 1e-6), ("EnergyClosureJ", 1e-2), ("BalanceMassKgS", 1e-8), ("BalancePowerW", 1e-3)];

    public static object Policy => new
    {
        plant = "authoritative default policy of the desktop, integrated-operations-desktop-stable@10",
        step_seconds = 0.01,
        legs = new
        {
            mission = new { seconds = 3_600, pack = "bounded-demand-following-5-6-5@1", completed_between_seconds = new[] { 1_080, 1_500 }, lifecycle_rows = LifecycleCap, recent_rows = RecentCap, duplicate_rows = 0, timing_window_seconds = 300, compared_windows_start_seconds = new[] { 1_500, 2_700 }, windows = 3, maximum_median_ratio = SlowDown },
            degraded = new { seconds = 900, power_measurement_missing_seconds = new[] { 300, 600 }, authority_within_steps = 1, final_seconds = 60, power_tolerance_mwe = PowerTolerance },
            protection = new { seconds = 900, scram_seconds = 300, rods_seconds = 330, manual_seconds = 600, authority_within_steps = 1 },
            save = new { seconds = 120, raise_seconds = 10, checkpoint_seconds = 60, maximum_full_to_half_size = SizeRatio, rule = "the file replayed whole and resumed from the checkpoint gives the same frames, actions, intents, events and checkpoints" },
            five = new { seconds = LongHold },
            six = new { seconds = Ramp + LongHold, judged_from_seconds_after_arrival = Hold },
            cycles = new { before_seconds = Before, cycles = Cycles, hold_seconds = Hold, final_window_seconds = FinalWindow, compared_cycles = new[] { 2, 3, 4 } },
        },
        ramp = new { presses = 10, seconds = Ramp, tolerance_seconds = RampTolerance },
        steadiness = new { power_tolerance_mwe = PowerTolerance, drum_pressure_change_mpa = PressureChange, drum_level_change = LevelChange, change = "highest minus lowest value of the seconds" },
        every_step = new
        {
            zero_counters = Counters,
            conservation = Conservation.Select(c => new { quantity = c.Name, maximum = c.Limit }).ToArray(),
            minimum_exhaust_pa = ExhaustLimit,
            trips_or_open_breaker = "none; in the protection leg only after the scram",
            except_protection = new { maximum_phase_radians = PhaseLimit, frequency_hz = new[] { FrequencyLow, FrequencyHigh }, pump_kg_s = new[] { PumpLow, PumpHigh }, drum_level = new[] { LevelLow, LevelHigh } },
        },
        speed = "each leg takes less wall time than simulated time, in both runs",
        repeat = "two runs write identical records; wall times and memory are kept apart",
        order = "short legs first; the long ones start only if they all pass",
        reported_only = "valve position, steam at the pump suction, score, memory, wall times, difference between the first cycle and the others",
        attempts = 1,
        outcomes = (string[])[Passed, Blocked],
        m10_closed = false,
    };

    public static string[] Files(string leg) => leg == "save" ? [leg + ".jsonl", .. SaveFiles] : [leg + ".jsonl"];

    public static JsonElement Whole(Func<string, byte[]> read, bool longLegs)
    {
        List<string> failures = [];
        List<object> legs = [];
        foreach (string leg in longLegs ? [.. Short, .. Long] : Short)
        {
            (string[] missed, object result) = Leg(leg, read);
            failures.AddRange(missed.Select(m => $"{leg}: {m}"));
            legs.Add(result);
        }

        return new { status = "P5-CAMPAIGN-124-EVIDENCE", outcome = failures.Count == 0 && longLegs ? Passed : failures.Count == 0 ? "P5-SHORT-LEGS-PASS" : Blocked, failures, long_legs_run = longLegs, legs, m10_closed = false }.ToElement();
    }

    public static (string[] Failures, object Result) Leg(string leg, Func<string, byte[]> read)
    {
        List<string> failures = [];
        void Check(bool holds, string name)
        {
            if (!holds && !failures.Contains(name)) { failures.Add(name); }
        }

        Check(Files(leg).All(name => read($"{Runs[0]}/{name}").SequenceEqual(read($"{Runs[1]}/{name}"))), "two identical runs");
        JsonElement[] lines = ParseLines(read($"{Runs[0]}/{leg}.jsonl")), seconds = [.. lines.Where(l => l.Text("Kind") == "second" && l.Text("Phase") is not ("start" or "stop"))];
        JsonElement end = lines[^1];
        Require(end.Text("Kind") == "end", "No closing line: " + leg);
        JsonElement[] Of(string phase) => [.. seconds.Where(s => s.Text("Phase") == phase)];
        JsonElement[] Changes(string kind) => [.. lines.Where(l => l.Text("Kind") == kind)];
        long Step(JsonElement row) => row.GetProperty("LogicalStep").GetInt64();
        bool Ramped(string phase) => Math.Abs(Of(phase).Length - Ramp) <= RampTolerance;

        Check(end.Flag("Completed") && end.IsNull("Failure"), "error, trip or open breaker");
        Check(Counters.All(c => Value(end, c) == 0), "hydraulics or values");
        Check(Conservation.All(c => Value(end.GetProperty("Maxima"), c.Name) <= c.Limit), "conservation");
        Check(Value(end, "MinimumExhaustPa") >= ExhaustLimit, "exhaust pressure");
        JsonElement[] protection = Changes("protection");
        bool Calm(JsonElement p) => !p.Flag("Scram") && !p.Flag("TurbineTrip") && !p.Flag("GeneratorTrip") && p.Flag("BreakerClosed");
        if (leg != "protection")
        {
            Check(protection.Length == 1 && Calm(protection[0]), "error, trip or open breaker");
            Check(Value(end, "MaximumPhaseRadians") < PhaseLimit, "synchronism");
            Check(Value(end, "MinimumFrequencyHz") >= FrequencyLow && Value(end, "MaximumFrequencyHz") <= FrequencyHigh, "frequency");
            Check(Value(end, "MinimumPumpKgS") >= PumpLow && Value(end, "MaximumPumpKgS") <= PumpHigh, "pump");
            Check(Value(end, "MinimumDrumLevel") >= LevelLow && Value(end, "MaximumDrumLevel") <= LevelHigh, "drum level");
        }

        bool complete = leg switch
        {
            "mission" => Of("mission").Length == 3_600,
            "degraded" => Of("degraded").Length == 900,
            "protection" => Of("before").Length == 300 && Of("scram").Length == 30 && Of("rods").Length == 270 && Of("manual").Length == 300,
            "save" => Of("before").Length == 10 && Of("ramp").Length == 110,
            "five" => Of("hold").Length == LongHold,
            "six" => Ramped("raise") && Of("top").Length == LongHold,
            _ => Of("before").Length == Before && Enumerable.Range(1, Cycles).All(i => Ramped($"raise-{i}") && Of($"top-{i}").Length == Hold && Ramped($"lower-{i}") && Of($"after-{i}").Length == Hold),
        };
        Check(complete && seconds.Select(s => s.GetProperty("Elapsed").GetInt32()).SequenceEqual(Enumerable.Range(1, seconds.Length)) && end.GetProperty("Steps").GetInt64() == (long)StepsPerSecond * seconds.Length, "complete record");
        JsonElement[] faults = Changes("faults");
        if (leg is not ("degraded" or "five" or "six" or "cycles"))
        {
            Check(faults.Length == 1 && Value(faults[0], "Active") == 0, "unexpected fault");
        }

        JsonElement[] timing = [.. Runs.Select(run => Parse(read($"{run}/{leg}.timing.json")))];
        double[] wall = [.. timing.Select(t => Value(t, "Wall"))];
        Check(wall.All(w => w < seconds.Length), "speed");

        object Steady(string name, IEnumerable<JsonElement> rows, double megawatts)
        {
            JsonElement[] window = [.. rows];
            double[] power = Column(window, "ElectricalMwe"), pressure = Column(window, "DrumPressureMpa"), level = Column(window, "DrumLevel");
            Check(power.All(p => Math.Abs(p - megawatts) <= PowerTolerance) && Column(window, "RequestedMwe").All(r => Math.Abs(r - megawatts) <= 1e-6), name + ": power");
            Check(pressure.Max() - pressure.Min() <= PressureChange, name + ": pressure");
            Check(level.Max() - level.Min() <= LevelChange, name + ": level");
            return new { window = name, seconds = window.Length, power_mwe = Range(power), pressure_change_mpa = Shown(pressure.Max() - pressure.Min()), level_change = Shown(level.Max() - level.Min()), last_pressure_mpa = Shown(pressure[^1]), last_level = Shown(level[^1]), last_valve_percent = Shown(Column(window, "ValvePercent")[^1]), last_pump_kg_s = Shown(Column(window, "PumpKgS")[^1]) };
        }

        object detail;
        switch (leg)
        {
            case "mission":
                JsonElement[] states = Changes("mission");
                long terminal = states[^1].IsNull("Terminal") ? -1 : states[^1].GetProperty("Terminal").GetInt64();
                Check(states.Length == 2 && states[0].Text("State") == "Active" && states[1].Text("State") == "Completed" && terminal is >= 108_000 and <= 150_000, "completed in its window");
                Check(Value(end, "DuplicateRows") == 0 && Value(end, "LifecycleRows") <= LifecycleCap && Value(end, "RecentRows") <= RecentCap, "evidence rows");
                double[] ratios = [.. timing.Select(t => t.Numbers("WindowWall")).Select(w => w.Length == 12 ? Median(w[9..12]) / Median(w[5..8]) : double.NaN)];
                Check(ratios.All(r => r <= SlowDown), "slowing down");
                detail = new { terminal_step = terminal, score = Shown(Value(end, "Score")), peak_mwe = Shown(Column(seconds, "ElectricalMwe").Max()), lifecycle_rows = Value(end, "LifecycleRows"), recent_rows = Value(end, "RecentRows"), late_to_early_wall = ratios.Select(Shown).ToArray() };
                break;
            case "degraded":
                Check(faults.Select(f => (Step(f), Value(f, "Active"))).SequenceEqual([(0, 0d), (30_000, 1d), (60_000, 0d)]), "fault at its steps");
                JsonElement[] modes = Changes("authority");
                bool Supervised(JsonElement a) => a.Text("Requested") == "SupervisoryAutomatic" && a.Text("Effective") == "SupervisoryAutomatic" && a.Text("Health") == "Normal";
                Check(modes.Length == 4 && Step(modes[0]) == 0 && Step(modes[1]) == 1 && Supervised(modes[1]) && Step(modes[2]) is 30_000 or 30_001 && modes[2].Text("Requested") == "SupervisoryAutomatic" && modes[2].Text("Effective") == "Assisted" && modes[2].Text("Health") == "Degraded"
                    && Step(modes[3]) is 60_000 or 60_001 && Supervised(modes[3]), "authority");
                double[] last = Column(seconds.TakeLast(60), "ElectricalMwe");
                Check(last.All(p => Math.Abs(p - 5) <= PowerTolerance), "final power");
                detail = new { degraded_step = modes.Length > 2 ? Step(modes[2]) : -1, recovered_step = modes.Length > 3 ? Step(modes[3]) : -1, final_power_mwe = Range(last), power_mwe = Range(Column(seconds, "ElectricalMwe")) };
                break;
            case "protection":
                Check(protection.Length >= 2 && Calm(protection[0]) && Step(protection[1]) == 30_001 && protection[1].Flag("Scram") && protection.Skip(1).All(p => p.Flag("Scram")), "scram at its step and kept");
                JsonElement[] owners = Changes("authority");
                Check(owners.Length == 4 && Step(owners[2]) is 30_001 or 30_002 && owners[2].Text("Effective") == "Assisted" && owners[2].Text("Health") == "SuspendedByProtection", "supervision suspended");
                Check(owners.Length == 4 && Step(owners[3]) is 60_000 or 60_001 && owners[3].Text("Requested") == "Manual" && owners[3].Text("Effective") == "Manual" && owners[3].Text("Health") == "Normal", "manual control");
                Check(Changes("command").Select(c => (c.Text("Name"), Step(c))).SequenceEqual([("scram", 30_000), ("rods", 33_000), ("manual", 60_000)]), "commands");
                detail = new { protection = protection.Select(p => p.ToString()).ToArray(), final_thermal_mw = Shown(Value(seconds[^1], "ThermalMw")), pump_kg_s = Extremes(end, "PumpKgS"), drum_level = Extremes(end, "DrumLevel") };
                break;
            case "save":
                byte[] original = read($"{Runs[0]}/save.original.txt");
                Check(original.SequenceEqual(read($"{Runs[0]}/save.replayed.txt")), "file replayed");
                Check(original.SequenceEqual(read($"{Runs[0]}/save.continued.txt")), "resumed from the checkpoint");
                int frames = System.Text.Encoding.UTF8.GetString(original).Split('\n').Count(l => l.StartsWith("frame|", StringComparison.Ordinal));
                JsonElement size = Changes("sizes").SingleOrDefault(), resumed = Changes("resumed").SingleOrDefault();
                double ratio = size.ValueKind == JsonValueKind.Object ? Value(size, "Full") / Value(size, "Half") : double.NaN;
                Check(size.ValueKind == JsonValueKind.Object && frames == 12_001 && Value(size, "Frames") == 12_001 && Value(size, "Full") == read($"{Runs[0]}/save.session.json").Length, "one frame for each step");
                Check(ratio <= SizeRatio, "file size");
                Check(resumed.ValueKind == JsonValueKind.Object && Step(resumed) == 6_000 && Math.Abs(Value(resumed, "LoadTargetMwe") - 6) <= 1e-6, "resumed during the ramp");
                detail = new { frames, file_bytes = read($"{Runs[0]}/save.session.json").Length, full_to_half = Shown(ratio), final_request_mwe = Shown(Value(seconds[^1], "RequestedMwe")) };
                break;
            case "five":
                detail = new[] { Steady("whole hold", seconds, 5) };
                break;
            case "six":
                detail = new[] { Steady("after 5,400 s", Of("top").Skip(Hold), 6) };
                break;
            default:
                object[] windows = [.. Enumerable.Range(1, Cycles).SelectMany(i => new[] { Steady($"top-{i}", Of($"top-{i}").TakeLast(FinalWindow), 6), Steady($"after-{i}", Of($"after-{i}").TakeLast(FinalWindow), 5) })];
                object Spread(string phase)
                {
                    JsonElement[] arrivals = [.. Enumerable.Range(1, Cycles).Select(i => Of($"{phase}-{i}").LastOrDefault()).Where(r => r.ValueKind == JsonValueKind.Object)];
                    double[] pressure = Column(arrivals.Skip(1), "DrumPressureMpa"), level = Column(arrivals.Skip(1), "DrumLevel");
                    Check(arrivals.Length == Cycles && pressure.Max() - pressure.Min() <= PressureChange, phase + ": cycles 2-4 pressure");
                    Check(arrivals.Length == Cycles && level.Max() - level.Min() <= LevelChange, phase + ": cycles 2-4 level");
                    return new { arrival = phase, pressure_mpa = Column(arrivals, "DrumPressureMpa").Select(Shown).ToArray(), level = Column(arrivals, "DrumLevel").Select(Shown).ToArray(), cycles_2_4_pressure_change_mpa = Shown(pressure.Max() - pressure.Min()), cycles_2_4_level_change = Shown(level.Max() - level.Min()) };
                }

                detail = new { windows, arrivals = new[] { Spread("top"), Spread("after") }, highest_pump_by_raise_kg_s = Enumerable.Range(1, Cycles).Select(i => Shown(Column([.. Of($"raise-{i}"), .. Of($"top-{i}")], "PumpKgS").Max())).ToArray() };
                break;
        }

        return ([.. failures], new
        {
            leg,
            simulated_seconds = seconds.Length,
            failure = end.IsNull("Failure") ? null : end.Text("Failure"),
            wall_seconds = wall.Select(Shown).ToArray(),
            peak_memory_bytes = timing.Select(t => Shown(Value(t, "PeakWorkingSetBytes"))).ToArray(),
            maximum_phase_radians = Shown(Value(end, "MaximumPhaseRadians")),
            frequency_hz = Extremes(end, "FrequencyHz"),
            pump_kg_s = Extremes(end, "PumpKgS"),
            drum_level = Extremes(end, "DrumLevel"),
            minimum_exhaust_pa = Shown(Value(end, "MinimumExhaustPa")),
            largest_conservation_fraction = Shown(Conservation.Max(c => Value(end.GetProperty("Maxima"), c.Name) / c.Limit)),
            valve_percent = Range(Column(seconds, "ValvePercent")),
            seconds_with_suction_steam = Column(seconds, "SuctionSteamFraction").Count(s => s > 0),
            maximum_suction_steam_fraction = Shown(Column(seconds, "SuctionSteamFraction").Max()),
            detail,
        });
    }

    private static double Median(double[] values) => values.Order().ElementAt(values.Length / 2);

    /// <summary>Not-a-number and infinity are written as text by the recorder.</summary>
    private static double Value(JsonElement row, string name) => row.GetProperty(name) is { ValueKind: JsonValueKind.Number } value ? value.GetDouble() : double.NaN;

    /// <summary>An empty column becomes not-a-number, which no limit accepts.</summary>
    private static double[] Column(IEnumerable<JsonElement> rows, string name) => [.. rows.Select(r => Value(r, name)).DefaultIfEmpty(double.NaN)];

    private static double? Shown(double value) => double.IsFinite(value) ? value : null;

    private static double?[] Range(double[] values) => [Shown(values.Min()), Shown(values.Max())];

    private static double?[] Extremes(JsonElement end, string name) => [Shown(Value(end, "Minimum" + name)), Shown(Value(end, "Maximum" + name))];

    public static string Summary(JsonElement a) => string.Join('\n', a.Items("legs").Select(l => l.ToString())) + $"\nfailures {a.GetProperty("failures")}\n{a.Text("outcome")}";
}
