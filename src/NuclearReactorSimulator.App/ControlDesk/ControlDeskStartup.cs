namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>The new control desk opens only on request until it covers every function of the previous window.</summary>
internal static class ControlDeskStartup
{
    public const string Argument = "--nuova-interfaccia";

    public static bool IsSelectionArgument(string argument) => string.Equals(argument, Argument, StringComparison.OrdinalIgnoreCase);

    public static bool IsRequested(IEnumerable<string> arguments) => arguments.Any(IsSelectionArgument);
}
