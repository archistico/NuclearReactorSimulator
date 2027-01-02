using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using IndustrialControls.Avalonia.Controls;

namespace NuclearReactorSimulator.App.ControlDesk;

public sealed record DeskTerminalLine(string Text, CrtCellAttributes Attributes = CrtCellAttributes.None);

/// <summary>
/// CRT terminal fed with a full page of text. Only the rows that change are written again. The keyboard, the wheel and a click
/// on a row are reported to the host; the terminal itself decides nothing.
/// </summary>
public sealed class DeskTerminal : Grid
{
    public const int Columns = CrtTerminalBuffer.Columns;
    public const int Rows = CrtTerminalBuffer.Rows;

    public static readonly StyledProperty<IReadOnlyList<DeskTerminalLine>> LinesProperty =
        AvaloniaProperty.Register<DeskTerminal, IReadOnlyList<DeskTerminalLine>>(nameof(Lines), []);

    public static readonly StyledProperty<string> TitleProperty = AvaloniaProperty.Register<DeskTerminal, string>(nameof(Title), string.Empty);

    private static readonly DeskTerminalLine EmptyLine = new(string.Empty);
    private readonly CrtTerminal _screen = new() { Optics = CrtOptics.Vignetted(), ShowCursor = false, ScrollbackEnabled = false, InputEnabled = true };
    private readonly DeskTerminalLine[] _shown = [.. Enumerable.Repeat(EmptyLine, Rows)];

    public DeskTerminal()
    {
        _screen.CellRequested += (_, row) => RowClicked?.Invoke(row);
        _screen.InputRequested += text =>
        {
            if (text == "\n")
            {
                Confirmed?.Invoke();
            }
        };
        Children.Add(_screen);
    }

    /// <summary>Arrow and page keys, or the wheel: rows to move, negative upwards.</summary>
    public event Action<int>? MoveRequested;

    public event Action<int>? RowClicked;

    public event Action? Confirmed;

    public IReadOnlyList<DeskTerminalLine> Lines
    {
        get => GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The terminal font has no accented letters: they become a letter and an apostrophe, as on the machines of the time.</summary>
    internal static string ToTerminalText(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            result.Append(character switch
            {
                >= ' ' and <= '~' or '─' => character.ToString(),
                'à' => "a'",
                'è' or 'é' => "e'",
                'ì' => "i'",
                'ò' => "o'",
                'ù' => "u'",
                'À' => "A'",
                'È' or 'É' => "E'",
                'Ì' => "I'",
                'Ò' => "O'",
                'Ù' => "U'",
                '°' => string.Empty,
                '¢' => "cent",
                '·' or '–' or '—' => "-",
                '→' => "->",
                '’' => "'",
                _ => "?",
            });
        }

        return result.ToString();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LinesProperty)
        {
            Show(Lines);
        }
        else if (change.Property == TitleProperty)
        {
            _screen.Title = Title;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        const int pageRows = 10;
        var move = e.Key switch
        {
            Key.Up => -1,
            Key.Down => 1,
            Key.PageUp => -pageRows,
            Key.PageDown => pageRows,
            _ => 0,
        };
        if (move != 0)
        {
            MoveRequested?.Invoke(move);
            e.Handled = true;
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        MoveRequested?.Invoke(e.Delta.Y > 0d ? -1 : 1);
        e.Handled = true;
    }

    private void Show(IReadOnlyList<DeskTerminalLine> lines)
    {
        for (var row = 0; row < Rows; row++)
        {
            var line = row < lines.Count ? lines[row] : EmptyLine;
            if (line == _shown[row])
            {
                continue;
            }

            _shown[row] = line;
            var text = ToTerminalText(line.Text);
            _screen.Buffer.MoveCursor(0, row);
            _screen.Buffer.Write(text.Length > Columns ? text[..Columns] : text.PadRight(Columns), line.Attributes);
        }
    }
}
