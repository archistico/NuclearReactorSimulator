namespace R3Protocol;

/// <summary>Binary64 helpers that reproduce the arithmetic of the frozen Python analyses.</summary>
internal static class Numerics
{
    /// <summary>Correctly rounded sum (Shewchuk partials), equivalent to Python's math.fsum for finite input.</summary>
    public static double ExactSum(IEnumerable<double> values)
    {
        List<double> partials = [];
        foreach (double value in values)
        {
            Evidence.Require(double.IsFinite(value), "Nonfinite summand");
            double x = value;
            int kept = 0;
            for (int j = 0; j < partials.Count; j++)
            {
                double y = partials[j];
                if (Math.Abs(x) < Math.Abs(y))
                {
                    (x, y) = (y, x);
                }

                double high = x + y;
                double low = y - (high - x);
                if (low != 0)
                {
                    partials[kept++] = low;
                }

                x = high;
            }

            partials.RemoveRange(kept, partials.Count - kept);
            partials.Add(x);
        }

        int n = partials.Count;
        if (n == 0)
        {
            return 0;
        }

        double sum = partials[--n];
        double remainder = 0;
        while (n > 0)
        {
            double x = sum;
            double y = partials[--n];
            sum = x + y;
            remainder = y - (sum - x);
            if (remainder != 0)
            {
                break;
            }
        }

        // Round half to even across the remaining partials.
        if (n > 0 && ((remainder < 0 && partials[n - 1] < 0) || (remainder > 0 && partials[n - 1] > 0)))
        {
            double y = remainder * 2;
            double x = sum + y;
            if (y == x - sum)
            {
                sum = x;
            }
        }

        return sum;
    }

    public static double Norm(IEnumerable<double> vector) => Math.Sqrt(ExactSum(vector.Select(x => x * x)));

    public static double Deviation(double[] actual, double[] reference, double floor = 1e-30) =>
        Norm(Subtract(actual, reference)) / Math.Max(Norm(reference), floor);

    public static double[] Subtract(double[] left, double[] right)
    {
        Evidence.Require(left.Length == right.Length, "Vector length mismatch");
        return left.Zip(right, (a, b) => a - b).ToArray();
    }

    public static double MaximumAbsolute(IEnumerable<double> values) => values.Max(Math.Abs);

    public static double Close(double actual, double expected, double tolerance, string label)
    {
        Evidence.Require(
            double.IsFinite(actual) && double.IsFinite(expected) && Math.Abs(actual - expected) <= tolerance,
            label);
        return actual - expected;
    }
}
