namespace NuclearReactorSimulator.Application.ControlRoom;

/// <summary>How the load target of the operator becomes a slow common ramp of generator load and reactor power.</summary>
public sealed record CoordinatedLoadPolicy
{
    public CoordinatedLoadPolicy(double maximumLoadWatts, double loadWattsPerMinute, double reactorWattsPerLoadWatt)
    {
        MaximumLoadWatts = Positive(maximumLoadWatts, nameof(maximumLoadWatts));
        LoadWattsPerMinute = Positive(loadWattsPerMinute, nameof(loadWattsPerMinute));
        ReactorWattsPerLoadWatt = Positive(reactorWattsPerLoadWatt, nameof(reactorWattsPerLoadWatt));
    }

    public double MaximumLoadWatts { get; }

    public double LoadWattsPerMinute { get; }

    /// <summary>Reactor thermal power asked for each watt of requested electrical load.</summary>
    public double ReactorWattsPerLoadWatt { get; }

    private static double Positive(double value, string parameterName)
        => double.IsFinite(value) && value > 0d
            ? value
            : throw new ArgumentOutOfRangeException(parameterName, value, "Coordinated-load values must be finite and greater than zero.");
}
