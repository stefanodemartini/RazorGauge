using DiametroLineaDesktop.Models;

namespace DiametroLineaDesktop.Services;

/// <summary>
/// Theoretical sink speed of an assembled prototype (31/12/2026), from the pieces' scans and the
/// densities they carry. Same model as the analysis (<see cref="MeasuredLineAnalysis"/>): local = each
/// section as an isolated cylinder; piece and whole line = one body at one speed. A piece whose density
/// is a compound counts its own core, section by section. A stretch without density has no speed.
/// </summary>
public static class PrototypeSink
{
    public sealed class Result
    {
        /// <summary>Finished line with its local speeds, ready for the Sink Map; null if no density at all.</summary>
        public MeasuredLineAnalysis.Result? Map { get; init; }
        /// <summary>Whole line as one body; NaN when any stretch has no density.</summary>
        public double WholeIns { get; init; } = double.NaN;
        public Dictionary<PrototypePiece, double> PieceIns { get; init; } = new();
    }

    /// <summary>Local speed (in/s) at a scan X of a piece; NaN without a density there.</summary>
    public static double LocalIns(PrototypePiece p, double sourceX, bool isSalt, double tempC)
        => WithoutGlobalCore(() => Local(p.DiameterAtSource(sourceX), p.DensityAtSource(sourceX), p.Core, isSalt, tempC));

    /// <summary>Speed (in/s) of a section of a given diameter and density around a core.</summary>
    public static double SectionIns(double dMm, double rho, CoreModel? core, bool isSalt, double tempC)
        => WithoutGlobalCore(() => Local(dMm, rho, core, isSalt, tempC));

    public static Result Compute(AssemblyResult r, bool isSalt, double tempC)
        => WithoutGlobalCore(() => ComputeCore(r, isSalt, tempC));

    private static double Local(double d, double rho, CoreModel? core, bool isSalt, double tempC)
        => rho > 0 ? SinkingSpeedCalc.CylinderSinkSpeed(isSalt, tempC, d, LineCore.Effective(d, rho, core)) * MeasuredLineAnalysis.MsToIns
                   : double.NaN;

    private static Result ComputeCore(AssemblyResult r, bool isSalt, double tempC)
    {
        var xs = new List<double>(); var ds = new List<double>(); var vs = new List<double>();
        var breaks = new HashSet<int>();
        var all = new Slices();
        var pieces = new Dictionary<PrototypePiece, double>();
        bool complete = r.Pieces.Count > 0;

        foreach (var pr in r.Pieces)
        {
            var p = pr.Piece;
            var own = new Slices();
            var spans = p.KeptDensitySpans();
            if (p.Flipped) spans.Reverse();
            foreach (var (from, to, rho) in spans)
            {
                // Scan points of the stretch, in the finished line's direction.
                var pts = p.Xs.Where(x => x > from && x < to).Prepend(from).Append(to).ToList();
                if (p.Flipped) pts.Reverse();
                if (xs.Count > 0) breaks.Add(xs.Count);
                double prevX = 0, prevD = 0;
                for (int i = 0; i < pts.Count; i++)
                {
                    double x = pr.StartInLineCm + Math.Abs(pts[i] - (p.Flipped ? p.SourceTo : p.SourceFrom));
                    double d = p.DiameterAtSource(pts[i]);
                    xs.Add(x); ds.Add(d); vs.Add(Local(d, rho, p.Core, isSalt, tempC));
                    if (i > 0 && x > prevX && rho > 0)
                    {
                        double dm = Math.Sqrt((d * d + prevD * prevD) / 2);   // keeps the slice's volume
                        double eff = LineCore.Effective(dm, rho, p.Core);
                        own.Add(dm, x - prevX, eff);
                        all.Add(dm, x - prevX, eff);
                    }
                    prevX = x; prevD = d;
                }
            }
            bool known = p.HasDensity;
            complete &= known;
            pieces[p] = known ? own.Speed(isSalt, tempC) : double.NaN;
        }

        if (vs.All(double.IsNaN)) return new Result { PieceIns = pieces };
        double whole = complete ? all.Speed(isSalt, tempC) : double.NaN;
        return new Result
        {
            PieceIns = pieces,
            WholeIns = whole,
            Map = new MeasuredLineAnalysis.Result
            {
                StartCm = xs[0], EndCm = xs[^1], ScanStartCm = xs[0], ScanEndCm = xs[^1],
                Xs = xs.ToArray(), DiamsMm = ds.ToArray(), LocalSinkIns = vs.ToArray(), Breaks = breaks,
                WholeSinkIns = whole, IsSalt = isSalt, TempC = tempC,
            },
        };
    }

    private sealed class Slices
    {
        private readonly List<double> _d = new(), _l = new(), _rho = new();
        public void Add(double d, double l, double rho) { _d.Add(d); _l.Add(l); _rho.Add(rho); }
        public double Speed(bool isSalt, double tempC)
            => SinkingSpeedCalc.RigidBodySinkSpeed(isSalt, tempC, _d, _l, _rho) * MeasuredLineAnalysis.MsToIns;
    }

    /// <summary>The physics reads the open project's core; the pieces bring their own.</summary>
    private static T WithoutGlobalCore<T>(Func<T> f)
    {
        var saved = LineCore.Current;
        LineCore.Current = null;
        try { return f(); }
        finally { LineCore.Current = saved; }
    }
}
