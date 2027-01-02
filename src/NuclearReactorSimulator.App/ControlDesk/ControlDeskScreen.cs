using System.ComponentModel;

namespace NuclearReactorSimulator.App.ControlDesk;

public enum ControlDeskScreen
{
    Plant,
    Reactor,
    Primary,
    Turbine,
    Condensate,
    Grid,
    Alarms,
    Signals,
    Mission,
    Computer,
}

/// <summary>One key of the navigation row. Its lamp follows <see cref="IsSelected"/>.</summary>
public sealed class ControlDeskScreenEntry(ControlDeskScreen screen, string key, string title, string question, bool isReady) : INotifyPropertyChanged
{
    private bool _isSelected;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ControlDeskScreen Screen { get; } = screen;

    public string Title { get; } = title;

    public string Question { get; } = question;

    public bool IsReady { get; } = isReady;

    public string Label { get; } = $"{key} {title}";

    public bool IsSelected
    {
        get => _isSelected;
        internal set
        {
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }
}
