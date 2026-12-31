using System.IO.Compression;
using System.Text;
using System.Text.Json;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Physics.Reactor.IodineXenon;
using NuclearReactorSimulator.Simulation.Physics.Reactor.IodineXenon;
using R3Protocol;
using static R3Protocol.Evidence;

namespace Vr3Xenon;

/// <summary>One compared value. Peak times are in seconds and their error is a time; every other error is relative.</summary>
internal sealed record Row(string Part, string Case, double StepSeconds, double Hours, string Quantity, double Reference, double Actual, double Error, bool Decisive)
{
    public bool Within(double relative, double seconds) => Error <= (Quantity == "peak-time" ? seconds : relative);
}

internal sealed class Judgement(Evidence evidence)
{
    private const string Id = "vr3-iodine-xenon83";
    private const string Predecessor = "r5-vr2-reentry79";
    private const string Folder = "eng/diagnostics/Vr3Xenon/";
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string AnalysisPath = $"artifacts/{Id}/analysis.json";
    private const string RowsPath = $"artifacts/{Id}/rows.csv";
    private const string Factories = "src/NuclearReactorSimulator.Application/Scenarios/Training/DesktopSustainedGenerationInitialConditionFactory.cs";
    private const string Hour = " h";
    private static readonly double[] ShutdownHours = [0, 0.25, 1, 4, 8, 9, 10, 12, 16, 24, 36, 48];
    private static readonly double[] PowerHours = [1, 4, 8, 12, 24, 48, 72, 120];
    private static readonly double[] LowPowerHours = [1, 4, 12];
    private static readonly double[] Gaps = [0, 5e-13, 9.9e-13, 1.01e-12, 1e-11, 1e-10, 1e-9, 1e-8, 1e-7, 1e-6];

    private static object Policy => new
    {
        published = Rates.Published,
        training = Rates.Training,
        shutdown_hours = ShutdownHours,
        power_hours = PowerHours,
        low_power_hours = LowPowerHours,
        rate_gaps_per_second = Gaps,
        concordant = new { relative = 1e-5, peak_seconds = 60 },
        bounded = new { relative = 1e-3, peak_seconds = 300, requires = "same comparison within 1e-5 with another step" },
        references_agree = 1e-9,
        peak_window_hours = new[] { 9, 11 },
        outcomes = new[] { "VR3-CONCORDANT-PENDING-REVIEW", "VR3-BOUNDED-PENDING-REVIEW", "VR3-MODEL-DISCREPANCY", "VR3-REFERENCE-GAP" },
        plant_steps = 0,
        attempts = 1,
    };

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        _ => Review(),
    };

    private static string Fixtures()
    {
        foreach ((decimal x, decimal expected) in new[] { (1m, 2.7182818284590452353602874714m), (-1m, 0.3678794411714423215955237702m), (-20m, 0.0000000020611536224385578280m) })
        {
            Require(Math.Abs(Reference.Exp(x) - expected) < 1e-24m, "Exponential at " + x);
        }

        (double disagreement, double peak) = References();
        Require(disagreement <= 1e-9 && peak is >= 9 * 3600 and <= 11 * 3600, $"References differ by {disagreement}, peak {peak / 3600} h");

        Row Make(double step, double error, string quantity = "xenon", bool decisive = true) => new("X", "x", step, 1, quantity, 1, 1, error, decisive);
        (string Expected, Row[] Rows)[] cases =
        [
            ("VR3-CONCORDANT-PENDING-REVIEW", [Make(1, 1e-5), Make(1, 60, "peak-time"), Make(1, 0.5, decisive: false)]),
            ("VR3-BOUNDED-PENDING-REVIEW", [Make(1, 1e-4), Make(60, 1e-6)]), ("VR3-MODEL-DISCREPANCY", [Make(1, 1e-4), Make(60, 1e-4)]),
            ("VR3-MODEL-DISCREPANCY", [Make(1, 2e-3), Make(60, 1e-6)]), ("VR3-MODEL-DISCREPANCY", [Make(1, 301, "peak-time"), Make(60, 1, "peak-time")]),
            ("VR3-MODEL-DISCREPANCY", [Make(1, double.NaN)]),
        ];
        foreach (var item in cases)
        {
            Require(Decide(item.Rows, 0, 34_000, true) == item.Expected, "Judge fixture " + item.Expected);
        }

        Require(Decide([], 1e-8, 34_000, true) == "VR3-REFERENCE-GAP" && Decide([], 0, 32_000, true) == "VR3-REFERENCE-GAP" && Decide([], 0, 34_000, false) == "VR3-MODEL-DISCREPANCY", "Judge fixture references");
        return $"PASS-VR3-FIXTURES references agree within {disagreement:G3}; reference peak {peak / 3600:F4} h; {cases.Length + 3} judge cases; solver not used";
    }

    private static string Decide(Row[] rows, double disagreement, double peak, bool repeated)
    {
        if (!(disagreement <= 1e-9) || peak is not (>= 9 * 3600 and <= 11 * 3600))
        {
            return "VR3-REFERENCE-GAP";
        }

        Row[] beyond = [.. rows.Where(r => r.Decisive && !r.Within(1e-5, 60))];
        bool bounded = beyond.All(r => r.Within(1e-3, 300) && rows.Any(o => o.StepSeconds != r.StepSeconds && (o.Part, o.Case, o.Hours, o.Quantity) == (r.Part, r.Case, r.Hours, r.Quantity) && o.Within(1e-5, 60)));
        return !repeated ? "VR3-MODEL-DISCREPANCY" : beyond.Length == 0 ? "VR3-CONCORDANT-PENDING-REVIEW" : bounded ? "VR3-BOUNDED-PENDING-REVIEW" : "VR3-MODEL-DISCREPANCY";
    }

    /// <summary>Flux at which xenon disappears as fast as iodine, moved by the given difference of rates.</summary>
    private static double Level(Rates r, double gap) => (r.IodineDecay - r.XenonDecay + gap) / r.Burnup;

    private static IEnumerable<double> SignedGaps => Gaps.SelectMany(g => g == 0 ? [0.0] : new[] { g, -g });

    private static (double Disagreement, double Peak) References()
    {
        Rates p = Rates.Published;
        (double, double) full = p.Equilibrium;
        double worst = 0;
        void Check((double Iodine, double Xenon) start, double level, double[] hours, (double Iodine, double Xenon) scale)
        {
            foreach (double hour in hours)
            {
                (double i, double x) = Reference.Closed(p, start, level, hour * 3600);
                (double j, double y) = Reference.Integrated(p, start, level, hour * 3600);
                worst = Math.Max(worst, Math.Max(Math.Abs(i - j) / (scale.Iodine == 0 ? i : scale.Iodine), Math.Abs(x - y) / (scale.Xenon == 0 ? x : scale.Xenon)));
            }
        }

        Check(full, 0, ShutdownHours, (0, 0));
        Check((0, 0), 1, PowerHours, full);
        Check(full, 0.5, PowerHours, (0, 0));
        foreach (double gap in SignedGaps)
        {
            Check(full, Level(p, gap), LowPowerHours, (0, 0));
        }

        return (worst, Reference.Peak(p));
    }

    private static Row[] Measured()
    {
        Rates p = Rates.Published, m = Rates.Training;
        (double, double) full = p.Equilibrium;
        List<Func<Row[]>> work =
        [
            () => Follow("A", "shutdown", p, full, 0, 60, ShutdownHours, false, true, true),
            () => Follow("B", "shutdown", p, full, 0, 0.01, ShutdownHours, false, true, true),
            () => Follow("B", "shutdown", p, full, 0, 1, ShutdownHours, false, true, true),
            () => Follow("B", "shutdown", p, full, 0, 3600, ShutdownHours, false, false, true),
        ];
        foreach (double step in new[] { 1.0, 60 })
        {
            work.Add(() => Follow("C", "from zero", p, (0, 0), 1, step, PowerHours, true, false, true));
            work.Add(() => Follow("C", "100% to 50%", p, full, 0.5, step, PowerHours, false, false, true));
        }

        foreach (double gap in SignedGaps)
        {
            foreach (double step in new[] { 0.01, 1, 60 })
            {
                work.Add(() => Follow("D", $"gap {gap:G3}", p, full, Level(p, gap), step, LowPowerHours, false, false, true));
            }

            foreach (double step in new[] { 0.01, 1 })
            {
                work.Add(() => Follow("E", $"training gap {gap:G3}", m, m.Equilibrium, Level(m, gap), step, [60 / 3600.0, 600 / 3600.0], false, false, false));
            }
        }

        Row[][] rows = new Row[work.Count][];
        Parallel.For(0, work.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i => rows[i] = work[i]());
        return [.. rows.SelectMany(r => r)];
    }

    /// <summary>Advances the solver with one step length, shortened only to land on the compared times.</summary>
    private static Row[] Follow(string part, string name, Rates r, (double Iodine, double Xenon) start, double level, double step, double[] hours, bool scaled, bool peak, bool decisive)
    {
        Power full = Power.FromMegawatts(100);
        IodineXenonDefinition definition = new("vr3", full, PoisonProductionRate.FromRelativePerSecond(r.IodineSource), PoisonProductionRate.FromRelativePerSecond(r.XenonSource),
            DecayConstant.FromPerSecond(r.IodineDecay), DecayConstant.FromPerSecond(r.XenonDecay), XenonBurnupCoefficient.FromPerSecondPerRelativeNeutronPopulation(r.Burnup), XenonReactivityCoefficient.FromPcmPerRelativeInventory(-1));
        IodineXenonSolver solver = new(definition);
        Power power = Power.FromMegawatts(100 * level);
        NeutronPopulation neutrons = NeutronPopulation.FromRelative(level);
        IodineXenonState Advance(IodineXenonState s, long ticks) => solver.Step(s, power, neutrons, TimeSpan.FromTicks(ticks)).State;

        IodineXenonState state = start == r.Equilibrium ? IodineXenonState.CreateEquilibrium(definition, full, NeutronPopulation.FromRelative(1))
            : new(IodineInventory.FromRelative(start.Iodine), XenonInventory.FromRelative(start.Xenon));
        IodineXenonState bracket = state;
        long now = 0, stride = (long)Math.Round(step * TimeSpan.TicksPerSecond), bracketTime = 0, bestTime = 0;
        double best = state.Xenon.Relative;
        List<Row> rows = [];
        foreach (double hour in hours)
        {
            long target = (long)Math.Round(hour * TimeSpan.TicksPerHour);
            while (now < target)
            {
                long ticks = Math.Min(stride, target - now);
                IodineXenonState next = Advance(state, ticks);
                if (next.Xenon.Relative > best)
                {
                    (best, bestTime, bracket, bracketTime) = (next.Xenon.Relative, now + ticks, state, now);
                }

                (state, now) = (next, now + ticks);
            }

            (double iodine, double xenon) = Reference.Closed(r, start, level, now / (double)TimeSpan.TicksPerSecond);
            (double Iodine, double Xenon) scale = scaled ? r.Equilibrium : (iodine, xenon);
            rows.Add(new(part, name, step, hour, "iodine", iodine, state.Iodine.Relative, Math.Abs(state.Iodine.Relative - iodine) / scale.Iodine, decisive));
            rows.Add(new(part, name, step, hour, "xenon", xenon, state.Xenon.Relative, Math.Abs(state.Xenon.Relative - xenon) / scale.Xenon, decisive));
        }

        if (peak)
        {
            if (step > 1)
            {
                // One-second refinement between the steps on either side of the largest value.
                IodineXenonState fine = bracket;
                for (long t = bracketTime + TimeSpan.TicksPerSecond; t <= bracketTime + (2 * stride); t += TimeSpan.TicksPerSecond)
                {
                    fine = Advance(fine, TimeSpan.TicksPerSecond);
                    if (fine.Xenon.Relative > best)
                    {
                        (best, bestTime) = (fine.Xenon.Relative, t);
                    }
                }
            }

            double time = Reference.Peak(r), height = Reference.Closed(r, start, level, time).Xenon, found = bestTime / (double)TimeSpan.TicksPerSecond;
            rows.Add(new(part, name, step, time / 3600, "peak-time", time, found, Math.Abs(found - time), decisive));
            rows.Add(new(part, name, step, time / 3600, "peak-xenon", height, best, Math.Abs(best - height) / height, decisive));
        }

        return [.. rows];
    }

    private (JsonElement Analysis, byte[] Rows) Judge()
    {
        Row[] rows = Measured();
        bool repeated = rows.SequenceEqual(Measured());
        (double disagreement, double peak) = References();
        bool absent = !Encoding.UTF8.GetString(evidence.Read(Factories)).Contains("Xenon", StringComparison.OrdinalIgnoreCase);
        byte[] csv = Encoding.UTF8.GetBytes("part,case,step_s,hours,quantity,reference,actual,error,decisive\n" + string.Concat(rows.Select(r => $"{r.Part},{r.Case},{r.StepSeconds:R},{r.Hours:R},{r.Quantity},{r.Reference:R},{r.Actual:R},{r.Error:R},{r.Decisive}\n")));
        JsonElement analysis = new
        {
            outcome = Decide(rows, disagreement, peak, repeated),
            references_disagreement = disagreement,
            reference_peak_hours = peak / 3600,
            repeated_identical = repeated,
            rows = rows.Length,
            rows_sha256 = Digest(csv),
            beyond_concordant = rows.Count(r => r.Decisive && !r.Within(1e-5, 60)),
            beyond_bounded = rows.Count(r => r.Decisive && !r.Within(1e-3, 300)),
            summary = rows.GroupBy(r => (r.Part, r.Case, r.StepSeconds, Kind: r.Quantity == "peak-time" ? "peak-time s" : "relative")).Select(g => g.MaxBy(r => r.Error)!)
                .Select(w => new { part = w.Part, @case = w.Case, step_s = w.StepSeconds, quantity = w.Quantity, hours = w.Hours, maximum_error = w.Error, reference = w.Reference, actual = w.Actual, decisive = w.Decisive }).ToArray(),
            xenon_absent_from_exact_v9_and_candidate_factory = absent,
            training_to_published_decay = new { iodine = Rates.Training.IodineDecay / Rates.Published.IodineDecay, xenon = Rates.Training.XenonDecay / Rates.Published.XenonDecay },
            plant_steps = 0,
            production_default_changed = false,
        }.ToElement();
        return (analysis, csv);
    }

    private static string Summary(JsonElement a) =>
        string.Join('\n', a.Items("summary").Select(s => $"{s.Text("part")} {(s.Flag("decisive") ? "decisive" : "reported")} {s.Text("case"),-24} step {s.Number("step_s"),-6:G5} max error {s.Number("maximum_error"),-10:G3} {s.Text("quantity"),-11} at {s.Number("hours"):F3}{Hour}: reference {s.Number("reference"):G10}, solver {s.Number("actual"):G10}"))
        + $"\nreferences agree within {a.Number("references_disagreement"):G3}; reference peak {a.Number("reference_peak_hours"):F4} h; repeated identical={a.Flag("repeated_identical")}; rows {a.GetProperty("rows")}; beyond 1e-5: {a.GetProperty("beyond_concordant")}; beyond 0.1%: {a.GetProperty("beyond_bounded")}; xenon absent from the sustained-generation factory={a.Flag("xenon_absent_from_exact_v9_and_candidate_factory")}\n{a.Text("outcome")}";

    private string WriteContract()
    {
        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.Authenticate(Predecessor);
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Policy,
            unchanged_baseline = evidence.Load($"eng/{Predecessor}-contract.json").GetProperty("unchanged_baseline"),
            implementation_files = Pin([$"eng/contracts/{Id}.md", "eng/contracts/vr3-iodine-xenon-planning82.md", "eng/diagnostics/R3Protocol/Evidence.cs", "eng/diagnostics/R3Protocol/JsonExtensions.cs",
                .. new[] { "Judgement.cs", "Program.cs", "Reference.cs", "Vr3Xenon.csproj" }.Select(f => Folder + f)]),
            frozen_inputs = Pin("eng/contracts/m10/M10_FINAL_VR0_REFERENCE_PROVENANCE_CONTRACT.md", "eng/contracts/r5-vr2-review81.md", $"eng/{Predecessor}-returned.json"),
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
        (JsonElement analysis, byte[] rows) = Judge();
        evidence.WriteNew(RowsPath, rows);
        evidence.WriteNew(AnalysisPath, Json(analysis));
        return fixtures + "\n" + Summary(analysis);
    }

    private string Freeze()
    {
        Authenticate(false);
        byte[] analysis = evidence.Read(AnalysisPath), rows = evidence.Read(RowsPath);
        Same(Parse(analysis), rows);
        using MemoryStream target = new();
        using (GZipStream gzip = new(target, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gzip.Write(rows);
        }

        byte[] packed = target.ToArray();
        evidence.WriteNew($"eng/frozen-evidence/{Id}/analysis.json", analysis);
        evidence.WriteNew($"eng/frozen-evidence/{Id}/rows.csv.gz", packed);
        object Entry(string file, string stored, byte[] data, byte[] bytes) => new { file, stored, bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(bytes) };
        byte[] manifest = Json(new { schema = Id + "-frozen-v1", files = new[] { Entry("analysis.json", "analysis.json", analysis, analysis), Entry("rows.csv", "rows.csv.gz", rows, packed) } });
        evidence.WriteNew($"eng/frozen-evidence/{Id}/manifest.json", manifest);
        evidence.WriteNew($"eng/{Id}-returned.json", Json(new { schema = Id + "-returned-v1", contract_sha256 = Digest(evidence.Read(ContractPath)), manifest_sha256 = Digest(manifest) }));
        return "PASS-FROZEN " + Id;
    }

    private string Review()
    {
        Authenticate(true);
        Dictionary<string, byte[]> frozen = evidence.Frozen(Id);
        JsonElement analysis = Parse(frozen["analysis.json"]);
        Same(analysis, frozen["rows.csv"]);
        return Summary(analysis) + "\noffline review; zero plant steps";
    }

    private void Same(JsonElement analysis, byte[] rows)
    {
        (JsonElement again, byte[] csv) = Judge();
        string? drift = JsonExtensions.Difference(again, analysis);
        Require(drift is null && csv.SequenceEqual(rows), "Analysis drift: " + drift);
    }
}
