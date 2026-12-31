using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;
using Xunit;
using static NuclearReactorSimulator.Simulation.Physics.Fluids.ReferenceConsistentTabulatedInverseResolver;

namespace NuclearReactorSimulator.Simulation.Tests.Physics.Fluids;

/// <summary>The C4 closure once had no answer beside dry saturated steam; this stopped the first R4 load rise.</summary>
public sealed class C4VaporGapTests
{
    private readonly ReferenceConsistentTabulatedInverseResolver resolver = new();

    [Fact]
    public void SteamStateThatStoppedR4_IsResolvedByTheBridge()
    {
        Assert.True(resolver.TryResolveWithPath(0.030223667080057422, 2586561.5151841207, out var state, out var path));
        Assert.Equal(ResolutionPath.VaporGapBridge, path);
        Assert.Equal(FluidPhase.SuperheatedVapor, state.Phase);
        Assert.InRange(state.PressureMegapascals, 6.40, 6.41);
    }

    /// <summary>Dry steam at these temperatures, from 300 J/kg below saturation to 6 kJ/kg above it.</summary>
    [Theory]
    [InlineData(320d)]
    [InlineData(374d)]
    [InlineData(450d)]
    [InlineData(520d)]
    [InlineData(554d)]
    [InlineData(600d)]
    public void EnergiesAcrossDrySteam_AlwaysHaveAnAnswerCloseToIf97(double kelvins)
    {
        var saturation = IapwsIf97Reference.SaturationPressureMegapascals(kelvins);
        var dry = IapwsIf97Reference.Region2(kelvins, saturation);
        for (var margin = -300d; margin <= 6_000d; margin += margin is > -1d and < 1d ? 0.01d : 1d)
        {
            Assert.True(resolver.TryResolveWithPath(dry.SpecificVolumeCubicMetresPerKilogram, dry.SpecificInternalEnergyJoulesPerKilogram + margin, out var state, out _), $"{margin} J/kg");
            Assert.InRange(state.PressureMegapascals / saturation, 0.99, 1.02);
        }
    }

    [Theory]
    [InlineData(0.03, -1e5)]
    [InlineData(0.03, 6e6)]
    [InlineData(1e-5, 2.6e6)]
    public void StatesOutsideTheTable_AreStillRejected(double volume, double energy) => Assert.False(resolver.TryResolve(volume, energy, out _));
}
