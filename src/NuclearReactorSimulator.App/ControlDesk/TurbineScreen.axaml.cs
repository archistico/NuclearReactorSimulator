using Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class TurbineScreen : UserControl
{
    public TurbineScreen()
    {
        InitializeComponent();
        Diagram.SizeChanged += (_, _) => Diagram.FitToContent(6d);

        // The knob only chooses: the value reaches the plant with CONFERMA.
        ValveKnob.ValueRequested += (_, e) => (DataContext as ControlDeskViewModel)?.ChooseControlValvePosition(e.Value);
    }
}
