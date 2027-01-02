using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>One recorded instant. A missing value is kept as missing, so the curve breaks there.</summary>
public sealed record DeskSample(double Seconds, IReadOnlyList<DeskReading> Values);

/// <summary>Keeps the last quarter of an hour of simulated time for the signal screen, also while another screen is shown.</summary>
public sealed class SignalRecorder(TimeSpan? stepDuration)
{
    public const double SamplePeriodSeconds = 0.5d;
    public const int Capacity = 1801;

    public static readonly IReadOnlyList<string> Names = ["Termica", "Elettrica", "Corpo cilindrico", "Ingresso turbina", "Livello", "Valvola"];
    private readonly Queue<DeskSample> _samples = new();
    private double _last = double.NegativeInfinity;

    public event Action<DeskSample>? Recorded;

    public IReadOnlyCollection<DeskSample> Samples => _samples;

    public void Observe(ControlRoomSnapshot snapshot)
    {
        if (stepDuration is not { } duration || snapshot.RunState == ControlRoomRunState.ShellOnly)
        {
            return;
        }

        var seconds = duration.TotalSeconds * snapshot.LogicalStep;
        if (seconds - _last < SamplePeriodSeconds)
        {
            return;
        }

        _last = seconds;
        var sample = new DeskSample(seconds, Read(snapshot));
        _samples.Enqueue(sample);
        if (_samples.Count > Capacity)
        {
            _samples.Dequeue();
        }

        Recorded?.Invoke(sample);
    }

    /// <summary>The six signals in the order of <see cref="Names"/>.</summary>
    public static IReadOnlyList<DeskReading> Read(ControlRoomSnapshot snapshot)
    {
        var drum = snapshot.PrimaryCircuit.SteamDrums.Count == 0 ? null : snapshot.PrimaryCircuit.SteamDrums[0];
        var train = snapshot.TurbineSecondary.AdmissionTrains.Count == 0 ? null : snapshot.TurbineSecondary.AdmissionTrains[0];
        return
        [
            DeskReading.From(snapshot.ReactorCore.ReactorThermalPower, 0d, 50d),
            DeskReading.From(snapshot.Electrical.GrossElectricalOutput, 0d, 10d),
            DeskReading.From(drum?.Pressure, 0d, 10d),
            DeskReading.From(train?.TurbineInletPressure, 0d, 10d),
            DeskReading.From(drum?.Level, 0d, 100d),
            DeskReading.From(train?.ControlValvePosition, 0d, 100d),
        ];
    }
}

/// <summary>Values of the signal screen.</summary>
public sealed record SignalsDesk(IReadOnlyList<DeskReading> Readings, string ValidText, bool AreAllValid)
{
    public static SignalsDesk From(ControlRoomSnapshot snapshot) => new(
        SignalRecorder.Read(snapshot),
        $"{snapshot.ValidMeasuredSignalCount} SU {snapshot.TotalMeasuredSignalCount}",
        snapshot.TotalMeasuredSignalCount > 0 && snapshot.InvalidMeasuredSignalCount == 0);
}
