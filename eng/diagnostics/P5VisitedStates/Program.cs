using System.Globalization;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using R3Protocol;
using R5Reentry;

// Study, no plant step and no contract: the states of the long legs of campaign 124, one a minute, against IAPWS-IF97, with the measure and the 25% limit of R5.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var frozen = new Evidence(Directory.GetCurrentDirectory()).Frozen("m10-final-campaign124");
Measure measure = new(WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain);
Console.WriteLine($"IF97 self-check {Reference.SelfCheck():G3}");
foreach (string leg in new[] { "five", "six", "cycles" })
{
    var lines = Evidence.ParseLines(frozen[$"run-1/{leg}.jsonl"]);
    Dictionary<int, string> phases = lines.Where(l => l.Text("Kind") == "second" && l.Text("Phase") is not ("start" or "stop")).ToDictionary(l => l.GetProperty("Elapsed").GetInt32(), l => l.Text("Phase"));
    var minutes = lines.Where(l => l.Text("Kind") == "minute").ToArray();
    Row[] rows = [.. measure.Visited(minutes, leg)];
    bool Over(Row r) => r.Fault == "NONFINITE" || (r.Decisive && (r.Fault != "" || !(r.Error <= 0.25)));
    Console.WriteLine($"\n{leg}: minutes {minutes.Length}; rows {rows.Length}; faults {rows.Count(r => r.Fault != "")}; above the R5 limits {rows.Count(Over)}");
    foreach (var group in rows.Where(r => r.Decisive).GroupBy(r => (r.Group, r.Quantity)).Select(g => g.MaxBy(r => double.IsFinite(r.Error) ? r.Error : double.MaxValue)!).OrderByDescending(r => r.Error).Take(5))
    {
        Console.WriteLine($"  worst {group.Group} {group.Quantity}: {group.Error:G4} at {group.Point}");
    }

    foreach (var part in rows.Where(Over).GroupBy(r => (r.Group, r.Quantity, Phase: phases.GetValueOrDefault(int.Parse(r.Point.Split(' ')[1]), "start"))))
    {
        Row worst = part.MaxBy(r => r.Error)!;
        Console.WriteLine($"  {part.Key.Group} {part.Key.Quantity} in {part.Key.Phase}: {part.Count()} states, worst {worst.Error:P1}, IF97 {worst.Reference:F1}, closure {worst.Actual:F1}, largest difference {part.Max(r => Math.Abs(r.Actual - r.Reference)):F1} ({worst.Point})");
    }
}
