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
/// the chart. The scan itself is never cut: the points outside stay in the file and in the archive,
/// drawn greyed, and "Whole scan" takes them back. Positions stay scan positions (no shift of the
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
    private ScottPlot.Plottables.VerticalLine? _rangeFromLine, _rangeToLine;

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

    private bool CanSetRange => !_designMode && _kind == TabKind.Analysis && !_vm.ScanReceiving && ScanExtent() is not null;

    private void UpdateRangeUi()
    {
        if (AnalysisFromBox == null) return;
        var r = AnalysisExtent();
        AnalysisFromBox.Text = r is { } x ? x.A.ToString("0.#", CultureInfo.InvariantCulture) : "";
        AnalysisToBox.Text   = r is { } y ? y.B.ToString("0.#", CultureInfo.InvariantCulture) : "";
        bool cut = _measuredLine is { HasRange: true };
        AnalysisWholeBtn.IsEnabled = cut;
        AnalysisRangeInfo.Text = cut && r is { } c && ScanExtent() is { } s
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
        _measuredLine ??= new MeasuredLineData();
        _measuredLine.RangeFromCm = a;
        _measuredLine.RangeToCm = b;
        if (!_measuredLine.HasData) _measuredLine = null;
        MarkDirty();

        var view = PlotControl.Plot.Axes.GetLimits();   // keep the zoom: the ends are set zoomed in
        RefreshMeasuredLine();
        PlotControl.Plot.Axes.SetLimits(view);
        PlotControl.Refresh();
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

    // ── On the scan chart ────────────────────────────────────────────────────

    /// <summary>The two ends as draggable lines, the excluded stretches greyed (scan view only).
    /// Called after the auto-fit: it never changes the zoom.</summary>
    private void DrawAnalysisRange(Plot plot)
    {
        _rangeFromLine = _rangeToLine = null;
        if (!CanSetRange || AnalysisExtent() is not { } r || ScanExtent() is not { } s) return;

        void Shade(double a, double b)
        {
            if (b - a < 1e-6) return;
            var span = plot.Add.HorizontalSpan(a, b);
            span.FillColor = new ScottColor(120, 125, 135).WithAlpha(0.55f);
            span.LineStyle.Width = 0;
        }
        Shade(s.A, r.A);
        Shade(r.B, s.B);

        ScottPlot.Plottables.VerticalLine End(double x, string text)
        {
            var v = plot.Add.VerticalLine(x);
            v.Color = RangeColor;
            v.LineWidth = 1.5f;
            v.Text = text;
            v.LabelFontSize = 10;
            v.LabelBackgroundColor = RangeColor;
            v.LabelOppositeAxis = true;   // on top: the bottom edge carries the axis numbers and the head end
            v.LabelStyle.OffsetY = 14;    // inside the frame: outside it was clipped
            return v;
        }
        _rangeFromLine = End(r.A, "start");
        _rangeToLine   = End(r.B, "end");
    }

    private RangeEnd RangeEndAt(System.Windows.Point pos)
    {
        if (!CanSetRange || _rangeFromLine is null || _rangeToLine is null) return RangeEnd.None;
        double Px(double x) => PlotControl.Plot.GetPixel(new Coordinates(x, 0)).X / PlotControl.DisplayScale;
        double df = Math.Abs(Px(_rangeFromLine.X) - pos.X), dt = Math.Abs(Px(_rangeToLine.X) - pos.X);
        if (Math.Min(df, dt) > RangeGrabPx) return RangeEnd.None;
        return df <= dt ? RangeEnd.From : RangeEnd.To;
    }

    private bool RangeMouseDown(MouseButtonEventArgs e)
    {
        if (e.ClickCount > 1) return false;   // double click keeps its own meaning
        _draggingRange = RangeEndAt(e.GetPosition(PlotControl));
        if (_draggingRange == RangeEnd.None) return false;
        PlotControl.CaptureMouse();
        e.Handled = true;
        return true;
    }

    private bool RangeMouseMove(MouseEventArgs e)
    {
        var pos = e.GetPosition(PlotControl);
        if (_draggingRange == RangeEnd.None)
        {
            bool over = e.LeftButton == MouseButtonState.Released && RangeEndAt(pos) != RangeEnd.None;
            if (over) PlotControl.Cursor = Cursors.SizeWE;
            else if (PlotControl.Cursor == Cursors.SizeWE) PlotControl.ClearValue(CursorProperty);
            return false;
        }
        if (_rangeFromLine is null || _rangeToLine is null || ScanExtent() is not { } s) { _draggingRange = RangeEnd.None; return false; }
        float sc = PlotControl.DisplayScale;
        DragRangeTo(Math.Round(PlotControl.Plot.GetCoordinates(new Pixel((float)pos.X * sc, (float)pos.Y * sc)).X), s);
        e.Handled = true;
        return true;
    }

    /// <summary>Moves only the line and the box while dragging; the photograph is recomputed on release.</summary>
    private void DragRangeTo(double x, (double A, double B) s)
    {
        if (_draggingRange == RangeEnd.From)
        {
            x = Math.Clamp(x, s.A, Math.Max(s.A, _rangeToLine!.X - MinAnalysisCm));
            _rangeFromLine!.X = x;
            AnalysisFromBox.Text = x.ToString("0.#", CultureInfo.InvariantCulture);
        }
        else
        {
            x = Math.Clamp(x, Math.Min(s.B, _rangeFromLine!.X + MinAnalysisCm), s.B);
            _rangeToLine!.X = x;
            AnalysisToBox.Text = x.ToString("0.#", CultureInfo.InvariantCulture);
        }
        UiStatus = $"Analysis {(_draggingRange == RangeEnd.From ? "starts" : "ends")} at {x:0.#} cm";
        PlotControl.Refresh();
    }

    private bool RangeMouseUp(MouseButtonEventArgs e)
    {
        if (_draggingRange == RangeEnd.None) return false;
        _draggingRange = RangeEnd.None;
        PlotControl.ReleaseMouseCapture();
        if (_rangeFromLine is not null && _rangeToLine is not null)
            SetAnalysisRange(_rangeFromLine.X, _rangeToLine.X);
        e.Handled = true;
        return true;
    }
}
