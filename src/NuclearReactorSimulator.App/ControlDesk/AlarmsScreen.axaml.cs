using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class AlarmsScreen : UserControl
{
    public AlarmsScreen() => InitializeComponent();

    private void OnChoose(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: AlarmTile tile })
        {
            (DataContext as ControlDeskViewModel)?.ChooseAlarm(tile);
        }
    }
}
