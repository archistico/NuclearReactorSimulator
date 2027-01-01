namespace NuclearReactorSimulator.Application.ControlRoom;

/// <summary>
/// What one load or speed command does in the loaded plant version. The engine publishes its own command policy, so the
/// control room never describes the increments of a different version.
/// </summary>
/// <param name="SpeedIncrementRpm">Change of the speed reference for one accepted command.</param>
/// <param name="LoadIncrementMegawatts">Change of the load target for one accepted command.</param>
/// <param name="MaximumLoadMegawatts">Highest load that a command can ask for.</param>
/// <param name="RampMegawattsPerMinute">Speed of the common reactor/turbine ramp; null when the request changes at once.</param>
/// <param name="TargetLoadMegawatts">Load the running ramp is heading to; null when no ramp is running.</param>
public sealed record GeneratorLoadCommandPresentation(
    double SpeedIncrementRpm,
    double LoadIncrementMegawatts,
    double MaximumLoadMegawatts,
    double? RampMegawattsPerMinute,
    double? TargetLoadMegawatts);
