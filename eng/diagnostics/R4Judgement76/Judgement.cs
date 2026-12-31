using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using R3Protocol;
using R4Materiality;
using R4ThirdRun;
using static R3Protocol.Evidence;

namespace R4Judgement76;

/// <summary>The unchanged judge of trial 74 on its frozen records, with the IF97 mixture search extended to the saturation boundary.</summary>
internal sealed class Judgement(Evidence evidence)
{
    private const string Id = "r4-materiality-judgement76";
    private const string Trial = "r4-materiality-recheck74";
    private const string Calibrated = "r4-materiality-calibration63";
    private const string Folder = "eng/diagnostics/R4Judgement76/";
    private const string Original = "tests/NuclearReactorSimulator.Simulation.Tests/Physics/Fluids/Reference/IapwsIf97Reference.cs";
    private const string ContractPath = $"eng/{Id}-contract.json";
    private const string AnalysisPath = $"artifacts/{Id}/analysis.json";

    /// <summary>The independent solutions of diagnosis 75, all for the suction node during the load rise.</summary>
    private static readonly (long Step, double Pascals)[] Independent = [(8787, 6410444.398), (92787, 6356145.924), (98787, 6371377.278), (104787, 6386193.382), (110787, 6400557.247)];

    private static object Policy => new
    {
        change = "IF97 mixture search continues from the last valid scan point to the saturation boundary",
        bands_windows_outcomes = "those of trial 64",
        resolved_states = "identical phase and binary64 pressure",
        calibration = "analysis identical to the frozen calibration 63",
        missing_states = Independent.Select(i => new { step = i.Step, pascals = i.Pascals }).ToArray(),
        missing_state_tolerance_pa = 1.0,
        plant_steps = 0,
        attempts = 1,
        decided_after_measurement = true,
        r4_passed_before_review = false,
    };

    public string Run(string stage) => stage switch
    {
        "fixtures" => Fixtures(),
        "contract" => WriteContract(),
        "execute" => Execute(),
        "freeze" => Freeze(),
        _ => Review(),
    };

    private string Fixtures()
    {
        string copy = Encoding.UTF8.GetString(evidence.Read(Folder + "IapwsIf97Reference.cs"));
        string stripped = Regex.Replace(copy, @"[ ]*// <judgement76>.*?// </judgement76>\r?\n", "", RegexOptions.Singleline);
        Require(copy != stripped && stripped == Encoding.UTF8.GetString(evidence.Read(Original)), "The copy differs from the original beyond the marked lines");

        int cases = 0, missed = 0;
        double worst = 0;
        for (double kelvins = 290.03; kelvins < 620; kelvins += 3.37)
        {
            double pressure = IapwsIf97Reference.SaturationPressureMegapascals(kelvins);
            IapwsReferenceState f = IapwsIf97Reference.Region1(kelvins, pressure), g = IapwsIf97Reference.Region2(kelvins, pressure);
            foreach (double quality in (double[])[1e-8, 1e-7, 1e-6, 1e-5, 1e-4, 1e-3, 0.5])
            {
                double volume = f.SpecificVolumeCubicMetresPerKilogram + (quality * (g.SpecificVolumeCubicMetresPerKilogram - f.SpecificVolumeCubicMetresPerKilogram));
                double energy = f.SpecificInternalEnergyJoulesPerKilogram + (quality * (g.SpecificInternalEnergyJoulesPerKilogram - f.SpecificInternalEnergyJoulesPerKilogram));
                bool before = With(false, () => IapwsIf97Reference.TryResolveSaturatedMixtureFromSpecificVolumeAndInternalEnergy(volume, energy, out _));
                IapwsInverseReferenceState state = default;
                Require(With(true, () => IapwsIf97Reference.TryResolveSaturatedMixtureFromSpecificVolumeAndInternalEnergy(volume, energy, out state)), $"Unresolved fixture at {kelvins} K, quality {quality}");
                cases++;
                missed += before ? 0 : 1;
                worst = Math.Max(worst, Math.Abs(state.PressureMegapascals - pressure) * 1e6);
            }
        }

        Require(missed > 0 && worst <= 1, $"Fixtures: missed before {missed}, largest error {worst} Pa");
        return $"PASS-JUDGEMENT-76-FIXTURES copy equals original outside the marked lines; {cases} known mixtures, {missed} missed by the original search, 0 now, largest error {worst:G3} Pa";
    }

    private string WriteContract()
    {
        object[] Pin(params string[] paths) => paths.Select(path => (object)new { path, sha256 = Digest(evidence.Read(path)) }).ToArray();
        evidence.Authenticate(Trial);
        evidence.WriteNew(ContractPath, Json(new
        {
            schema = Id + "-v1",
            policy = Policy,
            unchanged_baseline = evidence.Load($"eng/{Trial}-contract.json").GetProperty("unchanged_baseline"),
            implementation_files = Pin([$"eng/contracts/{Id}.md", .. new[] { "IapwsIf97Reference.cs", "Judgement.cs", "Program.cs", "R4Judgement76.csproj" }.Select(f => Folder + f)]),
            frozen_inputs = Pin($"eng/{Trial}-contract.json", $"eng/{Trial}-returned.json", $"eng/{Calibrated}-returned.json", "eng/frozen-evidence/r4-reference-gap75/result.txt"),
        }));
        Authenticate(false);
        return "PASS-CONTRACT-WRITTEN " + Id;
    }

    private void Authenticate(bool returned)
    {
        Require(JsonExtensions.Difference(evidence.Authenticate(Id, returned).GetProperty("policy"), Policy.ToElement()) is null, "Policy drift");
        evidence.Authenticate(Trial);
    }

    private string Execute()
    {
        Authenticate(false);
        Require(!evidence.Exists(AnalysisPath), "Existing execution retained");
        string fixtures = Fixtures();
        JsonElement analysis = Judge();
        evidence.WriteNew(AnalysisPath, Json(analysis));
        return fixtures + "\n" + Summary(analysis);
    }

    private JsonElement Judge()
    {
        Dictionary<string, byte[]> trial = evidence.Frozen(Trial), exact = evidence.Frozen(Calibrated);
        ThirdRun subject = new();
        Calibration calibration = new(evidence);
        JsonElement recorded = Parse(trial["06-analysis.json"]);
        string? replay = JsonExtensions.Difference(With(false, () => subject.Judge(name => trial[name])), recorded);
        string? calibrated = JsonExtensions.Difference(With(true, () => calibration.Judge(name => exact[name])), Parse(exact["06-analysis.json"]));
        JsonElement judged = With(true, () => subject.Judge(name => trial[name]));

        int same = 0, changed = 0, unresolved = 0;
        List<object> filled = [];
        List<bool> agree = [];
        foreach ((string probe, byte[] data) in new[] { ("candidate background", trial["run-1/candidate-background.jsonl"]), ("candidate load", trial["run-1/candidate-load.jsonl"]),
            ("exact-v9 background", exact["run-1/exact-v9-background.jsonl"]), ("exact-v9 load", exact["run-1/exact-v9-load.jsonl"]) })
        {
            JsonElement[] minutes = new Trajectory(data).Minutes;
            foreach ((NodeResult before, NodeResult after) in With(false, () => Materiality.Compare(probe, minutes).Nodes).Zip(With(true, () => Materiality.Compare(probe, minutes).Nodes)))
            {
                if (before.Resolved)
                {
                    bool equal = before == after;
                    same += equal ? 1 : 0;
                    changed += equal ? 0 : 1;
                    continue;
                }

                unresolved += after.Resolved ? 0 : 1;
                double pascals = after.ReferencePressure * 1e6;
                agree.Add(after.Resolved && probe == "candidate load" && after.Node == "suction" && Independent.Any(i => i.Step == after.Step && Math.Abs(i.Pascals - pascals) <= 1));
                filled.Add(new { probe, step = after.Step, node = after.Node, phase = after.ReferencePhase, if97_pascals = after.Resolved ? pascals : (double?)null, plant_pascals = after.Pressure });
            }
        }

        bool valid = replay is null && calibrated is null && changed == 0 && unresolved == 0 && agree.Count == Independent.Length && agree.All(a => a);
        return new
        {
            outcome = valid ? judged.Text("outcome") : "R4-JUDGEMENT-INVALID",
            valid,
            original_search_difference = replay,
            calibration_difference = calibrated,
            resolved_states_identical = same,
            resolved_states_changed = changed,
            still_unresolved = unresolved,
            filled_states = filled,
            judged,
            plant_steps = 0,
            r4_passed_before_review = false,
        }.ToElement();
    }

    private static string Summary(JsonElement a) =>
        new ThirdRun().Summary(a.GetProperty("judged")) + "\n" + string.Join('\n', a.Items("filled_states"))
        + $"\nvalid={a.Flag("valid")}; original search difference: {a.GetProperty("original_search_difference")}; calibration difference: {a.GetProperty("calibration_difference")}; resolved states identical {a.GetProperty("resolved_states_identical")}, changed {a.GetProperty("resolved_states_changed")}; still unresolved {a.GetProperty("still_unresolved")}\n{a.Text("outcome")}";

    private string Freeze()
    {
        Authenticate(false);
        byte[] data = evidence.Read(AnalysisPath);
        Same(Parse(data));
        evidence.WriteNew($"eng/frozen-evidence/{Id}/analysis.json", data);
        byte[] manifest = Json(new { schema = Id + "-frozen-v1", files = new[] { new { file = "analysis.json", stored = "analysis.json", bytes = data.Length, sha256 = Digest(data), stored_sha256 = Digest(data) } } });
        evidence.WriteNew($"eng/frozen-evidence/{Id}/manifest.json", manifest);
        evidence.WriteNew($"eng/{Id}-returned.json", Json(new { schema = Id + "-returned-v1", contract_sha256 = Digest(evidence.Read(ContractPath)), manifest_sha256 = Digest(manifest) }));
        return "PASS-FROZEN " + Id;
    }

    private string Review()
    {
        Authenticate(true);
        JsonElement analysis = Parse(evidence.Frozen(Id)["analysis.json"]);
        Same(analysis);
        return Summary(analysis) + "\noffline review; zero runtime steps";
    }

    private void Same(JsonElement analysis)
    {
        string? drift = JsonExtensions.Difference(Judge(), analysis);
        Require(drift is null, "Analysis drift: " + drift);
    }

    private static T With<T>(bool toBoundary, Func<T> action)
    {
        IapwsIf97Reference.SearchToBoundary = toBoundary;
        try
        {
            return action();
        }
        finally
        {
            IapwsIf97Reference.SearchToBoundary = false;
        }
    }
}
