using Avalonia;
using Avalonia.Controls;
using IndustrialControls.Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class DeskReadout : UserControl
{
    public static readonly StyledProperty<string> LabelProperty = AvaloniaProperty.Register<DeskReadout, string>(nameof(Label), string.Empty);
    public static readonly StyledProperty<string> UnitProperty = AvaloniaProperty.Register<DeskReadout, string>(nameof(Unit), string.Empty);
    public static readonly StyledProperty<DeskReading> ReadingProperty = AvaloniaProperty.Register<DeskReadout, DeskReading>(nameof(Reading), DeskReading.Missing);
    public static readonly StyledProperty<LedDisplayColor> LedColorProperty = AvaloniaProperty.Register<DeskReadout, LedDisplayColor>(nameof(LedColor), LedDisplayColor.Green);

    public DeskReadout() => InitializeComponent();

    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string Unit
    {
        get => GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public DeskReading Reading
    {
        get => GetValue(ReadingProperty);
        set => SetValue(ReadingProperty, value);
    }

    public LedDisplayColor LedColor
    {
        get => GetValue(LedColorProperty);
        set => SetValue(LedColorProperty, value);
    }
}
