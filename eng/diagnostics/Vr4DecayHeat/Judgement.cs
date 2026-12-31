using System.Text.Json;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Physics.Reactor.DecayHeat;
using NuclearReactorSimulator.Domain.Physics.Reactor.ThermalPower;
using R3Protocol;
using static R3Protocol.Evidence;

namespace Vr4DecayHeat;

internal sealed class Judgement(Evidence evidence)
{
    private const string Id = "vr4-decay-heat87";
    private const string Predecessor = "vr3-iodine-xenon83";
    private const string Folder = "eng/diagnostics/Vr4DecayHeat/";
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string AnalysisPath = $"artifacts/{Id}/analysis.json";
    private const string Gap = "REFERENCE-GAP-NO-CANONICAL-PRODUCTION-CONFIG";
    private const string Active = "VR4-STOP-ACTIVE-OWNER";
    private const string Invalid = "VR4-INVALID";

    private static object Policy => new
    {
        plants = new[] { "Exact-V9", "Candidate C4", "every other versioned initial condition" },
        inactive_when = "no use of the decay-heat types outside their own folders, only zero or copied values, no model object and zero decay power in every plant",
        outcomes = new[] { Gap, Active, Invalid },
        runtime_steps_after_construction = 0,
        attempts = 1,
    };

    private static bool Read(Finding f) => f.Objects > 100 && f.LogicalStep >= 0 && f.LargestDecayWatts == 0 && f.LargestFissionWatts >= 0
        && f.Powers.Contains("IntegratedPrimaryCircuitInputs.TotalDecayHeatPower") && f.Powers.Contains("FuelChannelGroupSetSnapshot.TotalDecayHeatPower");

    public static string Decide(Wiring wiring, Finding[] plants, bool repeated) =>
        !wiring.Inactive && !wiring.Assigned.Any(a => a.EndsWith("UNREADABLE", StringComparison.Ordinal)) || plants.Any(p => p.ModelObjects > 0 || p.LargestDecayWatts > 0) ? Active
        : wiring.Complete && repeated && plants.Length >= 2 && plants.All(Read) ? Gap
        : Invalid;

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        _ => Review(),
    };

    private sealed record Box(object? Inner, Power SomeDecayHeatPower);

    private static string Fixtures()
    {
        const string call = "x = new IntegratedPrimaryCircuitInputs(\n a, F(b, c), Power.Zero, {0}, d);";
        Wiring Text(string value, string extra = "") => Wiring.Of([("src/A.cs", call.Replace("{0}", value) + extra), ("src/Physics/Reactor/DecayHeat/DecayHeatSolver.cs", "class DecayHeatSolver { }")]);
        Finding good = new("p", 0, 1000, 0, ["FuelChannelGroupSetSnapshot.TotalDecayHeatPower", "IntegratedPrimaryCircuitInputs.TotalDecayHeatPower"], 0, 1);
        Wiring zero = Text("Power.Zero", " // new DecayHeatDefinition(");
        (string Expected, string Actual)[] cases =
        [
            (Gap, Decide(zero, [good, good], true)),
            (Active, Decide(Text("Power.FromWatts(5)"), [good, good], true)),
            (Active, Decide(Text("Power.Zero", " DecayHeatState s;"), [good, good], true)),
            (Active, Decide(Text("Power.Zero", " new DecayHeatDefinition(1);"), [good, good], true)),
            (Active, Decide(zero, [good, good with { LargestDecayWatts = 1e-9 }], true)),
            (Active, Decide(zero, [good, good with { ModelObjects = 1 }], true)),
            (Invalid, Decide(zero, [good, good with { Powers = [] }], true)),
            (Invalid, Decide(zero, [good, good with { LargestDecayWatts = double.NaN }], true)),
            (Invalid, Decide(zero, [good], true)),
            (Invalid, Decide(zero, [good, good], false)),
            (Invalid, Decide(Text("Power.Zero, 1"), [good, good], true)),
            (Invalid, Decide(Wiring.Of([]), [good, good], true)),
        ];
        for (int i = 0; i < cases.Length; i++)
        {
            Require(cases[i].Expected == cases[i].Actual, $"Case {i}: expected {cases[i].Expected}, got {cases[i].Actual}");
        }

        // The walk must find both a model object and a power hidden inside collections.
        object model = new DecayHeatDefinition("m", [new DecayHeatGroupDefinition("g", DecayHeatGenerationFraction.FromFraction(0.05), DecayConstant.FromPerSecond(0.1))], [new DecayHeatDestinationDefinition("fuel", HeatDepositionFraction.FromFraction(1))]);
        Finding hidden = Plant.Walk("hidden", new Box(new Dictionary<string, object> { ["a"] = new List<object> { new Box(model, Power.FromWatts(3)) } }, Power.Zero));
        Require(hidden.ModelObjects >= 3 && hidden.LargestDecayWatts == 3, $"Walk found {hidden.ModelObjects} model objects and {hidden.LargestDecayWatts} W");
        return $"PASS-VR4-FIXTURES {cases.Length} decisions; hidden model and power found; plant not built";
    }

    private JsonElement Judge()
    {
        Wiring wiring = Wiring.Read(evidence);
        Finding[] plants = Plant.All();
        bool repeated = plants.ToElement().GetRawText() == Plant.All().ToElement().GetRawText();
        return new
        {
            outcome = Decide(wiring, plants, repeated),
            repeated_identical = repeated,
            source = new { files = wiring.Files, users_outside_the_model = wiring.Users, constructions = wiring.Definitions, decay_power_given_to_the_primary_circuit = wiring.Assigned },
            plants = plants.Select(p => new { plant = p.Plant, logical_step = p.LogicalStep, objects = p.Objects, model_objects = p.ModelObjects, powers_read = p.Powers, largest_decay_watts = p.LargestDecayWatts, largest_fission_watts = p.LargestFissionWatts }).ToArray(),
            runtime_steps_after_construction = 0,
            production_default_changed = false,
        }.ToElement();
    }

    private static string Summary(JsonElement a)
    {
        JsonElement source = a.GetProperty("source");
        string List(string name) => string.Join("; ", source.Items(name).Select(e => e.GetString())) is { Length: > 0 } text ? text : "none";
        return $"source files {source.GetProperty("files")}; users outside the model: {List("users_outside_the_model")}; constructions: {List("constructions")}\ndecay power given to the primary circuit: {List("decay_power_given_to_the_primary_circuit")}\n"
            + string.Join('\n', a.Items("plants").Select(p => $"{p.Text("plant"),-95} objects {p.GetProperty("objects"),-7} model objects {p.GetProperty("model_objects")} decay {p.Number("largest_decay_watts")} W, fission {p.Number("largest_fission_watts") / 1e6:F3} MW"))
            + $"\nrepeated identical={a.Flag("repeated_identical")}\n{a.Text("outcome")}";
    }

    private string WriteContract()
    {
        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.Authenticate(Predecessor);
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Policy,
            unchanged_baseline = evidence.Load($"eng/{Predecessor}-contract.json").GetProperty("unchanged_baseline"),
            implementation_files = Pin([$"eng/contracts/{Id}.md", "eng/contracts/vr4-decay-heat-planning86.md", "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs",
                .. new[] { "Judgement.cs", "Plant.cs", "Program.cs", "Source.cs", "Vr4DecayHeat.csproj" }.Select(f => Folder + f)]),
            frozen_inputs = Pin("eng/contracts/m10/M10_FINAL_VR0_REFERENCE_PROVENANCE_CONTRACT.md", $"eng/{Predecessor}-returned.json"),
        }));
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
        JsonElement analysis = Judge();
        evidence.WriteNew(AnalysisPath, Json(analysis));
        return fixtures + "\n" + Summary(analysis);
    }

    private string Freeze()
    {
        Authenticate(false);
        byte[] analysis = evidence.Read(AnalysisPath);
        Same(Parse(analysis));
        evidence.WriteNew($"eng/frozen-evidence/{Id}/analysis.json", analysis);
        byte[] manifest = Json(new { schema = Id + "-frozen-v1", files = new[] { new { file = "analysis.json", stored = "analysis.json", bytes = analysis.Length, sha256 = Digest(analysis), stored_sha256 = Digest(analysis) } } });
        evidence.WriteNew($"eng/frozen-evidence/{Id}/manifest.json", manifest);
        evidence.WriteNew($"eng/{Id}-returned.json", Json(new { schema = Id + "-returned-v1", contract_sha256 = Digest(evidence.Read(ContractPath)), manifest_sha256 = Digest(manifest) }));
        return "PASS-FROZEN " + Id;
    }

    private string Review()
    {
        Authenticate(true);
        JsonElement analysis = Parse(evidence.Frozen(Id)["analysis.json"]);
        Same(analysis);
        return Summary(analysis) + "\noffline review; no runtime step after construction";
    }

    private void Same(JsonElement analysis)
    {
        string? drift = JsonExtensions.Difference(Judge(), analysis);
        Require(drift is null, "Analysis drift: " + drift);
    }
}
