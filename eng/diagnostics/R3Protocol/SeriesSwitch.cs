namespace R3Protocol;

/// <summary>
/// The turbine line passes the smallest of the stop, control, admission and expansion flows. A state (81 weighted residuals,
/// 15 capacities, 12 envelope values) is modelled as a smooth part, valid while the element that limits the center keeps
/// limiting, plus a measured slope times how far the smallest flow falls below that element. The slope belongs to the flow,
/// not to the element: any other element may take over. The residuals with a slope are those of <see cref="StageSwitch"/>;
/// the governor, and with it the control flow, react to the smallest flow of the previous checkpoint.
/// </summary>
internal sealed class SeriesSwitch
{
    public const int Rows = Flows + 27;
    private const int Flows = StageSwitch.Rows;
    private const int Limits = Flows + 15;
    private const int Control = 1;
    private const int Elements = 4;
    private readonly int[] reference;
    private readonly bool[] known;
    private readonly double[] slope;

    private SeriesSwitch(int[] reference, bool[] known, double[] slope)
    {
        this.reference = reference;
        this.known = known;
        this.slope = slope;
    }

    /// <summary>One measured sample: its relative amplitude and state along a basis direction.</summary>
    public sealed record Sample(string Label, double Amplitude, double[] State);

    public int[] Reference => reference;

    public bool[] Known => known;

    public double[] Slope => slope;

    public static double[] State(double[] weighted, double[] capacities, double[] envelope) => [.. weighted, .. capacities, .. envelope];

    public static double[] State(BoxedDirection column) => State(column.weighted, column.capacities, column.envelope);

    public static double[] Capacities(double[] state) => state[Flows..Limits];

    public static SeriesSwitch Unknown(double[] center) => new(WindowStepModel.Limiting(center), new bool[3], new double[Rows]);

    public static bool Connected(int row, int checkpoint) =>
        row < Flows ? StageSwitch.Connected(row, checkpoint)
        : row < Limits ? (row - Flows) % 5 == Control && checkpoint == ((row - Flows) / 5) - 1
        : (row - Limits) % 4 == 3 && checkpoint == ((row - Limits) / 4) - 1;

    /// <summary>At a checkpoint without a measured slope the limiting element must be that of the center.</summary>
    public bool Covers(double[] capacities)
    {
        int[] limiting = WindowStepModel.Limiting(capacities);
        return Enumerable.Range(0, 3).All(k => limiting[k] < Elements && (known[k] || limiting[k] == reference[k]));
    }

    public double[] Smooth(double[] state) => Add(state, Falls(Capacities(state), false, null), -1);

    public SeriesSwitch Fit(double[] center, IEnumerable<Sample> samples, Dictionary<string, BoxedDirection> columns)
    {
        double[] numerator = new double[Rows];
        double[] denominator = new double[Rows];
        (Sample Point, double[] Fall)[] used = samples.Where(s => columns.ContainsKey(s.Label)).Select(s => (s, Falls(Capacities(s.State), false, null, true))).ToArray();
        bool[] crossed = Enumerable.Range(0, 3).Select(k => used.Any(s => s.Fall[k] < 0)).ToArray();
        foreach ((Sample sample, double[] fall) in used)
        {
            double[] derivative = State(columns[sample.Label]);
            for (int i = 0; i < Rows; i++)
            {
                double regressor = Enumerable.Range(0, 3).Where(k => Connected(i, k)).Sum(k => fall[k]);
                numerator[i] += regressor * (sample.State[i] - center[i] - (sample.Amplitude * derivative[i]));
                denominator[i] += regressor * regressor;
            }
        }

        return new SeriesSwitch(reference, crossed, numerator.Select((v, i) => denominator[i] > 0 ? v / denominator[i] : 0).ToArray());
    }

    /// <summary>Limiting elements of a state; the reference where no slope is known.</summary>
    public int[] Pattern(double[] state)
    {
        int[] limiting = WindowStepModel.Limiting(Capacities(state));
        return Enumerable.Range(0, 3).Select(k => known[k] ? limiting[k] : reference[k]).ToArray();
    }

    /// <summary>Columns valid while the elements of the pattern limit.</summary>
    public BoxedDirection[] Columns(BoxedDirection[] smooth, int[] pattern) => smooth.Select(d =>
    {
        double[] own = Add(State(d), Falls(d.capacities, true, pattern), 1);
        return new BoxedDirection(d.label, d.lower, d.upper, d.coordinates, d.operating, own[..Flows], own[Flows..Limits], own[Limits..]);
    }).ToArray();

    /// <summary>Measured state as the pattern sees it: the point where its columns start.</summary>
    public double[] Seen(double[] measured, int[] pattern)
    {
        double[] smooth = Smooth(measured);
        return Add(smooth, Falls(Capacities(smooth), true, pattern), 1);
    }

    /// <summary>State after a smooth change, with the elements that the predicted flows give.</summary>
    public double[] Reach(double[] measured, double[] change)
    {
        double[] smooth = Smooth(measured).Zip(change, (a, b) => a + b).ToArray();
        return Add(smooth, Falls(Capacities(smooth), true, null), 1);
    }

    /// <summary>
    /// Fall of the smallest flow, or of the pattern element, below the reference. From smooth flows, the control flow first
    /// receives the effect of the previous checkpoint; measured flows already contain it.
    /// </summary>
    private double[] Falls(double[] capacities, bool smooth, int[]? pattern, bool every = false)
    {
        double[] fall = new double[3];
        for (int k = 0; k < 3; k++)
        {
            double[] flow = capacities[(5 * k)..((5 * k) + Elements)];
            flow[Control] += smooth && k > 0 ? slope[Flows + (5 * k) + Control] * fall[k - 1] : 0;
            fall[k] = !known[k] && !every ? 0 : (pattern is null ? flow.Min() : flow[pattern[k]]) - flow[reference[k]];
        }

        return fall;
    }

    private double[] Add(double[] state, double[] fall, double factor) =>
        state.Select((v, i) => slope[i] == 0 ? v : v + (factor * slope[i] * Enumerable.Range(0, 3).Where(k => Connected(i, k)).Sum(k => fall[k]))).ToArray();
}
