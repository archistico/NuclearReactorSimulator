using System.Reflection;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using Harness = NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.R3HFeasibilityHarness;
using Seed = NuclearReactorSimulator.Application.Scenarios.PreStartup.OperationalFluidNodeSeed.ConservedInventory;

namespace R3SeamEquilibrium;

/// <summary>A starting point: mass and energy of the twelve nodes, then the six operating values of the harness.</summary>
internal sealed record Point(double[] Inventories, double[] Operating)
{
    public double[] Values => [.. Inventories, .. Operating];

    public static Point From(double[] values) => new(values[..24], values[24..]);
}

/// <summary>What the 75 residuals do not see: net heating of the solids and the drift of neutrons and actuators, per second.</summary>
internal sealed record Checkpoint(Harness.Observation Observation, double[] SolidsWatts, double[] ActuatorsPerSecond);

/// <summary>Runs one recipe on the harness of the earlier trials: two preconditioning steps, then Running steps.</summary>
internal sealed class Plant
{
    private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly MethodInfo Create = typeof(Harness).GetMethods(Hidden).Single(m => m.Name == "CreateSeedEngine" && m.GetParameters().Length == 3);
    private readonly Harness harness = new();
    private readonly double[] volumes;
    private readonly ReferenceConsistentTabulatedInverseResolver resolver = new();

    public Plant()
    {
        volumes = (double[])typeof(Harness).GetField("_volumes", Hidden)!.GetValue(harness)!;
        Ids = [.. ((Seed[])typeof(Harness).GetField("_baseline", Hidden)!.GetValue(harness)!).Select(s => s.NodeId)];
    }

    public string[] Ids { get; }

    public double Pressure(int node, double mass, double energy) =>
        resolver.TryResolve(volumes[node] / mass, energy / mass, out var state) ? state.PressureMegapascals * 1e6 : double.NaN;

    public Seed[] Seeds(Point point) =>
    [
        .. Ids.Select((id, i) =>
        {
            double mass = point.Inventories[2 * i], energy = point.Inventories[(2 * i) + 1];
            if (!resolver.TryResolve(volumes[i] / mass, energy / mass, out var resolved)) { throw new InvalidDataException("Unresolved " + id); }
            FluidThermodynamicState state = resolved.ToFluidThermodynamicState();
            return new Seed(id, mass, energy, state.Pressure.Pascals, state.Temperature.Kelvins, state.Phase, state.VaporQuality?.Fraction);
        }),
    ];

    /// <summary>The two preconditioning checkpoints followed by the requested Running steps.</summary>
    public IEnumerable<Checkpoint> Run(Point point, int running)
    {
        Seed[] seeds = Seeds(point);
        double[] o = point.Operating;
        Harness.OperatingPoint operating = new(o[0], o[1], o[2], o[3], o[4], o[5]);
        Harness.Node[] previous = [.. seeds.Select(s => new Harness.Node(s.NodeId, s.MassKilograms, s.InternalEnergyJoules, s.PreviousPressurePascals, s.PreviousTemperatureKelvins, s.PreviousPhase.ToString(), s.PreviousVaporQualityFraction))];
        IntegratedAutomaticOperationRuntimeEngine engine = Engine(seeds, 1, operating);
        var first = harness.Observe("seed-step1", engine, previous);
        double[] solids = Solids(engine), actuators = Actuators(engine);
        Checkpoint Next(Harness.Observation seen)
        {
            double[] s = Solids(engine), a = Actuators(engine);
            Checkpoint next = new(seen, [.. s.Zip(solids, (x, y) => (x - y) * 100)], [.. a.Zip(actuators, (x, y) => (x - y) * 100)]);
            (solids, actuators) = (s, a);
            return next;
        }

        yield return Next(first);
        engine = Engine(seeds, 2, operating);
        var observation = harness.Observe("post-seed", engine, first.Nodes);
        yield return Next(observation);
        for (int step = 1; step <= running; step++)
        {
            engine.Step(ControlRoomRunState.Running);
            observation = harness.Observe(step.ToString(System.Globalization.CultureInfo.InvariantCulture), engine, observation.Nodes);
            yield return Next(observation);
        }
    }

    private static double[] Solids(IntegratedAutomaticOperationRuntimeEngine engine) =>
        [.. engine.CurrentState.PlantState.PlantState.ThermalBodies.OrderBy(b => b.Id, StringComparer.Ordinal).Select(b => b.StoredThermalEnergy.Joules)];

    private static double[] Actuators(IntegratedAutomaticOperationRuntimeEngine engine) =>
    [
        engine.CurrentState.ReactorPrimaryControlState.PointKinetics.NeutronPopulation.Relative,
        .. engine.CurrentState.PlantState.PlantState.Pumps.OrderBy(p => p.PumpId, StringComparer.Ordinal).Select(p => p.Speed.Fraction),
        .. engine.CurrentState.PlantState.PlantState.Valves.OrderBy(v => v.ValveId, StringComparer.Ordinal).Select(v => v.Position.Fraction),
    ];

    private static IntegratedAutomaticOperationRuntimeEngine Engine(Seed[] seeds, int steps, Harness.OperatingPoint operating) =>
        (IntegratedAutomaticOperationRuntimeEngine)Create.Invoke(null, [seeds, steps, operating])!;
}
