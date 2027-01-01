using System.Text;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;

namespace R6PhaseB;

/// <summary>An invented manoeuvre that satisfies every rule, then one defect at a time; each must be rejected for its own reason.</summary>
internal static class ManoeuvreFixtures
{
    private static readonly string[] Names = ["manoeuvre.jsonl", "resumed.jsonl"];

    public static string Run()
    {
        (List<JsonObject> rows, int resume) = Whole();
        string[] pass = Outcome(rows, resume);
        Require(pass.Length == 0, "Passing fixture: " + string.Join(", ", pass));
        int beforeEnd = rows.Count - 1;
        int Second(string phase, int index) => rows.Select((r, i) => (r, i)).Where(p => (string?)p.r["Kind"] == "second" && (string?)p.r["Phase"] == phase).ElementAt(index).i;
        const string Healthy = "no trip, open breaker or unconverged hydraulics";
        (string Expected, int Row, string Field, JsonNode Value)[] cases =
        [
            ("synchronism", beforeEnd, "MaximumPhaseRadians", 1.58), ("synchronism", beforeEnd, "MaximumPhaseRadians", "NaN"), ("frequency", beforeEnd, "MinimumFrequencyHz", 49.89), ("frequency", beforeEnd, "MaximumFrequencyHz", 50.11),
            (Healthy, beforeEnd, "Completed", false), (Healthy, beforeEnd, "Failure", "protection trip"), (Healthy, beforeEnd, "RollbackSteps", 1), (Healthy, beforeEnd, "FallbackCommitViolations", 1),
            (Healthy, beforeEnd, "UnsafeCommitViolations", 1), (Healthy, beforeEnd, "UntargetedBranchDisagreementSteps", 1),
            ("pump", Second("raise", 30), "PumpKgS", 94.9), ("pump", Second("lower", 30), "PumpKgS", 105.1), ("pump", Second("top", 9), "PumpKgS", "NaN"),
            ("drum level", Second("top", 10), "DrumLevel", 0.449), ("drum level", Second("after", 10), "DrumLevel", 0.551),
            ("final power at 6 MWe", Second("top", 5_300), "ElectricalMwe", 5.94), ("final power at 5 MWe", Second("after", 3_599), "ElectricalMwe", 5.06), ("final power at 6 MWe", Second("top", 4_200), "RequestedMwe", 5.9),
            ("final pressure at 6 MWe", Second("top", 4_200), "DrumPressureMpa", 6.46), ("final pressure at 5 MWe", Second("after", 2_400), "DrumPressureMpa", 6.34),
            ("final level at 6 MWe", Second("top", 4_200), "DrumLevel", 0.506), ("final level at 5 MWe", Second("after", 2_400), "DrumLevel", 0.494),
            ("complete manoeuvre", Second("after", 10), "Elapsed", 3), ("complete manoeuvre", Second("after", 10), "Phase", "top"),
        ];
        foreach (var item in cases)
        {
            Expect([item.Expected], With(rows, item.Row, item.Field, item.Value), resume);
        }

        foreach (string quantity in new[] { "TransferMismatchKgS", "StageOwnershipW", "MassClosureKg", "EnergyClosureJ", "BalanceMassKgS", "BalancePowerW" })
        {
            JsonObject maxima = rows[^1]["Maxima"]!.DeepClone().AsObject();
            maxima[quantity] = 0.1;
            Expect(["conservation"], With(rows, beforeEnd, "Maxima", maxima), resume);
        }

        // Just outside the final windows the same values are allowed: the windows start where the contract says.
        Expect([], With(rows, Second("top", 4_199), "ElectricalMwe", 5.5), resume);
        Expect([], With(rows, Second("after", 2_399), "DrumPressureMpa", 6.3), resume);
        Expect(["complete manoeuvre"], [.. rows.Where((_, i) => i != rows.FindIndex(r => (string?)r["Kind"] == "command"))], resume - 1);

        int reached = rows.FindIndex(r => (string?)r["Kind"] == "target-reached");
        Expect(["complete manoeuvre"], With(rows, reached, "Elapsed", 903), resume);
        Expect(["complete manoeuvre"], With(rows, rows.FindIndex(r => (string?)r["Kind"] == "command"), "Presses", 9), resume);

        byte[] first = Bytes(rows), rest = Bytes(rows[(resume + 1)..]), other = Bytes(With(rows, Second("after", 100), "ThermalMw", 33.1)[(resume + 1)..]);
        Require(Failures(first, rest, first, other).SequenceEqual(["two identical processes"]), "Repeat fixture");
        Require(Failures(first, other, first, other).SequenceEqual(["identical resumption"]), "Resumption fixture");
        string[] stopped = Outcome([.. rows[..(Second("raise", 5) + 1)], With(rows, beforeEnd, "Completed", false)[^1]], null);
        Require(stopped.Contains(Healthy) && stopped.Contains("complete manoeuvre") && stopped.Contains("final power at 5 MWe") && stopped.Contains("identical resumption"), "Stopped fixture");
        return $"PASS-P4-121-FIXTURES {cases.Length + 14} cases";
    }

    /// <summary>Real records, known answer: shortened exact-v9 loses synchronism and is incomplete, but its resumption is identical and nothing else goes wrong.</summary>
    public static string Shakedown(string folder)
    {
        byte[][] files = [.. Names.Select(name => File.ReadAllBytes(Path.Combine(folder, name)))];
        string[] failures = Failures(files[0], files[1], files[0], files[1]);
        Require(failures.Contains("synchronism") && failures.Contains("frequency") && failures.Contains("complete manoeuvre")
            && !failures.Any(f => f is "identical resumption" or "two identical processes" or "conservation" or "no trip, open breaker or unconverged hydraulics"), "Shakedown: " + string.Join(", ", failures));
        return "PASS-P4-121-SHAKEDOWN rejected for: " + string.Join(", ", failures);
    }

    private static string[] Failures(byte[] a, byte[] b, byte[] c, byte[] d)
    {
        Dictionary<string, byte[]> files = new() { ["run-1/" + Names[0]] = a, ["run-1/" + Names[1]] = b, ["run-2/" + Names[0]] = c, ["run-2/" + Names[1]] = d };
        var analysis = new ManoeuvreTrial().Judge(name => files[name]);
        string[] failures = [.. analysis.GetProperty("failures").EnumerateArray().Select(f => f.GetString()!)];
        Require(failures.Length == 0 == (analysis.GetProperty("outcome").GetString() == ManoeuvreTrial.Passed), "Outcome and failures disagree");
        return failures;
    }

    private static string[] Outcome(List<JsonObject> rows, int? resume)
    {
        byte[] whole = Bytes(rows), rest = resume is { } at ? Bytes(rows[(at + 1)..]) : [];
        return Failures(whole, rest, whole, rest);
    }

    private static void Expect(string[] expected, List<JsonObject> rows, int resume)
    {
        string[] observed = Outcome(rows, resume);
        // A phase label that moves also changes the final windows; the expected reason must be there and nothing else unless it is that case.
        Require(expected.Length == 0 ? observed.Length == 0 : expected.All(observed.Contains) && (observed.Length == expected.Length || expected[0] == "complete manoeuvre"),
            $"Fixture: expected [{string.Join(", ", expected)}], observed [{string.Join(", ", observed)}]");
    }

    private static List<JsonObject> With(List<JsonObject> rows, int index, string field, JsonNode value)
    {
        List<JsonObject> copy = [.. rows];
        copy[index] = rows[index].DeepClone().AsObject();
        copy[index][field] = value.DeepClone();
        return copy;
    }

    private static byte[] Bytes(IEnumerable<JsonObject> rows) => Encoding.UTF8.GetBytes(string.Concat(rows.Select(r => r.ToJsonString() + "\n")));

    private static (List<JsonObject> Rows, int Resume) Whole()
    {
        List<JsonObject> rows = [];
        int elapsed = 0, resume = -1;
        void Seconds(string phase, int count, double load)
        {
            for (int i = 0; i < count; i++)
            {
                rows.Add(new() { ["Kind"] = "second", ["Phase"] = phase, ["Elapsed"] = ++elapsed, ["RequestedMwe"] = load, ["ElectricalMwe"] = load, ["ThermalMw"] = load * 6.6, ["PumpKgS"] = 100, ["DrumLevel"] = 0.5,
                    ["DrumPressureMpa"] = 6.4, ["ValvePercent"] = 50, ["SuctionSteamFraction"] = 0 });
            }
        }

        void Move(string phase, int sign, double from)
        {
            rows.Add(new() { ["Kind"] = "command", ["Phase"] = phase, ["Elapsed"] = elapsed, ["Presses"] = ManoeuvreTrial.Presses });
            Seconds(phase, ManoeuvreTrial.RampSeconds, from + (sign * 0.5));
            rows.Add(new() { ["Kind"] = "target-reached", ["Phase"] = phase, ["Elapsed"] = elapsed });
        }

        rows.Add(new() { ["Kind"] = "second", ["Phase"] = "start", ["Elapsed"] = 0 });
        Seconds("before", ManoeuvreTrial.Before, 5);
        Move("raise", 1, 5);
        Seconds("top", ManoeuvreTrial.ResumeAt, 6);
        resume = rows.Count;
        rows.Add(new() { ["Kind"] = "resume-point", ["Elapsed"] = elapsed });
        Seconds("top", ManoeuvreTrial.Top - ManoeuvreTrial.ResumeAt, 6);
        Move("lower", -1, 6);
        Seconds("after", ManoeuvreTrial.After, 5);
        rows.Add(new()
        {
            ["Kind"] = "end", ["Completed"] = true, ["Failure"] = null, ["Steps"] = 100L * elapsed, ["MaximumPhaseRadians"] = 0.4, ["MinimumFrequencyHz"] = 49.97, ["MaximumFrequencyHz"] = 50.01, ["MinimumMoistureDrainKgS"] = 1.0,
            ["Maxima"] = new JsonObject { ["TransferMismatchKgS"] = 0, ["StageOwnershipW"] = 0, ["MassClosureKg"] = 0, ["EnergyClosureJ"] = 0, ["BalanceMassKgS"] = 0, ["BalancePowerW"] = 0 },
            ["RollbackSteps"] = 0, ["FallbackCommitViolations"] = 0, ["UnsafeCommitViolations"] = 0, ["UntargetedBranchDisagreementSteps"] = 0,
        });
        return (rows, resume);
    }
}
