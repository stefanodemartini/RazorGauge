using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using Microsoft.Win32;
using ScottPlot;
using MessageBox = System.Windows.MessageBox;
using ScottColor = ScottPlot.Color;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// EXISTING LINE (21/12/2026, Stefano: "scan = existing line, design = project"). The scan view
/// shows the measured line's "photograph": the profile from the scan, the density from the scale
/// (whole line incl. core, homogeneous body: one material, or head + running line weighed apart)
/// and the theoretical sink speed (local per point, rigid body per stretch). All of it lives in
/// <see cref="MeasuredLineData"/>, independent of the design (Design Mode) in the same file: the
/// design keeps its own compound, core, nozzles and zones. The only link is the explicit bridge
/// "From existing line…" in the design (see FromMeasuredLine_Click), used to copy a line.
/// </summary>
public partial class MainWindow
{
    private MeasuredLineData? _measuredLine;
    private MeasuredLineAnalysis.Result? _measuredResult;
    private DispatcherTimer? _measuredRefreshTimer;

    /// <summary>The scan points that are the line: without the ends left out of the analysis.</summary>
    private List<(double X, double D)> ScanForMeasure()
        => WholeScan().Where(p => _measuredLine?.InRange(p.X) ?? true).ToList();

    private List<(double X, double D)> WholeScan()
        => _vm.Points.Where(p => p.FilteredY > 0).Select(p => (p.X, p.FilteredY)).ToList();

    /// <summary>Recompute the photograph (cheap enough on demand; debounced while a scan is coming in).</summary>
    private void QueueMeasuredRefresh()
    {
        if (_measuredLine is not { HasDensity: true })
        {
            if (!_vm.ScanReceiving) UpdateRangeUi();
            else if (AnalysisRangeInfo != null) ShowRangeInfo(_measuredLine is { HasRange: true }, null);
            return;
        }
        _measuredRefreshTimer ??= new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background,
            (_, _) => { _measuredRefreshTimer!.Stop(); RefreshMeasuredLine(); }, Dispatcher);
        _measuredRefreshTimer.Stop();
        _measuredRefreshTimer.Start();
    }

    private void RefreshMeasuredLine()
    {
        _measuredResult = MeasuredLineAnalysis.Compute(WholeScan(), _measuredLine, _waterIsSalt, _waterTempC);

        MeasuredHeadEndBox.Text = _measuredLine?.HeadEndCm is double he ? he.ToString("0.#", CultureInfo.InvariantCulture) : "";
        // Two densities with no weighing on record (imported): nothing to recompute them from.
        bool locked = _measuredLine is { IsTwoMaterials: true, IsWeighedInTwo: false };
        MeasuredHeadEndBox.IsReadOnly = locked;
        MeasuredHeadEndBox.Opacity = locked ? 0.6 : 1.0;

        UpdateRangeUi();
        BuildMeasuredFields();
        var res = _measuredResult;
        MeasuredDensityHighlight.Text = _measuredLine is { HasDensity: true } ? MeasuredLineAnalysis.DensityText(_measuredLine) : "—";
        MeasuredSinkHighlight.Text = res is null ? "—" : MeasuredLineAnalysis.SinkSummaryText(res);
        MeasuredSinkHighlightTitle.Text = res is null ? "THEORETICAL SINK SPEED"
            : $"SINK SPEED — {(res.IsSalt ? "salt" : "fresh")} {res.TempC:0.#} °C";
        MeasuredAftmaHighlight.Text = res is { AfftaLw: > 0 } ? $"#{res.AfftaLw}" : "—";
        MeasuredAftmaDetail.Text = AftmaDetailText(res);
        DrawMeasuredSinkMap();
        if (!_designMode) RefreshPlot();   // head boundary on the scan chart
    }

    /// <summary>AFTMA tile detail: grains of the first 30 ft, the class's nominal weight, the declared weight.</summary>
    private string AftmaDetailText(MeasuredLineAnalysis.Result? r)
    {
        var parts = new List<string>();
        if (r is { AfftaLw: > 0 })
        {
            double nominal = LineWeightFamilyCalc.Targets.First(t => t.Lw == r.AfftaLw).Gr;
            parts.Add($"{r.Grains30Ft:0.0} gr in 30 ft");
            parts.Add($"nominal {nominal:0} gr ({r.Grains30Ft - nominal:+0.0;-0.0;0.0})");
            if (!r.Covers30Ft) parts.Add("scan < 30 ft");
        }
        if (_archiveLine?.DeclaredGrains is double dg && dg > 0) parts.Add($"declared {dg:0} gr");
        return string.Join("\n", parts);
    }

    /// <summary>
    /// The fields of the existing line (Stefano 23/12/2026: "evidenziare meglio i campi"): sections with
    /// labelled boxes instead of one block of monospace text. Empty states go in MeasuredSummaryText.
    /// </summary>
    private void BuildMeasuredFields()
    {
        MeasuredFieldsPanel.Children.Clear();
        int nScan = _vm.Points.Count(p => p.FilteredY > 0);
        string? empty = nScan < 2
            ? "No scan yet. Scan the line (or open a file with a scan), then ⚖ From weight."
            : _measuredLine is not { HasDensity: true }
                ? $"Scan: {nScan} points.\n\nNo density yet: weigh the line and press ⚖ From weight " +
                  "(whole line; or write where the head ends, then weigh head and running line separately)."
                : _measuredResult is null ? "Cannot compute the photograph." : null;
        MeasuredSummaryText.Text = empty ?? "";
        MeasuredSummaryText.Visibility = empty is null ? Visibility.Collapsed : Visibility.Visible;
        if (empty is not null) return;

        var r = _measuredResult!;
        var m = _measuredLine!;
        string ips(double v) => MeasuredLineAnalysis.SinkText(v);   // negative → "floating"
        bool head = r.HeadEndCm is not null;

        // PROFILE
        double dMin = r.DiamsMm.Min(), dMax = r.DiamsMm.Max();
        var prof = AddFieldSection("PROFILE (scan)", "#2BB3C0");
        AddField(prof, "Length", $"{r.LengthCm / 100.0:0.00} m");
        if (r.IsPartOfScan) AddField(prof, "Analysed", $"{r.StartCm:0.#}–{r.EndCm:0.#} cm");
        AddField(prof, "Ø min – max", $"{dMin:0.00} – {dMax:0.00} mm");
        AddField(prof, "Volume", $"{r.VolumeCm3:0.000} cm³");
        AddField(prof, "Centre of mass", $"{r.ComCm:0} cm ({100.0 * (r.ComCm - r.StartCm) / r.LengthCm:0.0} %)");
        if (head) AddField(prof, "Head ends at", $"{r.HeadEndCm:0} cm");

        // MASS
        var mass = AddFieldSection("MASS", "#5CC06A");
        AddField(mass, "Whole line", $"{r.MassG:0.00} g · {r.MassG * LineWeightFamilyCalc.GramsToGrains:0} gr");
        AddField(mass, "First 30 ft", $"{r.Grains30Ft:0.0} gr" + (r.Covers30Ft ? "" : " *"));
        if (head)
        {
            AddField(mass, "Head", $"{r.HeadMassG:0.00} g · {r.HeadMassG * LineWeightFamilyCalc.GramsToGrains:0} gr");
            AddField(mass, "Running line", $"{r.RunningMassG:0.00} g");
        }

        // DENSITY
        var dens = AddFieldSection("DENSITY (whole line, core included)", "#F0A030");
        if (m.IsTwoMaterials)
        {
            AddField(dens, $"Head {r.StartCm:0}–{m.HeadEndCm:0} cm", $"{m.HeadDensityGCm3:0.000} g/cm³");
            AddField(dens, $"Running {m.HeadEndCm:0}–{r.EndCm:0} cm", $"{m.RunningDensityGCm3:0.000} g/cm³");
        }
        else
            AddField(dens, $"Line {r.StartCm:0}–{r.EndCm:0} cm", $"{m.DensityGCm3:0.000} g/cm³");
        foreach (var w in m.Weighings)
            AddField(dens, $"Weighed {w.Piece} {w.FromCm:0}–{w.ToCm:0} cm",
                $"{w.WeightG:0.00} g / {w.VolumeCm3:0.000} cm³" +
                (w.NodesVsScanPct is double p ? $" · nodes {p:+0.00;-0.00;0.00} %" : ""), wide: true);

        // SINK SPEED
        var sink = AddFieldSection($"SINK SPEED (theoretical, {(r.IsSalt ? "salt" : "fresh")} water {r.TempC:0.#} °C)", "#4DA3FF");
        AddField(sink, "Whole line (rigid)", ips(r.WholeSinkIns));
        if (head)
        {
            AddField(sink, "Head (rigid)", ips(r.HeadSinkIns));
            AddField(sink, "Running (rigid)", ips(r.RunningSinkIns));
        }
        AddField(sink, "Local range", MeasuredLineAnalysis.LocalRangeText(r));

        var foot = new List<string>();
        if (!r.Covers30Ft) foot.Add("* scan shorter than 30 ft: whole scan");
        if (m.MeasuredAt is DateTime t) foot.Add($"Measured {t.ToLocalTime():dd/MM/yyyy HH:mm}");
        if (foot.Count > 0)
            MeasuredFieldsPanel.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = string.Join("   ·   ", foot), FontSize = 10, Margin = new Thickness(2, 4, 0, 2),
                Foreground = (System.Windows.Media.Brush)FindResource("TextMuted"),
            });
    }

    private System.Windows.Controls.WrapPanel AddFieldSection(string title, string color)
    {
        var brush = (System.Windows.Media.SolidColorBrush)new System.Windows.Media.BrushConverter().ConvertFromString(color)!;
        MeasuredFieldsPanel.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = title, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = brush,
            Margin = new Thickness(2, MeasuredFieldsPanel.Children.Count == 0 ? 0 : 6, 0, 2),
        });
        var wrap = new System.Windows.Controls.WrapPanel { Tag = brush };
        MeasuredFieldsPanel.Children.Add(wrap);
        return wrap;
    }

    /// <summary>One labelled box: small muted label above a bold value. Wide = the whole row.</summary>
    private void AddField(System.Windows.Controls.WrapPanel section, string label, string value, bool wide = false)
    {
        var accent = (System.Windows.Media.SolidColorBrush)section.Tag;
        var box = new System.Windows.Controls.Border
        {
            Width = wide ? 496 : 121,
            Margin = new Thickness(0, 0, 4, 4),
            Padding = new Thickness(7, 3, 7, 4),
            CornerRadius = new CornerRadius(4),
            Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1E, 0x22, 0x2E)),
            BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(0x70, accent.Color.R, accent.Color.G, accent.Color.B)),
            BorderThickness = new Thickness(2, 0, 0, 0),
            Child = new System.Windows.Controls.StackPanel
            {
                Children =
                {
                    new System.Windows.Controls.TextBlock
                    {
                        Text = label, FontSize = 10, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = label,
                        Foreground = (System.Windows.Media.Brush)FindResource("TextMuted"),
                    },
                    new System.Windows.Controls.TextBlock
                    {
                        Text = value, FontSize = 13, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
                        Foreground = (System.Windows.Media.Brush)FindResource("TextPrimary"),
                    },
                },
            },
        };
        section.Children.Add(box);
    }

    /// <summary>The design's coloured Sink Map on the measured profile (grey = floating), above the speed chart.</summary>
    private void DrawMeasuredSinkMap()
    {
        var plot = MeasuredSinkMapPlot.Plot;
        plot.Clear();
        var r = _measuredResult;
        if (r is null) plot.Title("Sink map — no density yet");
        else
        {
            SinkMapRenderer.DrawMeasured(plot, r, 11);
            plot.Title($"Sink map — theoretical local sink speed, {(r.IsSalt ? "salt" : "fresh")} {r.TempC:0.#} °C (blue = slow, red = fast) — mouse: value");
            plot.YLabel("Ø/2 (mm)");
            plot.XLabel("Position from the tip (cm)");
        }
        _sinkMapCursor = null;
        if (r is not null)
        {
            _sinkMapCursor = plot.Add.VerticalLine(r.StartCm);
            _sinkMapCursor.Color = ScottPlot.Colors.White.WithAlpha(0.8f);
            _sinkMapCursor.LineWidth = 1;
            _sinkMapCursor.IsVisible = false;
        }
        MeasuredSinkMapPlot.Refresh();
    }

    private ScottPlot.Plottables.VerticalLine? _sinkMapCursor;

    /// <summary>Mouse on the Sink Map: position, Ø and theoretical local sink speed of the nearest scan point.</summary>
    private void MeasuredSinkMap_MouseMove(object sender, MouseEventArgs e)
    {
        var r = _measuredResult;
        if (r is null || r.Xs.Length == 0) { MeasuredSinkMap_MouseLeave(sender, e); return; }
        var pos = e.GetPosition(MeasuredSinkMapPlot);
        float sc = MeasuredSinkMapPlot.DisplayScale;
        double x = MeasuredSinkMapPlot.Plot.GetCoordinates(new Pixel((float)pos.X * sc, (float)pos.Y * sc)).X;
        if (x < r.StartCm || x > r.EndCm) { MeasuredSinkMap_MouseLeave(sender, e); return; }
        int k = Array.BinarySearch(r.Xs, x);
        if (k < 0)
        {
            k = ~k;
            if (k >= r.Xs.Length || (k > 0 && x - r.Xs[k - 1] < r.Xs[k] - x)) k--;
        }
        k = Math.Clamp(k, 0, r.Xs.Length - 1);
        SinkMapReadoutText.Text = $"{r.Xs[k]:0} cm   ·   Ø {r.DiamsMm[k]:0.00} mm   ·   {MeasuredLineAnalysis.SinkText(r.LocalSinkIns[k])}";
        SinkMapReadout.Visibility = Visibility.Visible;
        if (_sinkMapCursor is not null)
        {
            _sinkMapCursor.X = r.Xs[k];
            _sinkMapCursor.IsVisible = true;
            MeasuredSinkMapPlot.Refresh();
        }
    }

    private void MeasuredSinkMap_MouseLeave(object sender, MouseEventArgs e)
    {
        SinkMapReadout.Visibility = Visibility.Collapsed;
        if (_sinkMapCursor is { IsVisible: true })
        {
            _sinkMapCursor.IsVisible = false;
            MeasuredSinkMapPlot.Refresh();
        }
    }

    /// <summary>Head boundary of the measured line on the scan chart (scan view only).</summary>
    private void DrawMeasuredHeadBoundary(Plot plot)
    {
        if (_designMode || _measuredLine?.HeadEndCm is not double he) return;
        var v = plot.Add.VerticalLine(he);
        v.Color = new ScottColor(0xE0, 0x8A, 0x00).WithAlpha(0.9f);
        v.LinePattern = LinePattern.Dashed;
        v.LineWidth = 1.5f;
        v.Text = _measuredLine.IsTwoMaterials
            ? $"head {_measuredLine.HeadDensityGCm3:0.000} | running {_measuredLine.RunningDensityGCm3:0.000} g/cm³"
            : "head end";
        v.LabelFontSize = 11;
        v.LabelBackgroundColor = new ScottColor(0xE0, 0x8A, 0x00);
    }

    private void MeasuredFromWeight_Click(object sender, RoutedEventArgs e)
    {
        var scan = ScanForMeasure();
        if (scan.Count < 2)
        {
            UiStatus = "No scan — scan the line or open a file with a scan first";
            return;
        }
        var segs = ProjectSegments.OrderBy(s => s.StartCm).ToList();   // only the nodes check
        var dlg = new WeightToDensityDialog(segs, scan, existingLine: true, headEnd: _measuredLine?.HeadEndCm, previous: _measuredLine)
            { Owner = Window.GetWindow(this) };
        try { if (dlg.ShowDialog() != true) return; }
        finally { dlg.Close(); }

        var range = (From: _measuredLine?.RangeFromCm, To: _measuredLine?.RangeToCm);   // survives a new weighing
        double? headEnd = _measuredLine?.HeadEndCm;
        _measuredLine = new MeasuredLineData();
        if (dlg.IsTwoMaterials)
        {
            _measuredLine.SetFromTwoWeighings(dlg.Weighings);
            UiStatus = TwoWeighingsText(_measuredLine);
        }
        else
        {
            _measuredLine.DensityGCm3 = dlg.ResultDensity;
            _measuredLine.HeadEndCm = headEnd;
            _measuredLine.Weighings = dlg.Weighings;
            UiStatus = $"Existing line: ρ {dlg.ResultDensity:0.000} g/cm³ (whole line, core included) — V {dlg.UsedVolumeCm3:0.000} cm³ from the scan";
        }
        _measuredLine.RangeFromCm = range.From;
        _measuredLine.RangeToCm = range.To;
        _measuredLine.MeasuredAt = DateTime.UtcNow;
        MarkDirty();
        RefreshMeasuredLine();
    }

    private static string TwoWeighingsText(MeasuredLineData m)
    {
        double h = m.Weighings[0].WeightG / m.Weighings[0].VolumeCm3, r = m.Weighings[1].WeightG / m.Weighings[1].VolumeCm3;
        return m.IsTwoMaterials
            ? $"Existing line: head ρ {h:0.000} (to {m.HeadEndCm:0.#} cm) · running line ρ {r:0.000} g/cm³"
            : $"Existing line: head {h:0.000} and running {r:0.000} differ by ≤ {MeasuredLineData.MergeThreshold:0.00} — one material ρ {m.DensityGCm3:0.000} g/cm³";
    }

    private void MeasuredHeadEndBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        ApplyMeasuredHeadEnd();
        e.Handled = true;
    }

    private void MeasuredHeadEndBox_LostFocus(object sender, RoutedEventArgs e) => ApplyMeasuredHeadEnd();

    /// <summary>The only place where the head end is set (Stefano 31/12/2026), before or after the weighing.
    /// Pieces weighed separately were cut there: same weights, new volumes, new densities.</summary>
    private void ApplyMeasuredHeadEnd()
    {
        if (MeasuredHeadEndBox.IsReadOnly) return;
        void Refuse(string why) { UiStatus = why; MeasuredHeadEndBox.Text = _measuredLine?.HeadEndCm?.ToString("0.#", CultureInfo.InvariantCulture) ?? ""; }

        string t = MeasuredHeadEndBox.Text.Trim().Replace(',', '.');
        double? old = _measuredLine?.HeadEndCm, v = null;
        if (t.Length > 0)
        {
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double x) || !double.IsFinite(x) || x <= 0)
            {
                Refuse("Head end: a position in cm, or empty for no head");
                return;
            }
            v = x;
        }
        // The box shows one decimal: an untouched one must not move the boundary.
        if (v is null && old is null || v is double n && old is double o && Math.Abs(n - o) < 0.051) return;
        if (v is double p && AnalysisExtent() is { } ext && (p <= ext.A || p >= ext.B))
        {
            Refuse($"Head end: it must fall inside the line analysed ({ext.A:0.#}–{ext.B:0.#} cm)");
            return;
        }

        if (_measuredLine is { IsWeighedInTwo: true } m && v is double end)
        {
            var (head, run) = (m.Weighings[0], m.Weighings[1]);
            var scan = WholeScan().OrderBy(q => q.X).ToList();
            double vh = WeightToDensityDialog.ScanVolume(scan, head.FromCm, end, out _, out _);
            double vr = WeightToDensityDialog.ScanVolume(scan, end, run.ToCm, out _, out _);
            if (vh <= 0 || vr <= 0) { Refuse("Head end: outside the pieces that were weighed"); return; }
            m.SetFromTwoWeighings(new()
            {
                new() { Piece = head.Piece, FromCm = head.FromCm, ToCm = end, WeightG = head.WeightG, VolumeCm3 = vh },
                new() { Piece = run.Piece, FromCm = end, ToCm = run.ToCm, WeightG = run.WeightG, VolumeCm3 = vr },
            });
            UiStatus = TwoWeighingsText(m) + ", recomputed";
        }
        else if (v is null && _measuredLine is { IsTwoMaterials: true })
        {
            Refuse("Two materials: the head end is where they meet. Weigh the line whole to have a single one");
            return;
        }
        else
        {
            _measuredLine ??= new MeasuredLineData();
            _measuredLine.HeadEndCm = v;
            if (!_measuredLine.HasData) _measuredLine = null;
        }
        MarkDirty();
        RefreshMeasuredLine();
    }

    private void MeasuredClear_Click(object sender, RoutedEventArgs e)
    {
        if (_measuredLine is null) return;
        if (MessageBox.Show("Forget the measured densities and weighings of the existing line?\n\nThe scan stays; the design is not touched.",
                "Existing line", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
        var kept = new MeasuredLineData   // the ends and the head end belong to the scan, not to the scale
            { RangeFromCm = _measuredLine.RangeFromCm, RangeToCm = _measuredLine.RangeToCm, HeadEndCm = _measuredLine.HeadEndCm };
        _measuredLine = kept.HasData ? kept : null;
        MarkDirty();
        RefreshMeasuredLine();
        UiStatus = "Existing line: measured densities cleared";
    }

    private void MeasuredPdf_Click(object sender, RoutedEventArgs e)
    {
        if (_measuredResult is null || _measuredLine is null)
        {
            UiStatus = "Nothing to export yet — scan the line and set its density with ⚖ From weight";
            return;
        }
        var dlg = new SaveFileDialog
        {
            Filter = "PDF|*.pdf",
            FileName = $"{(string.IsNullOrWhiteSpace(_projectName) ? "Existing line" : _projectName)}_analysis.pdf",
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            ExistingLinePdfExporter.Export(dlg.FileName, _projectName, _measuredLine, _measuredResult);
            UiStatus = $"Analysis PDF saved: {Path.GetFileName(dlg.FileName)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"PDF export failed:\n{ex.Message}", "Analysis PDF", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// This line as a piece of a prototype (Stefano, 30/12/2026): added to the Prototype window, after the
    /// pieces already there. The whole scan goes, already cut to the analysis' start and end, so a cut
    /// can still be taken back there. A copy: neither the analysis nor the archive changes.
    /// </summary>
    private void ExportToPrototype_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.ScanReceiving || AnalysisExtent() is null) { UiStatus = "No finished scan to export"; return; }
        string name = string.IsNullOrWhiteSpace(_projectName) ? "Scanned line" : _projectName.Trim();
        // Head and running line of two materials stay one piece, each with its own density.
        var piece = PieceLibrary.FromScan(_vm.Points, name, _measuredLine);
        if (piece is null) { UiStatus = "The scan is too short to be a piece of a prototype"; return; }

        ShowPrototypeWindow();
        _prototypeWindow!.AddPiece(piece);
        UiStatus = $"{name} added to the prototype";
    }

    // ── Bridge to the design: copy an existing line ─────────────────────────────────────────

    /// <summary>Measured mass over [a, b]: the scan's cross-section × the measured density.</summary>
    private double MeasuredMassG(List<(double X, double D)> scan, double a, double b)
    {
        double m = 0;
        for (int i = 0; i + 1 < scan.Count; i++)
        {
            var (x0, d0) = scan[i]; var (x1, d1) = scan[i + 1];
            double lo = Math.Max(x0, a), hi = Math.Min(x1, b);
            if (hi <= lo || x1 <= x0) continue;
            double A(double x) { double d = d0 + (d1 - d0) * (x - x0) / (x1 - x0); return Math.PI / 4.0 * d * d / 100.0; }
            double mid = (lo + hi) / 2.0;
            m += (A(lo) + A(hi)) / 2.0 * (hi - lo) * _measuredLine!.DensityAt(mid);
        }
        return m;
    }

    /// <summary>Design (nodes) volume and core volume over [a, b], cm³, in 0.5 cm slices.</summary>
    private (double V, double Vcore) DesignVolumes(double a, double b, CoreModel? core)
    {
        double v = 0, vc = 0;
        double acore = core is CoreModel c ? Math.PI / 4.0 * c.DiameterMm * c.DiameterMm / 100.0 : 0;
        foreach (var s in ProjectSegments)
        {
            double lo = Math.Max(s.StartCm, a), hi = Math.Min(s.EndCm, b);
            if (hi <= lo || s.LengthCm <= 0) continue;
            int n = Math.Max(1, (int)Math.Ceiling((hi - lo) / 0.5));
            double dl = (hi - lo) / n;
            for (int i = 0; i < n; i++)
            {
                double x = lo + (i + 0.5) * dl;
                double d = s.StartDiameterMm + (s.EndDiameterMm - s.StartDiameterMm) * (x - s.StartCm) / s.LengthCm;
                double area = Math.PI / 4.0 * d * d / 100.0;
                v += area * dl;
                vc += Math.Min(acore, area) * dl;
            }
        }
        return (v, vc);
    }

    /// <summary>
    /// "Copy an existing line" (Stefano 21/12/2026: the bridge is needed, the two stay independent).
    /// Turns the measured density (whole line incl. core, from the scan view) into this design's
    /// compound for its own core, keeping the MEASURED MASS over the stretch where both the scan and
    /// the nodes exist: compound = (m − ρ_core·V_core) / (V − V_core), V from the nodes. Two materials:
    /// running line → M1, head → a zone on M2 from the start of the line, diameters as drawn (the
    /// nodes copy the geometry). The measured line itself is not touched.
    /// </summary>
    private void FromMeasuredLine_Click(object sender, RoutedEventArgs e)
    {
        if (_measuredLine is not { HasDensity: true })
        {
            UiStatus = "The reference line was not weighed: weigh it in its analysis, then choose it again";
            return;
        }
        var scan = ScanForMeasure();
        if (scan.Count < 2 || ProjectSegments.Count == 0)
        {
            UiStatus = "Needs the reference line and the design nodes (Reference ▾ → Trace its tapers)";
            return;
        }
        double nodeStart = ProjectSegments.Min(s => s.StartCm), nodeEnd = ProjectSegments.Max(s => s.EndCm);
        double lo = Math.Max(nodeStart, scan[0].X), hi = Math.Min(nodeEnd, scan[^1].X);
        if (hi - lo < 1)
        {
            UiStatus = "The design nodes and the scan do not overlap";
            return;
        }
        var core = LineCore.Current;

        (double Compound, double Mass, double V, double LineRho) Solve(double a, double b)
        {
            double m = MeasuredMassG(scan, a, b);
            var (v, vc) = DesignVolumes(a, b, core);
            double c = core is CoreModel k && v - vc > 1e-9 ? (m - k.DensityGCm3 * vc) / (v - vc) : (v > 0 ? m / v : double.NaN);
            return (c, m, v, v > 0 ? m / v : double.NaN);
        }

        var sb = new StringBuilder();
        sb.AppendLine("Copy the measured line's density into this design as compound,");
        sb.AppendLine(core is CoreModel cm ? $"for the design's core Ø {cm.DiameterMm:0.00} mm, ρ {cm.DensityGCm3:0.000} g/cm³," : "with no core in the design (compound = line),");
        sb.AppendLine($"keeping the measured mass over {lo:0}–{hi:0} cm (where scan and nodes overlap).\n");
        string Check(double c) => c < SinkingSpeedCalc.RhoFloor || c > SinkingSpeedCalc.RhoCeiling
            ? $"   ⚠ outside {SinkingSpeedCalc.RhoFloor:0.00}–{SinkingSpeedCalc.RhoCeiling:0.00}" : "";

        double cSingle = double.NaN, cHead = double.NaN, cRun = double.NaN, he = 0;
        if (_measuredLine.IsTwoMaterials)
        {
            he = Math.Clamp(_measuredLine.HeadEndCm!.Value, lo, hi);
            var h = Solve(lo, he); var r = Solve(he, hi);
            cHead = h.Compound; cRun = r.Compound;
            sb.AppendLine($"Head ({lo:0}–{he:0} cm): line ρ {_measuredLine.HeadDensityGCm3:0.000} → compound {cHead:0.000} g/cm³ (mass {h.Mass:0.00} g){Check(cHead)}");
            sb.AppendLine($"Running line ({he:0}–{hi:0} cm): line ρ {_measuredLine.RunningDensityGCm3:0.000} → compound {cRun:0.000} g/cm³ (mass {r.Mass:0.00} g){Check(cRun)}");
            sb.AppendLine("\nRunning line → M1; head → zone on M2 from the start of the line (diameters as drawn).");
            if (NozzleZones.Count > 0) sb.AppendLine($"The design's {NozzleZones.Count} zone(s) will be replaced.");
        }
        else
        {
            var s1 = Solve(lo, hi);
            cSingle = s1.Compound;
            sb.AppendLine($"Line: ρ {_measuredLine.DensityGCm3:0.000} → compound {cSingle:0.000} g/cm³ (mass {s1.Mass:0.00} g){Check(cSingle)}");
        }
        var (vs, vn) = (ScanVolumeOver(scan, lo, hi), DesignVolumes(lo, hi, null).V);
        if (vs > 0)
        {
            double pct = 100.0 * (vn - vs) / vs;
            sb.AppendLine($"\nNodes vs scan volume: {pct:+0.00;-0.00;0.00} %" +
                          (Math.Abs(pct) > 2 ? " — the nodes do not follow the scan: the compound absorbs the difference." : ""));
        }
        sb.AppendLine("\nApply?");
        if (MessageBox.Show(sb.ToString(), "From existing line", MessageBoxButton.OKCancel, MessageBoxImage.Question)
            != MessageBoxResult.OK) return;
        ApplyMeasuredBridge(cSingle, cHead, cRun, he, nodeStart);
    }

    private void ApplyMeasuredBridge(double cSingle, double cHead, double cRun, double he, double nodeStart)
    {
        PushUndo();
        if (_measuredLine.IsTwoMaterials)
        {
            NozzleZones.Clear();
            _sharedDensity = Math.Round(cRun, 4);
            OnPropertyChanged(nameof(SharedDensity));
            ApplySharedDensity();
            var head = Nozzles[1];
            head.DensityGCm3 = Math.Round(cHead, 4);
            head.Label = "Head";
            _lastZoneAdaptChoice = false;   // the nodes copy the measured geometry: keep the diameters
            NozzleZones.Add(new NozzleZoneVm(Nozzles) { StartCm = nodeStart, EndCm = Math.Round(he, 1), NozzleIndex = 1 });
            MaybeApplyZoneDensityChange(forcePrompt: false);
            UpdateNozzleBadge();
            RefreshVisibleNozzles();
        }
        else
        {
            _sharedDensity = Math.Round(cSingle, 4);
            OnPropertyChanged(nameof(SharedDensity));
            ApplySharedDensity();
        }
        TriggerCompRecompute();
        RefreshPlot();
        MarkDirty();
        string msg = _measuredLine.IsTwoMaterials
            ? $"From existing line: head compound {cHead:0.000}, running line compound {cRun:0.000} g/cm³ (measured mass kept)"
            : $"From existing line: compound {cSingle:0.000} g/cm³ (measured mass kept)";
        Dispatcher.InvokeAsync(() => UiStatus = msg, DispatcherPriority.ContextIdle);
    }

    private static double ScanVolumeOver(List<(double X, double D)> scan, double a, double b)
    {
        double v = 0;
        for (int i = 0; i + 1 < scan.Count; i++)
        {
            var (x0, d0) = scan[i]; var (x1, d1) = scan[i + 1];
            double lo = Math.Max(x0, a), hi = Math.Min(x1, b);
            if (hi <= lo || x1 <= x0) continue;
            double A(double x) { double d = d0 + (d1 - d0) * (x - x0) / (x1 - x0); return Math.PI / 4.0 * d * d / 100.0; }
            v += (A(lo) + A(hi)) / 2.0 * (hi - lo);
        }
        return v;
    }
}
