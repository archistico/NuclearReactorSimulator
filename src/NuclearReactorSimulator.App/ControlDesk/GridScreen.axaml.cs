using Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class GridScreen : UserControl
{
    public GridScreen()
    {
        InitializeComponent();

        // The knob only chooses: the value reaches the plant with CONFERMA.
        LoadKnob.ValueRequested += (_, e) => (DataContext as ControlDeskViewModel)?.ChooseLoad(e.Value);
    }
}
