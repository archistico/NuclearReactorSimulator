using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Trial 57: the frozen final point of trial 56 is run for one hundred Running steps in three separate processes. Nothing is
/// searched or corrected; the point either meets the predeclared criteria or it does not.
/// </summary>
internal sealed class Confirmation57 : IAdaptiveSearch
{
    private const string Parent = "r3-repaired-final-search56";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const int Runs = 3;
    private const int LastStep = 100;
    private const int Window = 3;
    private const double Criterion = 1;
    private static readonly int[] Sampled = [1, 2, 5, 10, 20, 50, 100];
    private readonly RecordAudit audit;
    private readonly JsonElement expected;

    public Confirmation57(Evidence evidence)
    {
        audit = new RecordAudit(evidence.Load(Plan));
        Dictionary<string, byte[]> parent = evidence.Frozen(Parent);
        JsonElement previous = Parse(parent["04-analysis.json"]);
        Require(previous.Flag("integrated_root_observed") && previous.Flag("final_point_meets_every_threshold"), "Parent root");
        double[] coordinates = previous.Numbers("final_coordinates");
        double[] operating = previous.Numbers("final_operating");
        expected = Enumerable.Range(1, previous.GetProperty("batches").GetInt32())
            .SelectMany(b => ParseLines(parent[$"batch-{b:D3}/03-measurements.jsonl"]))
            .First(r => r.Text("Id").EndsWith("/repeat/1", StringComparison.Ordinal) && r.Numbers("Coordinates").SequenceEqual(coordinates) && r.Numbers("OperatingPointFractions").SequenceEqual(operating));
        Policy = new
        {
            runs = Runs,
            running_steps = LastStep,
            step_seconds = 0.01,
            maximum_batches = Runs,
            maximum_batch_recipes = 1,
            maximum_runtime_steps = Runs * (LastStep + 4),
            independence = "each run is a separate process with a fresh recipe; no state is shared",
            recipe = "final point of " + Parent + ", unchanged",
            residual_criterion = Criterion,
            residual_checkpoints = (string[])["seed-step1", "post-seed", .. Sampled.Select(s => s.ToString(CultureInfo.InvariantCulture))],
            every_step = "healthy, that is finite, no trip, breaker closed, no rollback and closed mass and energy; inside the official range of power, pump flow, drum level and governor",
            identity = "the first three checkpoints equal those of the parent, and the three runs are identical in every recorded value and state hash",
            other_steps = "the residual maximum of every step is reported; outside the sampled checkpoints it does not decide",
            ledgers = "mass, energy, torque and cycle power recomputed offline for every step",
            non_fluid_conditions = "the recipe changes the initial neutron population, solid temperatures and three biases, unlike the fluid-only family of the original plan; the outcome does not authorize its integration",
            outcomes = (string[])["CANDIDATE-CONFIRMED-100-STEPS", "CANDIDATE-NOT-QUALIFIED"],
            domain_center_coordinates = coordinates,
            domain_center_operating = operating,
            domain_fluid_radius = 1e-9,
            domain_operating_radius = 1e-9,
            tuning = false,
            production_changes = 0,
            seed_installation = false,
            r3_passed = false,
            m10_closed = false,
        };
    }

    public string Protocol => "r3-repaired-confirmation57";

    public string MeasurementConsole => "R3ConfirmationObservation";

    public object Policy { get; }

    public string[] ParentProtocols => [Parent];

    public string[] InputFiles => [Plan];

    public string[] ConsoleFiles => ["AdaptiveRun", "Confirmation57", "Evidence", "JsonExtensions", "Numerics", "RecordAudit"];

    public JsonElement Run(MeasureBatch measure)
    {
        object request = new { Coordinates = expected.Numbers("Coordinates"), OperatingPointFractions = expected.Numbers("OperatingPointFractions") };
        JsonElement[][] runs = Enumerable.Range(1, Runs).Select(run => measure(run, [Named(request, $"run/{run}")],
            new { residual_maximum_at_most = Criterion, first_three_checkpoints = "identical to " + Parent })).ToArray();
        for (int run = 1; run < Runs; run++)
        {
            Require(runs[run].Length == runs[0].Length, "Run length drift");
            foreach ((JsonElement a, JsonElement b) in runs[run].Zip(runs[0]))
            {
                string? drift = JsonExtensions.Difference(a, b, ignoredRootProperty: "Id");
                Require(drift is null, "Run identity drift: " + drift);
            }
        }

        JsonElement[] lines = runs[0];
        string? moved = JsonExtensions.Difference(lines[0], expected, ignoredRootProperty: "Id");
        Require(moved is null, "First checkpoints differ from the parent: " + moved);
        return Judge(lines);
    }

    private JsonElement Judge(JsonElement[] lines)
    {
        JsonElement first = lines[0];
        JsonElement[] later = lines.Skip(1).Where(l => l.TryGetProperty("Step", out _)).ToArray();
        JsonElement? stopped = lines.Skip(1).Where(l => !l.TryGetProperty("Step", out _)).Select(l => (JsonElement?)l).SingleOrDefault();
        Require(later.Select(l => l.GetProperty("Step").GetInt32()).SequenceEqual(Enumerable.Range(2, later.Length)), "Step order");
        (string Name, JsonElement Observation)[] all =
        [
            .. new[] { "seed-step1", "post-seed", "1" }.Zip(first.Items("Observations")),
            .. later.Select(l => (l.GetProperty("Step").GetInt32().ToString(CultureInfo.InvariantCulture), l.GetProperty("Observation"))),
        ];
        double error = audit.VerifyAll(first).Select(Math.Abs).Max();
        int audited = Window;
        for (int start = Window; start + Window <= all.Length; start += Window)
        {
            // The ledgers expect the names of the three initial checkpoints; only this copy carries them.
            JsonElement[] part = all[start..(start + Window)].Select((a, i) =>
            {
                JsonObject copy = JsonNode.Parse(a.Observation.GetRawText())!.AsObject();
                copy["Checkpoint"] = first.Items("Observations")[i].Text("Checkpoint");
                return copy.ToElement();
            }).ToArray();
            JsonNode record = JsonSerializer.SerializeToNode(new
            {
                Id = "window",
                Reason = part.All(o => o.Flag("Healthy")) ? "VALID" : "HEALTH-SENTINEL",
                Raw = all[start - 1].Observation.GetProperty("Nodes"),
                Residuals = part.SelectMany(o => o.Numbers("ScaledResiduals")).ToArray(),
                Phases = part.Select(o => o.GetProperty("Nodes")).Prepend(all[start - 1].Observation.GetProperty("Nodes")).SelectMany(n => n.EnumerateArray().Select(p => p.Text("Phase"))).ToArray(),
                Observations = part,
            })!;
            error = audit.VerifyAll(record.ToElement()).Select(Math.Abs).Append(error).Max();
            audited += Window;
        }

        var steps = all.Select(a => new
        {
            checkpoint = a.Name,
            maximum_residual = MaximumAbsolute(a.Observation.Numbers("ScaledResiduals")),
            row = Row(a.Observation.Numbers("ScaledResiduals")),
            healthy = a.Observation.Flag("Healthy"),
            in_envelope = a.Observation.Flag("InEnvelope"),
            electrical_mwe = a.Observation.Number("ElectricalMwe"),
            pump_kg_s = a.Observation.Number("PumpKgS"),
            drum_level = a.Observation.Number("DrumLevel"),
            governor = a.Observation.Number("Governor"),
        }).ToArray();
        string[] names = ["seed-step1", "post-seed", .. Sampled.Select(s => s.ToString(CultureInfo.InvariantCulture))];
        bool complete = stopped is null && later.Length == LastStep - 1;
        bool residuals = complete && names.All(n => steps.Single(s => s.checkpoint == n).maximum_residual <= Criterion);
        bool healthy = complete && steps.All(s => s.healthy);
        bool envelope = complete && steps.All(s => s.in_envelope);
        return new
        {
            status = "PASS-CONFIRMATION-57-EVIDENCE",
            outcome = Classify(lines),
            batches = Runs,
            recipes = Runs,
            running_steps = later.Length + 1,
            interrupted = stopped?.Text("Reason"),
            runs_identical = true,
            parent_checkpoints_identical = true,
            sampled_residuals_within_criterion = residuals,
            every_step_healthy = healthy,
            every_step_in_official_range = envelope,
            maximum_sampled_residual = names.Select(n => steps.SingleOrDefault(s => s.checkpoint == n)?.maximum_residual ?? 0).Max(),
            maximum_residual_every_step = steps.Max(s => s.maximum_residual),
            first_step_above_criterion = steps.FirstOrDefault(s => s.maximum_residual > Criterion)?.checkpoint,
            steps_with_audited_ledgers = audited,
            maximum_global_energy_ledger_error_w = error,
            steps,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "One simulated second; not the 120 s qualification of R3",
                "The recipe also changes non-fluid initial conditions; its integration needs a separate contract",
            ],
        }.ToElement();
    }

    private static int Row(double[] residuals) => Enumerable.Range(0, residuals.Length).MaxBy(i => Math.Abs(residuals[i]));

    private static object Named(object request, string id)
    {
        JsonObject named = new() { ["Id"] = id };
        foreach (JsonProperty property in request.ToElement().EnumerateObject())
        {
            named[property.Name] = JsonNode.Parse(property.Value.GetRawText());
        }

        return named;
    }

    /// <summary>The judge accepts a quiet run and refuses one altered value of each kind.</summary>
    public string Fixtures()
    {
        JsonElement last = expected.Items("Observations")[2];
        JsonElement[] Lines(int changed, Action<JsonObject>? change) =>
        [
            expected,
            .. Enumerable.Range(2, LastStep - 1).Select(step =>
            {
                JsonObject observation = JsonNode.Parse(last.GetRawText())!.AsObject();
                if (step == changed)
                {
                    change!(observation);
                }

                return new JsonObject { ["Step"] = step, ["Observation"] = observation }.ToElement();
            }),
        ];
        string Outcome(JsonElement[] lines) => Classify(lines);
        Require(Outcome(Lines(0, null)) == "CANDIDATE-CONFIRMED-100-STEPS", "Quiet fixture");
        Require(Outcome(Lines(50, o => o["ScaledResiduals"]![3] = 1.01)) == "CANDIDATE-NOT-QUALIFIED", "Residual fixture");
        Require(Outcome(Lines(51, o => o["ScaledResiduals"]![3] = 1.01)) == "CANDIDATE-CONFIRMED-100-STEPS", "Unsampled residual fixture");
        Require(Outcome(Lines(51, o => o["Healthy"] = false)) == "CANDIDATE-NOT-QUALIFIED", "Health fixture");
        Require(Outcome(Lines(51, o => o["InEnvelope"] = false)) == "CANDIDATE-NOT-QUALIFIED", "Range fixture");
        Require(Outcome(Lines(0, null)[..60]) == "CANDIDATE-NOT-QUALIFIED", "Interrupted fixture");
        return "PASS-CONFIRMATION-57-FIXTURES";
    }

    /// <summary>The predeclared criteria; an interrupted run lacks observations and fails.</summary>
    private static string Classify(JsonElement[] lines)
    {
        JsonElement[] all = [.. lines[0].Items("Observations"), .. lines.Skip(1).Where(l => l.TryGetProperty("Observation", out _)).Select(l => l.GetProperty("Observation"))];
        bool good = all.Length == LastStep + 2 && all.All(o => o.Flag("Healthy") && o.Flag("InEnvelope"))
            && all[..2].Concat(Sampled.Select(s => all[s + 1])).All(o => MaximumAbsolute(o.Numbers("ScaledResiduals")) <= Criterion);
        return good ? "CANDIDATE-CONFIRMED-100-STEPS" : "CANDIDATE-NOT-QUALIFIED";
    }

    public string Summary(JsonElement analysis) =>
        string.Join('\n', analysis.Items("steps").Where((_, i) => i < 5 || i % 5 == 1).Select(s =>
            $"{s.Text("checkpoint")}: max={s.Number("maximum_residual"):G6} row={s.GetProperty("row").GetInt32()} healthy={s.Flag("healthy")} range={s.Flag("in_envelope")} "
            + $"MWe={s.Number("electrical_mwe"):F6} pump={s.Number("pump_kg_s"):F5} level={s.Number("drum_level"):F7} governor={s.Number("governor"):F6}"))
        + $"\n{analysis.Text("outcome")} steps={analysis.GetProperty("running_steps").GetInt32()} sampled={analysis.Number("maximum_sampled_residual"):G6} every={analysis.Number("maximum_residual_every_step"):G6} "
        + $"first-above={analysis.GetProperty("first_step_above_criterion")} audited={analysis.GetProperty("steps_with_audited_ledgers").GetInt32()} ledger={analysis.Number("maximum_global_energy_ledger_error_w"):G3} W\n{analysis.Text("status")}";
}
