namespace R3SeamEquilibrium;

/// <summary>Least squares on every sampled step together: each round measures derivatives at four sizes and keeps the measured move with the smallest sum of squares.</summary>
internal sealed class Descent(Search search, Action<string> log)
{
    private static readonly double[] Sizes = [1e-9, 1e-8, 1e-7, 1e-6];
    private static readonly double[] Dampings = [0, 1e-9, 1e-8, 1e-7, 1e-6, 1e-5, 1e-4, 1e-3, 1e-2, 1e-1];
    private static readonly double[] Lengths = [1, 0.7, 0.4, 0.2, 0.05];

    public double[] Run(double[] start, int rounds, Func<bool> expired)
    {
        double[] best = start;
        double[] residuals = search.Residuals(best, true) ?? throw new InvalidDataException("The start is outside the official ranges");
        log($"start: maximum {Search.Maximum(residuals):G6} squares {Squares(residuals):G6}");
        for (int round = 1; round <= rounds && !expired(); round++)
        {
            double before = Squares(residuals);
            double chosenSize = 0;
            double[][][] columns = [.. Sizes.Select(size => search.Derivatives(best, size, residuals.Length))];
            for (int chord = 0; chord < 4; chord++)
            {
                double[] current = best, target = residuals;
                var trials = Sizes.SelectMany((size, i) => Dampings.Select(d => (size, i, d))).AsParallel().AsOrdered()
                    .SelectMany(t => { double[] move = Search.LeastSquares(columns[t.i], target, t.d); return Lengths.Select(l => (t.size, Values: current.Select((v, j) => v * (1 + (l * move[j]))).ToArray())); })
                    .Select(t => (t.size, t.Values, Residuals: search.Residuals(t.Values, true))).ToArray();
                var chosen = trials.MinBy(t => Squares(t.Residuals));
                if (Squares(chosen.Residuals) >= Squares(residuals) * 0.999)
                {
                    break;
                }

                (best, residuals, chosenSize) = (chosen.Values, chosen.Residuals!, chosen.size);
            }

            log($"round {round}: maximum {Search.Maximum(residuals):G6} squares {Squares(residuals):G6} size {chosenSize:G1}");
            if (Squares(residuals) >= before * 0.99)
            {
                break;
            }
        }

        return best;
    }

    private static double Squares(double[]? residuals) => residuals is null ? double.PositiveInfinity : residuals.Sum(r => r * r);
}
