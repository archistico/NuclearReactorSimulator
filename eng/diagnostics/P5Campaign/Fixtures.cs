using System.Text;
using System.Text.Json.Nodes;
using R3Protocol;
using static R3Protocol.Evidence;

namespace P5Campaign;

/// <summary>Invented records that satisfy every rule, then one defect at a time; each must be rejected for its own reason only.</summary>
internal static class Fixtures
{
    private const string Trip = "error, trip or open breaker", Values = "hydraulics or values";
    private static readonly string[] Legs = [.. Judge.Short, .. Judge.Long];
    private static int cases;

    public static string Run()
    {
        cases = 0;
        Parallel.ForEach(Legs, leg =>
        {
            Expect(leg, [], _ => { });
            foreach (var (expected, field, value) in Common(leg))
            {
                Expect(leg, expected is null ? [] : [expected], rows => rows[^1][field] = value?.DeepClone());
            }
        });
        foreach (string quantity in new[] { "TransferMismatchKgS", "StageOwnershipW", "MassClosureKg", "EnergyClosureJ", "BalanceMassKgS", "BalancePowerW" })
        {
            Expect("save", ["conservation"], rows => rows[^1]["Maxima"]![quantity] = 0.1);
            Expect("save", ["conservation"], rows => rows[^1]["Maxima"]![quantity] = "NaN");
        }

        Parallel.Invoke(Mission, Degraded, Protection, Save, Steady, Cycles);
        Dictionary<string, byte[]> all = Legs.SelectMany(leg => Good(leg)).ToDictionary();
        Require(Judge.Whole(n => all[n], true).Text("outcome") == Judge.Passed && Judge.Whole(n => all[n], false).Text("outcome") == "P5-SHORT-LEGS-PASS", "Whole campaign");
        all["run-2/five.timing.json"] = Timing(28_800);
        var late = Judge.Whole(n => all[n], true);
        Require(late.Text("outcome") == Judge.Blocked && late.Items("failures").Single().GetString() == "five: speed", "Blocked campaign");
        return $"PASS-P5-124-FIXTURES {cases + 3} cases";
    }

    private static (string? Expected, string Field, JsonNode? Value)[] Common(string leg)
    {
        string? If(string name) => leg == "protection" ? null : name;
        return
        [
            (Trip, "Completed", false), (Trip, "Failure", "WaterSteamStateOutOfRangeException"), ("complete record", "Steps", 1),
            (Values, "NonFiniteSteps", 1), (Values, "UnconvergedSteps", 1), (Values, "RollbackRequiredSteps", 1), (Values, "RollbackSteps", 1), (Values, "FallbackCommitViolations", 1), (Values, "UnsafeCommitViolations", 1), (Values, "UntargetedBranchDisagreementSteps", 1),
            ("exhaust pressure", "MinimumExhaustPa", 2_315.8), ("exhaust pressure", "MinimumExhaustPa", "NaN"),
            (If("synchronism"), "MaximumPhaseRadians", 1.571), (If("synchronism"), "MaximumPhaseRadians", "NaN"), (If("frequency"), "MinimumFrequencyHz", 49.89), (If("frequency"), "MaximumFrequencyHz", 50.11),
            (If("pump"), "MinimumPumpKgS", 94.9), (If("pump"), "MaximumPumpKgS", 105.1), (If("pump"), "MaximumPumpKgS", "NaN"), (If("drum level"), "MinimumDrumLevel", 0.449), (If("drum level"), "MaximumDrumLevel", 0.551),
        ];
    }

    private static void Mission()
    {
        const string Window = "completed in its window";
        foreach (var (state, step) in new[] { ("Completed", 107_999), ("Completed", 150_001), ("Failed", 118_000) })
        {
            Expect("mission", [Window], rows => { JsonObject row = Kind(rows, "mission")[1]; (row["State"], row["Terminal"]) = (state, step); });
        }

        Expect("mission", [Window], rows => rows.Insert(rows.Count - 1, new() { ["Kind"] = "mission", ["LogicalStep"] = 200_000, ["State"] = "Failed", ["Terminal"] = 118_000 }));
        foreach (var (field, value) in new[] { ("DuplicateRows", 1), ("LifecycleRows", 33), ("RecentRows", 101) })
        {
            Expect("mission", ["evidence rows"], rows => rows[^1][field] = value);
        }

        Expect("mission", ["unexpected fault"], rows => rows.Insert(rows.Count - 1, new() { ["Kind"] = "faults", ["LogicalStep"] = 200, ["Active"] = 1 }));
        Expect("mission", [Trip], rows => rows.Insert(rows.Count - 1, Protected(200, false, true)));
        ExpectFile("mission", ["slowing down"], "run-2/mission.timing.json", Timing(1_000, 2.1));
        ExpectFile("mission", [], "run-2/mission.timing.json", Timing(1_000, 1.9));
        ExpectFile("mission", ["speed"], "run-1/mission.timing.json", Timing(3_600));
        ExpectFile("mission", ["two identical runs"], "run-2/mission.jsonl", Bytes([new() { ["Kind"] = "end" }]));
    }

    private static void Degraded()
    {
        foreach (var (index, field, value) in new (int, string, JsonNode)[] { (2, "LogicalStep", 30_002), (2, "LogicalStep", 29_999), (2, "Effective", "SupervisoryAutomatic"), (2, "Health", "Normal"), (3, "LogicalStep", 60_002), (3, "Effective", "Assisted") })
        {
            Expect("degraded", ["authority"], rows => Kind(rows, "authority")[index][field] = value.DeepClone());
        }

        Expect("degraded", ["fault at its steps"], rows => Kind(rows, "faults")[2]["LogicalStep"] = 60_001);
        Expect("degraded", ["final power"], rows => Seconds(rows, "degraded")[840]["ElectricalMwe"] = 5.06);
        Expect("degraded", [], rows => Seconds(rows, "degraded")[839]["ElectricalMwe"] = 5.06);
        Expect("degraded", ["complete record"], rows => rows.Remove(Seconds(rows, "degraded")[100]));
    }

    private static void Protection()
    {
        const string Scram = "scram at its step and kept";
        Expect("protection", [Scram], rows => Kind(rows, "protection")[1]["LogicalStep"] = 30_002);
        Expect("protection", [Scram], rows => rows.Insert(rows.Count - 1, Protected(33_001, false, true)));
        Expect("protection", [], rows => rows.Insert(rows.Count - 1, Protected(33_001, true, false)));
        Expect("protection", [Scram], rows => rows.Insert(1, Protected(200, false, false)));
        Expect("protection", ["supervision suspended"], rows => Kind(rows, "authority")[2]["LogicalStep"] = 30_003);
        Expect("protection", ["manual control"], rows => Kind(rows, "authority")[3]["Effective"] = "Assisted");
        Expect("protection", ["commands"], rows => Kind(rows, "command")[1]["LogicalStep"] = 33_100);
    }

    private static void Save()
    {
        byte[] other = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Good("save")["run-1/save.original.txt"]).Replace("frame|9000|", "frame|9000|x", StringComparison.Ordinal));
        ExpectFile("save", ["file replayed"], "save.replayed.txt", other);
        ExpectFile("save", ["resumed from the checkpoint"], "save.continued.txt", other);
        ExpectFile("save", ["two identical runs"], "run-2/save.session.json", new byte[3]);
        Expect("save", ["one frame for each step"], rows => Kind(rows, "sizes")[0]["Frames"] = 12_000);
        Expect("save", ["file size"], rows => Kind(rows, "sizes")[0]["Half"] = 400);
        Expect("save", ["resumed during the ramp"], rows => Kind(rows, "resumed")[0]["LoadTargetMwe"] = null);
    }

    private static void Steady()
    {
        foreach (var (field, value, name) in new[] { ("ElectricalMwe", 5.06, "power"), ("RequestedMwe", 5.1, "power"), ("DrumPressureMpa", 6.46, "pressure"), ("DrumLevel", 0.506, "level") })
        {
            Expect("five", ["whole hold: " + name], rows => Seconds(rows, "hold")[3][field] = value);
        }

        Expect("six", ["after 5,400 s: pressure"], rows => Seconds(rows, "top")[5_400]["DrumPressureMpa"] = 6.5);
        Expect("six", [], rows => Seconds(rows, "top")[5_399]["DrumPressureMpa"] = 6.5);
        Expect("six", ["complete record"], rows => Seconds(rows, "top")[3]["Elapsed"] = 1);
    }

    private static void Cycles()
    {
        Expect("cycles", ["top-3: level"], rows => Seconds(rows, "top-3")[4_200]["DrumLevel"] = 0.506);
        Expect("cycles", [], rows => Seconds(rows, "top-3")[4_199]["DrumLevel"] = 0.506);
        Expect("cycles", ["after-4: power"], rows => Seconds(rows, "after-4")[5_399]["ElectricalMwe"] = 4.94);
        void Shift(List<JsonObject> rows, string phase, string field, double by) => Seconds(rows, phase).ForEach(r => r[field] = (double)r[field]! + by);
        Expect("cycles", ["after: cycles 2-4 pressure"], rows => Shift(rows, "after-4", "DrumPressureMpa", 0.051));
        Expect("cycles", ["top: cycles 2-4 level"], rows => Shift(rows, "top-2", "DrumLevel", 0.0051));
        Expect("cycles", [], rows => Shift(rows, "after-1", "DrumPressureMpa", 0.2));
        Expect("cycles", ["complete record"], rows => Seconds(rows, "raise-2").ForEach(r => r["Phase"] = "lower-1"));
        List<JsonObject> stopped = [.. Rows("cycles").Take(2_000)];
        JsonObject end = Rows("cycles")[^1];
        (end["Completed"], end["Failure"]) = (false, "protection trip or open breaker");
        string[] observed = Judge.Leg("cycles", Pair("cycles", [.. stopped, end])).Failures;
        Require(observed.Contains(Trip) && observed.Contains("complete record") && observed.Contains("after-4: power") && observed.Contains("after: cycles 2-4 pressure"), "Stopped fixture: " + string.Join(", ", observed));
        Interlocked.Increment(ref cases);
    }

    private static void Expect(string leg, string[] expected, Action<List<JsonObject>> spoil)
    {
        List<JsonObject> rows = Rows(leg);
        spoil(rows);
        Compare(leg, expected, Pair(leg, rows));
    }

    /// <summary>Replaces one file in one run, or in both when no run is named.</summary>
    private static void ExpectFile(string leg, string[] expected, string file, byte[] data)
    {
        Dictionary<string, byte[]> files = Good(leg);
        foreach (string name in file.StartsWith("run-", StringComparison.Ordinal) ? [file] : Judge.Runs.Select(r => $"{r}/{file}"))
        {
            files[name] = data;
        }

        Compare(leg, expected, n => files[n]);
    }

    private static void Compare(string leg, string[] expected, Func<string, byte[]> read)
    {
        string[] observed = Judge.Leg(leg, read).Failures;
        Require(observed.SequenceEqual(expected), $"Fixture {leg}: expected [{string.Join(", ", expected)}], observed [{string.Join(", ", observed)}]");
        Interlocked.Increment(ref cases);
    }

    private static Func<string, byte[]> Pair(string leg, List<JsonObject> rows)
    {
        Dictionary<string, byte[]> files = Extra(leg);
        foreach (string run in Judge.Runs) { files[$"{run}/{leg}.jsonl"] = Bytes(rows); }
        return n => files[n];
    }

    private static Dictionary<string, byte[]> Good(string leg)
    {
        Dictionary<string, byte[]> files = Extra(leg);
        byte[] data = Bytes(Rows(leg));
        foreach (string run in Judge.Runs) { files[$"{run}/{leg}.jsonl"] = data; }
        return files;
    }

    private static Dictionary<string, byte[]> Extra(string leg)
    {
        Dictionary<string, byte[]> files = [];
        foreach (string run in Judge.Runs)
        {
            files[$"{run}/{leg}.timing.json"] = Timing(leg == "save" ? 100 : 500);
            if (leg == "save")
            {
                byte[] frames = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Range(0, 12_001).Select(i => $"frame|{i}|A|1|1\n")));
                foreach (string name in Judge.SaveFiles) { files[$"{run}/{name}"] = name.EndsWith(".txt", StringComparison.Ordinal) ? frames : new byte[1_000]; }
            }
        }

        return files;
    }

    private static byte[] Timing(double wall, double slow = 1) => Json(new { Wall = wall, WindowWall = Enumerable.Range(0, 12).Select(i => i < 9 ? 10 : 10 * slow).ToArray(), PeakWorkingSetBytes = 1 });

    private static byte[] Bytes(IEnumerable<JsonObject> rows) => Encoding.UTF8.GetBytes(string.Concat(rows.Select(r => r.ToJsonString() + "\n")));

    private static List<JsonObject> Kind(List<JsonObject> rows, string kind) => [.. rows.Where(r => (string?)r["Kind"] == kind)];

    private static List<JsonObject> Seconds(List<JsonObject> rows, string phase) => [.. rows.Where(r => (string?)r["Kind"] == "second" && (string?)r["Phase"] == phase)];

    private static JsonObject Protected(int step, bool scram, bool closed) => new() { ["Kind"] = "protection", ["LogicalStep"] = step, ["Scram"] = scram, ["TurbineTrip"] = !closed && !scram, ["GeneratorTrip"] = !closed, ["BreakerClosed"] = closed };

    private static JsonObject Mode(int step, string requested, string effective, string health) => new() { ["Kind"] = "authority", ["LogicalStep"] = step, ["Requested"] = requested, ["Effective"] = effective, ["Health"] = health };

    private static List<JsonObject> Rows(string leg)
    {
        (string Phase, int Seconds, double Load)[] phases = leg switch
        {
            "mission" => [("mission", 3_600, 5)],
            "degraded" => [("degraded", 900, 5)],
            "protection" => [("before", 300, 5), ("scram", 30, 0), ("rods", 270, 0), ("manual", 300, 0)],
            "save" => [("before", 10, 5), ("ramp", 110, 5.4)],
            "five" => [("hold", 28_800, 5)],
            "six" => [("raise", 300, 5.5), ("top", 28_800, 6)],
            _ => [("before", 600, 5), .. Enumerable.Range(1, 4).SelectMany(i => new[] { ($"raise-{i}", 300, 5.5), ($"top-{i}", 5_400, 6d), ($"lower-{i}", 301, 5.5), ($"after-{i}", 5_400, 5d) })],
        };
        List<JsonObject> rows = [Protected(0, false, true)];
        const string Supervisory = "SupervisoryAutomatic";
        void Fault(int step, int active) => rows.Add(new() { ["Kind"] = "faults", ["LogicalStep"] = step, ["Active"] = active });
        void Command(string name, int step) => rows.Add(new() { ["Kind"] = "command", ["Name"] = name, ["LogicalStep"] = step });
        if (Judge.Short.Contains(leg)) { Fault(0, 0); }
        switch (leg)
        {
            case "mission":
                rows.Add(new() { ["Kind"] = "mission", ["LogicalStep"] = 0, ["State"] = "Active", ["Terminal"] = null });
                rows.Add(new() { ["Kind"] = "mission", ["LogicalStep"] = 118_001, ["State"] = "Completed", ["Terminal"] = 118_001 });
                break;
            case "degraded":
                Fault(30_000, 1);
                Fault(60_000, 0);
                rows.AddRange([Mode(0, Supervisory, "Assisted", "Normal"), Mode(1, Supervisory, Supervisory, "Normal"), Mode(30_001, Supervisory, "Assisted", "Degraded"), Mode(60_001, Supervisory, Supervisory, "Normal")]);
                break;
            case "protection":
                rows.AddRange([Protected(30_001, true, true), Mode(0, Supervisory, "Assisted", "Normal"), Mode(1, Supervisory, Supervisory, "Normal"), Mode(30_002, Supervisory, "Assisted", "SuspendedByProtection"), Mode(60_001, "Manual", "Manual", "Normal")]);
                Command("scram", 30_000);
                Command("rods", 33_000);
                Command("manual", 60_000);
                break;
            case "save":
                rows.Add(new() { ["Kind"] = "sizes", ["Full"] = 1_000, ["Half"] = 500, ["Frames"] = 12_001 });
                rows.Add(new() { ["Kind"] = "resumed", ["LogicalStep"] = 6_000, ["LoadTargetMwe"] = 6 });
                break;
        }

        int elapsed = 0;
        foreach (var (phase, seconds, load) in phases)
        {
            for (int i = 0; i < seconds; i++)
            {
                rows.Add(new()
                {
                    ["Kind"] = "second", ["Phase"] = phase, ["Elapsed"] = ++elapsed, ["RequestedMwe"] = load, ["ElectricalMwe"] = load, ["ThermalMw"] = 33, ["PumpKgS"] = 100, ["DrumLevel"] = 0.5, ["DrumPressureMpa"] = 6.4, ["ValvePercent"] = 40, ["SuctionSteamFraction"] = 0,
                });
            }
        }

        JsonObject end = new()
        {
            ["Kind"] = "end", ["Completed"] = true, ["Failure"] = null, ["Steps"] = 100 * elapsed,
            ["Maxima"] = new JsonObject { ["TransferMismatchKgS"] = 1e-8, ["StageOwnershipW"] = 1e-3, ["MassClosureKg"] = 1e-6, ["EnergyClosureJ"] = 1e-2, ["BalanceMassKgS"] = 1e-8, ["BalancePowerW"] = 1e-3 },
            ["MaximumPhaseRadians"] = 1.57, ["MinimumFrequencyHz"] = 49.9, ["MaximumFrequencyHz"] = 50.1, ["MinimumPumpKgS"] = 95, ["MaximumPumpKgS"] = 105, ["MinimumDrumLevel"] = 0.45, ["MaximumDrumLevel"] = 0.55, ["MinimumExhaustPa"] = 2_316,
            ["LifecycleRows"] = 32, ["RecentRows"] = 100, ["DuplicateRows"] = 0, ["Score"] = 99,
        };
        foreach (string counter in new[] { "NonFiniteSteps", "UnconvergedSteps", "RollbackRequiredSteps", "RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps" }) { end[counter] = 0; }
        rows.Add(end);
        return rows;
    }

    /// <summary>Real records, known answer: shortened exact-v9 is incomplete, loses synchronism when loaded and trips in two legs, while repetition, accounting and the file are sound.</summary>
    public static string Shakedown(string folder)
    {
        string[] failures = [.. Judge.Whole(name => File.ReadAllBytes(Path.Combine(folder, name)), true).Items("failures").Select(f => f.GetString()!)];
        Require(Legs.All(leg => failures.Contains(leg + ": complete record")) && new[] { "mission: " + Trip, "save: " + Trip, "six: synchronism", "six: frequency", "cycles: synchronism", "mission: completed in its window", "mission: exhaust pressure", "save: resumed during the ramp" }.All(failures.Contains)
            && !failures.Any(f => f.EndsWith("identical runs", StringComparison.Ordinal) || f.EndsWith("conservation", StringComparison.Ordinal) || f.EndsWith(Values, StringComparison.Ordinal) || f.EndsWith("replayed", StringComparison.Ordinal) || f.EndsWith("from the checkpoint", StringComparison.Ordinal) || f.EndsWith("evidence rows", StringComparison.Ordinal)
                || f is "five: synchronism" or "five: pump" or "degraded: pump" or "five: whole hold: power"), "Shakedown: " + string.Join("; ", failures));
        return "PASS-P5-124-SHAKEDOWN rejected for: " + string.Join("; ", failures);
    }
}
