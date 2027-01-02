using Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class PlantScreen : UserControl
{
    public PlantScreen()
    {
        InitializeComponent();
        Diagram.SizeChanged += (_, _) => Diagram.FitToContent(12d);
        Diagram.ElementInvoked += (_, _) => (DataContext as ControlDeskViewModel)?.OpenComponentCommand.Execute(null);
    }
}
