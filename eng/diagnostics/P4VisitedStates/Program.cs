using System.Globalization;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using R3Protocol;
using R5Reentry;

// Study, no plant step and no contract: the states of a P4 trial (113 unless another is named) against IAPWS-IF97, with the measure and the 25% limit of R5 111.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string trial = args.Length == 1 ? args[0] : "p4-load-manoeuvre113";
Evidence evidence = new(Directory.GetCurrentDirectory());
var minutes = Evidence.ParseLines(evidence.Frozen(trial)["run-1/manoeuvre.jsonl"]).Where(l => l.Text("Kind") == "minute").ToArray();
Row[] rows = [.. new Measure(WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain).Visited(minutes, "5-6-5 MWe")];
foreach (var group in rows.GroupBy(r => (r.Group, r.Quantity, r.Decisive)))
{
    Row worst = group.MaxBy(r => double.IsFinite(r.Error) ? r.Error : double.MaxValue)!;
    Console.WriteLine($"{group.Key.Group} {group.Key.Quantity} {(group.Key.Decisive ? "decisive" : "reported")} rows {group.Count()} max {worst.Error:G4} at {worst.Point}");
}

Console.WriteLine($"minutes {minutes.Length}; rows {rows.Length}; faults {rows.Count(r => r.Fault != "")}; blocking {rows.Count(r => r.Fault == "NONFINITE" || (r.Decisive && (r.Fault != "" || !(r.Error <= 0.25))))}; IF97 self-check {Reference.SelfCheck():G3}");
foreach (Row r in rows.Where(r => r.Group.StartsWith("hotwell") && r.Quantity == "pressure").OrderByDescending(r => r.Error).Take(14).Concat(rows.Where(r => r.Decisive && r.Error > 0.02 && !r.Group.StartsWith("hotwell"))))
{
    Console.WriteLine($"  {r.Group} {r.Quantity} {r.Point}: IF97 {r.Reference:F1} Pa, closure {r.Actual:F1} Pa, difference {r.Actual - r.Reference:F1} Pa, {r.Error:P1}");
}

Row[] hotwell = [.. rows.Where(r => r.Group.StartsWith("hotwell") && r.Quantity == "pressure")];
Console.WriteLine($"hotwell rows above 25%: {hotwell.Count(r => r.Error > 0.25)}, above 2%: {hotwell.Count(r => r.Error > 0.02)}; largest absolute difference {hotwell.Max(r => Math.Abs(r.Actual - r.Reference)):F1} Pa");

// The difference over time, with the pressure at the other end of the condensate pump.
Console.WriteLine("second  IF97 Pa  closure Pa  difference Pa  next node Pa");
foreach (var minute in minutes.Where(m => m.GetProperty("Elapsed").GetInt32() is var t && (t % 600 == 0 || t is >= 7080 and <= 7860)))
{
    int t = minute.GetProperty("Elapsed").GetInt32();
    Row row = hotwell.Single(r => r.Point == $"5-6-5 MWe {t} s hotwell");
    double next = minute.Items("Nodes").Single(n => n.Text("Id") == "feedwater-inventory").Number("PressurePa");
    Console.WriteLine($"{t,6} {row.Reference,9:F0} {row.Actual,9:F0} {row.Actual - row.Reference,9:F0} {next,9:F0}");
}
