using Avalonia;
using Avalonia.Data;
using Avalonia.Reactive;
using IndustrialControls.Avalonia.Controls;
using Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class ReactorScreen : UserControl
{
    private readonly LevelMeterChannel _void = new() { Label = "VUOTO" };

    public ReactorScreen()
    {
        InitializeComponent();
        VoidMeter.Channels = [_void];

        // A meter channel is not a control and has no data context of its own.
        this.GetObservable(ReadingProperty).Subscribe(new AnonymousObserver<DeskReading>(reading =>
        {
            _void.Quality = reading.Quality;
            _void.Value = reading.Value;
        }));
        Bind(ReadingProperty, new Binding("Reactor.Void") { FallbackValue = DeskReading.Missing });
    }

    private static readonly StyledProperty<DeskReading> ReadingProperty = AvaloniaProperty.Register<ReactorScreen, DeskReading>("Void", DeskReading.Missing);
}
