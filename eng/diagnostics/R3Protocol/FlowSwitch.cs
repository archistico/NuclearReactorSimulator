namespace R3Protocol;

/// <summary>
/// The stage passes the smaller of the stop-valve and expansion flows. At each checkpoint the residuals are modelled as a
/// smooth part, valid while the expansion limits, plus a slope times min(0, stop - expansion). The slope is measured from
/// basis samples on both sides, so samples that switch can still give the smooth derivatives.
/// </summary>
internal sealed class FlowSwitch
{
    public const int Stop = 0;
    public const int Rows = 81;
    private readonly double[] center;
    private readonly bool[] stopLimited;
    private readonly bool[] known;
    private readonly double[] slope;

    private FlowSwitch(double[] center, bool[] known, double[] slope)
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

    public static FlowSwitch Unknown(double[] center) => new(center, new bool[3], new double[Rows]);

    public static double Gap(double[] capacities, int checkpoint) => capacities[(5 * checkpoint) + Stop] - capacities[(5 * checkpoint) + RecordAudit.Expansion];

    public static int Checkpoint(int row) => row < 75 ? row / 25 : (row - 75) / 2;

    /// <summary>Only the stop valve or the expansion may limit; at a checkpoint without a slope the side must be that of the center.</summary>
    public bool Covers(double[] capacities)
    {
        int[] limiting = WindowStepModel.Limiting(capacities);
        return Enumerable.Range(0, 3).All(k => limiting[k] is Stop or RecordAudit.Expansion && (known[k] || (limiting[k] == Stop) == stopLimited[k]));
    }

    public double[] Smooth(double[] weighted, double[] capacities) =>
        weighted.Select((v, i) => v - (slope[i] * Math.Min(0, Gap(capacities, Checkpoint(i))))).ToArray();

    /// <summary>Slopes refitted from the samples and the smooth derivatives of the present switch.</summary>
    public FlowSwitch Fit(double[] centerWeighted, IEnumerable<Sample> samples, Dictionary<string, BoxedDirection> columns)
    {
        double[] numerator = new double[Rows];
        double[] denominator = new double[3];
        bool[] crossed = new bool[3];
        foreach (Sample sample in samples.Where(s => columns.ContainsKey(s.Label)))
        {
            double[] regressor = Enumerable.Range(0, 3).Select(k =>
            {
                double gap = Gap(sample.Capacities, k);
                double start = Gap(center, k);
                crossed[k] |= gap < 0 != start < 0;

                // Without a slope the derivatives of a stop-limited center still contain the switch term.
                double contained = !known[k] && stopLimited[k] ? gap - start : 0;
                return Math.Min(0, gap) - Math.Min(0, start) - contained;
            }).ToArray();
            double[] derivative = columns[sample.Label].weighted;
            for (int i = 0; i < Rows; i++)
            {
                numerator[i] += regressor[Checkpoint(i)] * (sample.Weighted[i] - centerWeighted[i] - (sample.Amplitude * derivative[i]));
            }

            for (int k = 0; k < 3; k++)
            {
                denominator[k] += regressor[k] * regressor[k];
            }
        }

        bool[] found = Enumerable.Range(0, 3).Select(k => crossed[k] && denominator[k] > 0).ToArray();
        return new FlowSwitch(center, found, numerator.Select((v, i) => found[Checkpoint(i)] ? v / denominator[Checkpoint(i)] : 0).ToArray());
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
        d.weighted.Select((v, i) => v + (pattern[Checkpoint(i)] == Stop ? slope[i] * Gap(d.capacities, Checkpoint(i)) : 0)).ToArray(), d.capacities, d.envelope)).ToArray();

    /// <summary>Constant that joins a pattern to the measured record it starts from.</summary>
    public double[] Offset(double[] origin, int[] pattern) => slope.Select((v, i) =>
    {
        double gap = Gap(origin, Checkpoint(i));
        return v * ((pattern[Checkpoint(i)] == Stop ? gap : 0) - Math.Min(0, gap));
    }).ToArray();

    /// <summary>Predicted weighted change for a fraction of a step, with the limiting element that the predicted flows give.</summary>
    public double[] Change(SearchStep step, double[] origin, int[] pattern, double fraction)
    {
        double[] offset = Offset(origin, pattern);
        return step.weighted_change.Select((v, i) =>
        {
            int k = Checkpoint(i);
            double moved = Gap(step.capacity_change, k);
            double smooth = v - offset[i] - (pattern[k] == Stop ? slope[i] * moved : 0);
            double start = Gap(origin, k);
            return (fraction * smooth) + (slope[i] * (Math.Min(0, start + (fraction * moved)) - Math.Min(0, start)));
        }).ToArray();
    }
}
