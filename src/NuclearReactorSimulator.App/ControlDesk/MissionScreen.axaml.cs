using Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class MissionScreen : UserControl
{
    public MissionScreen()
    {
        InitializeComponent();
        Events.MoveRequested += rows => (DataContext as ControlDeskViewModel)?.MoveEvent(rows);
        Events.RowClicked += row => (DataContext as ControlDeskViewModel)?.ClickEventRow(row);
        Events.Confirmed += () => (DataContext as ControlDeskViewModel)?.OpenEventCommand.Execute(null);
    }
}
