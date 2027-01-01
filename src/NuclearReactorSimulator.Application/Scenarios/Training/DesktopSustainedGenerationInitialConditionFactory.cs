using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios.PreStartup;
using NuclearReactorSimulator.Domain.Physics.Control;
using NuclearReactorSimulator.Domain.Physics.Control.TurbineSecondary;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Physics.Reactor.ControlRods;
using NuclearReactorSimulator.Domain.Physics.Reactor.PrimaryCircuit.SteamDrums;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Condenser;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Turbine;
using NuclearReactorSimulator.Simulation.Physics.Fluids;

namespace NuclearReactorSimulator.Application.Scenarios.Training;

/// <summary>
/// M10.9.4 generation-ready desktop seed. Version 2 intentionally leaves the historical M9.7 v1 seed untouched for
/// replay/archive compatibility while providing matched primary circulation, a half-full saturated steam drum and solid-to-coolant heat transfer, a
/// thermodynamically pressurized steam path, matched low-load steam/condensate/feedwater capacity, explicit condenser
/// headroom above the 24.5 MW surface-transfer design point and bumpless controller biases suitable for sustained turbine-generator-grid operation.
/// </summary>
public sealed class DesktopSustainedGenerationInitialConditionFactory : IVersionedInitialConditionFactory
{
    private static readonly NeutronPopulation GenerationReadySeed = NeutronPopulation.FromRelative(0.30d);
    private static readonly ControlRodPosition CriticalRodPosition = ControlRodPosition.FromPercentWithdrawn(50d);
    private const double LoadedControlValveBiasPercent = 28d;

    // D.3.2 Hotfix 3: retain the Hotfix 2 pressure-grade correction, then remove the actual upstream
    // bottleneck identified by local evidence. The loaded desktop main-steam line is sized at 850
    // Pa·s²/kg² so its initial capacity no longer masks control-valve authority.
    // The 28% seed bias then remains an admission-authority measurement point instead of being
    // retuned around the upstream bottleneck.
    private const double LoadedStopOutletSteamTemperatureCelsius = 276.755d;
    private const double LoadedMainSteamLineResistancePascalSecondsSquaredPerKilogramSquared = 850d;

    private const double PressurizedSteamPathNodeVolumeCubicMetres = 100d;

    /// <summary>
    /// Cone law through the turbine state of trial 103. The flow is the whole mixture crossing the admission valves there, moisture included.
    /// </summary>
    private static readonly TurbineConeLawDefinition ConfirmedEquilibriumConeLaw = new(
        MassFlowRate.FromKilogramsPerSecond(13.193523499260625d),
        Pressure.FromPascals(3869733.183677666d),
        Density.FromKilogramsPerCubicMetre(19.658261369837187d),
        Pressure.FromPascals(8783.88827124997d),
        maximumAdmissionFlowRatio: 2d);

    /// <summary>Load command of the opt-in C4 candidate: 0.1 MWe, so that one command never pulls the generator out of step.</summary>
    private static readonly ControlRoomRuntimeCommandPolicy FineLoadCommandPolicy = new(
        10d,
        100_000d,
        new CoordinatedLoadPolicy(maximumLoadWatts: 6_000_000d, loadWattsPerMinute: 200_000d, reactorWattsPerLoadWatt: 6.782505d));

    public static InitialConditionReference Reference { get; } = new("integrated-operations-desktop-stable", 2);

    public InitialConditionDescriptor Descriptor { get; } = new(
        Reference,
        "Integrated Operations Sustained Generation Runtime v2",
        "M10.9.4 generation-ready desktop seed preserving the v1 replay baseline while establishing matched primary circulation, a half-full saturated steam drum with a coherent level-control setpoint, conservative solid-to-coolant heat transfer, a continuously pressure-graded staged steam path, matched admission/condenser/feedwater hydraulics, a generation-scale condenser steam-space inventory, 40 MW installed cooling-boundary headroom over the unchanged 1.225 MW/K surface law, pressure-resolved saturated-liquid condensate energy, bumpless control biases and finite heat rejection for sustained low-load electrical export.");

    public IControlRoomRuntimeEngine CreateRuntimeEngine()
        => CreateRuntimeEngine(includeEvidenceDerivedElectricalProtections: true);

    internal static IControlRoomRuntimeEngine CreateElectricalProtectionEvidenceRuntimeEngine()
        => CreateRuntimeEngine(includeEvidenceDerivedElectricalProtections: false);

    /// <summary>
    /// Phase H audit-only factory seam. It preserves the production 10 ms default and the same 20 ms deterministic seed
    /// preconditioning duration while allowing explicitly requested divisor timesteps for convergence evidence.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateNumericalStiffnessEvidenceRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Numerical-stiffness evidence timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false);
    }

    /// <summary>
    /// H.21 audit-only opt-in seam. It runs the exact current-v2 desktop configuration with the four-node
    /// branch-continuity sidecar wired through PlantNetworkOrchestrator while production candidate ownership remains explicit.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateFourNodeShadowIntegrationEvidenceRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Four-node shadow-integration evidence timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: true);
    }

    /// <summary>
    /// H.29 production-activation-candidate composition. It runs the unchanged current-v2 desktop plant with the
    /// H.22 corrected-candidate commit seam enabled from deterministic seed preconditioning onward. The numerical
    /// controls remain those already qualified through H.28/H.24 Requalification 1. Standard v2 factories remain explicit.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateFourNodeCorrectedCommitProductionCandidateRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Four-node corrected-commit production-candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true);
    }

    /// <summary>
    /// Historical H.22-H.28 evidence seam retained so previous audit code and fingerprints remain source-compatible.
    /// It delegates to the H.29 production-candidate composition without changing the numerical runtime definition.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateFourNodeCorrectedCommitEvidenceRuntimeEngine(TimeSpan runtimeStep)
        => CreateFourNodeCorrectedCommitProductionCandidateRuntimeEngine(runtimeStep);

    /// <summary>
    /// I.5 REV1 repaired exact-version composition candidate. It preserves the validated v2 physical seed, 10 ms
    /// timestep and H.22 corrected-commit ownership while selecting the validated correlation-consistent water/steam
    /// inverse-domain closure. Historical exact v2/v3 factories remain unchanged.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateRepairedCorrectedCommitProductionCandidateRuntimeEngine(TimeSpan runtimeStep)
        => CreateThermodynamicInverseDomainRepairEvidenceRuntimeEngine(runtimeStep, useFourNodeCorrectedCommit: true);

    /// <summary>
    /// I.5 REV1 thermodynamic-repair evidence seam. It preserves the exact v2 physical seed and 10 ms composition
    /// while opting only the water/steam inverse-domain closure into the correlation-consistent candidate. The
    /// caller selects explicit or H.29 corrected-commit hydraulics independently so the frozen operational journey
    /// can demonstrate that the thermodynamic repair, rather than a hydraulic-policy change, removes the gap.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateThermodynamicInverseDomainRepairEvidenceRuntimeEngine(
        TimeSpan runtimeStep,
        bool useFourNodeCorrectedCommit)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Thermodynamic inverse-domain repair evidence timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: useFourNodeCorrectedCommit,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain);
    }

    /// <summary>
    /// M10 final LR-H1 reference operating-point candidate. This is a distinct exact-version seed seam only:
    /// exact v4 remains immutable and the authoritative selector is not switched here.
    ///
    /// The Diagnostic 3 target 260 kg/s loop point was an intentionally incomplete pressure-grade probe.
    /// Diagnostic 5 plus source-level balance review later showed that the non-stationary seed relied on a
    /// large suction-to-drum pressure separation; exact-v5 already included pump path/internal resistance.
    /// Exact-v5 is retained unchanged as failed diagnostic evidence.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateReferenceOperatingPointCandidateRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Reference operating-point candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain,
            initialPrimarySuctionCompressionFraction: 0.002618181818181818d,
            initialPrimaryPressureCompressionFraction: 0.0015363636363636363d,
            initialPrimaryOutletSaturationPressureMegapascals: 8.106459281680372d,
            initialPrimaryOutletVaporQualityFraction: 0.035881742881444335d,
            initialFuelTemperatureCelsiusOverride: 316.93357730105606d,
            initialStructureTemperatureCelsiusOverride: 301.93357730105606d);
    }

    /// <summary>
    /// M10 final LR-H1 exact-v6 analytical whole-cycle equilibrium candidate. Unlike exact-v5, which was an
    /// intentionally diagnostic 260 kg/s probe, this seed closes the actual authored hydraulic resistances,
    /// passive enthalpy paths, turbine/generator mechanical demand, condenser UA balance and secondary-pump
    /// balances simultaneously. Exact-v4 remains the production selector and exact-v5 remains frozen failed evidence.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateWholeCycleEquilibriumCandidateRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Whole-cycle equilibrium candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        var fluidNodeSeeds = new OperationalFluidNodeSeed[]
        {
            // Primary loop: 1 MPa rated pump head closes against pump path+internal+channel+return
            // resistance = 100 Pa*s^2/kg^2, hence q = 100 kg/s. Drum/suction remain at 280 C saturation.
            new OperationalFluidNodeSeed.SaturatedMixture("suction", 6.416459281680372d, 0d),
            new OperationalFluidNodeSeed.SubcooledLiquid("pressure", 280.1582998275795d, 0.0002203018767873456d),
            new OperationalFluidNodeSeed.SaturatedMixture("outlet", 6.666459281680372d, 0.21186790020483265d),

            // Secondary steam path: 13.0280018984 kg/s supplies 5 MWe / 98% generator efficiency plus
            // the unchanged 0.5 MW rotor loss at 500 kJ/kg nominal work and 86% turbine efficiency.
            // Each passive node is seeded at the same steam-source specific enthalpy.
            new OperationalFluidNodeSeed.SaturatedMixture("steam", 6.399486398333812d, 0.9997985062240056d),
            new OperationalFluidNodeSeed.SaturatedMixture("header", 6.2552168898880565d, 0.9981120495093272d),
            new OperationalFluidNodeSeed.SaturatedMixture("stop-out", 6.085488056422462d, 0.9961878030705963d),
            new OperationalFluidNodeSeed.SaturatedMixture("control-out", 3.8101893137696408d, 0.9766316994558023d),
            new OperationalFluidNodeSeed.SaturatedMixture("turbine-inlet", 3.6404604803040463d, 0.975662912566689d),

            // Exhaust temperature is the root of q*(h_exhaust-h_condensate)=UA*(T_exhaust-T_cooling),
            // with the turbine extracting 430 kJ/kg. Hotwell is the matching saturated-liquid state.
            new OperationalFluidNodeSeed.SaturatedMixture("exhaust", 0.008263444140323916d, 0.857029927254011d),
            new OperationalFluidNodeSeed.SaturatedMixture("hotwell", 0.008263444140323916d, 0d),

            // The unchanged 42% condensate-pump bias lifts the 42.1258 C condensate only enough to balance
            // its 1000 Pa*s^2/kg^2 total path resistance at the same 13.028 kg/s throughput.
            new OperationalFluidNodeSeed.SubcooledLiquid("feedwater-inventory", 42.16659807598285d, 0.000003024302581887423d),
        };

        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain,
            initialFuelTemperatureCelsiusOverride: 305.28430322032125d,
            initialStructureTemperatureCelsiusOverride: 289.0421762844392d,
            initialNeutronPopulationOverride: NeutronPopulation.FromRelative(0.3248425387176408d),
            initialControlValvePercentOpenOverride: 27.312320479840385d,
            initialCondensatePumpPercentOverride: 42d,
            initialFeedwaterPumpPercentOverride: 96.88913771103281d,
            initialFluidNodeSeeds: fluidNodeSeeds);
    }

    internal static IControlRoomRuntimeEngine CreateGridDroopIntegralReferenceCandidateRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Grid-droop integral-reference candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        var fluidNodeSeeds = new OperationalFluidNodeSeed[]
        {
            // Primary loop: 1 MPa rated pump head closes against pump path+internal+channel+return
            // resistance = 100 Pa*s^2/kg^2, hence q = 100 kg/s. Drum/suction remain at 280 C saturation.
            new OperationalFluidNodeSeed.SaturatedMixture("suction", 6.416459281680372d, 0d),
            new OperationalFluidNodeSeed.SubcooledLiquid("pressure", 280.1582998275795d, 0.0002203018767873456d),
            new OperationalFluidNodeSeed.SaturatedMixture("outlet", 6.666459281680372d, 0.21186790020483265d),

            // Secondary steam path: 13.0280018984 kg/s supplies 5 MWe / 98% generator efficiency plus
            // the unchanged 0.5 MW rotor loss at 500 kJ/kg nominal work and 86% turbine efficiency.
            // Each passive node is seeded at the same steam-source specific enthalpy.
            new OperationalFluidNodeSeed.SaturatedMixture("steam", 6.399486398333812d, 0.9997985062240056d),
            new OperationalFluidNodeSeed.SaturatedMixture("header", 6.2552168898880565d, 0.9981120495093272d),
            new OperationalFluidNodeSeed.SaturatedMixture("stop-out", 6.085488056422462d, 0.9961878030705963d),
            new OperationalFluidNodeSeed.SaturatedMixture("control-out", 3.8101893137696408d, 0.9766316994558023d),
            new OperationalFluidNodeSeed.SaturatedMixture("turbine-inlet", 3.6404604803040463d, 0.975662912566689d),

            // Exhaust temperature is the root of q*(h_exhaust-h_condensate)=UA*(T_exhaust-T_cooling),
            // with the turbine extracting 430 kJ/kg. Hotwell is the matching saturated-liquid state.
            new OperationalFluidNodeSeed.SaturatedMixture("exhaust", 0.008263444140323916d, 0.857029927254011d),
            new OperationalFluidNodeSeed.SaturatedMixture("hotwell", 0.008263444140323916d, 0d),

            // The unchanged 42% condensate-pump bias lifts the 42.1258 C condensate only enough to balance
            // its 1000 Pa*s^2/kg^2 total path resistance at the same 13.028 kg/s throughput.
            new OperationalFluidNodeSeed.SubcooledLiquid("feedwater-inventory", 42.16659807598285d, 0.000003024302581887423d),
        };

        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain,
            initialFuelTemperatureCelsiusOverride: 305.28430322032125d,
            initialStructureTemperatureCelsiusOverride: 289.0421762844392d,
            initialNeutronPopulationOverride: NeutronPopulation.FromRelative(0.3248425387176408d),
            initialControlValvePercentOpenOverride: 27.312320479840385d,
            initialCondensatePumpPercentOverride: 42d,
            initialFeedwaterPumpPercentOverride: 96.88913771103281d,
            initialFluidNodeSeeds: fluidNodeSeeds,
            governorIntegralReferenceMode: TurbineGovernorIntegralReferenceMode.SynchronousSpeedWhenParalleled);
    }

    internal static IControlRoomRuntimeEngine CreateMoistureDrainCandidateRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Moisture-drain candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        var fluidNodeSeeds = new OperationalFluidNodeSeed[]
        {
            // Primary loop: 1 MPa rated pump head closes against pump path+internal+channel+return
            // resistance = 100 Pa*s^2/kg^2, hence q = 100 kg/s. Drum/suction remain at 280 C saturation.
            new OperationalFluidNodeSeed.SaturatedMixture("suction", 6.416459281680372d, 0d),
            new OperationalFluidNodeSeed.SubcooledLiquid("pressure", 280.1582998275795d, 0.0002203018767873456d),
            new OperationalFluidNodeSeed.SaturatedMixture("outlet", 6.666459281680372d, 0.21186790020483265d),

            // Secondary steam path: 13.0280018984 kg/s supplies 5 MWe / 98% generator efficiency plus
            // the unchanged 0.5 MW rotor loss at 500 kJ/kg nominal work and 86% turbine efficiency.
            // Each passive node is seeded at the same steam-source specific enthalpy.
            new OperationalFluidNodeSeed.SaturatedMixture("steam", 6.399486398333812d, 0.9997985062240056d),
            new OperationalFluidNodeSeed.SaturatedMixture("header", 6.2552168898880565d, 0.9981120495093272d),
            new OperationalFluidNodeSeed.SaturatedMixture("stop-out", 6.085488056422462d, 0.9961878030705963d),
            new OperationalFluidNodeSeed.SaturatedMixture("control-out", 3.8101893137696408d, 0.9766316994558023d),
            new OperationalFluidNodeSeed.SaturatedMixture("turbine-inlet", 3.6404604803040463d, 0.975662912566689d),

            // Exhaust temperature is the root of q*(h_exhaust-h_condensate)=UA*(T_exhaust-T_cooling),
            // with the turbine extracting 430 kJ/kg. Hotwell is the matching saturated-liquid state.
            new OperationalFluidNodeSeed.SaturatedMixture("exhaust", 0.008263444140323916d, 0.857029927254011d),
            new OperationalFluidNodeSeed.SaturatedMixture("hotwell", 0.008263444140323916d, 0d),

            // The unchanged 42% condensate-pump bias lifts the 42.1258 C condensate only enough to balance
            // its 1000 Pa*s^2/kg^2 total path resistance at the same 13.028 kg/s throughput.
            new OperationalFluidNodeSeed.SubcooledLiquid("feedwater-inventory", 42.16659807598285d, 0.000003024302581887423d),
        };

        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain,
            initialFuelTemperatureCelsiusOverride: 305.28430322032125d,
            initialStructureTemperatureCelsiusOverride: 289.0421762844392d,
            initialNeutronPopulationOverride: NeutronPopulation.FromRelative(0.3248425387176408d),
            initialControlValvePercentOpenOverride: 27.312320479840385d,
            initialCondensatePumpPercentOverride: 42d,
            initialFeedwaterPumpPercentOverride: 96.88913771103281d,
            initialFluidNodeSeeds: fluidNodeSeeds,
            governorIntegralReferenceMode: TurbineGovernorIntegralReferenceMode.SynchronousSpeedWhenParalleled,
            turbineAdmissionPhasePolicyOverride: TurbineAdmissionPhasePolicy.VaporMassFractionLimitedWithMoistureDrain,
            turbineMoistureDrainNodeId: "hotwell");
    }

    /// <summary>
    /// M10 Final VR2 R3 opt-in reference-consistent exact-v9-equivalent candidate.
    /// It preserves canonical exact-v9 and re-expresses only the 12 authored fluid-node seeds as the
    /// evidence-backed conserved-inventory vector qualified by Candidate Construction 1.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateReferenceConsistentPostMoistureEquilibriumCandidateRuntimeEngine(
        TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Reference-consistent candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        var fluidNodeSeeds = new OperationalFluidNodeSeed[]
        {
            new OperationalFluidNodeSeed.ConservedInventory("control-out", 2050.381218833311d, 5265414775.165846d, 3994187.8856824953d, 523.4213085893939d, FluidPhase.SaturatedMixture, 0.9777652720483322d),
            new OperationalFluidNodeSeed.ConservedInventory("drum", 3917.5214804203474d, 5036375894.23722d, 6416459.280654079d, 553.149999989397d, FluidPhase.SaturatedMixture, 0.042322749720366454d),
            new OperationalFluidNodeSeed.ConservedInventory("exhaust", 66.55252025010584d, 142837556.9034473d, 8438.344970819902d, 315.67536613075987d, FluidPhase.SaturatedMixture, 0.8729051078626365d),
            new OperationalFluidNodeSeed.ConservedInventory("feedwater-inventory", 9891.727368706732d, 1962195312.33038d, 17484.899929958774d, 320.5284886658307d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("header", 3226.6676799875017d, 8341269781.836807d, 6247420.79633744d, 551.3857140089044d, FluidPhase.SaturatedMixture, 0.9980222497643916d),
            new OperationalFluidNodeSeed.ConservedInventory("hotwell", 9891.883976124516d, 1960455817.8974555d, 10808.002981101188d, 320.48565943701715d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("outlet", 1375.1470283335327d, 2104014157.044389d, 6666459.282132472d, 555.6953255146227d, FluidPhase.SaturatedMixture, 0.21514191260824764d),
            new OperationalFluidNodeSeed.ConservedInventory("pressure", 7507.98659453272d, 9219919054.66319d, 6916459.281680611d, 553.3082998275795d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("steam", 3306.8269899275992d, 8552155703.008327d, 6398665.756830846d, 552.9659692384483d, FluidPhase.SaturatedMixture, 0.9997887804601804d),
            new OperationalFluidNodeSeed.ConservedInventory("stop-out", 3132.5687588735377d, 8093920564.089228d, 6069485.550324526d, 549.4887377389139d, FluidPhase.SaturatedMixture, 0.9960097013407739d),
            new OperationalFluidNodeSeed.ConservedInventory("suction", 7502.7459746337245d, 9214263779.64126d, 6416459.281680332d, 553.1499999999999d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("turbine-inlet", 1958.8758929660944d, 5027614200.998343d, 3816252.638393859d, 520.7342832023278d, FluidPhase.SaturatedMixture, 0.9766676884377713d),
        };

        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain,
            initialFuelTemperatureCelsiusOverride: 305.62514906467646d,
            initialStructureTemperatureCelsiusOverride: 289.13956081139787d,
            initialNeutronPopulationOverride: NeutronPopulation.FromRelative(0.3297117650655722d),
            initialControlValvePercentOpenOverride: 29.281329697436618d,
            initialCondensatePumpPercentOverride: 42.966515369975916d,
            initialFeedwaterPumpPercentOverride: 96.930826801569154d,
            initialFluidNodeSeeds: fluidNodeSeeds,
            governorIntegralReferenceMode: TurbineGovernorIntegralReferenceMode.SynchronousSpeedWhenParalleled,
            turbineAdmissionPhasePolicyOverride: TurbineAdmissionPhasePolicy.VaporMassFractionLimitedWithMoistureDrain,
            turbineMoistureDrainNodeId: "hotwell");
    }

    /// <summary>
    /// M10 Final VR2 R3 opt-in candidate built from the equilibrium confirmed by trial 103, with the pressure-balanced
    /// recirculation of ADR 0216 and the closure after mixture-precision repair 102. Unlike the
    /// previous reference-consistent candidate it also moves the authored neutron population, solid temperatures, control
    /// valve and secondary pump speeds, and its governor follows the requested power (document 108). It stays internal and non-default; canonical exact-v9 is unchanged.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine(TimeSpan runtimeStep) =>
        CreateConfirmedEquilibriumRuntimeEngine(runtimeStep, turbineConeLaw: null, turbineAdmissionVolumeScale: 1d);

    /// <summary>
    /// Opt-in candidate for a later desktop version (document 127, ADR 0221): the same operating point with the cone law in the turbine and a tenth of the
    /// steam volume between the control valve and the turbine. Pressures, temperatures and flows of the point do not change, only the two stored masses.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreateConeLawTurbineCandidateRuntimeEngine(TimeSpan runtimeStep) =>
        CreateConfirmedEquilibriumRuntimeEngine(runtimeStep, ConfirmedEquilibriumConeLaw, turbineAdmissionVolumeScale: 0.1d);

    private static IControlRoomRuntimeEngine CreateConfirmedEquilibriumRuntimeEngine(
        TimeSpan runtimeStep,
        TurbineConeLawDefinition? turbineConeLaw,
        double turbineAdmissionVolumeScale)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Reference-consistent candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var fluidNodeSeeds = new OperationalFluidNodeSeed[]
        {
            new OperationalFluidNodeSeed.ConservedInventory("control-out", 2056.02358111927d * turbineAdmissionVolumeScale, 5311089264.25399d * turbineAdmissionVolumeScale, 4043802.246003201d, 524.154154587603d, FluidPhase.SaturatedMixture, 0.9878273206454273d),
            new OperationalFluidNodeSeed.ConservedInventory("drum", 3918.1887923893237d, 5036347979.752947d, 6412970.169852126d, 553.113847867912d, FluidPhase.SaturatedMixture, 0.04228479781908617d),
            new OperationalFluidNodeSeed.ConservedInventory("exhaust", 66.05126672219595d, 147855961.89502528d, 8783.88827124997d, 316.4428024614705d, FluidPhase.SaturatedMixture, 0.9132870306792278d),
            new OperationalFluidNodeSeed.ConservedInventory("feedwater-inventory", 9897.552588512845d, 1907378483.3768687d, 19716.497833413658d, 319.17561291780345d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("header", 3224.491384684194d, 8338892634.370647d, 6247604.5606477d, 551.3872903305974d, FluidPhase.SaturatedMixture, 0.9987595481999522d),
            new OperationalFluidNodeSeed.ConservedInventory("hotwell", 9897.733541727435d, 1905672668.2290733d, 20121.03315954212d, 319.1335379494776d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("outlet", 1380.0504019876603d, 2109391208.3582106d, 6663220.169852606d, 555.6627815818765d, FluidPhase.SaturatedMixture, 0.214087566720046d),
            new OperationalFluidNodeSeed.ConservedInventory("pressure", 7505.788082783614d, 9221643433.030092d, 6913470.169853706d, 553.4192827166663d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("steam", 3304.82029014311d, 8547400335.402313d, 6395563.263622276d, 552.933487706289d, FluidPhase.SaturatedMixture, 0.999865438197995d),
            new OperationalFluidNodeSeed.ConservedInventory("stop-out", 3130.313042951749d, 8094496395.871647d, 6073535.498321817d, 549.5321210911538d, FluidPhase.SaturatedMixture, 0.9975161651488132d),
            new OperationalFluidNodeSeed.ConservedInventory("suction", 7503.398868503914d, 9213681027.412651d, 6413970.169856134d, 553.1140273305697d, FluidPhase.SubcooledLiquid, null),
            new OperationalFluidNodeSeed.ConservedInventory("turbine-inlet", 1965.8261369837187d * turbineAdmissionVolumeScale, 5077763158.999654d * turbineAdmissionVolumeScale, 3869733.183677666d, 521.5515528376395d, FluidPhase.SaturatedMixture, 0.987454329334234d),
        };

        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: checked((int)(seedDuration.Ticks / runtimeStep.Ticks)),
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.ReferenceConsistentTabulatedInverseDomain,
            initialFuelTemperatureCelsiusOverride: 306.2515500474949d,
            initialStructureTemperatureCelsiusOverride: 289.29528685759817d,
            initialNeutronPopulationOverride: NeutronPopulation.FromRelative(0.33912526379508634d),
            initialControlValvePercentOpenOverride: 29.2847358899146d,
            initialCondensatePumpPercentOverride: 41.67307607997244d,
            initialFeedwaterPumpPercentOverride: 96.8601549683092d,
            initialFluidNodeSeeds: fluidNodeSeeds,
            governorIntegralReferenceMode: TurbineGovernorIntegralReferenceMode.RequestedPowerWhenParalleled,
            turbineAdmissionPhasePolicyOverride: TurbineAdmissionPhasePolicy.VaporMassFractionLimitedWithMoistureDrain,
            turbineMoistureDrainNodeId: "hotwell",
            steamDrumLiquidRecirculationMode: SteamDrumLiquidRecirculationMode.PressureBalancedCirculation,
            commandPolicy: FineLoadCommandPolicy,
            condenserDrivingTemperatureMode: CondenserDrivingTemperatureMode.SaturationAtSteamSpacePressure,
            mainCirculationLinearFlowLimit: MassFlowRate.FromKilogramsPerSecond(40d),
            includeMainCirculationPumpStoppedScram: true,
            turbineConeLaw: turbineConeLaw,
            turbineAdmissionNodeVolumeCubicMetres: PressurizedSteamPathNodeVolumeCubicMetres * turbineAdmissionVolumeScale);
    }

    /// <summary>
    /// M10 final LR-H1 exact-v9 post-moisture whole-cycle equilibrium candidate. Diagnostic 10 Hotfix 1
    /// validated the explicit moisture-drain ownership but showed that exact-v8 still inherited the pre-drain
    /// secondary mass/energy root. This candidate keeps the exact-v8 governor/admission semantics unchanged and
    /// recomputes only the authored operating point with vapor flow, drain flow, condenser UA, secondary pumps and
    /// full external-energy closure solved together. Exact-v4 remains the production selector.
    /// </summary>
    internal static IControlRoomRuntimeEngine CreatePostMoistureEquilibriumCandidateRuntimeEngine(TimeSpan runtimeStep)
    {
        if (runtimeStep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(runtimeStep));
        }

        var seedDuration = TimeSpan.FromMilliseconds(20d);
        if (seedDuration.Ticks % runtimeStep.Ticks != 0)
        {
            throw new ArgumentException(
                "Post-moisture equilibrium candidate timestep must divide the versioned 20 ms seed preconditioning duration exactly.",
                nameof(runtimeStep));
        }

        var seedStepCount = checked((int)(seedDuration.Ticks / runtimeStep.Ticks));
        var fluidNodeSeeds = new OperationalFluidNodeSeed[]
        {
            // Primary loop stays on the already-derived 100 kg/s hydraulic root. Only the outlet quality and solid
            // temperatures move with the revised full-cycle fission root.
            new OperationalFluidNodeSeed.SaturatedMixture("suction", 6.416459281680372d, 0d),
            new OperationalFluidNodeSeed.SubcooledLiquid("pressure", 280.1582998275795d, 0.0002203018767873456d),
            new OperationalFluidNodeSeed.SaturatedMixture("outlet", 6.666459281680372d, 0.21514191259171503d),

            // Post-moisture secondary root: 13.0280018984 kg/s vapor is required for 5 MWe while the phase-separated
            // inlet quality makes total admission 13.3392371354 kg/s and explicit moisture drain 0.3112352370 kg/s.
            // Passive steam-path nodes preserve the saturated-vapor drum-source enthalpy exactly.
            new OperationalFluidNodeSeed.SaturatedMixture("steam", 6.398665756944915d, 0.99978878048067332d),
            new OperationalFluidNodeSeed.SaturatedMixture("header", 6.2474207966935325d, 0.99802224982943177d),
            new OperationalFluidNodeSeed.SaturatedMixture("stop-out", 6.0694855493389648d, 0.99600970115709719d),
            new OperationalFluidNodeSeed.SaturatedMixture("control-out", 3.9941878857133641d, 0.97776527205630726d),
            new OperationalFluidNodeSeed.SaturatedMixture("turbine-inlet", 3.8162526383587956d, 0.97666768842836382d),

            // The condenser root is solved on vapor flow only. The hotwell temperature is then the mass-weighted
            // enthalpy root of saturated condensate plus the explicit saturated-liquid moisture drain.
            new OperationalFluidNodeSeed.SaturatedMixture("exhaust", 0.008438344971042927d, 0.87290510788436326d),
            new OperationalFluidNodeSeed.SaturatedMixture("hotwell", 0.010808002980612689d, 0d),
            new OperationalFluidNodeSeed.SubcooledLiquid("feedwater-inventory", 47.37848866583073d, 0.000003024302581887423d),
        };

        return CreateRuntimeEngine(
            includeEvidenceDerivedElectricalProtections: true,
            runtimeStep: runtimeStep,
            deterministicSeedStepCount: seedStepCount,
            useHybridSemiImplicitHydraulics: false,
            useFourNodeBranchContinuityShadowIntegration: false,
            useFourNodeBranchContinuityCorrectedCommitOptIn: true,
            thermodynamicClosureMode: WaterSteamThermodynamicClosureMode.CorrelationConsistentInverseDomain,
            initialFuelTemperatureCelsiusOverride: 305.62514906467646d,
            initialStructureTemperatureCelsiusOverride: 289.13956081139787d,
            initialNeutronPopulationOverride: NeutronPopulation.FromRelative(0.3297117650655722d),
            initialControlValvePercentOpenOverride: 29.281329697436618d,
            initialCondensatePumpPercentOverride: 42.966515369975916d,
            initialFeedwaterPumpPercentOverride: 96.930826801569154d,
            initialFluidNodeSeeds: fluidNodeSeeds,
            governorIntegralReferenceMode: TurbineGovernorIntegralReferenceMode.SynchronousSpeedWhenParalleled,
            turbineAdmissionPhasePolicyOverride: TurbineAdmissionPhasePolicy.VaporMassFractionLimitedWithMoistureDrain,
            turbineMoistureDrainNodeId: "hotwell");
    }

    private static IControlRoomRuntimeEngine CreateRuntimeEngine(
        bool includeEvidenceDerivedElectricalProtections,
        TimeSpan? runtimeStep = null,
        int deterministicSeedStepCount = 2,
        bool useHybridSemiImplicitHydraulics = false,
        bool useFourNodeBranchContinuityShadowIntegration = false,
        bool useFourNodeBranchContinuityCorrectedCommitOptIn = false,
        WaterSteamThermodynamicClosureMode thermodynamicClosureMode = WaterSteamThermodynamicClosureMode.HistoricalCorrelationTopology,
        double? initialPrimarySuctionCompressionFraction = null,
        double? initialPrimaryPressureCompressionFraction = null,
        double? initialPrimaryOutletSaturationPressureMegapascals = null,
        double? initialPrimaryOutletVaporQualityFraction = null,
        double? initialFuelTemperatureCelsiusOverride = null,
        double? initialStructureTemperatureCelsiusOverride = null,
        NeutronPopulation? initialNeutronPopulationOverride = null,
        double? initialControlValvePercentOpenOverride = null,
        double? initialCondensatePumpPercentOverride = null,
        double? initialFeedwaterPumpPercentOverride = null,
        IReadOnlyCollection<OperationalFluidNodeSeed>? initialFluidNodeSeeds = null,
        TurbineGovernorIntegralReferenceMode governorIntegralReferenceMode = TurbineGovernorIntegralReferenceMode.EffectiveDroopSetpoint,
        TurbineAdmissionPhasePolicy? turbineAdmissionPhasePolicyOverride = null,
        string? turbineMoistureDrainNodeId = null,
        SteamDrumLiquidRecirculationMode steamDrumLiquidRecirculationMode = SteamDrumLiquidRecirculationMode.CirculationDemandBalanced,
        ControlRoomRuntimeCommandPolicy? commandPolicy = null,
        CondenserDrivingTemperatureMode condenserDrivingTemperatureMode = CondenserDrivingTemperatureMode.SteamSpaceTemperature,
        MassFlowRate? mainCirculationLinearFlowLimit = null,
        bool includeMainCirculationPumpStoppedScram = false,
        TurbineConeLawDefinition? turbineConeLaw = null,
        double? turbineAdmissionNodeVolumeCubicMetres = null)
        => ColdShutdownInitialConditionFactory.CreateRuntimeEngineForOperationalSeed(
            initialNeutronPopulationOverride ?? GenerationReadySeed,
            mainCirculationRunning: true,
            initialRodPosition: CriticalRodPosition,
            initialPrimaryTemperatureCelsius: 280d,
            turbineStartupLineup: true,
            initialRotorSpeedRpm: 3_000d,
            initialGeneratorBreakerClosed: true,
            initialRequestedElectricalPowerMegawatts: 5d,
            initialCondenserCoolingPowerMegawatts: 40d,
            initialTurbineSpeedSetpointRpm: 3_000d,
            initialControlValvePercentOpen: initialControlValvePercentOpenOverride ?? LoadedControlValveBiasPercent,
            initialHeaderSteamTemperatureCelsius: 278.5d,
            initialStopOutletSteamTemperatureCelsius: LoadedStopOutletSteamTemperatureCelsius,
            initialControlOutletSteamTemperatureCelsius: 249.5d,
            initialTurbineInletSteamTemperatureCelsius: 246.5d,
            primaryCirculationPipeResistancePascalSecondsSquaredPerKilogramSquared: 25d,
            mainCirculationPumpResistancePascalSecondsSquaredPerKilogramSquared: 25d,
            mainSteamLineResistancePascalSecondsSquaredPerKilogramSquared: LoadedMainSteamLineResistancePascalSecondsSquaredPerKilogramSquared,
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
            initialCondensatePumpPercent: initialCondensatePumpPercentOverride ?? 42d,
            initialFeedwaterPumpPercent: initialFeedwaterPumpPercentOverride ?? 97d,
            levelControllerIntegralGainPerSecond: 0.001d,
            hotwellControllerIntegralGainPerSecond: -0.000001d,
            exhaustSteamSpaceVolumeCubicMetres: 1_000d,
            pressurizedSteamPathNodeVolumeCubicMetres: PressurizedSteamPathNodeVolumeCubicMetres,
            turbineExpansionResistancePascalSecondsSquaredPerKilogramSquared: turbineConeLaw is null ? 21_400d : null,
            useThermodynamicTurbineWork: true,
            turbineStageEfficiencyPercent: 86d,
            generatorMaximumSynchronizingCorrectionPowerMegawatts: 0.5d,
            generatorFrequencyDampingPowerAtOneHertzSlipMegawatts: 2d,
            secondaryPumpsHaveDischargeCheckValves: true,
            includeEnhancedSecondaryProtections: true,
            secondaryValveTravelRate: ActuatorTravelRate.FromFractionPerSecond(0.5d),
            turbineStopValveTravelRate: ActuatorTravelRate.FromFractionPerSecond(0.5d),
            secondaryPumpTravelRate: ActuatorTravelRate.FromFractionPerSecond(0.25d),
            governorFullLoadSpeedReferenceRiseRpm: 1.5d,
            steamDrumLiquidRecirculationMode: steamDrumLiquidRecirculationMode,
            steamDrumSteamSourceResistancePascalSecondsSquaredPerKilogramSquared: 100d,
            includeCoreThermalCoupling: true,
            primaryOperationalFlowDisplayLagSeconds: 0.5d,
            initialSteamDrumLiquidLevelFraction: 0.5d,
            useVaporFractionLimitedTurbineAdmission: true,
            turbineRotorRatedSpeedMechanicalLossMegawatts: 0.5d,
            generatorMaximumElectricalPowerMegawatts: 10d,
            generatorGridPowerFlowMode: NuclearReactorSimulator.Domain.Physics.Electrical.SynchronousGridPowerFlowMode.Bidirectional,
            includeEvidenceDerivedElectricalProtections: includeEvidenceDerivedElectricalProtections,
            includeMainSteamHeaderRelief: true,
            includeTurbineBypass: true,
            useEnthalpyTransportForPassivePipesAndValves: true,
            useEnthalpyTransportForRemainingNonTurbinePaths: true,
            useEnthalpyTransportForTurbineExpansion: true,
            useHybridSemiImplicitHydraulics: useHybridSemiImplicitHydraulics,
            deterministicSeedStepCount: deterministicSeedStepCount,
            runtimeStep: runtimeStep,
            useFourNodeBranchContinuityShadowIntegration: useFourNodeBranchContinuityShadowIntegration,
            useFourNodeBranchContinuityCorrectedCommitOptIn: useFourNodeBranchContinuityCorrectedCommitOptIn,
            thermodynamicClosureMode: thermodynamicClosureMode,
            initialPrimarySuctionCompressionFraction: initialPrimarySuctionCompressionFraction,
            initialPrimaryPressureCompressionFraction: initialPrimaryPressureCompressionFraction,
            initialPrimaryOutletSaturationPressureMegapascals: initialPrimaryOutletSaturationPressureMegapascals,
            initialPrimaryOutletVaporQualityFraction: initialPrimaryOutletVaporQualityFraction,
            initialFuelTemperatureCelsiusOverride: initialFuelTemperatureCelsiusOverride,
            initialStructureTemperatureCelsiusOverride: initialStructureTemperatureCelsiusOverride,
            initialFluidNodeSeeds: initialFluidNodeSeeds,
            governorIntegralReferenceMode: governorIntegralReferenceMode,
            turbineAdmissionPhasePolicyOverride: turbineAdmissionPhasePolicyOverride,
            turbineMoistureDrainNodeId: turbineMoistureDrainNodeId,
            commandPolicy: commandPolicy,
            condenserDrivingTemperatureMode: condenserDrivingTemperatureMode,
            mainCirculationLinearFlowLimit: mainCirculationLinearFlowLimit,
            includeMainCirculationPumpStoppedScram: includeMainCirculationPumpStoppedScram,
            turbineConeLaw: turbineConeLaw,
            turbineAdmissionNodeVolumeCubicMetres: turbineAdmissionNodeVolumeCubicMetres);
}
