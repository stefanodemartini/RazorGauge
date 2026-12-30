using System.Globalization;
using System.Windows;
using System.Windows.Input;
using DiametroLineaDesktop.Models;
using ScottPlot;
using ScottColor = ScottPlot.Color;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// EXTENT OF THE ANALYSIS (Stefano, 28/12/2026): which stretch of the scan is the line. The scan of
/// the T.L.T. #3 ends on a joining knot (2 cm, 1.60 mm on a 0.79 mm line) that is not part of it.
/// Set afterwards, on a finished analysis, by typing the two positions or dragging the two lines on
/// the chart, or with the right mouse button. The excess disappears from the chart like the cut part of
/// a prototype piece, but the scan is never cut: the points outside stay in the file and in the
/// archive, and "Whole scan" or dragging the handle back takes them back. Positions stay scan positions (no shift of the
/// zero), so GOTO and the head end keep their meaning.
///
/// The density is NOT recomputed: it belongs to the weighing, which records its own stretch.
/// </summary>
public partial class MainWindow
{
    private const double MinAnalysisCm = 10.0;
    private const double RangeGrabPx = 6.0;
    private static readonly ScottColor RangeColor = new(0x12, 0x8C, 0x98);

    private enum RangeEnd { None, From, To }
    private RangeEnd _draggingRange = RangeEnd.None;
    /// <summary>The stretch kept while an end is being dragged; null otherwise.</summary>
    private (double A, double B)? _dragRange;
    private (double A, double B, double HalfA, double HalfB)? _handles;

    /// <summary>First and last valid scan point, whole scan; null without a scan.</summary>
    private (double A, double B)? ScanExtent()
    {
        double a = double.PositiveInfinity, b = double.NegativeInfinity;
        foreach (var p in _vm.Points)
            if (p.FilteredY > 0) { a = Math.Min(a, p.X); b = Math.Max(b, p.X); }
        return b > a ? (a, b) : null;
    }

    /// <summary>The stretch analysed now: the chosen ends, or the scan's.</summary>
    private (double A, double B)? AnalysisExtent()
        => ScanExtent() is not { } s ? null
         : (Math.Max(s.A, _measuredLine?.RangeFromCm ?? s.A), Math.Min(s.B, _measuredLine?.RangeToCm ?? s.B));

    private const string RxOnRangeHint = "RX is ON: turn it off to set start and end on the chart";

    /// <summary>RX still on over a scan: no handles and no cuts, and the user must be told why.</summary>
    private bool RangeBlockedByRx => !_designMode && _kind == TabKind.Analysis && _vm.ScanReceiving && ScanExtent() is not null;

    private bool CanSetRange => !_designMode && _kind == TabKind.Analysis && !_vm.ScanReceiving && ScanExtent() is not null;

    private void UpdateRangeUi()
    {
        if (AnalysisFromBox == null) return;
        var r = AnalysisExtent();
        AnalysisFromBox.Text = r is { } x ? x.A.ToString("0.#", CultureInfo.InvariantCulture) : "";
        AnalysisToBox.Text   = r is { } y ? y.B.ToString("0.#", CultureInfo.InvariantCulture) : "";
        bool cut = _measuredLine is { HasRange: true };
        AnalysisWholeBtn.IsEnabled = cut;
        ShowRangeInfo(cut, r);
    }

    /// <summary>The note beside the boxes; alone, it leaves a half-typed box untouched.</summary>
    private void ShowRangeInfo(bool cut, (double A, double B)? r)
    {
        bool rx = RangeBlockedByRx;
        AnalysisRangeInfo.Foreground = rx ? System.Windows.Media.Brushes.Orange : (System.Windows.Media.Brush)FindResource("TextMuted");
        AnalysisRangeInfo.Text = rx ? "⚠ " + RxOnRangeHint
            : cut && r is { } c && ScanExtent() is { } s
            ? $"excluded: {c.A - s.A:0.#} cm at the start, {s.B - c.B:0.#} cm at the end"
            : "whole scan";
    }

    /// <summary>Applies the two ends (cm, scan positions). An end on or past the scan's own is "no limit".</summary>
    private bool SetAnalysisRange(double from, double to)
    {
        if (ScanExtent() is not { } s) { UiStatus = "No scan yet"; return false; }
        from = Math.Max(from, s.A); to = Math.Min(to, s.B);
        if (to - from < MinAnalysisCm)
        {
            UiStatus = $"The analysis needs at least {MinAnalysisCm:0} cm between start and end";
            UpdateRangeUi();
            return false;
        }
        double? a = from > s.A + 1e-6 ? from : null, b = to < s.B - 1e-6 ? to : null;
        if (Nullable.Equals(a, _measuredLine?.RangeFromCm) && Nullable.Equals(b, _measuredLine?.RangeToCm))
        {
            UpdateRangeUi();
            return true;
        }
        var before = AnalysisExtent();
        _measuredLine ??= new MeasuredLineData();
        _measuredLine.RangeFromCm = a;
        _measuredLine.RangeToCm = b;
        if (!_measuredLine.HasData) _measuredLine = null;
        MarkDirty();

        // The whole line in view: fit what is left (a knot's height goes with it). Zoomed on an end: stay there.
        var view = PlotControl.Plot.Axes.GetLimits();
        bool wholeInView = before is { } v && view.Left <= v.A && view.Right >= v.B;
        RefreshMeasuredLine();
        if (!wholeInView)
        {
            PlotControl.Plot.Axes.SetLimits(view);
            PlotControl.Refresh();
        }
        UiStatus = _measuredLine is { HasRange: true }
            ? $"Analysis on {from:0.#}–{to:0.#} cm ({(to - from) / 100.0:0.00} m); the scan is kept whole" +
              (_measuredLine.HasDensity ? ". Density unchanged (it comes from the weighing)" : "")
            : "Analysis on the whole scan";
        return true;
    }

    private void ApplyRangeBoxes()
    {
        if (AnalysisExtent() is not { } cur) return;
        static bool Read(string t, double ifEmpty, out double v)
        {
            t = t.Trim().Replace(',', '.');
            v = ifEmpty;
            return t.Length == 0 || double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && double.IsFinite(v);
        }
        // Empty = the scan's own end.
        if (!Read(AnalysisFromBox.Text, double.MinValue, out double a) || !Read(AnalysisToBox.Text, double.MaxValue, out double b))
        {
            UiStatus = "Analysis start and end: positions in cm";
            UpdateRangeUi();
            return;
        }
        // The boxes show one decimal: an untouched one must not move its end.
        if (Math.Abs(a - cur.A) < 0.051) a = cur.A;
        if (Math.Abs(b - cur.B) < 0.051) b = cur.B;
        SetAnalysisRange(a, b);
    }

    private void AnalysisRangeBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        ApplyRangeBoxes();
        e.Handled = true;
    }

    private void AnalysisRangeBox_LostFocus(object sender, RoutedEventArgs e) => ApplyRangeBoxes();

    private void AnalysisWhole_Click(object sender, RoutedEventArgs e) => SetAnalysisRange(double.MinValue, double.MaxValue);

    // ── On the scan chart (same gestures as the pieces in the Prototype window) ───────────────

    /// <summary>Scan points the chart shows: only what is kept. A scan coming in is always whole.</summary>
    private bool IsOnChart(double x)
        => _vm.ScanReceiving
           || (_dragRange is { } d ? x >= d.A - 1e-6 && x <= d.B + 1e-6 : _measuredLine?.InRange(x) ?? true);

    /// <summary>Trim handles at the two ends; while one is dragged, the original shape dashed (what is
    /// being cut, or can be taken back). Called after the auto-fit: it never changes the zoom.</summary>
    private void DrawAnalysisRange(Plot plot)
    {
        _handles = null;
        if (!CanSetRange || (_dragRange ?? AnalysisExtent()) is not { } r) return;
        var scan = WholeScan().OrderBy(p => p.X).ToList();

        if (_dragRange is not null)
        {
            // Coarser than the kept part, but never past a peak: the largest of each group.
            var ghost = scan.Chunk(Math.Max(1, scan.Count / 600)).Select(g => g.MaxBy(p => p.D)).Append(scan[^1]).ToList();
            foreach (int sign in new[] { 1, -1 })
            {
                var g = plot.Add.Scatter(ghost.Select(p => p.X).ToArray(), ghost.Select(p => sign * p.D / 2).ToArray());
                g.MarkerSize = 0; g.LineWidth = 1.2f; g.LinePattern = LinePattern.Dashed;
                g.Color = Colors.Blue.WithAlpha(0.6f);
            }
        }

        double Half(double x) => scan.MinBy(p => Math.Abs(p.X - x)).D / 2 * 1.35 + 0.05;
        double ha = Half(r.A), hb = Half(r.B);
        foreach (var (x, h) in new[] { (r.A, ha), (r.B, hb) })
        {
            var bar = plot.Add.Scatter(new[] { x, x }, new[] { -h, h });
            bar.MarkerSize = 0; bar.LineWidth = 4; bar.Color = RangeColor;
        }
        _handles = (r.A, r.B, ha, hb);
    }

    private RangeEnd RangeEndAt(System.Windows.Point pos)
    {
        if (!CanSetRange || _handles is not { } h) return RangeEnd.None;
        double Distance(double x, double half)
        {
            double sc = PlotControl.DisplayScale;
            var top = PlotControl.Plot.GetPixel(new Coordinates(x, half));
            var bot = PlotControl.Plot.GetPixel(new Coordinates(x, -half));
            bool level = pos.Y >= top.Y / sc - RangeGrabPx && pos.Y <= bot.Y / sc + RangeGrabPx;
            return level ? Math.Abs(top.X / sc - pos.X) : double.PositiveInfinity;
        }
        double df = Distance(h.A, h.HalfA), dt = Distance(h.B, h.HalfB);
        if (Math.Min(df, dt) > RangeGrabPx) return RangeEnd.None;
        return df <= dt ? RangeEnd.From : RangeEnd.To;
    }

    private double ChartX(System.Windows.Point pos)
    {
        float sc = PlotControl.DisplayScale;
        return PlotControl.Plot.GetCoordinates(new Pixel((float)pos.X * sc, (float)pos.Y * sc)).X;
    }

    private bool RangeMouseDown(MouseButtonEventArgs e)
    {
        if (e.ClickCount > 1) return false;   // double click keeps its own meaning
        var end = RangeEndAt(e.GetPosition(PlotControl));
        if (end == RangeEnd.None) return false;
        BeginRangeDrag(end);
        PlotControl.CaptureMouse();
        e.Handled = true;
        return true;
    }

    private void BeginRangeDrag(RangeEnd end)
    {
        _draggingRange = end;
        _dragRange = AnalysisExtent();
        RefreshPlotKeepingView();
    }

    private bool RangeMouseMove(MouseEventArgs e)
    {
        var pos = e.GetPosition(PlotControl);
        if (_draggingRange == RangeEnd.None)
        {
            bool over = e.LeftButton == MouseButtonState.Released && RangeEndAt(pos) != RangeEnd.None;
            if (over) PlotControl.Cursor = Cursors.ScrollWE;
            else if (PlotControl.Cursor == Cursors.ScrollWE) PlotControl.ClearValue(CursorProperty);
            return false;
        }
        if (e.LeftButton == MouseButtonState.Released) { EndRangeDrag(); return true; }   // released outside the window
        DragRangeTo(Math.Round(ChartX(pos)));
        e.Handled = true;
        return true;
    }

    /// <summary>Moves the cut on the chart and in the box; the photograph is recomputed on release.</summary>
    private void DragRangeTo(double x)
    {
        if (_dragRange is not { } r || ScanExtent() is not { } s) return;
        bool from = _draggingRange == RangeEnd.From;
        x = from ? Math.Clamp(x, s.A, Math.Max(s.A, r.B - MinAnalysisCm))
                 : Math.Clamp(x, Math.Min(s.B, r.A + MinAnalysisCm), s.B);
        _dragRange = from ? (x, r.B) : (r.A, x);
        (from ? AnalysisFromBox : AnalysisToBox).Text = x.ToString("0.#", CultureInfo.InvariantCulture);
        RefreshPlotKeepingView();
        UiStatus = from ? $"Cut {x - s.A:0.#} cm at the start — line starts at {x:0.#} cm"
                        : $"Cut {s.B - x:0.#} cm at the end — line ends at {x:0.#} cm";
    }

    private bool RangeMouseUp(MouseButtonEventArgs e)
    {
        if (_draggingRange == RangeEnd.None) return false;
        EndRangeDrag();
        e.Handled = true;
        return true;
    }

    private void EndRangeDrag()
    {
        var r = _dragRange;
        _draggingRange = RangeEnd.None;
        _dragRange = null;
        PlotControl.ReleaseMouseCapture();
        if (r is { } x && !SetAnalysisRange(x.A, x.B) || r is null) RefreshPlotKeepingView();
    }

    private void RefreshPlotKeepingView()
    {
        var view = PlotControl.Plot.Axes.GetLimits();
        RefreshPlot();
        PlotControl.Plot.Axes.SetLimits(view);
        PlotControl.Refresh();
    }

    /// <summary>Right-click on the chart: cut here, as in the Prototype window (analysis only).</summary>
    private void AddRangeMenu(IPlotMenu menu, double x)
    {
        if (RangeBlockedByRx) { menu.Add("⚠ " + RxOnRangeHint, _ => UiStatus = RxOnRangeHint); return; }
        if (!CanSetRange || AnalysisExtent() is not { } r) return;
        x = Math.Round(x);
        if (x > r.A + 1e-6 && x < r.B - 1e-6)
        {
            menu.Add($"✂ Cut here ({x:0} cm), keep the left part", _ => Dispatcher.InvokeAsync(() => SetAnalysisRange(r.A, x)));
            menu.Add($"✂ Cut here ({x:0} cm), keep the right part", _ => Dispatcher.InvokeAsync(() => SetAnalysisRange(x, r.B)));
        }
        if (_measuredLine is { HasRange: true })
            menu.Add("↔ Reset cuts (whole scan)", _ => Dispatcher.InvokeAsync(() => SetAnalysisRange(double.MinValue, double.MaxValue)));
    }
}
