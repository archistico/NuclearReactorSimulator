using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Values of the generator and grid screen.</summary>
public sealed record GridDesk(
    DeskReading Output,
    DeskReading Requested,
    DeskReading Target,
    DeskReading GeneratorFrequency,
    DeskReading GridFrequency,
    DeskReading PhaseDifference,
    bool IsFrequencyMatched,
    bool IsPhaseMatched,
    bool IsVoltageMatched,
    bool IsBreakerClosed,
    bool IsTripped,
    string BreakerText,
    string LoadText,
    double MaximumLoad,
    double LoadStep)
{
    /// <summary>Load the next relative command starts from: the running target, or the present request.</summary>
    public double LoadReference => Target.IsAvailable ? Target.Value : Requested.IsAvailable ? Math.Round(Requested.Value, 1) : 0d;

    public static GridDesk From(ControlRoomSnapshot snapshot, int selectedGeneratorIndex)
    {
        var electrical = snapshot.Electrical;
        var generator = electrical.Generators.ElementAtOrDefault(selectedGeneratorIndex);
        var command = generator?.LoadCommand;
        var closed = generator?.BreakerClosed == true;
        return new GridDesk(
            DeskReading.From(electrical.GrossElectricalOutput, 0d, 10d),
            DeskReading.From(generator?.RequestedElectricalPower, 0d, 10d),
            DeskReading.From(command?.TargetLoadMegawatts, "MWe", 0d, 10d),
            DeskReading.From(generator?.Frequency, 45d, 55d),
            DeskReading.From(electrical.Grid?.Frequency, 45d, 55d),
            DeskReading.From(generator?.PhaseDifference, -180d, 180d),
            generator is not null && generator.CloseCheckFrequencyDifferenceHz <= generator.MaximumSynchronizationFrequencyDifferenceHz,
            generator is not null && generator.CloseCheckPhaseDifferenceDegrees <= generator.MaximumSynchronizationPhaseDifferenceDegrees,
            generator is not null && generator.CloseCheckVoltageDifferenceKilovolts <= generator.MaximumSynchronizationVoltageDifferenceKilovolts,
            closed,
            electrical.GeneratorTripActive,
            generator is null ? "NON DISPONIBILE"
                : closed ? "CHIUSO: IN PARALLELO CON LA RETE"
                : electrical.GeneratorTripActive ? "CHIUSURA BLOCCATA: SCATTO ATTIVO"
                : generator.SynchronizationConditionsSatisfied ? "PRONTO PER LA CHIUSURA"
                : "CHIUSURA BLOCCATA: NON IN SINCRONISMO",
            command is null ? "COMANDO NON DISPONIBILE"
                : !closed ? "CARICO BLOCCATO: INTERRUTTORE APERTO"
                : command.RampMegawattsPerMinute is { } ramp ? FormattableString.Invariant($"RAMPA {ramp:0.0} MWe/min, MASSIMO {command.MaximumLoadMegawatts:0.0} MWe")
                : FormattableString.Invariant($"MASSIMO {command.MaximumLoadMegawatts:0.0} MWe"),
            command is { MaximumLoadMegawatts: > 0d } && double.IsFinite(command.MaximumLoadMegawatts) ? command.MaximumLoadMegawatts : 10d,
            command is { LoadIncrementMegawatts: > 0d } ? command.LoadIncrementMegawatts : 0.1d);
    }
}
