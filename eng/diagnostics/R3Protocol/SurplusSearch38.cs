using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Trial 38: the net energy stored by the whole circuit enters the step and may not grow from one step to the next.
/// The feedwater inventory starts away from its resolver boundary, at unchanged pressure. Thermal rules are those of trial 37.
/// </summary>
internal sealed class SurplusSearch38 : IAdaptiveSearch
{
    private const string Basis = "r3-repaired-recentered-basis28";
    private const string Parent = "r3-repaired-closed-thermal-search37";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string Volumes = "eng/m10-final-vr2-r3-reference-consistent-seed-integration-implementation1-contract.json";
    private const int MaximumIterations = 18;
    private const int CorrectionRounds = 2;
    private const int MaximumCorrected = 20;
    private const int BatchesPerIteration = 3 + CorrectionRounds;
    private const int RecipesPerIteration = 242 + 240 + 126 + (2 * CorrectionRounds * MaximumCorrected);
    private const int StallLimit = 3;
    private const double StallReduction = 0.005;
    private const double RequiredDecrease = 0.5;
    private const double Tolerance = 0.1;
    private const double FluidRadius = 0.02;
    private const double OperatingRadius = 0.5;
    private static readonly double[] BasisFactors = [0.1, 0.3];
    private static readonly double[] RecoveryFactors = [0.01, 0.03];
    private static readonly int[] Reweightings = [0, 8, 40];
    private static readonly double[] Dampings = [1, 0.3, 0.1, 0.06, 0.03, 0.02, 0.01];
    private static readonly double[] Fractions = [1, 0.4, 0.1];
    private static readonly PressureLimit[] PressureLimits = [new("hotwell", 30_000), new("feedwater-inventory", 35_000)];
    private const double StepThermalLimitW = 20;
    private const double FinalThermalLimitW = 2;
    private const double SurplusAllowanceW = 1;
    private const string Shifted = "feedwater-inventory";
    private static readonly double[] StartEnergyShifts = [-3e-5, -2e-5, -1e-5, 1e-5, 3e-5];
    private readonly int[] energyRows;
    private readonly (string Id, double[] Coordinates, double[] Operating)[] starts;
    private readonly ThermalClosure closure;
    private readonly RecordAudit audit;
    private readonly BranchMap map;
    private readonly JsonElement volumes;
    private readonly JsonElement historical;
    private readonly JsonElement reference;
    private readonly ResolverProbe probe = new();
    private readonly JsonElement policy;
    private readonly (string Label, double Unit, double[] Coordinates, double[] Operating)[] directions;

    public SurplusSearch38(Evidence evidence)
    {
        audit = new RecordAudit(evidence.Load(Plan));
        Dictionary<string, byte[]> parent = evidence.Frozen(Parent);
        JsonElement previous = Parse(parent["04-analysis.json"]);
        JsonElement[] Records(int batch) => ParseLines(parent[$"batch-{batch:D3}/03-measurements.jsonl"]).ToArray();
        historical = Records(1).Single(r => r.Text("Id") == "historical/repeat/1");
        reference = Enumerable.Range(1, previous.GetProperty("batches").GetInt32()).Reverse()
            .SelectMany(b => Records(b).Where(r => r.Text("Id") == "center/repeat/1")).First();
        Require(reference.Numbers("Coordinates").SequenceEqual(previous.Numbers("final_coordinates"))
            && reference.Numbers("OperatingPointFractions").SequenceEqual(previous.Numbers("final_operating")), "Parent final point");
        volumes = evidence.Load(Volumes).GetProperty("candidate_node_volumes_cubic_metres");
        map = new BranchMap(historical, volumes);
        energyRows = SurplusSearchModel.EnergyRows(audit);
        starts = StartEnergyShifts.Select(MatchedStart).ToArray();
        directions = Parse(evidence.Frozen(Basis)["04-analysis.json"]).Items("working_directions").Select(d =>
            (d.Text("label"), Math.Max(-d.Number("lower"), d.Number("upper")), d.Numbers("coordinates"), d.Numbers("operating"))).ToArray();
        int Operating(string label) => Array.FindIndex(directions.Single(d => d.Label == label).Operating, v => v != 0);
        closure = new ThermalClosure(
            historical, reference, volumes.Number("outlet"), Operating("neutron-population"), Operating("fuel-temperature-celsius"), Operating("structure-temperature-celsius"));
        Policy = new
        {
            maximum_iterations = MaximumIterations,
            closing_iterations = 1,
            maximum_batches = (BatchesPerIteration * (MaximumIterations + 1)) + 1,
            maximum_batch_recipes = 242,
            maximum_recipes = ((MaximumIterations + 1) * RecipesPerIteration) + (2 * (StartEnergyShifts.Length + 2)),
            maximum_runtime_steps = (3 * (((MaximumIterations + 1) * RecipesPerIteration) + (2 * (StartEnergyShifts.Length + 2)))) + (2 * ((BatchesPerIteration * (MaximumIterations + 1)) + 1)),
            repeats = 2,
            reference = Parent + " final point",
            start_node = Shifted,
            start_energy_shifts = StartEnergyShifts,
            start_points = starts.Select(s => new { id = s.Id, coordinates = s.Coordinates, operating = s.Operating }).ToArray(),
            start = "only mass and energy of the start node change, at the reference pressure; the lowest measured maximum among starts with every guard, 20 W thermal, pressure, envelope and path limits",
            surplus = "sum of the twelve node energy residuals, in watts, equal to the net energy stored by the circuit",
            surplus_step = "76th residual scaled so that its center value equals the center maximum, with a floor of 0.1 W per unit",
            surplus_rule = "largest absolute surplus over the three checkpoints not above that of the center plus the allowance; for intermediate steps and for the final point",
            surplus_allowance_w = SurplusAllowanceW,
            thermal_closure = "fuel and structure temperatures of every candidate, corrected or not, make both net powers zero at the first checkpoint, from nuclear heat, conductance and the resolved outlet temperature; later checkpoints are predicted with the linear drift",
            intermediate_thermal_limit_w = StepThermalLimitW,
            final_thermal_limit_w = FinalThermalLimitW,
            thermal_limit = "absolute net power of each solid body at every checkpoint; replaces the limit relative to the center for intermediate steps and is added to it for the final point",
            thermal_correction_rounds = CorrectionRounds,
            thermal_correction_maximum_candidates = MaximumCorrected,
            thermal_correction_units = new { thermal_w = ThermalCorrection.ThermalUnitW, envelope_range = ThermalCorrection.EnvelopeUnit, damping = ThermalCorrection.Damping },
            thermal_correction = "candidates failing only the thermal limit (intermediate, or final in the closing iteration), lowest observed maximum first: least squares in the measured basis cancels the observed rates while holding residuals and envelope; the new prediction is the linear one plus the correction, and only its thermal drift includes the error measured before",
            resolver_path_rule = "every node keeps its raw resolver path at all three checkpoints: basis samples, intermediate steps and final point",
            direction_source = Basis + " working_directions; vectors and largest measured amplitudes only",
            basis_factors = BasisFactors,
            recovery_factors = RecoveryFactors,
            recovery = "one extra batch at the smaller factors, only for directions without an accepted column",
            basis_selection = "column at the smaller amplitude, central or else one-sided, agreeing with the larger one within tolerance",
            reweighting_rounds = Reweightings,
            dampings = Dampings,
            step_fractions = Fractions,
            step = "least squares on 75 residuals (unit: center maximum / 5), six thermal rates (10 W) and damping, with Lawson reweighting of the residuals towards the smallest maximum; crossed limits become equalities of weight 10000 and are released when the step pulls away from them, at most four times; the best round respecting every limit is used",
            step_limits = "10% envelope buffer, 60% of each capacity margin, 50% of the distance to a resolver-branch boundary",
            node_pressure_limits = PressureLimits,
            node_pressure_rule = "raw state and all three checkpoints; for intermediate steps and for the final point",
            unmeasured_candidates = "above a node pressure limit, outside the domain, on another resolver path or without settled limits",
            intermediate_acceptance = "lowest observed maximum among candidates with exact raw state, every guard, thermal limits, expansion winner, capacity margin and at least half of the predicted decrease of the maximum",
            required_fraction_of_predicted_decrease = RequiredDecrease,
            closing_acceptance = "after the search stops, one more basis and candidate batch; only a candidate meeting every threshold becomes the final point",
            stops = "maximum <= 1; no acceptable candidate; three consecutive reductions below 0.5%; iteration budget",
            rotor_reference_rule = "TorqueReferenceAboveRated may differ from the center only when every other guard and every prediction threshold holds; also for intermediate steps",
            domain_center_coordinates = reference.Numbers("Coordinates"),
            domain_center_operating = reference.Numbers("OperatingPointFractions"),
            domain_fluid_radius = FluidRadius,
            domain_operating_radius = OperatingRadius,
            operational_envelope = new Dictionary<string, double[]>
            {
                ["ElectricalMwe"] = [4.99, 5.01],
                ["PumpKgS"] = [99.9, 100.1],
                ["DrumLevel"] = [0.49, 0.51],
                ["Governor"] = [29.27, 29.30],
            },
            thermal_measurement_allowance_w = 1.0,
            relative_prediction_tolerance = Tolerance,
            capacity_relative_tolerance = 0.1,
            capacity_prediction_norm_floor_kg_s = 1e-9,
            envelope_prediction_absolute_tolerance_in_range_units = 0.01,
            measured_minimum_margin_fraction = 0.5,
            original_maximum_must_decrease = true,
            energy_ledger_tolerance_w = 0.01,
            mass_ledger_tolerance_kg_s = 1e-6,
            torque_ledger_tolerance_nm = 1e-6,
            production_changes = 0,
            root_criterion_unchanged = true,
            seed_installation = false,
            r3_passed = false,
            m10_closed = false,
        };
        policy = Policy.ToElement();
    }

    public string Protocol => "r3-repaired-surplus-search38";

    public string MeasurementConsole => "R3WideSearchObservation";

    public object Policy { get; }

    public string[] ParentProtocols => [Basis, Parent];

    public string[] InputFiles => [Plan, Volumes];

    public string[] ConsoleFiles =>
    [
        "AdaptiveRun", "BoxedModel", "BranchMap", "BranchModel", "CoupledModel", "Evidence", "JsonExtensions", "LinearProgram", "LocalModel", "Numerics",
        "PressureSearchModel", "ProposalJudge", "ProtocolRun", "RecordAudit", "ResolverProbe", "SearchModel", "SurplusSearch38", "SurplusSearchModel", "ThermalClosure", "ThermalCorrection",
    ];

    /// <summary>The same code drives the acquisition and its offline review; only the source of the records differs.</summary>
    public JsonElement Run(MeasureBatch measure)
    {
        List<object> iterations = [];
        double energyError = 0;
        int recipes = 0;
        int batch = 0;
        int stalled = 0;
        string? stop = null;
        Dictionary<string, JsonElement> Acquire(object[] requests, object predictions)
        {
            recipes += requests.Length;
            Dictionary<string, JsonElement> points = audit.AuditPairs(measure(++batch, requests, predictions), requests.ToElement().EnumerateArray().ToArray(), out double error);
            energyError = Math.Max(energyError, error);
            return points;
        }

        Dictionary<string, JsonElement> opening = Acquire(
            Pairs(starts.Prepend(("reference", reference.Numbers("Coordinates"), reference.Numbers("OperatingPointFractions"))).Prepend(("historical", new double[24], new double[6]))),
            new { reference_maximum_original = Maximum(reference), start_energy_shifts = StartEnergyShifts });
        Same(opening["historical"], historical);
        Same(opening["reference"], reference);
        string? startId = starts.Where(s => ConformingStart(opening[s.Id])).OrderBy(s => Maximum(opening[s.Id])).FirstOrDefault().Id;
        JsonElement start = startId is null ? reference : opening[startId];
        JsonElement center = start;
        JsonElement? Iterate(int iteration, bool closing)
        {
            Dictionary<string, JsonElement> samples = Acquire(BasisRequests(center), new { center_maximum_original = Maximum(center) });
            Same(samples["center"], center);
            (BoxedDirection[] columns, Dictionary<string, string> stencils) = Columns(center, samples, directions, BasisFactors);
            var lost = directions.Where(d => stencils[d.Label] == "unavailable").ToArray();
            string[] recovered = [];
            if (lost.Length > 0)
            {
                Dictionary<string, JsonElement> closer = Acquire(Pairs(Samples(center, lost, RecoveryFactors)), new { recovery = lost.Select(d => d.Label).ToArray() });
                (BoxedDirection[] extra, Dictionary<string, string> found) = Columns(center, closer, lost, RecoveryFactors);
                recovered = extra.Select(d => d.label).ToArray();
                columns = [.. columns.Concat(extra).OrderBy(d => d.label, StringComparer.Ordinal)];
                foreach ((string label, string stencil) in found)
                {
                    stencils[label] = stencil;
                }
            }

            Candidate[] candidates = Candidates(center, columns);
            double before = Maximum(center);
            JsonElement? accepted = null;
            string? acceptedId = null;
            List<JsonObject> results = [];
            if (candidates.Length > 0)
            {
                Dictionary<string, JsonElement> points = Acquire(Pairs(candidates.Select(c => (c.id, c.coordinates, c.operating))), candidates);
                results = candidates.Select(c => Judge(c, points[c.id], center, closing)).ToList();
                ThermalCorrection correction = new(audit, policy.GetProperty("operational_envelope"), center, columns);
                JsonObject[] judged = [.. results];
                Dictionary<string, Candidate> known = candidates.ToDictionary(c => c.id);
                for (int round = 1; round <= CorrectionRounds; round++)
                {
                    Candidate[] corrected = judged.Where(r => (bool)r["only_thermal_limit_failed"]!).OrderBy(r => (double)r["observed_maximum_original"]!).Take(MaximumCorrected)
                        .Select(r => (string)r["id"]!).Select(id => Correct(correction, known[id], points[id], center, round)).OfType<Candidate>().ToArray();
                    if (corrected.Length == 0)
                    {
                        break;
                    }

                    foreach ((string id, JsonElement point) in Acquire(Pairs(corrected.Select(c => (c.id, c.coordinates, c.operating))), corrected))
                    {
                        points[id] = point;
                    }

                    known = corrected.ToDictionary(c => c.id);
                    judged = corrected.Select(c => Judge(c, points[c.id], center, closing)).ToArray();
                    results.AddRange(judged);
                }

                JsonObject? best = results.Where(r => (bool)r[closing ? "eligible" : "acceptable_step"]!).MinBy(r => (double)r["observed_maximum_original"]!);
                if (best is not null)
                {
                    acceptedId = (string)best["id"]!;
                    accepted = points[acceptedId];
                }
            }

            double after = accepted is { } record ? Maximum(record) : before;
            iterations.Add(new
            {
                iteration,
                closing,
                center_maximum_original = before,
                accepted = acceptedId,
                accepted_maximum_original = after,
                accepted_surplus_w = Surplus(accepted ?? center),
                accepted_node_pressures_pa = Pressures(accepted ?? center),
                recovered_directions = recovered,
                unavailable_directions = stencils.Where(s => s.Value == "unavailable").Select(s => s.Key).ToArray(),
                one_sided_directions = stencils.Where(s => s.Value.StartsWith("one-sided", StringComparison.Ordinal)).Select(s => s.Key).ToArray(),
                candidates = results,
            });
            return accepted;
        }

        int count = 0;
        stop = startId is null ? "NO-CONFORMING-START" : null;
        while (stop is null)
        {
            double before = Maximum(center);
            JsonElement? accepted = Iterate(++count, closing: false);
            center = accepted ?? center;
            double after = Maximum(center);
            stalled = after > (1 - StallReduction) * before ? stalled + 1 : 0;
            stop = accepted is null ? "NO-ACCEPTABLE-CANDIDATE"
                : after <= 1 ? "MAXIMUM-WITHIN-CRITERION"
                : stalled >= StallLimit ? "STALLED"
                : count == MaximumIterations ? "ITERATION-BUDGET"
                : null;
        }

        double searched = Maximum(center);
        JsonElement? closed = startId is null ? null : Iterate(count + 1, closing: true);
        center = closed ?? center;

        return new
        {
            status = "PASS-REPAIRED-SURPLUS-SEARCH-38-EVIDENCE",
            stop,
            search_iterations = count,
            search_maximum_original = searched,
            final_point_meets_every_threshold = closed is not null,
            recipes,
            runtime_steps = (3 * recipes) + (2 * batch),
            batches = batch,
            exact_repeats = true,
            maximum_global_energy_ledger_error_w = energyError,
            start_point = startId,
            starts = starts.Select(s => new
            {
                id = s.Id,
                conforming = ConformingStart(opening[s.Id]),
                maximum_original = RecordAudit.HasResiduals(opening[s.Id]) ? Maximum(opening[s.Id]) : (double?)null,
            }).ToArray(),
            reference_maximum_original = Maximum(reference),
            reference_surplus_w = Surplus(reference),
            historical_surplus_w = Surplus(historical),
            start_node_pressures_pa = Pressures(start),
            historical_node_pressures_pa = Pressures(historical),
            start_maximum_original = Maximum(start),
            final_maximum_original = Maximum(center),
            integrated_root_observed = closed is not null && Maximum(center) <= 1,
            final_coordinates = center.Numbers("Coordinates"),
            final_operating = center.Numbers("OperatingPointFractions"),
            final_envelope = RecordAudit.EnvelopeVector(center),
            final_thermal_w = audit.WeightedVector(center)[75..].Select(v => v * 1e6).ToArray(),
            final_physical_residuals = audit.PhysicalResiduals(center),
            iterations,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "Diagnostic search inside a declared neighbourhood; its final point is not a qualified equilibrium",
                "Intermediate steps meet the physical limits, not the 10% prediction thresholds; the basis is remeasured after each one",
                "Phase persistence is observed over three checkpoints only",
                "No seed installation, hundred-step confirmation or R3 qualification",
            ],
        }.ToElement();
    }

    public string Fixtures()
    {
        Require(directions.Length == 30 && BasisRequests(reference).Length == 242, "Basis budget fixture");
        Require(Reweightings.Length * Dampings.Length * Fractions.Length * 2 == 126 && (BatchesPerIteration * (MaximumIterations + 1)) + 1 <= 99, "Candidate budget fixture");
        Require(map.Resolve(reference.Numbers("Coordinates")).Zip(reference.Items("Raw")).All(p => p.First.pressure_pa == p.Second.Number("Pressure")), "Center resolver fixture");

        Require(PressuresWithinLimits(historical) && PressuresWithinLimits(reference), "Start pressure fixture");
        for (int checkpoint = -1; checkpoint < 3; checkpoint++)
        {
            JsonNode altered = JsonSerializer.SerializeToNode(reference)!;
            JsonArray nodes = (checkpoint < 0 ? altered["Raw"] : altered["Observations"]![checkpoint]!["Nodes"])!.AsArray();
            nodes.Single(n => (string)n!["Id"]! == "hotwell")!["Pressure"] = 30_001.0;
            Require(!PressuresWithinLimits(altered.ToElement()), "Pressure limit fixture");
        }

        Require(PathsPersistent(reference), "Reference path fixture");
        JsonNode moved = JsonSerializer.SerializeToNode(reference)!;
        JsonNode suction = moved["Observations"]![2]!["Nodes"]!.AsArray().Single(n => (string)n!["Id"]! == "suction")!;
        suction["Mass"] = (double)suction["Mass"]! * (1 - 1e-4);
        Require(!PathsPersistent(moved.ToElement()), "Changed path fixture");

        foreach (JsonElement record in new[] { historical, reference })
        {
            double[] operating = record.Numbers("OperatingPointFractions");
            double[] rates = closure.Rates(record.Numbers("Coordinates"), operating);
            Require(rates.Zip(audit.WeightedVector(record)[75..77]).All(p => Math.Abs(p.First - (p.Second * 1e6)) < 0.001), "Thermal closure fixture");
            Require(MaximumAbsolute(closure.Rates(record.Numbers("Coordinates"), closure.Close(record.Numbers("Coordinates"), operating))) < 0.001, "Closed point fixture");
        }

        foreach (JsonElement record in new[] { historical, reference })
        {
            // The runtime balance also contains the two solid bodies.
            double[] thermal = audit.WeightedVector(record)[75..];
            for (int k = 0; k < 3; k++)
            {
                double expected = record.Items("Observations")[k].GetProperty("CyclePower").Number("ThermofluidExpectedW");
                Require(Math.Abs(Surpluses(record)[k] + ((thermal[2 * k] + thermal[(2 * k) + 1]) * 1e6) - expected) < 0.01, "Surplus fixture");
            }
        }

        BranchNode[] origin = map.Resolve(reference.Numbers("Coordinates"));
        foreach ((string _, double[] coordinates, double[] _) in starts)
        {
            Require(origin.Zip(map.Resolve(coordinates)).All(p => p.First.id == Shifted
                ? Math.Abs(p.Second.pressure_pa!.Value - p.First.pressure_pa!.Value) < 0.01 : p.First == p.Second), "Matched start fixture");
        }

        // The rotor rule hides one flag only: every other mechanical flag must still be seen by the guards.
        foreach ((string flag, bool available) in new[] { ("TorqueReferenceAboveRated", true), ("ThermodynamicWorkLimited", false) })
        {
            JsonNode altered = JsonSerializer.SerializeToNode(reference)!;
            JsonNode mechanical = altered["Observations"]![1]!["Extra"]!["Mechanical"]!;
            mechanical[flag] = !(bool)mechanical[flag]!;
            JsonElement record = altered.ToElement();
            Require(!RecordAudit.Guards(record, reference).Flag("available") && RotorChanged(record, reference) == available, "Rotor flag fixture");
            Require(RecordAudit.Guards(WithRotorReference(record, reference), reference).Flag("available") == available, "Rotor rule fixture");
        }

        JsonObject Full(double predicted, double observed) => new()
        {
            ["guards"] = new JsonObject { ["available"] = true },
            ["thermal_constraints_conforming"] = true,
            ["observed_winners"] = new JsonArray("expansion", "expansion", "expansion"),
            ["minimum_retained_capacity_margin_fraction"] = 0.5,
            ["predicted_maximum_original"] = predicted,
            ["observed_maximum_original"] = observed,
        };
        Require(AcceptableStep(Full(80, 90), 100) && !AcceptableStep(Full(80, 91), 100) && !AcceptableStep(Full(101, 90), 100), "Measured decrease fixture");
        foreach ((string key, JsonNode value) in new (string, JsonNode)[]
        {
            ("guards", new JsonObject { ["available"] = false }), ("thermal_constraints_conforming", false), ("minimum_retained_capacity_margin_fraction", 0.49),
            ("observed_winners", new JsonArray("expansion", RecordAudit.Capacities[0] == "expansion" ? "stop" : RecordAudit.Capacities[0], "expansion")),
        })
        {
            JsonObject altered = Full(80, 80);
            altered[key] = value;
            Require(!AcceptableStep(altered, 100), "Physical limit fixture: " + key);
        }

        return "PASS-SURPLUS-SEARCH-38-FIXTURES";
    }

    public string Summary(JsonElement analysis)
    {
        StringBuilder text = new();
        text.AppendLine($"reference {analysis.Number("reference_maximum_original"):F0} surplus {analysis.Number("reference_surplus_w") / 1e3:F1}kW; start {analysis.GetProperty("start_point")}; " + string.Join(", ", analysis.Items("starts").Select(s => $"{s.Text("id")}={s.GetProperty("maximum_original")} conforming={s.Flag("conforming")}")));
        foreach (JsonElement i in analysis.Items("iterations"))
        {
            JsonElement[] candidates = i.Items("candidates");
            text.AppendLine(
                $"{i.GetProperty("iteration")}{(i.Flag("closing") ? " closing" : "")}: {i.Number("center_maximum_original"):F0} -> {i.Number("accepted_maximum_original"):G9} via {i.GetProperty("accepted")} "
                + $"surplus={i.Number("accepted_surplus_w") / 1e3:F1}kW hotwell={i.GetProperty("accepted_node_pressures_pa").Number("hotwell") / 1e3:F1}kPa acceptable={candidates.Count(c => c.Flag("acceptable_step"))} eligible={candidates.Count(c => c.Flag("eligible"))}/{candidates.Length} thermal-rejected={candidates.Count(c => c.TryGetProperty("thermal_constraints_conforming", out JsonElement t) && !t.GetBoolean())} path-rejected={candidates.Count(c => !c.Flag("resolver_paths_persistent"))} thermal={candidates.Where(c => c.Text("id") == i.GetProperty("accepted").GetString()).Select(c => c.Number("maximum_thermal_w")).FirstOrDefault():F1}W corrected={candidates.Count(c => c.Text("id").Contains("/t", StringComparison.Ordinal))} surplus-rejected={candidates.Count(c => !c.Flag("surplus_within_limit"))} rotor={candidates.Count(c => c.Flag("rotor_reference_changed"))} recovered={i.Items("recovered_directions").Length} unavailable=[{string.Join(' ', i.Items("unavailable_directions"))}]");
        }

        return text.Append($"{analysis.Text("stop")} start={analysis.Number("start_maximum_original"):F3} final={analysis.Number("final_maximum_original"):G9} strict={analysis.Flag("final_point_meets_every_threshold")} recipes={analysis.GetProperty("recipes")} steps={analysis.GetProperty("runtime_steps")} ledger={analysis.Number("maximum_global_energy_ledger_error_w"):G3} W\n")
            .Append(analysis.Text("status")).ToString();
    }

    private object[] BasisRequests(JsonElement center) =>
        Pairs(Samples(center, directions, BasisFactors).Prepend(("center", center.Numbers("Coordinates"), center.Numbers("OperatingPointFractions"))));

    /// <summary>Shifts the energy of the start node and finds the mass that keeps its pressure.</summary>
    private (string Id, double[] Coordinates, double[] Operating) MatchedStart(double shift)
    {
        double[] origin = reference.Numbers("Coordinates");
        int node = Array.FindIndex(map.Resolve(origin), n => n.id == Shifted);
        double target = map.Resolve(origin)[node].pressure_pa!.Value;
        double[] At(double mass) => origin.Select((v, i) => i == 2 * node ? v + mass : i == (2 * node) + 1 ? v + shift : v).ToArray();
        double low = -5e-4;
        double high = 5e-4;
        for (int i = 0; i < 70; i++)
        {
            double middle = 0.5 * (low + high);
            (low, high) = map.Resolve(At(middle))[node].pressure_pa is { } p && p >= target ? (low, middle) : (middle, high);
        }

        return ($"start/{shift.ToString("0E+0", System.Globalization.CultureInfo.InvariantCulture)}", At(high), reference.Numbers("OperatingPointFractions"));
    }

    private static IEnumerable<(string Id, double[] Coordinates, double[] Operating)> Samples(
        JsonElement center, IEnumerable<(string Label, double Unit, double[] Coordinates, double[] Operating)> selected, double[] factors) =>
        from d in selected
        from factor in factors
        from sign in (int[])[1, -1]
        let h = sign * factor * d.Unit
        select (SampleId(d.Label, sign, factor), Shift(center, "Coordinates", d.Coordinates, h), Shift(center, "OperatingPointFractions", d.Operating, h));

    private (BoxedDirection[] Columns, Dictionary<string, string> Stencils) Columns(
        JsonElement center, Dictionary<string, JsonElement> samples, IEnumerable<(string Label, double Unit, double[] Coordinates, double[] Operating)> selected, double[] factors)
    {
        string[] paths = map.Resolve(center.Numbers("Coordinates")).Select(n => n.resolver_path).ToArray();
        double[][] origin = Vectors(center);
        List<BoxedDirection> columns = [];
        Dictionary<string, string> stencils = [];
        foreach ((string label, double unit, double[] fluid, double[] controls) in selected)
        {
            double[][]? Secant(int sign, double factor)
            {
                JsonElement record = samples[SampleId(label, sign, factor)];
                double h = sign * factor * unit;
                if (!RecordAudit.HasResiduals(record) || !RecordAudit.Guards(WithRotorReference(record, center), center).Flag("available")
                    || !PathsPersistent(record) || !map.Resolve(record.Numbers("Coordinates")).Select(n => n.resolver_path).SequenceEqual(paths))
                {
                    return null;
                }

                return Vectors(record).Zip(origin, (a, b) => Subtract(a, b).Select(v => v / h).ToArray()).ToArray();
            }

            double[][]? Central(double factor) => Secant(1, factor) is { } plus && Secant(-1, factor) is { } minus
                ? plus.Zip(minus, (a, b) => a.Zip(b, (x, y) => 0.5 * (x + y)).ToArray()).ToArray()
                : null;
            stencils[label] = "unavailable";
            foreach ((string stencil, Func<double, double[][]?> read) in new (string, Func<double, double[][]?>)[]
            {
                ("central", Central), ("one-sided-plus", f => Secant(1, f)), ("one-sided-minus", f => Secant(-1, f)),
            })
            {
                if (read(factors[0]) is { } near && read(factors[1]) is { } far
                    && Deviation(far[0], near[0]) <= Tolerance && Deviation(far[1], near[1], 1e-12) <= Tolerance)
                {
                    stencils[label] = stencil;
                    columns.Add(new BoxedDirection(label, 0, unit, fluid, controls, near[0], near[1], near[2]));
                    break;
                }
            }
        }

        return ([.. columns], stencils);
    }

    private Candidate[] Candidates(JsonElement center, BoxedDirection[] columns)
    {
        if (columns.Length == 0)
        {
            return [];
        }

        List<Candidate> result = [];
        // Independent solves; each owns its resolver and the results keep the declared order.
        (int Rounds, SearchStep? Step)[] solved = (from p in Reweightings from d in Dampings select (Rounds: p, Damping: d)).ToArray()
            .AsParallel().AsOrdered()
            .Select(s => (s.Rounds, new SurplusSearchModel(audit, policy.GetProperty("operational_envelope"), center, columns, new BranchMap(historical, volumes), PressureLimits).Solve(s.Rounds, s.Damping)))
            .ToArray();
        foreach ((int rounds, SearchStep step) in solved.Where(s => s.Step is not null).Select(s => (s.Rounds, s.Step!)))
        {
            foreach (double f in Fractions)
            {
                double[] Scale(double[] values) => values.Select(v => f * v).ToArray();
                double[] coordinates = Shift(center, "Coordinates", step.coordinates, f);
                double[] operating = closure.Close(coordinates, Shift(center, "OperatingPointFractions", step.operating, f));
                BranchNode[] raw = map.Resolve(coordinates);
                if (Admissible(raw, center, coordinates, operating))
                {
                    result.Add(new Candidate(
                        $"w{rounds}/d{LocalModel.Label(step.damping)}/{ProposalJudge.Fraction(f)}", f, step.active_limits,
                        MaximumAbsolute(center.Numbers("Residuals").Zip(step.original_change, (a, b) => a + (f * b))),
                        Scale(step.original_change), Closed(Scale(step.weighted_change), audit.WeightedVector(center)), Scale(step.capacity_change), Scale(step.envelope_change),
                        coordinates, operating, raw.Select(n => n.pressure_pa!.Value).ToArray()));
                }
            }
        }

        return [.. result];
    }

    /// <summary>Null when the corrected raw state leaves the domain, the pressure limits or the resolver paths.</summary>
    private Candidate? Correct(ThermalCorrection correction, Candidate candidate, JsonElement record, JsonElement center, int round)
    {
        double[] observed = Subtract(audit.WeightedVector(record), audit.WeightedVector(center));
        CorrectionStep extra = correction.Solve(audit.WeightedVector(record)[75..].Select(v => v * 1e6).ToArray());
        double[] Add(double[] a, double[] b) => a.Zip(b, (x, y) => x + y).ToArray();
        double[] coordinates = Add(candidate.coordinates, extra.coordinates);
        double[] operating = closure.Close(coordinates, Add(candidate.operating, extra.operating));
        BranchNode[] raw = map.Resolve(coordinates);
        if (!Admissible(raw, center, coordinates, operating))
        {
            return null;
        }

        double[] original = Add(candidate.original_change, extra.original_change);
        return new Candidate(
            candidate.id.Split("/t")[0] + $"/t{round}", candidate.step_fraction, candidate.active_limits,
            MaximumAbsolute(Add(center.Numbers("Residuals"), original)), original,
            Closed(Add([.. candidate.weighted_change[..75], .. observed[75..]], extra.weighted_change), audit.WeightedVector(center)),
            Add(candidate.capacity_change, extra.capacity_change), Add(candidate.envelope_change, extra.envelope_change),
            coordinates, operating, raw.Select(n => n.pressure_pa!.Value).ToArray());
    }

    /// <summary>The first checkpoint is closed exactly, so only the drift between checkpoints is left to the prediction.</summary>
    private static double[] Closed(double[] change, double[] center)
    {
        double[] result = (double[])change.Clone();
        for (int i = 75; i < 81; i++)
        {
            int first = 75 + ((i - 75) % 2);
            result[i] = change[i] + center[i] - (change[first] + center[first]) - center[i];
        }

        return result;
    }

    private bool Admissible(BranchNode[] raw, JsonElement center, double[] coordinates, double[] operating) =>
        raw.Select(n => n.resolver_path).SequenceEqual(map.Resolve(center.Numbers("Coordinates")).Select(n => n.resolver_path))
        && PressureLimits.All(l => raw.Single(n => n.id == l.node).pressure_pa <= l.maximum_pa)
        && MaximumAbsolute(Subtract(coordinates, reference.Numbers("Coordinates"))) <= FluidRadius
        && MaximumAbsolute(Subtract(operating, reference.Numbers("OperatingPointFractions"))) <= OperatingRadius;

    private JsonObject Judge(Candidate candidate, JsonElement record, JsonElement center, bool closing)
    {
        JsonObject full = new ProposalJudge(audit, policy, center).Judge(candidate.ToElement(), WithRotorReference(record, center));
        bool exact = record.TryGetProperty("Raw", out _) && record.Items("Raw").Zip(candidate.raw_pressures_pa).All(p => p.First.Number("Pressure") == p.Second);
        double thermal = RecordAudit.HasResiduals(record) ? MaximumAbsolute(audit.WeightedVector(record)[75..]) * 1e6 : double.MaxValue;
        bool finalThermal = thermal <= FinalThermalLimitW;
        full["thermal_constraints_conforming"] = thermal <= StepThermalLimitW;
        double surplus = RecordAudit.HasResiduals(record) ? MaximumAbsolute(Surpluses(record)) : double.MaxValue;
        bool contained = surplus <= MaximumAbsolute(Surpluses(center)) + SurplusAllowanceW;
        bool pressures = PressuresWithinLimits(record);
        bool persistent = PathsPersistent(record);
        JsonObject result = new()
        {
            ["id"] = candidate.id,
            ["eligible"] = exact && pressures && persistent && contained && finalThermal && (bool)full["eligible_for_later_review"]!,
            ["acceptable_step"] = exact && pressures && persistent && contained && AcceptableStep(full, Maximum(center)) && (!RotorChanged(record, center) || (bool)full["prediction_conforming"]!),
            ["node_pressures_within_limits"] = pressures,
            ["resolver_paths_persistent"] = persistent,
            ["raw_pressures_exact"] = exact,
            ["rotor_reference_changed"] = RotorChanged(record, center),
            ["maximum_thermal_w"] = thermal,
            ["maximum_surplus_w"] = surplus,
            ["surplus_within_limit"] = contained,
            ["only_thermal_limit_failed"] = exact && pressures && persistent && contained && !RotorChanged(record, center) && OnlyThermalFailed(full, Maximum(center), closing ? finalThermal : thermal <= StepThermalLimitW),
        };

        // The complete judgement is recomputed by the review; the evidence keeps only its scalar findings.
        foreach (string key in (string[])
        [
            "guards", "prediction_conforming", "observed_maximum_original", "predicted_maximum_original", "relative_prediction_error_original_75",
            "relative_prediction_error_weighted_81", "relative_capacity_prediction_error", "envelope_prediction_error_in_range_units",
            "minimum_retained_capacity_margin_fraction", "observed_winners", "thermal_constraints_conforming", "reduces_original_maximum", "capacity_failure",
        ])
        {
            if (full[key] is { } value)
            {
                result[key] = value.DeepClone();
            }
        }

        return result;
    }

    /// <summary>Every physical limit of the judge plus the measured share of the predicted decrease; no prediction-error threshold.</summary>
    private bool AcceptableStep(JsonObject judged, double before)
    {
        if (judged["observed_winners"] is not JsonArray winners || !(bool)judged["guards"]!["available"]! || !(bool)judged["thermal_constraints_conforming"]!)
        {
            return false;
        }

        double predicted = before - (double)judged["predicted_maximum_original"]!;
        double observed = before - (double)judged["observed_maximum_original"]!;
        return winners.All(w => (string)w! == RecordAudit.Capacities[RecordAudit.Expansion])
            && (double)judged["minimum_retained_capacity_margin_fraction"]! >= policy.Number("measured_minimum_margin_fraction")
            && predicted > 0 && observed > 0 && observed >= RequiredDecrease * predicted;
    }

    private bool OnlyThermalFailed(JsonObject judged, double before, bool withinLimit)
    {
        if (withinLimit)
        {
            return false;
        }

        JsonObject conforming = (JsonObject)judged.DeepClone();
        conforming["thermal_constraints_conforming"] = true;
        return AcceptableStep(conforming, before);
    }

    private static Dictionary<string, double> Pressures(JsonElement record) => record.Items("Raw").ToDictionary(n => n.Text("Id"), n => n.Number("Pressure"));

    private static bool PressuresWithinLimits(JsonElement record) =>
        RecordAudit.HasResiduals(record) && record.Items("Observations").Select(o => o.Items("Nodes")).Prepend(record.Items("Raw"))
            .All(nodes => PressureLimits.All(l => nodes.Single(n => n.Text("Id") == l.node).Number("Pressure") <= l.maximum_pa));

    /// <summary>Every node keeps the resolver path of its raw state at the three checkpoints.</summary>
    private bool PathsPersistent(JsonElement record)
    {
        if (!RecordAudit.HasResiduals(record))
        {
            return false;
        }

        string[] Paths(JsonElement[] nodes) => nodes.OrderBy(n => n.Text("Id"), StringComparer.Ordinal).Select(Path).ToArray();
        string[] raw = Paths(record.Items("Raw"));
        return record.Items("Observations").All(o => Paths(o.Items("Nodes")).SequenceEqual(raw));
    }

    private string Path(JsonElement node)
    {
        double mass = node.Number("Mass");
        return probe.Resolve(volumes.Number(node.Text("Id")) / mass, node.Number("Energy") / mass).Item2;
    }

    /// <summary>Net energy stored by the twelve nodes at each checkpoint, in watts.</summary>
    private double[] Surpluses(JsonElement record)
    {
        double[] values = audit.WeightedVector(record);
        return Enumerable.Range(0, 3).Select(k => ExactSum(energyRows.Select(i => values[i + (25 * k)])) * 1e6).ToArray();
    }

    private double Surplus(JsonElement record) => Surpluses(record)[0];

    private bool ConformingStart(JsonElement record)
    {
        if (!PathsPersistent(record) || !PressuresWithinLimits(record) || !RecordAudit.Guards(WithRotorReference(record, reference), reference).Flag("available"))
        {
            return false;
        }

        double[] capacities = RecordAudit.ReconstructCapacities(record);
        double[] envelope = RecordAudit.EnvelopeVector(record);
        return MaximumAbsolute(audit.WeightedVector(record)[75..]) * 1e6 <= StepThermalLimitW
            && Enumerable.Range(0, 15).All(i => i % 5 == RecordAudit.Expansion || capacities[i] > capacities[(i / 5 * 5) + RecordAudit.Expansion])
            && Enumerable.Range(0, 12).All(i =>
            {
                double[] range = policy.GetProperty("operational_envelope").Numbers(RecordAudit.EnvelopeKeys[i % 4]);
                return envelope[i] >= range[0] && envelope[i] <= range[1];
            });
    }

    private double[][] Vectors(JsonElement record) => [audit.WeightedVector(record), RecordAudit.ReconstructCapacities(record), RecordAudit.EnvelopeVector(record)];

    private static bool RotorChanged(JsonElement record, JsonElement center) =>
        RecordAudit.HasResiduals(record) && !RotorReference(record).SequenceEqual(RotorReference(center));

    private static bool[] RotorReference(JsonElement record) =>
        record.Items("Observations").Select(o => o.GetProperty("Extra").GetProperty("Mechanical").Flag("TorqueReferenceAboveRated")).ToArray();

    /// <summary>Copy used by the regime guard only; ledgers and residuals always read the original record.</summary>
    private static JsonElement WithRotorReference(JsonElement record, JsonElement center)
    {
        if (!RotorChanged(record, center))
        {
            return record;
        }

        JsonNode copy = JsonSerializer.SerializeToNode(record)!;
        bool[] reference = RotorReference(center);
        for (int i = 0; i < reference.Length; i++)
        {
            copy["Observations"]![i]!["Extra"]!["Mechanical"]!["TorqueReferenceAboveRated"] = reference[i];
        }

        return copy.ToElement();
    }

    private static void Same(JsonElement actual, JsonElement expected)
    {
        string? drift = JsonExtensions.Difference(actual, expected, "center", "Id");
        Require(drift is null, "Center full-record drift: " + drift);
    }

    private static object[] Pairs(IEnumerable<(string Id, double[] Coordinates, double[] Operating)> points) =>
        points.SelectMany(p => Enumerable.Range(1, 2).Select(repeat => (object)new
        {
            Id = $"{p.Id}/repeat/{repeat}",
            p.Coordinates,
            OperatingPointFractions = p.Operating,
        })).ToArray();

    private static double[] Shift(JsonElement center, string field, double[] change, double f) =>
        center.Numbers(field).Zip(change, (a, v) => a + (f * v)).ToArray();

    private static double Maximum(JsonElement record) => MaximumAbsolute(record.Numbers("Residuals"));

    private static string SampleId(string label, int sign, double factor) => $"{label}/{(sign > 0 ? "plus" : "minus")}/x{LocalModel.Label(factor)}";

    private sealed record Candidate(
        string id, double step_fraction, string[] active_limits, double predicted_maximum_original, double[] original_change, double[] weighted_change,
        double[] capacity_change, double[] envelope_change, double[] coordinates, double[] operating, double[] raw_pressures_pa);
}
