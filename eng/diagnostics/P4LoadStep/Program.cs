using System.Globalization;
using System.Reflection;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Automation;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control.Supervisory;
using NuclearReactorSimulator.Simulation.Physics.Control.Integration;

// Design study for P4, not a qualification: how large may one load command be between 5 and 6 MWe?
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
// Steps of one megawatt in total by default; "wait" raises by 0.25 MWe and only waits.
(double Step, int Dwell, int Steps)[] cases = args is ["wait"] ? [(0.25, 1_800, 1), (0.25, 900, 2)] : [(1, 600, 1), (0.5, 300, 2), (0.25, 150, 4), (0.1, 60, 10)];
string[] reports = new string[cases.Length];
Parallel.For(0, cases.Length, i => reports[i] = Run(cases[i].Step, cases[i].Dwell, cases[i].Steps));
Console.WriteLine(string.Join("\n\n", reports));

static string Run(double increment, int dwell, int steps)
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
        lines.Add($"  {second,5} s {what,-26} MWe {g.ElectricalOutputPower.Megawatts:F3}  shaft {shaft:F3}  valve {valve:F2} % (integral {integral:F2})  Hz {low:F3}..{high:F3}  angle {angle:F2} rad  turns {turns}  pump {pumpLow:F1}..{pumpHigh:F1}  level {levelLow:F3}..{levelHigh:F3} {stop}");
        (low, high, angle, turns, pumpLow, pumpHigh, levelLow, levelHigh) = (50, 50, 0, 0, 1e9, 0, 1, 0);
    }

    for (int k = 1; k <= steps && stop is null; k++)
    {
        double target = perMegawatt * (5 + (k * increment));
        engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(target * 1e6));
        for (int wait = 0; wait < 60 && Thermal(engine) < target - 0.25 && Seconds(1); wait++) { }
        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadRaise, generator, ControlRoomCommandTargetKind.Generator));
        Seconds(dwell);
        if (steps <= 4 || k % 5 == 0) { Report($"raised to {5 + (k * increment):F2}"); }
    }

    Seconds(300);
    Report("held at the top");
    for (int k = steps - 1; k >= 0 && stop is null; k--)
    {
        engine.QueueOperatorCommand(new ControlRoomCommand(ControlRoomCommandKind.GeneratorLoadLower, generator, ControlRoomCommandTargetKind.Generator));
        engine.RequestSupervisoryObjective(SupervisoryObjectiveRequest.HoldReactorPower(perMegawatt * (5 + (k * increment)) * 1e6));
        Seconds(dwell);
        if (steps <= 4 || k % 5 == 0) { Report($"lowered to {5 + (k * increment):F2}"); }
    }

    Seconds(300);
    Report("held at 5");
    return string.Join('\n', lines);
}

static double Thermal(IntegratedAutomaticOperationRuntimeEngine engine) => engine.LatestCanonicalSnapshot.Control.ProtectedControl.FullPlant.ReactorThermalPower.Megawatts;
