using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R4Materiality;

/// <summary>Synthetic plants with known pressures: every outcome of the candidate must be reachable for its own reason.</summary>
internal static class Fixtures
{
    private const double Resistance = 100;

    public static string Run()
    {
        const string Pass = "R4-PASS-PENDING-REVIEW";
        List<Action> cases = [];
        void Expect(string outcome, string name, double pressureError = 0, double rise = 10, double committedError = 0, bool unresolved = false, string? failure = null, bool drift = false, Action<JsonObject>? change = null) =>
            cases.Add(() => Check(outcome, name, pressureError, rise, committedError, unresolved, failure, drift, change));
        Expect(Pass, "faithful pressures");
        Expect("R4-MATERIALITY-BLOCKING", "large pressure error", pressureError: 200_000);
        Expect("R4-MATERIALITY-BLOCKING", "ten percent error", pressureError: 25_000);
        Expect("R4-NUMERICAL-FLOOR-REVIEW", "solver tolerance larger than a tenth of the phenomenon", rise: 0.02, committedError: 0.009);
        Expect("R4-REFERENCE-GAP", "state outside the reference", unresolved: true);
        Expect("R4-TRAJECTORY-BLOCKING", "trip", failure: "protection trip");
        Expect("R4-TRAJECTORY-BLOCKING", "different processes", drift: true);
        foreach (string name in CandidateRecheck.Limits.Select(l => l.Name))
        {
            Expect("R4-TRAJECTORY-BLOCKING", name, change: end => end["Maxima"]![name] = 1.0);
            Expect("R4-TRAJECTORY-BLOCKING", name + " not finite", change: end => end["Maxima"]![name] = "NaN");
        }

        foreach (string name in new[] { "RollbackSteps", "FallbackCommitViolations", "UnsafeCommitViolations", "UntargetedBranchDisagreementSteps" })
        {
            Expect("R4-TRAJECTORY-BLOCKING", name, change: end => end[name] = 1);
        }

        Expect("R4-TRAJECTORY-BLOCKING", "moisture drain", change: end => end["MinimumMoistureDrainKgS"] = 0.0);
        string?[] errors = new string?[cases.Count];
        Parallel.For(0, cases.Count, i =>
        {
            try
            {
                cases[i]();
            }
            catch (Exception exception)
            {
                errors[i] = exception.Message;
            }
        });
        Require(errors.All(e => e is null), string.Join("; ", errors.Where(e => e is not null)));
        return $"PASS-R4-FIXTURES {cases.Count} cases";
    }

    private static void Check(string outcome, string name, double pressureError, double rise, double committedError, bool unresolved, string? failure, bool drift, Action<JsonObject>? change)
    {
        byte[] background = Plant(Materiality.BackgroundSeconds, 0, pressureError, committedError, false, null, null);
        byte[] load = Plant(Materiality.HoldSeconds, rise, pressureError, committedError, unresolved, failure, change);
        Dictionary<string, byte[]> files = new()
        {
            ["run-1/candidate-background.jsonl"] = background, ["run-2/candidate-background.jsonl"] = background, ["run-1/candidate-load.jsonl"] = load,
            ["run-2/candidate-load.jsonl"] = drift ? Plant(Materiality.HoldSeconds, rise + 1, pressureError, committedError, false, null, null) : load,
        };
        string observed = new CandidateRecheck().Judge(file => files[file]).Text("outcome");
        Require(observed == outcome, $"Fixture '{name}': {observed} instead of {outcome}");
    }

    /// <summary>All nodes hold IF97 liquid; the reference flow is 20 kg/s plus the rise and the plant follows its own pressures.</summary>
    private static byte[] Plant(int seconds, double rise, double pressureError, double committedError, bool unresolved, string? failure, Action<JsonObject>? change)
    {
        StringBuilder text = new();
        void Line(JsonObject row) => text.Append(row.ToJsonString()).Append('\n');
        for (int second = 0; second <= seconds; second++)
        {
            Line(new() { ["Kind"] = "second", ["Elapsed"] = second, ["LogicalStep"] = second * 100, ["FrequencyHz"] = 50.0, ["PumpKgS"] = 100.0, ["Observables"] = new JsonArray([.. Enumerable.Repeat(1.0, 25).Select(v => (JsonNode)v)]) });
        }

        double flow = 20 + rise;
        double driving = flow * flow * Resistance;
        for (int minute = 0; minute <= seconds; minute += 60)
        {
            JsonObject Node(string id, double pressure, double error)
            {
                IapwsReferenceState state = IapwsIf97Reference.Region1(500, pressure / 1e6);
                bool outside = unresolved && minute == 0 && id == "drum";
                return new()
                {
                    ["Id"] = id, ["VolumeM3"] = outside ? 1e-6 : state.SpecificVolumeCubicMetresPerKilogram, ["MassKg"] = 1.0, ["SpecificEnergy"] = state.SpecificInternalEnergyJoulesPerKilogram,
                    ["PressurePa"] = pressure + error, ["Phase"] = "SubcooledLiquid",
                };
            }

            JsonObject Path(string id, string from, string to) =>
                new() { ["Id"] = id, ["From"] = from, ["To"] = to, ["Resistance"] = Resistance, ["BoostPa"] = 0.0, ["CheckValve"] = false, ["FlowKgS"] = Math.Sqrt((driving + (id == "MCP" ? pressureError : 0)) / Resistance) + committedError };
            const double Base = 8e6;
            Line(new()
            {
                ["Kind"] = "minute", ["Elapsed"] = minute, ["LogicalStep"] = minute * 100,
                ["Nodes"] = new JsonArray(Node("suction", Base + (3 * driving), pressureError), Node("pressure", Base + (2 * driving), 0), Node("outlet", Base + driving, 0), Node("drum", Base, 0), Node("feedwater-inventory", Base + driving, 0)),
                ["Paths"] = new JsonArray(Path("MCP", "suction", "pressure"), Path("CHANNEL", "pressure", "outlet"), Path("RETURN", "outlet", "drum"), Path("FEEDWATER-PUMP", "feedwater-inventory", "drum")),
            });
        }

        JsonObject end = new()
        {
            ["Kind"] = "end", ["Completed"] = failure is null, ["Failure"] = failure, ["Steps"] = seconds * 100, ["LogicalStep"] = seconds * 100,
            ["Maxima"] = new JsonObject(CandidateRecheck.Limits.Select(l => KeyValuePair.Create(l.Name, (JsonNode?)0.0))), ["MinimumMoistureDrainKgS"] = 1.0,
            ["RollbackSteps"] = 0, ["FallbackCommitViolations"] = 0, ["UnsafeCommitViolations"] = 0, ["UntargetedBranchDisagreementSteps"] = 0,
        };
        change?.Invoke(end);
        Line(end);
        return Encoding.UTF8.GetBytes(text.ToString());
    }
}
