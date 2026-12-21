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

    private List<(double X, double D)> ScanForMeasure()
        => _vm.Points.Where(p => p.FilteredY > 0).Select(p => (p.X, p.FilteredY)).ToList();

    /// <summary>Recompute the photograph (cheap enough on demand; debounced while a scan is coming in).</summary>
    private void QueueMeasuredRefresh()
    {
        if (_measuredLine is not { HasDensity: true }) return;
        _measuredRefreshTimer ??= new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background,
            (_, _) => { _measuredRefreshTimer!.Stop(); RefreshMeasuredLine(); }, Dispatcher);
        _measuredRefreshTimer.Stop();
        _measuredRefreshTimer.Start();
    }

    private void RefreshMeasuredLine()
    {
        _measuredResult = MeasuredLineAnalysis.Compute(ScanForMeasure(), _measuredLine, _waterIsSalt, _waterTempC);

        MeasuredHeadEndBox.Text = _measuredLine?.HeadEndCm is double he ? he.ToString("0.#", CultureInfo.InvariantCulture) : "";
        bool two = _measuredLine?.IsTwoMaterials == true;
        MeasuredHeadEndBox.IsReadOnly = two;
        MeasuredHeadEndBox.Opacity = two ? 0.6 : 1.0;

        MeasuredSummaryText.Text = BuildMeasuredSummary();
        DrawLocalSinkPlot();
        if (!_designMode) RefreshPlot();   // head boundary on the scan chart
    }

    private string BuildMeasuredSummary()
    {
        var sb = new StringBuilder();
        int nScan = _vm.Points.Count(p => p.FilteredY > 0);
        if (nScan < 2)
            return "No scan yet. Scan the line (or open a file with a scan), then ⚖ From weight.";
        if (_measuredLine is not { HasDensity: true })
            return $"Scan: {nScan} points.\n\nNo density yet: weigh the line and press ⚖ From weight " +
                   "(whole line, or head and running line weighed separately).";
        var r = _measuredResult;
        if (r is null) return "Cannot compute the photograph.";
        var m = _measuredLine;
        string ips(double v) => double.IsNaN(v) ? "—" : $"{v:0.00} ips";

        sb.AppendLine("DENSITY  (whole line, core included — homogeneous body)");
        if (m.IsTwoMaterials)
        {
            sb.AppendLine($"  Head          {r.StartCm,6:0}–{m.HeadEndCm,6:0} cm   ρ {m.HeadDensityGCm3:0.000} g/cm³");
            sb.AppendLine($"  Running line  {m.HeadEndCm,6:0}–{r.EndCm,6:0} cm   ρ {m.RunningDensityGCm3:0.000} g/cm³");
        }
        else
            sb.AppendLine($"  Line          {r.StartCm,6:0}–{r.EndCm,6:0} cm   ρ {m.DensityGCm3:0.000} g/cm³");
        foreach (var w in m.Weighings)
            sb.AppendLine($"    weighed {w.Piece,-13} {w.FromCm:0}–{w.ToCm:0} cm: {w.WeightG:0.00} g / {w.VolumeCm3:0.000} cm³ (scan)" +
                          (w.NodesVsScanPct is double p ? $" · nodes {p:+0.00;-0.00;0.00} %" : ""));
        sb.AppendLine();
        double dMin = r.DiamsMm.Min(), dMax = r.DiamsMm.Max();
        sb.AppendLine($"PROFILE (scan)  {r.LengthCm / 100.0:0.00} m · Ø {dMin:0.00}–{dMax:0.00} mm · V {r.VolumeCm3:0.000} cm³");
        sb.AppendLine($"MASS  total {r.MassG:0.00} g ({r.MassG * LineWeightFamilyCalc.GramsToGrains:0} gr)" +
                      (r.HeadEndCm is not null ? $" · head {r.HeadMassG:0.00} g · running {r.RunningMassG:0.00} g" : ""));
        sb.AppendLine($"      first 30 ft: {r.Grains30Ft:0.0} gr → AFFTA #{r.AfftaLw}" +
                      (r.Covers30Ft ? "" : "   (scan shorter than 30 ft: whole scan)"));
        sb.AppendLine($"      CoM {r.ComCm:0} cm from the tip ({100.0 * (r.ComCm - r.StartCm) / r.LengthCm:0.0} %)");
        sb.AppendLine();
        sb.AppendLine($"SINK SPEED (theoretical, {(r.IsSalt ? "salt" : "fresh")} water {r.TempC:0.#} °C; negative = floats)");
        sb.Append($"  rigid body: whole line {ips(r.WholeSinkIns)}");
        if (r.HeadEndCm is not null) sb.Append($" · head {ips(r.HeadSinkIns)} · running {ips(r.RunningSinkIns)}");
        sb.AppendLine();
        sb.AppendLine($"  local (each point as an isolated cylinder): {ips(r.LocalMinIns)} – {ips(r.LocalMaxIns)}");
        if (m.MeasuredAt is DateTime t) sb.AppendLine($"\nMeasured {t.ToLocalTime():dd/MM/yyyy HH:mm}");
        return sb.ToString().TrimEnd();
    }

    private void DrawLocalSinkPlot()
    {
        var plot = LocalSinkPlot.Plot;
        plot.Clear();
        var r = _measuredResult;
        if (r is null) { plot.Title("Theoretical sink speed — no density yet"); LocalSinkPlot.Refresh(); return; }

        var xs = new List<double>(); var ys = new List<double>();
        for (int i = 0; i < r.Xs.Length; i++)
            if (!double.IsNaN(r.LocalSinkIns[i])) { xs.Add(r.Xs[i]); ys.Add(r.LocalSinkIns[i]); }
        var local = plot.Add.Scatter(xs.ToArray(), ys.ToArray());
        local.Color = new ScottColor(0x2D, 0x7D, 0xD2); local.LineWidth = 1.2f; local.MarkerSize = 0;
        local.LegendText = "local (isolated cylinder)";

        void Flat(double a, double b, double v, ScottColor c, string label)
        {
            if (double.IsNaN(v)) return;
            var l = plot.Add.Line(a, v, b, v);
            l.Color = c; l.LineWidth = 2.5f; l.LegendText = label;
        }
        var orange = new ScottColor(0xE0, 0x8A, 0x00);
        if (r.HeadEndCm is double he)
        {
            Flat(r.StartCm, he, r.HeadSinkIns, new ScottColor(0xC8, 0x20, 0x20), $"head {r.HeadSinkIns:0.00}");
            Flat(he, r.EndCm, r.RunningSinkIns, new ScottColor(0x20, 0x90, 0x40), $"running {r.RunningSinkIns:0.00}");
            var v = plot.Add.VerticalLine(he); v.Color = orange; v.LinePattern = LinePattern.Dashed; v.LineWidth = 1.2f;
        }
        Flat(r.StartCm, r.EndCm, r.WholeSinkIns, new ScottColor(0x40, 0x40, 0x40), $"whole line {r.WholeSinkIns:0.00}");
        var zero = plot.Add.HorizontalLine(0); zero.Color = ScottPlot.Colors.Gray.WithAlpha(0.5f); zero.LineWidth = 1;

        plot.Title($"Theoretical sink speed (in/s) — {(r.IsSalt ? "salt" : "fresh")} {r.TempC:0.#} °C");
        plot.XLabel("Position (cm)");
        plot.YLabel("in/s");
        plot.ShowLegend(Alignment.UpperRight);
        plot.Axes.AutoScale();
        LocalSinkPlot.Refresh();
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
        var dlg = new WeightToDensityDialog(segs, scan, existingLine: true, headEndGuess: _measuredLine?.HeadEndCm)
            { Owner = Window.GetWindow(this) };
        try { if (dlg.ShowDialog() != true) return; }
        finally { dlg.Close(); }

        if (dlg.IsTwoMaterials)
        {
            bool one = Math.Abs(dlg.HeadDensity - dlg.RunningDensity) <= WeightToDensityDialog.MergeThreshold;
            _measuredLine = one
                ? new MeasuredLineData { DensityGCm3 = dlg.CombinedDensity, HeadEndCm = dlg.HeadEndCm }
                : new MeasuredLineData
                  {
                      HeadDensityGCm3 = dlg.HeadDensity, RunningDensityGCm3 = dlg.RunningDensity, HeadEndCm = dlg.HeadEndCm,
                  };
            UiStatus = one
                ? $"Existing line: head {dlg.HeadDensity:0.000} and running {dlg.RunningDensity:0.000} differ by ≤ {WeightToDensityDialog.MergeThreshold:0.00} — one material ρ {dlg.CombinedDensity:0.000} g/cm³"
                : $"Existing line: head ρ {dlg.HeadDensity:0.000} (to {dlg.HeadEndCm:0} cm) · running line ρ {dlg.RunningDensity:0.000} g/cm³";
        }
        else
        {
            _measuredLine = new MeasuredLineData { DensityGCm3 = dlg.ResultDensity, HeadEndCm = _measuredLine?.HeadEndCm };
            UiStatus = $"Existing line: ρ {dlg.ResultDensity:0.000} g/cm³ (whole line, core included) — V {dlg.UsedVolumeCm3:0.000} cm³ from the scan";
        }
        _measuredLine.Weighings = dlg.Weighings;
        _measuredLine.MeasuredAt = DateTime.UtcNow;
        MarkDirty();
        RefreshMeasuredLine();
    }

    private void MeasuredHeadEndBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        ApplyMeasuredHeadEnd();
        e.Handled = true;
    }

    private void MeasuredHeadEndBox_LostFocus(object sender, RoutedEventArgs e) => ApplyMeasuredHeadEnd();

    private void ApplyMeasuredHeadEnd()
    {
        if (_measuredLine is null || _measuredLine.IsTwoMaterials) return;   // two: set by the weighings
        string t = MeasuredHeadEndBox.Text.Trim().Replace(',', '.');
        double? v = null;
        if (t.Length > 0)
        {
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double x) || x <= 0)
            {
                UiStatus = "Head end: a position in cm, or empty for no head";
                return;
            }
            v = x;
        }
        if (Nullable.Equals(v, _measuredLine.HeadEndCm)) return;
        _measuredLine.HeadEndCm = v;
        MarkDirty();
        RefreshMeasuredLine();
    }

    private void MeasuredClear_Click(object sender, RoutedEventArgs e)
    {
        if (_measuredLine is null) return;
        if (MessageBox.Show("Forget the measured densities and weighings of the existing line?\n\nThe scan stays; the design is not touched.",
                "Existing line", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
        _measuredLine = null;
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
            UiStatus = "No measured line: weigh it in the scan view first (Existing Line panel, ⚖ From weight)";
            return;
        }
        var scan = ScanForMeasure();
        if (scan.Count < 2 || ProjectSegments.Count == 0)
        {
            UiStatus = "Needs the scan and the design nodes (e.g. Fit from Scan…) to copy the line";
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
            SpWeightColumn.IsReadOnly = true;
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
            SpWeightColumn.IsReadOnly = true;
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
