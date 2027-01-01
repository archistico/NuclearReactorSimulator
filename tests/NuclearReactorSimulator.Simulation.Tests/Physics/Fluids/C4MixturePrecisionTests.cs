using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using Xunit;

namespace NuclearReactorSimulator.Simulation.Tests.Physics.Fluids;

/// <summary>The C4 mixture pressure once answered in steps of 0.003 Pa, coarser than the residual limit of the R3 starting point.</summary>
public sealed class C4MixturePrecisionTests
{
    [Theory]
    [InlineData(0.0025522d, 1_285_400d)]
    [InlineData(0.0302d, 2_586_300d)]
    [InlineData(0.0509d, 2_583_000d)]
    public void MixturePressure_FollowsTinyEnergyChangesWithoutSteps(double specificVolume, double specificEnergy)
    {
        ReferenceConsistentTabulatedInverseResolver resolver = new();
        double? previous = null;
        for (var i = -2_000; i <= 2_000; i++)
        {
            Assert.True(resolver.TryResolve(specificVolume, specificEnergy * (1d + (i * 1e-13d)), out var state));
            Assert.Equal(FluidPhase.SaturatedMixture, state.Phase);
            Assert.True(previous is null || Math.Abs(state.PressureMegapascals - previous.Value) * 1e6d <= 3e-5d);
            previous = state.PressureMegapascals;
        }
    }
}
