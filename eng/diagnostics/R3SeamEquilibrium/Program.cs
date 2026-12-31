using System.Globalization;
using System.Text;
using System.Text.Json;
using R3SeamEquilibrium;
using Harness = NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.R3HFeasibilityHarness;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const int LastStep = 100;
int[] sampled = [-1, 0, 1, 2, 5, 10, 20, 50, 100];
string output = Path.Combine(Harness.Root, "artifacts", "r3-seam-equilibrium71");
switch (args)
{
    case ["search"]:
        Find();
        return 0;
    case ["confirm", "1" or "2" or "3"]:
        Confirm(args[1]);
        return 0;
    case ["judge"]:
        return Judge() ? 0 : 1;
    default:
        Console.Error.WriteLine("Usage: search | confirm <1|2|3> | judge");
        return 2;
}

void Find()
{
    Plant plant = new();
    StringBuilder trace = new();
    void Log(string line)
    {
        Console.WriteLine(line);
        trace.Append(line).Append('\n');
    }

    // The pressures of the previous equilibrium, found again by moving only the energy of the three nodes that repair 70 changed.
    double[] point = [.. OldPoint.Values];
    foreach ((string id, double pascals) in new[] { ("suction", 6413956.272654509), ("hotwell", 20001.22451226026), ("feedwater-inventory", 20001.547578886697) })
    {
        int node = Array.IndexOf(plant.Ids, id);
        double low = point[(2 * node) + 1] - 1e6, high = point[(2 * node) + 1] + 1e6;
        for (int i = 0; i < 200; i++)
        {
            double middle = 0.5 * (low + high);
            (low, high) = plant.Pressure(node, point[2 * node], middle) < pascals ? (middle, high) : (low, middle);
        }

        point[(2 * node) + 1] = high;
    }

    Search first = new(plant, [1], Log);
    Log($"previous point: maximum {Search.Maximum(first.Residuals(OldPoint.Values, false)):G6}; same pressures: maximum {Search.Maximum(first.Residuals(point, true)):G6}");
    foreach (double step in new[] { 1e-7, 1e-6, 1e-7, 1e-8 })
    {
        point = first.Run(point, step, 8);
    }

    point = first.Polish(point, 20, 1_000, 1, 0.5);
    Search window = new(plant, [.. sampled.Where(s => s > 0)], Log);
    for (int seed = 2; seed < 8; seed++)
    {
        point = window.Polish(point, 12, 1_200, seed, 0.5);
    }

    Directory.CreateDirectory(output);
    var nodes = plant.Seeds(Point.From(point)).Select(s => new
    {
        Id = s.NodeId, Mass = s.MassKilograms, Energy = s.InternalEnergyJoules, Pressure = s.PreviousPressurePascals, Temperature = s.PreviousTemperatureKelvins,
        Phase = s.PreviousPhase.ToString(), Quality = s.PreviousVaporQualityFraction,
    });
    Write("point.json", JsonSerializer.Serialize(new { Operating = point[24..], Nodes = nodes }, new JsonSerializerOptions { WriteIndented = true, NewLine = "\n" }) + "\n");
    Write("search.log", trace.ToString());
}

void Confirm(string run)
{
    using JsonDocument file = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "point.json")));
    Point point = new(
        [.. file.RootElement.GetProperty("Nodes").EnumerateArray().SelectMany(n => new[] { n.GetProperty("Mass").GetDouble(), n.GetProperty("Energy").GetDouble() })],
        [.. file.RootElement.GetProperty("Operating").EnumerateArray().Select(v => v.GetDouble())]);
    int step = -1;
    StringBuilder rows = new();
    foreach (Checkpoint checkpoint in new Plant().Run(point, LastStep))
    {
        var o = checkpoint.Observation;
        rows.Append(JsonSerializer.Serialize(new
        {
            Step = step++, o.Healthy, o.InEnvelope, o.ElectricalMwe, o.PumpKgS, o.DrumLevel, o.Governor, o.ScaledResiduals, checkpoint.SolidsWatts, o.Nodes, StateSha256 = Harness.Hash(o.StateJson),
        })).Append('\n');
    }

    Write($"run-{run}.jsonl", rows.ToString());
    Console.WriteLine($"run {run}: {step + 1} checkpoints");
}

bool Judge()
{
    byte[][] runs = [.. Enumerable.Range(1, 3).Select(n => File.ReadAllBytes(Path.Combine(output, $"run-{n}.jsonl")))];
    bool identical = runs.All(r => r.SequenceEqual(runs[0]));
    JsonElement[] rows = [.. Encoding.UTF8.GetString(runs[0]).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonDocument.Parse(l).RootElement)];
    bool complete = rows.Select(r => r.GetProperty("Step").GetInt32()).SequenceEqual(Enumerable.Range(-1, LastStep + 2));
    double Largest(JsonElement row, string name) => row.GetProperty(name).EnumerateArray().Max(v => Math.Abs(v.GetDouble()));
    double decided = rows.Where(r => sampled.Contains(r.GetProperty("Step").GetInt32())).Max(r => Largest(r, "ScaledResiduals"));
    double every = rows.Max(r => Largest(r, "ScaledResiduals")), solids = rows.Skip(1).Max(r => Largest(r, "SolidsWatts"));
    bool healthy = rows.All(r => r.GetProperty("Healthy").GetBoolean()), ranges = rows.All(r => r.GetProperty("InEnvelope").GetBoolean());
    string Range(string name, string format) => $"{rows.Min(r => r.GetProperty(name).GetDouble()).ToString(format)}..{rows.Max(r => r.GetProperty(name).GetDouble()).ToString(format)}";
    bool pass = identical && complete && healthy && ranges && decided <= 1 && solids <= 2;
    string text = $"three processes identical={identical}; checkpoints {rows.Length} complete={complete}; healthy={healthy}; official ranges={ranges}\n"
        + $"maximum residual at the deciding checkpoints {decided:G6} (limit 1); at every step {every:G6}; solids {solids:G4} W (limit 2)\n"
        + $"MWe {Range("ElectricalMwe", "F7")}; pump {Range("PumpKgS", "F5")} kg/s; level {Range("DrumLevel", "F7")}; governor {Range("Governor", "F6")} %\n"
        + (pass ? "CANDIDATE-CONFIRMED-100-STEPS" : "CANDIDATE-NOT-QUALIFIED") + "\n";
    Console.Write(text);
    Write("result.txt", text);
    return pass;
}

void Write(string name, string text) => File.WriteAllText(Path.Combine(output, name), text, new UTF8Encoding(false));
