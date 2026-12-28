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
    private readonly List<CheckBox> _segChecks = new();

    /// <summary>Back-calculated density in g/cm³. Valid only when DialogResult is true.</summary>
    public double ResultDensity { get; private set; }

    /// <summary>True when the whole-line scope was chosen (caller should set SharedDensity).</summary>
    public bool IsWholeLineScope { get; private set; }

    /// <summary>Segment indices (ProjectSegment.Index) to which the density should be applied.</summary>
    public List<int> AffectedIndices { get; private set; } = new();

    /// <summary>Two materials (existing line only): head and running line weighed separately.</summary>
    public bool IsTwoMaterials { get; private set; }
    public double HeadDensity { get; private set; }
    public double RunningDensity { get; private set; }
    /// <summary>Where the head material ends (end of the head stretch), cm.</summary>
    public double HeadEndCm { get; private set; }
    /// <summary>(m_head + m_run) / (V_head + V_run): used when the two are within the merge threshold.</summary>
    public double CombinedDensity { get; private set; }

    /// <summary>Same threshold as MainWindow.DensityMergeThreshold: below it two zones are one material.</summary>
    public const double MergeThreshold = 0.02;

    /// <summary>Volume the result was computed from (cm³) and whether it came from the scan.</summary>
    public double UsedVolumeCm3 { get; private set; }
    public bool UsedScanVolume { get; private set; }

    private bool HasScan => _scan.Count >= 2;
    private bool UseScan => _existingLine && HasScan;

    /// <summary>What was weighed (existing line only): each piece's stretch, weight and scan volume.</summary>
    public List<MeasuredWeighing> Weighings { get; private set; } = new();

    /// <param name="segments">Design segments: in the design, the volume; for an existing line only the
    /// check (nodes vs scan) — may be empty.</param>
    /// <param name="headEndGuess">Existing line: the head boundary already known, to prefill.</param>
    public WeightToDensityDialog(IReadOnlyList<ProjectSegment> segments,
                                 IEnumerable<(double X, double D)> scanPoints,
                                 bool existingLine, double? headEndGuess = null,
                                 MeasuredLineData? previous = null)
    {
        _segments = segments;
        _existingLine = existingLine;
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
                RangeFromBox.Text = $"{_scan[0].X:0}"; RangeToBox.Text = $"{_scan[^1].X:0}";
                TwoRadio.Visibility = Visibility.Visible;
                string guess = headEndGuess is double g ? $"{g:0.#}" : "";
                HeadFromBox.Text = $"{_scan[0].X:0}"; HeadToBox.Text = guess;
                RunFromBox.Text = guess;              RunToBox.Text = $"{_scan[^1].X:0}";
            }
            ResultLabel.Text = "Line density (m / V):";
        }
        else
        {
            Title = HeadingText.Text = "Compound Density from Measured Weight";
            SubText.Text = "Design: the weight is the finished line's, core included; the result is the compound " +
                           "for the chosen core. V from the drawn nodes.";
            RangeRadio.Visibility = Visibility.Collapsed;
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

    /// <summary>The weight the line already has, when it was taken on another stretch than the analysed one.</summary>
    private (string Text, double From, double To)? _oldWeight;

    /// <summary>Reopens on what is already there (Stefano 28/12/2026: change the weight without rewriting it):
    /// same kind of weighing, same stretches, same weights.</summary>
    private void Prefill(MeasuredLineData m)
    {
        static string N(double v, string f) => v.ToString(f, CultureInfo.InvariantCulture);
        double a = _scan[0].X, b = _scan[^1].X;
        var w = m.Weighings;
        if (w.Count == 2 && w[0].Piece == "Head")
        {
            TwoRadio.IsChecked = true;
            HeadFromBox.Text = N(Math.Max(a, w[0].FromCm), "0.#"); HeadToBox.Text = N(w[0].ToCm, "0.#");
            RunFromBox.Text = N(w[1].FromCm, "0.#");               RunToBox.Text = N(Math.Min(b, w[1].ToCm), "0.#");
            HeadWeightBox.Text = N(w[0].WeightG, "0.###");         RunWeightBox.Text = N(w[1].WeightG, "0.###");
            return;
        }
        if (w.Count == 1)
        {
            WeightBox.Text = N(w[0].WeightG, "0.###");
            if (w[0].Piece == "Stretch")
            {
                RangeRadio.IsChecked = true;
                RangeFromBox.Text = N(w[0].FromCm, "0.#"); RangeToBox.Text = N(w[0].ToCm, "0.#");
            }
            else if (Math.Abs(w[0].FromCm - a) > 0.5 || Math.Abs(w[0].ToCm - b) > 0.5)
                _oldWeight = (WeightBox.Text, w[0].FromCm, w[0].ToCm);
            return;
        }
        // No weighing on record (older file), one density: the mass it stands for.
        if (!m.IsTwoMaterials) WeightBox.Text = N(ScanVolume(a, b, out _, out _) * m.DensityGCm3, "0.##");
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
        RangePanel.Visibility = RangeRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        bool two = TwoRadio.IsChecked == true;
        TwoPanel.Visibility = two ? Visibility.Visible : Visibility.Collapsed;
        SinglePanel.Visibility = two ? Visibility.Collapsed : Visibility.Visible;
        Recalculate();
    }

    private void WeightBox_TextChanged(object sender, TextChangedEventArgs e) => Recalculate();
    private void RangeBox_TextChanged(object sender, TextChangedEventArgs e) => Recalculate();

    // ── Selection → stretches along the line ────────────────────────────────────────────────

    private IEnumerable<ProjectSegment> SelectedSegments()
    {
        if (WholeLineRadio?.IsChecked == true) return _segments;
        if (HeadRadio?.IsChecked == true) return _segments.Where(s => s.IsHead);
        if (RangeRadio?.IsChecked == true && TryRange(out double a, out double b))
            return _segments.Where(s => s.EndCm > a && s.StartCm < b);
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
        if (RangeRadio?.IsChecked == true)
        {
            if (TryRange(out double a, out double b)) r.Add((a, b));
        }
        else if (WholeLineRadio?.IsChecked == true && UseScan)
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

    private bool TryRange(out double a, out double b)
    {
        a = b = 0;
        return TryParsePositive(RangeFromBox?.Text, out a, allowZero: true)
            && TryParsePositive(RangeToBox?.Text, out b, allowZero: false)
            && b > a;
    }

    // ── Volumes ─────────────────────────────────────────────────────────────────────────────

    private static double AreaCm2(double dMm) => Math.PI / 4.0 * dMm * dMm / 100.0;

    /// <summary>Scan volume between a and b: trapezoids of the cross-section between consecutive
    /// valid points, clipped to [a, b]. Also returns the length the scan covers and its gaps.</summary>
    private double ScanVolume(double a, double b, out double coveredCm, out double gapCm)
    {
        double v = 0; coveredCm = 0; gapCm = 0;
        for (int i = 0; i + 1 < _scan.Count; i++)
        {
            var (x0, d0) = _scan[i];
            var (x1, d1) = _scan[i + 1];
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

    private bool TryTwo(List<string> warnings, out double rhoHead, out double rhoRun, out double headEnd, out double combined)
    {
        rhoHead = rhoRun = headEnd = combined = 0;
        HeadInfo.Text = RunInfo.Text = string.Empty;
        double ha = 0, hb = 0, ra = 0, rb = 0;
        bool headRange = TryParsePositive(HeadFromBox.Text, out ha, allowZero: true)
                      && TryParsePositive(HeadToBox.Text, out hb, allowZero: false) && hb > ha;
        bool runRange  = TryParsePositive(RunFromBox.Text, out ra, allowZero: true)
                      && TryParsePositive(RunToBox.Text, out rb, allowZero: false) && rb > ra;
        double vh = 0, vr = 0;
        if (headRange) { vh = PieceVolume("Head", ha, hb, warnings, out string i); HeadInfo.Text = i; }
        if (runRange)  { vr = PieceVolume("Running line", ra, rb, warnings, out string i); RunInfo.Text = i; }
        if (headRange && runRange && hb > ra + 1e-9)
        {
            warnings.Add("The head stretch must end before the running line stretch starts (head first, from the tip).");
            return false;
        }
        bool mh = TryParsePositive(HeadWeightBox.Text, out double wh, allowZero: false);
        bool mr = TryParsePositive(RunWeightBox.Text, out double wr, allowZero: false);
        if (!(headRange && runRange && mh && mr && vh > 0 && vr > 0)) return false;
        rhoHead = wh / vh; rhoRun = wr / vr; headEnd = hb;
        combined = (wh + wr) / (vh + vr);
        HeadInfo.Text += $" · ρ {rhoHead:0.000}";
        RunInfo.Text  += $" · ρ {rhoRun:0.000}";
        if (Math.Abs(rhoHead - rhoRun) <= MergeThreshold)
            warnings.Add($"The two densities differ by {Math.Abs(rhoHead - rhoRun):0.000} g/cm³ (≤ {MergeThreshold:0.00}): " +
                         $"the app treats them as one material, ρ = (m₁ + m₂)/(V₁ + V₂) = {combined:0.00} g/cm³.");
        return true;
    }

    private void Recalculate()
    {
        if (VolumeDisplay is null) return;
        if (TwoRadio?.IsChecked == true)
        {
            var w2 = new List<string>();
            bool ok = TryTwo(w2, out double rh, out double rr, out _, out _);
            TwoDisplay.Text = ok ? $"{rh:0.00} / {rr:0.00}" : "—";
            TwoWarning.Text = string.Join("\n", w2);
            TwoWarning.Visibility = w2.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            ApplyBtn.IsEnabled = ok;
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
            if (_oldWeight is { } old && WholeLineRadio.IsChecked == true && WeightBox.Text.Trim() == old.Text)
                warnings.Add($"This weight was taken on {old.From:0}–{old.To:0} cm, now the line analysed is {_scan[0].X:0}–{_scan[^1].X:0} cm: " +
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
            if (!TryTwo(new List<string>(), out double rh, out double rr, out double end, out double comb)) return;
            TryParsePositive(HeadFromBox.Text, out double ha, true); TryParsePositive(HeadToBox.Text, out double hb, false);
            TryParsePositive(RunFromBox.Text, out double ra, true);  TryParsePositive(RunToBox.Text, out double rb, false);
            TryParsePositive(HeadWeightBox.Text, out double wh, false); TryParsePositive(RunWeightBox.Text, out double wr, false);
            Weighings = new()
            {
                new() { Piece = "Head", FromCm = ha, ToCm = hb, WeightG = wh, VolumeCm3 = ScanVolume(ha, hb, out _, out _), NodesVsScanPct = NodesVsScanPct(ha, hb) },
                new() { Piece = "Running line", FromCm = ra, ToCm = rb, WeightG = wr, VolumeCm3 = ScanVolume(ra, rb, out _, out _), NodesVsScanPct = NodesVsScanPct(ra, rb) },
            };
            IsTwoMaterials = true;
            HeadDensity = rh; RunningDensity = rr; HeadEndCm = end; CombinedDensity = comb;
            ResultDensity = rr;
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
                Piece = IsWholeLineScope ? "Whole line" : "Stretch", FromCm = r.A, ToCm = r.B,
                WeightG = weightG, VolumeCm3 = ScanVolume(r.A, r.B, out _, out _), NodesVsScanPct = NodesVsScanPct(r.A, r.B),
            }).ToList();
        DialogResult     = true;
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
