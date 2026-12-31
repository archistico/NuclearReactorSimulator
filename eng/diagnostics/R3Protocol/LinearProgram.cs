using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>Deterministic two-phase simplex with primal/dual certificates. Port of eng/r3_h_minimax_lp.py.</summary>
internal static class LinearProgram
{
    private const double Epsilon = 1e-10;
    private const double SecondaryAllowance = 1e-9;
    private const int MaximumPivots = 20000;

    public sealed record Certificate(string status, double primal_violation, double dual_violation, double duality_gap, int pivots);

    public sealed record Solution(string Status, double[] Primal, double Objective, Certificate? Audit);

    public sealed record Cleanup(int index, double raw, double used);

    public sealed record Fixed(int index, double value);

    public sealed record StepCertificate(
        Certificate primary, Certificate secondary, Cleanup[] numerical_cleanup, double original_linear_optimum,
        double objective_scale, Fixed[] fixed_coefficients, int free_variables);

    /// <summary>Maximizes c*x subject to A*x &lt;= b and x &gt;= 0.</summary>
    public static Solution Maximize(double[][] a, double[] b, double[] c)
    {
        int m = b.Length;
        int n = c.Length;
        Require(m > 0 && n > 0 && a.Length == m && a.All(row => row.Length == n), "Invalid linear program dimensions");
        Require(a.All(row => row.All(double.IsFinite)) && b.All(double.IsFinite) && c.All(double.IsFinite), "Nonfinite linear program");
        int[] basic = Enumerable.Range(n, m).ToArray();
        int[] nonbasic = [.. Enumerable.Range(0, n), -1];
        double[][] table =
        [
            .. a.Zip(b, (row, rhs) => (double[])[.. row, -1, rhs]),
            [.. c.Select(v => -v), 0, 0],
            [.. new double[n], 1, 0],
        ];
        int pivots = 0;

        void Pivot(int row, int column)
        {
            Require(++pivots <= MaximumPivots, "LP-PIVOT-BUDGET");
            double inverse = 1 / table[row][column];
            double[] pivotRow = table[row];
            for (int i = 0; i < table.Length; i++)
            {
                if (i == row)
                {
                    continue;
                }

                double[] values = table[i];
                double factor = values[column] * inverse;
                if (factor != 0)
                {
                    for (int j = 0; j < n + 2; j++)
                    {
                        if (j != column)
                        {
                            values[j] -= pivotRow[j] * factor;
                        }
                    }
                }

                values[column] *= -inverse;
            }

            for (int j = 0; j < n + 2; j++)
            {
                if (j != column)
                {
                    pivotRow[j] *= inverse;
                }
            }

            pivotRow[column] = inverse;
            (basic[row], nonbasic[column]) = (nonbasic[column], basic[row]);
        }

        bool Optimize(int phase)
        {
            double[] objective = table[phase == 1 ? m + 1 : m];
            while (true)
            {
                int column = Enumerable.Range(0, n + 1).Where(j => phase == 1 || nonbasic[j] != -1).MinBy(j => (objective[j], nonbasic[j]));
                if (objective[column] >= -Epsilon)
                {
                    return true;
                }

                int[] rows = Enumerable.Range(0, m).Where(i => table[i][column] > Epsilon).ToArray();
                if (rows.Length == 0)
                {
                    return false;
                }

                Pivot(rows.MinBy(i => (table[i][n + 1] / table[i][column], basic[i])), column);
            }
        }

        int first = Enumerable.Range(0, m).MinBy(i => (table[i][n + 1], basic[i]));
        if (table[first][n + 1] < -Epsilon)
        {
            Pivot(first, n);
            if (!Optimize(1) || Math.Abs(table[m + 1][n + 1]) > Epsilon)
            {
                return new Solution("INFEASIBLE", [], double.NaN, null);
            }

            int artificial = Array.IndexOf(basic, -1);
            if (artificial >= 0)
            {
                int column = Enumerable.Range(0, n + 1).MinBy(j => (table[artificial][j], nonbasic[j]));
                if (Math.Abs(table[artificial][column]) > Epsilon)
                {
                    Pivot(artificial, column);
                }
            }
        }

        if (!Optimize(2))
        {
            return new Solution("UNBOUNDED", [], double.NaN, null);
        }

        double[] primal = new double[n];
        double[] dual = new double[m];
        for (int i = 0; i < m; i++)
        {
            if (basic[i] >= 0 && basic[i] < n)
            {
                primal[basic[i]] = table[i][n + 1];
            }
        }

        for (int j = 0; j <= n; j++)
        {
            if (nonbasic[j] >= n)
            {
                dual[nonbasic[j] - n] = table[m][j];
            }
        }

        double primalObjective = Dot(c, primal);
        double dualObjective = Dot(b, dual);
        double primalViolation = primal.Select(v => -v).Concat(a.Zip(b, (row, rhs) => Dot(row, primal) - rhs)).Append(0).Max();
        double dualViolation = dual.Select(v => -v)
            .Concat(Enumerable.Range(0, n).Select(j => c[j] - CompensatedSum(Enumerable.Range(0, m).Select(i => a[i][j] * dual[i]))))
            .Append(0).Max();
        double gap = Math.Abs(primalObjective - dualObjective);
        double tolerance = 1e-7 * Math.Max(1, Math.Max(Math.Abs(primalObjective), Math.Abs(dualObjective)));
        Require(Math.Max(primalViolation, Math.Max(dualViolation, gap)) <= tolerance, "LP-CERTIFICATE-FAILED");
        const string status = "OPTIMAL-CERTIFIED";
        return new Solution(status, primal, primalObjective, new Certificate(status, primalViolation, dualViolation, gap, pivots));
    }

    /// <summary>
    /// Minimizes max|residual + matrix*x| in a box with extra inequalities, then the L1 norm of x at that optimum.
    /// Variables whose bounds coincide are eliminated first and restored in the result.
    /// </summary>
    public static (double[] Step, StepCertificate Certificate) ConstrainedMinimax(
        double[][] matrix, double[] residual, double[] lower, double[] upper, (double[] Row, double Bound)[] auxiliary)
    {
        int[] pinned = Enumerable.Range(0, lower.Length).Where(j => lower[j] == upper[j]).ToArray();
        int[] free = Enumerable.Range(0, lower.Length).Except(pinned).ToArray();
        double Shift(double[] row) => ExactSum(pinned.Select(j => row[j] * lower[j]));
        double[] Reduce(double[] row) => free.Select(j => row[j]).ToArray();
        (double[] values, StepCertificate certificate) = SolveFree(
            matrix.Select(Reduce).ToArray(),
            residual.Zip(matrix, (v, row) => v + Shift(row)).ToArray(),
            Reduce(lower),
            Reduce(upper),
            auxiliary.Select(x => (Reduce(x.Row), x.Bound - Shift(x.Row))).ToArray());
        double[] step = [.. lower];
        for (int k = 0; k < free.Length; k++)
        {
            step[free[k]] = values[k];
        }

        return (step, certificate with
        {
            fixed_coefficients = pinned.Select(j => new Fixed(j, lower[j])).ToArray(),
            free_variables = free.Length,
        });
    }

    public static void Fixtures()
    {
        Solution first = Maximize([[1, 1], [-1, 0], [1, 0], [0, 1]], [1.5, -0.25, 1, 1], [1, 1]);
        Require(first.Status == "OPTIMAL-CERTIFIED" && Math.Abs(first.Objective - 1.5) < 1e-9, "Phase-one fixture");
        Require(Maximize([[1], [-1]], [0, -1], [1]).Status == "INFEASIBLE", "Infeasible fixture");
        Require(Maximize([[-1]], [0], [1]).Status == "UNBOUNDED", "Unbounded fixture");
        (double[] x, StepCertificate certificate) = ConstrainedMinimax([[1]], [1], [-1], [1], [([-1], 0.25)]);
        Require(Math.Abs(x[0] + 0.25) < 2e-9 && Math.Abs(certificate.original_linear_optimum - 0.75) < 1e-9, "Constrained objective fixture");
        x = ConstrainedMinimax([[1, 0]], [1], [-1, -1], [1, 1], []).Step;
        Require(Math.Abs(x[0] + 1) < 1e-8 && Math.Abs(x[1]) < 1e-8, "L1 tie-break fixture");
        (x, certificate) = ConstrainedMinimax([[1, 1]], [1], [-1, 0.25], [1, 0.25], []);
        Require(Math.Abs(x[0] + 1) < 1e-8 && x[1] == 0.25 && Math.Abs(certificate.original_linear_optimum - 0.25) < 1e-8, "Fixed-variable fixture");
    }

    private static (double[] Step, StepCertificate Certificate) SolveFree(
        double[][] matrix, double[] residual, double[] lower, double[] upper, (double[] Row, double Bound)[] auxiliary)
    {
        int n = lower.Length;
        double scale = Math.Max(1, MaximumAbsolute(residual));
        double[][] scaled = matrix.Select(row => row.Select(v => v / scale).ToArray()).ToArray();
        double[] shifted = scaled.Zip(residual, (row, v) => (v / scale) + ExactDot(row, lower)).ToArray();
        List<double[]> constraints =
        [
            .. scaled.Select(row => (double[])[.. row, -1]),
            .. scaled.Select(row => (double[])[.. row.Select(v => -v), -1]),
        ];
        List<double> bounds = [.. shifted.Select(v => -v), .. shifted];
        foreach ((double[] row, double bound) in auxiliary)
        {
            double rowScale = row.Select(Math.Abs).Append(Math.Abs(bound)).Append(1e-30).Max();
            double[] normalized = row.Select(v => v / rowScale).ToArray();
            constraints.Add([.. normalized, 0]);
            bounds.Add((bound / rowScale) - ExactDot(normalized, lower));
        }

        for (int j = 0; j < n; j++)
        {
            double[] row = new double[n + 1];
            row[j] = 1;
            constraints.Add(row);
            bounds.Add(upper[j] - lower[j]);
        }

        Solution primary = Maximize([.. constraints], [.. bounds], [.. new double[n], -1]);
        Require(primary.Audit is not null, "Primary constrained LP not certified: " + primary.Status);

        // Second program: smallest L1 step within the declared allowance of the first optimum.
        List<double[]> second = [.. constraints.Select(row => (double[])[.. row, .. new double[n]])];
        List<double> secondBounds = [.. bounds];
        double[] cap = new double[(2 * n) + 1];
        cap[n] = 1;
        second.Add(cap);
        secondBounds.Add(primary.Primal[n] + SecondaryAllowance);
        for (int j = 0; j < n; j++)
        {
            foreach (int sign in (int[])[1, -1])
            {
                double[] row = new double[(2 * n) + 1];
                row[j] = sign;
                row[n + 1 + j] = -1;
                second.Add(row);
                secondBounds.Add(-sign * lower[j]);
            }
        }

        Solution secondary = Maximize([.. second], [.. secondBounds], [.. new double[n + 1], .. Enumerable.Repeat(-1.0, n)]);
        Require(secondary.Audit is not null, "Secondary constrained LP not certified: " + secondary.Status);
        double[] step = new double[n];
        List<Cleanup> cleanup = [];
        for (int j = 0; j < n; j++)
        {
            double raw = lower[j] + secondary.Primal[j];
            step[j] = Math.Min(upper[j], Math.Max(lower[j], raw));
            Require(Math.Abs(step[j] - raw) <= 1e-12, "Coefficient escaped box");
            if (step[j] != raw)
            {
                cleanup.Add(new Cleanup(j, raw, step[j]));
            }
        }

        return (step, new StepCertificate(primary.Audit!, secondary.Audit!, [.. cleanup], primary.Primal[n] * scale, scale, [], n));
    }

    private static double Dot(double[] left, double[] right) => CompensatedSum(left.Zip(right, (a, b) => a * b));

    private static double ExactDot(double[] left, double[] right) => ExactSum(left.Zip(right, (a, b) => a * b));

    /// <summary>Neumaier summation, the behaviour of the built-in float sum since Python 3.12.</summary>
    private static double CompensatedSum(IEnumerable<double> values)
    {
        double sum = 0;
        double correction = 0;
        foreach (double value in values)
        {
            double next = sum + value;
            correction += Math.Abs(sum) >= Math.Abs(value) ? (sum - next) + value : (value - next) + sum;
            sum = next;
        }

        return sum + correction;
    }
}
