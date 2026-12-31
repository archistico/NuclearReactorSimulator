namespace R3Protocol;

/// <summary>
/// The stage passes the smaller of the stop-valve and expansion flows. The residuals are modelled as a smooth part plus a
/// measured slope times min(0, stop - expansion). Only balances that depend on the stage flow have a slope: turbine inlet,
/// exhaust, hotwell and rotor torque at the same checkpoint; stop-out and control-out through the governor, which reacts to
/// the rotor torque of the previous checkpoint. Every other row keeps its plain derivative.
/// </summary>
internal sealed class StageSwitch
{
    public const int Stop = 0;
    public const int Rows = 81;
    private readonly double[] center;
    private readonly bool[] stopLimited;
    private readonly bool[] known;
    private readonly double[] slope;

    private StageSwitch(double[] center, bool[] known, double[] slope)
    {
        this.center = center;
        this.known = known;
        this.slope = slope;
        stopLimited = Enumerable.Range(0, 3).Select(k => Gap(center, k) < 0).ToArray();
    }

    /// <summary>One measured sample: its relative amplitude, flows and weighted residuals along a basis direction.</summary>
    public sealed record Sample(string Label, double Amplitude, double[] Capacities, double[] Weighted);

    public bool[] Known => known;

    public double[] Slope => slope;

    public static StageSwitch Unknown(double[] center) => new(center, new bool[3], new double[Rows]);

    public static double Gap(double[] capacities, int checkpoint) => capacities[(5 * checkpoint) + Stop] - capacities[(5 * checkpoint) + RecordAudit.Expansion];

    /// <summary>Whether a row contains the stage flow of a checkpoint. The solid bodies never do.</summary>
    public static bool Connected(int row, int checkpoint) => row < 75 && (row % 25) switch
    {
        4 or 5 or 10 or 11 or 22 or 23 or 24 => checkpoint == row / 25,
        0 or 1 or 18 or 19 => checkpoint == (row / 25) - 1,
        _ => false,
    };

    /// <summary>Only the stop valve or the expansion may limit; at a checkpoint without a slope the side must be that of the center.</summary>
    public bool Covers(double[] capacities)
    {
        int[] limiting = WindowStepModel.Limiting(capacities);
        return Enumerable.Range(0, 3).All(k => limiting[k] is Stop or RecordAudit.Expansion && (known[k] || (limiting[k] == Stop) == stopLimited[k]));
    }

    public double[] Smooth(double[] weighted, double[] capacities) =>
        weighted.Select((v, i) => v - Term(i, k => Math.Min(0, Gap(capacities, k)))).ToArray();

    /// <summary>Slopes refitted from the samples and the smooth derivatives of the present switch.</summary>
    public StageSwitch Fit(double[] centerWeighted, IEnumerable<Sample> samples, Dictionary<string, BoxedDirection> columns)
    {
        double[] numerator = new double[Rows];
        double[] denominator = new double[Rows];
        Sample[] used = samples.Where(s => columns.ContainsKey(s.Label)).ToArray();
        bool[] crossed = Enumerable.Range(0, 3).Select(k => used.Any(s => Gap(s.Capacities, k) < 0 != stopLimited[k])).ToArray();
        foreach (Sample sample in used)
        {
            double[] change = Enumerable.Range(0, 3).Select(k =>
            {
                double gap = Gap(sample.Capacities, k);
                double start = Gap(center, k);

                // Without a slope the derivatives of a stop-limited center still contain the switch term.
                double contained = !known[k] && stopLimited[k] ? gap - start : 0;
                return crossed[k] ? Math.Min(0, gap) - Math.Min(0, start) - contained : 0;
            }).ToArray();
            double[] derivative = columns[sample.Label].weighted;
            for (int i = 0; i < Rows; i++)
            {
                double regressor = Enumerable.Range(0, 3).Where(k => Connected(i, k)).Sum(k => change[k]);
                numerator[i] += regressor * (sample.Weighted[i] - centerWeighted[i] - (sample.Amplitude * derivative[i]));
                denominator[i] += regressor * regressor;
            }
        }

        return new StageSwitch(center, crossed, numerator.Select((v, i) => denominator[i] > 0 ? v / denominator[i] : 0).ToArray());
    }

    /// <summary>Limiting elements that a step may ask for; the first one is that of the center.</summary>
    public int[][] Patterns()
    {
        int[] own = stopLimited.Select(s => s ? Stop : RecordAudit.Expansion).ToArray();
        IEnumerable<int[]> all = from a in Choices(0) from b in Choices(1) from c in Choices(2) select new[] { a, b, c };
        return [own, .. all.Where(p => !p.SequenceEqual(own))];

        int[] Choices(int k) => known[k] ? [Stop, RecordAudit.Expansion] : [own[k]];
    }

    public BoxedDirection[] Columns(BoxedDirection[] smooth, int[] pattern) => smooth.Select(d => new BoxedDirection(
        d.label, d.lower, d.upper, d.coordinates, d.operating,
        d.weighted.Select((v, i) => v + Term(i, k => pattern[k] == Stop ? Gap(d.capacities, k) : 0)).ToArray(), d.capacities, d.envelope)).ToArray();

    /// <summary>Constant that joins a pattern to the measured record it starts from.</summary>
    public double[] Offset(double[] origin, int[] pattern) => Enumerable.Range(0, Rows).Select(i => Term(i, k =>
    {
        double gap = Gap(origin, k);
        return (pattern[k] == Stop ? gap : 0) - Math.Min(0, gap);
    })).ToArray();

    /// <summary>Predicted weighted change for a fraction of a step, with the limiting element that the predicted flows give.</summary>
    public double[] Change(SearchStep step, double[] origin, int[] pattern, double fraction)
    {
        double[] offset = Offset(origin, pattern);
        return step.weighted_change.Select((v, i) =>
        {
            double smooth = v - offset[i] - Term(i, k => pattern[k] == Stop ? Gap(step.capacity_change, k) : 0);
            return (fraction * smooth) + Term(i, k => Math.Min(0, Gap(origin, k) + (fraction * Gap(step.capacity_change, k))) - Math.Min(0, Gap(origin, k)));
        }).ToArray();
    }

    /// <summary>Slope of a row times the sum of a flow term over the checkpoints that the row depends on.</summary>
    private double Term(int row, Func<int, double> flow) => slope[row] == 0 ? 0 : slope[row] * Enumerable.Range(0, 3).Where(k => known[k] && Connected(row, k)).Sum(flow);
}
