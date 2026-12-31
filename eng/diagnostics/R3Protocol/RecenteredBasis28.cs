using System.Text;
using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>Trial 28: remeasures the thirty directions around the conforming point of trial 27, over a ladder of amplitudes.</summary>
internal sealed class RecenteredBasis28 : IMeasuredTrial
{
    private const string Parent = "r3-repaired-suction-branch27";
    private const string ParentPoint = "proposal/1/repeat/1";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string Volumes = "eng/m10-final-vr2-r3-reference-consistent-seed-integration-implementation1-contract.json";
    private const double Tolerance = 0.1;
    private static readonly double[] Factors = [0.03, 0.1, 0.3, 1, 3, 10];
    private static readonly double[] BoxMultipliers = [1, 3, 10, 30, 100, 1000];
    private readonly RecordAudit audit;
    private readonly JsonElement center;
    private readonly JsonElement historical;
    private readonly JsonElement policy;
    private readonly double[] envelopeWidths;
    private readonly (string Label, double Amplitude, double[] Coordinates, double[] Operating)[] directions;
    private readonly JsonElement volumes;
    private readonly ResolverProbe resolver = new();

    public RecenteredBasis28(Evidence evidence)
    {
        audit = new RecordAudit(evidence.Load(Plan));
        volumes = evidence.Load(Volumes).GetProperty("candidate_node_volumes_cubic_metres");
        Dictionary<string, JsonElement> records = ParseLines(evidence.Frozen(Parent)["03-measurements.jsonl"]).ById();
        center = records[ParentPoint];
        historical = records["historical/repeat/1"];
        directions = Parse(evidence.Frozen(LocalModel.Refinement)["04-analysis.json"]).GetProperty("working_directions").EnumerateObject()
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .Select(p => (p.Name, p.Value.Number("sampled_amplitude"), p.Value.Numbers("coordinates"), p.Value.Numbers("operating"))).ToArray();
        Policy = new
        {
            maximum_recipes = 724,
            maximum_batches = 1,
            maximum_batch_recipes = 724,
            maximum_runtime_steps = 2174,
            repeats = 2,
            center = Parent + " " + ParentPoint,
            direction_source = "working_directions of refinement 21; vectors and amplitudes only, no inherited derivatives",
            amplitude_factors = Factors,
            domain_center_coordinates = center.Numbers("Coordinates"),
            domain_center_operating = center.Numbers("OperatingPointFractions"),
            domain_radius = 0.001,
            sample_availability = "healthy, in envelope, center phases and regimes, expansion winner at every checkpoint, center resolver path on all raw nodes",
            column_selection = "largest adjacent central pair agreeing within tolerance; otherwise largest adjacent one-sided secant pair, positive side first",
            amplitude_limits = "per sign, last contiguous sample from the reference amplitude whose secant agrees with the selected column within tolerance",
            relative_linearity_tolerance = Tolerance,
            capacity_derivative_norm_floor = 1e-12,
            envelope_derivative_norm_floor = 1.0,
            normalized_rank_threshold = 1e-8,
            operational_envelope = new Dictionary<string, double[]>
            {
                ["ElectricalMwe"] = [4.99, 5.01],
                ["PumpKgS"] = [99.9, 100.1],
                ["DrumLevel"] = [0.49, 0.51],
                ["Governor"] = [29.27, 29.30],
            },
            lookahead_box_multipliers = BoxMultipliers,
            lookahead = "offline linear programs only; multipliers above one are extrapolation and no step is executed",
            energy_ledger_tolerance_w = 0.01,
            mass_ledger_tolerance_kg_s = 1e-6,
            torque_ledger_tolerance_nm = 1e-6,
            proposals = 0,
            searches = 0,
            production_changes = 0,
            root_criterion_unchanged = true,
            seed_installation = false,
            r3_passed = false,
            m10_closed = false,
        };
        policy = Policy.ToElement();
        envelopeWidths = Enumerable.Range(0, 12).Select(i =>
        {
            double[] range = policy.GetProperty("operational_envelope").Numbers(RecordAudit.EnvelopeKeys[i % 4]);
            return range[1] - range[0];
        }).ToArray();
    }

    public string Protocol => "r3-repaired-recentered-basis28";

    public string MeasurementConsole => "R3RecenteredObservation";

    public object Policy { get; }

    public string[] ConsoleFiles =>
        ["BoxedModel", "Evidence", "JsonExtensions", "LinearProgram", "LocalModel", "Numerics", "RecenteredBasis28", "RecordAudit", "ResolverProbe"];

    public string[] ParentProtocols => [LocalModel.Refinement, Parent];

    public string[] InputFiles => [Plan, Volumes];

    public object[] Requests()
    {
        double[] coordinates = center.Numbers("Coordinates");
        double[] operating = center.Numbers("OperatingPointFractions");
        List<(string Id, double[] Coordinates, double[] Operating)> points =
        [
            ("historical", historical.Numbers("Coordinates"), historical.Numbers("OperatingPointFractions")),
            ("center", coordinates, operating),
        ];
        foreach ((string label, double amplitude, double[] fluid, double[] controls) in directions)
        {
            foreach (double factor in Factors)
            {
                foreach (int sign in (int[])[1, -1])
                {
                    double h = sign * factor * amplitude;
                    points.Add((
                        SampleId(label, sign, factor),
                        coordinates.Zip(fluid, (a, v) => a + (h * v)).ToArray(),
                        operating.Zip(controls, (a, v) => a + (h * v)).ToArray()));
                }
            }
        }

        return points.SelectMany(p => Enumerable.Range(1, 2).Select(repeat => (object)new
        {
            Id = $"{p.Id}/repeat/{repeat}",
            p.Coordinates,
            OperatingPointFractions = p.Operating,
        })).ToArray();
    }

    /// <summary>This trial predicts no plant response; it freezes which samples leave the center's resolver paths.</summary>
    public object Predictions()
    {
        string[] origin = Paths(center.Numbers("Coordinates"));
        return new
        {
            center_paths = historical.Items("Raw").Select((n, i) => new { node = n.Text("Id"), path = origin[i] }).ToArray(),
            samples_leaving_center_paths = Requests().ToElement().EnumerateArray().Skip(4)
                .Where(r => r.Text("Id").EndsWith("/repeat/1", StringComparison.Ordinal) && !Paths(r.Numbers("Coordinates")).SequenceEqual(origin))
                .Select(r => PointId(r)).ToArray(),
        };
    }

    public JsonElement Analyze(JsonElement[] records)
    {
        Dictionary<string, JsonElement> points = audit.AuditPairs(records, Requests().ToElement().EnumerateArray().ToArray(), out double energyError);
        foreach ((string name, JsonElement parent) in new[] { ("historical", historical), ("center", center) })
        {
            string? drift = JsonExtensions.Difference(points[name], parent, name, "Id");
            Require(drift is null, "Parent full-record drift: " + drift);
        }

        HashSet<string> leaving = Predictions().ToElement().Items("samples_leaving_center_paths").Select(v => v.GetString()!).ToHashSet();
        List<object> summaries = [];
        List<BoxedDirection> selected = [];
        foreach ((string label, double amplitude, double[] fluid, double[] controls) in directions)
        {
            Dictionary<(int Sign, double Factor), Sample> samples = [];
            foreach (int sign in (int[])[1, -1])
            {
                foreach (double factor in Factors)
                {
                    string id = SampleId(label, sign, factor);
                    samples.Add((sign, factor), Read(points[id], factor * amplitude, sign, leaving.Contains(id)));
                }
            }

            (Column? column, string stencil, double reference) = Select(samples);
            double upper = column is null ? 0 : Extent(samples, column, 1, reference, amplitude);
            double lower = column is null ? 0 : -Extent(samples, column, -1, reference, amplitude);
            if (upper > lower)
            {
                selected.Add(new BoxedDirection(label, lower, upper, fluid, controls, column!.Weighted, column.Capacities, column.Envelope));
            }

            summaries.Add(new
            {
                direction = label,
                previous_amplitude = amplitude,
                stencil,
                lower,
                upper,
                samples = samples.Select(s => new
                {
                    signed_amplitude = s.Key.Sign * s.Key.Factor * amplitude,
                    available = s.Value.Secant is not null,
                    s.Value.rejection,
                    column_deviation = column is null || s.Value.Secant is null ? (double?)null : Deviations(s.Value.Secant, column).Max(),
                }).ToArray(),
            });
        }

        BoxedModel model = new(audit, policy.GetProperty("operational_envelope"), center);
        return new
        {
            status = "PASS-REPAIRED-RECENTERED-BASIS-28-EVIDENCE",
            recipes = records.Length,
            maximum_runtime_steps = 2174,
            exact_repeats = true,
            parent_full_records_identical = true,
            maximum_global_energy_ledger_error_w = energyError,
            center_maximum_original = MaximumAbsolute(center.Numbers("Residuals")),
            directions = summaries,
            selected_direction_count = selected.Count,
            unavailable_directions = directions.Select(d => d.Label).Except(selected.Select(s => s.label)).ToArray(),
            numerical_rank = Rank(selected.Select(s => s.weighted).ToArray(), 1e-8),
            working_directions = selected,
            lookahead = BoxMultipliers.SelectMany(m => new[] { true, false }.Select(c => Lookahead(model, [.. selected], m, c))).ToArray(),
            next_step = Attempt(() => model.Solve([.. selected])),
            proposal_executed = false,
            integrated_search_started = false,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "Directional responses around the point of trial 27; their composition is not verified here",
                "Lookahead programs are linear; box multipliers above one extrapolate beyond measured amplitudes",
                "Numerical rank is diagnostic and does not establish the existence of a root",
                "No proposal, seed installation, hundred-step confirmation or R3 qualification",
            ],
        }.ToElement();
    }

    public string Fixtures()
    {
        JsonElement[] requests = Requests().ToElement().EnumerateArray().ToArray();
        Require(directions.Length == 30 && requests.Length == 724 && requests.Select(r => r.Text("Id")).Distinct().Count() == 724 && 2 + (3 * 724) == 2174, "Budget fixture");
        double[] origin = [.. center.Numbers("Coordinates"), .. center.Numbers("OperatingPointFractions")];
        Require(
            requests.Skip(2).All(r => r.Numbers("Coordinates").Concat(r.Numbers("OperatingPointFractions")).Zip(origin).All(p => Math.Abs(p.First - p.Second) <= 0.001 + 1e-15)),
            "Domain fixture");

        // Synthetic direction: linear up to 1 on the positive side, broken beyond; negative side linear up to 0.3.
        double[] unit = [1.0];
        Sample Make(double value) => new(new Column([value], unit, [0.0]), null);
        Dictionary<(int, double), Sample> samples = [];
        foreach (double f in Factors)
        {
            samples.Add((1, f), Make(f <= 1 ? 1 : 2));
            samples.Add((-1, f), f <= 0.3 ? Make(1) : new Sample(null, "fixture"));
        }

        (Column? column, string stencil, double reference) = Select(samples);
        Require(column is not null && stencil == "central" && reference == 0.1, "Central selection fixture");
        Require(Extent(samples, column!, 1, reference, 2) == 2 && Extent(samples, column!, -1, reference, 2) == 0.6, "Asymmetric extent fixture");
        foreach (double f in Factors)
        {
            samples[(-1, f)] = new Sample(null, "fixture");
        }

        (column, stencil, reference) = Select(samples);
        Require(stencil == "one-sided-plus" && Extent(samples, column!, -1, reference, 2) == 0, "One-sided fixture");
        Require(Rank([[1, 0], [2, 0]], 1e-8) == 1 && Rank([[1, 0], [0, 1]], 1e-8) == 2, "Rank fixture");
        return "PASS-RECENTERED-BASIS-28-FIXTURES";
    }

    public string Summary(JsonElement analysis)
    {
        StringBuilder text = new();
        text.AppendLine($"directions={analysis.GetProperty("selected_direction_count")} rank={analysis.GetProperty("numerical_rank")} center={analysis.Number("center_maximum_original"):F3} ledger={analysis.Number("maximum_global_energy_ledger_error_w"):G4} W");
        foreach (JsonElement d in analysis.Items("directions"))
        {
            double previous = d.Number("previous_amplitude");
            text.AppendLine($"{d.Text("direction"),-44} {d.Text("stencil"),-15} [{d.Number("lower") / previous:G3}, {d.Number("upper") / previous:G3}] x {previous:G3}");
        }

        foreach (JsonElement l in analysis.Items("lookahead"))
        {
            text.AppendLine($"box x{l.Number("box_multiplier")} constraints={l.Flag("operating_constraints")} " + (l.IsNull("predicted_maximum_original")
                ? "UNSOLVED " + l.Text("failure")
                : $"predicted={l.Number("predicted_maximum_original"):F0} at-limit={l.GetProperty("directions_at_limit")}"));
        }

        return text.Append(analysis.Text("status")).ToString();
    }

    private Sample Read(JsonElement record, double amplitude, int sign, bool leavesPaths)
    {
        if (!RecordAudit.HasResiduals(record))
        {
            return new Sample(null, record.Text("Reason"));
        }

        JsonElement guards = RecordAudit.Guards(record, center);
        if (!guards.Flag("available"))
        {
            List<string> reasons = [];
            if (!guards.Flag("healthy"))
            {
                reasons.Add("health");
            }

            if (!guards.Flag("in_envelope"))
            {
                reasons.Add("envelope");
            }

            reasons.AddRange(guards.Items("phase_changes").Select(p => $"phase:{p.Text("node")}@{p.Text("checkpoint")}").Distinct());
            if (!guards.Flag("same_hydraulic_and_cooling_regime") || !guards.Flag("same_mechanical_regime"))
            {
                reasons.Add("regime");
            }

            return new Sample(null, string.Join(',', reasons));
        }

        if (leavesPaths)
        {
            return new Sample(null, "resolver-path");
        }

        double[] capacities;
        try
        {
            capacities = RecordAudit.ReconstructCapacities(record);
        }
        catch (InvalidDataException failure)
        {
            return new Sample(null, "capacity:" + failure.Message);
        }

        for (int i = 0; i < 3; i++)
        {
            int winner = Enumerable.Range(0, 5).MinBy(j => capacities[(5 * i) + j]);
            if (winner != RecordAudit.Expansion)
            {
                return new Sample(null, "winner:" + RecordAudit.Capacities[winner]);
            }
        }

        double h = sign * amplitude;
        double[] Secant(double[] value, double[] origin) => Subtract(value, origin).Select(v => v / h).ToArray();
        return new Sample(
            new Column(
                Secant(audit.WeightedVector(record), audit.WeightedVector(center)),
                Secant(capacities, RecordAudit.ReconstructCapacities(center)),
                Secant(RecordAudit.EnvelopeVector(record), RecordAudit.EnvelopeVector(center))),
            null);
    }

    /// <summary>Returns the column, its stencil name and the smaller amplitude factor of the agreeing pair.</summary>
    private (Column? Column, string Stencil, double Reference) Select(Dictionary<(int Sign, double Factor), Sample> samples)
    {
        Column? Central(double f) => samples[(1, f)].Secant is { } plus && samples[(-1, f)].Secant is { } minus ? plus.Average(minus) : null;
        foreach ((string stencil, Func<double, Column?> read) in new (string, Func<double, Column?>)[]
        {
            ("central", Central),
            ("one-sided-plus", f => samples[(1, f)].Secant),
            ("one-sided-minus", f => samples[(-1, f)].Secant),
        })
        {
            for (int i = Factors.Length - 1; i > 0; i--)
            {
                if (read(Factors[i]) is { } high && read(Factors[i - 1]) is { } low && Deviations(high, low).All(d => d <= Tolerance))
                {
                    return (high, stencil, Factors[i - 1]);
                }
            }
        }

        return (null, "unavailable", 0);
    }

    private double Extent(Dictionary<(int Sign, double Factor), Sample> samples, Column column, int sign, double reference, double amplitude)
    {
        double extent = 0;
        foreach (double factor in Factors.Where(f => f >= reference))
        {
            if (samples[(sign, factor)].Secant is not { } secant || Deviations(secant, column).Any(d => d > Tolerance))
            {
                break;
            }

            extent = factor * amplitude;
        }

        return extent;
    }

    private double[] Deviations(Column actual, Column reference)
    {
        double[] Normalize(double[] envelope) => envelope.Select((v, i) => v / envelopeWidths[i % 12]).ToArray();
        return
        [
            Deviation(actual.Weighted, reference.Weighted),
            Deviation(actual.Capacities, reference.Capacities, 1e-12),
            Deviation(Normalize(actual.Envelope), Normalize(reference.Envelope), 1),
        ];
    }

    private static object Lookahead(BoxedModel model, BoxedDirection[] selected, double multiplier, bool constraints)
    {
        BoxedStep? step = null;
        string? failure = null;
        try
        {
            step = model.Solve(selected, multiplier, constraints);
        }
        catch (InvalidDataException rejected)
        {
            failure = rejected.Message;
        }

        return new
        {
            box_multiplier = multiplier,
            operating_constraints = constraints,
            predicted_maximum_original = step?.predicted_maximum_original,
            directions_at_limit = step?.at_amplitude_limit.Length,
            failure,
        };
    }

    private static object Attempt(Func<BoxedStep> solve)
    {
        try
        {
            return solve();
        }
        catch (InvalidDataException rejected)
        {
            return new { failure = rejected.Message };
        }
    }

    /// <summary>Pivoted, twice reorthogonalized Gram-Schmidt on unit columns.</summary>
    private static int Rank(double[][] columns, double threshold)
    {
        List<double[]> pending = columns.Where(c => Norm(c) > 0).Select(c => c.Select(v => v / Norm(c)).ToArray()).ToList();
        List<double[]> basis = [];
        while (pending.Count > 0)
        {
            double[][] remaining = pending.Select(column =>
            {
                double[] vector = column;
                for (int pass = 0; pass < 2; pass++)
                {
                    foreach (double[] q in basis)
                    {
                        double dot = ExactSum(q.Zip(vector, (a, b) => a * b));
                        vector = vector.Zip(q, (a, b) => a - (dot * b)).ToArray();
                    }
                }

                return vector;
            }).ToArray();
            int best = Enumerable.Range(0, remaining.Length).MaxBy(i => Norm(remaining[i]));
            double length = Norm(remaining[best]);
            if (length <= threshold)
            {
                break;
            }

            basis.Add(remaining[best].Select(v => v / length).ToArray());
            pending.RemoveAt(best);
        }

        return basis.Count;
    }

    private string[] Paths(double[] coordinates) => historical.Items("Raw").Select((node, i) =>
    {
        double mass = node.Number("Mass") * (1 + coordinates[2 * i]);
        double energy = node.Number("Energy") * (1 + coordinates[(2 * i) + 1]);
        try
        {
            return resolver.Resolve(volumes.Number(node.Text("Id")) / mass, energy / mass).Path;
        }
        catch (InvalidDataException)
        {
            return "Unresolved";
        }
    }).ToArray();

    private static string SampleId(string label, int sign, double factor) => $"{label}/{(sign > 0 ? "plus" : "minus")}/x{LocalModel.Label(factor)}";

    private static string PointId(JsonElement request) => request.Text("Id").Split("/repeat/")[0];

    private sealed record Column(double[] Weighted, double[] Capacities, double[] Envelope)
    {
        public Column Average(Column other)
        {
            double[] Mean(double[] x, double[] y) => x.Zip(y, (a, b) => 0.5 * (a + b)).ToArray();
            return new Column(Mean(Weighted, other.Weighted), Mean(Capacities, other.Capacities), Mean(Envelope, other.Envelope));
        }
    }

    private sealed record Sample(Column? Secant, string? rejection);
}
