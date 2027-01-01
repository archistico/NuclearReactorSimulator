using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Domain.Physics.TurbineIsland.Turbine;
using Xunit;

namespace NuclearReactorSimulator.Domain.Tests.Physics.TurbineIsland.Turbine;

public sealed class TurbineConeLawDefinitionTests
{
    [Fact]
    public void ResolveCapacity_PassesThroughTheReferencePoint() =>
        Assert.Equal(13d, Capacity(4d, 20d, 0.01d), 12);

    [Fact]
    public void ResolveCapacity_GrowsWithTheRootOfPressureTimesDensityWhenTheExhaustIsNearVacuum()
    {
        var law = Law(exhaustMegapascals: 0d);

        Assert.Equal(26d, law.ResolveCapacity(Pressure.FromMegapascals(8d), Density.FromKilogramsPerCubicMetre(40d), Pressure.FromMegapascals(0d)).KilogramsPerSecond, 12);
    }

    [Fact]
    public void ResolveCapacity_FallsToZeroAsTheExhaustReachesTheInlet()
    {
        Assert.InRange(Capacity(4d, 20d, 3.9d), 0d, 4d);
        Assert.Equal(0d, Capacity(4d, 20d, 4d));
        Assert.Equal(0d, Capacity(4d, 20d, 5d));
    }

    [Theory]
    [InlineData(0d, 4d, 20d, 0.01d, 2d)]
    [InlineData(13d, 4d, 0d, 0.01d, 2d)]
    [InlineData(13d, 0.01d, 20d, 0.01d, 2d)]
    [InlineData(13d, 4d, 20d, 0.01d, 1d)]
    [InlineData(13d, 4d, 20d, 0.01d, double.NaN)]
    public void Constructor_RejectsAnUnusableReferenceOrCap(double flow, double inlet, double density, double exhaust, double cap) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new TurbineConeLawDefinition(
            MassFlowRate.FromKilogramsPerSecond(flow), Pressure.FromMegapascals(inlet), Density.FromKilogramsPerCubicMetre(density), Pressure.FromMegapascals(exhaust), cap));

    [Fact]
    public void StageGroup_RejectsTwoFlowLawsAtOnce() =>
        Assert.Throws<ArgumentException>(() => new TurbineStageGroupDefinition(
            "stage", "boundary", "exhaust", "rotor", SpecificEnergy.FromKilojoulesPerKilogram(500d), TurbineEfficiency.FromPercent(80d),
            expansionResistance: QuadraticHydraulicResistance.FromPascalSecondsSquaredPerKilogramSquared(21_400d),
            coneLaw: Law(0.01d)));

    private static double Capacity(double inlet, double density, double exhaust) =>
        Law(0.01d).ResolveCapacity(Pressure.FromMegapascals(inlet), Density.FromKilogramsPerCubicMetre(density), Pressure.FromMegapascals(exhaust)).KilogramsPerSecond;

    private static TurbineConeLawDefinition Law(double exhaustMegapascals) => new(
        MassFlowRate.FromKilogramsPerSecond(13d), Pressure.FromMegapascals(4d), Density.FromKilogramsPerCubicMetre(20d), Pressure.FromMegapascals(exhaustMegapascals), 2d);
}
