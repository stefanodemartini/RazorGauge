namespace DiametroLineaDesktop.Services;

/// <summary>
/// Traces the tapers of a scanned line with straight segments: the continuous polyline
/// (piecewise linear, nodes free in position) that is closest to the scan in least squares.
///
/// Why: the scan carries ~6–9 µm of measurement noise from one cm to the next (5/12/2026: it does
/// not repeat between two passes over the same line, so it is not the line). A line's tapers are
/// straight stretches, so a few straight segments describe it down to that noise — with no lag
/// and no shift, unlike a one-sided filter (EMA). Tried on the 9/12/2026 scan (20 m): 4 segments,
/// rms 8 µm, more segments gain less than 1 µm.
///
/// Steps:
///  1. running median over 5 cm (window shrinks at the ends) — removes isolated spikes and the
///     entry/exit readings without moving anything else;
///  2. nodes are added one at a time where the local error is largest, then every node position is
///     refined (coordinate search, 1 cm resolution), diameters by least squares;
///  3. automatic count: stop when one more segment improves the rms by less than <see cref="AutoMinGain"/>.
/// </summary>
public static class ScanTaperFit
{
    public const double AutoMinGain = 0.05;   // 5% rms improvement needed to keep one more segment
    public const int    MaxSegments = 20;
    private const double MinGapCm   = 1.0;    // nodes may be this close: a real step stays a step

    public sealed record Result(List<(double X, double Y)> Nodes, double RmsMm, double MaxErrMm, int Segments);

    /// <param name="points">scan points (cm, mm), any order; non-positive / NaN diameters ignored.</param>
    /// <param name="segments">number of straight segments, or 0 = automatic.</param>
    public static Result? Fit(IEnumerable<(double X, double Y)> points, int segments = 0)
    {
        var pts = points.Where(p => double.IsFinite(p.X) && double.IsFinite(p.Y) && p.Y > 0)
                        .GroupBy(p => p.X).Select(g => g.Last())
                        .OrderBy(p => p.X).ToArray();
        if (pts.Length < 10) return null;

        double[] x = pts.Select(p => p.X).ToArray();
        double[] y = RunningMedian(pts.Select(p => p.Y).ToArray(), 5);

        int target = segments > 0 ? Math.Min(segments, MaxSegments) : MaxSegments;
        var inner  = new List<double>();
        var best   = Solve(x, y, inner);
        Result? prev = null;

        for (int n = 1; n <= target; n++)
        {
            if (n > 1)
            {
                // new node where the error, averaged over ~40 cm, is largest
                double[] err = new double[x.Length];
                for (int i = 0; i < x.Length; i++) err[i] = Math.Abs(best.F[i] - y[i]);
                double[] smooth = MovingMean(err, 41);
                int imax = 0;
                for (int i = 1; i < x.Length; i++) if (smooth[i] > smooth[imax]) imax = i;
                double nx = Math.Clamp(Math.Round(x[imax]), x[0] + MinGapCm, x[^1] - MinGapCm);
                if (!inner.Contains(nx)) inner.Add(nx);
                inner.Sort();
                inner = Refine(x, y, inner);
                best  = Solve(x, y, inner);
            }

            var cur = new Result(best.Nodes, best.Rms, best.MaxErr, inner.Count + 1);
            if (segments == 0 && prev is not null && n > 2 && prev.RmsMm - cur.RmsMm < AutoMinGain * prev.RmsMm)
                return prev;
            prev = cur;
            if (segments > 0 && inner.Count + 1 >= segments) return cur;
        }
        return prev;
    }

    // ── least squares with fixed node positions ──────────────────────────────

    private sealed record Sol(List<(double X, double Y)> Nodes, double[] F, double Rms, double MaxErr);

    private static Sol Solve(double[] x, double[] y, List<double> inner)
    {
        var k = new List<double>(inner.Count + 2) { x[0] };
        k.AddRange(inner);
        k.Add(x[^1]);
        int m = k.Count;

        // hat (tent) basis: each point touches the two nodes around it
        var ata = new double[m, m];
        var aty = new double[m];
        int seg = 0;
        for (int i = 0; i < x.Length; i++)
        {
            while (seg < m - 2 && x[i] > k[seg + 1]) seg++;
            double w = (x[i] - k[seg]) / (k[seg + 1] - k[seg]);
            double a0 = 1 - w, a1 = w;
            ata[seg, seg]         += a0 * a0;
            ata[seg, seg + 1]     += a0 * a1;
            ata[seg + 1, seg]     += a0 * a1;
            ata[seg + 1, seg + 1] += a1 * a1;
            aty[seg]     += a0 * y[i];
            aty[seg + 1] += a1 * y[i];
        }
        double[] v = SolveTridiagonal(ata, aty, m);

        var f = new double[x.Length];
        double sse = 0, maxErr = 0;
        seg = 0;
        for (int i = 0; i < x.Length; i++)
        {
            while (seg < m - 2 && x[i] > k[seg + 1]) seg++;
            double w = (x[i] - k[seg]) / (k[seg + 1] - k[seg]);
            f[i] = v[seg] * (1 - w) + v[seg + 1] * w;
            double e = f[i] - y[i];
            sse += e * e;
            maxErr = Math.Max(maxErr, Math.Abs(e));
        }
        var nodes = k.Select((kx, j) => (Math.Round(kx, 1), Math.Round(v[j], 3))).ToList();
        return new Sol(nodes, f, Math.Sqrt(sse / x.Length), maxErr);
    }

    private static double[] SolveTridiagonal(double[,] a, double[] b, int n)
    {
        // Thomas algorithm; a node with no points nearby gets a tiny ridge so it stays defined
        var c = new double[n]; var d = new double[n]; var diag = new double[n];
        for (int i = 0; i < n; i++) diag[i] = a[i, i] + 1e-9;
        c[0] = n > 1 ? a[0, 1] / diag[0] : 0; d[0] = b[0] / diag[0];
        for (int i = 1; i < n; i++)
        {
            double lo = a[i, i - 1];
            double den = diag[i] - lo * c[i - 1];
            c[i] = i < n - 1 ? a[i, i + 1] / den : 0;
            d[i] = (b[i] - lo * d[i - 1]) / den;
        }
        var v = new double[n];
        v[n - 1] = d[n - 1];
        for (int i = n - 2; i >= 0; i--) v[i] = d[i] - c[i] * v[i + 1];
        return v;
    }

    // ── node positions: coordinate search, steps 64 → 1 cm ───────────────────

    private static List<double> Refine(double[] x, double[] y, List<double> inner)
    {
        var b = inner.ToList();
        double cost = Solve(x, y, b).Rms;
        for (int pass = 0; pass < 6; pass++)
        {
            bool moved = false;
            for (double step = 64; step >= 1; step /= 2)
                for (int j = 0; j < b.Count; j++)
                {
                    double lo = (j == 0 ? x[0] : b[j - 1]) + MinGapCm;
                    double hi = (j == b.Count - 1 ? x[^1] : b[j + 1]) - MinGapCm;
                    foreach (double dir in new[] { -1.0, 1.0 })
                    {
                        while (true)
                        {
                            double nx = b[j] + dir * step;
                            if (nx < lo || nx > hi) break;
                            double old = b[j];
                            b[j] = nx;
                            double c = Solve(x, y, b).Rms;
                            if (c < cost - 1e-12) { cost = c; moved = true; }
                            else { b[j] = old; break; }
                        }
                    }
                }
            if (!moved) break;
        }
        return b;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static double[] RunningMedian(double[] v, int w)
    {
        int h = w / 2;
        var r = new double[v.Length];
        var buf = new List<double>(w);
        for (int i = 0; i < v.Length; i++)
        {
            buf.Clear();
            for (int j = Math.Max(0, i - h); j <= Math.Min(v.Length - 1, i + h); j++) buf.Add(v[j]);
            buf.Sort();
            r[i] = buf.Count % 2 == 1 ? buf[buf.Count / 2] : 0.5 * (buf[buf.Count / 2 - 1] + buf[buf.Count / 2]);
        }
        return r;
    }

    private static double[] MovingMean(double[] v, int w)
    {
        int h = w / 2;
        var r = new double[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            int a = Math.Max(0, i - h), b = Math.Min(v.Length - 1, i + h);
            double s = 0;
            for (int j = a; j <= b; j++) s += v[j];
            r[i] = s / (b - a + 1);
        }
        return r;
    }
}
