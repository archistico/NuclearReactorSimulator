using System.Text;
using System.Text.Json;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.PreStartup;
using NuclearReactorSimulator.Application.Scenarios.Recording;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Control;
using NuclearReactorSimulator.Domain.Physics.Control.TurbineSecondary;
using NuclearReactorSimulator.Domain.Physics.Electrical;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Physics.Reactor.ControlRods;
using NuclearReactorSimulator.Domain.Physics.Reactor.PrimaryCircuit.SteamDrums;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Condenser;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Turbine;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Plant;
using Xunit;

namespace NuclearReactorSimulator.Application.Tests.Scenarios.Gameplay;

/// <summary>
/// Fifth R3 short qualification, on the integrated candidate of the confirmed equilibrium. Steps, limits and fingerprints are
/// those of Requalification 2. That gate changed only the thermodynamic closure; this candidate also declares another
/// starting point, the pressure-balanced recirculation and a governor that follows the requested power; one more check shows that these are the only differences from exact-v9.
/// The test writes the evidence of every step before it asserts; the protocol console judges that evidence again.
/// </summary>
public sealed class M10R3ConfirmedCandidateQualificationTests
{
    private const string OutputVariable = "NRS_R3_QUALIFICATION119_OUTPUT";
    private const string RecipeEvidence = "eng/frozen-evidence/r3-balanced-equilibrium103/point.json";
    private const int IdentitySteps = 128;
    private const int HealthSteps = 12_000;
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);

    /// <summary>The declared starting point: the only inputs, with the closure, that the composition leaves open.</summary>
    private sealed record StartingPoint(double Neutron, double ControlValve, double CondensatePump, double FeedwaterPump, double FuelCelsius, double StructureCelsius, OperationalFluidNodeSeed[] Nodes);

    private sealed record IdentityRow(int Step, string First, string Second);

    private sealed record HealthRow(int Step, double ElectricalMwe, double PumpKgS, double DrumLevel, double Governor, double MoistureDrainKgS,
        double TransferMismatchKgS, double StageOwnershipW, double MassClosureKg, double EnergyClosureJ, double BalanceMassKgS, double BalancePowerW,
        bool Trip, bool BreakerClosed, long RollbackSteps, long FallbackCommitViolations, long UnsafeCommitViolations, long UntargetedBranchDisagreementSteps)
    {
        public bool WithinLimits() =>
            ElectricalMwe is >= 4.99d and <= 5.01d && PumpKgS is >= 99.9d and <= 100.1d && DrumLevel is >= 0.49d and <= 0.51d && Governor is >= 29.27d and <= 29.30d
            && MoistureDrainKgS is > 0d and < double.PositiveInfinity && TransferMismatchKgS <= 1e-8d && StageOwnershipW <= 1e-3d && MassClosureKg <= 1e-6d
            && EnergyClosureJ <= 1e-2d && BalanceMassKgS <= 1e-8d && BalancePowerW <= 1e-3d && !Trip && BreakerClosed
            && RollbackSteps == 0 && FallbackCommitViolations == 0 && UnsafeCommitViolations == 0 && UntargetedBranchDisagreementSteps == 0;
    }

    [Fact(Explicit = true)]
    public void Composition_WithExactV9InputsEqualsCanonicalExactV9() =>
        AssertIdentity("01-baseline-equivalence.jsonl",
            Engine(new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory().CreateRuntimeEngine()),
            Compose(WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain, SteamDrumLiquidRecirculationMode.CirculationDemandBalanced, TurbineGovernorIntegralReferenceMode.SynchronousSpeedWhenParalleled, CondenserDrivingTemperatureMode.SteamSpaceTemperature, ExactV9()));

    [Fact(Explicit = true)]
    public void Composition_WithDeclaredInputsEqualsIntegratedCandidate() =>
        AssertIdentity("02-candidate-composition.jsonl",
            Candidate(),
            Compose(WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain, SteamDrumLiquidRecirculationMode.PressureBalancedCirculation, TurbineGovernorIntegralReferenceMode.RequestedPowerWhenParalleled, CondenserDrivingTemperatureMode.SaturationAtSteamSpacePressure, Confirmed()));

    [Fact(Explicit = true)]
    public void Candidate_RepeatsDeterministically() =>
        AssertIdentity("03-deterministic-repeat.jsonl", Candidate(), Candidate());

    [Fact(Explicit = true)]
    public void Candidate_Holds120SecondsInsideEveryLimit() =>
        Assert.All(RunHealth("04-candidate-health.jsonl", Candidate()), static row => Assert.True(row.WithinLimits(), row.ToString()));

    /// <summary>Negative control: the same limits still reject the earlier reference-consistent candidate.</summary>
    [Fact(Explicit = true)]
    public void PreviousCandidate_IsRejectedByTheSameLimits() =>
        Assert.Contains(
            RunHealth("05-previous-candidate-control.jsonl", Engine(DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentPostMoistureEquilibriumCandidateRuntimeEngine(RuntimeStep))),
            static row => !row.WithinLimits());

    private static IntegratedAutomaticOperationRuntimeEngine Candidate() =>
        Engine(DesktopSustainedGenerationInitialConditionFactory.CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(RuntimeStep));

    private static IntegratedAutomaticOperationRuntimeEngine Engine(IControlRoomRuntimeEngine engine)
    {
        var typed = Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(engine);
        Assert.Equal(RuntimeStep, typed.FixedDeltaTime);
        return typed;
    }

    /// <summary>Compares the full canonical state and the published fingerprint used by the earlier R3 gates.</summary>
    private static void AssertIdentity(string file, IntegratedAutomaticOperationRuntimeEngine first, IntegratedAutomaticOperationRuntimeEngine second)
    {
        static string Identity(IntegratedAutomaticOperationRuntimeEngine engine)
        {
            var snapshot = engine.Step(ControlRoomRunState.Running);
            return ControlRoomSnapshotFingerprint.Compute(snapshot) + "/" + R3HFeasibilityHarness.Hash(R3HFeasibilityHarness.StateJson(engine));
        }

        var rows = Enumerable.Range(1, IdentitySteps).Select(step => new IdentityRow(step, Identity(first), Identity(second))).ToArray();
        Write(file, rows);
        Assert.All(rows, static row => Assert.Equal(row.First, row.Second));
    }

    private static List<HealthRow> RunHealth(string file, IntegratedAutomaticOperationRuntimeEngine engine)
    {
        var telemetryProbe = new DesktopHydraulicProductionTelemetryProbe();
        var rows = new List<HealthRow>(HealthSteps);
        for (var step = 1; step <= HealthSteps; step++)
        {
            var snapshot = engine.Step(ControlRoomRunState.Running);
            telemetryProbe.Observe(engine);
            var telemetry = telemetryProbe.Snapshot();
            var protectedControl = engine.LatestCanonicalSnapshot.Control.ProtectedControl;
            var plant = protectedControl.FullPlant;
            var generator = Assert.Single(snapshot.Electrical.Generators);
            var drum = Assert.Single(plant.IntegratedCycle.PrimaryCircuit.SteamDrums.Drums);
            var stage = Assert.Single(plant.IntegratedCycle.TurbineExpansion.StageGroups);
            rows.Add(new(step,
                generator.ElectricalOutput.NumericValue ?? double.NaN,
                plant.IntegratedCycle.PrimaryCircuit.MainCirculation.TotalPumpMassFlowRate.KilogramsPerSecond,
                drum.LiquidLevelFraction.Fraction,
                protectedControl.TurbineSecondary.ControlAndActuator.Controllers.GetDiagnostic("speed-control").Output,
                stage.MoistureDrainMassFlowRate.KilogramsPerSecond,
                Math.Abs(stage.TotalTransferredMassFlowRate.KilogramsPerSecond - stage.CommandedMassFlowRate.KilogramsPerSecond),
                Math.Abs(stage.TurbineEnergyOwnershipResidual.Watts),
                Math.Abs(plant.HeatBalance.MassClosureResidualKilograms),
                Math.Abs(plant.HeatBalance.FullEnergyPathClosureResidualJoules),
                Math.Abs(plant.IntegratedCycle.ThermofluidAudit.BalanceMassRateResidualKilogramsPerSecond),
                Math.Abs(plant.IntegratedCycle.ThermofluidAudit.BalancePowerResidualWatts),
                snapshot.AnyTripActive, generator.BreakerClosed,
                telemetry.RollbackSteps, telemetry.FallbackCommitViolations, telemetry.UnsafeCommitViolations, telemetry.UntargetedBranchDisagreementSteps));
        }

        Write(file, rows);
        return rows;
    }

    private static void Write<T>(string name, IEnumerable<T> rows)
    {
        var output = Environment.GetEnvironmentVariable(OutputVariable);
        Assert.False(string.IsNullOrEmpty(output), $"Set {OutputVariable} only from the R3 qualification runner.");
        Directory.CreateDirectory(output!);
        var options = new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };
        using var stream = new FileStream(Path.Combine(output!, name), FileMode.CreateNew);
        stream.Write(Encoding.UTF8.GetBytes(string.Concat(rows.Select(row => JsonSerializer.Serialize(row, options) + "\n"))));
    }

    /// <summary>Reads the starting point from the frozen confirmation, not from the production factory under test.</summary>
    private static StartingPoint Confirmed()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(Path.Combine(R3HFeasibilityHarness.Root, RecipeEvidence)));
        var values = recipe.RootElement.GetProperty("Operating").EnumerateArray().Select(static v => v.GetDouble()).ToArray();
        var nodes = recipe.RootElement.GetProperty("Nodes").EnumerateArray().Select(static node => (OperationalFluidNodeSeed)new OperationalFluidNodeSeed.ConservedInventory(
            node.GetProperty("Id").GetString()!, node.GetProperty("Mass").GetDouble(), node.GetProperty("Energy").GetDouble(),
            node.GetProperty("Pressure").GetDouble(), node.GetProperty("Temperature").GetDouble(), Enum.Parse<FluidPhase>(node.GetProperty("Phase").GetString()!),
            node.GetProperty("Quality").ValueKind == JsonValueKind.Null ? null : node.GetProperty("Quality").GetDouble())).ToArray();
        return new(values[3], values[0], values[1], values[2], values[4], values[5], nodes);
    }

    /// <summary>The authored exact-v9 inputs, as in Requalification 2.</summary>
    private static StartingPoint ExactV9() => new(
        0.3297117650655722d, 29.281329697436618d, 42.966515369975916d, 96.930826801569154d, 305.62514906467646d, 289.13956081139787d,
        [
            new OperationalFluidNodeSeed.SaturatedMixture("suction", 6.416459281680372d, 0d),
            new OperationalFluidNodeSeed.SubcooledLiquid("pressure", 280.1582998275795d, 0.0002203018767873456d),
            new OperationalFluidNodeSeed.SaturatedMixture("outlet", 6.666459281680372d, 0.21514191259171503d),
            new OperationalFluidNodeSeed.SaturatedMixture("steam", 6.398665756944915d, 0.99978878048067332d),
            new OperationalFluidNodeSeed.SaturatedMixture("header", 6.2474207966935325d, 0.99802224982943177d),
            new OperationalFluidNodeSeed.SaturatedMixture("stop-out", 6.0694855493389648d, 0.99600970115709719d),
            new OperationalFluidNodeSeed.SaturatedMixture("control-out", 3.9941878857133641d, 0.97776527205630726d),
            new OperationalFluidNodeSeed.SaturatedMixture("turbine-inlet", 3.8162526383587956d, 0.97666768842836382d),
            new OperationalFluidNodeSeed.SaturatedMixture("exhaust", 0.008438344971042927d, 0.87290510788436326d),
            new OperationalFluidNodeSeed.SaturatedMixture("hotwell", 0.010808002980612689d, 0d),
            new OperationalFluidNodeSeed.SubcooledLiquid("feedwater-inventory", 47.37848866583073d, 0.000003024302581887423d),
        ]);

    /// <summary>Every other setting is the literal exact-v9 composition of Requalification 2.</summary>
    private static IntegratedAutomaticOperationRuntimeEngine Compose(WaterSteamThermodynamicClosureMode closureMode, SteamDrumLiquidRecirculationMode recirculationMode, TurbineGovernorIntegralReferenceMode governorMode, CondenserDrivingTemperatureMode condenserMode, StartingPoint start)
    {
        // The limits of the main loop belong to the same candidate as its condenser law.
        var candidate = condenserMode == CondenserDrivingTemperatureMode.SaturationAtSteamSpacePressure;
        return Assert.IsType<IntegratedAutomaticOperationRuntimeEngine>(
            ColdShutdownInitialConditionFactory.CreateRuntimeEngineForOperationalSeed(
                NeutronPopulation.FromRelative(start.Neutron),
                mainCirculationRunning: true,
                initialRodPosition: ControlRodPosition.FromPercentWithdrawn(50d),
                initialPrimaryTemperatureCelsius: 280d,
                turbineStartupLineup: true,
                initialRotorSpeedRpm: 3_000d,
                initialGeneratorBreakerClosed: true,
                initialRequestedElectricalPowerMegawatts: 5d,
                initialCondenserCoolingPowerMegawatts: 40d,
                initialTurbineSpeedSetpointRpm: 3_000d,
                initialControlValvePercentOpen: start.ControlValve,
                initialHeaderSteamTemperatureCelsius: 278.5d,
                initialStopOutletSteamTemperatureCelsius: 276.755d,
                initialControlOutletSteamTemperatureCelsius: 249.5d,
                initialTurbineInletSteamTemperatureCelsius: 246.5d,
                primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared: 25d,
                mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared: 25d,
                mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared: 850d,
                turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared: 1_000d,
                speedControllerIntegralGainPerSecond: 0.02d,
                speedControllerDerivativeGainSeconds: 0.2d,
                hotwellControllerProportionalGain: -0.01d,
                includeTurbineShaftPowerInstrumentation: true,
                maximumCondenserMassFlowRateKilogramsPerSecond: 20d,
                condenserInstalledHeatRejectionCapacityMegawatts: 40d,
                condenserOverallHeatTransferConductanceMegawattsPerKelvin: 1.225d,
                condenserCoolingWaterTemperatureCelsius: 20d,
                usePressureResolvedCondenserCondensateEnergy: true,
                secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared: 500d,
                initialCondensatePumpPercent: start.CondensatePump,
                initialFeedwaterPumpPercent: start.FeedwaterPump,
                levelControllerIntegralGainPerSecond: 0.001d,
                hotwellControllerIntegralGainPerSecond: -0.000001d,
                exhaustSteamSpaceVolumeCubicMetres: 1_000d,
                pressurizedSteamPathNodeVolumeCubicMetres: 100d,
                turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared: 21_400d,
                useThermodynamicTurbineWork: true,
                turbineStageEfficiencyPercent: 86d,
                generatorMaximumSynchronizingCorrectionPowerMegawatts: 0.5d,
                generatorFrequencyDampingPowerAtOneHertzSlipMegawatts: 2d,
                secondaryPumpsHaveDischargeCheckValves: true,
                includeEnhancedSecondaryProtections: true,
                secondaryValveTravelRate: ActuatorTravelRate.FromFractionPerSecond(0.5d),
                secondaryPumpTravelRate: ActuatorTravelRate.FromFractionPerSecond(0.25d),
                governorFullLoadSpeedReferenceRiseRpm: 1.5d,
                steamDrumLiquidRecirculationMode: recirculationMode,
                steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared: 100d,
                includeCoreThermalCoupling: true,
                primaryOperationalFlowDisplayLagSeconds: 0.5d,
                initialSteamDrumLiquidLevelFraction: 0.5d,
                useVaporFractionLimitedTurbineAdmission: true,
                turbineRotorRatedSpeedMechanicalLossMegawatts: 0.5d,
                deterministicSeedStepCount: 2,
                turbineStopValveTravelRate: ActuatorTravelRate.FromFractionPerSecond(0.5d),
                generatorMaximumElectricalPowerMegawatts: 10d,
                generatorGridPowerFlowMode: SynchronousGridPowerFlowMode.Bidirectional,
                includeEvidenceDerivedElectricalProtections: true,
                includeMainSteamHeaderRelief: true,
                includeTurbineBypass: true,
                useEnthalpyTransportForPassivePipesAndValves: true,
                useEnthalpyTransportForRemainingNonTurbinePaths: true,
                useEnthalpyTransportForTurbineExpansion: true,
                useHybridSemiImplicitHydraulics: false,
                runtimeStep: RuntimeStep,
                useFourNodeBranchContinuityShadowIntegration: false,
                useFourNodeBranchContinuityCorrectedCommitOptIn: true,
                thermodynamicClosureMode: closureMode,
                initialFuelTemperatureCelsiusOverride: start.FuelCelsius,
                initialStructureTemperatureCelsiusOverride: start.StructureCelsius,
                initialFluidNodeSeeds: start.Nodes,
                governorIntegralReferenceMode: governorMode,
                condenserDrivingTemperatureMode: condenserMode,
                mainCirculationLinearFlowLimit: candidate ? MassFlowRate.FromKilogramsPerSecond(40d) : null,
                includeMainCirculationPumpStoppedScram: candidate,
                turbineAdmissionPhasePolicyOverride: TurbineAdmissionPhasePolicy.VaporMassFractionLimitedWithMoistureDrain,
                turbineMoistureDrainNodeId: "hotwell"));
    }
}
