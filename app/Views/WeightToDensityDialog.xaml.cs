using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DiametroLineaDesktop.Models;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// Density from a measured weight. Two meanings, by the project's mode (21/12/2026, Stefano):
///
/// • Existing line (analysis): the line is one homogeneous body and the result is the density of
///   the whole line, core included: ρ = m / V. V is integrated from the SCAN (π/4·D² over the
///   measured points), not from the drawn nodes — on files where the nodes were placed loosely the
///   two differ by up to 20 %. The node volume over the same stretch is shown as a check: the mass
///   the app displays afterwards comes from the nodes, so a large gap means it will not match the
///   scale.
///
/// • Design: the result is the compound (what the manufacturer extrudes) for the chosen core,
///   (m − ρ_core·V_core) / (V − V_core), V from the nodes. With no core known it is m / V.
/// </summary>
public partial class WeightToDensityDialog : Window
{
    /// <summary>Above this the nodes are said not to follow the scan.</summary>
    private const double NodeScanWarnPct = 2.0;
    /// <summary>A step between two valid scan points longer than this counts as a gap.</summary>
    private const double ScanGapCm = 3.0;

    private readonly IReadOnlyList<ProjectSegment> _segments;
    private readonly List<(double X, double D)> _scan;
    private readonly bool _existingLine;
    private readonly double? _headEnd;
    private readonly List<CheckBox> _segChecks = new();

    /// <summary>Back-calculated density in g/cm³. Valid only when DialogResult is true.</summary>
    public double ResultDensity { get; private set; }

    /// <summary>True when the whole-line scope was chosen (caller should set SharedDensity).</summary>
    public bool IsWholeLineScope { get; private set; }

    /// <summary>Segment indices (ProjectSegment.Index) to which the density should be applied.</summary>
    public List<int> AffectedIndices { get; private set; } = new();

    /// <summary>Two materials (existing line only): head and running line weighed separately.</summary>
    public bool IsTwoMaterials { get; private set; }
    /// <summary>Volume the result was computed from (cm³) and whether it came from the scan.</summary>
    public double UsedVolumeCm3 { get; private set; }
    public bool UsedScanVolume { get; private set; }

    private bool HasScan => _scan.Count >= 2;
    private bool UseScan => _existingLine && HasScan;

    /// <summary>What was weighed (existing line only): each piece's stretch, weight and scan volume.</summary>
    public List<MeasuredWeighing> Weighings { get; private set; } = new();

    /// <param name="segments">Design segments: in the design, the volume; for an existing line only the
    /// check (nodes vs scan) — may be empty.</param>
    /// <param name="headEnd">Existing line: where the head ends, set in the panel. The ends of the line and
    /// of the head are chosen only there (31/12/2026): here just what was weighed.</param>
    public WeightToDensityDialog(IReadOnlyList<ProjectSegment> segments,
                                 IEnumerable<(double X, double D)> scanPoints,
                                 bool existingLine, double? headEnd = null,
                                 MeasuredLineData? previous = null)
    {
        _segments = segments;
        _existingLine = existingLine;
        _headEnd = headEnd;
        _scan = scanPoints.Where(p => p.D > 0 && !double.IsNaN(p.D)).OrderBy(p => p.X).ToList();
        InitializeComponent();

        HeadRadio.IsEnabled = segments.Any(s => s.IsHead);
        CustomRadio.IsEnabled = segments.Count > 0;   // existing line, scan only: no segments to pick
        if (_existingLine)
        {
            // Scan view: only the scan exists here — no design segment to pick (they are the
            // project's, independent of the measured line); the nodes, if any, are only the check.
            Title = HeadingText.Text = "Existing Line — Density from Measured Weight";
            SubText.Text = "Existing line: one homogeneous body, core included. ρ = m / V, with V from the scan.";
            HeadRadio.Visibility = CustomRadio.Visibility = Visibility.Collapsed;
            // The caller passes the analysed stretch only (ends left out: knots, loops).
            WholeLineRadio.Content = HasScan ? $"Whole line analysed  ({_scan[0].X:0}–{_scan[^1].X:0} cm)" : "Whole scan";
            if (HasScan)
            {
                double a = _scan[0].X, b = _scan[^1].X;
                TwoRadio.Visibility = Visibility.Visible;
                TwoRadio.IsEnabled = _headEnd is double he && he > a && he < b;
                if (TwoRadio.IsEnabled)
                {
                    HeadLabel.Text = $"Head  ({a:0.#}–{_headEnd:0.#} cm)";
                    RunLabel.Text = $"Running line  ({_headEnd:0.#}–{b:0.#} cm)";
                }
                else
                {
                    TwoHint.Text = _headEnd is null
                        ? "First write in the panel where the head ends (Head ends at)."
                        : $"The head end in the panel ({_headEnd:0.#} cm) is outside the line analysed.";
                    TwoHint.Visibility = Visibility.Visible;
                }
            }
            ResultLabel.Text = "Line density (m / V):";
        }
        else
        {
            Title = HeadingText.Text = "Compound Density from Measured Weight";
            SubText.Text = "Design: the weight is the finished line's, core included; the result is the compound " +
                           "for the chosen core. V from the drawn nodes.";
            ResultLabel.Text = LineCore.Current is null ? "Density (m / V):" : "Compound density:";
        }
        BuildSegmentList();
        if (_existingLine && HasScan && previous is { HasDensity: true }) Prefill(previous);
        Recalculate();
        Loaded += (_, _) =>
        {
            var box = TwoRadio.IsChecked == true ? HeadWeightBox : WeightBox;
            box.Focus();
            box.CaretIndex = box.Text.Length;   // ready to correct a digit, not to retype
        };
    }

    /// <summary>The weights the line already has, when they were taken on other stretches than the present ones.</summary>
    private (string Text, string Where)? _oldWeight;

    private bool WeightsUnchanged => _oldWeight is { } o && o.Text == CurrentWeights;
    private string CurrentWeights => TwoRadio.IsChecked == true ? $"{HeadWeightBox.Text.Trim()}|{RunWeightBox.Text.Trim()}" : WeightBox.Text.Trim();

    /// <summary>Reopens on what is already there (Stefano 28/12/2026: change the weight without rewriting it):
    /// same kind of weighing, same weights.</summary>
    private void Prefill(MeasuredLineData m)
    {
        static string N(double v, string f) => v.ToString(f, CultureInfo.InvariantCulture);
        double a = _scan[0].X, b = _scan[^1].X;
        var w = m.Weighings;
        static bool Other(double x, double y) => Math.Abs(x - y) > 0.5;
        if (w.Count == 2 && w[0].Piece == "Head")
        {
            HeadWeightBox.Text = N(w[0].WeightG, "0.###"); RunWeightBox.Text = N(w[1].WeightG, "0.###");
            if (!TwoRadio.IsEnabled) return;
            TwoRadio.IsChecked = true;
            if (Other(w[0].FromCm, a) || Other(w[0].ToCm, _headEnd!.Value) || Other(w[1].FromCm, _headEnd!.Value) || Other(w[1].ToCm, b))
                _oldWeight = (CurrentWeights, $"{w[0].FromCm:0}–{w[0].ToCm:0} and {w[1].FromCm:0}–{w[1].ToCm:0} cm");
            return;
        }
        if (w.Count == 1)
        {
            WeightBox.Text = N(w[0].WeightG, "0.###");
            if (Other(w[0].FromCm, a) || Other(w[0].ToCm, b))
                _oldWeight = (CurrentWeights, $"{w[0].FromCm:0}–{w[0].ToCm:0} cm");
            return;
        }
        // No weighing on record (older file), one density: the mass it stands for.
        if (m.IsTwoMaterials) TwoRadio.IsChecked = TwoRadio.IsEnabled;
        else WeightBox.Text = N(ScanVolume(a, b, out _, out _) * m.DensityGCm3, "0.##");
    }

    private void BuildSegmentList()
    {
        var fg = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF4));
        foreach (var seg in _segments)
        {
            string label = string.IsNullOrEmpty(seg.Name) ? $"S{seg.Index + 1}" : seg.Name;
            var cb = new CheckBox
            {
                Content  = $"{label}  —  {seg.StartCm:0}–{seg.EndCm:0} cm",
                IsChecked = true,
                Foreground = fg,
                FontSize = 11,
                Margin   = new Thickness(0, 2, 0, 0),
                Tag      = seg.Index
            };
            cb.Checked   += (_, _) => Recalculate();
            cb.Unchecked += (_, _) => Recalculate();
            SegmentListPanel.Children.Add(cb);
            _segChecks.Add(cb);
        }
    }

    private void Scope_Changed(object sender, RoutedEventArgs e)
    {
        if (SegmentListBorder is null) return;
        SegmentListBorder.Visibility = CustomRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        bool two = TwoRadio.IsChecked == true;
        TwoPanel.Visibility = two ? Visibility.Visible : Visibility.Collapsed;
        SinglePanel.Visibility = two ? Visibility.Collapsed : Visibility.Visible;
        Recalculate();
    }

    private void WeightBox_TextChanged(object sender, TextChangedEventArgs e) => Recalculate();

    // ── Selection → stretches along the line ────────────────────────────────────────────────

    private IEnumerable<ProjectSegment> SelectedSegments()
    {
        if (WholeLineRadio?.IsChecked == true) return _segments;
        if (HeadRadio?.IsChecked == true) return _segments.Where(s => s.IsHead);
        if (CustomRadio?.IsChecked == true)
        {
            var idx = _segChecks.Where(cb => cb.IsChecked == true).Select(cb => (int)cb.Tag!).ToHashSet();
            return _segments.Where(s => idx.Contains(s.Index));
        }
        return Enumerable.Empty<ProjectSegment>();
    }

    /// <summary>The stretches (cm) that were weighed, merged and sorted.</summary>
    private List<(double A, double B)> SelectedRanges()
    {
        var r = new List<(double A, double B)>();
        if (WholeLineRadio?.IsChecked == true && UseScan)
            r.Add((_scan[0].X, _scan[^1].X));
        else
            r.AddRange(SelectedSegments().Select(s => (s.StartCm, s.EndCm)));

        var merged = new List<(double A, double B)>();
        foreach (var x in r.Where(x => x.B > x.A).OrderBy(x => x.A))
        {
            if (merged.Count > 0 && x.A <= merged[^1].B + 1e-9)
                merged[^1] = (merged[^1].A, Math.Max(merged[^1].B, x.B));
            else merged.Add(x);
        }
        return merged;
    }

    // ── Volumes ─────────────────────────────────────────────────────────────────────────────

    private static double AreaCm2(double dMm) => Math.PI / 4.0 * dMm * dMm / 100.0;

    /// <summary>Scan volume between a and b: trapezoids of the cross-section between consecutive
    /// valid points, clipped to [a, b]. Also returns the length the scan covers and its gaps.</summary>
    private double ScanVolume(double a, double b, out double coveredCm, out double gapCm)
        => ScanVolume(_scan, a, b, out coveredCm, out gapCm);

    internal static double ScanVolume(IReadOnlyList<(double X, double D)> scan, double a, double b, out double coveredCm, out double gapCm)
    {
        double v = 0; coveredCm = 0; gapCm = 0;
        for (int i = 0; i + 1 < scan.Count; i++)
        {
            var (x0, d0) = scan[i];
            var (x1, d1) = scan[i + 1];
            double lo = Math.Max(x0, a), hi = Math.Min(x1, b);
            if (hi <= lo || x1 <= x0) continue;
            double a0 = AreaCm2(d0), a1 = AreaCm2(d1);
            double ALo = a0 + (a1 - a0) * (lo - x0) / (x1 - x0);
            double AHi = a0 + (a1 - a0) * (hi - x0) / (x1 - x0);
            v += (ALo + AHi) / 2.0 * (hi - lo);
            coveredCm += hi - lo;
            if (x1 - x0 > ScanGapCm) gapCm += hi - lo;
        }
        return v;
    }

    /// <summary>Volume of the drawn nodes between a and b (each frustum clipped).</summary>
    private double NodeVolume(double a, double b)
    {
        double v = 0;
        foreach (var s in _segments)
        {
            double lo = Math.Max(s.StartCm, a), hi = Math.Min(s.EndCm, b);
            if (hi <= lo || s.EndCm <= s.StartCm) continue;
            double D(double x) => s.StartDiameterMm + (s.EndDiameterMm - s.StartDiameterMm) * (x - s.StartCm) / (s.EndCm - s.StartCm);
            double r0 = D(lo) / 2.0, r1 = D(hi) / 2.0;            // mm
            v += Math.PI * (hi - lo) * 10.0 / 3.0 * (r0 * r0 + r0 * r1 + r1 * r1) / 1000.0;   // mm³ → cm³
        }
        return v;
    }

    private double NodesStartCm => _segments.Count > 0 ? _segments.Min(s => s.StartCm) : 0;
    private double NodesEndCm   => _segments.Count > 0 ? _segments.Max(s => s.EndCm) : 0;

    // ── Result ──────────────────────────────────────────────────────────────────────────────

    /// <summary>Design nodes vs scan volume over [a, b] (only where both exist), %; null if no nodes.</summary>
    private double? NodesVsScanPct(double a, double b)
    {
        if (_segments.Count == 0 || !HasScan) return null;
        double lo = Math.Max(Math.Max(a, _scan[0].X), NodesStartCm), hi = Math.Min(Math.Min(b, _scan[^1].X), NodesEndCm);
        if (hi <= lo) return null;
        double vS = ScanVolume(lo, hi, out _, out _);
        return vS > 0 ? 100.0 * (NodeVolume(lo, hi) - vS) / vS : null;
    }

    /// <summary>One weighed piece: scan volume over [a, b], with coverage, gaps and the nodes check.</summary>
    private double PieceVolume(string name, double a, double b, List<string> warnings, out string info)
    {
        double v = ScanVolume(a, b, out double covered, out double gaps);
        info = $"V = {v:0.000} cm³ from the scan · {b - a:0} cm";
        if (covered < (b - a) - 1.0) warnings.Add($"{name}: the scan covers only {covered:0} of {b - a:0} cm.");
        if (gaps > 0) warnings.Add($"{name}: {gaps:0} cm in scan gaps (> {ScanGapCm:0} cm), interpolated.");
        double lo = Math.Max(Math.Max(a, _scan[0].X), NodesStartCm), hi = Math.Min(Math.Min(b, _scan[^1].X), NodesEndCm);
        if (_segments.Count > 0 && hi > lo)
        {
            double vS = ScanVolume(lo, hi, out _, out _), vN = NodeVolume(lo, hi);
            if (vS > 0)
            {
                double pct = 100.0 * (vN - vS) / vS;
                info += $" · nodes {pct:+0.00;-0.00;0.00} %";
                if (Math.Abs(pct) > NodeScanWarnPct)
                    warnings.Add($"{name}: the nodes do not follow the scan ({pct:+0.0;-0.0} % in volume): " +
                                 "the mass the app shows from the nodes will differ from the scale by about as much.");
            }
        }
        return v;
    }

    /// <summary>The two pieces and their weights; null until both weights are there.</summary>
    private List<MeasuredWeighing>? TwoPieces(List<string> warnings)
    {
        double a = _scan[0].X, end = _headEnd!.Value, b = _scan[^1].X;
        double vh = PieceVolume("Head", a, end, warnings, out string hi), vr = PieceVolume("Running line", end, b, warnings, out string ri);
        bool mh = TryParsePositive(HeadWeightBox.Text, out double wh, allowZero: false) && vh > 0;
        bool mr = TryParsePositive(RunWeightBox.Text, out double wr, allowZero: false) && vr > 0;
        HeadInfo.Text = hi + (mh ? $" · ρ {wh / vh:0.000}" : "");
        RunInfo.Text  = ri + (mr ? $" · ρ {wr / vr:0.000}" : "");
        if (!mh || !mr) return null;
        return new()
        {
            new() { Piece = "Head", FromCm = a, ToCm = end, WeightG = wh, VolumeCm3 = vh, NodesVsScanPct = NodesVsScanPct(a, end) },
            new() { Piece = "Running line", FromCm = end, ToCm = b, WeightG = wr, VolumeCm3 = vr, NodesVsScanPct = NodesVsScanPct(end, b) },
        };
    }

    private void Recalculate()
    {
        if (VolumeDisplay is null) return;
        if (TwoRadio?.IsChecked == true)
        {
            var w2 = new List<string>();
            var two = TwoPieces(w2);
            if (two is not null)
            {
                var m = new MeasuredLineData();
                m.SetFromTwoWeighings(two);
                if (!m.IsTwoMaterials)
                    w2.Add($"The two densities differ by {Math.Abs(two[0].WeightG / two[0].VolumeCm3 - two[1].WeightG / two[1].VolumeCm3):0.000} g/cm³ (≤ {MeasuredLineData.MergeThreshold:0.00}): " +
                           $"the app treats them as one material, ρ = (m₁ + m₂)/(V₁ + V₂) = {m.DensityGCm3:0.00} g/cm³.");
            }
            if (WeightsUnchanged) w2.Add($"These weights were taken on {_oldWeight!.Value.Where}: check that they are those of the pieces above.");
            TwoDisplay.Text = two is null ? "—" : $"{two[0].WeightG / two[0].VolumeCm3:0.00} / {two[1].WeightG / two[1].VolumeCm3:0.00}";
            TwoWarning.Text = string.Join("\n", w2);
            TwoWarning.Visibility = w2.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            ApplyBtn.IsEnabled = two is not null;
            return;
        }
        var ranges = SelectedRanges();
        double rangeLen = ranges.Sum(r => r.B - r.A);
        var warnings = new List<string>();

        double vol;
        if (UseScan)
        {
            double covered = 0, gaps = 0;
            vol = 0;
            foreach (var (a, b) in ranges)
            {
                vol += ScanVolume(a, b, out double c, out double g);
                covered += c; gaps += g;
            }
            VolumeLabel.Text = "Volume from the scan:";
            VolumeDisplay.Text = vol > 0 ? $"{vol:0.000} cm³  ·  {rangeLen:0} cm" : "— cm³";
            if (rangeLen > 0 && covered < rangeLen - 1.0)
                warnings.Add($"The scan covers only {covered:0} of the {rangeLen:0} cm selected.");
            if (gaps > 0)
                warnings.Add($"{gaps:0} cm of the stretch is in scan gaps (> {ScanGapCm:0} cm), interpolated.");
            if (WeightsUnchanged)
                warnings.Add($"This weight was taken on {_oldWeight!.Value.Where}, now the line analysed is {_scan[0].X:0}–{_scan[^1].X:0} cm: " +
                             "enter the weight without the part left out.");

            // Check: nodes vs scan, over the part both cover.
            double lo = Math.Max(_scan[0].X, NodesStartCm), hi = Math.Min(_scan[^1].X, NodesEndCm);
            double vS = 0, vN = 0, len = 0;
            foreach (var (a, b) in ranges)
            {
                double ca = Math.Max(a, lo), cb = Math.Min(b, hi);
                if (cb <= ca) continue;
                vS += ScanVolume(ca, cb, out _, out _);
                vN += NodeVolume(ca, cb);
                len += cb - ca;
            }
            CheckRow.Visibility = Visibility.Visible;
            if (_segments.Count == 0 || vS <= 0)
            {
                CheckDisplay.Text = "no nodes to compare";
                CheckDisplay.Foreground = (Brush)FindResource("TextMuted");
            }
            else
            {
                double pct = 100.0 * (vN - vS) / vS;
                CheckDisplay.Text = $"{vN:0.000} cm³  ({pct:+0.00;-0.00;0.00} %)";
                bool bad = Math.Abs(pct) > NodeScanWarnPct;
                CheckDisplay.Foreground = bad ? (Brush)FindResource("Warn") : (Brush)FindResource("Success");
                if (bad)
                    warnings.Add($"The nodes do not follow the scan ({pct:+0.0;-0.0} % in volume over {len:0} cm): " +
                                 "the density is right, but the mass the app shows from the nodes will differ from the scale by about as much.");
            }
        }
        else
        {
            vol = SelectedSegments().Sum(s => s.VolumeCm3);
            VolumeLabel.Text = "Volume from the nodes:";
            VolumeDisplay.Text = vol > 0 ? $"{vol:0.000} cm³  ·  {rangeLen:0} cm" : "— cm³";
            CheckRow.Visibility = Visibility.Collapsed;
        }

        WarningText.Text = string.Join("\n", warnings);
        WarningText.Visibility = warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        bool weightOk = TryParsePositive(WeightBox?.Text, out double weightG, allowZero: false);
        bool canApply = weightOk && vol > 0;
        DensityDisplay.Text = canApply ? $"{DensityFor(weightG, vol):0.00}" : "—";
        ResultNote.Text = canApply ? NoteFor(weightG, vol) : string.Empty;
        ResultNote.Visibility = string.IsNullOrEmpty(ResultNote.Text) ? Visibility.Collapsed : Visibility.Visible;
        ApplyBtn.IsEnabled = canApply;
    }

    private double DensityFor(double weightG, double vol)
        => _existingLine ? weightG / vol : CompoundFor(weightG, vol);

    private string NoteFor(double weightG, double vol)
    {
        if (_existingLine) return "The core is not used: this is the density of the whole line as one body.";
        if (LineCore.Current is not CoreModel c)
            return "No core set: compound and whole line coincide (m / V).";
        return $"Core Ø {c.DiameterMm:0.00} mm, ρ {c.DensityGCm3:0.000} g/cm³ subtracted · whole line m / V = {weightG / vol:0.00} g/cm³";
    }

    /// <summary>
    /// Design, core + coating: the weight is the finished line's, the density applied is the
    /// compound's — (m − ρ_core·V_core) / (V − V_core). Without a known core it is m / V.
    /// </summary>
    private double CompoundFor(double weightG, double vol)
    {
        if (LineCore.Current is not CoreModel c) return weightG / vol;
        double acoreCm2 = AreaCm2(c.DiameterMm);
        double vCore = SelectedSegments().Sum(s => Math.Min(acoreCm2 * s.LengthCm, s.VolumeCm3));
        return vol - vCore > 1e-9 ? (weightG - c.DensityGCm3 * vCore) / (vol - vCore) : weightG / vol;
    }

    private static bool TryParsePositive(string? text, out double value, bool allowZero)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        // Accept both period and comma as decimal separator
        string normalised = text.Trim().Replace(',', '.');
        return double.TryParse(normalised, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
               && (allowZero ? value >= 0 : value > 0);
    }

    private void ApplyBtn_Click(object sender, RoutedEventArgs e)
    {
        Recalculate();
        if (!ApplyBtn.IsEnabled) return;
        if (TwoRadio.IsChecked == true)
        {
            if (TwoPieces(new List<string>()) is not { } two) return;
            Weighings = two;
            IsTwoMaterials = true;
            UsedScanVolume = true;
            DialogResult = true;
            return;
        }
        TryParsePositive(WeightBox.Text, out double weightG, allowZero: false);
        var ranges = SelectedRanges();
        double vol = UseScan
            ? ranges.Sum(r => ScanVolume(r.A, r.B, out _, out _))
            : SelectedSegments().Sum(s => s.VolumeCm3);
        if (vol <= 0) return;

        ResultDensity    = DensityFor(weightG, vol);
        UsedVolumeCm3    = vol;
        UsedScanVolume   = UseScan;
        IsWholeLineScope = WholeLineRadio.IsChecked == true;
        AffectedIndices  = SelectedSegments().Select(s => s.Index).ToList();
        if (UseScan)
            Weighings = ranges.Select(r => new MeasuredWeighing
            {
                Piece = "Whole line", FromCm = r.A, ToCm = r.B,
                WeightG = weightG, VolumeCm3 = ScanVolume(r.A, r.B, out _, out _), NodesVsScanPct = NodesVsScanPct(r.A, r.B),
            }).ToList();
        DialogResult     = true;
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
