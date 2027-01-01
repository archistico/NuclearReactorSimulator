using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios;
using NuclearReactorSimulator.Domain.Physics.Control;
using NuclearReactorSimulator.Domain.Physics.Control.Alarms;
using NuclearReactorSimulator.Domain.Physics.Control.Protection;
using NuclearReactorSimulator.Domain.Physics.Control.ReactorPrimary;
using NuclearReactorSimulator.Domain.Physics.Control.TurbineSecondary;
using NuclearReactorSimulator.Domain.Physics.Electrical;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Instrumentation;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Physics.Reactor.ControlRods;
using NuclearReactorSimulator.Domain.Physics.Reactor.IodineXenon;
using NuclearReactorSimulator.Domain.Physics.Reactor.Core;
using NuclearReactorSimulator.Domain.Physics.Reactor.Core.Channels;
using NuclearReactorSimulator.Domain.Physics.Reactor.Neutronics;
using NuclearReactorSimulator.Domain.Physics.Reactor.PrimaryCircuit.Boundaries;
using NuclearReactorSimulator.Domain.Physics.Reactor.PrimaryCircuit.Circulation;
using NuclearReactorSimulator.Domain.Physics.Reactor.PrimaryCircuit.Integration;
using NuclearReactorSimulator.Domain.Physics.Reactor.PrimaryCircuit.SteamDrums;
using NuclearReactorSimulator.Domain.Physics.Reactor.ThermalPower;
using NuclearReactorSimulator.Domain.Physics.Thermal;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Condenser;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Feedwater;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Integration;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.MainSteam;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Turbine;
using NuclearReactorSimulator.Domain.Plant;
using NuclearReactorSimulator.Simulation.Physics.Control;
using NuclearReactorSimulator.Simulation.Physics.Control.Alarms;
using NuclearReactorSimulator.Simulation.Physics.Control.Integration;
using NuclearReactorSimulator.Simulation.Physics.Control.Protection;
using NuclearReactorSimulator.Simulation.Physics.Control.ReactorPrimary;
using NuclearReactorSimulator.Simulation.Physics.Control.TurbineSecondary;
using NuclearReactorSimulator.Simulation.Physics.Electrical;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Instrumentation;
using NuclearReactorSimulator.Simulation.Physics.Reactor.PrimaryCircuit.Boundaries;
using NuclearReactorSimulator.Simulation.Physics.Reactor.PrimaryCircuit.Integration;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.Condenser;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.Feedwater;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.Integration;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.MainSteam;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.Turbine;

namespace NuclearReactorSimulator.Application.Scenarios.PreStartup;

/// <summary>
/// M7.2 canonical built-in cold-shutdown/pre-start recipe. The recipe composes fresh M1-M5 owners and uses the validated
/// simplified water/steam closure; it does not deserialize or patch individual authoritative states after construction.
/// </summary>
public sealed class ColdShutdownInitialConditionFactory : IVersionedInitialConditionFactory
{
    private static readonly TimeSpan RuntimeStep = TimeSpan.FromMilliseconds(10d);

    public InitialConditionDescriptor Descriptor { get; } = new(
        ColdShutdownPreStartupProgram.InitialCondition,
        "Cold Shutdown / Pre-Startup v1",
        "Cold, subcritical, turbine-stopped and generator-isolated educational plant condition with all modeled pumps and steam-admission valves initially stopped/closed.");

    public IControlRoomRuntimeEngine CreateRuntimeEngine()
        => CreateRuntimeEngineForOperationalSeed(NeutronPopulation.Zero, mainCirculationRunning: false);

    internal static IControlRoomRuntimeEngine CreateRuntimeEngineForOperationalSeed(
        NeutronPopulation initialNeutronPopulation,
        bool mainCirculationRunning)
        => CreateRuntimeEngineForOperationalSeed(
            initialNeutronPopulation,
            mainCirculationRunning,
            ControlRodPosition.FullyInserted,
            initialPrimaryTemperatureCelsius: 50d,
            turbineStartupLineup: false);

    internal static IControlRoomRuntimeEngine CreateRuntimeEngineForOperationalSeed(
        NeutronPopulation initialNeutronPopulation,
        bool mainCirculationRunning,
        ControlRodPosition initialRodPosition,
        double initialPrimaryTemperatureCelsius,
        bool turbineStartupLineup,
        double initialRotorSpeedRpm = 0d,
        bool initialGeneratorBreakerClosed = false,
        double initialRequestedElectricalPowerMegawatts = 0d,
        double initialCondenserCoolingPowerMegawatts = 0d,
        IodineXenonDefinition? iodineXenonDefinition = null,
        IodineXenonState? initialIodineXenonState = null,
        double? initialTurbineSpeedSetpointRpm = null,
        double? initialSteamPathTemperatureCelsius = null,
        double initialControlValvePercentOpen = 0d,
        double initialPrimaryLiquidCompressionFraction = 0.000001d,
        double? initialHeaderSteamTemperatureCelsius = null,
        double? initialStopOutletSteamTemperatureCelsius = null,
        double? initialControlOutletSteamTemperatureCelsius = null,
        double? initialTurbineInletSteamTemperatureCelsius = null,
        double primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared = 100_000d,
        double mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared = 100_000_000d,
        double mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared = 100_000d,
        double turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared = 100_000d,
        double speedControllerProportionalGain = 1d,
        double speedControllerIntegralGainPerSecond = 0d,
        double speedControllerDerivativeGainSeconds = 0d,
        double hotwellControllerProportionalGain = 0.01d,
        bool includeTurbineShaftPowerInstrumentation = false,
        double maximumCondenserMassFlowRateKilogramsPerSecond = 10d,
        double? condenserInstalledHeatRejectionCapacityMegawatts = null,
        double? condenserOverallHeatTransferConductanceMegawattsPerKelvin = null,
        double condenserCoolingWaterTemperatureCelsius = 20d,
        bool usePressureResolvedCondenserCondensateEnergy = false,
        double secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared = 100_000_000d,
        double initialCondensatePumpPercent = 0d,
        double initialFeedwaterPumpPercent = 0d,
        double levelControllerIntegralGainPerSecond = 0d,
        double hotwellControllerIntegralGainPerSecond = 0d,
        double exhaustSteamSpaceVolumeCubicMetres = 10d,
        double pressurizedSteamPathNodeVolumeCubicMetres = 10d,
        double? turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared = null,
        bool useThermodynamicTurbineWork = false,
        double turbineStageEfficiencyPercent = 80d,
        double? generatorMaximumSynchronizingCorrectionPowerMegawatts = null,
        double? generatorFrequencyDampingPowerAtOneHertzSlipMegawatts = null,
        bool secondaryPumpsHaveDischargeCheckValves = false,
        bool includeEnhancedSecondaryProtections = false,
        ActuatorTravelRate? secondaryValveTravelRate = null,
        ActuatorTravelRate? secondaryPumpTravelRate = null,
        double? governorFullLoadSpeedReferenceRiseRpm = null,
        SteamDrumLiquidRecirculationMode steamDrumLiquidRecirculationMode = SteamDrumLiquidRecirculationMode.LegacyReturnSplit,
        double? steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared = null,
        bool includeCoreThermalCoupling = false,
        double? primaryOperationalFlowDisplayLagSeconds = null,
        double? initialSteamDrumLiquidLevelFraction = null,
        bool useVaporFractionLimitedTurbineAdmission = false,
        double? turbineRotorRatedSpeedMechanicalLossMegawatts = null,
        int deterministicSeedStepCount = 1,
        ActuatorTravelRate? turbineStopValveTravelRate = null,
        double generatorMaximumElectricalPowerMegawatts = 1_000d,
        SynchronousGridPowerFlowMode generatorGridPowerFlowMode = SynchronousGridPowerFlowMode.GenerationOnly,
        bool includeEvidenceDerivedElectricalProtections = false,
        bool includeMainSteamHeaderRelief = false,
        bool includeTurbineBypass = false,
        bool useEnthalpyTransportForPassivePipesAndValves = false,
        bool useEnthalpyTransportForRemainingNonTurbinePaths = false,
        bool useEnthalpyTransportForTurbineExpansion = false,
        bool useHybridSemiImplicitHydraulics = false,
        TimeSpan? runtimeStep = null,
        bool useFourNodeBranchContinuityShadowIntegration = false,
        bool useFourNodeBranchContinuityCorrectedCommitOptIn = false,
        WaterSteamThermodynamicClosureMode thermodynamicClosureMode = WaterSteamThermodynamicClosureMode.HistoricalCorrelationTopology,
        double? initialPrimarySuctionCompressionFraction = null,
        double? initialPrimaryPressureCompressionFraction = null,
        double? initialPrimaryOutletSaturationPressureMegapascals = null,
        double? initialPrimaryOutletVaporQualityFraction = null,
        double? initialFuelTemperatureCelsiusOverride = null,
        double? initialStructureTemperatureCelsiusOverride = null,
        IReadOnlyCollection<OperationalFluidNodeSeed>? initialFluidNodeSeeds = null,
        TurbineGovernorIntegralReferenceMode governorIntegralReferenceMode = TurbineGovernorIntegralReferenceMode.EffectiveDroopSetpoint,
        TurbineAdmissionPhasePolicy? turbineAdmissionPhasePolicyOverride = null,
        string? turbineMoistureDrainNodeId = null,
        ControlRoomRuntimeCommandPolicy? commandPolicy = null,
        CondenserDrivingTemperatureMode condenserDrivingTemperatureMode = CondenserDrivingTemperatureMode.SteamSpaceTemperature,
        MassFlowRate? mainCirculationLinearFlowLimit = null,
        bool includeMainCirculationPumpStoppedScram = false,
        TurbineConeLawDefinition? turbineConeLaw = null,
        double? turbineAdmissionNodeVolumeCubicMetres = null)
    {
        var effectiveRuntimeStep = runtimeStep ?? RuntimeStep;
        if (effectiveRuntimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep), effectiveRuntimeStep, "Operational runtime timestep must be positive.");
        }

        if (deterministicSeedStepCount < 1 || deterministicSeedStepCount > 256)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deterministicSeedStepCount),
                deterministicSeedStepCount,
                "Operational-seed deterministic preconditioning must use between 1 and 256 fixed steps.");
        }

        var recipe = BuildRecipe(
            initialNeutronPopulation,
            mainCirculationRunning,
            initialRodPosition,
            initialPrimaryTemperatureCelsius,
            turbineStartupLineup,
            initialRotorSpeedRpm,
            initialGeneratorBreakerClosed,
            initialRequestedElectricalPowerMegawatts,
            initialCondenserCoolingPowerMegawatts,
            iodineXenonDefinition,
            initialIodineXenonState,
            initialTurbineSpeedSetpointRpm,
            initialSteamPathTemperatureCelsius,
            initialControlValvePercentOpen,
            initialPrimaryLiquidCompressionFraction,
            initialHeaderSteamTemperatureCelsius,
            initialStopOutletSteamTemperatureCelsius,
            initialControlOutletSteamTemperatureCelsius,
            initialTurbineInletSteamTemperatureCelsius,
            primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared,
            mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared,
            mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared,
            turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared,
            speedControllerProportionalGain,
            speedControllerIntegralGainPerSecond,
            speedControllerDerivativeGainSeconds,
            hotwellControllerProportionalGain,
            includeTurbineShaftPowerInstrumentation,
            maximumCondenserMassFlowRateKilogramsPerSecond,
            condenserInstalledHeatRejectionCapacityMegawatts,
            condenserOverallHeatTransferConductanceMegawattsPerKelvin,
            condenserCoolingWaterTemperatureCelsius,
            usePressureResolvedCondenserCondensateEnergy,
            secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared,
            initialCondensatePumpPercent,
            initialFeedwaterPumpPercent,
            levelControllerIntegralGainPerSecond,
            hotwellControllerIntegralGainPerSecond,
            exhaustSteamSpaceVolumeCubicMetres,
            pressurizedSteamPathNodeVolumeCubicMetres,
            turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared,
            useThermodynamicTurbineWork,
            turbineStageEfficiencyPercent,
            generatorMaximumSynchronizingCorrectionPowerMegawatts,
            generatorFrequencyDampingPowerAtOneHertzSlipMegawatts,
            secondaryPumpsHaveDischargeCheckValves,
            includeEnhancedSecondaryProtections,
            secondaryValveTravelRate,
            secondaryPumpTravelRate,
            governorFullLoadSpeedReferenceRiseRpm,
            steamDrumLiquidRecirculationMode,
            steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared,
            includeCoreThermalCoupling,
            primaryOperationalFlowDisplayLagSeconds,
            initialSteamDrumLiquidLevelFraction,
            useVaporFractionLimitedTurbineAdmission,
            turbineRotorRatedSpeedMechanicalLossMegawatts,
            turbineStopValveTravelRate,
            generatorMaximumElectricalPowerMegawatts,
            generatorGridPowerFlowMode,
            includeEvidenceDerivedElectricalProtections,
            includeMainSteamHeaderRelief,
            includeTurbineBypass,
            useEnthalpyTransportForPassivePipesAndValves,
            useEnthalpyTransportForRemainingNonTurbinePaths,
            useEnthalpyTransportForTurbineExpansion,
            useHybridSemiImplicitHydraulics,
            useFourNodeBranchContinuityShadowIntegration,
            useFourNodeBranchContinuityCorrectedCommitOptIn,
            thermodynamicClosureMode,
            initialPrimarySuctionCompressionFraction,
            initialPrimaryPressureCompressionFraction,
            initialPrimaryOutletSaturationPressureMegapascals,
            initialPrimaryOutletVaporQualityFraction,
            initialFuelTemperatureCelsiusOverride,
            initialStructureTemperatureCelsiusOverride,
            initialFluidNodeSeeds,
            governorIntegralReferenceMode,
            turbineAdmissionPhasePolicyOverride,
            turbineMoistureDrainNodeId,
            condenserDrivingTemperatureMode,
            mainCirculationLinearFlowLimit,
            includeMainCirculationPumpStoppedScram,
            turbineConeLaw,
            turbineAdmissionNodeVolumeCubicMetres ?? pressurizedSteamPathNodeVolumeCubicMetres);
        var solver = new IntegratedAutomaticOperationSolver(
            recipe.ReactorDefinition,
            recipe.SecondaryDefinition,
            recipe.ProtectionDefinition,
            recipe.AlarmDefinition,
            recipe.ThermodynamicModel,
            recipe.SignalSources);

        // M5.7 exposes immutable step snapshots rather than a separate arbitrary true-state snapshot constructor. Historical
        // initial-condition versions keep the one-step default exactly. New versioned operational seeds may request a small,
        // deterministic fixed-step preconditioning window so controller state, measured feedback and derived turbine inputs are
        // mutually committed before logical STEP 0 is exposed to the operator. These steps are part of the versioned initial
        // condition identity; they are not wall-clock warm-up and never advance the public logical-step counter.
        var seedState = recipe.State;
        IntegratedAutomaticOperationStepResult? seed = null;
        for (var step = 0; step < deterministicSeedStepCount; step++)
        {
            seed = solver.Step(seedState, recipe.Inputs, effectiveRuntimeStep);
            seedState = seed.CandidateState;
        }

        var committedSeed = seed ?? throw new InvalidOperationException("Operational seed preconditioning produced no committed step.");
        return new IntegratedAutomaticOperationRuntimeEngine(
            solver,
            committedSeed.CandidateState,
            recipe.Inputs,
            committedSeed.Snapshot,
            effectiveRuntimeStep,
            initialLogicalStep: 0,
            commandPolicy: commandPolicy);
    }

    private static Recipe BuildRecipe(
        NeutronPopulation initialNeutronPopulation,
        bool mainCirculationRunning,
        ControlRodPosition initialRodPosition,
        double initialPrimaryTemperatureCelsius,
        bool turbineStartupLineup,
        double initialRotorSpeedRpm,
        bool initialGeneratorBreakerClosed,
        double initialRequestedElectricalPowerMegawatts,
        double initialCondenserCoolingPowerMegawatts,
        IodineXenonDefinition? iodineXenonDefinition,
        IodineXenonState? initialIodineXenonState,
        double? initialTurbineSpeedSetpointRpm,
        double? initialSteamPathTemperatureCelsius,
        double initialControlValvePercentOpen,
        double initialPrimaryLiquidCompressionFraction,
        double? initialHeaderSteamTemperatureCelsius,
        double? initialStopOutletSteamTemperatureCelsius,
        double? initialControlOutletSteamTemperatureCelsius,
        double? initialTurbineInletSteamTemperatureCelsius,
        double primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared,
        double mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared,
        double mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared,
        double turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared,
        double speedControllerProportionalGain,
        double speedControllerIntegralGainPerSecond,
        double speedControllerDerivativeGainSeconds,
        double hotwellControllerProportionalGain,
        bool includeTurbineShaftPowerInstrumentation,
        double maximumCondenserMassFlowRateKilogramsPerSecond,
        double? condenserInstalledHeatRejectionCapacityMegawatts,
        double? condenserOverallHeatTransferConductanceMegawattsPerKelvin,
        double condenserCoolingWaterTemperatureCelsius,
        bool usePressureResolvedCondenserCondensateEnergy,
        double secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared,
        double initialCondensatePumpPercent,
        double initialFeedwaterPumpPercent,
        double levelControllerIntegralGainPerSecond,
        double hotwellControllerIntegralGainPerSecond,
        double exhaustSteamSpaceVolumeCubicMetres,
        double pressurizedSteamPathNodeVolumeCubicMetres,
        double? turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared,
        bool useThermodynamicTurbineWork,
        double turbineStageEfficiencyPercent,
        double? generatorMaximumSynchronizingCorrectionPowerMegawatts,
        double? generatorFrequencyDampingPowerAtOneHertzSlipMegawatts,
        bool secondaryPumpsHaveDischargeCheckValves,
        bool includeEnhancedSecondaryProtections,
        ActuatorTravelRate? secondaryValveTravelRate,
        ActuatorTravelRate? secondaryPumpTravelRate,
        double? governorFullLoadSpeedReferenceRiseRpm,
        SteamDrumLiquidRecirculationMode steamDrumLiquidRecirculationMode,
        double? steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared,
        bool includeCoreThermalCoupling,
        double? primaryOperationalFlowDisplayLagSeconds,
        double? initialSteamDrumLiquidLevelFraction,
        bool useVaporFractionLimitedTurbineAdmission,
        double? turbineRotorRatedSpeedMechanicalLossMegawatts,
        ActuatorTravelRate? turbineStopValveTravelRate,
        double generatorMaximumElectricalPowerMegawatts,
        SynchronousGridPowerFlowMode generatorGridPowerFlowMode,
        bool includeEvidenceDerivedElectricalProtections,
        bool includeMainSteamHeaderRelief,
        bool includeTurbineBypass,
        bool useEnthalpyTransportForPassivePipesAndValves,
        bool useEnthalpyTransportForRemainingNonTurbinePaths,
        bool useEnthalpyTransportForTurbineExpansion,
        bool useHybridSemiImplicitHydraulics,
        bool useFourNodeBranchContinuityShadowIntegration,
        bool useFourNodeBranchContinuityCorrectedCommitOptIn,
        WaterSteamThermodynamicClosureMode thermodynamicClosureMode,
        double? initialPrimarySuctionCompressionFraction,
        double? initialPrimaryPressureCompressionFraction,
        double? initialPrimaryOutletSaturationPressureMegapascals,
        double? initialPrimaryOutletVaporQualityFraction,
        double? initialFuelTemperatureCelsiusOverride,
        double? initialStructureTemperatureCelsiusOverride,
        IReadOnlyCollection<OperationalFluidNodeSeed>? initialFluidNodeSeeds,
        TurbineGovernorIntegralReferenceMode governorIntegralReferenceMode,
        TurbineAdmissionPhasePolicy? turbineAdmissionPhasePolicyOverride,
        string? turbineMoistureDrainNodeId,
        CondenserDrivingTemperatureMode condenserDrivingTemperatureMode,
        MassFlowRate? mainCirculationLinearFlowLimit,
        bool includeMainCirculationPumpStoppedScram,
        TurbineConeLawDefinition? turbineConeLaw,
        double turbineAdmissionNodeVolumeCubicMetres)
    {
        if ((iodineXenonDefinition is null) != (initialIodineXenonState is null))
        {
            throw new ArgumentException(
                "Iodine/xenon definition and initial state must either both be provided or both be omitted.",
                nameof(initialIodineXenonState));
        }

        var selectedPhaseHModeCount = (useHybridSemiImplicitHydraulics ? 1 : 0)
            + (useFourNodeBranchContinuityShadowIntegration ? 1 : 0)
            + (useFourNodeBranchContinuityCorrectedCommitOptIn ? 1 : 0);
        if (selectedPhaseHModeCount > 1)
        {
            throw new ArgumentException(
                "Legacy H.5 hybrid hydraulics, H.21 four-node shadow integration and H.22 corrected-commit integration are mutually exclusive numerical modes.");
        }

        if (!Enum.IsDefined(governorIntegralReferenceMode))
        {
            throw new ArgumentOutOfRangeException(
                nameof(governorIntegralReferenceMode),
                governorIntegralReferenceMode,
                "Unknown governor integral-reference mode.");
        }

        if (!double.IsFinite(initialCondenserCoolingPowerMegawatts) || initialCondenserCoolingPowerMegawatts < 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialCondenserCoolingPowerMegawatts),
                initialCondenserCoolingPowerMegawatts,
                "Initial condenser cooling power must be finite and non-negative.");
        }
        if (!double.IsFinite(turbineStageEfficiencyPercent)
            || turbineStageEfficiencyPercent <= 0d
            || turbineStageEfficiencyPercent > 100d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(turbineStageEfficiencyPercent),
                turbineStageEfficiencyPercent,
                "Operational-seed turbine-stage efficiency must be finite, greater than zero and no greater than 100 percent.");
        }

        if (!double.IsFinite(initialPrimaryTemperatureCelsius) || initialPrimaryTemperatureCelsius < 40d || initialPrimaryTemperatureCelsius > 300d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialPrimaryTemperatureCelsius),
                initialPrimaryTemperatureCelsius,
                "Operational seed primary temperature must be finite and between 40 and 300 °C.");
        }
        ValidateOptionalNonNegativeFinite(initialPrimarySuctionCompressionFraction, nameof(initialPrimarySuctionCompressionFraction));
        ValidateOptionalNonNegativeFinite(initialPrimaryPressureCompressionFraction, nameof(initialPrimaryPressureCompressionFraction));
        if (initialPrimaryOutletSaturationPressureMegapascals.HasValue
            && (!double.IsFinite(initialPrimaryOutletSaturationPressureMegapascals.Value)
                || initialPrimaryOutletSaturationPressureMegapascals.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialPrimaryOutletSaturationPressureMegapascals),
                initialPrimaryOutletSaturationPressureMegapascals,
                "Optional primary outlet saturation pressure must be finite and positive.");
        }
        if (initialPrimaryOutletVaporQualityFraction.HasValue
            && (!double.IsFinite(initialPrimaryOutletVaporQualityFraction.Value)
                || initialPrimaryOutletVaporQualityFraction.Value < 0d
                || initialPrimaryOutletVaporQualityFraction.Value > 1d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialPrimaryOutletVaporQualityFraction),
                initialPrimaryOutletVaporQualityFraction,
                "Optional primary outlet vapor quality must be finite and between zero and one.");
        }
        if (initialPrimaryOutletSaturationPressureMegapascals.HasValue
            != initialPrimaryOutletVaporQualityFraction.HasValue)
        {
            throw new ArgumentException(
                "Primary outlet saturation pressure and vapor quality overrides must either both be supplied or both be omitted.");
        }
        ValidateOptionalTemperatureOverride(initialFuelTemperatureCelsiusOverride, nameof(initialFuelTemperatureCelsiusOverride));
        ValidateOptionalTemperatureOverride(initialStructureTemperatureCelsiusOverride, nameof(initialStructureTemperatureCelsiusOverride));

        if (!double.IsFinite(initialRotorSpeedRpm) || initialRotorSpeedRpm < 0d || initialRotorSpeedRpm > 3_300d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialRotorSpeedRpm),
                initialRotorSpeedRpm,
                "Operational seed rotor speed must be finite and between 0 and 3300 rpm.");
        }
        var turbineSpeedSetpointRpm = initialTurbineSpeedSetpointRpm ?? initialRotorSpeedRpm;
        if (!double.IsFinite(turbineSpeedSetpointRpm) || turbineSpeedSetpointRpm < 0d || turbineSpeedSetpointRpm > 3_300d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialTurbineSpeedSetpointRpm),
                turbineSpeedSetpointRpm,
                "Operational seed turbine-speed setpoint must be finite and between 0 and 3300 rpm.");
        }
        if (governorFullLoadSpeedReferenceRiseRpm.HasValue
            && (!double.IsFinite(governorFullLoadSpeedReferenceRiseRpm.Value)
                || governorFullLoadSpeedReferenceRiseRpm.Value <= 0d
                || governorFullLoadSpeedReferenceRiseRpm.Value > 600d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(governorFullLoadSpeedReferenceRiseRpm),
                governorFullLoadSpeedReferenceRiseRpm,
                "Governor full-load speed-reference rise must be finite, greater than zero and no greater than 600 rpm.");
        }
        if (turbineRotorRatedSpeedMechanicalLossMegawatts.HasValue
            && (!double.IsFinite(turbineRotorRatedSpeedMechanicalLossMegawatts.Value)
                || turbineRotorRatedSpeedMechanicalLossMegawatts.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(turbineRotorRatedSpeedMechanicalLossMegawatts),
                turbineRotorRatedSpeedMechanicalLossMegawatts,
                "Rated-speed turbine-rotor mechanical-loss power must be finite and greater than zero when specified.");
        }
        if (initialSteamPathTemperatureCelsius.HasValue
            && (!double.IsFinite(initialSteamPathTemperatureCelsius.Value)
                || initialSteamPathTemperatureCelsius.Value < 40d
                || initialSteamPathTemperatureCelsius.Value > 300d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialSteamPathTemperatureCelsius),
                initialSteamPathTemperatureCelsius,
                "Operational seed steam-path temperature must be finite and between 40 and 300 °C when specified.");
        }
        ValidateOptionalSteamTemperature(initialHeaderSteamTemperatureCelsius, nameof(initialHeaderSteamTemperatureCelsius));
        ValidateOptionalSteamTemperature(initialStopOutletSteamTemperatureCelsius, nameof(initialStopOutletSteamTemperatureCelsius));
        ValidateOptionalSteamTemperature(initialControlOutletSteamTemperatureCelsius, nameof(initialControlOutletSteamTemperatureCelsius));
        ValidateOptionalSteamTemperature(initialTurbineInletSteamTemperatureCelsius, nameof(initialTurbineInletSteamTemperatureCelsius));
        if (!double.IsFinite(primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared)
            || primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared),
                primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared,
                "Primary-circulation pipe resistance must be finite and positive.");
        }
        if (!double.IsFinite(mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared)
            || mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared),
                mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared,
                "Main-circulation pump resistance must be finite and positive.");
        }
        if (!double.IsFinite(mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared)
            || mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared),
                mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared,
                "Main-steam hydraulic resistance must be finite and positive.");
        }
        if (!double.IsFinite(turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared)
            || turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared),
                turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared,
                "Turbine-admission valve hydraulic resistance must be finite and positive.");
        }
        if (!double.IsFinite(speedControllerProportionalGain) || speedControllerProportionalGain <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(speedControllerProportionalGain),
                speedControllerProportionalGain,
                "Turbine-speed controller proportional gain must be finite and positive.");
        }
        if (!double.IsFinite(speedControllerIntegralGainPerSecond) || speedControllerIntegralGainPerSecond < 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(speedControllerIntegralGainPerSecond),
                speedControllerIntegralGainPerSecond,
                "Turbine-speed controller integral gain must be finite and non-negative.");
        }
        if (!double.IsFinite(speedControllerDerivativeGainSeconds) || speedControllerDerivativeGainSeconds < 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(speedControllerDerivativeGainSeconds),
                speedControllerDerivativeGainSeconds,
                "Turbine-speed controller derivative gain must be finite and non-negative.");
        }
        if (!double.IsFinite(hotwellControllerProportionalGain))
        {
            throw new ArgumentOutOfRangeException(
                nameof(hotwellControllerProportionalGain),
                hotwellControllerProportionalGain,
                "Hotwell controller proportional gain must be finite.");
        }

        if (!double.IsFinite(maximumCondenserMassFlowRateKilogramsPerSecond) || maximumCondenserMassFlowRateKilogramsPerSecond <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumCondenserMassFlowRateKilogramsPerSecond),
                maximumCondenserMassFlowRateKilogramsPerSecond,
                "Maximum condenser mass flow must be finite and positive.");
        }
        if (condenserInstalledHeatRejectionCapacityMegawatts.HasValue
            && (!double.IsFinite(condenserInstalledHeatRejectionCapacityMegawatts.Value)
                || condenserInstalledHeatRejectionCapacityMegawatts.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(condenserInstalledHeatRejectionCapacityMegawatts),
                condenserInstalledHeatRejectionCapacityMegawatts,
                "Condenser installed heat-rejection capacity must be finite and positive when supplied.");
        }
        if (condenserOverallHeatTransferConductanceMegawattsPerKelvin.HasValue
            && (!double.IsFinite(condenserOverallHeatTransferConductanceMegawattsPerKelvin.Value)
                || condenserOverallHeatTransferConductanceMegawattsPerKelvin.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(condenserOverallHeatTransferConductanceMegawattsPerKelvin),
                condenserOverallHeatTransferConductanceMegawattsPerKelvin,
                "Condenser overall heat-transfer conductance must be finite and positive when supplied.");
        }
        if (!double.IsFinite(condenserCoolingWaterTemperatureCelsius) || condenserCoolingWaterTemperatureCelsius < -273.15d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(condenserCoolingWaterTemperatureCelsius),
                condenserCoolingWaterTemperatureCelsius,
                "Condenser cooling-water temperature must be finite and at or above absolute zero.");
        }
        if (!double.IsFinite(secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared)
            || secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared),
                secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared,
                "Secondary pump hydraulic resistance must be finite and positive.");
        }
        ValidatePercent(initialCondensatePumpPercent, nameof(initialCondensatePumpPercent));
        ValidatePercent(initialFeedwaterPumpPercent, nameof(initialFeedwaterPumpPercent));
        if (!double.IsFinite(levelControllerIntegralGainPerSecond) || levelControllerIntegralGainPerSecond < 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(levelControllerIntegralGainPerSecond),
                levelControllerIntegralGainPerSecond,
                "Drum-level controller integral gain must be finite and non-negative.");
        }
        if (!double.IsFinite(hotwellControllerIntegralGainPerSecond))
        {
            throw new ArgumentOutOfRangeException(
                nameof(hotwellControllerIntegralGainPerSecond),
                hotwellControllerIntegralGainPerSecond,
                "Hotwell controller integral gain must be finite.");
        }

        if (!double.IsFinite(initialControlValvePercentOpen)
            || initialControlValvePercentOpen < 0d
            || initialControlValvePercentOpen > 100d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialControlValvePercentOpen),
                initialControlValvePercentOpen,
                "Operational seed control-valve opening must be finite and between 0 and 100 percent.");
        }
        if (!double.IsFinite(initialPrimaryLiquidCompressionFraction)
            || initialPrimaryLiquidCompressionFraction < 0d
            || initialPrimaryLiquidCompressionFraction > 0.005d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialPrimaryLiquidCompressionFraction),
                initialPrimaryLiquidCompressionFraction,
                "Operational seed primary-liquid compression fraction must be finite and between 0 and 0.005.");
        }
        if (includeEvidenceDerivedElectricalProtections
            && (!includeEnhancedSecondaryProtections
                || generatorGridPowerFlowMode != SynchronousGridPowerFlowMode.Bidirectional))
        {
            throw new ArgumentException(
                "Evidence-derived electrical protections require enhanced secondary protection instrumentation and bidirectional generator/grid coupling.",
                nameof(includeEvidenceDerivedElectricalProtections));
        }

        if (!double.IsFinite(generatorMaximumElectricalPowerMegawatts) || generatorMaximumElectricalPowerMegawatts <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(generatorMaximumElectricalPowerMegawatts),
                generatorMaximumElectricalPowerMegawatts,
                "Generator maximum electrical power must be finite and greater than zero.");
        }
        if (!double.IsFinite(initialRequestedElectricalPowerMegawatts)
            || initialRequestedElectricalPowerMegawatts < 0d
            || initialRequestedElectricalPowerMegawatts > generatorMaximumElectricalPowerMegawatts)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialRequestedElectricalPowerMegawatts),
                initialRequestedElectricalPowerMegawatts,
                $"Operational seed requested electrical power must be finite and between 0 and {generatorMaximumElectricalPowerMegawatts:G17} MWe.");
        }
        if (initialRequestedElectricalPowerMegawatts > 0d && !initialGeneratorBreakerClosed)
        {
            throw new ArgumentException(
                "A non-zero operational-seed electrical load requires the generator breaker to be initially closed.",
                nameof(initialRequestedElectricalPowerMegawatts));
        }
        if (!double.IsFinite(exhaustSteamSpaceVolumeCubicMetres) || exhaustSteamSpaceVolumeCubicMetres <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(exhaustSteamSpaceVolumeCubicMetres),
                exhaustSteamSpaceVolumeCubicMetres,
                "Operational-seed condenser steam-space volume must be finite and greater than zero.");
        }
        if (!double.IsFinite(pressurizedSteamPathNodeVolumeCubicMetres) || pressurizedSteamPathNodeVolumeCubicMetres <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pressurizedSteamPathNodeVolumeCubicMetres),
                pressurizedSteamPathNodeVolumeCubicMetres,
                "Operational-seed pressurized steam-path node volume must be finite and greater than zero.");
        }
        if (!double.IsFinite(turbineAdmissionNodeVolumeCubicMetres) || turbineAdmissionNodeVolumeCubicMetres <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(turbineAdmissionNodeVolumeCubicMetres),
                turbineAdmissionNodeVolumeCubicMetres,
                "Operational-seed turbine-admission node volume must be finite and greater than zero.");
        }
        if (turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared.HasValue
            && (!double.IsFinite(turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared.Value)
                || turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared),
                turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared,
                "Operational-seed turbine expansion resistance must be finite and positive when specified.");
        }
        if (generatorMaximumSynchronizingCorrectionPowerMegawatts.HasValue
            != generatorFrequencyDampingPowerAtOneHertzSlipMegawatts.HasValue)
        {
            throw new ArgumentException(
                "Generator synchronizing phase and frequency coupling parameters must either both be supplied or both be omitted.",
                nameof(generatorMaximumSynchronizingCorrectionPowerMegawatts));
        }
        if (generatorMaximumSynchronizingCorrectionPowerMegawatts.HasValue
            && (!double.IsFinite(generatorMaximumSynchronizingCorrectionPowerMegawatts.Value)
                || generatorMaximumSynchronizingCorrectionPowerMegawatts.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(generatorMaximumSynchronizingCorrectionPowerMegawatts),
                generatorMaximumSynchronizingCorrectionPowerMegawatts,
                "Generator maximum synchronizing correction power must be finite and positive when specified.");
        }
        if (generatorFrequencyDampingPowerAtOneHertzSlipMegawatts.HasValue
            && (!double.IsFinite(generatorFrequencyDampingPowerAtOneHertzSlipMegawatts.Value)
                || generatorFrequencyDampingPowerAtOneHertzSlipMegawatts.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(generatorFrequencyDampingPowerAtOneHertzSlipMegawatts),
                generatorFrequencyDampingPowerAtOneHertzSlipMegawatts,
                "Generator frequency-damping power at one hertz slip must be finite and positive when specified.");
        }
        if (!Enum.IsDefined(generatorGridPowerFlowMode))
        {
            throw new ArgumentOutOfRangeException(
                nameof(generatorGridPowerFlowMode),
                generatorGridPowerFlowMode,
                "Generator/grid power-flow mode must be a defined value.");
        }
        if (generatorGridPowerFlowMode == SynchronousGridPowerFlowMode.Bidirectional
            && !generatorMaximumSynchronizingCorrectionPowerMegawatts.HasValue)
        {
            throw new ArgumentException(
                "Bidirectional generator/grid power flow requires an explicit synchronous-grid coupling definition.",
                nameof(generatorGridPowerFlowMode));
        }

        if (!Enum.IsDefined(steamDrumLiquidRecirculationMode))
        {
            throw new ArgumentOutOfRangeException(
                nameof(steamDrumLiquidRecirculationMode),
                steamDrumLiquidRecirculationMode,
                "Unknown operational-seed steam-drum liquid-recirculation mode.");
        }
        if (steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared.HasValue
            && (!double.IsFinite(steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared.Value)
                || steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared.Value <= 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared),
                steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared,
                "Steam-drum steam-source hydraulic resistance must be finite and positive when specified.");
        }
        if (initialSteamDrumLiquidLevelFraction.HasValue
            && (!double.IsFinite(initialSteamDrumLiquidLevelFraction.Value)
                || initialSteamDrumLiquidLevelFraction.Value <= 0d
                || initialSteamDrumLiquidLevelFraction.Value >= 1d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialSteamDrumLiquidLevelFraction),
                initialSteamDrumLiquidLevelFraction,
                "Operational-seed steam-drum liquid level must be finite and strictly between zero and one when specified.");
        }
        if (primaryOperationalFlowDisplayLagSeconds.HasValue
            && (!double.IsFinite(primaryOperationalFlowDisplayLagSeconds.Value)
                || primaryOperationalFlowDisplayLagSeconds.Value <= 0d
                || primaryOperationalFlowDisplayLagSeconds.Value > 10d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(primaryOperationalFlowDisplayLagSeconds),
                primaryOperationalFlowDisplayLagSeconds,
                "Primary operational-flow display lag must be finite, greater than zero and no greater than 10 seconds when specified.");
        }

        var thermodynamicModel = new SimplifiedWaterSteamThermodynamicModel(thermodynamicClosureMode);
        var passiveEnergyTransportMode = useEnthalpyTransportForPassivePipesAndValves
            ? FluidEnergyTransportMode.SpecificEnthalpy
            : FluidEnergyTransportMode.SpecificInternalEnergy;
        var remainingNonTurbineEnergyTransportMode = useEnthalpyTransportForRemainingNonTurbinePaths
            ? FluidEnergyTransportMode.SpecificEnthalpy
            : FluidEnergyTransportMode.SpecificInternalEnergy;
        var turbineEnergyTransportMode = useEnthalpyTransportForTurbineExpansion
            ? FluidEnergyTransportMode.SpecificEnthalpy
            : FluidEnergyTransportMode.SpecificInternalEnergy;
        var hydraulicNumericalCoupling = useFourNodeBranchContinuityCorrectedCommitOptIn
            ? HydraulicNumericalCouplingDefinition.H22FourNodeBranchContinuityCorrectedCommitOptIn
            : useFourNodeBranchContinuityShadowIntegration
                ? HydraulicNumericalCouplingDefinition.H19QualifiedFourNodeBranchContinuityShadowIntegrated
                : useHybridSemiImplicitHydraulics
                    ? HydraulicNumericalCouplingDefinition.CreateDeterministicHybridSemiImplicit(
                        predictedSubcooledPressureChangeTriggerFraction: 0.060d,
                        predictedHydraulicFlowChangeTriggerKilogramsPerSecond: 40d,
                        maximumCorrectorIterations: 72,
                        correctorRelaxationFactor: 0.15d,
                        correctorRelativePressureTolerance: 1e-5d,
                        correctorAbsoluteFlowToleranceKilogramsPerSecond: 1e-2d)
                    : HydraulicNumericalCouplingDefinition.ExplicitCommittedState;
        FluidNodeDefinition Node(string id, double volumeCubicMetres = 10d)
            => new(id, Volume.FromCubicMetres(volumeCubicMetres));
        PipeDefinition Pipe(
            string id,
            string from,
            string to,
            double resistance = 100_000d,
            FluidEnergyTransportMode? energyTransportMode = null,
            MassFlowRate? linearFlowLimit = null) => new(
            id,
            from,
            to,
            QuadraticHydraulicResistance.FromPascalSecondsSquaredPerKilogramSquared(resistance),
            energyTransportMode ?? passiveEnergyTransportMode,
            linearFlowLimit);
        ValveDefinition Valve(string id, string from, string to, double resistance = 100_000d) => new(
            id, Pipe($"{id}-path", from, to, resistance), ValveCharacteristic.Linear, ValveFailSafeAction.FailClosed);
        PumpDefinition Pump(
            string id,
            string from,
            string to,
            double boostMegapascals,
            double resistancePascalSecondsSquaredPerKilogramSquared = 100_000_000d,
            bool hasDischargeCheckValve = false,
            MassFlowRate? linearFlowLimit = null) => new(
            id,
            Pipe(
                $"{id}-path",
                from,
                to,
                resistancePascalSecondsSquaredPerKilogramSquared,
                remainingNonTurbineEnergyTransportMode,
                linearFlowLimit),
            PressureDifference.FromMegapascals(boostMegapascals),
            QuadraticHydraulicResistance.FromPascalSecondsSquaredPerKilogramSquared(resistancePascalSecondsSquaredPerKilogramSquared),
            PumpEfficiency.FromPercent(80d),
            hasDischargeCheckValve);

        var plant = new PlantDefinition(
            "educational-reference-plant",
            new[]
            {
                Node("suction"), Node("pressure"), Node("outlet"), Node("drum"), Node("steam", pressurizedSteamPathNodeVolumeCubicMetres),
                Node("header", pressurizedSteamPathNodeVolumeCubicMetres),
                Node("stop-out", pressurizedSteamPathNodeVolumeCubicMetres),
                Node("control-out", turbineAdmissionNodeVolumeCubicMetres),
                Node("turbine-inlet", turbineAdmissionNodeVolumeCubicMetres),
                Node("exhaust", exhaustSteamSpaceVolumeCubicMetres),
                Node("hotwell"), Node("feedwater-inventory"),
            },
            new[]
            {
                Pipe("channel", "pressure", "outlet", primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared, linearFlowLimit: mainCirculationLinearFlowLimit),
                Pipe("return", "outlet", "drum", primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared, linearFlowLimit: mainCirculationLinearFlowLimit),
                Pipe("main-steam-line", "steam", "header", mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared),
            },
            new[]
            {
                Valve("stop", "header", "stop-out", turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared),
                Valve("control", "stop-out", "control-out", turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared),
                Valve("admission", "control-out", "turbine-inlet", turbineAdmissionValveResistancePascalSecondsSquaredPerKilogramSquared),
            },
            new[]
            {
                Pump(
                    "pump",
                    "suction",
                    "pressure",
                    1d,
                    mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared,
                    linearFlowLimit: mainCirculationLinearFlowLimit),
                Pump("condensate-pump", "hotwell", "feedwater-inventory", 1d, secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared, secondaryPumpsHaveDischargeCheckValves),
                Pump("feedwater-pump", "feedwater-inventory", "drum", 7d, secondaryPumpResistancePascalSecondsSquaredPerKilogramSquared, secondaryPumpsHaveDischargeCheckValves),
            },
            new[]
            {
                new ThermalBodyDefinition("fuel", HeatCapacity.FromJoulesPerKelvin(10_000_000d)),
                new ThermalBodyDefinition("structure", HeatCapacity.FromJoulesPerKelvin(20_000_000d)),
            },
            includeCoreThermalCoupling
                ? new[]
                {
                    // Current sustained-operation seeds deposit 80% of fission heat in the two explicit solid
                    // inventories. Return that stored heat to the channel outlet through the existing conservative
                    // thermal-link owner; otherwise the coolant receives only its direct 20% deposition while the
                    // closed secondary cycle continues removing the full operating-point heat load from the drum.
                    new HeatTransferDefinition(
                        "fuel-to-coolant",
                        "fuel",
                        "outlet",
                        ThermalConductance.FromMegawattsPerKelvin(1d)),
                    new HeatTransferDefinition(
                        "structure-to-coolant",
                        "structure",
                        "outlet",
                        ThermalConductance.FromMegawattsPerKelvin(0.5d)),
                }
                : Array.Empty<HeatTransferDefinition>(),
            Array.Empty<HeatSourceDefinition>(),
            hydraulicNumericalCoupling);

        var authoredFluidNodeSeeds = initialFluidNodeSeeds is null
            ? new Dictionary<string, OperationalFluidNodeSeed>(StringComparer.Ordinal)
            : initialFluidNodeSeeds.ToDictionary(static item => item.NodeId, StringComparer.Ordinal);
        foreach (var nodeId in authoredFluidNodeSeeds.Keys)
        {
            _ = plant.GetFluidNode(nodeId);
        }

        FluidNodeState ResolveAuthoredFluidNode(string nodeId, Func<FluidNodeState> fallback)
        {
            if (!authoredFluidNodeSeeds.TryGetValue(nodeId, out var seed))
            {
                return fallback();
            }

            return seed switch
            {
                OperationalFluidNodeSeed.SaturatedMixture saturated => CreateSaturatedMixtureAtPressureAndQuality(
                    plant,
                    nodeId,
                    thermodynamicModel,
                    saturated.PressureMegapascals,
                    saturated.VaporQualityFraction),
                OperationalFluidNodeSeed.SubcooledLiquid subcooled => CreateSubcooledLiquid(
                    plant,
                    nodeId,
                    thermodynamicModel,
                    subcooled.TemperatureCelsius,
                    subcooled.CompressionFraction),
                OperationalFluidNodeSeed.ConservedInventory conserved => CreateConservedInventory(
                    plant,
                    thermodynamicModel,
                    conserved),
                _ => throw new InvalidOperationException($"Unsupported authored fluid-node seed type '{seed.GetType().Name}'."),
            };
        }

        var suctionCompressionFraction = initialPrimarySuctionCompressionFraction
            ?? initialPrimaryLiquidCompressionFraction;
        var pressureCompressionFraction = initialPrimaryPressureCompressionFraction
            ?? initialPrimaryLiquidCompressionFraction;
        var primaryLiquid = ResolveAuthoredFluidNode(
            "suction",
            () => CreateSubcooledLiquid(
                plant,
                "suction",
                thermodynamicModel,
                initialPrimaryTemperatureCelsius,
                suctionCompressionFraction));
        var primaryLiquidPressure = primaryLiquid.Pressure;
        FluidNodeState PrimaryLiquid(string id) => ResolveAuthoredFluidNode(
            id,
            () => CreateSubcooledLiquid(
                plant,
                id,
                thermodynamicModel,
                initialPrimaryTemperatureCelsius,
                initialPrimaryLiquidCompressionFraction));
        var pressureHeaderLiquid = ResolveAuthoredFluidNode(
            "pressure",
            () => CreateSubcooledLiquid(
                plant,
                "pressure",
                thermodynamicModel,
                initialPrimaryTemperatureCelsius,
                pressureCompressionFraction));
        var outletCoolant = ResolveAuthoredFluidNode(
            "outlet",
            () => initialPrimaryOutletSaturationPressureMegapascals.HasValue
                ? CreateSaturatedMixtureAtPressureAndQuality(
                    plant,
                    "outlet",
                    thermodynamicModel,
                    initialPrimaryOutletSaturationPressureMegapascals.Value,
                    initialPrimaryOutletVaporQualityFraction!.Value)
                : PrimaryLiquid("outlet"));
        var steamDrumInventory = ResolveAuthoredFluidNode(
            "drum",
            () => initialSteamDrumLiquidLevelFraction.HasValue
                ? CreateSaturatedSteamDrumAtLevel(
                    plant,
                    "drum",
                    thermodynamicModel,
                    initialPrimaryTemperatureCelsius,
                    initialSteamDrumLiquidLevelFraction.Value)
                : PrimaryLiquid("drum"));
        FluidNodeState SteamSpace(string id) => ResolveAuthoredFluidNode(
            id,
            () => CreateSaturatedSteamSpace(plant, id, thermodynamicModel, initialPrimaryTemperatureCelsius));
        FluidNodeState CondenserSteam(string id) => ResolveAuthoredFluidNode(
            id,
            () => CreateSaturatedSteamSpace(plant, id, thermodynamicModel, 40d));
        var fallbackSteamPathTemperatureCelsius = initialSteamPathTemperatureCelsius
            ?? (turbineStartupLineup ? 40d : initialPrimaryTemperatureCelsius);
        var headerSteamTemperatureCelsius = initialHeaderSteamTemperatureCelsius
            ?? initialPrimaryTemperatureCelsius;
        var stopOutletSteamTemperatureCelsius = initialStopOutletSteamTemperatureCelsius
            ?? initialPrimaryTemperatureCelsius;
        var controlOutletSteamTemperatureCelsius = initialControlOutletSteamTemperatureCelsius
            ?? fallbackSteamPathTemperatureCelsius;
        var turbineInletSteamTemperatureCelsius = initialTurbineInletSteamTemperatureCelsius
            ?? fallbackSteamPathTemperatureCelsius;
        FluidNodeState SteamAt(string id, double temperatureCelsius)
            => ResolveAuthoredFluidNode(
                id,
                () => CreateSaturatedSteamSpace(plant, id, thermodynamicModel, temperatureCelsius));
        FluidNodeState Condensate(string id) => ResolveAuthoredFluidNode(
            id,
            () => CreateSubcooledLiquid(plant, id, thermodynamicModel, 40d));

        var hotwell = Condensate("hotwell");
        var initialFissionPowerMegawatts = 100d * initialNeutronPopulation.Relative;
        var initialFuelTemperatureCelsius = initialFuelTemperatureCelsiusOverride
            ?? (initialPrimaryTemperatureCelsius
                + (includeCoreThermalCoupling ? 0.7d * initialFissionPowerMegawatts : 0d));
        var initialStructureTemperatureCelsius = initialStructureTemperatureCelsiusOverride
            ?? (initialPrimaryTemperatureCelsius
                + (includeCoreThermalCoupling ? 0.1d * initialFissionPowerMegawatts / 0.5d : 0d));
        var plantState = new PlantState(
            plant,
            new[]
            {
                primaryLiquid,
                pressureHeaderLiquid,
                outletCoolant,
                steamDrumInventory,
                SteamSpace("steam"),
                SteamAt("header", headerSteamTemperatureCelsius),
                SteamAt("stop-out", stopOutletSteamTemperatureCelsius),
                SteamAt("control-out", controlOutletSteamTemperatureCelsius),
                SteamAt("turbine-inlet", turbineInletSteamTemperatureCelsius),
                CondenserSteam("exhaust"),
                hotwell,
                Condensate("feedwater-inventory"),
            },
            new[]
            {
                new ValveState("stop", turbineStartupLineup ? ValvePosition.FullyOpen : ValvePosition.Closed),
                new ValveState("control", ValvePosition.FromPercent(initialControlValvePercentOpen)),
                new ValveState("admission", turbineStartupLineup ? ValvePosition.FullyOpen : ValvePosition.Closed),
            },
            new[]
            {
                new PumpState(
                    "pump",
                    mainCirculationRunning ? PumpSpeed.Rated : PumpSpeed.Stopped,
                    isRunning: mainCirculationRunning),
                new PumpState(
                    "condensate-pump",
                    PumpSpeed.FromPercent(initialCondensatePumpPercent),
                    isRunning: initialCondensatePumpPercent > 0d),
                new PumpState(
                    "feedwater-pump",
                    PumpSpeed.FromPercent(initialFeedwaterPumpPercent),
                    isRunning: initialFeedwaterPumpPercent > 0d),
            },
            new[]
            {
                // When current-v2 thermal links are enabled, seed the solid-to-coolant temperature differences
                // at the link steady points for the calibrated initial fission power. This avoids an artificial
                // cold-start lag that would first collapse drum pressure and overfill it before stored solid heat
                // begins returning to the coolant.
                ThermalBodyState.FromTemperature(
                    plant.GetThermalBody("fuel"),
                    Temperature.FromDegreesCelsius(initialFuelTemperatureCelsius)),
                ThermalBodyState.FromTemperature(
                    plant.GetThermalBody("structure"),
                    Temperature.FromDegreesCelsius(initialStructureTemperatureCelsius)),
            },
            Array.Empty<HeatSourceState>());

        var core = AggregatedCoreDefinition.CreateSingleZone("core", plant, "zone", "fuel", "structure", "outlet");
        var groups = new FuelChannelGroupSetDefinition(
            "groups",
            core,
            new[]
            {
                new FuelChannelGroupDefinition(
                    "group", "zone", 100, CoreZonePowerFraction.Full, "channel", "pressure", "outlet", "fuel", "structure",
                    HeatDepositionFraction.FromPercent(70d), HeatDepositionFraction.FromPercent(10d), HeatDepositionFraction.FromPercent(20d)),
            });
        var circulation = new MainCirculationSystemDefinition(
            "circulation",
            groups,
            new[]
            {
                new MainCirculationLoopDefinition(
                    "loop", "suction", "pressure", "drum", new[] { "pump" },
                    new[] { new MainCirculationBranchDefinition("group", "return") }),
            });
        var drums = new SteamDrumSystemDefinition(
            "drums",
            circulation,
            new[]
            {
                new SteamDrumDefinition(
                    "drum-a",
                    "loop",
                    "drum",
                    "steam",
                    steamDrumLiquidRecirculationMode,
                    steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared.HasValue
                        ? new SteamDrumSteamSourceDefinition(
                            QuadraticHydraulicResistance.FromPascalSecondsSquaredPerKilogramSquared(
                                steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared.Value))
                        : null,
                    remainingNonTurbineEnergyTransportMode),
            });
        var boundaries = new PrimaryCircuitBoundarySystemDefinition(
            "boundaries",
            drums,
            new[] { new FeedwaterBoundaryDefinition("feed", "drum-a", "drum", remainingNonTurbineEnergyTransportMode) },
            new[] { new SteamExportBoundaryDefinition("export", "drum-a", "steam", remainingNonTurbineEnergyTransportMode) });
        var primary = new IntegratedPrimaryCircuitDefinition("primary", boundaries);
        var mainSteam = new MainSteamNetworkDefinition(
            "main-steam",
            primary,
            new[] { new MainSteamLineDefinition("line-a", "export", "main-steam-line", "header") },
            new[]
            {
                new TurbineAdmissionTrainDefinition(
                    "train-a",
                    "header",
                    "stop",
                    "control",
                    "admission",
                    "turbine-inlet",
                    turbineStopValveTravelRate),
            },
            new[]
            {
                new TurbineAdmissionBoundaryDefinition(
                    "turbine-boundary",
                    "train-a",
                    "turbine-inlet",
                    remainingNonTurbineEnergyTransportMode),
            },
            includeMainSteamHeaderRelief
                ? new[]
                {
                    new MainSteamReliefBoundaryDefinition(
                        "header-relief",
                        "header",
                        "atmospheric-relief-receiver",
                        Pressure.StandardAtmosphere,
                        Pressure.FromMegapascals(6.5d),
                        Pressure.FromMegapascals(6.7d),
                        new CompressibleSteamFlowDefinition(
                            Area.FromSquareMillimetres(1_600d),
                            dischargeCoefficient: 0.95d,
                            specificGasConstant: SpecificGasConstant.FromJoulesPerKilogramKelvin(461.526d),
                            heatCapacityRatio: 1.3d),
                        remainingNonTurbineEnergyTransportMode),
                }
                : Array.Empty<MainSteamReliefBoundaryDefinition>());
        var turbine = new TurbineExpansionSystemDefinition(
            "turbine",
            mainSteam,
            new[]
            {
                new TurbineRotorDefinition(
                    "rotor",
                    MomentOfInertia.FromKilogramSquareMetres(1_000d),
                    AngularSpeed.FromRevolutionsPerMinute(3_000d),
                    AngularSpeed.FromRevolutionsPerMinute(3_300d),
                    turbineRotorRatedSpeedMechanicalLossMegawatts.HasValue
                        ? new TurbineRotorMechanicalLossDefinition(
                            Power.FromMegawatts(turbineRotorRatedSpeedMechanicalLossMegawatts.Value))
                        : null),
            },
            new[]
            {
                new TurbineStageGroupDefinition(
                    "stage", "turbine-boundary", "exhaust", "rotor",
                    SpecificEnergy.FromKilojoulesPerKilogram(500d),
                    TurbineEfficiency.FromPercent(turbineStageEfficiencyPercent),
                    turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared.HasValue
                        ? QuadraticHydraulicResistance.FromPascalSecondsSquaredPerKilogramSquared(
                            turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared.Value)
                        : null,
                    useThermodynamicTurbineWork
                        ? new TurbineThermodynamicWorkDefinition(
                            SpecificHeatCapacity.FromKilojoulesPerKilogramKelvin(2.1d),
                            heatCapacityRatio: 1.3d,
                            maximumInletInternalEnergyExtractionFraction: 0.8d)
                        : null,
                    turbineAdmissionPhasePolicyOverride
                        ?? (useVaporFractionLimitedTurbineAdmission
                            ? TurbineAdmissionPhasePolicy.VaporMassFractionLimited
                            : TurbineAdmissionPhasePolicy.LegacyUnrestricted),
                    turbineEnergyTransportMode,
                    turbineMoistureDrainNodeId,
                    turbineConeLaw),
            });
        var condensers = new CondenserSystemDefinition(
            "condensers",
            turbine,
            new[]
            {
                new CondenserDefinition(
                    "condenser",
                    "stage",
                    "exhaust",
                    "hotwell",
                    "cooling",
                    MassFlowRate.FromKilogramsPerSecond(maximumCondenserMassFlowRateKilogramsPerSecond),
                    condenserOverallHeatTransferConductanceMegawattsPerKelvin.HasValue
                        ? ThermalConductance.FromMegawattsPerKelvin(condenserOverallHeatTransferConductanceMegawattsPerKelvin.Value)
                        : null,
                    usePressureResolvedCondenserCondensateEnergy
                        ? CondenserCondensateEnergyMode.SaturatedLiquidAtSteamSpacePressure
                        : CondenserCondensateEnergyMode.LegacyHotwellSpecificInternalEnergy,
                    remainingNonTurbineEnergyTransportMode,
                    condenserDrivingTemperatureMode),
            },
            new[]
            {
                new CondenserCoolingBoundaryDefinition(
                    "cooling",
                    "condenser",
                    condenserInstalledHeatRejectionCapacityMegawatts.HasValue
                        ? Power.FromMegawatts(condenserInstalledHeatRejectionCapacityMegawatts.Value)
                        : null),
            },
            includeTurbineBypass
                ? new[]
                {
                    new TurbineBypassDefinition(
                        "turbine-bypass",
                        "header",
                        "condenser",
                        Pressure.FromMegapascals(6.4d),
                        Pressure.FromMegapascals(6.5d),
                        new CompressibleSteamFlowDefinition(
                            Area.FromSquareMillimetres(1_600d),
                            dischargeCoefficient: 0.95d,
                            specificGasConstant: SpecificGasConstant.FromJoulesPerKilogramKelvin(461.526d),
                            heatCapacityRatio: 1.3d),
                        remainingNonTurbineEnergyTransportMode),
                }
                : Array.Empty<TurbineBypassDefinition>());
        var feedwater = new CondensateFeedwaterSystemDefinition(
            "feedwater-system",
            condensers,
            new[]
            {
                new CondensateFeedwaterTrainDefinition(
                    "feedwater-train", "condenser", "feed", "condensate-pump", "feedwater-inventory", "feedwater-pump",
                    Power.FromMegawatts(2d)),
            });
        var grid = new ElectricalGridDefinition("grid", Frequency.FromHertz(50d), ElectricPotential.FromKilovolts(400d));
        var generator = new SynchronousGeneratorDefinition(
            "generator",
            "rotor",
            "breaker",
            polePairs: 1,
            ElectricPotential.FromKilovolts(400d),
            Power.FromMegawatts(generatorMaximumElectricalPowerMegawatts),
            GeneratorEfficiency.FromPercent(98d),
            Frequency.FromHertz(0.2d),
            PhaseAngleDifference.FromDegrees(10d),
            ElectricPotential.FromKilovolts(10d),
            generatorMaximumSynchronizingCorrectionPowerMegawatts.HasValue
                ? new SynchronousGridCouplingDefinition(
                    Power.FromMegawatts(generatorMaximumSynchronizingCorrectionPowerMegawatts.Value),
                    Power.FromMegawatts(generatorFrequencyDampingPowerAtOneHertzSlipMegawatts!.Value),
                    generatorGridPowerFlowMode)
                : null);
        var generatorGrid = new GeneratorGridSystemDefinition("electrical", feedwater, grid, new[] { generator });
        var fullPlantDefinition = new IntegratedSecondaryCycleDefinition("secondary-cycle", generatorGrid);
        var fullPlantState = new FullPlantState(
            fullPlantDefinition,
            plantState,
            new TurbineExpansionState(
                turbine,
                new[] { new TurbineRotorState("rotor", AngularSpeed.FromRevolutionsPerMinute(initialRotorSpeedRpm)) }),
            new GeneratorGridState(generatorGrid, PhaseAngle.Zero, new[]
            {
                new SynchronousGeneratorState("generator", PhaseAngle.Zero, breakerClosed: initialGeneratorBreakerClosed),
            }));

        var instrumentationChannels = new List<InstrumentChannelDefinition>
        {
            Channel("power", "plant/reactor/thermal-power", "W"),
            Channel("flow", "main-circulation-loop/loop/total-pump-flow", "kg/s"),
            Channel("speed", "turbine-rotor/rotor/speed", "rpm"),
            Channel("pressure", "steam-drum/drum-a/pressure", "Pa"),
            Channel("level", "steam-drum/drum-a/level", "fraction"),
            Channel("hotwell", "condenser/condenser/hotwell-mass", "kg"),
            Channel("generator-output", "generator/generator/electrical-output", "W"),
            Channel("gross-generator-output", "plant/generator/gross-electrical-output", "W"),
        };
        if (primaryOperationalFlowDisplayLagSeconds.HasValue)
        {
            var lag = TimeSpan.FromSeconds(primaryOperationalFlowDisplayLagSeconds.Value);
            foreach (var loopDefinition in circulation.Loops)
            {
                instrumentationChannels.Add(Channel(
                    $"primary-display-loop-{loopDefinition.Id}-flow",
                    $"main-circulation-loop/{loopDefinition.Id}/total-pump-flow",
                    "kg/s",
                    lag));

                foreach (var pumpId in loopDefinition.PumpIds)
                {
                    instrumentationChannels.Add(Channel(
                        $"primary-display-pump-{pumpId}-flow",
                        $"main-circulation-pump/{pumpId}/mass-flow",
                        "kg/s",
                        lag));
                }

                foreach (var branchDefinition in loopDefinition.Branches)
                {
                    instrumentationChannels.Add(Channel(
                        $"primary-display-branch-{loopDefinition.Id}-{branchDefinition.FuelChannelGroupId}-channel-flow",
                        $"main-circulation-branch/{loopDefinition.Id}/{branchDefinition.FuelChannelGroupId}/channel-flow",
                        "kg/s",
                        lag));
                    instrumentationChannels.Add(Channel(
                        $"primary-display-branch-{loopDefinition.Id}-{branchDefinition.FuelChannelGroupId}-return-flow",
                        $"main-circulation-branch/{loopDefinition.Id}/{branchDefinition.FuelChannelGroupId}/return-flow",
                        "kg/s",
                        lag));
                }
            }

            foreach (var drumDefinition in drums.Drums)
            {
                instrumentationChannels.Add(Channel(
                    $"primary-display-drum-{drumDefinition.Id}-inlet-flow",
                    $"steam-drum/{drumDefinition.Id}/incoming-return-flow",
                    "kg/s",
                    lag));
                instrumentationChannels.Add(Channel(
                    $"primary-display-drum-{drumDefinition.Id}-recirculation-flow",
                    $"steam-drum/{drumDefinition.Id}/liquid-recirculation-flow",
                    "kg/s",
                    lag));
            }
        }
        if (includeTurbineShaftPowerInstrumentation)
        {
            instrumentationChannels.Add(Channel("turbine-shaft-power", "plant/turbine/total-shaft-power", "W"));
        }
        if (includeEnhancedSecondaryProtections)
        {
            instrumentationChannels.Add(Channel("condenser-pressure", "condenser/condenser/pressure", "Pa"));
            instrumentationChannels.Add(Channel("generator-frequency", "generator/generator/frequency", "Hz"));
        }
        if (includeEvidenceDerivedElectricalProtections)
        {
            instrumentationChannels.Add(Channel("generator-breaker-closed", "generator/generator/breaker-closed", "fraction"));
            instrumentationChannels.Add(Channel("generator-absolute-frequency-slip", "generator/generator/absolute-frequency-slip", "Hz"));
        }
        if (includeMainCirculationPumpStoppedScram)
        {
            instrumentationChannels.Add(Channel("main-circulation-pump-speed", "main-circulation-pump/pump/effective-speed", "fraction"));
        }
        var instrumentation = new InstrumentationSystemDefinition("instrumentation", instrumentationChannels);

        var reactorControl = new ControlSystemDefinition("reactor-control", instrumentation, new[]
        {
            Controller("power-control", "power", new ControllerOutputRange(-1d, 1d), 1d),
            Controller("flow-control", "flow", new ControllerOutputRange(0d, 100d), 0.1d),
        });
        var reactorActuators = new ActuatorSystemDefinition("reactor-actuators", reactorControl, new[]
        {
            ActuatorDefinition.ControlRod(
                "rod-actuator", "power-control", "regulating", ControlRodCommandTargetKind.Group,
                new ControllerOutputRange(-1d, 1d)),
            ActuatorDefinition.Pump("mcp-actuator", "flow-control", "pump", new ControllerOutputRange(0d, 100d)),
        });
        var rodDefinition = new ControlRodSystemDefinition(
            new[]
            {
                new ControlRodDefinition(
                    "rod-1", "regulating", ControlRodTravelRate.FromFractionPerSecond(0.1d),
                    Reactivity.FromDeltaKOverK(-0.001d), Reactivity.FromDeltaKOverK(0.001d)),
            },
            new[] { new ControlRodGroupDefinition("regulating", new[] { "rod-1" }) });
        var kineticsParameters = new PointKineticsParameters(
            TimeSpan.FromSeconds(0.1d),
            new[]
            {
                new DelayedNeutronGroupDefinition(
                    "dn", DelayedNeutronFraction.FromFraction(0.0065d), DecayConstant.FromPerSecond(0.08d)),
            });
        var fissionPowerDefinition = new FissionPowerDefinition(
            "fission-power",
            new FissionPowerCalibration(NeutronPopulation.Reference, Power.FromMegawatts(100d)),
            new[] { new FissionHeatDestinationDefinition("fuel", HeatDepositionFraction.Full) });
        var reactorDefinition = new ReactorPrimaryControlSystemDefinition(
            "reactor-primary",
            fullPlantDefinition,
            rodDefinition,
            kineticsParameters,
            fissionPowerDefinition,
            reactorActuators,
            new[]
            {
                new ReactorPrimaryControlLoopDefinition(
                    "power-loop", ReactorPrimaryControlLoopKind.ReactorPowerRodRegulation, "power-control", "rod-actuator"),
                new ReactorPrimaryControlLoopDefinition(
                    "flow-loop", ReactorPrimaryControlLoopKind.MainCirculationPumpFlow, "flow-control", "mcp-actuator"),
            },
            iodineXenonDefinition);

        var speedControllerAlgorithm = speedControllerDerivativeGainSeconds > 0d
            ? ControllerAlgorithmKind.ProportionalIntegralDerivative
            : speedControllerIntegralGainPerSecond > 0d
                ? ControllerAlgorithmKind.ProportionalIntegral
                : ControllerAlgorithmKind.Proportional;
        var secondaryControl = new ControlSystemDefinition("secondary-control", instrumentation, new[]
        {
            new PidControllerDefinition(
                "speed-control",
                "speed",
                speedControllerAlgorithm,
                proportionalGain: speedControllerProportionalGain,
                integralGainPerSecond: speedControllerIntegralGainPerSecond,
                derivativeGainSeconds: speedControllerDerivativeGainSeconds,
                outputRange: new ControllerOutputRange(0d, 100d)),
            Controller("pressure-control", "pressure", new ControllerOutputRange(0d, 100d), 0.0001d),
            new PidControllerDefinition(
                "level-control",
                "level",
                levelControllerIntegralGainPerSecond != 0d
                    ? ControllerAlgorithmKind.ProportionalIntegral
                    : ControllerAlgorithmKind.Proportional,
                proportionalGain: 100d,
                integralGainPerSecond: levelControllerIntegralGainPerSecond,
                derivativeGainSeconds: 0d,
                outputRange: new ControllerOutputRange(0d, 100d)),
            new PidControllerDefinition(
                "hotwell-control",
                "hotwell",
                hotwellControllerIntegralGainPerSecond != 0d
                    ? ControllerAlgorithmKind.ProportionalIntegral
                    : ControllerAlgorithmKind.Proportional,
                proportionalGain: hotwellControllerProportionalGain,
                integralGainPerSecond: hotwellControllerIntegralGainPerSecond,
                derivativeGainSeconds: 0d,
                outputRange: new ControllerOutputRange(0d, 100d)),
        });
        var secondaryActuators = new ActuatorSystemDefinition("secondary-actuators", secondaryControl, new[]
        {
            ActuatorDefinition.Valve(
                "speed-actuator", "speed-control", "control", new ControllerOutputRange(0d, 100d),
                secondaryValveTravelRate),
            ActuatorDefinition.Valve(
                "pressure-actuator", "pressure-control", "admission", new ControllerOutputRange(0d, 100d),
                secondaryValveTravelRate),
            ActuatorDefinition.Pump(
                "feedwater-actuator", "level-control", "feedwater-pump", new ControllerOutputRange(0d, 100d),
                secondaryPumpTravelRate),
            ActuatorDefinition.Pump(
                "condensate-actuator", "hotwell-control", "condensate-pump", new ControllerOutputRange(0d, 100d),
                secondaryPumpTravelRate),
        });
        var secondaryDefinition = new TurbineSecondaryControlSystemDefinition(
            "secondary-controls",
            fullPlantDefinition,
            secondaryActuators,
            new[]
            {
                new TurbineSecondaryControlLoopDefinition(
                    "speed-loop", TurbineSecondaryControlLoopKind.TurbineSpeedAdmission, "speed-control", "speed-actuator"),
                new TurbineSecondaryControlLoopDefinition(
                    "pressure-loop", TurbineSecondaryControlLoopKind.SteamPressureAdmission, "pressure-control", "pressure-actuator"),
                new TurbineSecondaryControlLoopDefinition(
                    "level-loop", TurbineSecondaryControlLoopKind.SteamDrumLevelFeedwater, "level-control", "feedwater-actuator"),
                new TurbineSecondaryControlLoopDefinition(
                    "hotwell-loop", TurbineSecondaryControlLoopKind.HotwellInventoryCondensate, "hotwell-control", "condensate-actuator"),
            },
            governorFullLoadSpeedReferenceRiseRpm.HasValue
                ? new TurbineGovernorDroopDefinition(
                    "speed-control",
                    "generator",
                    AngularSpeed.FromRevolutionsPerMinute(governorFullLoadSpeedReferenceRiseRpm.Value),
                    governorIntegralReferenceMode)
                : null);

        var protectionFunctions = new List<ProtectionFunctionDefinition>
        {
            new(
                "very-high-pressure", "pressure", ProtectionComparison.High, 25_000_000d, 24_000_000d,
                ProtectionAction.ReactorScram),
        };
        if (includeEnhancedSecondaryProtections)
        {
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "turbine-overspeed",
                "speed",
                ProtectionComparison.High,
                3_300d,
                3_150d,
                ProtectionAction.TurbineTrip | ProtectionAction.GeneratorTrip));
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "condenser-high-backpressure",
                "condenser-pressure",
                ProtectionComparison.High,
                30_000d,
                20_000d,
                ProtectionAction.TurbineTrip | ProtectionAction.GeneratorTrip));
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "generator-overfrequency",
                "generator-frequency",
                ProtectionComparison.High,
                53d,
                51.5d,
                ProtectionAction.GeneratorTrip));
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "steam-drum-low-low-level",
                "level",
                ProtectionComparison.Low,
                0.10d,
                0.20d,
                ProtectionAction.ReactorScram | ProtectionAction.TurbineTrip | ProtectionAction.GeneratorTrip));
        }
        if (includeEvidenceDerivedElectricalProtections)
        {
            var breakerClosedSupervision = new ProtectionFunctionSupervisionDefinition(
                "generator-breaker-closed",
                ProtectionComparison.High,
                0.5d);
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "generator-reverse-power",
                "generator-output",
                ProtectionComparison.Low,
                -300_000d,
                -100_000d,
                ProtectionAction.GeneratorTrip,
                pickupDelay: TimeSpan.FromSeconds(2d),
                supervision: breakerClosedSupervision));
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "generator-underfrequency",
                "generator-frequency",
                ProtectionComparison.Low,
                48.8d,
                49.5d,
                ProtectionAction.GeneratorTrip,
                pickupDelay: TimeSpan.FromSeconds(1d),
                supervision: breakerClosedSupervision));
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "generator-loss-of-synchronism",
                "generator-absolute-frequency-slip",
                ProtectionComparison.High,
                1.5d,
                0.5d,
                ProtectionAction.GeneratorTrip,
                pickupDelay: TimeSpan.FromSeconds(0.5d),
                supervision: breakerClosedSupervision));
        }
        if (includeMainCirculationPumpStoppedScram)
        {
            protectionFunctions.Add(new ProtectionFunctionDefinition(
                "main-circulation-pump-stopped",
                "main-circulation-pump-speed",
                ProtectionComparison.Low,
                0.05d,
                0.5d,
                ProtectionAction.ReactorScram));
        }
        var protectionDefinition = new ProtectionSystemDefinition(
            "protection",
            fullPlantDefinition,
            instrumentation,
            protectionFunctions);

        var alarmDefinitions = new List<AlarmDefinition>
        {
            new(
                "pressure-high", "Steam-drum pressure high", AlarmSeverity.Warning, AlarmLatchingMode.NonLatching,
                new MeasuredAlarmConditionDefinition("pressure", AlarmComparison.High, 20_000_000d)),
            new(
                "scram-active", "SCRAM active", AlarmSeverity.Trip, AlarmLatchingMode.LatchedUntilReset,
                new ProtectionActionAlarmConditionDefinition(ProtectionAction.ReactorScram)),
        };
        if (includeEnhancedSecondaryProtections)
        {
            alarmDefinitions.Add(new AlarmDefinition(
                "condenser-backpressure-high",
                "Condenser backpressure high",
                AlarmSeverity.Warning,
                AlarmLatchingMode.NonLatching,
                new MeasuredAlarmConditionDefinition("condenser-pressure", AlarmComparison.High, 20_000d)));
            alarmDefinitions.Add(new AlarmDefinition(
                "turbine-trip-active",
                "Turbine trip active",
                AlarmSeverity.Trip,
                AlarmLatchingMode.LatchedUntilReset,
                new ProtectionActionAlarmConditionDefinition(ProtectionAction.TurbineTrip)));
            alarmDefinitions.Add(new AlarmDefinition(
                "generator-trip-active",
                "Generator trip active",
                AlarmSeverity.Trip,
                AlarmLatchingMode.LatchedUntilReset,
                new ProtectionActionAlarmConditionDefinition(ProtectionAction.GeneratorTrip)));
            alarmDefinitions.Add(new AlarmDefinition(
                "steam-drum-level-low",
                "Steam-drum level low",
                AlarmSeverity.Warning,
                AlarmLatchingMode.NonLatching,
                new MeasuredAlarmConditionDefinition("level", AlarmComparison.Low, 0.25d)));
        }
        var alarmDefinition = new AlarmSystemDefinition(
            "alarms",
            instrumentation,
            protectionDefinition,
            alarmDefinitions);

        var primaryBoundaryInputs = new PrimaryCircuitBoundaryInputs(
            boundaries,
            new[] { new FeedwaterBoundaryInput("feed", MassFlowRate.Zero, SpecificEnergy.Zero) },
            new[] { new SteamExportBoundaryInput("export", MassFlowRate.Zero) });
        var primaryInputs = new IntegratedPrimaryCircuitInputs(
            primary, AggregatedCoreState.CreateNominal(core), Power.Zero, Power.Zero, primaryBoundaryInputs);
        var mainSteamInputs = new MainSteamNetworkInputs(
            mainSteam, primaryInputs, new[] { new TurbineAdmissionBoundaryInput("turbine-boundary", MassFlowRate.Zero) });
        var turbineInputs = new TurbineExpansionInputs(
            turbine,
            mainSteamInputs,
            new[] { new TurbineStageGroupInput("stage", MassFlowRate.Zero) },
            new[] { new TurbineRotorInput("rotor", Torque.Zero) });
        var condenserInputs = new CondenserSystemInputs(
            condensers,
            turbineInputs,
            new[]
            {
                new CondenserCoolingBoundaryInput(
                    "cooling",
                    Power.FromMegawatts(initialCondenserCoolingPowerMegawatts),
                    Temperature.FromDegreesCelsius(condenserCoolingWaterTemperatureCelsius)),
            });
        var feedwaterInputs = new CondensateFeedwaterSystemInputs(
            feedwater,
            condenserInputs,
            new[] { new CondensateFeedwaterTrainInput("feedwater-train", Power.Zero) });
        var generatorInputs = new GeneratorGridInputs(
            generatorGrid,
            feedwaterInputs,
            new[]
            {
                new SynchronousGeneratorInput(
                    "generator",
                    ElectricPotential.FromKilovolts(400d),
                    Power.FromMegawatts(initialRequestedElectricalPowerMegawatts),
                    closeBreakerCommand: false,
                    openBreakerCommand: false),
            });
        var plantInputs = new IntegratedSecondaryCycleInputs(fullPlantDefinition, generatorInputs);

        var reactorState = ReactorPrimaryControlState.CreateInitial(
            reactorDefinition,
            new ControlRodSystemState(new[] { new ControlRodState("rod-1", initialRodPosition) }),
            PointKineticsState.CreateCriticalEquilibrium(kineticsParameters, initialNeutronPopulation),
            initialIodineXenonState ?? IodineXenonState.Empty);
        var secondaryState = TurbineSecondaryControlState.CreateInitial(secondaryDefinition);
        var reactorInputs = new ReactorPrimaryControlInputs(
            reactorDefinition,
            new ControllerInputs(reactorControl, new[]
            {
                new ControllerInput("power-control", ControllerMode.Manual, 0d, 0d),
                new ControllerInput(
                    "flow-control",
                    ControllerMode.Manual,
                    0d,
                    mainCirculationRunning ? 100d : 0d),
            }),
            Reactivity.Zero);
        var secondaryInputs = new TurbineSecondaryControlInputs(
            secondaryDefinition,
            new ControllerInputs(secondaryControl, new[]
            {
                new ControllerInput(
                    "speed-control",
                    turbineStartupLineup ? ControllerMode.Automatic : ControllerMode.Manual,
                    turbineSpeedSetpointRpm,
                    initialControlValvePercentOpen),
                new ControllerInput(
                    "pressure-control",
                    ControllerMode.Manual,
                    0d,
                    turbineStartupLineup ? 100d : 0d),
                new ControllerInput(
                    "level-control",
                    turbineStartupLineup ? ControllerMode.Automatic : ControllerMode.Manual,
                    initialSteamDrumLiquidLevelFraction ?? 1d,
                    initialFeedwaterPumpPercent),
                new ControllerInput(
                    "hotwell-control",
                    turbineStartupLineup ? ControllerMode.Automatic : ControllerMode.Manual,
                    hotwell.Mass.Kilograms,
                    initialCondensatePumpPercent),
            }));

        // Historical operational seeds used one common primary-liquid pressure, so preserve their exact initial
        // measurement. A differentiated reference-point seed must initialize the canonical "pressure" channel
        // from the steam-drum owner rather than accidentally exposing the higher suction-node pressure.
        var usesDifferentiatedPrimaryPressureSeed = initialPrimarySuctionCompressionFraction.HasValue
            || initialPrimaryPressureCompressionFraction.HasValue
            || initialPrimaryOutletSaturationPressureMegapascals.HasValue
            || authoredFluidNodeSeeds.ContainsKey("suction")
            || authoredFluidNodeSeeds.ContainsKey("pressure")
            || authoredFluidNodeSeeds.ContainsKey("outlet");
        var initialPressureSignal = usesDifferentiatedPrimaryPressureSeed
            ? steamDrumInventory.Pressure
            : primaryLiquidPressure;
        var initialMeasuredSignals = new List<MeasuredSignal>
        {
            Signal("power", "W", 0d),
            Signal("flow", "kg/s", 0d),
            Signal("speed", "rpm", initialRotorSpeedRpm),
            Signal("pressure", "Pa", initialPressureSignal.Pascals),
            Signal("level", "fraction", initialSteamDrumLiquidLevelFraction ?? 1d),
            Signal("hotwell", "kg", hotwell.Mass.Kilograms),
            Signal("generator-output", "W", 0d),
            Signal("gross-generator-output", "W", 0d),
        };
        if (primaryOperationalFlowDisplayLagSeconds.HasValue)
        {
            foreach (var channel in instrumentationChannels.Where(
                         static channel => channel.Id.StartsWith("primary-display-", StringComparison.Ordinal)))
            {
                initialMeasuredSignals.Add(Signal(channel.Id, channel.EngineeringUnitSymbol, 0d));
            }
        }
        if (includeTurbineShaftPowerInstrumentation)
        {
            initialMeasuredSignals.Add(Signal("turbine-shaft-power", "W", 0d));
        }
        if (includeEnhancedSecondaryProtections)
        {
            initialMeasuredSignals.Add(Signal(
                "condenser-pressure",
                "Pa",
                plantState.GetFluidNode("exhaust").Pressure.Pascals));
            initialMeasuredSignals.Add(Signal(
                "generator-frequency",
                "Hz",
                generator.ElectricalFrequencyAt(
                    AngularSpeed.FromRevolutionsPerMinute(initialRotorSpeedRpm)).Hertz));
        }
        if (includeEvidenceDerivedElectricalProtections)
        {
            var initialGeneratorFrequency = generator.ElectricalFrequencyAt(
                AngularSpeed.FromRevolutionsPerMinute(initialRotorSpeedRpm));
            initialMeasuredSignals.Add(Signal(
                "generator-breaker-closed",
                "fraction",
                initialGeneratorBreakerClosed ? 1d : 0d));
            initialMeasuredSignals.Add(Signal(
                "generator-absolute-frequency-slip",
                "Hz",
                Math.Abs(initialGeneratorFrequency.Hertz - grid.NominalFrequency.Hertz)));
        }
        if (includeMainCirculationPumpStoppedScram)
        {
            initialMeasuredSignals.Add(Signal("main-circulation-pump-speed", "fraction", mainCirculationRunning ? 1d : 0d));
        }
        var measuredSignals = new MeasuredSignalFrame(instrumentation, initialMeasuredSignals);
        var state = new IntegratedAutomaticOperationState(
            fullPlantDefinition,
            instrumentation,
            fullPlantState,
            InstrumentationState.CreateUninitialized(instrumentation),
            measuredSignals,
            reactorState,
            secondaryState,
            ProtectionSystemState.CreateInitial(protectionDefinition),
            AlarmSystemState.CreateInitial(alarmDefinition));
        var inputs = new IntegratedAutomaticOperationInputs(
            plantInputs,
            reactorInputs,
            secondaryInputs,
            new ProtectionSystemInputs(protectionDefinition),
            new AlarmSystemInputs(alarmDefinition),
            InstrumentationInputs.Healthy(instrumentation));
        var signalSources = InstrumentSignalSourceCatalog.CreateFullPlantCatalog(fullPlantDefinition);

        return new Recipe(
            thermodynamicModel,
            reactorDefinition,
            secondaryDefinition,
            protectionDefinition,
            alarmDefinition,
            state,
            inputs,
            signalSources);
    }

    private static void ValidateOptionalNonNegativeFinite(double? value, string parameterName)
    {
        if (value.HasValue && (!double.IsFinite(value.Value) || value.Value < 0d))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "Optional operational-seed compression fraction must be finite and non-negative.");
        }
    }

    private static void ValidateOptionalTemperatureOverride(double? value, string parameterName)
    {
        if (value.HasValue && (!double.IsFinite(value.Value) || value.Value < -273.15d || value.Value > 1_500d))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "Optional thermal-body seed temperature must be finite and within the educational model range.");
        }
    }

    private static void ValidatePercent(double percent, string parameterName)
    {
        if (!double.IsFinite(percent) || percent < 0d || percent > 100d)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                percent,
                "Operational seed percentage must be finite and between 0 and 100.");
        }
    }

    private static void ValidateOptionalSteamTemperature(double? temperatureCelsius, string parameterName)
    {
        if (temperatureCelsius.HasValue
            && (!double.IsFinite(temperatureCelsius.Value)
                || temperatureCelsius.Value < 40d
                || temperatureCelsius.Value > 300d))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                temperatureCelsius,
                "Operational seed steam-path temperature must be finite and between 40 and 300 °C when specified.");
        }
    }

    private static FluidNodeState CreateConservedInventory(
        PlantDefinition plant,
        SimplifiedWaterSteamThermodynamicModel thermodynamicModel,
        OperationalFluidNodeSeed.ConservedInventory seed)
    {
        if (!double.IsFinite(seed.MassKilograms) || seed.MassKilograms <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(seed),
                seed.MassKilograms,
                "Conserved-inventory authored fluid-node mass must be finite and strictly positive.");
        }

        if (!double.IsFinite(seed.InternalEnergyJoules))
        {
            throw new ArgumentOutOfRangeException(
                nameof(seed),
                seed.InternalEnergyJoules,
                "Conserved-inventory authored fluid-node internal energy must be finite.");
        }

        if (!double.IsFinite(seed.PreviousPressurePascals) || seed.PreviousPressurePascals <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(seed),
                seed.PreviousPressurePascals,
                "Conserved-inventory authored fluid-node previous pressure must be finite and strictly positive.");
        }

        if (!double.IsFinite(seed.PreviousTemperatureKelvins) || seed.PreviousTemperatureKelvins <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(seed),
                seed.PreviousTemperatureKelvins,
                "Conserved-inventory authored fluid-node previous temperature must be finite and strictly positive.");
        }

        var quality = seed.PreviousVaporQualityFraction.HasValue
            ? VaporQuality.FromFraction(seed.PreviousVaporQualityFraction.Value)
            : (VaporQuality?)null;
        var previous = new FluidThermodynamicState(
            Pressure.FromPascals(seed.PreviousPressurePascals),
            Temperature.FromKelvins(seed.PreviousTemperatureKelvins),
            seed.PreviousPhase,
            quality);
        var definition = plant.GetFluidNode(seed.NodeId);
        var inventory = new FluidNodeInventory(
            Mass.FromKilograms(seed.MassKilograms),
            Energy.FromJoules(seed.InternalEnergyJoules));
        var resolved = thermodynamicModel.Resolve(definition, inventory, previous);
        return new FluidNodeState(definition, inventory, resolved);
    }

    private static FluidNodeState CreateSubcooledLiquid(
        PlantDefinition plant,
        string nodeId,
        SimplifiedWaterSteamThermodynamicModel thermodynamicModel,
        double temperatureCelsius,
        double compressionFraction = 0.000001d)
    {
        var definition = plant.GetFluidNode(nodeId);
        var temperature = Temperature.FromDegreesCelsius(temperatureCelsius);
        var saturation = thermodynamicModel.GetSaturationProperties(temperature);
        var density = saturation.SaturatedLiquidDensity.KilogramsPerCubicMetre * (1d + compressionFraction);
        var mass = Mass.FromKilograms(density * definition.Volume.CubicMetres);
        var inventory = new FluidNodeInventory(mass, saturation.SaturatedLiquidInternalEnergy * mass);
        var previous = new FluidThermodynamicState(
            Pressure.FromPascals(saturation.Pressure.Pascals + 2_200d),
            temperature,
            FluidPhase.SubcooledLiquid,
            null);
        var resolved = thermodynamicModel.Resolve(definition, inventory, previous);
        return new FluidNodeState(definition, inventory, resolved);
    }

    private static FluidNodeState CreateSaturatedMixtureAtPressureAndQuality(
        PlantDefinition plant,
        string nodeId,
        SimplifiedWaterSteamThermodynamicModel thermodynamicModel,
        double pressureMegapascals,
        double vaporQualityFraction)
    {
        var definition = plant.GetFluidNode(nodeId);
        var saturation = thermodynamicModel.GetSaturationProperties(
            Pressure.FromMegapascals(pressureMegapascals));
        var liquidSpecificVolume = saturation.SaturatedLiquidSpecificVolumeCubicMetresPerKilogram;
        var vaporSpecificVolume = saturation.SaturatedVaporSpecificVolumeCubicMetresPerKilogram;
        var mixtureSpecificVolume = liquidSpecificVolume
            + (vaporQualityFraction * (vaporSpecificVolume - liquidSpecificVolume));
        var mixtureSpecificEnergy = SpecificEnergy.FromJoulesPerKilogram(
            saturation.SaturatedLiquidInternalEnergy.JoulesPerKilogram
            + (vaporQualityFraction
                * (saturation.SaturatedVaporInternalEnergy.JoulesPerKilogram
                    - saturation.SaturatedLiquidInternalEnergy.JoulesPerKilogram)));
        var mass = Mass.FromKilograms(definition.Volume.CubicMetres / mixtureSpecificVolume);
        var inventory = new FluidNodeInventory(mass, mixtureSpecificEnergy * mass);
        var previous = new FluidThermodynamicState(
            saturation.Pressure,
            saturation.Temperature,
            FluidPhase.SaturatedMixture,
            VaporQuality.FromFraction(vaporQualityFraction));
        var resolved = thermodynamicModel.Resolve(definition, inventory, previous);
        return new FluidNodeState(definition, inventory, resolved);
    }

    private static FluidNodeState CreateSaturatedSteamSpace(
        PlantDefinition plant,
        string nodeId,
        SimplifiedWaterSteamThermodynamicModel thermodynamicModel,
        double temperatureCelsius)
    {
        try
        {
            return CreateSaturatedSteamSpaceAtQuality(
                plant,
                nodeId,
                thermodynamicModel,
                temperatureCelsius,
                vaporQualityFraction: 0.99d);
        }
        catch (WaterSteamStateOutOfRangeException)
        {
            // Near the dry-saturated boundary, the simplified closure can lose the root bracket between
            // scan segments. Preserve the established 0.99 recipe where it resolves, but deterministically
            // move the initialization slightly inside the two-phase envelope when required.
            return CreateSaturatedSteamSpaceAtQuality(
                plant,
                nodeId,
                thermodynamicModel,
                temperatureCelsius,
                vaporQualityFraction: 0.98d);
        }
    }

    private static FluidNodeState CreateSaturatedSteamSpaceAtQuality(
        PlantDefinition plant,
        string nodeId,
        SimplifiedWaterSteamThermodynamicModel thermodynamicModel,
        double temperatureCelsius,
        double vaporQualityFraction)
    {
        var definition = plant.GetFluidNode(nodeId);
        var temperature = Temperature.FromDegreesCelsius(temperatureCelsius);
        var saturation = thermodynamicModel.GetSaturationProperties(temperature);
        var liquidSpecificVolume = saturation.SaturatedLiquidSpecificVolumeCubicMetresPerKilogram;
        var vaporSpecificVolume = saturation.SaturatedVaporSpecificVolumeCubicMetresPerKilogram;
        var mixtureSpecificVolume = liquidSpecificVolume
            + (vaporQualityFraction * (vaporSpecificVolume - liquidSpecificVolume));
        var mixtureSpecificEnergy = SpecificEnergy.FromJoulesPerKilogram(
            saturation.SaturatedLiquidInternalEnergy.JoulesPerKilogram
            + (vaporQualityFraction
                * (saturation.SaturatedVaporInternalEnergy.JoulesPerKilogram
                    - saturation.SaturatedLiquidInternalEnergy.JoulesPerKilogram)));
        var mass = Mass.FromKilograms(definition.Volume.CubicMetres / mixtureSpecificVolume);
        var inventory = new FluidNodeInventory(mass, mixtureSpecificEnergy * mass);
        var previous = new FluidThermodynamicState(
            saturation.Pressure,
            temperature,
            FluidPhase.SaturatedMixture,
            VaporQuality.FromFraction(vaporQualityFraction));
        var resolved = thermodynamicModel.Resolve(definition, inventory, previous);
        return new FluidNodeState(definition, inventory, resolved);
    }

    private static FluidNodeState CreateSaturatedSteamDrumAtLevel(
        PlantDefinition plant,
        string nodeId,
        SimplifiedWaterSteamThermodynamicModel thermodynamicModel,
        double temperatureCelsius,
        double liquidLevelFraction)
    {
        var definition = plant.GetFluidNode(nodeId);
        var temperature = Temperature.FromDegreesCelsius(temperatureCelsius);
        var saturation = thermodynamicModel.GetSaturationProperties(temperature);
        var liquidMass = Mass.FromKilograms(
            liquidLevelFraction
            * definition.Volume.CubicMetres
            * saturation.SaturatedLiquidDensity.KilogramsPerCubicMetre);
        var vaporMass = Mass.FromKilograms(
            (1d - liquidLevelFraction)
            * definition.Volume.CubicMetres
            * saturation.SaturatedVaporDensity.KilogramsPerCubicMetre);
        var totalMass = liquidMass + vaporMass;
        var vaporQuality = VaporQuality.FromFraction(vaporMass.Kilograms / totalMass.Kilograms);
        var inventory = new FluidNodeInventory(
            totalMass,
            (saturation.SaturatedLiquidInternalEnergy * liquidMass)
            + (saturation.SaturatedVaporInternalEnergy * vaporMass));
        var previous = new FluidThermodynamicState(
            saturation.Pressure,
            temperature,
            FluidPhase.SaturatedMixture,
            vaporQuality);
        var resolved = thermodynamicModel.Resolve(definition, inventory, previous);
        return new FluidNodeState(definition, inventory, resolved);
    }

    private static InstrumentChannelDefinition Channel(string id, string sourceId, string unit)
        => Channel(id, sourceId, unit, TimeSpan.Zero);

    private static InstrumentChannelDefinition Channel(string id, string sourceId, string unit, TimeSpan lagTimeConstant)
        => new(id, sourceId, unit, new SignalRange(-1e12d, 1e12d), LinearSignalScale.NormalizedZeroToOne, lagTimeConstant, false);

    private static PidControllerDefinition Controller(string id, string channelId, ControllerOutputRange range, double kp)
        => new(id, channelId, ControllerAlgorithmKind.Proportional, kp, 0d, 0d, range);

    private static MeasuredSignal Signal(string id, string unit, double value)
        => new(id, unit, value, value, SignalValidity.Valid, SignalQuality.Good, false, SensorFaultMode.None);

    private sealed record Recipe(
        IFluidThermodynamicModel ThermodynamicModel,
        ReactorPrimaryControlSystemDefinition ReactorDefinition,
        TurbineSecondaryControlSystemDefinition SecondaryDefinition,
        ProtectionSystemDefinition ProtectionDefinition,
        AlarmSystemDefinition AlarmDefinition,
        IntegratedAutomaticOperationState State,
        IntegratedAutomaticOperationInputs Inputs,
        InstrumentSignalSourceCatalog SignalSources);
}
