using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Trial 26: isolated measurement of the suction mass/energy pair around center 19. Two predictions are frozen before
/// the measurement: the plain sum of the separate columns and the same sum corrected by the resolved suction pressure.
/// </summary>
internal sealed class SuctionPair26
{
    public const string Protocol = "r3-repaired-suction-pair26";
    private const string Parent = "r3-repaired-local-basis20";
    private const string Previous = "r3-repaired-suction-reserve25";
    private const string Plan = "eng/r3-equilibrium-reconstruction-planning1-contract.json";
    private const string ConsoleFolder = "eng/diagnostics/R3LocalBasisObservation";
    private const string Binary = ConsoleFolder + "/bin/Release/net10.0/R3LocalBasisObservation.dll";
    private const string Output = "artifacts/" + Protocol;
    private const double Reference = 1e-6;
    private const double SuctionVolume = 10.0;
    private const int MassIndex = 20;
    private const int EnergyIndex = 21;
    private static readonly double[] EnvelopeWidths = [0.02, 0.2, 0.02, 0.03];
    private static readonly string[] Payloads =
    [
        "00-domain-fixtures.log", "01-predictions.json", "01-requests.json", "02-preexecution.json",
        "03-measurements.jsonl", "04-analysis.json", "execution.log",
    ];

    // Mass and energy fractions added to the center inventories of the suction node.
    private static readonly (string Id, double Mass, double Energy)[] Probes =
    [
        ("pair/5e-07", 5e-7, 5e-7),
        ("pair/1e-06", 1e-6, 1e-6),
        ("pair/2e-06", 2e-6, 2e-6),
        ("mixed/table-branch", 1e-6, 5e-7),
        ("mixed/near-boundary-branch", 1e-6, 2.5e-7),
    ];

    private static readonly object Policy = new
    {
        maximum_recipes = 14,
        maximum_batches = 1,
        maximum_batch_recipes = 14,
        maximum_runtime_steps = 44,
        repeats = 2,
        probes = Probes.Select(p => new { id = p.Id, mass_fraction = p.Mass, energy_fraction = p.Energy }).ToArray(),
        reference_columns = "observation 20 responses at +1e-6 of suction:mass and suction:energy, scaled linearly",
        additive_prediction = "sum of the two separate columns",
        branch_prediction = "additive plus (resolved pressure change minus additive pressure change) times the energy column per pascal",
        relative_prediction_tolerance = 0.1,
        capacity_absolute_tolerance_kg_s = 1e-9,
        envelope_prediction_absolute_tolerance_in_range_units = 0.01,
        envelope_widths = EnvelopeWidths,
        raw_pressure_identity = "exact binary64 equality between offline resolver and measured raw suction state",
        same_phase_and_regime_required = true,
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

    private readonly Evidence evidence;
    private readonly RecordAudit audit;
    private readonly Dictionary<string, JsonElement> parents;
    private readonly JsonElement center;

    public SuctionPair26(Evidence evidence)
    {
        this.evidence = evidence;
        audit = new RecordAudit(evidence.Load(Plan));
        parents = ParseLines(evidence.Frozen(Parent)["03-measurements.jsonl"]).ById();
        center = parents["center/repeat/1"];
    }

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "preexecution" => Preexecute(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        "review" => Review(),
        _ => throw new InvalidDataException("Unknown stage: " + stage),
    };

    private object[] Requests()
    {
        List<(string Id, double[] Coordinates, double[] Operating)> points = [];
        foreach (string name in (string[])["historical", "center"])
        {
            JsonElement parent = parents[name + "/repeat/1"];
            points.Add((name, parent.Numbers("Coordinates"), parent.Numbers("OperatingPointFractions")));
        }

        foreach ((string id, double mass, double energy) in Probes)
        {
            double[] coordinates = center.Numbers("Coordinates");
            coordinates[MassIndex] += mass;
            coordinates[EnergyIndex] += energy;
            points.Add((id, coordinates, center.Numbers("OperatingPointFractions")));
        }

        return points.SelectMany(p => Enumerable.Range(1, 2).Select(repeat => (object)new
        {
            Id = $"{p.Id}/repeat/{repeat}",
            p.Coordinates,
            OperatingPointFractions = p.Operating,
        })).ToArray();
    }

    /// <summary>75 residuals, 81 weighted rows, 15 capacities and 12 envelope values, as changes from the center.</summary>
    private Response Change(JsonElement record) => new(
        Subtract(record.Numbers("Residuals"), center.Numbers("Residuals")),
        Subtract(audit.WeightedVector(record), audit.WeightedVector(center)),
        Subtract(RecordAudit.ReconstructCapacities(record), RecordAudit.ReconstructCapacities(center)),
        Subtract(RecordAudit.EnvelopeVector(record), RecordAudit.EnvelopeVector(center)));

    private object Predictions()
    {
        ResolverProbe resolver = new();
        JsonElement node = Suction(center);
        (double Pressure, string Path) At(double mass, double energy)
        {
            // Center coordinates of suction are zero, so these are the exact products formed by the measurement console.
            double kilograms = node.Number("Mass") * (1 + mass);
            return resolver.Resolve(SuctionVolume / kilograms, node.Number("Energy") * (1 + energy) / kilograms);
        }

        Require(center.Numbers("Coordinates")[MassIndex..(EnergyIndex + 1)].All(v => v == 0), "Suction center is not the historical inventory");
        double origin = node.Number("Pressure");
        Require(At(0, 0).Pressure == origin, "Offline resolver does not reproduce the center");
        double massPressure = At(Reference, 0).Pressure - origin;
        double energyPressure = At(0, Reference).Pressure - origin;
        Response mass = Change(parents["suction:mass/plus/1e-06/repeat/1"]);
        Response energy = Change(parents["suction:energy/plus/1e-06/repeat/1"]);

        object[] probes = Probes.Select(p =>
        {
            double a = p.Mass / Reference;
            double b = p.Energy / Reference;
            (double pressure, string path) = At(p.Mass, p.Energy);
            double change = pressure - origin;
            double excess = change - ((a * massPressure) + (b * energyPressure));
            return (object)new
            {
                id = p.Id,
                resolver_path = path,
                raw_pressure_pa = pressure,
                pressure_change_pa = change,
                additive_pressure_change_pa = change - excess,
                additive = Response.Combine(mass, a, energy, b),
                branch = Response.Combine(mass, a, energy, b + (excess / energyPressure)),
            };
        }).ToArray();
        return new
        {
            center_path = At(0, 0).Path,
            mass_only = new { resolver_path = At(Reference, 0).Path, pressure_change_pa = massPressure },
            energy_only = new { resolver_path = At(0, Reference).Path, pressure_change_pa = energyPressure },
            branch_transition = Transition(At, origin),
            probes,
        };
    }

    /// <summary>Bisects the energy fraction at which the resolver changes branch for a mass fraction of +1e-6.</summary>
    private static object Transition(Func<double, double, (double Pressure, string Path)> at, double origin)
    {
        double low = 0.25 * Reference;
        double high = 0.5 * Reference;
        string lowerPath = at(Reference, low).Path;
        string upperPath = at(Reference, high).Path;
        Require(lowerPath != upperPath, "No branch transition in the declared interval");
        for (int i = 0; i < 200; i++)
        {
            double middle = 0.5 * (low + high);
            if (middle <= low || middle >= high)
            {
                break;
            }

            if (at(Reference, middle).Path == lowerPath)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        double before = at(Reference, low).Pressure - origin;
        double after = at(Reference, high).Pressure - origin;
        return new
        {
            mass_fraction = Reference,
            energy_fraction = high,
            lower_path = lowerPath,
            upper_path = upperPath,
            pressure_change_before_pa = before,
            pressure_change_after_pa = after,
            jump_pa = after - before,
        };
    }

    private JsonElement Analyze(JsonElement[] records)
    {
        JsonElement predictions = Predictions().ToElement();
        Dictionary<string, JsonElement> points = audit.AuditPairs(records, Elements(Requests()), out double energyError);
        foreach (string name in (string[])["historical", "center"])
        {
            string? drift = JsonExtensions.Difference(points[name], parents[name + "/repeat/1"], name, "Id");
            Require(drift is null, "Parent full-record drift: " + drift);
        }

        Dictionary<string, Response> observed = [];
        List<object> probes = [];
        List<bool> additive = [];
        List<bool> branch = [];
        foreach (JsonElement p in predictions.Items("probes"))
        {
            string id = p.Text("id");
            JsonElement record = points[id];
            JsonElement guards = RecordAudit.Guards(record, center);
            if (!RecordAudit.HasResiduals(record))
            {
                probes.Add(new { id, guards });
                additive.Add(false);
                branch.Add(false);
                continue;
            }

            Response change = Change(record);
            observed.Add(id, change);
            double pressure = Suction(record).Number("Pressure");
            bool pressureExact = pressure == p.Number("raw_pressure_pa");
            Judgement plain = Judge(change, Response.Read(p.GetProperty("additive")), guards.Flag("available"));
            Judgement corrected = Judge(change, Response.Read(p.GetProperty("branch")), guards.Flag("available") && pressureExact);
            additive.Add(plain.conforming);
            branch.Add(corrected.conforming);
            probes.Add(new
            {
                id,
                guards,
                raw_pressure_pa = pressure,
                raw_pressure_exact = pressureExact,
                pump_change_kg_s = Enumerable.Range(0, 3).Select(i => change.envelope[(4 * i) + 1]).ToArray(),
                observed_maximum_original = MaximumAbsolute(record.Numbers("Residuals")),
                additive = plain,
                branch = corrected,
            });
        }

        return new
        {
            status = "PASS-REPAIRED-SUCTION-PAIR-26-EVIDENCE",
            recipes = records.Length,
            maximum_runtime_steps = 44,
            exact_repeats = true,
            parent_full_records_identical = true,
            maximum_global_energy_ledger_error_w = energyError,
            probes,
            additive_model_conforming = additive.All(v => v),
            branch_model_conforming = branch.All(v => v),
            trial25_retrospective = Retrospective(observed),
            integrated_search_started = false,
            seed_installed = false,
            r3_passed = false,
            m10_closed = false,
            limits = (string[])
            [
                "Local response of one node around center 19 over three checkpoints; no proposal or integrated search",
                "The branch prediction was formulated after offline resolver evaluations and after trial 25, before these measurements",
                "The trial 25 comparison is retrospective and does not change its frozen rejection",
                "The mixed probes stay on the declared side of the resolver transition; the transition itself is not measured",
            ],
        }.ToElement();
    }

    /// <summary>Replaces the additive suction contribution of trial 25 with the pair measured here.</summary>
    private object[] Retrospective(Dictionary<string, Response> observed)
    {
        Dictionary<string, byte[]> frozen = evidence.Frozen(Previous);
        JsonElement[] steps = Parse(frozen["01-predictions.json"])[1].EnumerateArray().ToArray();
        Dictionary<string, JsonElement> records = ParseLines(frozen["03-measurements.jsonl"]).ById();
        Response mass = Change(parents["suction:mass/plus/1e-06/repeat/1"]);
        Response energy = Change(parents["suction:energy/plus/1e-06/repeat/1"]);
        List<object> result = [];
        foreach ((double fraction, string step, string pair) in new[] { (0.5, "0.5", "pair/5e-07"), (1.0, "1", "pair/1e-06") })
        {
            if (!observed.TryGetValue(pair, out Response? measured))
            {
                continue;
            }

            JsonElement prediction = steps.Single(s => s.Number("step_fraction") == fraction);
            Response change = Change(records[$"proposal/{step}/repeat/1"]);
            Response additive = Response.Combine(mass, fraction, energy, fraction);
            double[] Corrected(string name, Func<Response, double[]> part) =>
                prediction.Numbers(name).Select((v, i) => v + part(measured)[i] - part(additive)[i]).ToArray();
            result.Add(new
            {
                step_fraction = fraction,
                frozen_envelope_error = EnvelopeError(change.envelope, prediction.Numbers("envelope_change")),
                corrected_envelope_error = EnvelopeError(change.envelope, Corrected("envelope_change", r => r.envelope)),
                frozen_original_error = Deviation(change.original, prediction.Numbers("original_change")),
                corrected_original_error = Deviation(change.original, Corrected("original_change", r => r.original)),
            });
        }

        return [.. result];
    }

    private static Judgement Judge(Response observed, Response predicted, bool available)
    {
        double original = Deviation(observed.original, predicted.original);
        double weighted = Deviation(observed.weighted, predicted.weighted);
        double capacity = MaximumAbsolute(Subtract(observed.capacities, predicted.capacities));
        double envelope = EnvelopeError(observed.envelope, predicted.envelope);
        return new Judgement(original, weighted, capacity, envelope, available && original <= 0.1 && weighted <= 0.1 && capacity <= 1e-9 && envelope <= 0.01);
    }

    private static double EnvelopeError(double[] observed, double[] predicted) =>
        Subtract(observed, predicted).Select((v, i) => Math.Abs(v) / EnvelopeWidths[i % 4]).Max();

    private string Fixtures()
    {
        JsonElement[] requests = Elements(Requests());
        Require(requests.Length == 14 && requests.Select(r => r.Text("Id")).Distinct().Count() == 14 && 2 + (3 * 14) == 44, "Budget fixture");
        double[] origin = center.Numbers("Coordinates");
        foreach (JsonElement request in requests.Skip(4))
        {
            double[] shift = Subtract(request.Numbers("Coordinates"), origin);
            Require(shift.Where((_, i) => i is not (MassIndex or EnergyIndex)).All(v => v == 0), "Isolated-direction fixture");
            Require(shift[MassIndex] is >= 5e-7 and <= 2e-6 && shift[EnergyIndex] is >= 2.5e-7 and <= 2e-6, "Amplitude fixture");
        }

        JsonElement predictions = Predictions().ToElement();
        string[] paths = predictions.Items("probes").Select(p => p.Text("resolver_path")).ToArray();
        Require(paths[..4].All(p => p == "C2LiquidTablePrefix") && paths[4] == "C2NearBoundaryLiquidPrefix", "Branch-coverage fixture");
        Response one = new([1], [2], [3], [4]);
        Response sum = Response.Combine(one, 2, one, -1);
        Require(sum.original[0] == 1 && sum.envelope[0] == 4, "Combination fixture");
        Judgement same = Judge(one, one, true);
        Require(same.conforming && !Judge(one, one, false).conforming && !Judge(one, Response.Combine(one, 0.5, one, 0), true).conforming, "Judgement fixture");
        return "PASS-SUCTION-PAIR-26-FIXTURES";
    }

    private string WriteContract()
    {
        string[] implementation =
        [
            "Directory.Build.props", "Directory.Packages.props", $"eng/contracts/{Protocol}.md",
            ConsoleFolder + "/Program.cs", ConsoleFolder + "/R3LocalBasisObservation.csproj",
            .. new[] { "Evidence", "JsonExtensions", "Numerics", "RecordAudit", "ResolverProbe", "SuctionPair26" }
                .Select(name => $"eng/diagnostics/R3Protocol/{name}.cs"),
            "eng/diagnostics/R3Protocol/R3Protocol.csproj",
        ];
        string[] inputs =
        [
            Plan,
            .. new[] { Parent, Previous }.SelectMany(id => new[]
            {
                $"eng/{id}-contract.json", $"eng/{id}-returned.json", $"eng/frozen-evidence/{id}/manifest.json",
            }),
        ];
        object[] Pin(string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.WriteNew($"eng/{Protocol}-contract.json", Json(new
        {
            schema = Protocol + "-v1",
            policy = Policy,
            unchanged_baseline = evidence.Load($"eng/{Previous}-contract.json").GetProperty("unchanged_baseline"),
            output = Output,
            incoming_commit = "unavailable: source archive without git history; identity given by the pinned trees and files",
            implementation_files = Pin(implementation),
            frozen_inputs = Pin(inputs),
        }));
        Authenticate();
        return "PASS-CONTRACT-26-WRITTEN";
    }

    private void Authenticate(bool returned = false)
    {
        JsonElement contract = evidence.Authenticate(Protocol, returned);
        Require(JsonExtensions.Difference(contract.GetProperty("policy"), Policy.ToElement()) is null, "Policy drift");
    }

    private string Preexecute()
    {
        Authenticate();
        Require(!evidence.Exists(Output + "/batch-001") && !evidence.Exists(Output + "/03-measurements.jsonl"), "Existing execution retained");
        Require(evidence.Exists(Binary), "Build the local-basis console first");
        evidence.Write(Output + "/00-domain-fixtures.log", RunConsole("--self-test"));
        byte[] predictions = Json(Predictions());
        byte[] requests = Json(Requests());
        evidence.Write(Output + "/01-predictions.json", predictions);
        byte[] token = Json(new
        {
            status = "PASS-PREEXECUTION",
            contract_sha256 = Digest(evidence.Read($"eng/{Protocol}-contract.json")),
            fixtures = Fixtures(),
            runtime_steps = 0,
            recipes = 14,
            predictions_sha256 = Digest(predictions),
            assemblies = Assemblies(),
            requests_sha256 = Digest(requests),
        });
        foreach (string folder in (string[])[Output, Output + "/batch-001"])
        {
            evidence.Write(folder + "/01-requests.json", requests);
            evidence.Write(folder + "/02-preexecution.json", token);
        }

        return Encoding.UTF8.GetString(RunConsole(evidence.Root, Protocol, "1", "--validate-only")).Trim();
    }

    private string Execute()
    {
        Authenticate();
        Require(!evidence.Exists(Output + "/batch-001/03-measurements.jsonl"), "Existing execution retained");
        VerifyProspectiveInputs(name => evidence.Read(Output + "/" + name));
        evidence.WriteNew(Output + "/execution.log", RunConsole(evidence.Root, Protocol, "1"));
        byte[] measurements = evidence.Read(Output + "/batch-001/03-measurements.jsonl");
        evidence.WriteNew(Output + "/03-measurements.jsonl", measurements);
        JsonElement analysis = Analyze(ParseLines(measurements));
        evidence.WriteNew(Output + "/04-analysis.json", Json(analysis));
        return Summary(analysis);
    }

    private string Freeze()
    {
        Authenticate();
        VerifyProspectiveInputs(name => evidence.Read(Output + "/" + name));
        JsonElement analysis = Parse(evidence.Read(Output + "/04-analysis.json"));
        string? drift = JsonExtensions.Difference(Analyze(ParseLines(evidence.Read(Output + "/03-measurements.jsonl"))), analysis);
        Require(drift is null, "Analysis drift: " + drift);
        string folder = "eng/frozen-evidence/" + Protocol;
        List<object> files = [];
        foreach (string name in Payloads)
        {
            byte[] data = evidence.Read(Output + "/" + name);
            bool compress = name.EndsWith(".jsonl", StringComparison.Ordinal);
            string storedName = compress ? name + ".gz" : name;
            byte[] stored = compress ? Compress(data) : data;
            evidence.WriteNew(folder + "/" + storedName, stored);
            files.Add(new { file = name, stored = storedName, bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(stored) });
        }

        byte[] manifest = Json(new { schema = Protocol + "-frozen-v1", files });
        evidence.WriteNew(folder + "/manifest.json", manifest);
        evidence.WriteNew($"eng/{Protocol}-returned.json", Json(new
        {
            schema = Protocol + "-returned-v1",
            contract_sha256 = Digest(evidence.Read($"eng/{Protocol}-contract.json")),
            manifest_sha256 = Digest(manifest),
        }));
        return "PASS-FROZEN-SUCTION-PAIR-26";
    }

    private string Review()
    {
        Authenticate(returned: true);
        Dictionary<string, byte[]> frozen = evidence.Frozen(Protocol);
        VerifyProspectiveInputs(name => frozen[name]);
        JsonElement analysis = Parse(frozen["04-analysis.json"]);
        string? drift = JsonExtensions.Difference(Analyze(ParseLines(frozen["03-measurements.jsonl"])), analysis);
        Require(drift is null, "Frozen analysis drift: " + drift);
        return Summary(analysis) + "\noffline review; zero runtime steps";
    }

    private void VerifyProspectiveInputs(Func<string, byte[]> read)
    {
        Require(JsonExtensions.Difference(Parse(read("01-predictions.json")), Predictions().ToElement()) is null, "Prospective prediction drift");
        Require(JsonExtensions.Difference(Parse(read("01-requests.json")), Requests().ToElement()) is null, "Prospective request drift");
    }

    private object[] Assemblies() =>
        Directory.GetFiles(Path.GetDirectoryName(Path.Combine(evidence.Root, Binary))!, "*.dll")
            .Order(StringComparer.Ordinal)
            .Select(path => (object)new { file = Path.GetFileName(path), sha256 = Digest(File.ReadAllBytes(path)) })
            .ToArray();

    private byte[] RunConsole(params string[] arguments)
    {
        ProcessStartInfo start = new("dotnet") { WorkingDirectory = evidence.Root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in (string[])[Path.Combine(evidence.Root, Binary), .. arguments])
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Require(process.ExitCode == 0, "Measurement console failed: " + errors.Result);
        return Encoding.UTF8.GetBytes(output);
    }

    private static JsonElement Suction(JsonElement record) => record.Items("Raw").First(n => n.Text("Id") == "suction");

    private static JsonElement[] Elements(object[] values) => values.ToElement().EnumerateArray().ToArray();

    private static byte[] Compress(byte[] data)
    {
        using MemoryStream target = new();
        using (GZipStream gzip = new(target, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(data);
        }

        return target.ToArray();
    }

    private static string Summary(JsonElement analysis)
    {
        StringBuilder text = new();
        foreach (JsonElement p in analysis.Items("probes"))
        {
            text.Append(p.Text("id")).Append(' ');
            text.AppendLine(!p.TryGetProperty("branch", out JsonElement branch)
                ? "REJECTED"
                : $"available={p.GetProperty("guards").Flag("available")} pressure-exact={p.Flag("raw_pressure_exact")} "
                    + $"envelope-error additive={100 * p.GetProperty("additive").Number("envelope_error"):F3}% branch={100 * branch.Number("envelope_error"):F3}% "
                    + $"original-error additive={p.GetProperty("additive").Number("original_error"):E2} branch={branch.Number("original_error"):E2}");
        }

        foreach (JsonElement r in analysis.Items("trial25_retrospective"))
        {
            text.AppendLine($"trial25 step={r.Number("step_fraction")} envelope-error frozen={100 * r.Number("frozen_envelope_error"):F3}% corrected={100 * r.Number("corrected_envelope_error"):F3}%");
        }

        text.AppendLine($"additive-model-conforming={analysis.Flag("additive_model_conforming")} branch-model-conforming={analysis.Flag("branch_model_conforming")}");
        return text.Append(analysis.Text("status")).ToString();
    }

    // Lower-case names are the serialized evidence schema.
    private sealed record Judgement(double original_error, double weighted_error, double capacity_error_kg_s, double envelope_error, bool conforming);

    private sealed record Response(double[] original, double[] weighted, double[] capacities, double[] envelope)
    {
        public static Response Combine(Response left, double a, Response right, double b)
        {
            double[] Sum(double[] x, double[] y) => x.Zip(y, (u, v) => (a * u) + (b * v)).ToArray();
            return new Response(
                Sum(left.original, right.original),
                Sum(left.weighted, right.weighted),
                Sum(left.capacities, right.capacities),
                Sum(left.envelope, right.envelope));
        }

        public static Response Read(JsonElement element) => new(
            element.Numbers("original"), element.Numbers("weighted"), element.Numbers("capacities"), element.Numbers("envelope"));
    }
}
