namespace R3Protocol;

/// <summary>
/// Exact closure of raw node pressures on given targets. Liquid nodes move their relative mass only. Steam nodes move mass
/// and energy together, which keeps their specific energy and therefore the enthalpy they deliver.
/// </summary>
internal sealed class PressureTargets(BranchMap map, PressureTarget[] nodes)
{
    public const double TolerancePa = 0.01;
    private const double Probe = 1e-7;
    private const int MaximumSteps = 60;

    /// <summary>Null when a target lies in the gap between two formulas or needs too large a correction.</summary>
    public double[]? Close(double[] coordinates, double[] targets)
    {
        double[] result = (double[])coordinates.Clone();
        foreach (PressureTarget node in nodes)
        {
            int index = Array.FindIndex(map.Resolve(coordinates), n => n.id == node.id);
            if (Correction(result, index, node, targets[index]) is not { } value)
            {
                return null;
            }

            Move(result, index, node.steam, value);
        }

        return result;
    }

    private static void Move(double[] coordinates, int index, bool steam, double value)
    {
        // Relative coordinates: the same factor on mass and energy keeps the specific energy.
        double factor = 1 + value;
        coordinates[2 * index] = ((1 + coordinates[2 * index]) * factor) - 1;
        if (steam)
        {
            coordinates[(2 * index) + 1] = ((1 + coordinates[(2 * index) + 1]) * factor) - 1;
        }
    }

    private double? Correction(double[] coordinates, int index, PressureTarget node, double target)
    {
        double? Deviation(double value)
        {
            double[] trial = (double[])coordinates.Clone();
            Move(trial, index, node.steam, value);
            return map.Resolve(trial)[index].pressure_pa - target;
        }

        if (Deviation(0) is not { } initial || Deviation(Probe) is not { } probed || probed == initial)
        {
            return null;
        }

        double slope = (probed - initial) / Probe;
        double below = double.NaN;
        double above = double.NaN;
        double current = 0;
        for (int step = 0; step < MaximumSteps && Math.Abs(current) <= node.maximum_correction; step++)
        {
            if (Deviation(current) is not { } deviation)
            {
                return null;
            }

            if (Math.Abs(deviation) <= TolerancePa)
            {
                return current;
            }

            if (deviation < 0)
            {
                below = current;
            }
            else
            {
                above = current;
            }

            double next = current - (deviation / slope);
            bool bracketed = !double.IsNaN(below) && !double.IsNaN(above);
            current = bracketed && (next <= Math.Min(below, above) || next >= Math.Max(below, above) || step > 10) ? 0.5 * (below + above) : next;
        }

        return null;
    }
}

internal sealed record PressureTarget(string id, bool steam, double maximum_correction);
