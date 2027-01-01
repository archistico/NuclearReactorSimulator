using NuclearReactorSimulator.Domain.Physics.Quantities;

namespace NuclearReactorSimulator.Domain.Physics.TurbineIsland.Turbine;

/// <summary>
/// Steam swallowing capacity of a stage group after Stodola's cone law: the flow is proportional to
/// sqrt(p * rho * (1 - (exhaust pressure / p)^2)) and passes through one reference point.
/// The admission valves cap it at <see cref="MaximumAdmissionFlowRatio"/> times their own flow, so that a closed valve stops the stage at once.
/// The cap is a numerical choice, not plant data: at or below one, the steam left behind a closing valve could never leave.
/// </summary>
public sealed class TurbineConeLawDefinition
{
    private readonly double coefficient;

    public TurbineConeLawDefinition(
        MassFlowRate referenceMassFlowRate,
        Pressure referenceInletPressure,
        Density referenceInletDensity,
        Pressure referenceExhaustPressure,
        double maximumAdmissionFlowRatio)
    {
        if (referenceMassFlowRate <= MassFlowRate.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(referenceMassFlowRate), referenceMassFlowRate, "Cone-law reference flow must be greater than zero.");
        }

        if (referenceInletDensity <= Density.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(referenceInletDensity), referenceInletDensity, "Cone-law reference density must be greater than zero.");
        }

        if (referenceExhaustPressure.Pascals < 0d || referenceInletPressure <= referenceExhaustPressure)
        {
            throw new ArgumentOutOfRangeException(nameof(referenceInletPressure), referenceInletPressure, "Cone-law reference inlet pressure must exceed a non-negative exhaust pressure.");
        }

        if (!double.IsFinite(maximumAdmissionFlowRatio) || maximumAdmissionFlowRatio <= 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumAdmissionFlowRatio), maximumAdmissionFlowRatio, "The admission cap must be finite and greater than one.");
        }

        ReferenceMassFlowRate = referenceMassFlowRate;
        ReferenceInletPressure = referenceInletPressure;
        ReferenceInletDensity = referenceInletDensity;
        ReferenceExhaustPressure = referenceExhaustPressure;
        MaximumAdmissionFlowRatio = maximumAdmissionFlowRatio;
        coefficient = referenceMassFlowRate.KilogramsPerSecond / Shape(referenceInletPressure, referenceInletDensity, referenceExhaustPressure);
    }

    public MassFlowRate ReferenceMassFlowRate { get; }

    public Pressure ReferenceInletPressure { get; }

    public Density ReferenceInletDensity { get; }

    public Pressure ReferenceExhaustPressure { get; }

    public double MaximumAdmissionFlowRatio { get; }

    public MassFlowRate ResolveCapacity(Pressure inletPressure, Density inletDensity, Pressure exhaustPressure) =>
        inletPressure <= exhaustPressure
            ? MassFlowRate.Zero
            : MassFlowRate.FromKilogramsPerSecond(coefficient * Shape(inletPressure, inletDensity, exhaustPressure));

    private static double Shape(Pressure inlet, Density density, Pressure exhaust)
    {
        var ratio = exhaust.Pascals / inlet.Pascals;
        return Math.Sqrt(inlet.Pascals * density.KilogramsPerCubicMetre * (1d - (ratio * ratio)));
    }
}
