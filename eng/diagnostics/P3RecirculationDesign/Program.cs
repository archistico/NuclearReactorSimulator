using System.Globalization;
using System.Text.Json;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using R3Protocol;
using static R3Protocol.Evidence;

// P3-R2 design 96: a reduced loop, never the plant. Two liquid nodes (suction, pressure) with the C4 closure and explicit 10 ms steps;
// drum pressure and recirculated energy are those recorded by run "same" of contract 92; channel and return are one 50 Pa s2/kg2 resistance.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Evidence evidence = new(Directory.GetCurrentDirectory());
JsonElement[] minutes = [.. ParseLines(evidence.Frozen("p3r1-drift-owner92")["same.jsonl"]).Where(l => l.Text("Kind") == "minute")];
JsonElement Node(int minute, string id) => minutes[minute].Items("Nodes").Single(n => n.Text("Id") == id);
double[] drum = [.. Enumerable.Range(0, 61).Select(i => Node(i, "drum").Number("PressurePa"))];
double[] delivered = new double[61];
for (int i = 1; i < 61; i++)
{
    double[] a = minutes[i - 1].Numbers("Totals"), b = minutes[i].Numbers("Totals");
    delivered[i] = (b[4] - a[4]) / (b[0] - a[0]);
}

delivered[0] = delivered[1];
double[] volumes = [Node(0, "suction").Number("VolumeM3"), Node(0, "pressure").Number("VolumeM3")];
double[] initial = [Node(0, "suction").Number("MassKg"), Node(0, "suction").Number("EnergyJ"), Node(0, "pressure").Number("MassKg"), Node(0, "pressure").Number("EnergyJ")];
double[] recorded = [.. minutes.Select(m => m.GetProperty("Flows").Number("MCP"))];
const double Dt = 0.01, Pump = 50, Loop = 50, Boost = 1e6;
ReferenceConsistentTabulatedInverseResolver c4 = new();

(string Name, string Law, double Value, double Head)[] laws =
[
    ("current", "demand", 0, 0),
    ("resistance 2", "pressure", 2, 0), ("resistance 5", "pressure", 5, 0), ("resistance 10", "pressure", 10, 0), ("resistance 20", "pressure", 20, 0),
    ("resistance 10 + head", "pressure", 10, 1e5), ("resistance 20 + head", "pressure", 20, 2e5),
    ("correction 1e-6", "correction", 1e-6, 0), ("correction 1e-5", "correction", 1e-5, 0), ("correction 1e-4", "correction", 1e-4, 0), ("correction 3e-4", "correction", 3e-4, 0), ("correction 1e-3", "correction", 1e-3, 0),
];
object[] results = new object[laws.Length];
Parallel.For(0, laws.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => results[i] = Simulate(laws[i]));
byte[] output = Json(new { schema = "p3r2-recirculation-design96-v1", results });
const string path = "eng/p3r2-recirculation-design96.json";
if (args is ["write"])
{
    evidence.WriteNew(path, output);
}
else if (args is ["check"])
{
    string? drift = JsonExtensions.Difference(Parse(output), evidence.Load(path));
    Console.WriteLine(drift is null ? "PASS design 96 recomputed" : "FAIL " + drift);
    return drift is null ? 0 : 1;
}

foreach (object result in results)
{
    Console.WriteLine(JsonSerializer.Serialize(result));
}

return 0;

(double P, double Quality) State(double mass, double energy, double volume)
{
    Require(c4.TryResolve(volume / mass, energy / mass, out var s), $"Unresolved {volume / mass} {energy / mass}");
    return (s.PressureMegapascals * 1e6, s.Phase == FluidPhase.SaturatedMixture ? s.VaporQuality!.Value : 0);
}

(double[] Next, double Flow, double Back, double Ps, double Quality) Step(double[] s, double pd, double h, (string Name, string Law, double Value, double Head) law, double boost)
{
    (double ps, double quality) = State(s[0], s[1], volumes[0]);
    (double ph, _) = State(s[2], s[3], volumes[1]);
    double pump = Math.Sqrt(Math.Max(0, ps + boost - ph) / Pump), channel = Math.Sqrt(Math.Max(0, ph - pd) / Loop);
    double back = law.Law switch
    {
        "demand" => pump,
        "pressure" => Math.Sqrt(Math.Max(0, pd + law.Head - ps) / law.Value),
        _ => Math.Max(0, pump + (law.Value * (pd - ps))),
    };
    double hs = (s[1] + (ps * volumes[0])) / s[0], hp = (s[3] + (ph * volumes[1])) / s[2], work = boost * volumes[0] / s[0];
    return ([s[0] + (Dt * (back - pump)), s[1] + (Dt * ((back * h) - (pump * hs))), s[2] + (Dt * (pump - channel)), s[3] + (Dt * ((pump * (hs + work)) - (channel * hp)))], pump, back, ps, quality);
}

object Simulate((string Name, string Law, double Value, double Head) law)
{
    double[] s = [.. initial], flows = new double[61], suction = new double[61], qualities = new double[61];
    double largestMass = 0, largestQuality = 0, reversals = 0, lastChange = 0;
    string? stopped = null;
    int reached = 0;
    for (int step = 0; step <= 360_000; step++)
    {
        double t = step / 6000d;
        int m = Math.Min(59, (int)t);
        double pd = drum[m] + ((t - m) * (drum[m + 1] - drum[m]));
        try
        {
            var next = Step(s, pd, delivered[m + 1], law, Boost);
            if (step % 6000 == 0)
            {
                (flows[step / 6000], suction[step / 6000], qualities[step / 6000]) = (next.Flow, next.Ps, next.Quality);
                reached = step / 6000;
            }

            double change = next.Next[0] - s[0];
            reversals += step > 90_000 && change * lastChange < 0 && Math.Abs(change) > 1e-6 ? 1 : 0;
            lastChange = change;
            largestQuality = step > 90_000 ? Math.Max(largestQuality, next.Quality) : 0;
            s = next.Next;
            largestMass = Math.Max(largestMass, Math.Abs(s[0] - initial[0]));
        }
        catch (InvalidDataException exception)
        {
            stopped = $"minute {t:F2}: {exception.Message}";
            break;
        }
    }

    // Linearised one-step map at the recorded 15 and 60 minute states, from the liquid side: largest growth factor per step.
    double? Growth(int minute)
    {
        double pd = drum[minute], h = delivered[Math.Max(1, minute)];
        double[] at = [Node(minute, "suction").Number("MassKg"), Node(minute, "suction").Number("EnergyJ"), Node(minute, "pressure").Number("MassKg"), Node(minute, "pressure").Number("EnergyJ")];
        if (law.Law == "pressure")
        {
            // Mass that gives the pressure at which link and loop carry the same flow.
            double target = pd + law.Head - (law.Value * (Boost + law.Head) / (Pump + Loop + law.Value)), u = at[1] / at[0], low = at[0] * 0.9, high = at[0] * 1.05;
            for (int k = 0; k < 80; k++)
            {
                double mid = (low + high) / 2;
                (low, high) = State(mid, mid * u, volumes[0]).P < target ? (mid, high) : (low, mid);
            }

            at[0] = high;
            at[1] = high * u;
        }

        double[,] j = new double[4, 4];
        for (int c = 0; c < 4; c++)
        {
            double[] up = [.. at], down = [.. at];
            double d = at[c] * 1e-7;
            up[c] += d;
            down[c] -= d;
            double[] x = Step(up, pd, h, law, Boost).Next, y = Step(down, pd, h, law, Boost).Next;
            for (int r = 0; r < 4; r++)
            {
                j[r, c] = (x[r] - y[r]) / (2 * d) * at[c] / at[r];
            }
        }

        double log = 0;
        for (int k = 0; k < 20; k++)
        {
            double norm = 0;
            foreach (double e in j)
            {
                norm = Math.Max(norm, Math.Abs(e));
            }

            double[,] q = new double[4, 4];
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    for (int n = 0; n < 4; n++)
                    {
                        q[r, c] += j[r, n] * j[n, c] / (norm * norm);
                    }
                }
            }

            log = (2 * log) + (2 * Math.Log(norm));
            j = q;
        }

        return Math.Exp(log / Math.Pow(2, 20));
    }

    return new
    {
        law.Name,
        stopped,
        minutes_reached = reached,
        flow_kg_s = new[] { 0, 5, 15, 30, 60 }.Select(m => flows[m]),
        recorded_kg_s = new[] { 0, 5, 15, 30, 60 }.Select(m => recorded[m]),
        suction_minus_drum_pa = new[] { 0, 5, 15, 30, 60 }.Select(m => m <= reached ? suction[m] - drum[m] : 0),
        largest_quality_after_15_min = largestQuality,
        largest_suction_mass_change_kg = largestMass,
        flow_sign_changes_after_15_min = reversals,
        growth_15_min = Growth(15),
        growth_60_min = Growth(60),
        flow_with_pumps_off_kg_s = law.Law == "pressure" ? Math.Sqrt(law.Head / (Pump + Loop + law.Value)) : 0,
    };
}
