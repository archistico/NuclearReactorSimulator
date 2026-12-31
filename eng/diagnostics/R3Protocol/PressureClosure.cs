using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>
/// Exact closure of the raw pressure of the stiff liquid nodes. A step predicts a linear pressure change; the resolver may
/// switch between two liquid formulas that differ by hundreds of pascals. The relative mass of the node, moved by less than
/// a millionth, makes the resolved pressure equal to the predicted one.
/// </summary>
internal sealed class PressureClosure
{
    public const double TolerancePa = 0.01;
    public const double MaximumMassCorrection = 5e-6;
    private const double SlopeAgreement = 0.1;
    private const int MaximumSteps = 60;
    private readonly BranchMap map;
    private readonly (int Node, double Mass, double Energy)[] slopes;

    /// <summary>Slopes from the sample amplitudes of the measured basis, on the resolver path of the center.</summary>
    public PressureClosure(BranchMap map, string[] nodes, double[] center, double[] units, double[] factors)
    {
        this.map = map;
        BranchNode[] origin = map.Resolve(center);
        slopes = nodes.Select(id =>
        {
            int index = Array.FindIndex(origin, n => n.id == id);
            return (index, Slope(origin, index, center, 2 * index, units[2 * index], factors), Slope(origin, index, center, (2 * index) + 1, units[(2 * index) + 1], factors));
        }).ToArray();
    }

    /// <summary>Null when a predicted pressure lies in the gap between two formulas or needs too large a correction.</summary>
    public double[]? Close(double[] origin, double[] coordinates)
    {
        BranchNode[] start = map.Resolve(origin);
        double[] result = (double[])coordinates.Clone();
        foreach ((int node, double mass, double energy) in slopes)
        {
            int m = 2 * node;
            double target = start[node].pressure_pa!.Value + (mass * (coordinates[m] - origin[m])) + (energy * (coordinates[m + 1] - origin[m + 1]));
            if (Mass(result, node, mass, target) is not { } value || Math.Abs(value - coordinates[m]) > MaximumMassCorrection)
            {
                return null;
            }

            result[m] = value;
        }

        return result;
    }

    private double? Mass(double[] coordinates, int node, double slope, double target)
    {
        double[] trial = (double[])coordinates.Clone();
        double? Deviation(double value)
        {
            trial[2 * node] = value;
            return map.Resolve(trial)[node].pressure_pa - target;
        }

        double low = double.NaN;
        double high = double.NaN;
        double current = coordinates[2 * node];
        for (int step = 0; step < MaximumSteps; step++)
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
                low = current;
            }
            else
            {
                high = current;
            }

            double next = current - (deviation / slope);
            bool bracketed = !double.IsNaN(low) && !double.IsNaN(high);
            current = bracketed && (next <= Math.Min(low, high) || next >= Math.Max(low, high) || step > 10) ? 0.5 * (low + high) : next;
        }

        return null;
    }

    private double Slope(BranchNode[] origin, int node, double[] center, int coordinate, double unit, double[] factors)
    {
        double? Secant(double h)
        {
            double[] shifted = (double[])center.Clone();
            shifted[coordinate] += h;
            BranchNode moved = map.Resolve(shifted)[node];
            return moved.resolver_path == origin[node].resolver_path ? (moved.pressure_pa - origin[node].pressure_pa) / h : null;
        }

        double? Side(int sign)
        {
            if (Secant(sign * factors[0] * unit) is not { } near || Secant(sign * factors[1] * unit) is not { } far || Math.Abs(far - near) > SlopeAgreement * Math.Abs(near))
            {
                return null;
            }

            return near - ((far - near) * factors[0] / (factors[1] - factors[0]));
        }

        double[] sides = new[] { Side(1), Side(-1) }.OfType<double>().ToArray();
        Require(sides.Length > 0, "No pressure slope for " + origin[node].id);
        return sides.Average();
    }
}
