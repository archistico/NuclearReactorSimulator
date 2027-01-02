using System.Globalization;
using Avalonia;
using NuclearReactorSimulator.App.Composition;
using NuclearReactorSimulator.App.ControlDesk;

namespace NuclearReactorSimulator.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var avaloniaArgs = args
            .Where(static arg => !MissionChallengeStartupSelection.IsSelectionArgument(arg) && !ControlDeskStartup.IsSelectionArgument(arg))
            .ToArray();
        if (ControlDeskStartup.IsRequested(args))
        {
            // The instruments translate their own captions; numbers keep the format published by the plant.
            CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("it-IT");
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(avaloniaArgs);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder
            .Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}
