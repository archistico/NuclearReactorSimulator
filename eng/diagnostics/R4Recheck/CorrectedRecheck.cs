using System.Text.Json;
using System.Text.Json.Nodes;
using R3Protocol;
using R4Materiality;
using static R3Protocol.Evidence;

namespace R4Recheck;

/// <summary>
/// The calibrated judge with one approved correction: dry steam needs no moisture drain, so during the load rise the
/// drain may be zero. It must still be finite and not negative, and above zero in the 5 MWe reference.
/// </summary>
internal sealed class CorrectedRecheck : ISubject
{
    private const string Load = "load MoistureDrain";
    private readonly CandidateRecheck original = new();

    public string Id => original.Id;

    public string File => original.File;

    public string Tests => original.Tests;

    public int Processes => original.Processes;

    public string[] Inputs =>
    [
        .. original.Inputs, "eng/contracts/r4-materiality-recheck64-proposal.md",
        .. new[] { "CorrectedRecheck.cs", "Program.cs", "R4Recheck.csproj" }.Select(file => "eng/diagnostics/R4Recheck/" + file),
    ];

    public object Policy
    {
        get
        {
            JsonObject policy = JsonSerializer.SerializeToNode(original.Policy)!.AsObject();
            policy["moisture_drain"] = new JsonObject { ["background"] = "above zero", ["load"] = "finite and not negative" };
            return policy;
        }
    }

    public JsonElement Judge(Func<string, byte[]> read) => Correct(original.Judge(read));

    public string Summary(JsonElement analysis) => original.Summary(analysis);

    private static JsonElement Correct(JsonElement analysis)
    {
        JsonElement drain = analysis.Items("ends")[1].GetProperty("MinimumMoistureDrainKgS");
        bool valid = drain.ValueKind == JsonValueKind.Number && drain.GetDouble() >= 0;
        string[] violations = analysis.Items("limit_violations").Select(v => v.GetString()!).Where(v => !(valid && v == Load)).ToArray();
        JsonObject corrected = JsonNode.Parse(analysis.GetRawText())!.AsObject();
        corrected["limit_violations"] = new JsonArray([.. violations.Select(v => (JsonNode)v)]);
        corrected["outcome"] = CandidateRecheck.Decide(analysis.Flag("processes_identical"), analysis.Flag("arrived"), violations.Length == 0,
            analysis.Text("classification"), analysis.Text("formula_classification"), analysis.Text("upper_classification"));
        return corrected.ToElement();
    }

    public static string Fixtures()
    {
        const string Clear = "HYDRAULIC-MATERIALITY-NOT-DEMONSTRATED";
        const string Pass = "R4-PASS-PENDING-REVIEW";
        const string Blocked = "R4-TRAJECTORY-BLOCKING";
        (string Expected, JsonNode Drain, string[] Violations, string Class)[] cases =
        [
            (Pass, 0.0, [Load], Clear), (Pass, 0.3, [], Clear), (Blocked, -1e-9, [Load], Clear), (Blocked, "NaN", [Load], Clear), (Blocked, "Infinity", [Load], Clear),
            (Blocked, 0.0, ["background MoistureDrain", Load], Clear), (Blocked, 0.0, [Load, "load MassClosureKg"], Clear),
            ("R4-MATERIALITY-BLOCKING", 0.0, [Load], "HYDRAULIC-MATERIALITY-CONFIRMED"),
        ];
        foreach (var item in cases)
        {
            JsonElement result = Correct(new JsonObject
            {
                ["processes_identical"] = true, ["arrived"] = true, ["classification"] = item.Class, ["formula_classification"] = item.Class, ["upper_classification"] = item.Class,
                ["limit_violations"] = new JsonArray([.. item.Violations.Select(v => (JsonNode)v)]),
                ["ends"] = new JsonArray(new JsonObject(), new JsonObject { ["MinimumMoistureDrainKgS"] = item.Drain }),
            }.ToElement());
            Require(result.Text("outcome") == item.Expected, $"Drain fixture: {result.Text("outcome")} instead of {item.Expected}");
        }

        return $"PASS-R4-DRAIN-FIXTURES {cases.Length} cases";
    }
}
