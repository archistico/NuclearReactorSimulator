using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Condenser;
using NuclearReactorSimulator.Domain.Plant;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.TurbineIsland.Turbine;
using NuclearReactorSimulator.Simulation.Physics.Thermal;
using NuclearReactorSimulator.Simulation.Plant;

namespace NuclearReactorSimulator.Simulation.Physics.TurbineIsland.Condenser;

/// <summary>
/// Deterministic M4.3 committed-state condenser solver.
/// Condensation is an internal steam-space-to-hotwell mass/advected-energy transfer while rejected heat is an explicit external power sink.
/// Plant fluid/thermal inventories remain integrated exactly once through the inherited M3/M4 network orchestration boundary.
/// </summary>
public sealed class CondenserSystemSolver
{
    private const double MinimumResidualSteamSpaceMassKilograms = 1e-9d;

    private readonly CondenserSystemDefinition _definition;
    private readonly TurbineExpansionSolver _turbineExpansionSolver;
    private readonly TurbineBypassSolver _turbineBypassSolver;
    private readonly IWaterSteamSaturationPropertyProvider? _saturationPropertyProvider;
    private readonly IWaterSteamPhaseTransportPropertyProvider? _phaseTransportPropertyProvider;

    public CondenserSystemSolver(
        CondenserSystemDefinition definition,
        IFluidThermodynamicModel thermodynamicModel)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        ArgumentNullException.ThrowIfNull(thermodynamicModel);
        _saturationPropertyProvider = thermodynamicModel as IWaterSteamSaturationPropertyProvider;
        _phaseTransportPropertyProvider = thermodynamicModel is SimplifiedWaterSteamThermodynamicModel waterSteam
            ? waterSteam.PhaseTransportPropertyProvider
            : thermodynamicModel as IWaterSteamPhaseTransportPropertyProvider;

        if (_definition.Condensers.Any(static condenser =>
                condenser.CondensateEnergyMode == CondenserCondensateEnergyMode.SaturatedLiquidAtSteamSpacePressure
                || condenser.DrivingTemperatureMode == CondenserDrivingTemperatureMode.SaturationAtSteamSpacePressure)
            && _saturationPropertyProvider is null)
        {
            throw new ArgumentException(
                "A condenser using saturated-liquid condensate energy or the saturation driving temperature requires a water/steam saturation-property provider.",
                nameof(thermodynamicModel));
        }

        _turbineExpansionSolver = new TurbineExpansionSolver(definition.TurbineExpansionSystem, thermodynamicModel);
        _turbineBypassSolver = new TurbineBypassSolver(definition);
    }

    public CondenserSystemDefinition Definition => _definition;

    public CondenserSystemStepResult Step(
        PlantState committedPlantState,
        TurbineExpansionState committedTurbineState,
        CondenserSystemInputs inputs,
        TimeSpan deltaTime)
        => Step(
            committedPlantState,
            committedTurbineState,
            inputs,
            deltaTime,
            PlantNetworkSourceTerms.Empty);

    /// <summary>
    /// M4.4-compatible overload that composes downstream supplemental source terms before the inherited single plant-network integration.
    /// </summary>
    public CondenserSystemStepResult Step(
        PlantState committedPlantState,
        TurbineExpansionState committedTurbineState,
        CondenserSystemInputs inputs,
        TimeSpan deltaTime,
        PlantNetworkSourceTerms supplementalSourceTerms)
    {
        ArgumentNullException.ThrowIfNull(committedPlantState);
        ArgumentNullException.ThrowIfNull(committedTurbineState);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(supplementalSourceTerms);

        if (deltaTime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "Condenser-system step time must be greater than zero.");
        }

        if (!ReferenceEquals(committedPlantState.Definition, _definition.PlantDefinition))
        {
            throw new ArgumentException("Committed plant state does not use the condenser system's canonical plant definition.", nameof(committedPlantState));
        }

        if (!ReferenceEquals(committedTurbineState.Definition, _definition.TurbineExpansionSystem))
        {
            throw new ArgumentException("Committed turbine state does not use the condenser system's canonical M4.2 definition.", nameof(committedTurbineState));
        }

        if (!ReferenceEquals(inputs.Definition, _definition))
        {
            throw new ArgumentException("Condenser-system inputs do not use this solver's canonical definition.", nameof(inputs));
        }

        var solutions = _definition.Condensers
            .Select(condenser => SolveCondenser(
                committedPlantState,
                condenser,
                _definition.GetCoolingBoundary(condenser.CoolingBoundaryId),
                inputs.GetCoolingBoundaryInput(condenser.CoolingBoundaryId),
                deltaTime,
                _saturationPropertyProvider,
                _phaseTransportPropertyProvider))
            .OrderBy(static item => item.Definition.Id, StringComparer.Ordinal)
            .ToArray();
        var bypassStep = _turbineBypassSolver.Solve(committedPlantState);
        var sourceTerms = PlantNetworkSourceTerms.Combine(
            BuildSourceTerms(solutions),
            bypassStep.SourceTerms,
            supplementalSourceTerms);
        var turbineStep = _turbineExpansionSolver.Step(
            committedPlantState,
            committedTurbineState,
            inputs.TurbineExpansionInputs,
            deltaTime,
            sourceTerms);

        var condenserSnapshots = solutions
            .Select(solution => BuildCondenserSnapshot(solution, turbineStep.CandidatePlantState))
            .ToArray();
        var coolingSnapshots = solutions
            .Select(solution => new CondenserCoolingBoundarySnapshot(
                solution.CoolingBoundaryInput.BoundaryId,
                solution.Definition.Id,
                solution.CoolingBoundaryInput.CoolantTemperature,
                solution.CoolingBoundaryInput.AvailableHeatRejectionPower,
                solution.SurfaceHeatTransferLimitedPower,
                solution.EffectiveHeatRejectionCapacity,
                solution.HeatRejectionPower,
                solution.InstalledHeatRejectionCapacity,
                _definition.GetCoolingBoundary(solution.Definition.CoolingBoundaryId).MaximumInstalledHeatRejectionPower.HasValue,
                solution.Definition.OverallHeatTransferConductance.HasValue))
            .ToArray();
        var snapshot = new CondenserSystemSnapshot(
            _definition,
            turbineStep.Snapshot,
            condenserSnapshots,
            coolingSnapshots,
            bypassStep.Snapshots);

        return new CondenserSystemStepResult(turbineStep, snapshot);
    }

    private static CondenserSolution SolveCondenser(
        PlantState committedPlantState,
        CondenserDefinition definition,
        CondenserCoolingBoundaryDefinition coolingBoundaryDefinition,
        CondenserCoolingBoundaryInput coolingBoundaryInput,
        TimeSpan deltaTime,
        IWaterSteamSaturationPropertyProvider? saturationPropertyProvider,
        IWaterSteamPhaseTransportPropertyProvider? phaseTransportPropertyProvider)
    {
        var steamSpace = committedPlantState.GetFluidNode(definition.SteamSpaceNodeId);
        var hotwell = committedPlantState.GetFluidNode(definition.HotwellNodeId);
        var condensableVaporMassFraction = ResolveCondensableVaporMassFraction(steamSpace);
        var phaseLimitedMassKilograms = steamSpace.Mass.Kilograms * condensableVaporMassFraction;
        var residualLimitedMassKilograms = Math.Max(
            0d,
            steamSpace.Mass.Kilograms - MinimumResidualSteamSpaceMassKilograms);
        var availableCondensableMass = Mass.FromKilograms(Math.Min(phaseLimitedMassKilograms, residualLimitedMassKilograms));
        var inventoryLimitedFlow = availableCondensableMass.Per(deltaTime);

        var steamToCoolingTemperatureDifference = TemperatureDifference.FromKelvins(Math.Max(
            0d,
            ResolveDrivingTemperature(definition, steamSpace, saturationPropertyProvider).Kelvins - coolingBoundaryInput.CoolantTemperature.Kelvins));
        var installedHeatRejectionCapacity = coolingBoundaryDefinition.MaximumInstalledHeatRejectionPower
            ?? coolingBoundaryInput.AvailableHeatRejectionPower;
        var surfaceHeatTransferLimitedPower = definition.OverallHeatTransferConductance is { } conductance
            ? conductance * steamToCoolingTemperatureDifference
            : coolingBoundaryInput.AvailableHeatRejectionPower;
        var effectiveHeatRejectionCapacity = Power.FromWatts(Math.Min(
            installedHeatRejectionCapacity.Watts,
            Math.Min(
                coolingBoundaryInput.AvailableHeatRejectionPower.Watts,
                surfaceHeatTransferLimitedPower.Watts)));

        var condensateState = ResolveCondensateTransportState(
            definition,
            steamSpace,
            hotwell,
            saturationPropertyProvider,
            phaseTransportPropertyProvider);
        var steamSpecificFlowWork = FluidEnergyTransport.ResolveSpecificFlowWork(
            steamSpace.Pressure,
            steamSpace.Density);
        var steamSpecificEnthalpy = FluidEnergyTransport.ResolveSpecificEnthalpy(
            steamSpace.SpecificInternalEnergy,
            steamSpace.Pressure,
            steamSpace.Density);
        var steamAdvectedSpecificEnergy = FluidEnergyTransport.ResolveSelectedSpecificEnergy(
            definition.EnergyTransportMode,
            steamSpace);
        var condensateSpecificFlowWork = FluidEnergyTransport.ResolveSpecificFlowWork(
            condensateState.Pressure,
            condensateState.Density);
        var condensateSpecificEnthalpy = FluidEnergyTransport.ResolveSpecificEnthalpy(
            condensateState.SpecificInternalEnergy,
            condensateState.Pressure,
            condensateState.Density);
        var condensateAdvectedSpecificEnergy = FluidEnergyTransport.ResolveSelectedSpecificEnergy(
            definition.EnergyTransportMode,
            condensateState.SpecificInternalEnergy,
            condensateState.Pressure,
            condensateState.Density);
        var specificEnergyDropJoulesPerKilogram = steamAdvectedSpecificEnergy.JoulesPerKilogram
            - condensateAdvectedSpecificEnergy.JoulesPerKilogram;
        var thermalLimitedFlow = specificEnergyDropJoulesPerKilogram <= 0d
            ? MassFlowRate.Zero
            : MassFlowRate.FromKilogramsPerSecond(
                effectiveHeatRejectionCapacity.Watts / specificEnergyDropJoulesPerKilogram);
        var actualFlow = MassFlowRate.FromKilogramsPerSecond(Math.Max(
            0d,
            Math.Min(
                definition.MaximumCondensationMassFlowRate.KilogramsPerSecond,
                Math.Min(inventoryLimitedFlow.KilogramsPerSecond, thermalLimitedFlow.KilogramsPerSecond))));

        var steamInternalEnergyRemovalRate = steamSpace.SpecificInternalEnergy * actualFlow;
        var steamFlowWorkRemovalRate = steamSpecificFlowWork * actualFlow;
        var steamEnergyRemovalRate = steamAdvectedSpecificEnergy * actualFlow;
        var hotwellInternalEnergyAdditionRate = condensateState.SpecificInternalEnergy * actualFlow;
        var hotwellFlowWorkAdditionRate = condensateSpecificFlowWork * actualFlow;
        var hotwellEnergyAdditionRate = condensateAdvectedSpecificEnergy * actualFlow;
        var heatRejectionPower = steamEnergyRemovalRate - hotwellEnergyAdditionRate;
        if (heatRejectionPower < Power.Zero)
        {
            throw new InvalidOperationException(
                $"Condenser '{definition.Id}' produced negative heat rejection from the committed steam-space/condensate phase-change energy gradient.");
        }

        return new CondenserSolution(
            definition,
            coolingBoundaryInput,
            steamSpace,
            hotwell,
            condensableVaporMassFraction,
            availableCondensableMass,
            inventoryLimitedFlow,
            steamToCoolingTemperatureDifference,
            installedHeatRejectionCapacity,
            surfaceHeatTransferLimitedPower,
            effectiveHeatRejectionCapacity,
            thermalLimitedFlow,
            actualFlow,
            condensateState,
            steamSpecificFlowWork,
            steamSpecificEnthalpy,
            steamAdvectedSpecificEnergy,
            condensateSpecificFlowWork,
            condensateSpecificEnthalpy,
            condensateAdvectedSpecificEnergy,
            steamInternalEnergyRemovalRate,
            steamFlowWorkRemovalRate,
            steamEnergyRemovalRate,
            hotwellInternalEnergyAdditionRate,
            hotwellFlowWorkAdditionRate,
            hotwellEnergyAdditionRate,
            heatRejectionPower);
    }

    private static PlantNetworkSourceTerms BuildSourceTerms(IEnumerable<CondenserSolution> solutions)
    {
        var fluidBalances = new Dictionary<string, FluidNodeBalance>(StringComparer.Ordinal);
        var totalHeatRejectionPower = Power.Zero;

        foreach (var solution in solutions.OrderBy(static item => item.Definition.Id, StringComparer.Ordinal))
        {
            AddBalance(
                fluidBalances,
                solution.Definition.SteamSpaceNodeId,
                new FluidNodeBalance(-solution.ActualCondensationMassFlowRate, -solution.SteamEnergyRemovalRate));
            AddBalance(
                fluidBalances,
                solution.Definition.HotwellNodeId,
                new FluidNodeBalance(solution.ActualCondensationMassFlowRate, solution.HotwellEnergyAdditionRate));
            totalHeatRejectionPower += solution.HeatRejectionPower;
        }

        return new PlantNetworkSourceTerms(
            fluidBalances,
            new Dictionary<string, ThermalEnergyBalance>(StringComparer.Ordinal),
            MassFlowRate.Zero,
            -totalHeatRejectionPower);
    }

    private static CondenserSnapshot BuildCondenserSnapshot(
        CondenserSolution solution,
        PlantState candidatePlantState)
    {
        var finalSteamSpace = candidatePlantState.GetFluidNode(solution.Definition.SteamSpaceNodeId);
        var finalHotwell = candidatePlantState.GetFluidNode(solution.Definition.HotwellNodeId);

        return new CondenserSnapshot(
            solution.Definition.Id,
            solution.Definition.TurbineStageGroupId,
            solution.Definition.SteamSpaceNodeId,
            solution.Definition.HotwellNodeId,
            solution.Definition.CoolingBoundaryId,
            solution.InitialSteamSpace.Pressure,
            finalSteamSpace.Pressure,
            VacuumBelowAtmosphere(solution.InitialSteamSpace.Pressure),
            VacuumBelowAtmosphere(finalSteamSpace.Pressure),
            solution.InitialSteamSpace.Temperature,
            finalSteamSpace.Temperature,
            solution.InitialSteamSpace.Phase,
            finalSteamSpace.Phase,
            solution.InitialSteamSpace.VaporQuality,
            finalSteamSpace.VaporQuality,
            solution.CondensableVaporMassFraction,
            solution.AvailableCondensableMass,
            solution.Definition.MaximumCondensationMassFlowRate,
            solution.CoolingBoundaryInput.CoolantTemperature,
            solution.SteamToCoolingTemperatureDifference,
            solution.Definition.OverallHeatTransferConductance,
            solution.SurfaceHeatTransferLimitedPower,
            solution.EffectiveHeatRejectionCapacity,
            solution.InventoryLimitedCondensationMassFlowRate,
            solution.ThermalLimitedCondensationMassFlowRate,
            solution.ActualCondensationMassFlowRate,
            solution.Definition.EnergyTransportMode,
            solution.InitialSteamSpace.SpecificInternalEnergy,
            solution.SteamSpecificFlowWork,
            solution.SteamSpecificEnthalpy,
            solution.SteamAdvectedSpecificEnergy,
            solution.CondensateState.SpecificInternalEnergy,
            solution.CondensateSpecificFlowWork,
            solution.CondensateSpecificEnthalpy,
            solution.CondensateAdvectedSpecificEnergy,
            solution.SteamInternalEnergyRemovalRate,
            solution.SteamFlowWorkRemovalRate,
            solution.SteamEnergyRemovalRate,
            solution.HotwellInternalEnergyAdditionRate,
            solution.HotwellFlowWorkAdditionRate,
            solution.HotwellEnergyAdditionRate,
            solution.HeatRejectionPower,
            solution.InitialHotwell.Mass,
            finalHotwell.Mass,
            solution.InitialHotwell.Temperature,
            finalHotwell.Temperature,
            solution.InitialHotwell.Phase,
            finalHotwell.Phase);
    }


    /// <summary>A mixture already is at saturation: its committed temperature is used as it is, without another inversion.</summary>
    private static Temperature ResolveDrivingTemperature(
        CondenserDefinition definition,
        FluidNodeState steamSpace,
        IWaterSteamSaturationPropertyProvider? saturationPropertyProvider)
        => definition.DrivingTemperatureMode == CondenserDrivingTemperatureMode.SaturationAtSteamSpacePressure
            && steamSpace.Phase == FluidPhase.SuperheatedVapor
            ? saturationPropertyProvider!.GetSaturationProperties(steamSpace.Pressure).Temperature
            : steamSpace.Temperature;

    private static CondensateTransportState ResolveCondensateTransportState(
        CondenserDefinition definition,
        FluidNodeState steamSpace,
        FluidNodeState hotwell,
        IWaterSteamSaturationPropertyProvider? saturationPropertyProvider,
        IWaterSteamPhaseTransportPropertyProvider? phaseTransportPropertyProvider)
    {
        return definition.CondensateEnergyMode switch
        {
            CondenserCondensateEnergyMode.LegacyHotwellSpecificInternalEnergy => new CondensateTransportState(
                hotwell.SpecificInternalEnergy,
                hotwell.Pressure,
                hotwell.Density),
            CondenserCondensateEnergyMode.SaturatedLiquidAtSteamSpacePressure => ResolveSaturatedLiquidTransportState(
                definition,
                steamSpace,
                saturationPropertyProvider,
                phaseTransportPropertyProvider),
            _ => throw new InvalidOperationException(
                $"Condenser '{definition.Id}' uses unsupported condensate-energy mode '{definition.CondensateEnergyMode}'."),
        };
    }

    private static CondensateTransportState ResolveSaturatedLiquidTransportState(
        CondenserDefinition definition,
        FluidNodeState steamSpace,
        IWaterSteamSaturationPropertyProvider? saturationPropertyProvider,
        IWaterSteamPhaseTransportPropertyProvider? phaseTransportPropertyProvider)
    {
        if (phaseTransportPropertyProvider is { } phaseTransport)
        {
            var properties = phaseTransport.GetSaturatedPhaseTransportProperties(steamSpace.Pressure);
            return new CondensateTransportState(properties.SaturatedLiquidInternalEnergy,
                steamSpace.Pressure, properties.SaturatedLiquidDensity);
        }

        var saturation = (saturationPropertyProvider
                ?? throw new InvalidOperationException(
                    $"Condenser '{definition.Id}' requires saturation properties for pressure-resolved condensate energy."))
            .GetSaturationProperties(steamSpace.Pressure);
        return new CondensateTransportState(
            saturation.SaturatedLiquidInternalEnergy,
            steamSpace.Pressure,
            saturation.SaturatedLiquidDensity);
    }

    private static double ResolveCondensableVaporMassFraction(FluidNodeState steamSpace)
        => steamSpace.Phase switch
        {
            FluidPhase.SuperheatedVapor => 1d,
            FluidPhase.SaturatedMixture => steamSpace.VaporQuality?.Fraction
                ?? throw new InvalidOperationException(
                    $"Saturated condenser steam-space node '{steamSpace.Id}' does not expose vapor quality."),
            FluidPhase.SubcooledLiquid => 0d,
            _ => 0d,
        };

    private static PressureDifference VacuumBelowAtmosphere(Pressure absolutePressure)
        => PressureDifference.FromPascals(Math.Max(0d, Pressure.StandardAtmosphere.Pascals - absolutePressure.Pascals));

    private static void AddBalance(
        IDictionary<string, FluidNodeBalance> balances,
        string nodeId,
        FluidNodeBalance balance)
    {
        balances[nodeId] = balances.TryGetValue(nodeId, out var existing)
            ? existing + balance
            : balance;
    }

    private sealed record CondenserSolution(
        CondenserDefinition Definition,
        CondenserCoolingBoundaryInput CoolingBoundaryInput,
        FluidNodeState InitialSteamSpace,
        FluidNodeState InitialHotwell,
        double CondensableVaporMassFraction,
        Mass AvailableCondensableMass,
        MassFlowRate InventoryLimitedCondensationMassFlowRate,
        TemperatureDifference SteamToCoolingTemperatureDifference,
        Power InstalledHeatRejectionCapacity,
        Power SurfaceHeatTransferLimitedPower,
        Power EffectiveHeatRejectionCapacity,
        MassFlowRate ThermalLimitedCondensationMassFlowRate,
        MassFlowRate ActualCondensationMassFlowRate,
        CondensateTransportState CondensateState,
        SpecificEnergy SteamSpecificFlowWork,
        SpecificEnergy SteamSpecificEnthalpy,
        SpecificEnergy SteamAdvectedSpecificEnergy,
        SpecificEnergy CondensateSpecificFlowWork,
        SpecificEnergy CondensateSpecificEnthalpy,
        SpecificEnergy CondensateAdvectedSpecificEnergy,
        Power SteamInternalEnergyRemovalRate,
        Power SteamFlowWorkRemovalRate,
        Power SteamEnergyRemovalRate,
        Power HotwellInternalEnergyAdditionRate,
        Power HotwellFlowWorkAdditionRate,
        Power HotwellEnergyAdditionRate,
        Power HeatRejectionPower);

    private sealed record CondensateTransportState(
        SpecificEnergy SpecificInternalEnergy,
        Pressure Pressure,
        Density Density);
}
