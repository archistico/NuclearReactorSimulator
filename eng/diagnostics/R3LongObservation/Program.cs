using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Simulation.Physics.Control.Integration;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Instrumentation;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.MainSteam;
using NuclearReactorSimulator.Simulation.Plant;

const BindingFlags hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
if (args is ["--self-test"])
{
    var center = new Domain([.. Enumerable.Repeat(.001d, 24)], [.. Enumerable.Repeat(.002d, 6)], .0005d, .1d);
    Request Shift(int index, double value)
    {
        var x = (double[])center.Coordinates.Clone(); x[index] += value;
        return new("fixture", x, center.Operating);
    }
    var outside = (double[])center.Operating.Clone(); outside[3] += .1001d;
    var valid = new[] { Shift(0, 0d), new Request("historical", new double[24], new double[6]), Shift(4, -.0005d), Shift(23, .0005d), new Request("fixture", center.Coordinates, [.102d, .002d, .002d, .002d, .002d, .002d]) };
    var invalid = new[] { Shift(0, .000501d), Shift(5, double.NaN), new Request("fixture", new double[23], center.Operating),
        new Request("", center.Coordinates, center.Operating), new Request("fixture", center.Coordinates, outside) };
    var rejectedDomains = new[] { center with { FluidRadius = .0201d }, center with { FluidRadius = 0d }, center with { OperatingRadius = .51d }, center with { Operating = [0d, 0d, 0d, .51d, 0d, 0d] }, center with { Coordinates = [.. Enumerable.Repeat(.051d, 24)] } };
    if (!Valid(center) || !Valid(center with { Operating = [0d, 0d, 0d, .06d, 0d, 0d] }) || rejectedDomains.Any(Valid) || !valid.All(r => Allowed(r, center)) || invalid.Any(r => Allowed(r, center)))
        throw new InvalidOperationException("Domain-scope fixture failed.");
    Console.WriteLine("PASS-LONG-DOMAIN-FIXTURES; zero runtime steps.");
    return;
}
if (args.Length is < 3 or > 4 || (args.Length == 4 && args[3] != "--validate-only"))
    throw new ArgumentException("Supply repository root, protocol, batch number and optional --validate-only.");
var root = Path.GetFullPath(args[0]);
var protocol = args[1];
if (!System.Text.RegularExpressions.Regex.IsMatch(protocol, "^r3-repaired-[a-z0-9]+(?:-[a-z0-9]+)*$"))
    throw new ArgumentException("Invalid protocol selector.");
if (!int.TryParse(args[2], out var batch) || batch is < 1 or > 99) throw new ArgumentException("Invalid batch number.");
var output = Path.Combine(root, "artifacts", protocol, $"batch-{batch:D3}");
var contractPath = Path.Combine(root, "eng", protocol + "-contract.json");
using var contract = JsonDocument.Parse(File.ReadAllText(contractPath));
using var token = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "02-preexecution.json")));
if (token.RootElement.GetProperty("contract_sha256").GetString() != Hash(File.ReadAllBytes(contractPath)))
    throw new InvalidOperationException("Contract identity drift.");
foreach (var entry in contract.RootElement.GetProperty("implementation_files").EnumerateArray())
    if (Hash(File.ReadAllBytes(Path.Combine(root, entry.GetProperty("path").GetString()!))) != entry.GetProperty("sha256").GetString())
        throw new InvalidOperationException("Implementation identity drift.");
foreach (var entry in token.RootElement.GetProperty("assemblies").EnumerateArray())
    if (Hash(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, entry.GetProperty("file").GetString()!))) != entry.GetProperty("sha256").GetString())
        throw new InvalidOperationException("Assembly identity drift.");
var requestsPath = Path.Combine(output, "01-requests.json");
if (token.RootElement.GetProperty("requests_sha256").GetString() != Hash(File.ReadAllBytes(requestsPath)))
    throw new InvalidOperationException("Request identity drift.");
var requests = JsonSerializer.Deserialize<Request[]>(File.ReadAllText(requestsPath))!;
var policy = contract.RootElement.GetProperty("policy");
var count = token.RootElement.GetProperty("recipes").GetInt32();
const int lastStep = 12000;
const int nodeStride = 100;
var steps = count * (2 + lastStep) + 2;
if (contract.RootElement.GetProperty("schema").GetString() != protocol + "-v1" || count is < 1 or > 800
    || count > policy.GetProperty("maximum_batch_recipes").GetInt32() || batch > policy.GetProperty("maximum_batches").GetInt32())
    throw new InvalidOperationException("Invalid bounded acquisition contract.");
if (requests.Length != count || requests.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count() != requests.Length)
    throw new InvalidOperationException("Unbudgeted request count.");
// The contract declares the center and radius; Valid keeps both inside fixed diagnostic limits.
var domain = new Domain(Numbers("domain_center_coordinates"), Numbers("domain_center_operating"), policy.GetProperty("domain_fluid_radius").GetDouble(), policy.GetProperty("domain_operating_radius").GetDouble());
if (!Valid(domain)) throw new InvalidOperationException("Invalid diagnostic domain.");
foreach (var request in requests)
    if (!Allowed(request, domain))
        throw new InvalidOperationException("Invalid request; checked before physics.");
if (args.Length == 4)
{
    Console.WriteLine("PASS-REQUEST-AND-BINARY-PREFLIGHT; zero runtime steps.");
    return;
}

// Read existing internal diagnostic seams without editing src/tests or their assembly identities.
var harnessType = typeof(M10R3StageTransportOwnershipRepairTests).Assembly.GetType(
    "NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay.R3HFeasibilityHarness", true)!;
var operatingType = harnessType.GetNestedType("OperatingPoint", hidden)!;
var nodeType = harnessType.GetNestedType("Node", hidden)!;
var observe = harnessType.GetMethod("Observe", hidden)!;
var create = harnessType.GetMethods(hidden).Single(m => m.Name == "CreateSeedEngine" && m.GetParameters().Length == 3);
using var stream = new FileStream(Path.Combine(output, "03-measurements.jsonl"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
// The harness constructor performs exactly two setup runtime steps, once for the entire acquisition.
var harness = Activator.CreateInstance(harnessType, true)!;
var baseline = (Array)harnessType.GetField("_baseline", hidden)!.GetValue(harness)!;
var volumes = (double[])harnessType.GetField("_volumes", hidden)!.GetValue(harness)!;
var resolver = harnessType.GetField("_resolver", hidden)!.GetValue(harness)!;
var resolve = resolver.GetType().GetMethod("TryResolve", hidden)!;
foreach (var request in requests)
{
    var reached = 0;
    try
    {
        var seeds = Array.CreateInstance(baseline.GetType().GetElementType()!, 12);
        var raw = Array.CreateInstance(nodeType, 12);
        var initialFluidTemperatures = new Dictionary<string, double>(StringComparer.Ordinal);
        for (var index = 0; index < 12; index++)
        {
            var seed = baseline.GetValue(index)!;
            var id = (string)Get(seed, "NodeId");
            var mass = (double)Get(seed, "MassKilograms") * (1 + request.Coordinates[2 * index]);
            var energy = (double)Get(seed, "InternalEnergyJoules") * (1 + request.Coordinates[2 * index + 1]);
            object?[] input = [volumes[index] / mass, energy / mass, null];
            if (!(bool)Invoke(resolve, resolver, input)!) throw new Rejected("C4-UNRESOLVED/" + id);
            var resolved = input[2]!;
            var state = (FluidThermodynamicState)Invoke(resolved.GetType().GetMethod("ToFluidThermodynamicState", hidden)!, resolved, [])!;
            seeds.SetValue(Activator.CreateInstance(seed.GetType(), hidden, null,
                [id, mass, energy, state.Pressure.Pascals, state.Temperature.Kelvins, state.Phase, state.VaporQuality?.Fraction], null), index);
            raw.SetValue(Activator.CreateInstance(nodeType, hidden, null,
                [id, mass, energy, state.Pressure.Pascals, state.Temperature.Kelvins, state.Phase.ToString(), state.VaporQuality?.Fraction], null), index);
            initialFluidTemperatures.Add(id, state.Temperature.Kelvins);
        }
        // Same baseline*(1+fraction) construction; the explicit diagnostic domain above permits only
        // the declared neighbourhood of point 19. The historical FromFractions 2% guard stays intact.
        var baselineOperating = operatingType.GetField("Baseline", hidden)!.GetValue(null)!;
        var values = (double[])Invoke(operatingType.GetMethod("Values", hidden)!, baselineOperating, [])!;
        var authored = values.Select((value, index) => (object?)(value * (1 + request.OperatingPointFractions[index]))).ToArray();
        var operating = Activator.CreateInstance(operatingType, hidden, null, authored, null)!;
        var first = (IntegratedAutomaticOperationRuntimeEngine)Invoke(create, null, [seeds, 1, operating])!;
        var thermalInitial = first.CurrentState.PlantState.PlantState.ThermalBodies.ToDictionary(b => b.Id,
            b => new ThermalPoint(b.Id,
                b.Definition.HeatCapacity.JoulesPerKelvin * Temperature.FromDegreesCelsius((double)Get(operating,
                    b.Id == "fuel" ? "FuelTemperatureCelsius" : "StructureTemperatureCelsius")).Kelvins,
                Temperature.FromDegreesCelsius((double)Get(operating, b.Id == "fuel" ? "FuelTemperatureCelsius" : "StructureTemperatureCelsius")).Kelvins), StringComparer.Ordinal);
        var firstObservation = Invoke(observe, harness, ["seed-step1", first, raw])!;
        var firstExtra = Extra(first, thermalInitial, initialFluidTemperatures);
        var firstPower = CyclePower(first);
        var firstPlant = first.CurrentState.PlantState.PlantState;
        var state1 = first.CurrentState;
        var solver = new IntegratedAutomaticOperationSolver(state1.ReactorPrimaryControlState.Definition,
            state1.TurbineSecondaryControlState.Definition, state1.ProtectionState.Definition, state1.AlarmState.Definition,
            new SimplifiedWaterSteamThermodynamicModel(WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain),
            InstrumentSignalSourceCatalog.CreateFullPlantCatalog(state1.PlantDefinition));
        var second = solver.Step(state1, first.PersistentInputs, TimeSpan.FromMilliseconds(10));
        var engine = new IntegratedAutomaticOperationRuntimeEngine(solver, second.CandidateState, first.PersistentInputs, second.Snapshot, TimeSpan.FromMilliseconds(10));
        var post = Invoke(observe, harness, ["post-seed", engine, Get(firstObservation, "Nodes")])!;
        var postExtra = Extra(engine, Thermal(first), firstPlant.FluidNodes.ToDictionary(n => n.Id, n => n.Temperature.Kelvins));
        var firstFlow = StageFlow(first);
        var postFlow = StageFlow(engine);
        var postPower = CyclePower(engine);
        var beforeRunning = engine.CurrentState.PlantState.PlantState;
        var beforeThermal = Thermal(engine);
        engine.Step(ControlRoomRunState.Running);
        var running = Invoke(observe, harness, ["1", engine, Get(post, "Nodes")])!;
        var runningExtra = Extra(engine, beforeThermal, beforeRunning.FluidNodes.ToDictionary(n => n.Id, n => n.Temperature.Kelvins));
        object[] observations = [Observation(firstObservation, firstExtra, firstFlow, firstPower), Observation(post, postExtra, postFlow, postPower),
            Observation(running, runningExtra, StageFlow(engine), CyclePower(engine))];
        var residuals = new[] { firstObservation, post, running }.SelectMany(o => (double[])Get(o, "ScaledResiduals")).ToArray();
        var phases = raw.Cast<object>().Select(n => (string)Get(n, "Phase")).Concat(new[] { firstObservation, post, running }
            .SelectMany(o => ((Array)Get(o, "Nodes")).Cast<object>().Select(n => (string)Get(n, "Phase")))).ToArray();
        writer.WriteLine(JsonSerializer.Serialize(new
        {
            request.Id, request.Coordinates, request.OperatingPointFractions,
            Reason = new[] { firstObservation, post, running }.All(o => (bool)Get(o, "Healthy")) ? "VALID" : "HEALTH-SENTINEL",
            Raw = raw, Residuals = residuals, Phases = phases, Observations = observations
        }));
        reached = 1;
        var telemetry = new DesktopHydraulicProductionTelemetryProbe();
        // The same engine continues without inputs, corrections or a new seed; every step is one line.
        var previous = Get(running, "Nodes");
        for (var step = 2; step <= lastStep; step++)
        {
            var view = engine.Step(ControlRoomRunState.Running);
            telemetry.Observe(engine);
            var observed = Invoke(observe, harness, [step.ToString(System.Globalization.CultureInfo.InvariantCulture), engine, previous])!;
            writer.WriteLine(JsonSerializer.Serialize(Compact(step, observed, view, engine, telemetry.Snapshot(), step % nodeStride == 0)));
            previous = Get(observed, "Nodes");
            reached = step;
        }
    }
    catch (Exception ex) when (ex is Rejected or WaterSteamStateOutOfRangeException or ArgumentOutOfRangeException or ArithmeticException)
    {
        var reason = ex switch
        {
            Rejected => ex.Message,
            WaterSteamStateOutOfRangeException => "THERMODYNAMIC-DOMAIN/" + ex.Message,
            ArgumentOutOfRangeException => "QUANTITY-DOMAIN/" + ex.Message,
            _ => "NUMERICAL-REJECTION/" + ex.Message
        };
        writer.WriteLine(JsonSerializer.Serialize(new { request.Id, request.Coordinates, request.OperatingPointFractions,
            Reason = reason, ReachedStep = reached, Residuals = (double[]?)null }));
    }
}
Console.WriteLine($"{count} long diagnostic recipes; at most {steps} runtime steps including setup; no installation or tuning.");

static object Get(object owner, string property) => owner.GetType().GetProperty(property,
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(owner)!;
double[] Numbers(string name) => [.. policy.GetProperty(name).EnumerateArray().Select(v => v.GetDouble())];
static bool Valid(Domain domain) => domain.Coordinates.Length == 24 && domain.Operating.Length == 6 && domain.FluidRadius is > 0d and <= .02d && domain.OperatingRadius is > 0d and <= .5d
    && domain.Coordinates.All(x => Math.Abs(x) <= .05d) && domain.Operating.All(x => Math.Abs(x) <= .5d);
static bool Allowed(Request request, Domain domain)
{
    if (request.Coordinates.Length != 24 || request.OperatingPointFractions.Length != 6
        || string.IsNullOrWhiteSpace(request.Id) || !request.Coordinates.All(double.IsFinite)
        || !request.OperatingPointFractions.All(double.IsFinite)) return false;
    if (request.Coordinates.Concat(request.OperatingPointFractions).All(x => x == 0d)) return true;
    // A bounded diagnostic neighbourhood of the declared center, not an integrated-search box.
    return request.Coordinates.Zip(domain.Coordinates).All(p => Math.Abs(p.First - p.Second) <= domain.FluidRadius + 1e-15d)
        && request.OperatingPointFractions.Zip(domain.Operating).All(p => Math.Abs(p.First - p.Second) <= domain.OperatingRadius + 1e-15d);
}
static object? Invoke(MethodInfo method, object? target, object?[] parameters)
{
    try { return method.Invoke(target, parameters); }
    catch (TargetInvocationException ex) when (ex.InnerException is not null)
    {
        ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
        throw;
    }
}
static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
static IntegratedAutomaticOperationSnapshot Canonical(IntegratedAutomaticOperationRuntimeEngine engine)
    => (IntegratedAutomaticOperationSnapshot)Get(engine, "LatestCanonicalSnapshot");
static Dictionary<string, ThermalPoint> Thermal(IntegratedAutomaticOperationRuntimeEngine engine)
    => engine.CurrentState.PlantState.PlantState.ThermalBodies.ToDictionary(b => b.Id,
        b => new ThermalPoint(b.Id, b.StoredThermalEnergy.Joules, b.Temperature.Kelvins), StringComparer.Ordinal);
static object Observation(object observation, object extra, object stageFlow, object cyclePower)
{
    var properties = observation.GetType().GetProperties().Where(p => p.Name != "StateJson")
        .ToDictionary(p => p.Name, p => p.GetValue(observation));
    properties.Add("StateSha256", Hash(Encoding.UTF8.GetBytes((string)Get(observation, "StateJson"))));
    properties.Add("Extra", extra);
    // Additive observation only: every other property is byte-identical to R3ProbeRunner records.
    properties.Add("StageFlow", stageFlow);
    properties.Add("CyclePower", cyclePower);
    return properties;
}
// Every quantity of the 120 s qualification gate at one step; the node states only at a fixed stride.
static object Compact(int step, object observed, ControlRoomSnapshot view, IntegratedAutomaticOperationRuntimeEngine engine, FourNodeProductionActivationTelemetrySnapshot telemetry, bool withNodes)
{
    var plant = Canonical(engine).Control.ProtectedControl.FullPlant;
    var stage = plant.IntegratedCycle.TurbineExpansion.StageGroups.Single();
    return new
    {
        Step = step,
        ScaledResiduals = Get(observed, "ScaledResiduals"), Healthy = Get(observed, "Healthy"), InEnvelope = Get(observed, "InEnvelope"),
        ElectricalMwe = Get(observed, "ElectricalMwe"), PumpKgS = Get(observed, "PumpKgS"), DrumLevel = Get(observed, "DrumLevel"), Governor = Get(observed, "Governor"),
        Trip = view.AnyTripActive, BreakerClosed = plant.IntegratedCycle.Generators.Single().BreakerFinallyClosed,
        MoistureDrainKgS = stage.MoistureDrainMassFlowRate.KilogramsPerSecond,
        TransferMismatchKgS = Math.Abs(stage.TotalTransferredMassFlowRate.KilogramsPerSecond - stage.CommandedMassFlowRate.KilogramsPerSecond),
        StageOwnershipW = Math.Abs(stage.TurbineEnergyOwnershipResidual.Watts),
        MassClosureKg = Math.Abs(plant.HeatBalance.MassClosureResidualKilograms),
        EnergyClosureJ = Math.Abs(plant.HeatBalance.FullEnergyPathClosureResidualJoules),
        BalanceMassKgS = Math.Abs(plant.IntegratedCycle.ThermofluidAudit.BalanceMassRateResidualKilogramsPerSecond),
        BalancePowerW = Math.Abs(plant.IntegratedCycle.ThermofluidAudit.BalancePowerResidualWatts),
        telemetry.RollbackSteps, telemetry.FallbackCommitViolations, telemetry.UnsafeCommitViolations, telemetry.UntargetedBranchDisagreementSteps,
        StateSha256 = Hash(Encoding.UTF8.GetBytes((string)Get(observed, "StateJson"))),
        Nodes = withNodes ? Get(observed, "Nodes") : null
    };
}
static object CyclePower(IntegratedAutomaticOperationRuntimeEngine engine)
{
    var cycle = Canonical(engine).Control.ProtectedControl.FullPlant.IntegratedCycle;
    var h = cycle.HeatBalance;
    return new
    {
        NuclearW = h.NuclearHeatInputPower.Watts,
        PrimaryBoundaryW = h.PrimaryBoundaryNetExternalPower.Watts,
        GenericHeatW = h.GenericPlantHeatSourcePower.Watts,
        PumpHydraulicW = h.PumpHydraulicPowerExchange.Watts,
        FeedwaterConditioningW = h.FeedwaterConditioningPower.Watts,
        CondenserW = h.CondenserHeatRejectionPower.Watts,
        TurbineShaftW = h.TurbineShaftPower.Watts,
        GeneratorMechanicalW = h.GeneratorMechanicalInputPower.Watts,
        ElectricalW = h.ElectricalExportPower.Watts,
        GeneratorLossW = h.GeneratorConversionLossPower.Watts,
        PassiveLossW = h.PassiveRotorMechanicalLossPower.Watts,
        ThermofluidExpectedW = h.ThermofluidExpectedExternalPower.Watts,
        NetExternalW = h.NetReactorToGridExternalPower.Watts,
        StoredEnergyChangeJ = h.CoupledStoredEnergyChange.Joules,
        InitialThermofluidJ = h.InitialThermofluidStoredEnergy.Joules,
        FinalThermofluidJ = h.FinalThermofluidStoredEnergy.Joules,
        InitialRotorJ = h.InitialRotorKineticEnergy.Joules,
        FinalRotorJ = h.FinalRotorKineticEnergy.Joules,
        ClosureJ = h.FullEnergyPathClosureResidualJoules,
        ExternalMassKgS = h.ExternalMassFlowRate.KilogramsPerSecond
    };
}
// Reads the step's own snapshot. The main-steam valve snapshots and the stage-flow resolver both evaluate the
// protected/faulted commanded plant state of the same step, so these are the effective (rate-limited) positions.
static object StageFlow(IntegratedAutomaticOperationRuntimeEngine engine)
{
    var control = Canonical(engine).Control.ProtectedControl;
    var turbine = control.FullPlant.IntegratedCycle.TurbineExpansion;
    var stage = turbine.StageGroups.Single();
    var definition = turbine.Definition.StageGroups.Single();
    var train = turbine.MainSteamNetwork.AdmissionTrains.Single();
    var committed = engine.CurrentState.PlantState.PlantState;
    object Valve(MainSteamValveSnapshot valve)
    {
        var state = committed.GetValve(valve.ValveId);
        return new
        {
            valve.ValveId,
            EffectivePosition = valve.EffectivePosition.Fraction,
            FlowCoefficient = valve.FlowCoefficient.Fraction,
            PressureDifferencePa = valve.PressureDifference.Pascals,
            MassFlowKgS = valve.MassFlowRate.KilogramsPerSecond,
            ResistancePaS2Kg2 = committed.Definition.GetValve(valve.ValveId).Pipe.Resistance.PascalSecondsSquaredPerKilogramSquared,
            CommittedPosition = state.Position.Fraction,
            state.IsFailSafeActive,
            RequestedPositions = control.TurbineSecondary.ControlAndActuator.ActuatorCommands.ValveCommands
                .Where(c => c.ValveId == valve.ValveId).Select(c => new { c.ActuatorId, Requested = c.RequestedPosition.Fraction })
        };
    }
    return new
    {
        train.TrainId,
        Stop = Valve(train.StopValve),
        Control = Valve(train.ControlValve),
        Admission = Valve(train.AdmissionValve),
        StopToControlContinuityKgS = train.StopToControlContinuityResidual.KilogramsPerSecond,
        ControlToAdmissionContinuityKgS = train.ControlToAdmissionContinuityResidual.KilogramsPerSecond,
        stage.InletNodeId,
        stage.ExhaustNodeId,
        CommandedMassFlowKgS = stage.CommandedMassFlowRate.KilogramsPerSecond,
        EffectiveMassFlowKgS = stage.EffectiveMassFlowRate.KilogramsPerSecond,
        InletPressurePa = stage.InletPressure.Pascals,
        ExhaustPressurePa = stage.ExhaustPressure.Pascals,
        InletPhase = stage.InletPhase.ToString(),
        InletQuality = stage.InletVaporQuality?.Fraction,
        ExpansionResistancePaS2Kg2 = definition.ExpansionResistance?.PascalSecondsSquaredPerKilogramSquared,
        AdmissionPhasePolicy = definition.AdmissionPhasePolicy.ToString(),
        stage.TripBlocked,
        control.Arbitration.TurbineAdmissionOpeningInhibited,
        control.Arbitration.StopValvesForcedClosed
    };
}
static object Extra(IntegratedAutomaticOperationRuntimeEngine engine, Dictionary<string, ThermalPoint> previous, Dictionary<string, double> fluidTemperatures)
{
    var cycle = Canonical(engine).Control.ProtectedControl.FullPlant.IntegratedCycle;
    var plant = engine.CurrentState.PlantState.PlantState;
    double TemperatureAt(string id) => fluidTemperatures.TryGetValue(id, out var t) ? t : previous[id].TemperatureK;
    var stage = cycle.TurbineExpansion.StageGroups.Single();
    var condenser = cycle.Condenser.Condensers.Single();
    var rotor = cycle.TurbineExpansion.Rotors.Single();
    var generator = cycle.Generators.Single();
    var governor = Canonical(engine).Control.ProtectedControl.TurbineSecondary.ControlAndActuator.Controllers.GetDiagnostic("speed-control");
    return new
    {
        ThermalBefore = previous.Values.OrderBy(b => b.Id, StringComparer.Ordinal),
        ThermalAfter = Thermal(engine).Values.OrderBy(b => b.Id, StringComparer.Ordinal),
        HeatTransfers = plant.Definition.HeatTransfers.Select(h => new
        {
            h.Id, h.FromDomainId, h.ToDomainId, ConductanceWK = h.Conductance.WattsPerKelvin,
            FromK = TemperatureAt(h.FromDomainId), ToK = TemperatureAt(h.ToDomainId)
        }),
        ChannelHeat = cycle.PrimaryCircuit.ChannelGroups.Groups.Select(g => new
        {
            g.GroupId, NuclearW = g.TotalNuclearHeatPower.Watts, FuelW = g.FuelHeatPower.Watts,
            StructureW = g.StructureHeatPower.Watts, CoolantW = g.CoolantHeatPower.Watts
        }),
        HydraulicNumerics = cycle.PrimaryCircuit.HydraulicNumerics,
        Mechanical = new
        {
            TurbineTorqueNm = rotor.TurbineTorque.NewtonMetres,
            ExternalLoadTorqueNm = rotor.EffectiveExternalLoadTorque.NewtonMetres,
            LossTorqueNm = rotor.PassiveMechanicalLossTorque.NewtonMetres,
            NetTorqueNm = rotor.NetTorque.NewtonMetres,
            InitialOmega = rotor.InitialAngularSpeed.RadiansPerSecond,
            FinalOmega = rotor.FinalAngularSpeed.RadiansPerSecond,
            RatedOmega = rotor.RatedAngularSpeed.RadiansPerSecond,
            InertiaKgM2 = rotor.MomentOfInertia.KilogramSquareMetres,
            GeneratorTorqueNm = generator.EffectiveElectromagneticTorque.NewtonMetres,
            StageIdealWorkJKg = stage.EffectiveIdealSpecificWork.JoulesPerKilogram,
            StageEfficiency = cycle.TurbineExpansion.Definition.StageGroups.Single().Efficiency.Fraction,
            stage.TripBlocked, stage.ThermodynamicWorkLimited,
            TorqueReferenceAboveRated = rotor.InitialAngularSpeed > rotor.RatedAngularSpeed,
            rotor.ExternalLoadTorqueLimitedAtZeroSpeed, rotor.PassiveMechanicalLossTorqueLimitedAtZeroSpeed,
            Governor = governor
        },
        Stage = new
        {
            VaporMassKgS = stage.EffectiveMassFlowRate.KilogramsPerSecond,
            ExhaustEnergyW = stage.ExhaustEnergyFlowRate.Watts,
            stage.ExhaustNodeId
        },
        Condenser = new
        {
            condenser.SteamSpaceNodeId, MassKgS = condenser.ActualCondensationMassFlowRate.KilogramsPerSecond,
            SteamEnergyW = condenser.SteamEnergyRemovalRate.Watts,
            SteamAdvectedJKg = condenser.SteamAdvectedSpecificEnergy.JoulesPerKilogram,
            CondensateAdvectedJKg = condenser.CondensateAdvectedSpecificEnergy.JoulesPerKilogram,
            HeatRejectionW = condenser.HeatRejectionPower.Watts,
            EffectiveCoolingW = condenser.EffectiveHeatRejectionCapacity.Watts,
            condenser.ActiveCondensationLimits,
            CoolingActiveLimits = cycle.Condenser.CoolingBoundaries.Single().ActiveHeatRejectionLimits
        },
        BypassMassKgS = cycle.Condenser.TotalTurbineBypassMassFlowRate.KilogramsPerSecond,
        BypassEnergyW = cycle.Condenser.TotalTurbineBypassAdvectedEnergyTransferRate.Watts
    };
}
file sealed record Domain(double[] Coordinates, double[] Operating, double FluidRadius, double OperatingRadius);
internal sealed record Request(string Id, double[] Coordinates, double[] OperatingPointFractions);
internal sealed record ThermalPoint(string Id, double EnergyJ, double TemperatureK);
internal sealed class Rejected(string reason) : Exception(reason);
