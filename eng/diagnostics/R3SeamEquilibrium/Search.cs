using NuclearReactorSimulator.Application.Scenarios.PreStartup;

namespace R3SeamEquilibrium;

/// <summary>
/// Damped least squares on the scaled residuals of the first checkpoints. Derivatives are measured on the plant by central
/// differences; every accepted point is a measured one with a smaller maximum residual.
/// </summary>
internal sealed class Search(Plant plant, int[] steps, Action<string> log)
{
    private static readonly double[] Dampings = [0, 1e-9, 1e-8, 1e-7, 1e-6, 1e-5, 1e-4, 1e-3, 1e-2];
    private static readonly double[] Lengths = [1, 0.7, 0.4, 0.2];

    /// <summary>
    /// Every residual of the sampled checkpoints with the net heating of the solids in watts, or nothing when the plant is
    /// unhealthy, outside the official ranges or already above a maximum that would not be accepted.
    /// </summary>
    public double[]? Residuals(double[] values, bool requireRanges, double limit = double.PositiveInfinity)
    {
        List<double> all = [];
        try
        {
            int step = -1;
            foreach (Checkpoint checkpoint in plant.Run(Point.From(values), steps[^1]))
            {
                if (!checkpoint.Observation.Healthy || (requireRanges && !checkpoint.Observation.InEnvelope))
                {
                    return null;
                }

                if (step < 1 || steps.Contains(step))
                {
                    double[] row = [.. checkpoint.Observation.ScaledResiduals, .. checkpoint.SolidsWatts];
                    if (Maximum(row) >= limit)
                    {
                        return null;
                    }

                    all.AddRange(row);
                }

                step++;
            }

            return [.. all];
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or ArithmeticException or System.Reflection.TargetInvocationException)
        {
            return null;
        }
    }

    public static double Maximum(double[]? residuals) => residuals is null ? double.PositiveInfinity : residuals.Max(Math.Abs);

    public double[] Run(double[] start, double relativeStep, int iterations)
    {
        double[] best = start;
        double[] residuals = Residuals(best, true) ?? throw new InvalidDataException("The start is outside the official ranges");
        for (int iteration = 1; iteration <= iterations && Maximum(residuals) > 0.2; iteration++)
        {
            double[][] columns = Derivatives(best, relativeStep, residuals.Length);
            bool improved = false;
            // The same derivatives serve several steps while they still help.
            for (int chord = 0; chord < 6; chord++)
            {
                double[] current = best, target = residuals;
                var trials = Dampings.SelectMany(d => { double[] move = LeastSquares(columns, target, d); return Lengths.Select(l => current.Select((v, j) => v * (1 + (l * move[j]))).ToArray()); })
                    .AsParallel().AsOrdered().Select(v => (Values: v, Residuals: Residuals(v, true))).ToArray();
                var chosen = trials.MinBy(t => Maximum(t.Residuals));
                if (Maximum(chosen.Residuals) >= Maximum(residuals) * 0.999)
                {
                    break;
                }

                (best, residuals, improved) = (chosen.Values, chosen.Residuals!, true);
            }

            int row = Enumerable.Range(0, residuals.Length).MaxBy(i => Math.Abs(residuals[i]));
            log($"step {relativeStep:G1} iteration {iteration}: maximum {Maximum(residuals):G6} row {row % 27} checkpoint {row / 27}");
            if (!improved)
            {
                break;
            }
        }

        return best;
    }

    /// <summary>
    /// The closure answers in small pressure steps, so near the root the smooth model no longer helps: small seeded moves of a few
    /// coordinates look for a neighbouring combination of steps with a smaller maximum.
    /// </summary>
    public double[] Polish(double[] start, int rounds, int trials, int seed, double target)
    {
        Random random = new(seed);
        double[] best = start;
        double[] residuals = Residuals(best, true) ?? throw new InvalidDataException("The start is outside the official ranges");
        double[][] columns = Derivatives(best, 1e-7, residuals.Length);
        double limit = Maximum(residuals);
        for (int round = 1; round <= rounds && Maximum(residuals) > target; round++)
        {
            double[][] moves = [.. Dampings.AsParallel().AsOrdered().Select(d => LeastSquares(columns, residuals, d))];
            double[][] points = [.. Enumerable.Range(0, trials).Select(_ =>
            {
                double[] move = moves[random.Next(moves.Length)];
                double length = 1.2 * random.NextDouble(), size = Math.Pow(10, -13 + (4 * random.NextDouble()));
                double[] v = [.. best.Select((x, k) => x * (1 + (length * move[k])))];
                for (int n = random.Next(8); n > 0; n--) { v[random.Next(v.Length)] *= 1 + (size * ((2 * random.NextDouble()) - 1)); }
                return v;
            })];
            var chosen = points.AsParallel().AsOrdered().Select(v => (Values: v, Residuals: Residuals(v, true, limit))).MinBy(t => Maximum(t.Residuals));
            if (Maximum(chosen.Residuals) < limit) { (best, residuals, limit) = (chosen.Values, chosen.Residuals!, Maximum(chosen.Residuals)); }
        }

        log($"polish on {steps[^1]} steps: maximum {Maximum(residuals):G6}");
        return best;
    }

    internal double[][] Derivatives(double[] at, double relativeStep, int rows) =>
    [
        .. Enumerable.Range(0, at.Length).AsParallel().AsOrdered().Select(j =>
        {
            double[]? Side(double sign) { double[] v = [.. at]; v[j] *= 1 + (sign * relativeStep); return Residuals(v, false); }
            double[]? up = Side(1), down = Side(-1);
            return up is null || down is null ? new double[rows] : up.Zip(down, (a, b) => (a - b) / (2 * relativeStep)).ToArray();
        }),
    ];

    /// <summary>Householder least squares on unit columns, with the damping rows appended.</summary>
    internal static double[] LeastSquares(double[][] columns, double[] residuals, double damping)
    {
        int n = columns.Length, rows = residuals.Length, m = rows + n;
        double[] scale = [.. columns.Select(c => Math.Max(Math.Sqrt(c.Sum(x => x * x)), 1e-300))];
        double[,] a = new double[m, n];
        double[] b = new double[m];
        for (int i = 0; i < rows; i++)
        {
            b[i] = -residuals[i];
            for (int j = 0; j < n; j++) { a[i, j] = columns[j][i] / scale[j]; }
        }

        for (int j = 0; j < n; j++) { a[rows + j, j] = Math.Max(damping, 1e-13); }
        for (int k = 0; k < n; k++)
        {
            double norm = 0;
            for (int i = k; i < m; i++) { norm += a[i, k] * a[i, k]; }
            norm = a[k, k] > 0 ? -Math.Sqrt(norm) : Math.Sqrt(norm);
            double[] v = new double[m];
            for (int i = k; i < m; i++) { v[i] = a[i, k]; }
            v[k] -= norm;
            double length = 0;
            for (int i = k; i < m; i++) { length += v[i] * v[i]; }
            if (length == 0) { continue; }
            for (int j = k; j < n; j++)
            {
                double dot = 0;
                for (int i = k; i < m; i++) { dot += v[i] * a[i, j]; }
                dot *= 2 / length;
                for (int i = k; i < m; i++) { a[i, j] -= dot * v[i]; }
            }

            double right = 0;
            for (int i = k; i < m; i++) { right += v[i] * b[i]; }
            right *= 2 / length;
            for (int i = k; i < m; i++) { b[i] -= right * v[i]; }
        }

        double[] x = new double[n];
        for (int k = n - 1; k >= 0; k--)
        {
            double sum = b[k];
            for (int j = k + 1; j < n; j++) { sum -= a[k, j] * x[j]; }
            x[k] = sum / a[k, k];
        }

        return [.. x.Select((value, j) => value / scale[j])];
    }
}
