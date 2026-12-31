using System.Text.Json;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Step with an imposed governor opening. The residuals move toward given values while power, drum level, pump flow, solid
/// powers and condensate pressures are held; all conditions share one weighted least-squares problem, repeated with the pump law.
/// </summary>
internal sealed class GovernorStep(PumpCurve pumps, BoxedDirection[] columns, double[][] pressures, double[] factors, int[] condensate)
{
    private const double Damping = 1;
    private const double Scale = 100;
    private const int Rounds = 4;
    private const double GovernorWeight = 1e5;
    private const double PowerWeight = 1e6;
    private const double LevelWeight = 1e6;
    private const double PumpWeight = 1e4;
    private const double ThermalWeight = 50;
    private const double PressureWeight = 0.5;
    private const double CondensatePa = 20_000;

    /// <summary>Residual units given to one unit of each held quantity.</summary>
    public static object Weights => new
    {
        governor = GovernorWeight, electrical_mwe = PowerWeight, drum_level = LevelWeight, pump_kg_s = PumpWeight, pump_range_kg_s = new[] { 99.95, 100.05 },
        thermal_w = ThermalWeight, condensate_pa = PressureWeight, condensate_target_pa = CondensatePa, damping = Damping, unit_scale = Scale, rounds = Rounds,
    };

    public SearchStep? Solve(JsonElement origin, double[] weighted, double[] raw, double governor, double[] wanted)
    {
        double[] residuals = origin.Numbers("Residuals");
        double[] envelope = RecordAudit.EnvelopeVector(origin);
        double[] operating = origin.Numbers("OperatingPointFractions");
        if (pumps.Bend(raw, operating) is not { } bent)
        {
            return null;
        }

        double[] unit = columns.Select(c => c.upper * Scale).ToArray();
        double[] step = new double[columns.Length];
        for (int round = 0; round < Rounds; round++)
        {
            double Moved(Func<int, double> read) => ExactSum(step.Select((v, j) => v * read(j)));
            double[] at = raw.Select((p, i) => p + Moved(j => pressures[j][i])).ToArray();
            if (pumps.Bend(at, operating.Select((v, i) => v + Moved(j => columns[j].operating[i])).ToArray()) is not { } bend)
            {
                return null;
            }

            double[] curve = pumps.Change(bend, bent);
            List<double[]> matrix = [];
            List<double> values = [];
            void Hold(Func<int, double> read, double weight, double missing)
            {
                matrix.Add(columns.Select((_, j) => read(j) * weight * unit[j]).ToArray());
                values.Add((missing - Moved(read)) * weight);
            }

            for (int i = 0; i < 75; i++)
            {
                int row = i;
                Hold(j => columns[j].weighted[row] * factors[row], 1, wanted[row] - residuals[row] - (curve[row] * factors[row]));
            }

            for (int k = 0; k < 3; k++)
            {
                int first = 4 * k;
                Hold(j => columns[j].envelope[first], PowerWeight, 5 - envelope[first]);
                Hold(j => columns[j].envelope[first + 1], PumpWeight, Math.Clamp(envelope[first + 1], 99.95, 100.05) - envelope[first + 1]);
                Hold(j => columns[j].envelope[first + 2], LevelWeight, 0.5 - envelope[first + 2]);
                Hold(j => columns[j].envelope[first + 3], GovernorWeight, governor - envelope[first + 3]);
            }

            for (int i = 75; i < 81; i++)
            {
                int row = i;
                Hold(j => columns[j].weighted[row] * 1e6, ThermalWeight, -weighted[row] * 1e6);
            }

            foreach (int node in condensate)
            {
                Hold(j => pressures[j][node], PressureWeight, CondensatePa - raw[node]);
            }

            double[] found = LeastSquares([.. matrix], [.. values], Damping);
            step = step.Select((v, j) => v + (found[j] * unit[j])).ToArray();
        }

        double[] Sum(int length, Func<BoxedDirection, double[]> read) => Enumerable.Range(0, length).Select(i => ExactSum(step.Select((v, j) => v * read(columns[j])[i]))).ToArray();
        double[] change = Sum(81, c => c.weighted);
        return new SearchStep(Damping, [], step, change[..75].Select((v, i) => v * factors[i]).ToArray(), change, Sum(15, c => c.capacities), Sum(12, c => c.envelope), Sum(24, c => c.coordinates), Sum(6, c => c.operating));
    }

    /// <summary>Householder solution of min |A x - b|^2 + |damping x|^2.</summary>
    public static double[] LeastSquares(double[][] matrix, double[] values, double damping)
    {
        int n = matrix[0].Length;
        int m = matrix.Length + n;
        double[][] a = new double[m][];
        for (int i = 0; i < m; i++)
        {
            a[i] = new double[n + 1];
            for (int k = 0; k < n; k++)
            {
                a[i][k] = i < matrix.Length ? matrix[i][k] : i - matrix.Length == k ? damping : 0;
            }

            a[i][n] = i < matrix.Length ? values[i] : 0;
        }

        for (int k = 0; k < n; k++)
        {
            double norm = Math.Sqrt(Enumerable.Range(k, m - k).Sum(i => a[i][k] * a[i][k]));
            double alpha = a[k][k] > 0 ? -norm : norm;
            double[] v = Enumerable.Range(k, m - k).Select(i => a[i][k] - (i == k ? alpha : 0)).ToArray();
            double square = v.Sum(x => x * x);
            for (int c = k; c <= n; c++)
            {
                double share = 2 * Enumerable.Range(k, m - k).Sum(i => v[i - k] * a[i][c]) / square;
                for (int i = k; i < m; i++)
                {
                    a[i][c] -= share * v[i - k];
                }
            }
        }

        double[] solution = new double[n];
        for (int k = n - 1; k >= 0; k--)
        {
            solution[k] = (a[k][n] - Enumerable.Range(k + 1, n - k - 1).Sum(c => a[k][c] * solution[c])) / a[k][k];
        }

        return solution;
    }
}
