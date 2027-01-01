using System.Diagnostics;
using System.Globalization;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;

// Design study for R6, not a qualification: what a desktop user can do beyond the manoeuvre of P4, on the C4 candidate and on exact-v9.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is ["trace"])
{
    string[] traces = new string[4];
    Parallel.For(0, 4, i => traces[i] = Trace(i % 2 == 0, i < 2));
    Console.WriteLine(string.Join("\n\n", traces));
    return;
}

if (args is ["longpump"])
{
    bool[] scram = [false, true];
    string[] runs = new string[2];
    Parallel.For(0, 2, i => runs[i] = LongPump(scram[i]));
    Console.WriteLine(string.Join("\n\n", runs));
    return;
}

if (args is ["ramp", var rate, var ahead])
{
    Console.WriteLine(Ramp(double.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), double.Parse(ahead, System.Globalization.CultureInfo.InvariantCulture)));
    return;
}

if (args is ["pump"])
{
    Console.WriteLine(PumpStop());
    return;
}

if (args is ["resync"])
{
    // Generator trip at 10 s, load to zero at 60 s, protection reset at 70 s, breaker closed as soon as it is accepted, then +1 MWe at 150 s.
    Plant plant = new(true);
    bool closed = false; double phase = 0;
    for (int second = 0; second < 900; second++)
    {
        if (second == 10) { plant.Send(ControlRoomCommandKind.GeneratorTrip, null, null); }
        if (second == 60) { for (int press = 0; press < 60; press++) { plant.Load(false); } }
        if (second == 70) { plant.Send(ControlRoomCommandKind.ProtectionReset, null, null); }
        if (second >= 80 && !closed) { plant.Send(ControlRoomCommandKind.GeneratorBreakerClose, plant.Breaker, ControlRoomCommandTargetKind.Breaker); }
        if (second == 150) { for (int press = 0; press < 10; press++) { plant.Load(true); } }
        for (int k = 0; k < 100; k++)
        {
            plant.Engine.Step(ControlRoomRunState.Running);
            var c = plant.Control.FullPlant.IntegratedCycle; var n = c.Generators.Single();
            if (closed) { phase = Math.Max(phase, Math.Abs(Math.IEEERemainder(n.FinalElectricalPhaseAngle.Radians - c.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2 * Math.PI))); }
        }
        var full = plant.Control.FullPlant; var g = full.IntegratedCycle.Generators.Single();
        closed |= second > 10 && g.BreakerFinallyClosed;
        if (second is 9 or 59 or 69 or 71 or 79 or 81 or 82 or 85 or 90 or 149 or 151 or 155 || second % 30 == 0)
        {
            Console.WriteLine($"{second,4} s | breaker {g.BreakerFinallyClosed} requested {g.RequestedElectricalPower.Megawatts:F2} delivered {g.ElectricalOutputPower.Megawatts:F3} | {g.FinalElectricalFrequency.Hertz:F3} Hz, worst angle {phase:F2} | thermal {full.ReactorThermalPower.Megawatts:F2} MW, drum {full.CandidatePlant.GetFluidNode("drum").Pressure.Megapascals:F3} MPa, exhaust {full.CandidatePlant.GetFluidNode("exhaust").Pressure.Pascals:F0} Pa | trips {plant.Control.Protection.ReactorScramActive} {plant.Control.Protection.TurbineTripActive} {plant.Control.Protection.GeneratorTripActive} | reactor {plant.Engine.CreateAutomationSnapshot().ObjectiveText}");
        }
    }
    return;
}

if (args is ["unload"])
{
    // Long enough for the whole descent from 5 MWe to zero at 0.2 MWe a minute.
    Plant plant = new(true);
    for (int press = 0; press < 50; press++) { plant.Load(false); }
    try
    {
        for (int second = 1; second <= 1_800; second++)
        {
            for (int k = 0; k < 100; k++) { plant.Engine.Step(ControlRoomRunState.Running); }
            if (second % 60 != 0) { continue; }
            var full = plant.Control.FullPlant; var cycle = full.IntegratedCycle; var g = cycle.Generators.Single(); var drum = cycle.PrimaryCircuit.SteamDrums.Drums.Single();
            Console.WriteLine($"{second,5} s | requested {g.RequestedElectricalPower.Megawatts:F2} delivered {g.ElectricalOutputPower.Megawatts:F3} MWe thermal {full.ReactorThermalPower.Megawatts:F2} MW | angle {Math.IEEERemainder(g.FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2 * Math.PI):F3} rad | drum {full.CandidatePlant.GetFluidNode("drum").Pressure.Megapascals:F3} MPa level {drum.LiquidLevelFraction.Fraction:F3} | exhaust {full.CandidatePlant.GetFluidNode("exhaust").Pressure.Pascals:F0} Pa | pump {cycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond:F1} | trips {plant.Control.Protection.ReactorScramActive} {plant.Control.Protection.TurbineTripActive} {plant.Control.Protection.GeneratorTripActive}");
        }
    }
    catch (Exception exception) { Console.WriteLine($"stopped: {exception.Message}"); }
    return;
}

// "candidate" skips exact-v9, which the candidate-only repairs do not touch.
int subjects = args is ["candidate"] ? 1 : 2;
const int Seconds = 420;
const int WallSeconds = 100;
ControlRoomCommandTargetKind? none = null;
(string Name, Action<Plant, int> Act)[] scenarios =
[
    ("load +1 MWe, desktop mode, reactor untouched", (p, s) => { if (s < p.Presses(1) * 30 && s % 30 == 0) { p.Load(true); } }),
    ("load +1 MWe after HOLD CURRENT OPERATING POINT", (p, s) => { if (s == 0) { p.Hold(); } if (s < p.Presses(1) * 30 && s % 30 == 0) { p.Load(true); } }),
    ("load and reactor to 6 MWe at once", (p, s) => { if (s == 0) { p.Reactor(6); } if (s < p.Presses(1)) { p.Load(true); } }),
    ("LOAD RAISE up to the 10 MWe rating", (p, s) => { if (s < p.Presses(5)) { p.Load(true); } }),
    ("LOAD LOWER down to zero", (p, s) => { if (s < p.Presses(5)) { p.Load(false); } }),
    ("reactor scram", (p, s) => { if (s == 10) { p.Send(ControlRoomCommandKind.ReactorScram, null, none); } }),
    ("turbine trip", (p, s) => { if (s == 10) { p.Send(ControlRoomCommandKind.TurbineTrip, null, none); } }),
    ("generator trip", (p, s) => { if (s == 10) { p.Send(ControlRoomCommandKind.GeneratorTrip, null, none); } }),
    ("breaker opened", (p, s) => { if (s == 10) { p.Send(ControlRoomCommandKind.GeneratorBreakerOpen, p.Breaker, ControlRoomCommandTargetKind.Breaker); } }),
    ("unload, breaker open, scram", (p, s) => { if (s < p.Presses(5)) { p.Load(false); } if (s == 120) { p.Send(ControlRoomCommandKind.GeneratorBreakerOpen, p.Breaker, ControlRoomCommandTargetKind.Breaker); } if (s == 150) { p.Send(ControlRoomCommandKind.ReactorScram, null, none); } }),
    ("main circulation pump stopped", (p, s) => { if (s == 10) { p.Send(ControlRoomCommandKind.MainCirculationPumpStop, p.Pump, ControlRoomCommandTargetKind.Pump); } }),
];
(string Line, int Order)[] lines = new (string, int)[scenarios.Length * subjects];
Parallel.For(0, lines.Length, new ParallelOptions { MaxDegreeOfParallelism = 22 }, i => lines[i] = (Run(scenarios[i / subjects], i % subjects == 0), i));
Console.WriteLine($"{Seconds} s each; a run is cut after {WallSeconds} s of wall time.\n" + string.Join('\n', lines.OrderBy(l => l.Order).Select(l => l.Line)));

// The exhaust steam space after a generator trip, and how fast the plant runs after the main pump stops.
static string Trace(bool candidate, bool trip)
{
    Plant plant = new(candidate);
    List<string> lines = [$"{(candidate ? "C4" : "exact-v9")}, {(trip ? "generator trip at 0 s" : "main pump stopped at 0 s")}"];
    plant.Send(trip ? ControlRoomCommandKind.GeneratorTrip : ControlRoomCommandKind.MainCirculationPumpStop, trip ? null : plant.Pump, trip ? null : ControlRoomCommandTargetKind.Pump);
    var clock = Stopwatch.StartNew();
    for (int second = 1; second <= 120 && clock.Elapsed.TotalSeconds < 50; second++)
    {
        try
        {
            for (int k = 0; k < 100; k++) { plant.Engine.Step(ControlRoomRunState.Running); }
        }
        catch (Exception exception)
        {
            lines.Add($"  stopped in second {second}: {exception.Message}");
            break;
        }

        var full = plant.Control.FullPlant;
        var exhaust = full.CandidatePlant.GetFluidNode("exhaust");
        var primary = full.IntegratedCycle.PrimaryCircuit;
        if (second <= 10 || second % (trip ? 4 : 10) == 0)
        {
            lines.Add($"  {second,3} s wall {clock.Elapsed.TotalSeconds,5:F1} s | exhaust {exhaust.Pressure.Pascals,7:F0} Pa {exhaust.Temperature.DegreesCelsius,6:F1} C {exhaust.Phase} v {exhaust.Volume.CubicMetres / exhaust.Mass.Kilograms:F1} m3/kg"
                + $" | condensing {full.IntegratedCycle.Condenser.Condensers.Single().ActualCondensationMassFlowRate.KilogramsPerSecond:F2} kg/s, turbine {full.IntegratedCycle.TurbineExpansion.StageGroups.Single().EffectiveMassFlowRate.KilogramsPerSecond:F2} kg/s | pump {primary.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond:F1} kg/s, hydraulics {primary.HydraulicNumerics.Converged}");
        }
    }

    return string.Join('\n', lines);
}

static string LongPump(bool scram)
{
    Plant plant = new(true);
    List<string> lines = [$"C4, main pump stopped at 0 s{(scram ? ", scram at 5 s" : "")}"];
    plant.Send(ControlRoomCommandKind.MainCirculationPumpStop, plant.Pump, ControlRoomCommandTargetKind.Pump);
    var clock = Stopwatch.StartNew();
    for (int second = 1; second <= 900 && clock.Elapsed.TotalSeconds < 55; second++)
    {
        if (scram && second == 5) { plant.Send(ControlRoomCommandKind.ReactorScram, null, null); }
        try { for (int k = 0; k < 100; k++) { plant.Engine.Step(ControlRoomRunState.Running); } }
        catch (Exception exception) { lines.Add($"  stopped in second {second}: {exception.Message}"); break; }
        if (second is 1 or 5 or 10 or 20 or 30 || second % 60 == 0)
        {
            var full = plant.Control.FullPlant;
            var loop = full.IntegratedCycle.PrimaryCircuit.MainCirculation.Loops.Single();
            var o = full.CandidatePlant.GetFluidNode("outlet");
            lines.Add($"  {second,4} s wall {clock.Elapsed.TotalSeconds,5:F1} | channel {loop.TotalChannelMassFlowRate.KilogramsPerSecond:F2} return {loop.TotalReturnMassFlowRate.KilogramsPerSecond:F2} | outlet {o.Pressure.Megapascals:F3} MPa {o.Temperature.DegreesCelsius:F1} C {o.Phase} {o.VaporQuality?.Fraction:F3} | fuel {full.CandidatePlant.GetThermalBody("fuel").Temperature.DegreesCelsius:F0} C thermal {full.ReactorThermalPower.Megawatts:F1} MW electrical {full.IntegratedCycle.Generators.Single().ElectricalOutputPower.Megawatts:F2} | scram {plant.Control.Protection.ReactorScramActive} turbine trip {plant.Control.Protection.TurbineTripActive}");
        }
    }
    return string.Join('\n', lines);
}

static string Ramp(double perMinute, double lead)
{
    Plant plant = new(true, perMinute / 60);
    var clock = Stopwatch.StartNew();
    double phase = 0, low = 99, high = 0, pumpLow = 999, pumpHigh = 0, levelLow = 9, levelHigh = 0;
    int second = 0, rising = (int)Math.Ceiling(60 / perMinute);
    string stop = "";
    ulong hash = 14695981039346656037UL;
    int settled = 0;
    void Run(int seconds, int direction, double from)
    {
        for (int i = 1; i <= seconds && stop == ""; i++)
        {
            // The reactor target is ahead of the load by "lead" seconds while rising; while falling they move together.
            plant.Reactor(from + (direction * Math.Min(1, Math.Max(0, perMinute / 60 * (i + (direction > 0 ? lead : 0))))));
            if (i > (direction > 0 ? 0 : 0) && i <= rising) { plant.Load(direction > 0); }
            for (int k = 0; k < 100; k++)
            {
                plant.Engine.Step(ControlRoomRunState.Running);
                foreach (var n in plant.Control.FullPlant.CandidatePlant.FluidNodes) { hash = (hash * 1099511628211UL) ^ (ulong)BitConverter.DoubleToInt64Bits(n.Mass.Kilograms); hash = (hash * 1099511628211UL) ^ (ulong)BitConverter.DoubleToInt64Bits(n.InternalEnergy.Joules); }
                var c = plant.Control; var cycle = c.FullPlant.IntegratedCycle; var g = cycle.Generators.Single();
                phase = Math.Max(phase, Math.Abs(Math.IEEERemainder(g.FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2 * Math.PI)));
                (low, high) = (Math.Min(low, g.FinalElectricalFrequency.Hertz), Math.Max(high, g.FinalElectricalFrequency.Hertz));
                double pump = cycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond, level = cycle.PrimaryCircuit.SteamDrums.Drums.Single().LiquidLevelFraction.Fraction;
                (pumpLow, pumpHigh, levelLow, levelHigh) = (Math.Min(pumpLow, pump), Math.Max(pumpHigh, pump), Math.Min(levelLow, level), Math.Max(levelHigh, level));
                if (!g.BreakerFinallyClosed || c.Protection.ReactorScramActive || c.Protection.TurbineTripActive) { stop = " TRIP"; }
            }
            second++;
            if (direction > 0 && Math.Abs(plant.Control.FullPlant.IntegratedCycle.Generators.Single().ElectricalOutputPower.Megawatts - 6) > 0.05) { settled = second; }
        }
    }
    string Show(string what) { var r = $"{what}: angle {phase:F2} rad {low:F3}..{high:F3} Hz pump {pumpLow:F1}..{pumpHigh:F1} level {levelLow:F3}..{levelHigh:F3}"; (phase, low, high, pumpLow, pumpHigh, levelLow, levelHigh) = (0, 99, 0, 999, 0, 9, 0); return r; }
    Run(rising + 300, 1, 5);
    string up = Show("up") + $", within 0.05 MWe after {settled} s, delivered {plant.Control.FullPlant.IntegratedCycle.Generators.Single().ElectricalOutputPower.Megawatts:F3}";
    Run(rising + 120, -1, 6);
    return $"{perMinute} MWe/min, reactor {lead} s ahead | {up} | {Show("down")}, delivered {plant.Control.FullPlant.IntegratedCycle.Generators.Single().ElectricalOutputPower.Megawatts:F3}{stop} | state hash {hash:x16} | wall {clock.Elapsed.TotalSeconds:F0} s";
}

static string PumpStop()
{
    Plant plant = new(true);
    List<string> lines = ["C4, main pump stopped at 0 s: one line each 0.1 s, then each 0.5 s"];
    plant.Send(ControlRoomCommandKind.MainCirculationPumpStop, plant.Pump, ControlRoomCommandTargetKind.Pump);
    var clock = Stopwatch.StartNew();
    double before = 0;
    for (int step = 1; step <= 1_000 && clock.Elapsed.TotalSeconds < 55; step++)
    {
        plant.Engine.Step(ControlRoomRunState.Running);
        if (step % (step <= 200 ? 10 : 50) != 0) { continue; }
        var full = plant.Control.FullPlant;
        var loop = full.IntegratedCycle.PrimaryCircuit.MainCirculation.Loops.Single();
        var numerics = full.IntegratedCycle.PrimaryCircuit.HydraulicNumerics;
        string Node(string id) { var n = full.CandidatePlant.GetFluidNode(id); return $"{id} {n.Pressure.Megapascals:F4} MPa {n.Temperature.DegreesCelsius:F2} C {(n.VaporQuality is { } q ? $"x {q.Fraction:F5}" : "liquid")}"; }
        double now = clock.Elapsed.TotalSeconds;
        lines.Add($"{step / 100.0,5:F2} s | {(now - before) * 1000 / (step <= 200 ? 10 : 50),6:F1} ms/step | pump speed {full.CandidatePlant.GetPump(plant.Pump).Speed.Fraction:F3} flow {loop.TotalPumpMassFlowRate.KilogramsPerSecond,7:F2} channel {loop.TotalChannelMassFlowRate.KilogramsPerSecond,7:F2} return {loop.TotalReturnMassFlowRate.KilogramsPerSecond,7:F2} | {Node("suction")} | {Node("pressure")} | {Node("outlet")} | {Node("drum")} | corrector {(numerics.FourNodeBranchContinuity is { } f ? $"evaluated {f.ShadowCorrectionEvaluated} iterations {f.ShadowIterationCount} converged {f.ShadowConverged} committed {f.CorrectedCandidateCommitted} predicted change {numerics.PredictorMaximumAbsoluteHydraulicFlowChangeKilogramsPerSecond:F2} kg/s" : "-")}");
        before = now;
    }

    return string.Join('\n', lines);
}

static string Run((string Name, Action<Plant, int> Act) scenario, bool candidate)
{
    Plant plant = new(candidate);
    var clock = Stopwatch.StartNew();
    double phase = 0, low = 99, high = 0, pressureLow = 99, pressureHigh = 0, levelLow = 9, levelHigh = 0;
    int unconverged = 0, steps = 0;
    List<string> events = [];
    string end = "completed";
    for (int second = 0; second < Seconds && end == "completed"; second++)
    {
        try
        {
            scenario.Act(plant, second);
            for (int k = 0; k < 100; k++)
            {
                plant.Engine.Step(ControlRoomRunState.Running);
                steps++;
                var c = plant.Control;
                var cycle = c.FullPlant.IntegratedCycle;
                var g = cycle.Generators.Single();
                if (g.BreakerFinallyClosed)
                {
                    phase = Math.Max(phase, Math.Abs(Math.IEEERemainder(g.FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2 * Math.PI)));
                    (low, high) = (Math.Min(low, g.FinalElectricalFrequency.Hertz), Math.Max(high, g.FinalElectricalFrequency.Hertz));
                }

                unconverged += cycle.PrimaryCircuit.HydraulicNumerics.Converged ? 0 : 1;
                void Note(bool active, string name) { if (active && !events.Any(e => e.StartsWith(name))) { events.Add($"{name} {second} s"); } }
                Note(c.Protection.ReactorScramActive, "scram");
                Note(c.Protection.TurbineTripActive, "turbine trip");
                Note(c.Protection.GeneratorTripActive, "generator trip");
                Note(!g.BreakerFinallyClosed, "breaker open");
                var drum = cycle.PrimaryCircuit.SteamDrums.Drums.Single();
                (pressureLow, pressureHigh) = (Math.Min(pressureLow, drum.Pressure.Megapascals), Math.Max(pressureHigh, drum.Pressure.Megapascals));
                (levelLow, levelHigh) = (Math.Min(levelLow, drum.LiquidLevelFraction.Fraction), Math.Max(levelHigh, drum.LiquidLevelFraction.Fraction));
            }
        }
        catch (Exception exception)
        {
            end = $"STOPPED at {steps / 100.0:F2} s: {exception.GetType().Name}: {exception.Message}";
        }

        if (clock.Elapsed.TotalSeconds > WallSeconds && end == "completed" && second < Seconds - 1) { end = $"cut at {second + 1} s"; }
    }

    var last = plant.Control.FullPlant.IntegratedCycle;
    return $"{(candidate ? "C4      " : "exact-v9")} | {scenario.Name} | {end} | requested {last.Generators.Single().RequestedElectricalPower.Megawatts:F1} delivered {last.Generators.Single().ElectricalOutputPower.Megawatts:F2} MWe, thermal {plant.Control.FullPlant.ReactorThermalPower.Megawatts:F1} MW, rotor {last.TurbineExpansion.Rotors.Single().FinalAngularSpeed.RevolutionsPerMinute:F0} rpm"
        + $" | angle {phase:F2} rad, {low:F2}..{high:F2} Hz | drum {pressureLow:F2}..{pressureHigh:F2} MPa, level {levelLow:F3}..{levelHigh:F3} | unconverged steps {unconverged} | {(events.Count == 0 ? "no trip" : string.Join(", ", events))}";
}

internal sealed class Plant
{
    private readonly bool candidate;
    private readonly double thermalPerMegawatt;

    public Plant(bool candidate, double? increment = null)
    {
        this.candidate = candidate;
        Engine = (IntegratedAutomaticOperationRuntimeEngine)(candidate
            ? DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(10))
            : new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory().CreateRuntimeEngine());
        if (increment is { } step)
        {
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var solver = (NuclearReactorSimulator.Simulation.Physics.Control.Integration.IntegratedAutomaticOperationSolver)typeof(IntegratedAutomaticOperationRuntimeEngine).GetField("_solver", Hidden)!.GetValue(Engine)!;
            Engine = new(solver, Engine.CurrentState, Engine.PersistentInputs, Engine.LatestCanonicalSnapshot, TimeSpan.FromMilliseconds(10), Engine.LogicalStep, new ControlRoomRuntimeCommandPolicy(10, step * 1e6));
        }

        Generator = Control.FullPlant.IntegratedCycle.Generators.Single().GeneratorId;
        Pump = Control.FullPlant.IntegratedCycle.PrimaryCircuit.MainCirculation.Loops.Single().Pumps.Single().PumpId;
        thermalPerMegawatt = Control.FullPlant.ReactorThermalPower.Megawatts / 5;
    }

    public IntegratedAutomaticOperationRuntimeEngine Engine { get; }
    public string Generator { get; }
    public string Breaker => Control.FullPlant.IntegratedCycle.Generators.Single().BreakerId;
    public string Pump { get; }
    public NuclearReactorSimulator.Simulation.Physics.Control.Protection.ProtectedAutomaticControlSnapshot Control => Engine.LatestCanonicalSnapshot.Control.ProtectedControl;

    /// <summary>Exact-v9 changes the load by 5 MWe at a time and cannot ask for 1 MWe.</summary>
    public int Presses(int megawatts) => candidate ? megawatts * 10 : 1;
    public void Load(bool raise) => Send(raise ? ControlRoomCommandKind.GeneratorLoadRaise : ControlRoomCommandKind.GeneratorLoadLower, Generator, ControlRoomCommandTargetKind.Generator);
    public void Send(ControlRoomCommandKind kind, string? target, ControlRoomCommandTargetKind? targetKind) => Engine.QueueOperatorCommand(target is null ? new ControlRoomCommand(kind) : new ControlRoomCommand(kind, target, targetKind));
    public void Hold()
    {
        Engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
        Engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldCurrentOperatingPoint());
    }

    public void Reactor(double megawatts)
    {
        Engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
        Engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(thermalPerMegawatt * megawatts * 1e6));
    }
}
