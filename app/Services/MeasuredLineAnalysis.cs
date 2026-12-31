using DiametroLineaDesktop.Models;

namespace DiametroLineaDesktop.Services;

/// <summary>
/// "Photograph" of an existing line (21/12/2026): profile, density and theoretical sink speed, all
/// from the SCAN and the measured densities — no design node, no compound, no core.
///
/// Model (facts of the computation, not measurements):
/// • each material is one homogeneous body, density = whole line's incl. core (m / V);
/// • local sink speed: each scan point as an isolated cylinder of its diameter and density —
///   shows where the line would sink faster or slower, not how it moves;
/// • rigid-body sink speed: a stretch as one body at one equilibrium speed (same model as the
///   design's Sink column, <see cref="SinkingSpeedCalc.RigidBodySinkSpeed"/>);
/// • speeds are theoretical (drag model, water given), not measured. Negative = the body rises:
///   always shown as "floating" (SinkText), never as a number.
/// </summary>
public static class MeasuredLineAnalysis
{
    public const double MsToIns = 39.3701;

    public sealed class Result
    {
        public double StartCm, EndCm;
        /// <summary>The whole scan; StartCm–EndCm is the analysed stretch of it.</summary>
        public double ScanStartCm, ScanEndCm;
        public bool IsPartOfScan => StartCm > ScanStartCm + 1e-6 || EndCm < ScanEndCm - 1e-6;
        public double LengthCm => EndCm - StartCm;
        public double[] Xs = Array.Empty<double>();
        public double[] DiamsMm = Array.Empty<double>();
        public double[] LocalSinkIns = Array.Empty<double>();
        public double WholeSinkIns = double.NaN, HeadSinkIns = double.NaN, RunningSinkIns = double.NaN;
        public double? HeadEndCm;
        /// <summary>Indices of the first point of a new stretch (a prototype's joints and density changes):
        /// the map must not average speeds across them. Empty for a scanned line.</summary>
        public HashSet<int> Breaks = new();
        public double VolumeCm3, MassG, HeadMassG, RunningMassG, HeadVolumeCm3, RunningVolumeCm3;
        public double ComCm = double.NaN;
        /// <summary>Mass of the first 30 ft from the tip, grains; and whether the scan is that long.</summary>
        public double Grains30Ft;
        public bool Covers30Ft;
        public int AfftaLw;
        public bool IsSalt;
        public double TempC;
        public double LocalMinIns => LocalSinkIns.Where(v => !double.IsNaN(v)).DefaultIfEmpty(double.NaN).Min();
        public double LocalMaxIns => LocalSinkIns.Where(v => !double.IsNaN(v)).DefaultIfEmpty(double.NaN).Max();
    }

    /// <summary>
    /// A theoretical sink speed as text. Negative (the body rises) is always "floating" —
    /// Stefano 21/12/2026: never show a negative sink speed.
    /// </summary>
    public static string SinkText(double ins)
        => double.IsNaN(ins) ? "—" : ins < 0 ? "floating" : $"{ins:0.00} ips";

    /// <summary>Range of the local speeds, with "floating" for the floating end.</summary>
    public static string LocalRangeText(Result r)
    {
        double lo = r.LocalMinIns, hi = r.LocalMaxIns;
        if (double.IsNaN(lo)) return "—";
        if (hi < 0) return "floating everywhere";
        return lo < 0 ? $"floating – {hi:0.00} ips" : $"{lo:0.00} – {hi:0.00} ips";
    }

    /// <summary>Densities of the measured line on one line, for the highlight.</summary>
    public static string DensityText(MeasuredLineData m)
        => m.IsTwoMaterials
            ? $"Head {m.HeadDensityGCm3:0.000}  ·  Running line {m.RunningDensityGCm3:0.000} g/cm³"
            : $"{m.DensityGCm3:0.000} g/cm³";

    /// <summary>Rigid-body sink speeds on one line, for the highlight.</summary>
    public static string SinkSummaryText(Result r)
        => $"Whole line {SinkText(r.WholeSinkIns)}" +
           (r.HeadEndCm is not null ? $"  ·  Head {SinkText(r.HeadSinkIns)}  ·  Running line {SinkText(r.RunningSinkIns)}" : "");

    /// <summary>Takes the WHOLE scan: the analysed stretch (RangeFromCm–RangeToCm) is cut here.
    /// Null when there is no scan (fewer than 2 valid points) or no measured density.</summary>
    public static Result? Compute(IEnumerable<(double X, double D)> scanPoints, MeasuredLineData? line,
                                  bool isSalt, double tempC)
    {
        if (line is not { HasDensity: true }) return null;
        var pts = scanPoints.Where(p => p.D > 0 && !double.IsNaN(p.D)).OrderBy(p => p.X).ToList();
        if (pts.Count < 2) return null;
        double scanA = pts[0].X, scanB = pts[^1].X;
        pts = pts.Where(p => line.InRange(p.X)).ToList();
        if (pts.Count < 2) return null;

        // The physics reads the global core; an existing line is a homogeneous body: no core.
        var savedCore = LineCore.Current;
        LineCore.Current = null;
        try
        {
            var r = ComputeCore(pts, line, isSalt, tempC);
            r.ScanStartCm = scanA; r.ScanEndCm = scanB;
            return r;
        }
        finally { LineCore.Current = savedCore; }
    }

    private static Result ComputeCore(List<(double X, double D)> pts, MeasuredLineData line, bool isSalt, double tempC)
    {
        var r = new Result
        {
            StartCm = pts[0].X, EndCm = pts[^1].X, IsSalt = isSalt, TempC = tempC,
            Xs = pts.Select(p => p.X).ToArray(),
            DiamsMm = pts.Select(p => p.D).ToArray(),
        };
        double? headEnd = line.HeadEndCm is double he && he > r.StartCm && he < r.EndCm ? he : null;
        r.HeadEndCm = headEnd;

        r.LocalSinkIns = pts.Select(p =>
        {
            double v = SinkingSpeedCalc.CylinderSinkSpeed(isSalt, tempC, p.D, line.DensityAt(p.X));
            return double.IsNaN(v) ? double.NaN : v * MsToIns;
        }).ToArray();

        // Slices between consecutive points, cut at the head boundary; the slice diameter keeps the
        // trapezoid's cross-section (same volume as the From weight integral).
        var slices = new List<(double A, double B, double D, double Rho)>();
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            var (x0, d0) = pts[i];
            var (x1, d1) = pts[i + 1];
            if (x1 <= x0) continue;
            var cuts = new List<double> { x0 };
            if (headEnd is double h && h > x0 && h < x1) cuts.Add(h);
            cuts.Add(x1);
            for (int c = 0; c + 1 < cuts.Count; c++)
            {
                double a = cuts[c], b = cuts[c + 1];
                double da = d0 + (d1 - d0) * (a - x0) / (x1 - x0);
                double db = d0 + (d1 - d0) * (b - x0) / (x1 - x0);
                double d = Math.Sqrt((da * da + db * db) / 2.0);
                slices.Add((a, b, d, line.DensityAt((a + b) / 2.0)));
            }
        }

        static double AreaCm2(double dMm) => Math.PI / 4.0 * dMm * dMm / 100.0;
        double comNum = 0;
        double g30 = 0;
        double limit30 = r.StartCm + LineWeightFamilyCalc.Target30FtCm;
        foreach (var s in slices)
        {
            double v = AreaCm2(s.D) * (s.B - s.A);
            double m = v * s.Rho;
            r.VolumeCm3 += v; r.MassG += m;
            comNum += m * (s.A + s.B) / 2.0;
            bool head = headEnd is double h2 && (s.A + s.B) / 2.0 < h2;
            if (head) { r.HeadMassG += m; r.HeadVolumeCm3 += v; }
            else      { r.RunningMassG += m; r.RunningVolumeCm3 += v; }
            if (s.A < limit30) g30 += m * (Math.Min(s.B, limit30) - s.A) / (s.B - s.A);
        }
        r.ComCm = r.MassG > 0 ? comNum / r.MassG : double.NaN;
        r.Covers30Ft = r.EndCm >= limit30;
        r.Grains30Ft = g30 * LineWeightFamilyCalc.GramsToGrains;
        r.AfftaLw = r.Grains30Ft > 0
            ? LineWeightFamilyCalc.Targets.OrderBy(t => Math.Abs(t.Gr - r.Grains30Ft)).First().Lw : 0;

        double Rigid(IEnumerable<(double A, double B, double D, double Rho)> ss)
        {
            var l = ss.ToList();
            if (l.Count == 0) return double.NaN;
            double v = SinkingSpeedCalc.RigidBodySinkSpeed(isSalt, tempC,
                l.Select(s => s.D).ToList(), l.Select(s => s.B - s.A).ToList(), l.Select(s => s.Rho).ToList());
            return double.IsNaN(v) ? double.NaN : v * MsToIns;
        }
        r.WholeSinkIns = Rigid(slices);
        if (headEnd is double h3)
        {
            r.HeadSinkIns = Rigid(slices.Where(s => (s.A + s.B) / 2.0 < h3));
            r.RunningSinkIns = Rigid(slices.Where(s => (s.A + s.B) / 2.0 >= h3));
        }
        return r;
    }
}
