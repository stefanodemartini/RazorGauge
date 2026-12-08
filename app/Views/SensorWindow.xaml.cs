using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// The master's /diag page inside the app (8/12/2026): pixel profile, quality indices, dirt indices, master health
/// (1.0.14) and the gauge_* commands. Reads /gauge and sends /gauge/cmd over HTTP like the page does, and only while
/// the window is open. Commands that overwrite what the master has saved ask first, and the reference/dark ones are
/// refused while a line is in the gorge or the motor is running: a reference taken with a shadow in it is wrong for
/// every later reading.
/// </summary>
public partial class SensorWindow : Window
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    private readonly Func<string> _baseUrl;      // http://host:port, read each time so a settings change is followed
    private readonly Func<bool> _motorMoving;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private bool _inFlight;
    private string? _lastJson;
    private Gauge? _last;
    private long _lastN = -1;
    private readonly List<double> _hist = new();

    private static string? _lastSaveDir;

    public SensorWindow(Func<string> baseUrl, Func<bool> motorMoving)
    {
        InitializeComponent();
        _baseUrl = baseUrl;
        _motorMoving = motorMoving;
        _timer.Tick += async (_, _) => await PollAsync();
        Loaded += async (_, _) => { _timer.Start(); await PollAsync(); };
        Closed += (_, _) => _timer.Stop();
    }

    // ---------------------------------------------------------------- data

    private sealed class Gauge
    {
        public string Fw = "";
        public long N;
        public bool Ok, Busy, HasRef, HasDark, Dirty;
        public string Why = "", Msg = "";
        public double Cal, E40, Disp, Edge, Center, K, Flat, Peak, Xl, Xr;
        public int Sat, L = -1, R = -1, Exp, NCal;
        public double CalA, CalB;
        public double Dirt, RefDirt;
        public int DirtPx = -1, RefDirtPx = -1;
        public int? WsClients, WsDrops, LoopMax, LoopMaxAll;
        public long? Heap, HeapMin;
        public int[] Raw = Array.Empty<int>(), Norm = Array.Empty<int>(), Ref = Array.Empty<int>(), Dark = Array.Empty<int>();
    }

    private static Gauge Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        double D(string k) => r.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.Number ? e.GetDouble() : 0;
        int I(string k, int def = 0) => r.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.Number ? (int)e.GetDouble() : def;
        int? NI(string k) => r.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.Number ? (int)e.GetDouble() : null;
        long? NL(string k) => r.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.Number ? (long)e.GetDouble() : null;
        bool B(string k) => r.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.True;
        string S(string k) => r.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() ?? "" : "";
        int[] A(string k) => r.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.Array
            ? e.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? (int)x.GetDouble() : 0).ToArray()
            : Array.Empty<int>();
        return new Gauge
        {
            Fw = S("fw"), N = (long)D("n"), Ok = B("ok"), Busy = B("busy"), HasRef = B("ref"), HasDark = B("dark"),
            Dirty = B("dirty"), Why = S("why"), Msg = S("msg"),
            Cal = D("cal"), E40 = D("e40"), Disp = D("disp"), Edge = D("edge"), Center = D("center"), K = D("k"), Flat = D("flat"),
            Peak = D("peak"), Xl = D("xl"), Xr = D("xr"), Sat = I("sat"), L = I("L", -1), R = I("R", -1), Exp = I("exp"),
            NCal = I("ncal"), CalA = D("calA"), CalB = D("calB"),
            Dirt = D("dirt"), DirtPx = I("dirtPx", -1), RefDirt = D("refDirt"), RefDirtPx = I("refDirtPx", -1),
            WsClients = NI("wsClients"), WsDrops = NI("wsDrops"), LoopMax = NI("loopMax"), LoopMaxAll = NI("loopMaxAll"),
            Heap = NL("heap"), HeapMin = NL("heapMin"),
            Raw = A("raw"), Norm = A("norm"), Ref = A("refmv"), Dark = A("darkmv"),
        };
    }

    private async Task PollAsync()
    {
        if (_inFlight) return;
        _inFlight = true;
        var url = _baseUrl() + "/gauge";
        var t0 = DateTime.Now;
        try
        {
            var json = await Http.GetStringAsync(url);
            var g = Parse(json);
            _lastJson = json;
            _last = g;
            double ms = (DateTime.Now - t0).TotalMilliseconds;
            LinkText.Text = $"{url}  ·  answer {ms:0} ms";
            LinkText.Foreground = (Brush)FindResource(ms > 2000 ? "Warning" : "TextMuted");
            Show(g);
        }
        catch (Exception ex)
        {
            LinkText.Text = $"{url}  ·  no answer ({(ex is TaskCanceledException ? "timeout" : ex.GetType().Name)})";
            LinkText.Foreground = (Brush)FindResource("Danger");
        }
        finally { _inFlight = false; }
    }

    // ---------------------------------------------------------------- display

    private void Show(Gauge g)
    {
        FwRun.Text = "  fw " + g.Fw + "  ·  reading " + g.N;

        if (g.Ok && g.N != _lastN)
        {
            _hist.Add(g.E40);
            if (_hist.Count > 100) _hist.RemoveAt(0);
        }
        _lastN = g.N;

        CalText.Text  = g.Ok ? $"{g.E40:0.0000} mm" : "—";
        DispText.Text = g.Disp > 0 ? $"{g.Disp:0.0000} mm" : "—";
        if (_hist.Count > 1)
        {
            double m = _hist.Average();
            double sd = Math.Sqrt(_hist.Sum(x => (x - m) * (x - m)) / (_hist.Count - 1));
            RepText.Text = $"{m:0.0000} ± {sd * 1000:0.0} µm (n {_hist.Count})";
        }
        else RepText.Text = "—";
        EdgeText.Text = g.Ok ? $"{g.Edge:0.0000} mm" : "—";
        CtrText.Text  = g.Ok ? $"{g.Center:0.000} mm · {g.Xl:0.0}/{g.Xr:0.0}" : "—";

        StateText.Text = g.Busy ? "command running…" : g.Ok ? "valid reading" : (g.Why.Length > 0 ? g.Why : "—");
        StateText.Foreground = (Brush)FindResource(g.Busy ? "Warning" : g.Ok ? "Success" : "TextMuted");

        KfText.Text = $"{g.K:0.000} / {g.Flat:0.00}%";
        PkText.Text = $"{g.Peak:0} mV / {g.Sat} / {g.Exp} µs";
        PkText.Foreground = (Brush)FindResource(g.Sat > 0 ? "Danger" : "TextPrimary");

        DirtText.Text = g.DirtPx >= 0 ? $"{g.Dirt:0.0}% px {g.DirtPx}" + (g.Dirty ? " ⚠" : "") : "—";
        DirtText.Foreground = (Brush)FindResource(g.Dirty ? "Danger" : "TextPrimary");
        RefDirtText.Text = g.RefDirtPx >= 0 ? $"{g.RefDirt:0.0}% px {g.RefDirtPx}" : "—";
        RefDirtText.Foreground = (Brush)FindResource(g.RefDirt > 30 ? "Danger" : g.RefDirt > 25 ? "Warning" : "TextPrimary");

        LoopText.Text = g.LoopMax is int lm ? $"{lm} / {g.LoopMaxAll}" : "fw < 1.0.14";
        LoopText.Foreground = (Brush)FindResource(g.LoopMax is int l && l > 1000 ? "Danger" : g.LoopMax is int l2 && l2 > 200 ? "Warning" : "TextPrimary");
        NetText.Text = g.WsClients is int wc
            ? $"{wc} / {g.WsDrops} · {(g.Heap ?? 0) / 1024} ({(g.HeapMin ?? 0) / 1024})"
            : "fw < 1.0.14";

        MsgText.Text = g.Msg + (g.NCal > 0 ? $"\ncalibration: {g.NCal} points, A {g.CalA:0.000000} B {g.CalB:0.00000}" : "");

        DrawChart(g);
    }

    private void Chart_SizeChanged(object sender, SizeChangedEventArgs e) { if (_last != null) DrawChart(_last); }

    private void DrawChart(Gauge g)
    {
        Chart.Children.Clear();
        double w = Chart.ActualWidth, h = Chart.ActualHeight;
        if (w < 50 || h < 50) return;
        const double padL = 44, padR = 40, padT = 8, padB = 22;
        const double mvMax = 2600, normMax = 1.1;
        double pw = w - padL - padR, ph = h - padT - padB;
        double X(double px) => padL + px * pw / 127.0;
        double Ymv(double mv) => padT + ph - Math.Clamp(mv / mvMax, -0.02, 1.02) * ph;
        double Yn(double n) => padT + ph - Math.Clamp(n / normMax, -0.02, 1.02) * ph;

        var grid = new SolidColorBrush(Color.FromRgb(0x2E, 0x35, 0x48));
        var muted = (Brush)FindResource("TextMuted");

        // shadow window
        if (g.L >= 0 && g.R > g.L)
        {
            var band = new Rectangle { Width = X(g.R) - X(g.L), Height = ph, Fill = new SolidColorBrush(Color.FromArgb(0x26, 0x28, 0xC9, 0x96)) };
            Canvas.SetLeft(band, X(g.L)); Canvas.SetTop(band, padT); Chart.Children.Add(band);
        }

        // grid + axis labels
        for (int mv = 0; mv <= 2500; mv += 500)
        {
            Chart.Children.Add(new Line { X1 = padL, X2 = padL + pw, Y1 = Ymv(mv), Y2 = Ymv(mv), Stroke = grid, StrokeThickness = 1 });
            AddText(mv.ToString(), 2, Ymv(mv) - 7, muted);
        }
        for (double n = 0; n <= 1.0001; n += 0.25)
            AddText(n.ToString("0.00", CultureInfo.InvariantCulture), padL + pw + 4, Yn(n) - 7, new SolidColorBrush(Color.FromRgb(0xA8, 0x4A, 0x4A)));
        for (int px = 0; px <= 127; px += 16)
        {
            Chart.Children.Add(new Line { X1 = X(px), X2 = X(px), Y1 = padT, Y2 = padT + ph, Stroke = grid, StrokeThickness = 1, Opacity = 0.5 });
            AddText(px.ToString(), X(px) - 6, padT + ph + 3, muted);
        }
        // the zone the dirt check looks at (firmware 1.0.11+: px 32..110)
        foreach (int px in new[] { 32, 110 })
            Chart.Children.Add(new Line { X1 = X(px), X2 = X(px), Y1 = padT + ph - 6, Y2 = padT + ph, Stroke = muted, StrokeThickness = 2 });

        // dip markers
        if (g.RefDirtPx >= 0) Marker(X(g.RefDirtPx), padT, ph, (Brush)FindResource("Warning"), $"ref {g.RefDirt:0}%", 14);
        if (g.DirtPx >= 0)    Marker(X(g.DirtPx),    padT, ph, (Brush)FindResource("Danger"),  $"empty {g.Dirt:0}%", 0);

        if (g.HasRef)  Poly(g.Ref,  v => Ymv(v), X, Color.FromRgb(0x9A, 0xA3, 0xB5), 1.5);
        if (g.HasDark) Poly(g.Dark, v => Ymv(v), X, Color.FromRgb(0x5B, 0x64, 0x78), 1.5);
        Poly(g.Raw, v => Ymv(v), X, Color.FromRgb(0x4C, 0x8D, 0xF6), 2);
        if (g.HasRef)  Poly(g.Norm, v => Yn(v / 1000.0), X, Color.FromRgb(0xE8, 0x54, 0x54), 1.5);
    }

    private void Poly(int[] a, Func<double, double> y, Func<double, double> x, Color c, double th)
    {
        if (a.Length < 2) return;
        var pl = new Polyline { Stroke = new SolidColorBrush(c), StrokeThickness = th, StrokeLineJoin = PenLineJoin.Round };
        for (int i = 0; i < a.Length; i++) pl.Points.Add(new Point(x(i), y(a[i])));
        Chart.Children.Add(pl);
    }

    private void Marker(double x, double top, double ph, Brush b, string label, double dy)
    {
        Chart.Children.Add(new Line { X1 = x, X2 = x, Y1 = top, Y2 = top + ph, Stroke = b, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 3, 3 } });
        AddText(label, x + 3, top + 2 + dy, b);
    }

    private void AddText(string s, double x, double y, Brush b)
    {
        var t = new TextBlock { Text = s, FontSize = 10, Foreground = b };
        Canvas.SetLeft(t, x); Canvas.SetTop(t, y);
        Chart.Children.Add(t);
    }

    // ---------------------------------------------------------------- commands

    private async Task SendAsync(string cmd)
    {
        try
        {
            using var resp = await Http.GetAsync(_baseUrl() + "/gauge/cmd?c=" + Uri.EscapeDataString(cmd));
            if (!resp.IsSuccessStatusCode)
                MsgText.Text = $"{cmd}: refused by the master ({(int)resp.StatusCode})";
        }
        catch (Exception ex)
        {
            MsgText.Text = $"{cmd}: no answer from the master ({ex.GetType().Name})";
            return;
        }
        await Task.Delay(300);
        await PollAsync();
    }

    /// <summary>Reference and dark must be taken with nothing in the gorge and the motor still.</summary>
    private bool EmptyGorgeOrSay(string what)
    {
        if (_last == null)
        {
            MessageBox.Show(this, "No reading from the master yet.", what, MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        if (_motorMoving())
        {
            MessageBox.Show(this, "The motor is running. Stop the scan first.", what, MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        if (_last.Ok)
        {
            MessageBox.Show(this, "There is a line (or a pin) in the gorge: the sensor sees a shadow.\n\nRemove it first.",
                            what, MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        return true;
    }

    private bool Confirm(string text, string title) =>
        MessageBox.Show(this, text, title, MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel)
        == MessageBoxResult.OK;

    private async void Ref_Click(object sender, RoutedEventArgs e)
    {
        const string t = "New reference";
        if (!EmptyGorgeOrSay(t)) return;
        if (!Confirm("Take a new reference (gauge_ref)?\n\n• gorge EMPTY\n• door CLOSED, as during a scan\n\n" +
                     "It overwrites the saved reference. Every later reading is divided by it.", t)) return;
        _hist.Clear();
        await SendAsync("gauge_ref");
    }

    private async void Dark_Click(object sender, RoutedEventArgs e)
    {
        const string t = "New dark frame";
        if (!EmptyGorgeOrSay(t)) return;
        if (!Confirm("Take a new dark frame (gauge_dark, laser off)?\n\n• gorge EMPTY\n• door CLOSED\n\n" +
                     "It overwrites the saved one. Take a new reference right after it.", t)) return;
        await SendAsync("gauge_dark");
    }

    private async void Cal_Click(object sender, RoutedEventArgs e)
    {
        const string t = "Calibrate with pin";
        var s = PinBox.Text.Trim();
        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var mm)
         && !double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out mm) || mm < 0.2 || mm > 5)
        {
            MessageBox.Show(this, "Type the pin diameter in mm (0.2 – 5).", t, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_last is { Ok: false })
        {
            MessageBox.Show(this, "The sensor sees no shadow: put the pin in the gorge first.", t, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var arg = mm.ToString("0.0000", CultureInfo.InvariantCulture);
        if (!Confirm($"Add a calibration point with the {arg} mm pin (gauge_cal {arg})?\n\nThe pin must be still in the gorge.", t)) return;
        await SendAsync("gauge_cal " + arg);
    }

    private async void CalReset_Click(object sender, RoutedEventArgs e)
    {
        const string t = "Reset calibration";
        if (!Confirm("Delete ALL calibration points (gauge_calreset)?\n\nDiameters will be uncalibrated until new pins are measured.", t)) return;
        await SendAsync("gauge_calreset");
    }

    private async void Stat_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(StatBox.Text.Trim(), out var n) || n < 10 || n > 5000) n = 200;
        StatBox.Text = n.ToString();
        await SendAsync("gauge_stat " + n);
    }

    private async void Status_Click(object sender, RoutedEventArgs e) => await SendAsync("gauge_status");

    private void ResetRep_Click(object sender, RoutedEventArgs e) { _hist.Clear(); RepText.Text = "—"; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_lastJson == null) return;
        var dlg = new SaveFileDialog
        {
            Title = "Save sensor snapshot",
            Filter = "JSON|*.json",
            FileName = $"gauge_{DateTime.Now:yyyy-MM-dd_HHmmss}.json",
            InitialDirectory = _lastSaveDir ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dlg.ShowDialog(this) != true) return;
        File.WriteAllText(dlg.FileName, _lastJson);
        _lastSaveDir = System.IO.Path.GetDirectoryName(dlg.FileName);
        MsgText.Text = "Saved " + dlg.FileName;
    }
}
