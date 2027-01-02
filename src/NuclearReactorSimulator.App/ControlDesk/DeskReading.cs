using System.Globalization;
using IndustrialControls.Avalonia.Controls;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.ControlRoom.Hmi;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>One plant value ready for the instruments. A missing value stays missing: it never becomes a zero.</summary>
public sealed record DeskReading(
    string Text,
    double Value,
    bool IsAvailable,
    SignalQuality Quality,
    double Minimum,
    double Maximum,
    int MajorTicks,
    double HighLimit,
    TankThresholds? LevelLimits)
{
    public const string MissingText = "--";

    public static DeskReading Missing { get; } = From(null, 0d, 1d);

    /// <param name="value">Published value, or null when the plant does not have it.</param>
    /// <param name="minimum">Bottom of the scale when the simulator publishes none.</param>
    /// <param name="maximum">Top of the scale when the simulator publishes none.</param>
    public static DeskReading From(ControlRoomValueSnapshot? value, double minimum, double maximum)
    {
        var scale = value?.InstrumentScale;
        var available = value?.NumericValue is { } number && double.IsFinite(number)
            && value.State != ControlRoomVisualState.Unavailable
            && value.Quality != ControlRoomInstrumentQuality.Unavailable;
        var (bottom, top, ticks) = RoundScale(scale?.Minimum ?? minimum, scale?.Maximum ?? maximum);
        return new DeskReading(
            available ? value!.ValueText : MissingText,
            available ? value!.NumericValue!.Value : 0d,
            available,
            !available ? SignalQuality.Unavailable : value!.Quality == ControlRoomInstrumentQuality.Suspect ? SignalQuality.Uncertain : SignalQuality.Good,
            bottom,
            top,
            ticks,
            Limit(scale, ControlRoomLimitDirection.High) ?? double.NaN,
            LowLevels(scale));
    }

    /// <summary>A plain published number, shown with one decimal.</summary>
    public static DeskReading From(double? value, string unit, double minimum, double maximum) => From(
        value is { } number
            ? new ControlRoomValueSnapshot(number.ToString("0.0", CultureInfo.InvariantCulture), unit, number, ControlRoomVisualState.Normal)
            : null,
        minimum,
        maximum);

    /// <summary>LL is the protection limit, L the alarm just above it; both come from the simulator.</summary>
    private static TankThresholds? LowLevels(ControlRoomInstrumentScaleSnapshot? scale)
    {
        if (Limit(scale, ControlRoomLimitDirection.Low) is not { } trip)
        {
            return null;
        }

        var alarm = scale!.OperatingBands.FirstOrDefault(band =>
            band.Kind is ControlRoomInstrumentBandKind.Warning or ControlRoomInstrumentBandKind.Alarm && band.Minimum <= trip && band.Maximum > trip);
        return TankThresholds.CreateOptional(lowLow: trip, low: alarm?.Maximum);
    }

    /// <summary>Widens a scale to whole steps of 1, 2 or 5 (times a power of ten), so that a dial carries round numbers.</summary>
    internal static (double Minimum, double Maximum, int MajorTicks) RoundScale(double minimum, double maximum)
    {
        const int mostIntervals = 12;
        const double tolerance = 1e-9d;
        var rough = (maximum - minimum) / mostIntervals;
        var power = Math.Pow(10d, Math.Floor(Math.Log10(rough)));
        foreach (var factor in new[] { 1d, 2d, 5d, 10d, 20d })
        {
            var step = factor * power;
            var first = Math.Floor((minimum / step) + tolerance);
            var last = Math.Ceiling((maximum / step) - tolerance);
            if (last - first <= mostIntervals)
            {
                return (first * step, last * step, (int)(last - first) + 1);
            }
        }

        throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "An instrument scale needs a finite, increasing range.");
    }

    private static double? Limit(ControlRoomInstrumentScaleSnapshot? scale, ControlRoomLimitDirection direction) =>
        scale?.ProtectionLimits.FirstOrDefault(limit => limit.Direction == direction)?.Threshold;
}
