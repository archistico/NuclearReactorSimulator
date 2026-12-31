namespace R3Protocol;

/// <summary>
/// Curvature of the condensate and feedwater pump flows. The runtime law is flow = sqrt((inlet - outlet pressure
/// + boost * speed^2) / resistance). The bend is that law minus its tangent at the center. The effect of one kg/s on every
/// residual is the measured derivative of the pump speed divided by the flow derivative of the same speed: nothing is fitted.
/// </summary>
internal sealed class PumpCurve
{
    public const int Pumps = 2;
    private const double Resistance = 1000;
    private static readonly double[] BoostPa = [1e6, 7e6];
    private static readonly double[] Speed = [0.42966515369975916, 0.96930826801569154];
    private static readonly int[] Operating = [1, 2];
    private readonly int[] from;
    private readonly int[] to;
    private readonly double[] pressures;
    private readonly double[] operating;
    private readonly double[] head;
    private readonly double[] flow;
    private readonly double[][] response;

    public PumpCurve(string[] nodes, double[] pressures, double[] operating, BoxedDirection[] columns)
    {
        from = [Array.IndexOf(nodes, "hotwell"), Array.IndexOf(nodes, "feedwater-inventory")];
        to = [Array.IndexOf(nodes, "feedwater-inventory"), Array.IndexOf(nodes, "drum")];
        this.pressures = pressures;
        this.operating = operating;
        head = Enumerable.Range(0, Pumps).Select(k => Head(k, pressures, operating)).ToArray();
        if (head.Any(h => h <= 0))
        {
            throw new InvalidDataException("A pump of the center delivers no flow");
        }

        flow = head.Select(h => Math.Sqrt(h / Resistance)).ToArray();

        // A pump whose speed has no derivative keeps the linear model.
        response = Enumerable.Range(0, Pumps).Select(k =>
        {
            BoxedDirection? own = columns.SingleOrDefault(c => c.operating[Operating[k]] != 0
                && c.coordinates.All(v => v == 0) && c.operating.Where((_, i) => i != Operating[k]).All(v => v == 0));
            double unit = own is null ? 1 : HeadSlope(k) * own.operating[Operating[k]] * FlowSlope(k, head[k]);
            return Enumerable.Range(0, FlowSwitch.Rows).Select(i => own is null || i >= 75 ? 0 : own.weighted[i] / unit).ToArray();
        }).ToArray();
    }

    public double[][] Response => response;

    /// <summary>Flow of each pump minus its tangent at the center; null when a pump would stop.</summary>
    public double[]? Bend(double[] at, double[] fractions)
    {
        double[] result = new double[Pumps];
        for (int k = 0; k < Pumps; k++)
        {
            double present = Head(k, at, fractions);
            if (present <= 0)
            {
                return null;
            }

            result[k] = Math.Sqrt(present / Resistance) - flow[k] - (FlowSlope(k, head[k]) * Tangent(k, at, fractions));
        }

        return result;
    }

    /// <summary>Weighted change caused by the bend between two states.</summary>
    public double[] Change(double[] bend, double[] origin) =>
        Enumerable.Range(0, FlowSwitch.Rows).Select(i => Enumerable.Range(0, Pumps).Sum(k => response[k][i] * (bend[k] - origin[k]))).ToArray();

    /// <summary>Derivative of the bend along a direction, taken at a given state.</summary>
    public double[] Slope(double[] at, double[] fractions, double[] pressureColumn, double[] operatingColumn) => Enumerable.Range(0, Pumps).Select(k =>
    {
        double drop = pressureColumn[from[k]] - pressureColumn[to[k]];
        double speed = operatingColumn[Operating[k]];
        double here = drop + (2 * BoostPa[k] * Speed[k] * Speed[k] * (1 + fractions[Operating[k]]) * speed);
        return (FlowSlope(k, Head(k, at, fractions)) * here) - (FlowSlope(k, head[k]) * (drop + (HeadSlope(k) * speed)));
    }).ToArray();

    private static double FlowSlope(int pump, double present) => 0.5 / Math.Sqrt(present * Resistance);

    private double HeadSlope(int pump) => 2 * BoostPa[pump] * Speed[pump] * Speed[pump] * (1 + operating[Operating[pump]]);

    private double Head(int pump, double[] at, double[] fractions) =>
        at[from[pump]] - at[to[pump]] + (BoostPa[pump] * Math.Pow(Speed[pump] * (1 + fractions[Operating[pump]]), 2));

    private double Tangent(int pump, double[] at, double[] fractions) =>
        at[from[pump]] - pressures[from[pump]] - (at[to[pump]] - pressures[to[pump]]) + (HeadSlope(pump) * (fractions[Operating[pump]] - operating[Operating[pump]]));
}
