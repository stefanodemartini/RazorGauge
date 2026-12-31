using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using MessageBox = System.Windows.MessageBox;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// The toolbar menus Compare, Generate, Reference and View (Stefano 31/12/2026): commands of the same
/// family were spread over the toolbar, the side panels and the log row. What cannot be done yet stays
/// in the menu, greyed, and says what is missing (same rule as Export).
/// </summary>
public partial class MainWindow
{
    private static ContextMenu MenuUnder(UIElement button) =>
        new() { PlacementTarget = button, Placement = PlacementMode.Bottom };

    /// <summary>Adds an entry; <paramref name="missing"/> not empty = greyed, with that reason.</summary>
    private static MenuItem AddTo(ItemsControl menu, string text, Action run, string? missing = null, string? tip = null)
    {
        var i = new MenuItem
        {
            // TextBlock: "_" in a file name is not an access key
            Header = new TextBlock { Text = missing == null ? text : $"{text}  ({missing})" },
            IsEnabled = missing == null,
            ToolTip = tip,
        };
        i.Click += (_, _) => run();
        menu.Items.Add(i);
        return i;
    }

    // ── Compare ──────────────────────────────────────────────────────────────

    private void CompareMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = MenuUnder(CompareBtn);
        if (_kind == TabKind.Project)
        {
            foreach (var l in _linkedAnalyses)
            {
                long id = l.Id;
                AddTo(m, $"🔬  Overlay linked analysis — {LinkedText(l)}", () => OverlayArchivedLine(id));
                AddTo(m, "        open it in its own tab", () => ShellWindow.OpenArchiveLine(id));
            }
            if (_linkedAnalyses.Count > 0) m.Items.Add(new Separator());
            AddTo(m, "🗄  Overlay a line from the archive…", () =>
            {
                var dlg = new ArchivePickDialog("Compare with an archived line",
                    prompt: "Pick the archived line to lay over this design.") { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() == true && dlg.PickedId is long id) OverlayArchivedLine(id);
            });
            AddTo(m, "📐  Overlay another project (.flp)…", PickOverlayProject);
        }
        else
        {
            bool scan = _vm.Points.Count(p => p.FilteredY > 0) >= 2;
            string linked = _archiveLine?.ProjectPath ?? "";
            if (linked.Length > 0)
            {
                AddTo(m, $"📐  Overlay the linked project — {ProjectLink.NameOf(linked)}", () => OverlayProjectFile(linked, designIfAny: true),
                      File.Exists(linked) ? null : "file not found", linked);
            }
            AddTo(m, linked.Length > 0 ? "📐  Overlay another project (.flp)…" : "📐  Overlay a project (.flp)…", PickOverlayProject);
            AddTo(m, "📊  Compare with other scans of the archive…", CompareScans, scan ? null : "no scan yet",
                  "Separate window, with the differences between the scans");
        }
        AddTo(m, "📄  Overlay a CSV file…", ImportCsv);
        m.Items.Add(new Separator());
        int n = _importedSeries.Count;
        AddTo(m, n > 1 ? $"✕  Remove all {n} overlays" : "✕  Remove the overlay", ClearOverlays, n > 0 ? null : "none shown");
        m.IsOpen = true;
    }

    private static string LinkedText(ArchivedLine l)
    {
        var s = l.Stats;
        var parts = new List<string> { l.DisplayName, $"scanned {l.ScannedAt.ToLocalTime():dd/MM/yyyy}" };
        if (s.Grains30Ft is double g) parts.Add($"{g:0} gr (30 ft)");
        if (s.SinkHeadIns is double h) parts.Add($"head {MeasuredLineAnalysis.SinkText(h)}");
        else if (s.SinkWholeIns is double w) parts.Add(MeasuredLineAnalysis.SinkText(w));
        else parts.Add("not weighed");
        return string.Join("  ·  ", parts);
    }

    /// <summary>Lays an archived line over the design: the stretch that was analysed, like everywhere else.</summary>
    private void OverlayArchivedLine(long id)
    {
        ArchivedLine? line;
        try { line = LineArchive.Get(id); }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not read the archive:\n{ex.Message}", "Line Archive", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        if (line == null) { UiStatus = "That line is no longer in the archive"; return; }
        var scan = LineArchive.ScanOf(line);
        if (scan.Count < 2) { UiStatus = $"{line.DisplayName} has no profile to overlay"; return; }
        AddOverlays(line.DisplayName, new ImportedSeries
        {
            Name = $"{line.DisplayName} {line.ScannedAt.ToLocalTime():dd/MM/yyyy} (scan)",
            Xs = scan.Select(p => p.X).ToArray(),
            Ys = scan.Select(p => p.D).ToArray(),
        });
    }

    /// <summary>Adds comparison series to the chart; one already there (same name and points) is not added twice.</summary>
    private void AddOverlays(string what, params ImportedSeries[] series)
    {
        int added = 0;
        foreach (var s in series)
        {
            if (_importedSeries.Any(o => o.Name == s.Name && o.Xs.SequenceEqual(s.Xs) && o.Ys.SequenceEqual(s.Ys))) continue;
            s.Color = PickImportColor(_importedSeries.Count);
            _importedSeries.Add(s);
            added++;
        }
        // Scan overlays follow the scan layer: one asked for while it is hidden would not be seen.
        bool shown = !_showScanLayer;
        if (shown) SetShowScanLayer(true);
        if (added > 0) MarkDirty();
        RefreshPlot();
        FitAfterRefresh();
        RefreshStatusBar();
        UiStatus = added == 0 ? $"{what} is already shown" : $"Overlay loaded: {what}  ({added} series)";
    }

    // ── Use this line (analysis) ─────────────────────────────────────────────

    private void UseLineMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = MenuUnder(UseLineBtn);
        string? none = _vm.Points.Count(p => p.FilteredY > 0) >= 2 ? null : "no scan yet";
        AddTo(m, "📐  New project from this line…", () => NewProjectFromThisLine_Click(this, new RoutedEventArgs()), none,
              "A new project tab with this line as reference and its tapers traced as design nodes (the line is archived first if it is not yet)");
        AddTo(m, "🧩  Use it as a piece of a prototype…", () => ExportToPrototype_Click(this, new RoutedEventArgs()),
              none ?? (_vm.ScanReceiving ? "RX is ON: press STOP first" : null), "Adds this line to the pieces of the Prototype window");
        m.Items.Add(new Separator());
        string linked = _archiveLine?.ProjectPath ?? "";
        if (linked.Length == 0)
            AddTo(m, "🔗  Link to project…", LinkToProject, none,
                  "Link this analysis to the RazorBlade project (.flp) it belongs to. The link is kept in the Line Archive; the project file is not changed.");
        else
            foreach (var i in ProjectLink.Items(linked, LinkToProject, () => SetProjectLink(""), Window.GetWindow(this))) m.Items.Add(i);
        m.IsOpen = true;
    }

    // ── Generate ─────────────────────────────────────────────────────────────

    private void GenerateMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = MenuUnder(GenerateBtn);
        bool density = ProjectSegments.Any(s => s.SpecWeightGCm3 > 0);
        string? noDesign = ProjectSegments.Count == 0 ? "no design nodes yet" : density ? null : "set the material density first";
        string? family = noDesign ?? (_currentProjectPath == null ? "save the project first" : null);

        AddTo(m, "⚖  IsoSink — compensate for a uniform sink speed…", () => RunCompensate(null, null),
              _isCompensatedDerivative ? "this file is already an IsoSink line: use the original design"
              : noDesign ?? (_lineType == LineDensityClass.Floating ? "floating line" : null),
              "Solves the IsoSink profile and writes it to its own file; this design is left untouched");
        m.Items.Add(new Separator());
        AddTo(m, "Family by line class (#)…", () => GenerateLineFamily_Click(this, new RoutedEventArgs()), family,
              "Same taper shape and material, scaled to the grain weight of each AFTMA class (#1–#14)");
        AddTo(m, "Family by sink speed…", () => GenerateSinkSpeedFamily_Click(this, new RoutedEventArgs()), family,
              "Same shape at other target sink speeds: the density is computed, the diameters follow");
        AddTo(m, "Family by density…", () => GenerateDensityFamily_Click(this, new RoutedEventArgs()), family,
              "From the materials you have: pick the densities, the diameters and the sink speed follow");
        m.IsOpen = true;
    }

    // ── Reference ────────────────────────────────────────────────────────────

    private void ReferenceMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = MenuUnder(ReferenceBtn);
        bool has = _vm.Points.Count > 0;
        string? none = has ? null : "no reference line";
        string? iso = _isCompensatedDerivative || _inCompMode ? "IsoSink file: use the original design" : null;

        AddTo(m, has ? "🗄  Replace with another archived line…" : "🗄  Choose from the archive…", () => ReferenceLine_Click(this, new RoutedEventArgs()));
        m.Items.Add(new Separator());
        AddTo(m, "📐  Trace its tapers as design nodes…", () => FitFromScan_Click(this, new RoutedEventArgs()), none ?? iso,
              "Straight segments along the reference become the design nodes (editable as usual, undoable)");
        AddTo(m, "⇐  Copy its density into the design…", () => FromMeasuredLine_Click(this, new RoutedEventArgs()),
              none ?? iso ?? (_measuredLine is not { HasDensity: true } ? "the line was not weighed"
                              : ProjectSegments.Count == 0 ? "no design nodes yet" : null),
              "The measured density (whole line, core included) becomes the compound for this design's core, keeping the measured mass");
        m.Items.Add(new Separator());
        var show = AddTo(m, "Show the reference", () => ToggleScanLayer(!_showScanLayer), none);
        show.IsChecked = has && _showScanLayer;
        if (_vm.Points.Count > 1 && !_referenceArchived)
            AddTo(m, "🗄  Put it in the Line Archive…", () => ArchiveReference_Click(this, new RoutedEventArgs()),
                  tip: "This project's reference scan is not in the archive yet (older project file)");
        AddTo(m, "✕  Remove the reference", () => ClearScan_Click(this, new RoutedEventArgs()), none,
              "The design is kept; the archived line is not touched");
        m.IsOpen = true;
    }

    // ── View ─────────────────────────────────────────────────────────────────

    private void ViewBtn_Click(object sender, RoutedEventArgs e) => ViewPopup.IsOpen = true;

    private void ViewPopup_Opened(object sender, EventArgs e) => ViewBtn.IsHitTestVisible = false;

    /// <summary>The click on the button that closes the popup must not open it again.</summary>
    private void ViewPopup_Closed(object sender, EventArgs e) =>
        Dispatcher.InvokeAsync(() => ViewBtn.IsHitTestVisible = true, DispatcherPriority.Background);

    private void ShowScanToggle_Click(object sender, RoutedEventArgs e) => ToggleScanLayer(ShowScanToggle.IsChecked ?? true);

    private void ToggleScanLayer(bool show)
    {
        SetShowScanLayer(show);
        RefreshPlot();
        string what = _kind == TabKind.Project ? "Reference line" : "Scan";
        UiStatus = _showScanLayer ? $"{what} visible" : $"{what} hidden (scan overlays too)";
    }
}
