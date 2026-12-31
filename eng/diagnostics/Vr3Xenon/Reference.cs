namespace Vr3Xenon;

/// <summary>Rates of one configuration: sources and burnup at full power, decay constants, all per second.</summary>
internal sealed record Rates(double IodineSource, double XenonSource, double IodineDecay, double XenonDecay, double Burnup)
{
    /// <summary>The published case frozen in VR0 (Lamarsh and Baratta), with one fission per second.</summary>
    public static Rates Published { get; } = new(0.0639, 0.00237, 2.87e-5, 2.09e-5, 1.325e-4);

    /// <summary>The educational values of AdvancedXenonModelConfiguration.</summary>
    public static Rates Training { get; } = new(0.02, 0.005, 0.02, 0.01, 0.02);

    public (double Iodine, double Xenon) Equilibrium => (IodineSource / IodineDecay, (IodineSource + XenonSource) / (XenonDecay + Burnup));
}

/// <summary>Two independent solutions with constant power and flux after time zero.</summary>
internal static class Reference
{
    /// <summary>Closed form with 28 digits. The coupling term is written so that equal removal rates need no special case and the faster exponential cannot vanish.</summary>
    public static (double Iodine, double Xenon) Closed(Rates r, (double Iodine, double Xenon) start, double level, double seconds)
    {
        decimal t = (decimal)seconds, li = (decimal)r.IodineDecay, removal = (decimal)r.XenonDecay + ((decimal)r.Burnup * (decimal)level);
        decimal source = (decimal)r.IodineSource * (decimal)level, direct = (decimal)r.XenonSource * (decimal)level;
        decimal iodine0 = (decimal)start.Iodine, xenon0 = (decimal)start.Xenon, steady = source / li, slow = Exp(-li * t), fast = Exp(-removal * t);
        decimal iodine = steady + ((iodine0 - steady) * slow);
        decimal xenon = (xenon0 * fast) + ((source + direct) * (1 - fast) / removal) + (li * (iodine0 - steady) * t * Math.Max(slow, fast) * Growth(-Math.Abs(removal - li) * t));
        return ((double)iodine, (double)xenon);
    }

    /// <summary>Fourth-order Runge-Kutta on the differential equations; it shares nothing with the closed form.</summary>
    public static (double Iodine, double Xenon) Integrated(Rates r, (double Iodine, double Xenon) start, double level, double seconds)
    {
        int steps = (int)Math.Ceiling(seconds * Math.Max(r.IodineDecay, r.XenonDecay + r.Burnup) / 7.67e-4);
        double h = steps == 0 ? 0 : seconds / steps, i = start.Iodine, x = start.Xenon, removal = r.XenonDecay + (r.Burnup * level);
        (double, double) Rate(double iodine, double xenon) => ((r.IodineSource * level) - (r.IodineDecay * iodine), (r.XenonSource * level) + (r.IodineDecay * iodine) - (removal * xenon));
        for (int n = 0; n < steps; n++)
        {
            (double a1, double b1) = Rate(i, x);
            (double a2, double b2) = Rate(i + (h / 2 * a1), x + (h / 2 * b1));
            (double a3, double b3) = Rate(i + (h / 2 * a2), x + (h / 2 * b2));
            (double a4, double b4) = Rate(i + (h * a3), x + (h * b3));
            i += h / 6 * (a1 + (2 * a2) + (2 * a3) + a4);
            x += h / 6 * (b1 + (2 * b2) + (2 * b3) + b4);
        }

        return (i, x);
    }

    /// <summary>Time after shutdown at which xenon stops growing, by bisection on its derivative.</summary>
    public static double Peak(Rates r)
    {
        double low = 0, high = 200_000;
        for (int n = 0; n < 100; n++)
        {
            double middle = 0.5 * (low + high);
            (double iodine, double xenon) = Closed(r, r.Equilibrium, 0, middle);
            (low, high) = (r.IodineDecay * iodine) - (r.XenonDecay * xenon) > 0 ? (middle, high) : (low, middle);
        }

        return high;
    }

    public static decimal Exp(decimal x)
    {
        int halvings = 0;
        while (Math.Abs(x) > 0.25m)
        {
            x /= 2;
            halvings++;
        }

        decimal sum = 1 + (x * Growth(x));
        for (; halvings > 0; halvings--)
        {
            sum *= sum;
        }

        return sum;
    }

    /// <summary>(e^z - 1) / z, equal to one at zero.</summary>
    private static decimal Growth(decimal z)
    {
        if (Math.Abs(z) > 0.25m)
        {
            return (Exp(z) - 1) / z;
        }

        decimal sum = 1, term = 1;
        for (int n = 2; n < 30; n++)
        {
            term *= z / n;
            sum += term;
        }

        return sum;
    }
}
