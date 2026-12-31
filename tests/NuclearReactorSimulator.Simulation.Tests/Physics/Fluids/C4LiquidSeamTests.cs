using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using Xunit;
using static NuclearReactorSimulator.Simulation.Physics.Fluids.ReferenceConsistentTabulatedInverseResolver;

namespace NuclearReactorSimulator.Simulation.Tests.Physics.Fluids;

/// <summary>The C4 pressure once jumped where the liquid table begins; this stopped the second R4 load rise.</summary>
public sealed class C4LiquidSeamTests
{
    private readonly ReferenceConsistentTabulatedInverseResolver resolver = new();

    [Fact]
    public void PressureNeededByTheStoppedLoadRise_CanNowBeReached()
    {
        const double volume = 10d / 7509.308278259127d;
        Assert.True(resolver.TryResolveWithPath(volume, 1227435.4797100287 - 138d, out var state, out var path));
        Assert.Equal(ResolutionPath.LiquidSeamBridge, path);
        Assert.Equal(FluidPhase.SubcooledLiquid, state.Phase);
        Assert.InRange(state.PressureMegapascals, 6.77, 6.79);
    }

    /// <summary>From just below saturated liquid to 9 kJ/kg above it, across the mixture, the bridge and the table.</summary>
    [Theory]
    [InlineData(300d)]
    [InlineData(319.2d)]
    [InlineData(420d)]
    [InlineData(500.3d)]
    [InlineData(553.1d)]
    [InlineData(600.7d)]
    public void PressureAcrossTheSeam_IsContinuousAndCloseToIf97(double kelvins)
    {
        var saturation = IapwsIf97Reference.SaturationPressureMegapascals(kelvins);
        var liquid = IapwsIf97Reference.Region1(kelvins, saturation);
        var volume = liquid.SpecificVolumeCubicMetresPerKilogram;
        double? previous = null;
        var bridged = 0;
        for (var margin = -20d; margin <= 9_000d; margin += 1d)
        {
            var energy = liquid.SpecificInternalEnergyJoulesPerKilogram + margin;
            Assert.True(resolver.TryResolveWithPath(volume, energy, out var state, out var path), $"{margin} J/kg");
            Assert.True(previous is null || Math.Abs(state.PressureMegapascals - previous.Value) < 0.001, $"Jump at {margin} J/kg");
            previous = state.PressureMegapascals;
            if (path == ResolutionPath.LiquidSeamBridge && margin % 100d == 0d
                && IapwsIf97Reference.TryResolveRegion1FromSpecificVolumeAndInternalEnergy(volume, energy, out var exact))
            {
                bridged++;
                Assert.InRange(state.PressureMegapascals - exact.PressureMegapascals, -0.010, 0.010);
            }
        }

        Assert.True(bridged > 0);
    }
}
