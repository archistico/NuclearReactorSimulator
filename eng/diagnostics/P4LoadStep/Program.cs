using System.Globalization;
using System.Reflection;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
using NuclearReactorSimulator.Simulation.Physics.Control.Integration;

if (args is ["long"])
{
    // Extra thermal megawatts asked for each missing MPa in the drum; zero is the candidate as it is.
    (double Gain, bool Raise, int Hold)[] plans = [(0, true, 10_800), (0, false, 10_800), (2, true, 7_200), (5, true, 7_200)];
    string[] texts = new string[plans.Length];
    Parallel.For(0, plans.Length, i => texts[i] = Long(plans[i].Gain, plans[i].Raise, plans[i].Hold));
    Console.WriteLine(string.Join("\n\n", texts));
    return;
}

if (args is ["idle"])
{
    Console.WriteLine(Idle());
    return;
}

// Design study for P4, not a qualification: how large may one load command be between 5 and 6 MWe?
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
// Steps of one megawatt in total by default; "wait" raises by 0.25 MWe and only waits.
(double Step, int Dwell, int Steps)[] cases = args is ["hold", "one"] ? [(0.1, 30, 10)] : args is ["hold"] ? [(0.25, 60, 4), (0.1, 30, 10)] : args is ["short"] ? [(0.5, 120, 2), (0.25, 60, 4), (0.25, 120, 4), (0.1, 30, 10)] : args is ["wait"] ? [(0.25, 1_800, 1), (0.25, 900, 2)] : [(1, 600, 1), (0.5, 300, 2), (0.25, 150, 4), (0.1, 60, 10)];
string[] reports = new string[cases.Length];
int settle = args is ["hold", ..] ? 1_800 : 300;
Parallel.For(0, cases.Length, i => reports[i] = Run(cases[i].Step, cases[i].Dwell, cases[i].Steps, settle));
Console.WriteLine(string.Join("\n\n", reports));

static string Run(double increment, int dwell, int steps, int settle)
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    var initial = (IntegratedAutomaticOperationRuntimeEngine)DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(10));
    var solver = (IntegratedAutomaticOperationSolver)typeof(IntegratedAutomaticOperationRuntimeEngine).GetField("_solver", Hidden)!.GetValue(initial)!;
    IntegratedAutomaticOperationRuntimeEngine engine = new(solver, initial.CurrentState, initial.PersistentInputs, initial.LatestCanonicalSnapshot, initial.FixedDeltaTime, initial.LogicalStep, new ControlRoomRuntimeCommandPolicy(10, increment * 1e6));
    engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
    string generator = engine.CreatePresentationSnapshot(ControlRoomRunState.Paused).Electrical.Generators.Single().GeneratorId;
    double perMegawatt = Thermal(engine) / 5;
    int second = 0;
    List<string> lines = [$"increment {increment} MWe every {dwell} s"];
    double low = 50, high = 50, angle = 0, turns = 0, previous = double.NaN, pumpLow = 1e9, pumpHigh = 0, levelLow = 1, levelHigh = 0;
    string? stop = null;

    bool Seconds(int count)
    {
        for (int i = 0; i < count * 100 && stop is null; i++)
        {
            engine.Step(ControlRoomRunState.Running);
            var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var cycle = control.FullPlant.IntegratedCycle;
            var g = cycle.Generators.Single();
            double phase = Math.IEEERemainder(g.FinalElectricalPhaseAngle.Radians - cycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2 * Math.PI);
            if (!double.IsNaN(previous) && Math.Abs(phase - previous) > Math.PI) { turns++; }
            previous = phase;
            angle = Math.Max(angle, Math.Abs(phase));
            low = Math.Min(low, g.FinalElectricalFrequency.Hertz);
            high = Math.Max(high, g.FinalElectricalFrequency.Hertz);
            double pump = cycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond, level = cycle.PrimaryCircuit.SteamDrums.Drums.Single().LiquidLevelFraction.Fraction;
            (pumpLow, pumpHigh, levelLow, levelHigh) = (Math.Min(pumpLow, pump), Math.Max(pumpHigh, pump), Math.Min(levelLow, level), Math.Max(levelHigh, level));
            if (control.Protection.ReactorScramActive || control.Protection.TurbineTripActive || control.Protection.GeneratorTripActive || !g.BreakerFinallyClosed) { stop = "trip"; }
            if (!cycle.PrimaryCircuit.HydraulicNumerics.Converged) { stop = "hydraulics"; }
            if (i % 100 == 99) { second++; }
        }

        return stop is null;
    }

    void Report(string what)
    {
        var cycle = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle;
        var g = cycle.Generators.Single();
        double valve = cycle.TurbineExpansion.MainSteamNetwork.AdmissionTrains.Single().ControlValve.EffectivePosition.Percent, shaft = cycle.TurbineExpansion.Rotors.Single().ShaftPower.Megawatts;
        double integral = engine.LatestCanonicalSnapshot.Control.ProtectedControl.TurbineSecondary.ControlAndActuator.Controllers.GetDiagnostic("speed-control").IntegralTerm;
        lines.Add($"  {second,5} s {what,-26} MWe {g.ElectricalOutputPower.Megawatts:F3}  shaft {shaft:F3}  valve {valve:F2} % (integral {integral:F2})  drum {engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle.PrimaryCircuit.SteamDrums.Drums.Single().Pressure.Megapascals:F3}  thermal {Thermal(engine):F2}  Hz {low:F3}..{high:F3}  angle {angle:F2} rad  turns {turns}  pump {pumpLow:F1}..{pumpHigh:F1}  level {levelLow:F3}..{levelHigh:F3} {stop}");
        var plant = engine.CurrentState.PlantState.PlantState;
        lines.Add("        nodes " + string.Join(" ", plant.FluidNodes.Select(n => $"{n.Id} {n.Mass.Kilograms:F0}kg {n.Pressure.Megapascals:F3}MPa x{n.Thermodynamics.VaporQuality?.Fraction ?? -1:F4};")));
        lines.Add("        valves " + string.Join(" ", plant.Valves.Select(v => $"{v.ValveId} {v.Position.Percent:F2}%")) + " total " + plant.FluidNodes.Sum(n => n.Mass.Kilograms).ToString("F0") + $" kg steam {cycle.TurbineExpansion.StageGroups.Sum(x => x.EffectiveMassFlowRate.KilogramsPerSecond):F3} kg/s");
        (low, high, angle, turns, pumpLow, pumpHigh, levelLow, levelHigh) = (50, 50, 0, 0, 1e9, 0, 1, 0);
    }

    Seconds(1);
    Report("start");
    for (int k = 1; k <= steps && stop is null; k++)
    {
        double target = perMegawatt * (5 + (k * increment));
        engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(target * 1e6));
        for (int wait = 0; wait < 60 && Thermal(engine) < target - 0.25 && Seconds(1); wait++) { }
        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadRaise, generator, ControlRoomCommandTargetKind.Generator));
        Seconds(dwell);
        if (steps <= 4 || k % 5 == 0) { Report($"raised to {5 + (k * increment):F2}"); }
    }

    Seconds(settle);
    Report("held at the top");
    for (int k = steps - 1; k >= 0 && stop is null; k--)
    {
        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadLower, generator, ControlRoomCommandTargetKind.Generator));
        engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(perMegawatt * (5 + (k * increment)) * 1e6));
        Seconds(dwell);
        if (steps <= 4 || k % 5 == 0) { Report($"lowered to {5 + (k * increment):F2}"); }
    }

    Seconds(settle);
    Report("held at 5");
    return string.Join('\n', lines);
}

// Hours at constant load: does the drum pressure settle when nothing but the reactor target can hold it?
static string Long(double gain, bool raise, int hold)
{
    const double Nominal = 6.413;
    var engine = (IntegratedAutomaticOperationRuntimeEngine)DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(10));
    engine.RequestPlantControlAuthority(PlantControlAuthorityMode.SupervisoryAutomatic);
    string generator = engine.CreatePresentationSnapshot(ControlRoomRunState.Paused).Electrical.Generators.Single().GeneratorId;
    double perMegawatt = Thermal(engine) / 5, load = 5, angle = 0, pumpLow = 1e9, pumpHigh = 0;
    int second = 0;
    string? stop = null;
    List<string> lines = [$"reactor trim {gain} MWth/MPa, {(raise ? "5-6-5" : "5 only")}"];
    void Target(double pressure) => engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(((perMegawatt * load) + (gain * (Nominal - pressure))) * 1e6));
    void Report()
    {
        var cycle = engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle;
        var drum = cycle.PrimaryCircuit.SteamDrums.Drums.Single();
        lines.Add($"  {second,6} s load {load:F1} MWe {cycle.Generators.Single().ElectricalOutputPower.Megawatts:F4} thermal {Thermal(engine):F3} drum {drum.Pressure.Megapascals:F4} MPa level {drum.LiquidLevelFraction.Fraction:F4} valve {cycle.TurbineExpansion.MainSteamNetwork.AdmissionTrains.Single().ControlValve.EffectivePosition.Percent:F2} % angle {angle:F3} pump {pumpLow:F2}..{pumpHigh:F2} {stop}");
        (angle, pumpLow, pumpHigh) = (0, 1e9, 0);
    }

    void Run(int seconds, int every)
    {
        for (int i = 1; i <= seconds && stop is null; i++)
        {
            for (int k = 0; k < 100 && stop is null; k++)
            {
                engine.Step(ControlRoomRunState.Running);
                var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
                var g = control.FullPlant.IntegratedCycle.Generators.Single();
                angle = Math.Max(angle, Math.Abs(Math.IEEERemainder(g.FinalElectricalPhaseAngle.Radians - control.FullPlant.IntegratedCycle.GeneratorGrid.Grid.FinalPhaseAngle.Radians, 2 * Math.PI)));
                double pump = control.FullPlant.IntegratedCycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond;
                (pumpLow, pumpHigh) = (Math.Min(pumpLow, pump), Math.Max(pumpHigh, pump));
                stop = control.Protection.ReactorScramActive || control.Protection.TurbineTripActive || control.Protection.GeneratorTripActive || !g.BreakerFinallyClosed ? "TRIP" : null;
            }

            second++;
            if (gain > 0) { Target(engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.IntegratedCycle.PrimaryCircuit.SteamDrums.Drums.Single().Pressure.Megapascals); }
            if (i % every == 0 || stop is not null) { Report(); }
        }
    }

    void Move(double step, ControlRoomCommandKind kind)
    {
        for (int i = 0; i < 10; i++)
        {
            load = Math.Round(load + step, 1);
            Target(Nominal);
            Run(8, 1_000);
            engine.QueueOperatorCommand(new ControlRoomCommand(kind, generator, ControlRoomCommandTargetKind.Generator));
            Run(60, 1_000);
        }

        Report();
    }

    Target(Nominal);
    if (raise) { Move(0.1, ControlRoomCommandKind.GeneratorLoadRaise); }
    Run(hold, 1_200);
    if (raise && gain > 0)
    {
        Move(-0.1, ControlRoomCommandKind.GeneratorLoadLower);
        Run(3_600, 1_200);
    }

    return string.Join('\n', lines);
}

// 120 s at 5 MWe: how far the governor output moves from its starting point.
static string Idle()
{
    var engine = (IntegratedAutomaticOperationRuntimeEngine)DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan.FromMilliseconds(10));
    List<double> governor = [], power = [];
    for (int i = 0; i < 12_000; i++)
    {
        engine.Step(ControlRoomRunState.Running);
        var control = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
        governor.Add(control.TurbineSecondary.ControlAndActuator.Controllers.GetDiagnostic("speed-control").Output);
        power.Add(control.FullPlant.IntegratedCycle.Generators.Single().ElectricalOutputPower.Megawatts);
    }

    return $"120 s at 5 MWe: governor {governor.Min():F4}..{governor.Max():F4} %, power {power.Min():F5}..{power.Max():F5} MWe";
}

static double Thermal(IntegratedAutomaticOperationRuntimeEngine engine) => engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.ReactorThermalPower.Megawatts;
