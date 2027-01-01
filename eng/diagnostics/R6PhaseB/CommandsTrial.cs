using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R6PhaseB;

/// <summary>The criteria of contract 117 for the commands of the desktop, applied to the records alone. A value that is not a number never satisfies a limit.</summary>
internal sealed class CommandsTrial : ITrial
{
    private const string Passed = "R6-COMMANDS-PASS-PENDING-REVIEW";
    private const string Blocked = "R6-COMMANDS-BLOCKING";
    private const string Timing = "timing.json";
    private const double PhaseLimit = 1.571, RequestLimit = 6, FuelLimit = 350, CoolantSaturationPa = 2_339.3, ExhaustLimit = CoolantSaturationPa * 0.99;
    private const int ScramWithinSteps = 100;
    private static readonly string[] Counters = ["UnconvergedSteps", "RollbackRequiredSteps", "RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps"];

    /// <summary>The conservation limits of R3.</summary>
    private static readonly (string Name, double Limit)[] Conservation =
        [("TransferMismatchKgS", 1e-8), ("StageOwnershipW", 1e-3), ("MassClosureKg", 1e-6), ("EnergyClosureJ", 1e-2), ("BalanceMassKgS", 1e-8), ("BalancePowerW", 1e-3)];

    /// <summary>Each action, its length and the sign that the command really reached the plant.</summary>
    private static readonly (string Name, int Seconds, string Sign, Func<JsonElement[], JsonElement, bool> Done)[] Actions =
    [
        ("load-raise-spaced", 600, "request ends at 6 MWe", Ends(6)), ("load-raise-after-hold", 600, "request ends at 6 MWe", Ends(6)), ("load-and-reactor-at-once", 600, "request ends at 6 MWe", Ends(6)),
        ("load-raise-to-ten", 600, "request ends at 6 MWe", Ends(6)), ("load-lower-to-zero", 600, "request ends at 3 MWe", Ends(3)),
        ("scram", 600, "scram seen", (rows, _) => rows.Any(r => r.Flag("Scram"))), ("turbine-trip", 600, "turbine trip seen", (rows, _) => rows.Any(r => r.Flag("TurbineTrip"))),
        ("generator-trip", 600, "generator trip seen", (rows, _) => rows.Any(r => r.Flag("GeneratorTrip"))), ("breaker-open", 600, "breaker open at the end", (rows, _) => !rows[^1].Flag("BreakerClosed")),
        ("unload-open-scram", 600, "breaker open and scram seen", (rows, _) => !rows[^1].Flag("BreakerClosed") && rows.Any(r => r.Flag("Scram"))),
        ("pump-stop", 600, "pump at rest", (_, end) => !end.IsNull("PumpStoppedStep")), ("full-unload", 1_800, "request ends at zero", Ends(0)),
        ("trip-reset-reconnect", 900, "trip, then breaker closed again and request at 1 MWe", (rows, end) => rows.Any(r => r.Flag("GeneratorTrip")) && rows[^1].Flag("BreakerClosed") && Ends(1)(rows, end)),
    ];

    public string Id => "r6-operator-commands118";

    public string Method => "NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.M10R6OperatorCommandsTests.Candidate_EveryAction";

    public string OutputVariable => "NRS_R6_OUTPUT";

    public string ContractVariable => "NRS_R6_CONTRACT_SHA256";

    public string[] Records => [.. Actions.Select(a => a.Name + ".jsonl"), Timing];

    public string[] Inputs => ["eng/contracts/r6-activation-planning114.md", "eng/contracts/r6-phase-a116.md"];

    public object Policy => new
    {
        candidate = "CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine",
        actions = Actions.Select(a => new { name = a.Name, seconds = a.Seconds, command_arrived = a.Sign }).ToArray(),
        errors = "none",
        zero_counters = Counters,
        conservation = Conservation.Select(c => new { quantity = c.Name, maximum = c.Limit }).ToArray(),
        minimum_exhaust_pressure_pa = new { limit = ExhaustLimit, coolant_saturation_at_20_celsius = CoolantSaturationPa, tolerance = 0.01 },
        maximum_request_mwe = RequestLimit,
        phase = new { maximum_radians = PhaseLimit, when = "breaker closed and no trip active, every step" },
        pump_stop = new { scram_within_steps = ScramWithinSteps, maximum_fuel_celsius = FuelLimit },
        speed = "each action takes less wall time than simulated time, in both processes",
        repeat = "two processes write identical records; wall times are kept apart",
        reported_only = "drum level and pressure, fuel temperature of the other actions, electrical power",
        attempts = 1,
        outcomes = (string[])[Passed, Blocked],
        production_default_change = false,
        m10_closed = false,
    };

    private static Func<JsonElement[], JsonElement, bool> Ends(double megawatts) => (rows, _) => Math.Abs(Value(rows[^1], "RequestedMwe") - megawatts) <= 1e-6;

    private static double Value(JsonElement row, string name) => row.GetProperty(name) is { ValueKind: JsonValueKind.Number } value ? value.GetDouble() : double.NaN;

    private static double? Shown(double value) => double.IsFinite(value) ? value : null;

    public JsonElement Judge(Func<string, byte[]> read)
    {
        List<string> failures = [];
        void Check(bool holds, string name)
        {
            if (!holds) { failures.Add(name); }
        }

        List<object> results = [];
        JsonElement[][] timing = [.. Protocol.Runs.Select(run => Parse(read($"{run}/{Timing}")).EnumerateArray().ToArray())];
        foreach (var action in Actions)
        {
            byte[] data = read($"{Protocol.Runs[0]}/{action.Name}.jsonl");
            JsonElement[] lines = ParseLines(data), rows = [.. lines.Where(l => l.Text("Kind") == "second")];
            JsonElement end = lines[^1];
            Check(data.SequenceEqual(read($"{Protocol.Runs[1]}/{action.Name}.jsonl")), $"{action.Name}: two identical processes");
            Check(end.Text("Kind") == "end" && end.Flag("Completed") && end.IsNull("Failure"), $"{action.Name}: error");
            Check(rows.Select(r => r.GetProperty("Elapsed").GetInt32()).SequenceEqual(Enumerable.Range(0, action.Seconds + 1)) && end.GetProperty("Steps").GetInt64() == 100L * action.Seconds, $"{action.Name}: complete record");
            Check(action.Done(rows, end), $"{action.Name}: command arrived");
            Check(Counters.All(c => Value(end, c) == 0), $"{action.Name}: hydraulics");
            Check(Conservation.All(c => Value(end.GetProperty("Maxima"), c.Name) <= c.Limit), $"{action.Name}: conservation");
            Check(Value(end, "MinimumExhaustPa") >= ExhaustLimit, $"{action.Name}: exhaust pressure");
            Check(Value(end, "MaximumRequestMwe") <= RequestLimit + 1e-9, $"{action.Name}: request");
            Check(Value(end, "MaximumConnectedPhaseRadians") < PhaseLimit, $"{action.Name}: synchronism");
            long? delay = end.IsNull("PumpStoppedStep") || end.IsNull("ScramStep") ? null : end.GetProperty("ScramStep").GetInt64() - end.GetProperty("PumpStoppedStep").GetInt64();
            if (action.Name == "pump-stop")
            {
                Check(delay is >= 0 and <= ScramWithinSteps, "pump-stop: scram");
                Check(Value(end, "MaximumFuelCelsius") <= FuelLimit, "pump-stop: fuel");
            }

            double[] wall = [.. timing.Select(t => t.Where(r => r.Text("Name") == action.Name && r.GetProperty("Simulated").GetInt32() == action.Seconds).Select(r => Value(r, "Wall")).DefaultIfEmpty(double.NaN).Single())];
            Check(wall.All(w => w < action.Seconds), $"{action.Name}: speed");
            double[] level = [.. rows.Select(r => Value(r, "DrumLevel"))], pressure = [.. rows.Select(r => Value(r, "DrumPressureMpa"))];
            results.Add(new
            {
                action = action.Name,
                failure = end.IsNull("Failure") ? null : end.Text("Failure"),
                wall_seconds = wall.Select(Shown).ToArray(),
                maximum_phase_radians = Shown(Value(end, "MaximumConnectedPhaseRadians")),
                maximum_request_mwe = Shown(Value(end, "MaximumRequestMwe")),
                minimum_exhaust_pa = Shown(Value(end, "MinimumExhaustPa")),
                maximum_fuel_celsius = Shown(Value(end, "MaximumFuelCelsius")),
                scram_steps_after_pump_stop = delay,
                drum_level = new[] { Shown(level.Min()), Shown(level.Max()) },
                drum_pressure_mpa = new[] { Shown(pressure.Min()), Shown(pressure.Max()) },
                final_electrical_mwe = Shown(Value(rows[^1], "ElectricalMwe")),
                largest_conservation_fraction = Shown(Conservation.Max(c => Value(end.GetProperty("Maxima"), c.Name) / c.Limit)),
            });
        }

        return new { status = "R6-COMMANDS-118-EVIDENCE", outcome = failures.Count == 0 ? Passed : Blocked, failures, actions = results, production_default_changed = false, m10_closed = false }.ToElement();
    }

    public string Summary(JsonElement a) => string.Join('\n', a.Items("actions").Select(r => r.ToString())) + $"\nfailures {a.GetProperty("failures")}\n{a.Text("outcome")}";

    /// <summary>Invented records that satisfy every rule, then one defect at a time; each must be rejected for its own reason only.</summary>
    public string Fixtures()
    {
        Dictionary<string, byte[]> good = Invented();
        string[] Failures(Dictionary<string, byte[]> files)
        {
            JsonElement analysis = Judge(name => files[name]);
            string[] failures = [.. analysis.Items("failures").Select(f => f.GetString()!)];
            Require(failures.Length == 0 == (analysis.Text("outcome") == Passed), "Outcome and failures disagree");
            return failures;
        }

        Require(Failures(good) is [], "Passing fixture: " + string.Join(", ", Failures(good)));
        void Expect(string expected, string action, Action<List<JsonObject>> spoil, bool both = true)
        {
            Dictionary<string, byte[]> files = new(good);
            List<JsonObject> rows = [.. Encoding.UTF8.GetString(good[$"run-1/{action}.jsonl"]).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!.AsObject())];
            spoil(rows);
            byte[] data = Bytes(rows);
            foreach (string run in both ? Protocol.Runs : Protocol.Runs[1..]) { files[$"{run}/{action}.jsonl"] = data; }
            string[] observed = Failures(files);
            Require(observed.SequenceEqual([$"{action}: {expected}"]), $"Fixture {action}: expected {expected}, observed {string.Join(", ", observed)}");
        }

        (string Expected, string Action, string Field, JsonNode Value)[] ends =
        [
            ("error", "scram", "Completed", false), ("error", "scram", "Failure", "WaterSteamStateOutOfRangeException"), ("complete record", "scram", "Steps", 59_999),
            .. Counters.Select(c => ("hydraulics", "turbine-trip", c, (JsonNode)1)),
            ("exhaust pressure", "turbine-trip", "MinimumExhaustPa", 2_315.8), ("exhaust pressure", "turbine-trip", "MinimumExhaustPa", "NaN"), ("request", "load-raise-to-ten", "MaximumRequestMwe", 6.1),
            ("synchronism", "load-raise-spaced", "MaximumConnectedPhaseRadians", 1.571), ("synchronism", "load-raise-spaced", "MaximumConnectedPhaseRadians", "NaN"),
            ("scram", "pump-stop", "ScramStep", 1_102), ("scram", "pump-stop", "ScramStep", 900), ("scram", "pump-stop", "ScramStep", null!), ("fuel", "pump-stop", "MaximumFuelCelsius", 350.1),
        ];
        foreach (var item in ends)
        {
            Expect(item.Expected, item.Action, rows => rows[^1][item.Field] = item.Value?.DeepClone());
        }

        foreach (var (name, limit) in Conservation)
        {
            Expect("conservation", "full-unload", rows => rows[^1]["Maxima"]![name] = limit * 1.01);
        }

        Expect("complete record", "breaker-open", rows => rows.RemoveAt(300));
        Expect("two identical processes", "breaker-open", rows => rows[300]["ThermalMw"] = 1, both: false);
        Expect("command arrived", "load-lower-to-zero", rows => rows[^2]["RequestedMwe"] = 5);
        Expect("command arrived", "scram", rows => rows.ForEach(r => r["Scram"] = false));
        Expect("command arrived", "trip-reset-reconnect", rows => rows[^2]["BreakerClosed"] = false);
        // Values that the contract allows or only reports.
        Dictionary<string, byte[]> allowed = new(good);
        allowed["run-2/" + Timing] = Times(0.9);
        Require(Failures(allowed) is [], "Different wall times");
        allowed["run-2/" + Timing] = Times(1);
        Require(Failures(allowed).Length == Actions.Length && Failures(allowed).All(f => f.EndsWith(": speed", StringComparison.Ordinal)), "Speed fixture");
        return $"PASS-R6-118-FIXTURES {ends.Length + Conservation.Length + 8} cases";
    }

    private static byte[] Bytes(IEnumerable<JsonObject> rows) => Encoding.UTF8.GetBytes(string.Concat(rows.Select(r => r.ToJsonString() + "\n")));

    private static byte[] Times(double fraction) => Json(Actions.Select(a => new { a.Name, Simulated = a.Seconds, Wall = a.Seconds * fraction }).ToArray());

    private static Dictionary<string, byte[]> Invented()
    {
        Dictionary<string, byte[]> files = [];
        foreach (var action in Actions)
        {
            double load = action.Name switch { "load-lower-to-zero" => 3, "full-unload" => 0, "trip-reset-reconnect" => 1, _ when action.Name.StartsWith("load", StringComparison.Ordinal) => 6, _ => 5 };
            bool open = action.Name is "breaker-open" or "unload-open-scram";
            List<JsonObject> rows = [.. Enumerable.Range(0, action.Seconds + 1).Select(s => new JsonObject
            {
                ["Kind"] = "second", ["Elapsed"] = s, ["RequestedMwe"] = s == 0 ? 5 : load, ["ElectricalMwe"] = load, ["BreakerClosed"] = !open || s < 10, ["ThermalMw"] = 33, ["DrumLevel"] = 0.5, ["DrumPressureMpa"] = 6.4,
                ["Scram"] = s > 10 && action.Name is "scram" or "unload-open-scram" or "pump-stop", ["TurbineTrip"] = s > 10 && action.Name == "turbine-trip", ["GeneratorTrip"] = s is > 10 and < 70 && action.Name is "generator-trip" or "trip-reset-reconnect",
            })];
            bool pump = action.Name == "pump-stop";
            rows.Add(new()
            {
                ["Kind"] = "end", ["Completed"] = true, ["Failure"] = null, ["Steps"] = 100 * action.Seconds, ["Maxima"] = new JsonObject(Conservation.Select(c => KeyValuePair.Create(c.Name, (JsonNode?)c.Limit))),
                ["MaximumConnectedPhaseRadians"] = 1.57, ["MaximumRequestMwe"] = 6, ["MinimumExhaustPa"] = 2_316, ["MaximumFuelCelsius"] = 350, ["ScramStep"] = pump ? 1_101 : null, ["PumpStoppedStep"] = pump ? 1_001 : null,
            });
            foreach (string counter in Counters) { rows[^1][counter] = 0; }
            foreach (string run in Protocol.Runs) { files[$"{run}/{action.Name}.jsonl"] = Bytes(rows); }
        }

        foreach (string run in Protocol.Runs) { files[$"{run}/{Timing}"] = Times(0.5); }
        return files;
    }

    /// <summary>Real records, known answer: shortened exact-v9 has none of the repairs, so the old defects must be found and nothing must be wrong with its accounting.</summary>
    public string Shakedown(string folder)
    {
        string[] failures = [.. Judge(name => File.ReadAllBytes(Path.Combine(folder, name.Split('/')[1]))).Items("failures").Select(f => f.GetString()!)];
        Require(new[] { "turbine-trip: exhaust pressure", "generator-trip: exhaust pressure", "pump-stop: scram", "load-raise-to-ten: request", "load-raise-to-ten: synchronism", "full-unload: synchronism", "scram: complete record" }.All(failures.Contains)
            && !failures.Any(f => f.EndsWith("conservation", StringComparison.Ordinal) || f.EndsWith("identical processes", StringComparison.Ordinal) || f.EndsWith("error", StringComparison.Ordinal)), "Shakedown: " + string.Join(", ", failures));
        return "PASS-R6-118-SHAKEDOWN rejected for: " + string.Join(", ", failures);
    }
}
