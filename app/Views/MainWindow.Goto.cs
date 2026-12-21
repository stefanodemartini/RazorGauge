using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ScottPlot;
using MessageBox = System.Windows.MessageBox;
using ScottColor = ScottPlot.Color;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// GOTO POS (21/12/2026): bring a precise point of the line under the laser, starting from the current position,
/// from zero (Reset Position) or from a known point (setpos, master >= 1.0.21). The motor stops on the encoder
/// (slave). While it moves, a cursor on the scan chart shows where the line is; it stays after the stop.
/// Positions are "cm of the line under the laser": the same X as the scan chart.
/// FORWARD ONLY: the motor pulls the line in the scan direction; run backwards it only slackens the line (a second
/// pulling motor on the other side would be needed). A target behind the start point is refused here, by the master
/// (>= 1.0.21) and by the slave (>= 0.6.11); a target passed by mistake is recovered by hand, then zero / known point.
/// </summary>
public partial class MainWindow
{
    private ScottPlot.Plottables.VerticalLine? _posCursorLine;
    private ScottPlot.Plottables.VerticalLine? _posTargetLine;
    private double _lastGotoTargetCm = 150;
    private double _chartRightClickX = double.NaN;

    private enum GotoStart { Here, Zero, Known }

    // ── Cursor on the chart ──────────────────────────────────────────────────

    /// <summary>Adds the position cursor (and the GOTO target) to the plot, without refreshing.
    /// Called at the end of every full redraw (plot.Clear() drops it) and on every position change.</summary>
    private void DrawPositionCursor(Plot plot)
    {
        if (_posCursorLine != null) { plot.Remove(_posCursorLine); _posCursorLine = null; }
        if (_posTargetLine != null) { plot.Remove(_posTargetLine); _posTargetLine = null; }

        if (_vm.GotoTargetCm is double tgt)
        {
            _posTargetLine = plot.Add.VerticalLine(tgt);
            _posTargetLine.Color       = new ScottColor(0xE0, 0x8A, 0x00).WithAlpha(0.85f);
            _posTargetLine.LineWidth   = 1.5f;
            _posTargetLine.LinePattern = LinePattern.Dashed;
        }
        if (_vm.PositionCursorCm is double pos)
        {
            _posCursorLine = plot.Add.VerticalLine(pos);
            _posCursorLine.Color     = new ScottColor(0xD0, 0x10, 0x60);
            _posCursorLine.LineWidth = 2f;
            // One label under the X axis (a label above the plot is clipped; arrows are not in the chart font)
            _posCursorLine.Text      = _vm.GotoTargetCm is double t2 ? $"{pos:0.00} cm  (target {t2:0.00})" : $"{pos:0.00} cm";
        }
    }

    /// <summary>Position or target changed: move the cursor only, no full redraw (up to 5 times a second).</summary>
    private void UpdatePositionCursor()
    {
        if (!_plotInitialized) return;
        DrawPositionCursor(PlotControl.Plot);
        PlotControl.Refresh();
    }

    /// <summary>After resetpos/setpos: the cursor goes where the device says the line is.</summary>
    private async Task RefreshPositionCursorFromDeviceAsync()
    {
        await Task.Delay(300);
        _vm.SetPositionCursor(await ReadDevicePositionCmAsync());
    }

    // ── Right click on the chart: "Go to here" ───────────────────────────────

    private void InitGotoChartMenu()
    {
        PlotControl.PreviewMouseRightButtonDown += (_, e) =>
        {
            var p = e.GetPosition(PlotControl);
            _chartRightClickX = PlotControl.Plot.GetCoordinates(new Pixel((float)p.X, (float)p.Y)).X;
        };
        PlotControl.Menu?.Add("Go to here (GOTO)…", _ =>
        {
            if (double.IsNaN(_chartRightClickX)) return;
            Dispatcher.InvokeAsync(() => RunGotoAsync(Math.Round(Math.Max(0, _chartRightClickX), 1)));
        });
    }

    // ── GOTO ─────────────────────────────────────────────────────────────────

    private void Goto_Click(object sender, RoutedEventArgs e) => _ = RunGotoAsync(null);

    private async Task RunGotoAsync(double? presetTarget)
    {
        if (!_vm.CanControl)
        {
            MessageBox.Show("GOTO needs the device connected and no GOTO running.", "Go To Position",
                            MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var devicePos = await ReadDevicePositionCmAsync();
        var choice = AskGoto(devicePos, presetTarget ?? _lastGotoTargetCm);
        if (choice is not var (start, knownCm, target)) return;
        _lastGotoTargetCm = target;

        // 1. Starting point
        double? from = devicePos;
        if (start == GotoStart.Zero)
        {
            if (!await Send("resetpos")) { UiStatus = "Reset Position not sent — GOTO cancelled"; return; }
            await Task.Delay(300);
            from = await ReadDevicePositionCmAsync();
            // After resetpos the mark sits on the wheel axis, a few cm before the laser (MEAS_OFFSET_CM = 2.8 in 1.0.21).
            if (from is not double z || Math.Abs(z) > 5)
            {
                MessageBox.Show($"After Reset Position the device reads {(from is double f ? $"{f:0.00} cm" : "nothing")}.\nGOTO cancelled.",
                                "Go To Position", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        else if (start == GotoStart.Known)
        {
            if (!await Send($"setpos {knownCm.ToString("0.00", CultureInfo.InvariantCulture)}"))
            { UiStatus = "setpos not sent — GOTO cancelled"; return; }
            await Task.Delay(300);
            from = await ReadDevicePositionCmAsync();
            if (from is not double k || Math.Abs(k - knownCm) > 0.05)
            {
                MessageBox.Show(
                    $"The device did not take the known position {knownCm:0.00} cm " +
                    $"(it reads {(from is double f ? $"{f:0.00} cm" : "nothing")}).\n\n" +
                    "setpos needs master firmware 1.0.21 or later, and is refused during a scan.\nGOTO cancelled.",
                    "Go To Position", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        if (from is double f0) _vm.SetPositionCursor(f0);

        // 2. Forward only: the dialog already checked the start it knew; this catches a start read only now.
        if (from is double f1 && target < f1 - 0.05)
        {
            MessageBox.Show(BehindText(target, f1), "Go To Position", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 3. Go
        if (await Send($"goto {target.ToString("0.00", CultureInfo.InvariantCulture)}"))
            UiStatus = $"GOTO {target:0.00} cm" + (from is double f2 ? $" from {f2:0.00} cm" : "");
        else
            UiStatus = "GOTO not sent";
    }

    private static string BehindText(double target, double from) =>
        $"The target {target:0.00} cm is BEHIND the line ({from:0.00} cm).\n\n" +
        "The motor only pulls the line forward: it cannot bring it back.\n" +
        "Pull the line back by hand, then start from \"zero\" (mark 0 on the wheel axis) " +
        "or from a \"known point\".";

    /// <summary>The GOTO dialog: starting point and target. Null = cancelled.</summary>
    private (GotoStart start, double knownCm, double target)? AskGoto(double? devicePos, double initialTarget)
    {
        var fg = Brushes.Gainsboro;
        var win = new Window
        {
            Title = "Go To Position", SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window.GetWindow(this),
            Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1A, 0x1E, 0x2A)),
        };
        var panel = new StackPanel { Margin = new Thickness(16), MinWidth = 360 };
        TextBlock Label(string t, double top = 0) => new() { Text = t, Foreground = fg, Margin = new Thickness(0, top, 0, 4), TextWrapping = TextWrapping.Wrap, MaxWidth = 420 };

        panel.Children.Add(Label(devicePos is double dp
            ? $"Line under the laser now: {dp:0.00} cm"
            : "Line position now: unknown (device /encoder not reachable)"));

        panel.Children.Add(Label("Start from:", 8));
        var rbHere  = new RadioButton { Content = devicePos is double d1 ? $"here ({d1:0.00} cm, as the encoder reads it)" : "here (as the encoder reads it)",
                                        Foreground = fg, IsChecked = true, Margin = new Thickness(8, 2, 0, 2) };
        var rbZero  = new RadioButton { Content = "zero: I have put the line mark 0 on the wheel axis (Reset Position)", Foreground = fg, Margin = new Thickness(8, 2, 0, 2) };
        var knownRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 2, 0, 2) };
        var rbKnown = new RadioButton { Content = "known point: the line under the laser is at ", Foreground = fg, VerticalAlignment = VerticalAlignment.Center };
        var knownBox = new TextBox { Text = (devicePos ?? 0).ToString("0.00"), Width = 80, IsEnabled = false };
        knownRow.Children.Add(rbKnown); knownRow.Children.Add(knownBox);
        knownRow.Children.Add(new TextBlock { Text = " cm", Foreground = fg, VerticalAlignment = VerticalAlignment.Center });
        rbKnown.Checked   += (_, _) => { knownBox.IsEnabled = true; knownBox.Focus(); knownBox.SelectAll(); };
        rbKnown.Unchecked += (_, _) => knownBox.IsEnabled = false;
        panel.Children.Add(rbHere); panel.Children.Add(rbZero); panel.Children.Add(knownRow);
        panel.Children.Add(new TextBlock { Text = "The motor pulls the line forward only: the target must be ahead of the start. " +
                                                  "A target passed cannot be recovered with the motor.",
                                           Foreground = Brushes.Gray, FontSize = 11, TextWrapping = TextWrapping.Wrap, MaxWidth = 420,
                                           Margin = new Thickness(0, 4, 0, 0) });

        panel.Children.Add(Label("Target — point of the line to bring under the laser (cm):", 10));
        var box = new TextBox { Text = initialTarget.ToString("0.00"), Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        panel.Children.Add(box);
        if (_vm.Points.Count > 0)
        {
            double min = _vm.Points.Min(p => p.X), max = _vm.Points.Max(p => p.X);
            panel.Children.Add(new TextBlock { Text = $"Scan on the chart: {min:0} – {max:0} cm", Foreground = Brushes.Gray,
                                               FontSize = 11, Margin = new Thickness(0, 4, 0, 0) });
        }

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var ok = new Button { Content = "Go", Width = 70, IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
        var cancel = new Button { Content = "Cancel", Width = 70, IsCancel = true };
        double target = 0, known = 0;
        ok.Click += (_, _) =>
        {
            if (!TryParseDouble(box.Text, out target) || target < 0)
            { MessageBox.Show(win, "Target: a number of cm, 0 or more.", "Go To Position"); return; }
            if (rbKnown.IsChecked == true && (!TryParseDouble(knownBox.Text, out known) || known < 0))
            { MessageBox.Show(win, "Known point: a number of cm, 0 or more.", "Go To Position"); return; }
            // Forward only. After Reset Position the line is a few cm before 0, so every target >= 0 is ahead.
            double? startCm = rbKnown.IsChecked == true ? known : rbHere.IsChecked == true ? devicePos : null;
            if (startCm is double sc && target < sc - 0.05)
            { MessageBox.Show(win, BehindText(target, sc), "Go To Position", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            win.DialogResult = true;
        };
        buttons.Children.Add(ok); buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        win.Content = panel;
        win.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        if (win.ShowDialog() != true) return null;

        var start = rbZero.IsChecked == true ? GotoStart.Zero : rbKnown.IsChecked == true ? GotoStart.Known : GotoStart.Here;
        return (start, known, target);
    }
}
