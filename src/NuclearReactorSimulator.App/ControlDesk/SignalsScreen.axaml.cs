using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using IndustrialControls.Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed partial class SignalsScreen : UserControl
{
    private static readonly string[] Units = ["MW", "MWe", "MPa", "MPa", "%", "%"];
    private static readonly Color[] TraceColors = [Color.Parse("#F2A33A"), Color.Parse("#63D678")];
    private readonly TrendChart[] _charts;
    private readonly IlluminatedPushButton[] _windows;
    private readonly SignalTraceSeries[] _series = new SignalTraceSeries[SignalRecorder.Names.Count];
    private SignalRecorder? _recorder;

    public SignalsScreen()
    {
        InitializeComponent();
        _charts = [PowerChart, PressureChart, PercentChart];
        _windows = [Window1, Window5, Window15];
        TextBlock[] readouts = [PowerReadout, PressureReadout, PercentReadout];
        for (var index = 0; index < _charts.Length; index++)
        {
            var readout = readouts[index];
            _charts[index].PropertyChanged += (sender, e) =>
            {
                if (e.Property.Name == nameof(TrendChart.CursorReadout))
                {
                    readout.Text = ReadoutText(((TrendChart)sender!).CursorReadout);
                }
            };
            readout.Text = ReadoutText(_charts[index].CursorReadout);
        }

        for (var index = 0; index < _series.Length; index++)
        {
            var chart = _charts[index / 2];
            chart.MaxSamplesPerSeries = SignalRecorder.Capacity;
            chart.TimeLabelMode = TrendTimeLabelMode.Relative;
            chart.VerticalGridDivisions = 5;
            _series[index] = chart.AddSeries(SignalRecorder.Names[index], Units[index], TraceColors[index % 2]);
        }

        ReadingCursor.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty)
            {
                ShowCursor();
            }
        };
        ShowCursor();
        ShowWindow(Window1);
        DataContextChanged += (_, _) => Attach((DataContext as ControlDeskViewModel)?.Recorder);
    }

    /// <summary>A new plant or session brings a new recorder: the old curves go away with the old one.</summary>
    private void Attach(SignalRecorder? recorder)
    {
        if (ReferenceEquals(recorder, _recorder))
        {
            return;
        }

        if (_recorder is not null)
        {
            _recorder.Recorded -= Add;
        }

        foreach (var chart in _charts)
        {
            chart.ClearSamples();
        }

        _recorder = recorder;
        if (recorder is not null)
        {
            foreach (var sample in recorder.Samples)
            {
                Add(sample);
            }

            recorder.Recorded += Add;
        }
    }

    private void Add(DeskSample sample)
    {
        for (var index = 0; index < _series.Length; index++)
        {
            // An unavailable sample breaks the curve; its zero is never joined to the others.
            var reading = sample.Values[index];
            _charts[index / 2].AddSample(_series[index], sample.Seconds, reading.Value, reading.Quality);
        }
    }

    private void OnWindow(object? sender, RoutedEventArgs e) => ShowWindow((IlluminatedPushButton)sender!);

    private void ShowWindow(IlluminatedPushButton selected)
    {
        foreach (var window in _windows)
        {
            window.IsLampOn = ReferenceEquals(window, selected);
        }

        foreach (var chart in _charts)
        {
            chart.TimeWindowSeconds = double.Parse((string)selected.Tag!, CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The library writes the quality of each value in English.</summary>
    internal static string ReadoutText(string published) => published
        .Replace(" [GOOD]", string.Empty, StringComparison.Ordinal)
        .Replace("[UNAVAILABLE]", "[NON DISPONIBILE]", StringComparison.Ordinal)
        .Replace("[BAD]", "[CATTIVA]", StringComparison.Ordinal)
        .Replace("[UNCERTAIN]", "[INCERTA]", StringComparison.Ordinal)
        .Replace("NO DATA", "DATI ASSENTI", StringComparison.Ordinal)
        .Replace(" | ", "   ", StringComparison.Ordinal);

    private void ShowCursor()
    {
        foreach (var chart in _charts)
        {
            chart.CursorFraction = ReadingCursor.Value;
        }
    }
}
