using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using Microsoft.Win32;
using ScottPlot;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using ScottColor = ScottPlot.Color;
using TextBox = System.Windows.Controls.TextBox;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// Two or more scans laid over each other (Stefano 28/12/2026): the measured diameters on one chart,
/// the differences from a reference scan on a second one, the values under the mouse in the table.
/// Read-only copies: nothing here changes the archive. Opened from the archive (several lines
/// selected) or from an analysis tab, whose scan is taken as it is in the tab, saved or not.
/// </summary>
public partial class CompareScansWindow : Window
{
    // Readable on the white chart, distinct from each other.
    private static readonly string[] Palette =
        { "#1F6FC4", "#E07B00", "#1E9E63", "#D93A3A", "#8A4FCF", "#00A0B0", "#B5478F", "#7A5C2E", "#5B6B7F", "#8A9A00" };

    private readonly ObservableCollection<ScanRow> _rows = new();
    private ScanRow? _reference;
    private int _nextColor;
    private double? _cursorX;
    private ScottPlot.Plottables.VerticalLine? _cursorTop, _cursorBottom;
    private bool _syncing;

    private CompareScansWindow()
    {
        InitializeComponent();
        ScansGrid.ItemsSource = _rows;
        foreach (var p in new[] { ProfilePlot, DiffPlot })
        {
            p.MouseMove += Plot_MouseMove;
            p.MouseLeave += (_, _) => SetCursor(null);
        }
        // Zoom and pan along the line move both charts.
        ProfilePlot.Plot.RenderManager.RenderFinished += (_, _) => SyncX(ProfilePlot, DiffPlot);
        DiffPlot.Plot.RenderManager.RenderFinished += (_, _) => SyncX(DiffPlot, ProfilePlot);
    }

    public static CompareScansWindow Open(IEnumerable<ArchivedLine> lines)
    {
        var w = new CompareScansWindow();
        w.AddLines(lines);
        w.Show();
        return w;
    }

    /// <summary>Whole lines (with their profile) by id; the ones no longer there are skipped.</summary>
    public static IEnumerable<ArchivedLine> FromArchive(IEnumerable<long> ids) =>
        ids.Select(LineArchive.Get).Where(l => l != null).Cast<ArchivedLine>();

    private void AddLines(IEnumerable<ArchivedLine> lines)
    {
        var empty = new List<string>();
        foreach (var l in lines)
        {
            if (l.Id > 0 && _rows.Any(r => r.Id == l.Id)) continue;
            var scan = LineArchive.ScanOf(l);
            if (scan.Count < 2) { empty.Add(l.DisplayName); continue; }
            var row = new ScanRow(l, scan, Palette[_nextColor % Palette.Length], _nextColor >= Palette.Length);
            _nextColor++;
            row.Edited += () => Redraw(fit: false);
            _rows.Add(row);
        }
        SetReference(_reference ?? _rows.FirstOrDefault());
        Redraw(fit: true);
        if (empty.Count > 0)
            MessageBox.Show("No profile to compare in:\n" + string.Join("\n", empty), "Compare scans", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SetReference(ScanRow? r)
    {
        _reference = r;
        foreach (var x in _rows) x.IsReference = x == r;
    }

    // ── Charts ───────────────────────────────────────────────────────────────

    private void Redraw(bool fit)
    {
        var top = ProfilePlot.Plot;
        var bottom = DiffPlot.Plot;
        var limTop = top.Axes.GetLimits();
        var limBottom = bottom.Axes.GetLimits();
        top.Clear();
        bottom.Clear();

        var shown = _rows.Where(r => r.Show).ToList();
        foreach (var r in shown)
        {
            var s = top.Add.Scatter(r.Scan.Select(p => p.X + r.Shift).ToArray(), r.Scan.Select(p => p.D).ToArray());
            Style(s, r);
            s.LegendText = Label(r);
        }
        if (_reference is { } rf)
            foreach (var r in shown.Where(r => r != rf))
            {
                // Only where both were measured.
                var pts = r.Scan.Select(p => (X: p.X + r.Shift, p.D, Ref: rf.At(p.X + r.Shift))).Where(p => p.Ref != null).ToList();
                if (pts.Count < 2) continue;
                Style(bottom.Add.Scatter(pts.Select(p => p.X).ToArray(), pts.Select(p => p.D - p.Ref!.Value).ToArray()), r);
            }
        var zero = bottom.Add.HorizontalLine(0);
        zero.Color = _reference?.Color ?? ScottPlot.Colors.Gray;
        zero.LineWidth = 1.4f;

        _cursorTop = Cursor(top);
        _cursorBottom = Cursor(bottom);
        top.Title("Measured diameter");
        top.YLabel("Ø (mm)");
        top.ShowLegend(Alignment.UpperRight);
        bottom.Title(_reference == null ? "" : $"Difference from {Label(_reference)}");
        bottom.YLabel("Δ Ø (mm)");
        bottom.XLabel("Position from the tip (cm)");
        // Same left margin, or the same position would not be on the same vertical in the two charts.
        top.Axes.Left.MinimumSize = bottom.Axes.Left.MinimumSize = 70;

        if (fit) FitBoth();
        else { top.Axes.SetLimits(limTop); bottom.Axes.SetLimits(limBottom); }
        UpdateCursorValues();
        RefreshBoth();
    }

    private static void Style(ScottPlot.Plottables.Scatter s, ScanRow r)
    {
        s.Color = r.Color;
        s.LineWidth = r.IsReference ? 2f : 1.5f;
        s.MarkerSize = 0;
        if (r.Dashed) s.LinePattern = LinePattern.Dashed;
    }

    private ScottPlot.Plottables.VerticalLine Cursor(Plot plot)
    {
        var v = plot.Add.VerticalLine(_cursorX ?? 0);
        v.Color = new ScottColor(0x50, 0x58, 0x68).WithAlpha(0.7f);
        v.LineWidth = 1;
        v.IsVisible = _cursorX != null;
        v.EnableAutoscale = false;
        return v;
    }

    /// <summary>The name; with the scan date when two compared scans have the same name.</summary>
    private string Label(ScanRow r) => _rows.Count(x => x.Name == r.Name) > 1 ? $"{r.Name} ({r.Scanned})" : r.Name;

    private void FitBoth()
    {
        ProfilePlot.Plot.Axes.AutoScale();
        DiffPlot.Plot.Axes.AutoScale();
        var x = ProfilePlot.Plot.Axes.GetLimits();
        DiffPlot.Plot.Axes.SetLimitsX(x.Left, x.Right);
    }

    private void RefreshBoth()
    {
        _syncing = true;   // both are already on the same range
        try { ProfilePlot.Refresh(); DiffPlot.Refresh(); }
        finally { _syncing = false; }
    }

    private void SyncX(ScottPlot.WPF.WpfPlot from, ScottPlot.WPF.WpfPlot to)
    {
        if (_syncing) return;
        var a = from.Plot.Axes.GetLimits();
        var b = to.Plot.Axes.GetLimits();
        double eps = Math.Abs(a.Right - a.Left) * 1e-6;
        if (Math.Abs(a.Left - b.Left) <= eps && Math.Abs(a.Right - b.Right) <= eps) return;
        // Set now: when the other chart renders the two already agree, so it does not answer back.
        to.Plot.Axes.SetLimitsX(a.Left, a.Right);
        Dispatcher.InvokeAsync(to.Refresh);
    }

    // ── Values under the mouse ────────────────────────────────────────────────

    private void Plot_MouseMove(object sender, MouseEventArgs e)
    {
        var p = (ScottPlot.WPF.WpfPlot)sender;
        var pos = e.GetPosition(p);
        float sc = p.DisplayScale;
        SetCursor(p.Plot.GetCoordinates(new Pixel((float)pos.X * sc, (float)pos.Y * sc)).X);
    }

    private void SetCursor(double? x)
    {
        _cursorX = x;
        foreach (var v in new[] { _cursorTop, _cursorBottom })
        {
            if (v == null) continue;
            v.IsVisible = x != null;
            v.X = x ?? 0;
        }
        UpdateCursorValues();
        ProfilePlot.Refresh();
        DiffPlot.Refresh();
    }

    private void UpdateCursorValues()
    {
        CursorText.Text = _cursorX is double c ? $"Cursor at {c:0} cm from the tip"
            : "Move the mouse on the chart to read the diameters · wheel = zoom, drag = move";
        double? rf = _cursorX is double x0 ? _reference?.At(x0) : null;
        foreach (var r in _rows)
        {
            double? d = _cursorX is double x ? r.At(x) : null;
            r.AtCursor = d is double v ? $"{v:0.00} mm" : "";
            r.DeltaAtCursor = d is double a && rf is double b && !r.IsReference ? $"{a - b:+0.00;-0.00;0.00} mm" : "";
        }
    }

    // ── Buttons ───────────────────────────────────────────────────────────────

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var ids = ArchivePickDialog.PickMany(this, _rows.Select(r => r.Id));
        if (ids.Count > 0) AddLines(FromArchive(ids));
    }

    private void Fit_Click(object sender, RoutedEventArgs e) { FitBoth(); RefreshBoth(); }

    private void Reference_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ScanRow r) return;
        SetReference(r);
        Redraw(fit: true);
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ScanRow r) return;
        _rows.Remove(r);
        if (_reference == r) SetReference(_rows.FirstOrDefault());
        Redraw(fit: true);
    }

    private void Shift_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        ((TextBox)sender).GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        e.Handled = true;
    }

    private void Png_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "PNG files (*.png)|*.png", DefaultExt = ".png", FileName = "scan_comparison.png" };
        if (dlg.ShowDialog(this) != true) return;
        try { SavePng(dlg.FileName); CursorText.Text = $"PNG saved: {dlg.FileName}"; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Compare scans", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void SavePng(string path)
    {
        SetCursor(null);
        const int w = 1600, h1 = 620, h2 = 380;
        System.Windows.Media.Imaging.BitmapSource Pic(Plot p, int h)
        {
            var img = new System.Windows.Media.Imaging.BitmapImage();
            img.BeginInit();
            img.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            img.StreamSource = new System.IO.MemoryStream(p.GetImageBytes(w, h, ImageFormat.Png));
            img.EndInit();
            return img;
        }
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
        {
            dc.DrawImage(Pic(ProfilePlot.Plot, h1), new Rect(0, 0, w, h1));
            dc.DrawImage(Pic(DiffPlot.Plot, h2), new Rect(0, h1, w, h2));
        }
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(w, h1 + h2, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(v);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using (var f = System.IO.File.Create(path)) enc.Save(f);
        RefreshBoth();
    }
}

/// <summary>One scan of the comparison.</summary>
public sealed class ScanRow : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    /// <summary>Shown/hidden or moved: the charts must be drawn again.</summary>
    public event Action? Edited;
    private void Raise(string n) => PropertyChanged?.Invoke(this, new(n));

    private readonly double[] _x;

    public ScanRow(ArchivedLine l, List<(double X, double D)> scan, string hex, bool dashed)
    {
        Id = l.Id;
        Scan = scan;
        _x = scan.Select(p => p.X).ToArray();
        Name = l.DisplayName;
        Scanned = l.ScannedAt.ToLocalTime().ToString("dd/MM/yy", CultureInfo.InvariantCulture);
        Brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        Color = ScottColor.FromHex(hex);
        Dashed = dashed;
        // Tips aligned: a scan whose start was cut out of the analysis does not begin at 0.
        _shift = -_x[0];

        var row = new ArchiveRow(l);
        var s = l.Stats;
        Length = s.LengthM is double m ? $"{m:0.00}" : "";
        Density = row.DensityText.Length > 0 ? row.DensityText : "not weighed";
        Mass = s.MassG is double g ? $"{g:0.00}" : "";
        Grains = s.Grains30Ft is double gr ? $"{gr:0}" : "";
        Sink = row.SinkText;
        SinkRunning = row.SinkRunningText;
    }

    public long Id { get; }
    public List<(double X, double D)> Scan { get; }
    public string Name { get; }
    public string Scanned { get; }
    public SolidColorBrush Brush { get; }
    public ScottColor Color { get; }
    public bool Dashed { get; }
    public string Length { get; }
    public string Density { get; }
    public string Mass { get; }
    public string Grains { get; }
    public string Sink { get; }
    public string SinkRunning { get; }

    private bool _show = true;
    public bool Show { get => _show; set { if (_show == value) return; _show = value; Raise(nameof(Show)); Edited?.Invoke(); } }

    private double _shift;
    public double Shift => _shift;
    /// <summary>Accepts comma or point; anything else puts the old value back.</summary>
    public string ShiftText
    {
        get => (_shift + 0.0).ToString("0.#", CultureInfo.InvariantCulture);
        set
        {
            if (value != ShiftText && double.TryParse(value.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
                && double.IsFinite(v)) { _shift = v; Edited?.Invoke(); }
            Raise(nameof(ShiftText));
        }
    }

    private bool _isReference;
    public bool IsReference
    {
        get => _isReference;
        set { _isReference = value; Raise(nameof(ReferenceText)); Raise(nameof(CanBeReference)); }
    }
    public string ReferenceText => _isReference ? "★ Reference" : "Set as reference";
    public bool CanBeReference => !_isReference;

    private string _at = "", _delta = "";
    public string AtCursor { get => _at; set { if (_at == value) return; _at = value; Raise(nameof(AtCursor)); } }
    public string DeltaAtCursor { get => _delta; set { if (_delta == value) return; _delta = value; Raise(nameof(DeltaAtCursor)); } }

    /// <summary>Diameter at a chart position (shift included), between the two nearest points; null outside the scan.</summary>
    public double? At(double chartX)
    {
        double x = chartX - _shift;
        if (x < _x[0] || x > _x[^1]) return null;
        int i = Array.BinarySearch(_x, x);
        if (i >= 0) return Scan[i].D;
        i = ~i;
        var (a, b) = (Scan[i - 1], Scan[i]);
        return a.D + (b.D - a.D) * (x - a.X) / (b.X - a.X);
    }
}
