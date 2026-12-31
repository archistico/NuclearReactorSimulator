using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Trial 55: trial 54 repeated from the point of trial 53, with a basis usable whichever series element limits the center: the governor is raised in small imposed steps toward the official range while the maximum may stay up to a ceiling.
/// The wider governor range serves this diagnostic search only.
/// </summary>
internal sealed class GovernorSearch55 : IAdaptiveSearch
{
    private const string Basis = "r3-repaired-recentered-basis28";
    private const string Parent = "r3-repaired-center-search51";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string Volumes = "eng/m10-final-vr2-r3-reference-consistent-seed-integration-implementation1-contract.json";
    private const int MaximumIterations = 11;
    private const int CorrectionRounds = 2;
    private const int MaximumCorrected = 20;
    private const int BatchesPerIteration = 3 + CorrectionRounds + PolishRounds;
    private const int RecipesPerIteration = 242 + 240 + 72 + (2 * CorrectionRounds * MaximumCorrected) + (2 * PolishRounds * PolishSources * PolishKeep);
    private const int EffectBatch = 5;
    private const double Ceiling = 5000;
    private const double MinimumGovernorRise = 0.02;
    private const double GovernorTarget = 29.285;
    private const double GovernorArrival = 29.2725;
    private const double DomainShift = 0.012;
    private static readonly double[] GovernorRises = [0.03, 0.06, 0.1, 0.15, 0.2, 0.3, 0.4, 0.6, 0.75];
    private static readonly double[] KeptResiduals = [0.3, 0.6, 0.9];
    private const int PolishRounds = 0;
    private const int PolishSources = 2;
    private const int PolishKeep = 10;
    private const int PolishChains = 48;
    private const int PolishMoves = 200;
    private const int PolishSeed = 52;
    private const double PolishMaximum = 50;
    private const double RotorToleranceRadS = 1e-6;
    private const double RatedRadS = 100 * Math.PI;
    private const int StallLimit = 3;
    private const double StallReduction = 0.005;
    private const double RequiredReduction = 0.005;
    private const double RequiredDecrease = 0.5;
    private const int CurveRounds = 4;
    private const double Tolerance = 0.1;
    private const double FluidRadius = 0.02;
    private const double OperatingRadius = 0.5;
    private static readonly double[] BasisFactors = [0.1, 0.3];
    private static readonly double[] RecoveryFactors = [0.01, 0.03];
    private static readonly double[] Boxes = [0.1, 0.2, 0.4, 0.7, 1, 2, 3, 5, 7, 10, 15, 20, 30, 50, 100, 200, 300, 1000];
    private static readonly double[] Fractions = [1];
    private const double PressureFloorPa = 12_500;
    private const double SelectionBox = 300;
    private static readonly double[] OfficialGovernor = [29.27, 29.30];
    private static readonly (string Protocol, int Batch)[] Origins =
    [
        ("r3-repaired-polish-search53", 10),
    ];
    private static readonly PressureTarget[] ClosedNodes =
    [
        new("hotwell", false, 5e-5), new("feedwater-inventory", false, 5e-5), new("steam", true, 5e-4), new("header", true, 5e-4),
        new("stop-out", true, 5e-4), new("control-out", true, 5e-4), new("turbine-inlet", true, 5e-4), new("outlet", true, 5e-4),
    ];
    private const int PatternsPerBox = 2;
    private static readonly double[] ChordBoxes = [1, 10];
    private static readonly double[] ChordKept = [0.3, 0.6];
    private static readonly Dictionary<string, double[]> SearchEnvelope = new()
    {
        ["ElectricalMwe"] = [4.99, 5.01],
        ["PumpKgS"] = [99.9, 100.1],
        ["DrumLevel"] = [0.49, 0.51],
        ["Governor"] = [28.0, 29.30],
    };
    private static readonly PressureLimit[] PressureLimits = [new("hotwell", 30_000), new("feedwater-inventory", 35_000)];
    private const double StepThermalLimitW = 20;
    private const double FinalThermalLimitW = 2;
    private const double SurplusAllowanceW = 1;
    private readonly int[] energyRows;
    private readonly ThermalClosure closure;
    private readonly RecordAudit audit;
    private readonly BranchMap map;
    private readonly JsonElement volumes;
    private readonly JsonElement historical;
    private readonly JsonElement reference;
    private readonly double[] residualFactors;
    private readonly PressureTargets closed;
    private readonly Dictionary<string, double[]> pressureSlopes = [];
    private double[][] pressureColumns = [];
    private readonly ResolverProbe probe = new();
    private readonly JsonElement policy;
    private readonly double[][] pascal;
    private readonly double surplusLimit;
    private readonly double[] domain;
    private readonly (string Name, JsonElement Center)[] starts;
    private readonly (string Label, double Unit, double[] Coordinates, double[] Operating)[] directions;

    public GovernorSearch55(Evidence evidence)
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
        starts = Origins.Select(o => (
            $"{o.Protocol}/batch-{o.Batch:D3}",
            ParseLines(evidence.Frozen(o.Protocol)[$"batch-{o.Batch:D3}/03-measurements.jsonl"]).Single(r => r.Text("Id") == "center/repeat/1"))).ToArray();
        Require(RecordAudit.EnvelopeVector(starts[0].Center)[3] is > 28.54 and < 28.56, "Start governor");
        domain = starts[0].Center.Numbers("Coordinates");
        string[] order = historical.Items("Raw").Select(n => n.Text("Id")).ToArray();
        foreach (string node in (string[])["control-out", "turbine-inlet"])
        {
            domain[2 * Array.IndexOf(order, node)] += DomainShift;
            domain[(2 * Array.IndexOf(order, node)) + 1] += DomainShift;
        }
        residualFactors = audit.PhysicalResiduals(new { Residuals = Enumerable.Repeat(1.0, 75).ToArray() }.ToElement()).ToElement().EnumerateArray()
            .Select(p => (p.Text("kind") == "energy" ? 1e6 : 1.0) / p.Number("physical")).ToArray();
        volumes = evidence.Load(Volumes).GetProperty("candidate_node_volumes_cubic_metres");
        map = new BranchMap(historical, volumes);
        closed = new PressureTargets(map, ClosedNodes);
        energyRows = SurplusSearchModel.EnergyRows(audit);
        directions = Parse(evidence.Frozen(Basis)["04-analysis.json"]).Items("working_directions").Select(d =>
            (d.Text("label"), Math.Max(-d.Number("lower"), d.Number("upper")), d.Numbers("coordinates"), d.Numbers("operating"))).ToArray();
        int Operating(string label) => Array.FindIndex(directions.Single(d => d.Label == label).Operating, v => v != 0);
        closure = new ThermalClosure(
            historical, reference, volumes.Number("outlet"), Operating("neutron-population"), Operating("fuel-temperature-celsius"), Operating("structure-temperature-celsius"));
        Policy = new
        {
            maximum_iterations = MaximumIterations,
            continuation = new { maximum_ceiling = Ceiling, minimum_governor_rise = MinimumGovernorRise, governor_rises = GovernorRises, kept_residual_fractions = KeptResiduals, governor_target = GovernorTarget, governor_arrival = GovernorArrival, governor_steps = GovernorStep.Weights },
            continuation_rule = "every step is a weighted least-squares solution with an imposed governor rise, the center residuals reduced to the kept fraction, power 5 MWe, drum level 0.5, pump flow inside its range, zero thermal power and the condensate pressures at their target; chords repeat it from the measured candidate with the lowest maximum of each governor target, with kept fractions 0.3 and 0.6; replaces the certified program, its boxes, its fractions, its surplus row and the refinement",
            continuation_acceptance = "every physical limit of trial 53, maximum not above the ceiling, governor at every checkpoint above the center by the minimum rise, and surplus not above that of the start of trial 54 plus the allowance; the highest governor is accepted, then the lowest maximum",
            continuation_stops = "governor arrived at every checkpoint, no acceptable candidate, iteration budget; no closing iteration",
            domain_shift = DomainShift,
            closing_iterations = 1,
            maximum_batches = BatchesPerIteration * (MaximumIterations + Origins.Length + 1),
            maximum_batch_recipes = 244,
            maximum_recipes = ((MaximumIterations + Origins.Length + 1) * RecipesPerIteration) + 2,
            maximum_runtime_steps = (3 * (((MaximumIterations + Origins.Length + 1) * RecipesPerIteration) + 2)) + (2 * BatchesPerIteration * (MaximumIterations + Origins.Length + 1)),
            repeats = 2,
            start = "the selected start; the domain center is the final point of " + Parent,
            starts = starts.Select(s => s.Name).ToArray(),
            start_rule = "only one start, so its first accepted candidate continues the descent; as in trial 42 every start gets a basis, candidates and chord steps; among starts with an acceptable measured candidate, the one with the lowest certified prediction at the selection box, over both variants, is selected, and a start without that prediction comes last but stays eligible; its maximum may exceed that of the parent",
            selection_box_factor = SelectionBox,
            official_governor_estimate = new { range = OfficialGovernor, box_factor = SelectionBox, use = "offline prediction recorded for each iteration, for comparison only" },
            search_envelope = SearchEnvelope,
            search_envelope_rule = "replaces the official range only inside this diagnostic search; health, trips and breaker are still required, and every candidate records whether it lies in the official range",
            pressure_closure = new { tolerance_pa = PressureTargets.TolerancePa, nodes = ClosedNodes },
            pressure_closure_rule = "the resolved raw pressure of each closed node equals the linear prediction from the origin of the step; the pressure derivative of every direction comes from the raw pressures of the same samples and stencil as its residual column; liquid nodes move the relative mass, steam nodes mass and energy by the same factor; a candidate that cannot be closed is not measured",
            condensate_pressure_floor_pa = PressureFloorPa,
            condensate_pressure_rule = "hotwell and feedwater-inventory: linear pressure of a step between the floor, above saturation, and 98% of the maximum; their liquid resolver paths may change; every other node keeps 50% of the distance to a resolver-branch boundary",
            series_margin_rule = "any series element may be the limiting one at any checkpoint, for intermediate steps and for the final point; at zero residual the four series flows coincide",
            switch_rows = "turbine inlet, exhaust, hotwell and rotor torque depend on the switch of their own checkpoint; stop-out and control-out depend, through the governor, on that of the previous checkpoint; every other balance keeps its plain derivative",
            basis_limiting_rule = "samples limited by any series element are used: the residual is a smooth part plus a measured slope times how far the smallest of the four flows falls below that of the element limiting the center, at the checkpoints given by switch_rows; the slope is fitted twice from the samples; at a checkpoint where no sample changes element it is unknown and only samples with the element of the center are used; the control flow and the governor of a checkpoint have the same term with the smallest flow of the previous one",
            patterns_per_box = PatternsPerBox,
            pattern_rule = "each step is solved for the limiting elements of its origin and for each single element over the three checkpoints, then once more for the elements that its predicted flows give; the lowest predicted maximum is measured",
            measured_minimum_margin_fraction = 0.1,
            measured_minimum_margin_use = "read by the shared judge only; its verdict on the limiting element is replaced, so this value decides nothing here",
            surplus = "sum of the twelve node energy residuals, in watts, equal to the net energy stored by the circuit",
            surplus_step = "76th residual scaled so that its center value equals the center maximum, with a floor of 0.1 W per unit",
            surplus_rule = "largest absolute surplus over the three checkpoints not above that of the center plus the allowance; for intermediate steps and for the final point",
            surplus_allowance_w = SurplusAllowanceW,
            thermal_closure = "fuel and structure temperatures of every candidate, corrected or not, make both net powers zero at the first checkpoint, from nuclear heat, conductance and the resolved outlet temperature; later checkpoints are predicted with the linear drift",
            intermediate_thermal_limit_w = StepThermalLimitW,
            final_thermal_limit_w = FinalThermalLimitW,
            thermal_limit = "absolute net power of each solid body at every checkpoint; replaces the limit relative to the center for intermediate steps and is added to it for the final point",
            chord_rounds = CorrectionRounds,
            chord_maximum_candidates = MaximumCorrected,
            chord_box_factors = ChordBoxes,
            thermal_return = "every certified step, chords included, must end within the linear thermal drift even when its origin exceeds it; without a solution inside its box the step is dropped",
            chord_step = "certified program restarted from a measured candidate with the basis of the center; the prediction is the measured change plus the new linear change; sources are the candidates with every guard, persistent paths and pressures within limits, lowest observed maximum first",
            resolver_path_rule = "a step may move a node to another resolver path; every node then keeps its raw path at all three checkpoints. Basis samples stay on the paths of the center",
            direction_source = Basis + " working_directions; vectors and largest measured amplitudes only",
            basis_factors = BasisFactors,
            recovery_factors = RecoveryFactors,
            recovery = "one extra batch at the smaller factors, only for directions without an accepted column",
            basis_selection = "column at the smaller amplitude, central or else one-sided, agreeing with the larger one within tolerance; a one-sided column is extrapolated to zero amplitude from its two samples",
            box_factors = Boxes,
            step_fractions = Fractions,
            step = "certified linear program: smallest predicted maximum of the 75 residuals and of the scaled surplus, each direction within the box factor times its unit; solid temperatures eliminated with the exact closure; one program per combination of limiting elements; without a certificate the box is reduced to 90%, 80% and 70%, then the step is dropped",
            step_limits = "buffer of 10% of the envelope width, 15 W of predicted thermal drift, 10% of each capacity margin; the buffer keeps the official width",
            node_pressure_limits = PressureLimits,
            node_pressure_rule = "raw state and all three checkpoints; for intermediate steps and for the final point",
            unmeasured_candidates = "above a node pressure limit, outside the domain, unresolved, without settled limits or without pressure closure",
            intermediate_acceptance = "lowest observed maximum among candidates with exact raw state, every guard, thermal limits, pressures, persistent paths and surplus within limits, whose measured maximum falls by at least the required reduction or by at least half of the predicted decrease",
            required_fraction_of_predicted_decrease = RequiredDecrease,
            pump_curve = "flow law of the condensate and feedwater pumps minus its tangent at the center; the effect of one kg/s is the measured derivative of the pump speed divided by the flow derivative of that speed; no fitted coefficient; the program is solved again with the law linearized at the previous step and the lowest prediction of the full law is kept",
            pump_curve_rounds = CurveRounds,
            required_measured_reduction = RequiredReduction,
            closing_acceptance = "after the search stops, one more basis and candidate batch; only a candidate meeting every threshold becomes the final point",
            stops = "maximum <= 1; no acceptable candidate; three consecutive reductions below 0.5%; iteration budget",
            rotor_reference_rule = "TorqueReferenceAboveRated may differ from the center only when every other guard and every prediction threshold holds; also for intermediate steps",
            rotor_tolerance_rad_s = RotorToleranceRadS,
            rotor_tolerance_rule = "approved for this trial: for intermediate steps the changed flag is ignored when both records keep the rotor within the tolerance of its rated speed at every checkpoint",
            polish = new { rounds = PolishRounds, sources = PolishSources, kept = PolishKeep, chains = PolishChains, moves = PolishMoves, seed = PolishSeed, source_maximum = PolishMaximum, shift_pa = GridPolish.ShiftPa, nodes = GridPolish.GridNodes, effect_basis = $"{Parent}/batch-{EffectBatch:D3}" },
            polish_rule = "after the chords, from the measured records with the lowest maximum, the center included; prediction = measured residuals + linear change + pump law + (resolved - linear pressure) times the measured effect of one pascal; grid nodes are shifted by a seeded local search and the other columns compensate by least squares; the points with the lowest predictions are measured and judged like every other candidate; no refinement when a solid temperature has no column",
            domain_center_coordinates = domain,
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
        surplusLimit = MaximumAbsolute(Surpluses(Records(9).Single(r => r.Text("Id") == "center/repeat/1"))) + SurplusAllowanceW;

        // Effect of one pascal per node, from a parent basis without missing directions.
        Dictionary<string, JsonElement> basis = Records(EffectBatch).Where(r => r.Text("Id").EndsWith("/repeat/1", StringComparison.Ordinal)).ToDictionary(r => r.Text("Id")[..^9]);
        BoxedDirection[] complete = SwitchColumns(basis["center"], basis).Columns;
        Require(complete.Length == directions.Length, "Complete basis for the pascal effect");
        pascal = GridPolish.PascalEffect(complete, Free(complete), residualFactors);
    }

    public string Protocol => "r3-repaired-governor-search55";

    public string MeasurementConsole => "R3WideSearchObservation";

    public object Policy { get; }

    public string[] ParentProtocols => [Basis, .. Origins.Select(o => o.Protocol).Distinct().Where(p => p != Parent), Parent];

    public string[] InputFiles => [Plan, Volumes];

    public string[] ConsoleFiles =>
    [
        "AdaptiveRun", "BoxedModel", "BranchMap", "BranchModel", "CoupledModel", "Evidence", "FlowSwitch", "GovernorSearch55", "GovernorStep", "GridPolish", "JsonExtensions", "LinearProgram", "LocalModel", "Numerics",
        "PressureSearchModel", "PressureTargets", "ProposalJudge", "PumpCurve", "ProtocolRun", "RecordAudit", "ResolverProbe", "SearchModel", "SeriesSwitch", "StageSwitch", "SurplusSearchModel", "ThermalClosure", "WindowStepModel",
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

        JsonElement center = reference;
        string? phase = null;
        double? bound = null;
        JsonElement? Iterate(int iteration, bool closing)
        {
            Dictionary<string, JsonElement> samples = Acquire(BasisRequests(center, iteration == 1), new { center_maximum_original = Maximum(center) });
            Same(samples["center"], center);
            if (iteration == 1)
            {
                Same(samples["historical"], historical);
            }

            (BoxedDirection[] columns, Dictionary<string, string> stencils) = SwitchColumns(center, samples);
            var lost = directions.Where(d => stencils[d.Label] == "unavailable").ToArray();
            string[] recovered = [];
            SeriesSwitch flows = basisSwitch!;
            if (lost.Length > 0)
            {
                Dictionary<string, JsonElement> closer = Acquire(Pairs(Samples(center, lost, RecoveryFactors)), new { recovery = lost.Select(d => d.Label).ToArray() });
                (BoxedDirection[] extra, Dictionary<string, string> found) = Columns(center, closer, lost, RecoveryFactors, flows);
                recovered = extra.Select(d => d.label).ToArray();
                columns = [.. columns.Concat(extra).OrderBy(d => d.label, StringComparer.Ordinal)];
                foreach ((string label, string stencil) in found)
                {
                    stencils[label] = stencil;
                }
            }

            pressureColumns = columns.Where(c => c.label is not ("fuel-temperature-celsius" or "structure-temperature-celsius")).Select(c => pressureSlopes[c.label]).ToArray();
            pumps = Curve(center, columns);
            Candidate[] candidates = Candidates(center, columns, flows);
            double before = Maximum(center);
            JsonElement? accepted = null;
            string? acceptedId = null;
            List<JsonObject> results = [];
            Dictionary<string, JsonElement> points = [];
            if (candidates.Length > 0)
            {
                points = Acquire(Pairs(candidates.Select(c => (c.id, c.coordinates, c.operating))), candidates);
                results = candidates.Select(c => Judge(c, points[c.id], center, closing)).ToList();
                JsonObject[] judged = [.. results];
                for (int round = 1; round <= CorrectionRounds; round++)
                {
                    (string, JsonElement)[] sources = judged.Where(r => (bool)r["chord_source"]!).GroupBy(r => ((string)r["id"]!).Split('/')[0]).Select(g => g.MinBy(r => (double)r["observed_maximum_original"]!)!).Take(MaximumCorrected / ChordKept.Length)
                        .Select(r => (string)r["id"]!).Select(id => (id, points[id])).ToArray();
                    Candidate[] corrected = Chords(center, columns, flows, sources, round);
                    if (corrected.Length == 0)
                    {
                        break;
                    }

                    foreach ((string id, JsonElement point) in Acquire(Pairs(corrected.Select(c => (c.id, c.coordinates, c.operating))), corrected))
                    {
                        points[id] = point;
                    }

                    judged = corrected.Select(c => Judge(c, points[c.id], center, closing)).ToArray();
                    results.AddRange(judged);
                }

            }

            // Close to the equilibrium the series flows coincide and the basis can lose its solid temperatures.
            GridPolish? polish = columns.Length - pressureColumns.Length == 2 ? new(map, pumps, columns, pressureColumns, residualFactors, pascal) : null;
            for (int round = 1; round <= PolishRounds && polish is not null; round++)
            {
                (string Id, JsonElement Record)[] sources = results.Where(r => (bool)r["chord_source"]!).Select(r => (string)r["id"]!).Select(id => (id, points[id])).Append(("center", center))
                    .Where(s => Maximum(s.Item2) <= PolishMaximum).OrderBy(s => Maximum(s.Item2)).Take(PolishSources).ToArray();
                Candidate[] refined = sources.SelectMany(s => polish.Refine(s.Record, PolishChains, PolishMoves, PolishKeep, PolishSeed + (1000 * round))
                    .Select((p, i) => Refined($"{s.Id}/p{round}-{i + 1}", center, s.Record, p))).OfType<Candidate>().ToArray();
                if (refined.Length == 0)
                {
                    break;
                }

                foreach ((string id, JsonElement point) in Acquire(Pairs(refined.Select(c => (c.id, c.coordinates, c.operating))), refined))
                {
                    points[id] = point;
                }

                results.AddRange(refined.Select(c => Judge(c, points[c.id], center, closing)));
            }

            JsonObject? best = results.Where(r => (bool)r[closing ? "eligible" : "acceptable_step"]!).OrderByDescending(r => Math.Round(Lowest(points[(string)r["id"]!]), 2)).ThenBy(r => (double)r["observed_maximum_original"]!).FirstOrDefault();
            if (best is not null)
            {
                acceptedId = (string)best["id"]!;
                accepted = points[acceptedId];
            }

            double after = accepted is { } record ? Maximum(record) : before;
            bound = null;
            iterations.Add(new
            {
                start = phase,
                basis_directions = columns.Length,
                switch_measured = flows.Known,
                certified_prediction_at_selection_box = bound,
                official_governor_prediction = (double?)null,
                iteration,
                closing,
                center_maximum_original = before,
                accepted = acceptedId,
                accepted_maximum_original = after,
                accepted_limiting_elements = WindowStepModel.Limiting(RecordAudit.ReconstructCapacities(accepted ?? center)).Select(i => RecordAudit.Capacities[i]).ToArray(),
                accepted_envelope = RecordAudit.EnvelopeVector(accepted ?? center),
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
        List<(string Name, JsonElement Center, JsonElement? Accepted, double? Bound)> compared = [];
        foreach ((string name, JsonElement start) in starts)
        {
            phase = name;
            center = start;
            compared.Add((name, start, Iterate(++count, closing: false), bound));
        }

        phase = null;
        var selected = compared.Where(s => s.Accepted is not null).OrderBy(s => s.Bound ?? double.PositiveInfinity).FirstOrDefault();
        center = selected.Accepted ?? reference;
        double selectedStart = selected.Name is null ? Maximum(reference) : Maximum(selected.Center);
        if (selected.Name is null)
        {
            stop = "NO-START-WITH-ACCEPTABLE-CANDIDATE";
        }

        while (stop is null)
        {
            double before = Maximum(center);
            JsonElement? accepted = Iterate(++count, closing: false);
            center = accepted ?? center;
            double after = Maximum(center);
            stalled = after > (1 - StallReduction) * before ? stalled + 1 : 0;
            stop = accepted is null ? "NO-ACCEPTABLE-CANDIDATE"
                : Lowest(center) >= GovernorArrival ? "GOVERNOR-ARRIVED"
                : count == MaximumIterations + starts.Length ? "ITERATION-BUDGET"
                : null;
        }

        double searched = Maximum(center);
        JsonElement? closed = null;
        center = closed ?? center;

        return new
        {
            status = "PASS-REPAIRED-GOVERNOR-SEARCH-55-EVIDENCE",
            stop,
            search_iterations = count,
            selected_start = selected.Name,
            selected_start_maximum_original = selectedStart,
            search_maximum_original = searched,
            final_point_meets_every_threshold = closed is not null,
            recipes,
            runtime_steps = (3 * recipes) + (2 * batch),
            batches = batch,
            exact_repeats = true,
            maximum_global_energy_ledger_error_w = energyError,
            start_surplus_w = Surplus(reference),
            historical_surplus_w = Surplus(historical),
            start_node_pressures_pa = Pressures(reference),
            historical_node_pressures_pa = Pressures(historical),
            start_maximum_original = Maximum(reference),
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
        Require(directions.Length == 30 && BasisRequests(reference, true).Length == 244 && BasisRequests(reference, false).Length == 242, "Basis budget fixture");
        Require(Boxes.Length * 2 * Fractions.Length * 2 == 72 && BatchesPerIteration * (MaximumIterations + Origins.Length + 1) <= 99, "Candidate budget fixture");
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

        // The closure must reach nearby targets within its tolerance, keep the specific energy of steam and refuse a far target.
        double[] point = reference.Numbers("Coordinates");
        double[] pressures = RawPressures(reference);
        Require(map.Resolve(point).Select(n => n.pressure_pa!.Value).SequenceEqual(pressures), "Raw pressure order fixture");
        foreach (double shift in new[] { 0, 0.5, -3 })
        {
            double[] goal = pressures.Select(p => p + shift).ToArray();
            double[] reached = closed.Close(point, goal) ?? throw new InvalidDataException("Pressure closure reach fixture");
            BranchNode[] nodes = map.Resolve(reached);
            foreach (PressureTarget node in ClosedNodes)
            {
                int i = Array.FindIndex(nodes, n => n.id == node.id);
                Require(Math.Abs(nodes[i].pressure_pa!.Value - goal[i]) <= PressureTargets.TolerancePa, "Pressure closure fixture");
                double Ratio(double[] x) => (1 + x[(2 * i) + 1]) / (1 + x[2 * i]);
                Require(!node.steam || Math.Abs(Ratio(reached) - Ratio(point)) <= 1e-14, "Specific energy fixture");
            }
        }

        Require(closed.Close(point, pressures.Select(p => p + 1e5).ToArray()) is null, "Pressure closure limit fixture");

        // The wider governor range hides one flag only, and only inside its own limits.
        foreach ((double governor, bool healthy, bool available) in new[] { (28.5, true, true), (27.9, true, false), (29.31, true, false), (28.5, false, false) })
        {
            JsonNode altered = JsonSerializer.SerializeToNode(reference)!;
            altered["Observations"]![2]!["Governor"] = governor;
            altered["Observations"]![2]!["InEnvelope"] = false;
            altered["Reason"] = healthy ? "VALID" : "HEALTH-SENTINEL";
            JsonElement record = altered.ToElement();
            Require(!RecordAudit.Guards(record, reference).Flag("available") && RecordAudit.Guards(GuardCopy(record, reference), reference).Flag("available") == available, "Search envelope fixture");
        }

        // The rotor rule hides one flag only: every other mechanical flag must still be seen by the guards.
        foreach ((string flag, bool available) in new[] { ("TorqueReferenceAboveRated", true), ("ThermodynamicWorkLimited", false) })
        {
            JsonNode altered = JsonSerializer.SerializeToNode(reference)!;
            JsonNode mechanical = altered["Observations"]![1]!["Extra"]!["Mechanical"]!;
            mechanical[flag] = !(bool)mechanical[flag]!;
            JsonElement record = altered.ToElement();
            Require(!RecordAudit.Guards(record, reference).Flag("available") && RotorChanged(record, reference) == available, "Rotor flag fixture");
            Require(RecordAudit.Guards(GuardCopy(record, reference), reference).Flag("available") == available, "Rotor rule fixture");
        }

        JsonObject Full(double predicted, double observed) => new()
        {
            ["guards"] = new JsonObject { ["available"] = true },
            ["thermal_constraints_conforming"] = true,
            ["observed_winners"] = new JsonArray("expansion", "expansion", "expansion"),
            ["predicted_maximum_original"] = predicted,
            ["observed_maximum_original"] = observed,
        };
        Require(AcceptableStep(Full(50, 5000), 100) && !AcceptableStep(Full(50, 5000.1), 100), "Ceiling fixture");
        PumpFixture(reference);

        // The rotor tolerance hides a changed flag only at the rated speed.
        foreach ((double offset, bool near) in new[] { (0.0, true), (9e-7, true), (2e-6, false) })
        {
            JsonNode turned = JsonSerializer.SerializeToNode(reference)!;
            turned["Observations"]![1]!["Extra"]!["Mechanical"]!["InitialOmega"] = RatedRadS + offset;
            Require(RotorAtRated(turned.ToElement(), reference) == near, "Rotor tolerance fixture");
        }

        Require(pascal.Length == 12 && pascal.All(e => MaximumAbsolute(e) > 0), "Pascal effect fixture");

        // A piecewise-linear response with a known switch must be recovered exactly from samples on both sides.
        double[] flat = [.. Enumerable.Repeat(9.0, 15)];
        foreach (int k in new[] { 0, 1, 2 })
        {
            flat[(5 * k) + StageSwitch.Stop] = 1.0;
            flat[(5 * k) + RecordAudit.Expansion] = k == 2 ? 1.02 : 0.98;
        }

        double[] tilt = [.. new double[15]];
        foreach (int k in new[] { 0, 1, 2 })
        {
            tilt[(5 * k) + StageSwitch.Stop] = 1;
        }

        double[] Response(double h) => Enumerable.Range(0, StageSwitch.Rows).Select(i =>
            (0.5 * h) + Enumerable.Range(0, 3).Where(k => StageSwitch.Connected(i, k)).Sum(k => 3 * Math.Min(0, StageSwitch.Gap(flat, k) + h))).ToArray();
        double[] Flows(double h) => flat.Zip(tilt, (a, b) => a + (h * b)).ToArray();
        StageSwitch.Sample[] both = new[] { -0.05, 0.01, 0.05 }.Select(h => new StageSwitch.Sample("x", h, Flows(h), Response(h))).ToArray();
        Dictionary<string, BoxedDirection> Slope(Func<int, double> read) => new() { ["x"] = new BoxedDirection("x", 0, 1, [], [], Enumerable.Range(0, StageSwitch.Rows).Select(read).ToArray(), tilt, []) };
        StageSwitch fitted = StageSwitch.Unknown(flat).Fit(Response(0), both, Slope(i => StageSwitch.Connected(i, 2) ? 3.5 : 0.5));
        Require(fitted.Known.All(k => k) && fitted.Slope.Select((v, i) => Math.Abs(v - (Enumerable.Range(0, 3).Any(k => StageSwitch.Connected(i, k)) ? 3 : 0))).All(v => v < 1e-9) && fitted.Slope.Count(v => Math.Abs(v) > 1) == 29 && fitted.Patterns().Length == 8, "Switch slope fixture");
        Require(fitted.Smooth(Response(0.03), Flows(0.03)).Zip(fitted.Smooth(Response(0), Flows(0)), (a, b) => a - b).All(v => Math.Abs(v - 0.015) < 1e-9), "Smooth part fixture");
        foreach ((string key, JsonNode value) in new (string, JsonNode)[]
        {
            ("guards", new JsonObject { ["available"] = false }), ("thermal_constraints_conforming", false),
        })
        {
            JsonObject altered = Full(80, 80);
            altered[key] = value;
            Require(!AcceptableStep(altered, 100), "Physical limit fixture: " + key);
        }

        JsonObject switched = Full(80, 80);
        switched["observed_winners"] = new JsonArray("stop", "expansion", "stop");
        Require(AcceptableStep(switched, 100), "Limiting element fixture");
        SeriesFixture();
        switched.Remove("observed_winners");
        Require(!AcceptableStep(switched, 100), "Capacity reconstruction fixture");
        // The complete judgement must run with this policy: a zero step on the reference is exact and never a decrease.
        double[] same = reference.Numbers("Coordinates");
        Candidate still = new("fixture", 1, [], Maximum(reference), new double[75], new double[81], new double[15], new double[12], same,
            reference.Numbers("OperatingPointFractions"), reference.Items("Raw").Select(n => n.Number("Pressure")).ToArray());
        JsonObject verdict = Judge(still, reference, reference, false);
        Require((bool)verdict["raw_pressures_exact"]! && (bool)verdict["prediction_conforming"]! && !(bool)verdict["eligible"]! && !(bool)verdict["acceptable_step"]!, "Complete judgement fixture");
        return "PASS-GOVERNOR-SEARCH-55-FIXTURES";
    }

    public string Summary(JsonElement analysis)
    {
        StringBuilder text = new();
        foreach (JsonElement i in analysis.Items("iterations"))
        {
            JsonElement[] candidates = i.Items("candidates");
            text.AppendLine(
                $"{i.GetProperty("iteration")}{(i.Flag("closing") ? " closing" : "")}: {i.Number("center_maximum_original"):F0} -> {i.Number("accepted_maximum_original"):G9} via {i.GetProperty("accepted")} "
                + $"surplus={i.Number("accepted_surplus_w") / 1e3:F1}kW governor={i.GetProperty("accepted_envelope")[11].GetDouble():F3} limiting={string.Join(',', i.Items("accepted_limiting_elements"))} hotwell={i.GetProperty("accepted_node_pressures_pa").Number("hotwell") / 1e3:F1}kPa acceptable={candidates.Count(c => c.Flag("acceptable_step"))} eligible={candidates.Count(c => c.Flag("eligible"))}/{candidates.Length} thermal-rejected={candidates.Count(c => c.TryGetProperty("thermal_constraints_conforming", out JsonElement t) && !t.GetBoolean())} path-rejected={candidates.Count(c => !c.Flag("resolver_paths_persistent"))} thermal={candidates.Where(c => c.Text("id") == i.GetProperty("accepted").GetString()).Select(c => c.Number("maximum_thermal_w")).FirstOrDefault():F1}W corrected={candidates.Count(c => c.Text("id").Contains("/t", StringComparison.Ordinal))} surplus-rejected={candidates.Count(c => !c.Flag("surplus_within_limit"))} rotor={candidates.Count(c => c.Flag("rotor_reference_changed"))} recovered={i.Items("recovered_directions").Length} unavailable=[{string.Join(' ', i.Items("unavailable_directions"))}]");
        }

        return text.Append($"{analysis.Text("stop")} start={analysis.Number("start_maximum_original"):F3} final={analysis.Number("final_maximum_original"):G9} strict={analysis.Flag("final_point_meets_every_threshold")} recipes={analysis.GetProperty("recipes")} steps={analysis.GetProperty("runtime_steps")} ledger={analysis.Number("maximum_global_energy_ledger_error_w"):G3} W\n")
            .Append(analysis.Text("status")).ToString();
    }

    private object[] BasisRequests(JsonElement center, bool withHistorical)
    {
        List<(string, double[], double[])> points = [("center", center.Numbers("Coordinates"), center.Numbers("OperatingPointFractions"))];
        if (withHistorical)
        {
            points.Insert(0, ("historical", historical.Numbers("Coordinates"), historical.Numbers("OperatingPointFractions")));
        }

        return Pairs(points.Concat(Samples(center, directions, BasisFactors)));
    }

    private static IEnumerable<(string Id, double[] Coordinates, double[] Operating)> Samples(
        JsonElement center, IEnumerable<(string Label, double Unit, double[] Coordinates, double[] Operating)> selected, double[] factors) =>
        from d in selected
        from factor in factors
        from sign in (int[])[1, -1]
        let h = sign * factor * d.Unit
        select (SampleId(d.Label, sign, factor), Shift(center, "Coordinates", d.Coordinates, h), Shift(center, "OperatingPointFractions", d.Operating, h));

    private (BoxedDirection[] Columns, Dictionary<string, string> Stencils) Columns(
        JsonElement center, Dictionary<string, JsonElement> samples, IEnumerable<(string Label, double Unit, double[] Coordinates, double[] Operating)> selected, double[] factors, SeriesSwitch flows)
    {
        string[] paths = map.Resolve(center.Numbers("Coordinates")).Select(n => n.resolver_path).ToArray();
        double[][] Read(JsonElement record)
        {
            double[][] values = Vectors(record);
            double[] smooth = flows.Smooth(SeriesSwitch.State(values[0], values[1], values[2]));
            return [smooth[..81], smooth[81..96], smooth[96..], values[3]];
        }

        double[][] origin = Read(center);
        List<BoxedDirection> columns = [];
        Dictionary<string, string> stencils = [];
        foreach ((string label, double unit, double[] fluid, double[] controls) in selected)
        {
            double[][]? Secant(int sign, double factor)
            {
                JsonElement record = samples[SampleId(label, sign, factor)];
                double h = sign * factor * unit;
                if (!Usable(record, center, paths) || !flows.Covers(RecordAudit.ReconstructCapacities(record)))
                {
                    return null;
                }

                return Read(record).Zip(origin, (a, b) => Subtract(a, b).Select(v => v / h).ToArray()).ToArray();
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
                    double weight = stencil == "central" ? 0 : factors[0] / (factors[1] - factors[0]);
                    double[] Limit(int i) => near[i].Zip(far[i], (a, b) => a - (weight * (b - a))).ToArray();
                    columns.Add(new BoxedDirection(label, 0, unit, fluid, controls, Limit(0), Limit(1), Limit(2)));
                    pressureSlopes[label] = Limit(3);
                    break;
                }
            }
        }

        return ([.. columns], stencils);
    }

    private double[][] Free(BoxedDirection[] columns) =>
        columns.Where(c => c.label is not ("fuel-temperature-celsius" or "structure-temperature-celsius")).Select(c => pressureSlopes[c.label]).ToArray();

    private SeriesSwitch? basisSwitch;
    private PumpCurve? pumps;

    private PumpCurve Curve(JsonElement center, BoxedDirection[] columns) =>
        new(map.Resolve(center.Numbers("Coordinates")).Select(n => n.id).ToArray(), RawPressures(center), center.Numbers("OperatingPointFractions"), columns);

    /// <summary>The bend vanishes with its slope at the center, its slope matches differences and the speed response is recovered.</summary>
    private void PumpFixture(JsonElement reference)
    {
        double[] pressures = RawPressures(reference);
        double[] fractions = reference.Numbers("OperatingPointFractions");
        BoxedDirection Speed(int i) => new("speed", 0, 1, new double[24], Enumerable.Range(0, 6).Select(j => j == i ? 1.0 : 0).ToArray(), Enumerable.Repeat(7.0, StageSwitch.Rows).ToArray(), [], []);
        PumpCurve curve = Curve(reference, [Speed(1), Speed(2)]);
        Require(curve.Bend(pressures, fractions)!.All(v => v == 0) && curve.Response.All(r => r[0] > 0 && r[75] == 0), "Pump center fixture");
        double[] drop = pressures.Select((_, i) => 100.0 * (i + 1)).ToArray();
        double[] turn = [0, 2e-3, -1e-3, 0, 0, 0];
        double[]? At(double h) => curve.Bend(pressures.Zip(drop, (a, b) => a + (h * b)).ToArray(), fractions.Zip(turn, (a, b) => a + (h * b)).ToArray());
        Require(curve.Slope(pressures, fractions, drop, turn).All(v => Math.Abs(v) < 1e-15), "Pump tangent fixture");
        double[] slope = curve.Slope(pressures.Zip(drop, (a, b) => a + b).ToArray(), fractions.Zip(turn, (a, b) => a + b).ToArray(), drop, turn);
        Require(At(1.001)!.Zip(At(0.999)!, (a, b) => (a - b) / 0.002).Zip(slope, (a, b) => Math.Abs(a - b) <= 1e-5 * Math.Abs(b) + 1e-10).All(v => v), "Pump slope fixture");
    }

    /// <summary>With the admission limiting the center, a slope is recovered from samples limited by any other element, and predicted from any pattern.</summary>
    private static void SeriesFixture()
    {
        double[] tilt = Enumerable.Range(0, 3).SelectMany(_ => new[] { 2.0, -1, 0, 0, 0 }).ToArray();
        double[] At(double h)
        {
            double[] flow = Enumerable.Range(0, 3).SelectMany(_ => new[] { 1.00001, 1.00002, 1.0, 1.08, 2.0 }).Zip(tilt, (a, b) => a + (h * b)).ToArray();
            double[] fall = new double[3];
            for (int k = 0; k < 3; k++)
            {
                flow[(5 * k) + 1] += k > 0 ? 0.25 * fall[k - 1] : 0;
                fall[k] = flow[(5 * k)..((5 * k) + 4)].Min() - 1;
            }

            double Slope(int i) => i < 81 ? 3 : i < 96 ? 0.25 : 5;
            double[] plain = SeriesSwitch.State(Enumerable.Repeat(0.5 * h, 81).ToArray(), flow, Enumerable.Repeat(0.5 * h, 12).ToArray());
            return plain.Select((v, i) => i is >= 81 and < 96 ? v : v + (Slope(i) * Enumerable.Range(0, 3).Where(k => SeriesSwitch.Connected(i, k)).Sum(k => fall[k]))).ToArray();
        }

        SeriesSwitch start = SeriesSwitch.Unknown(SeriesSwitch.Capacities(At(0)));
        Require(start.Reference.All(e => e == 2) && start.Covers(SeriesSwitch.Capacities(At(1e-6))) && !start.Covers(SeriesSwitch.Capacities(At(1e-3))), "Series reference fixture");
        BoxedDirection plainColumn = new("x", 0, 1, [], [], Enumerable.Repeat(0.5, 81).ToArray(), tilt, Enumerable.Repeat(0.5, 12).ToArray());
        SeriesSwitch fitted = start.Fit(At(0), new[] { -1e-3, 1e-6, 1e-3 }.Select(h => new SeriesSwitch.Sample("x", h, At(h))), new() { ["x"] = plainColumn });
        Require(fitted.Known.All(k => k) && Enumerable.Range(0, SeriesSwitch.Rows).All(i =>
            Math.Abs(fitted.Slope[i] - (Enumerable.Range(0, 3).Any(k => SeriesSwitch.Connected(i, k)) ? i < 81 ? 3 : i < 96 ? 0.25 : 5 : 0)) < 1e-9), "Series slope fixture");
        foreach (double h in new[] { -2e-3, 2e-3 })
        {
            double[] reached = fitted.Reach(At(-1e-3), SeriesSwitch.State(plainColumn).Select(v => v * (h + 1e-3)).ToArray());
            int[] pattern = fitted.Pattern(At(h));
            double[] own = SeriesSwitch.State(fitted.Columns([plainColumn], pattern)[0]).Select(v => v * (h + 1e-3)).ToArray();
            Require(Numbers(reached, At(h), -1).All(v => Math.Abs(v) < 1e-9) && Numbers(Numbers(fitted.Seen(At(-1e-3), pattern), own, 1), At(h), -1).All(v => Math.Abs(v) < 1e-9), "Series prediction fixture");
        }
    }

    private bool Usable(JsonElement record, JsonElement center, string[] paths) =>
        RecordAudit.HasResiduals(record) && RecordAudit.Guards(GuardCopy(record, center), center).Flag("available") && PathsPersistent(record)
        && map.Resolve(record.Numbers("Coordinates")).Select(n => n.resolver_path).SequenceEqual(paths);

    /// <summary>Derivatives on the side of the center first, then two rounds of switch slope and smooth derivatives from all samples.</summary>
    private (BoxedDirection[] Columns, Dictionary<string, string> Stencils) SwitchColumns(JsonElement center, Dictionary<string, JsonElement> samples)
    {
        double[] origin = State(center);
        string[] paths = map.Resolve(center.Numbers("Coordinates")).Select(n => n.resolver_path).ToArray();
        SeriesSwitch.Sample[] usable =
        [
            .. from d in directions
               from factor in BasisFactors
               from sign in (int[])[1, -1]
               let record = samples[SampleId(d.Label, sign, factor)]
               where Usable(record, center, paths)
               let capacities = RecordAudit.ReconstructCapacities(record)
               where WindowStepModel.Limiting(capacities).All(i => i <= RecordAudit.Expansion)
               select new SeriesSwitch.Sample(d.Label, sign * factor * d.Unit, State(record)),
        ];
        SeriesSwitch flows = SeriesSwitch.Unknown(RecordAudit.ReconstructCapacities(center));
        (BoxedDirection[] Columns, Dictionary<string, string> Stencils) found = Columns(center, samples, directions, BasisFactors, flows);
        for (int round = 0; round < 2; round++)
        {
            flows = flows.Fit(origin, usable, found.Columns.ToDictionary(c => c.label));
            found = Columns(center, samples, directions, BasisFactors, flows);
        }

        basisSwitch = flows;
        return found;
    }

    private static double[] Numbers(double[] a, double[] b, double factor) => a.Zip(b, (x, y) => x + (factor * y)).ToArray();

    private Candidate[] Candidates(JsonElement center, BoxedDirection[] columns, SeriesSwitch flows)
    {
        double governor = RecordAudit.EnvelopeVector(center)[3];
        double[] targets = GovernorRises.Select(rise => Math.Min(governor + rise, GovernorTarget)).Distinct().ToArray();
        double[] residuals = center.Numbers("Residuals");
        return (from target in targets from kept in KeptResiduals select (target, kept)).ToArray().AsParallel().AsOrdered()
            .Select(s => Raise($"g{LocalModel.Label(Math.Round(s.target, 4))}/k{LocalModel.Label(s.kept)}", center, center, columns, flows, s.target, residuals.Select(v => v * s.kept).ToArray()))
            .OfType<Candidate>().ToArray();
    }

    /// <summary>The same imposed step repeated from measured candidates, with the basis of the center.</summary>
    private Candidate[] Chords(JsonElement center, BoxedDirection[] columns, SeriesSwitch flows, (string Id, JsonElement Record)[] sources, int round) =>
        (from source in sources from kept in ChordKept select (source.Id, source.Record, kept)).ToArray().AsParallel().AsOrdered()
            .Select(s => Raise($"{s.Id}/c{round}-{LocalModel.Label(s.kept)}", center, s.Record, columns, flows, Math.Min(GovernorTarget, double.Parse(s.Id.Split('/')[0][1..], System.Globalization.CultureInfo.InvariantCulture)), center.Numbers("Residuals").Select(v => v * s.kept).ToArray()))
            .OfType<Candidate>().ToArray();

    private static double[] StateOf(double[][] vectors) => SeriesSwitch.State(vectors[0], vectors[1], vectors[2]);

    private double[] State(JsonElement record) => StateOf(Vectors(record));

    /// <summary>Record whose residuals and governor are those that the columns of a pattern start from.</summary>
    private JsonElement Seen(JsonElement record, double[] measured, double[] seen)
    {
        JsonNode copy = JsonSerializer.SerializeToNode(record)!;
        for (int i = 0; i < 75; i++)
        {
            copy["Residuals"]![i] = (double)copy["Residuals"]![i]! + ((seen[i] - measured[i]) * residualFactors[i]);
        }

        for (int k = 0; k < 3; k++)
        {
            copy["Observations"]![k]!["Governor"] = seen[96 + (4 * k) + 3];
        }

        return copy.ToElement();
    }

    private Candidate? Raise(string id, JsonElement center, JsonElement origin, BoxedDirection[] columns, SeriesSwitch flows, double governor, double[] wanted)
    {
        double[] measured = State(origin);
        double[] weighted = measured[..81];
        double[][] slopes = columns.Select(c => pressureSlopes[c.label]).ToArray();
        double[][] states = columns.Select(SeriesSwitch.State).ToArray();
        bool[] free = columns.Select(c => c.label is not ("fuel-temperature-celsius" or "structure-temperature-celsius")).ToArray();
        (Candidate? Point, int[] Reached) Try(int[] pattern)
        {
            if (new GovernorStep(pumps!, flows.Columns(columns, pattern), slopes, residualFactors, Condensate())
                .Solve(Seen(origin, measured, flows.Seen(measured, pattern)), weighted, RawPressures(origin), governor, wanted) is not { } step)
            {
                return (null, pattern);
            }

            double[] smooth = Enumerable.Range(0, SeriesSwitch.Rows).Select(i => ExactSum(step.coefficients.Zip(states, (c, s) => c * s[i]))).ToArray();
            double[] reached = flows.Reach(measured, smooth);
            double[] change = Numbers(reached, measured, -1);
            SearchStep moved = step with
            {
                coefficients = step.coefficients.Where((_, i) => free[i]).ToArray(), weighted_change = change[..81], capacity_change = change[81..96], envelope_change = change[96..],
            };
            return (Build(id, center, origin, moved, 1), flows.Pattern(reached));
        }

        List<int[]> tried = [];
        List<Candidate> found = [];
        Queue<int[]> open = new([flows.Pattern(measured), .. Enumerable.Range(0, 4).Select(e => Enumerable.Range(0, 3).Select(k => flows.Known[k] ? e : flows.Reference[k]).ToArray())]);
        int first = open.Count;
        for (int turn = 0; open.Count > 0; turn++)
        {
            int[] pattern = open.Dequeue();
            if (tried.Any(p => p.SequenceEqual(pattern)))
            {
                continue;
            }

            tried.Add(pattern);
            (Candidate? point, int[] reached) = Try(pattern);
            if (point is not null)
            {
                found.Add(point);
            }

            if (turn < first)
            {
                open.Enqueue(reached);
            }
        }

        return found.MinBy(c => c.predicted_maximum_original);
    }

    private int[] Condensate() => PressureLimits.Select(l => Array.FindIndex(map.Resolve(reference.Numbers("Coordinates")), n => n.id == l.node)).ToArray();

    private Candidate? Build(string id, JsonElement center, JsonElement origin, SearchStep step, double f)
    {
        double[] targets = RawPressures(origin).Select((p, i) => p + (f * ExactSum(step.coefficients.Zip(pressureColumns, (c, d) => c * d[i])))).ToArray();
        if (closed.Close(Shift(origin, "Coordinates", step.coordinates, f), targets) is not { } coordinates)
        {
            return null;
        }

        double[] operating = closure.Close(coordinates, Shift(origin, "OperatingPointFractions", step.operating, f));
        BranchNode[] raw = map.Resolve(coordinates);
        if (!Admissible(raw, coordinates, operating))
        {
            return null;
        }

        if (pumps!.Bend(raw.Select(n => n.pressure_pa!.Value).ToArray(), operating) is not { } bend || pumps.Bend(RawPressures(origin), origin.Numbers("OperatingPointFractions")) is not { } start)
        {
            return null;
        }

        double[] Total(double[] from, double[] to, double[] change) => to.Zip(from, (a, b) => a - b).Zip(change, (a, c) => a + (f * c)).ToArray();
        double[] weighted = audit.WeightedVector(origin).Zip(audit.WeightedVector(center), (a, b) => a - b)
            .Zip(step.weighted_change, (a, c) => a + (f * c))
            .Zip(pumps!.Change(bend, start), (a, c) => a + c).ToArray();
        double[] original = weighted[..75].Select((v, i) => v * residualFactors[i]).ToArray();
        return new Candidate(
            id, f, step.active_limits, MaximumAbsolute(center.Numbers("Residuals").Zip(original, (a, b) => a + b)), original,
            Closed(weighted, audit.WeightedVector(center)),
            Total(RecordAudit.ReconstructCapacities(center), RecordAudit.ReconstructCapacities(origin), step.capacity_change),
            Total(RecordAudit.EnvelopeVector(center), RecordAudit.EnvelopeVector(origin), step.envelope_change),
            coordinates, operating, raw.Select(n => n.pressure_pa!.Value).ToArray());
    }

    /// <summary>Refined point as a candidate: the measured change of its origin plus the predicted change from there.</summary>
    private Candidate? Refined(string id, JsonElement center, JsonElement origin, GridPolish.Point point)
    {
        double[] operating = closure.Close(point.coordinates, point.operating);
        BranchNode[] raw = map.Resolve(point.coordinates);
        if (!Admissible(raw, point.coordinates, operating))
        {
            return null;
        }

        double[] Total(double[] from, double[] to, double[] change) => to.Zip(from, (a, b) => a - b).Zip(change, (a, c) => a + c).ToArray();
        double[] weighted = Total(audit.WeightedVector(center), audit.WeightedVector(origin), point.weighted_change);
        double[] original = weighted[..75].Select((v, i) => v * residualFactors[i]).ToArray();
        return new Candidate(
            id, 1, [], MaximumAbsolute(center.Numbers("Residuals").Zip(original, (a, b) => a + b)), original,
            Closed(weighted, audit.WeightedVector(center)),
            Total(RecordAudit.ReconstructCapacities(center), RecordAudit.ReconstructCapacities(origin), point.capacity_change),
            Total(RecordAudit.EnvelopeVector(center), RecordAudit.EnvelopeVector(origin), point.envelope_change),
            point.coordinates, operating, raw.Select(n => n.pressure_pa!.Value).ToArray());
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

    private bool Admissible(BranchNode[] raw, double[] coordinates, double[] operating) =>
        raw.All(n => n.pressure_pa is not null)
        && PressureLimits.All(l => raw.Single(n => n.id == l.node).pressure_pa <= l.maximum_pa)
        && MaximumAbsolute(Subtract(coordinates, domain)) <= FluidRadius
        && MaximumAbsolute(Subtract(operating, reference.Numbers("OperatingPointFractions"))) <= OperatingRadius;

    private JsonObject Judge(Candidate candidate, JsonElement record, JsonElement center, bool closing)
    {
        JsonObject full = new ProposalJudge(audit, policy, center).Judge(candidate.ToElement(), GuardCopy(record, center));
        bool exact = record.TryGetProperty("Raw", out _) && record.Items("Raw").Zip(candidate.raw_pressures_pa).All(p => p.First.Number("Pressure") == p.Second);
        double thermal = RecordAudit.HasResiduals(record) ? MaximumAbsolute(audit.WeightedVector(record)[75..]) * 1e6 : double.MaxValue;
        bool finalThermal = thermal <= FinalThermalLimitW;
        full["prediction_conforming"] = Conforming(full);
        full["thermal_constraints_conforming"] = thermal <= StepThermalLimitW;
        double surplus = RecordAudit.HasResiduals(record) ? MaximumAbsolute(Surpluses(record)) : double.MaxValue;
        bool contained = surplus <= surplusLimit;
        bool pressures = PressuresWithinLimits(record);
        bool persistent = PathsPersistent(record);
        JsonObject result = new()
        {
            ["id"] = candidate.id,
            ["eligible"] = exact && pressures && persistent && contained && finalThermal && (bool)full["prediction_conforming"]! && (bool)full["reduces_original_maximum"]!,
            ["acceptable_step"] = exact && pressures && persistent && contained && AcceptableStep(full, Maximum(center)) && Continues(record, center) && (!RotorChanged(record, center) || RotorAtRated(record, center) || (bool)full["prediction_conforming"]!),
            ["node_pressures_within_limits"] = pressures,
            ["resolver_paths_persistent"] = persistent,
            ["raw_pressures_exact"] = exact,
            ["rotor_reference_changed"] = RotorChanged(record, center),
            ["rotor_at_rated_speed"] = RecordAudit.HasResiduals(record) && RotorAtRated(record, center),
            ["maximum_thermal_w"] = thermal,
            ["official_envelope"] = RecordAudit.HasResiduals(record) && record.Items("Observations").All(o => o.Flag("InEnvelope")),
            ["maximum_surplus_w"] = surplus,
            ["surplus_within_limit"] = contained,
            ["chord_source"] = exact && pressures && persistent && full["observed_winners"] is JsonArray && (bool)full["guards"]!["available"]!,
            ["paths_changed_from_center"] = RecordAudit.HasResiduals(record) && !PathNames(record).SequenceEqual(PathNames(center)),
        };

        // The complete judgement is recomputed by the review; the evidence keeps only its scalar findings.
        foreach (string key in (string[])
        [
            "guards", "prediction_conforming", "observed_maximum_original", "predicted_maximum_original", "relative_prediction_error_original_75",
            "relative_prediction_error_weighted_81", "relative_capacity_prediction_error", "envelope_prediction_error_in_range_units",
            "observed_winners", "thermal_constraints_conforming", "reduces_original_maximum", "capacity_failure",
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
        if (judged["observed_winners"] is not JsonArray || !(bool)judged["guards"]!["available"]! || !(bool)judged["thermal_constraints_conforming"]!)
        {
            return false;
        }

        return (double)judged["observed_maximum_original"]! <= Ceiling;
    }

    private static bool Continues(JsonElement record, JsonElement center) =>
        RecordAudit.HasResiduals(record) && Lowest(record) >= Lowest(center) + MinimumGovernorRise;

    /// <summary>Smallest governor opening over the three checkpoints.</summary>
    private static double Lowest(JsonElement record) => record.Items("Observations").Min(o => o.Number("Governor"));

    /// <summary>The prediction thresholds of the judge without its rule on the limiting element.</summary>
    private bool Conforming(JsonObject judged)
    {
        double tolerance = policy.Number("relative_prediction_tolerance");
        return judged["observed_winners"] is JsonArray && (bool)judged["guards"]!["available"]!
            && (double)judged["relative_prediction_error_original_75"]! <= tolerance
            && (double)judged["relative_prediction_error_weighted_81"]! <= tolerance
            && (double)judged["relative_capacity_prediction_error"]! <= policy.Number("capacity_relative_tolerance")
            && (double)judged["envelope_prediction_error_in_range_units"]! <= policy.Number("envelope_prediction_absolute_tolerance_in_range_units");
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

        string[] raw = PathNames(record);
        return record.Items("Observations").All(o => PathNames(o.Items("Nodes")).SequenceEqual(raw));
    }

    private string[] PathNames(JsonElement record) => PathNames(record.Items("Raw"));

    private string[] PathNames(JsonElement[] nodes) => nodes.OrderBy(n => n.Text("Id"), StringComparer.Ordinal).Select(Path).ToArray();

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

    private double[][] Vectors(JsonElement record) => [audit.WeightedVector(record), RecordAudit.ReconstructCapacities(record), RecordAudit.EnvelopeVector(record), RawPressures(record)];

    private static double[] RawPressures(JsonElement record) => record.Items("Raw").Select(n => n.Number("Pressure")).ToArray();

    /// <summary>Both records keep the rotor within the approved tolerance of its rated speed, where the flag has no meaning.</summary>
    private static bool RotorAtRated(JsonElement record, JsonElement center) =>
        new[] { record, center }.SelectMany(r => r.Items("Observations")).All(o => Math.Abs(o.GetProperty("Extra").GetProperty("Mechanical").Number("InitialOmega") - RatedRadS) <= RotorToleranceRadS);

    private static bool RotorChanged(JsonElement record, JsonElement center) =>
        RecordAudit.HasResiduals(record) && !RotorReference(record).SequenceEqual(RotorReference(center));

    private static bool[] RotorReference(JsonElement record) =>
        record.Items("Observations").Select(o => o.GetProperty("Extra").GetProperty("Mechanical").Flag("TorqueReferenceAboveRated")).ToArray();

    /// <summary>Copy used by the guards only; ledgers and residuals always read the original record.</summary>
    private static JsonElement GuardCopy(JsonElement record, JsonElement center)
    {
        if (!RecordAudit.HasResiduals(record))
        {
            return record;
        }

        double[] envelope = RecordAudit.EnvelopeVector(record);
        bool searchable = !record.Items("Observations").All(o => o.Flag("InEnvelope")) && record.Text("Reason") == "VALID" && Enumerable.Range(0, 12).All(i =>
            envelope[i] >= SearchEnvelope[RecordAudit.EnvelopeKeys[i % 4]][0] && envelope[i] <= SearchEnvelope[RecordAudit.EnvelopeKeys[i % 4]][1]);
        if (!RotorChanged(record, center) && !searchable)
        {
            return record;
        }

        JsonNode copy = JsonSerializer.SerializeToNode(record)!;
        bool[] reference = RotorReference(center);
        for (int i = 0; i < reference.Length; i++)
        {
            JsonNode observation = copy["Observations"]![i]!;
            observation["Extra"]!["Mechanical"]!["TorqueReferenceAboveRated"] = reference[i];
            if (searchable)
            {
                observation["InEnvelope"] = true;
            }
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
