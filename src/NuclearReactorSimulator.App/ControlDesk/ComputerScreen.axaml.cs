using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class ComputerScreen : UserControl
{
    private const int ScrollRows = 10;

    public ComputerScreen()
    {
        InitializeComponent();
        Terminal.MoveRequested += rows => Desk?.Move(rows);
        Terminal.RowClicked += row => Desk?.ClickRow(row);
        Terminal.Confirmed += () => Desk?.ExecuteCommand.Execute(null);
    }

    private ComputerDesk? Desk => (DataContext as ControlDeskViewModel)?.Computer;

    private void OnUp(object? sender, RoutedEventArgs e) => Desk?.Move(Desk.IsReadingPage ? -ScrollRows : -1);

    private void OnDown(object? sender, RoutedEventArgs e) => Desk?.Move(Desk.IsReadingPage ? ScrollRows : 1);
}
