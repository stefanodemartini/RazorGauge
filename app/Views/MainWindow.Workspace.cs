using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using MessageBox = System.Windows.MessageBox;

namespace DiametroLineaDesktop.Views;

/// <summary>What a tab is. It never holds both: an analysis is not a project.</summary>
public enum TabKind
{
    /// <summary>Blank tab: the start page asks which.</summary>
    None,
    /// <summary>An existing line (another maker's, or a RazorBlade line after production): scan, weigh,
    /// density and sink speed. Saved in the Line Archive, never as a project file.</summary>
    Analysis,
    /// <summary>A RazorBlade design for production, saved as .flp. Its scan is the reference line: a
    /// read-only copy of an archived line (or the scan of an older project file).</summary>
    Project,
}

/// <summary>
/// ANALYSIS vs PROJECT (Stefano 23/12/2026): "the two phases look mixed up". The Design Mode switch is
/// gone; a tab is one kind or the other for good, with its own colour, badge and tools. Decisions:
/// two kinds of tab; analysis → archive, .flp = project (+ reference line); scanning only in an
/// analysis (the production check is an analysis compared with its project); older .flp with scan and
/// nodes open as a project whose scan is the reference, offered to the archive if it is not there.
/// </summary>
public partial class MainWindow
{
    public static readonly SolidColorBrush AnalysisBrush = Frozen("#2BB3C0");
    public static readonly SolidColorBrush ProjectBrush  = Frozen("#E8913A");

    private static SolidColorBrush Frozen(string hex)
    {
        var b = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    public static SolidColorBrush? KindBrush(TabKind k) =>
        k == TabKind.Analysis ? AnalysisBrush : k == TabKind.Project ? ProjectBrush : null;

    private TabKind _kind = TabKind.None;
    public TabKind Kind => _kind;

    /// <summary>Set before the tab loads: start it as a new analysis / new project.</summary>
    public TabKind? PendingKind { get; set; }

    /// <summary>Project only: its reference scan is already in the Line Archive.</summary>
    private bool _referenceArchived;

    /// <summary>The kind a project file opens as: design nodes = project; only a scan = analysis.</summary>
    private static TabKind KindOf(FlyLineProject p) =>
        p.DesignNodes.Count > 0 || p.ScanPoints.Count == 0 ? TabKind.Project : TabKind.Analysis;

    private void SetKind(TabKind k)
    {
        bool changed = _kind != k;
        _kind = k;
        _designMode = k == TabKind.Project;
        // Scanning happens only in an analysis: a project tab gives the gauge up (a blank tab that
        // auto-connected at start-up and became a project; it has no scan, nothing is running).
        if (k == TabKind.Project && (_vm.IsConnected || _vm.IsRetrying)) _ = _vm.DisconnectAsync();
        ApplyDesignMode();
        if (changed) OnPropertyChanged(nameof(Kind));
        UpdateProjectTitle();
    }

    /// <summary>The kind-specific part of the UI; ApplyDesignMode calls it.</summary>
    private void ApplyKindUi()
    {
        if (StartPanel == null) return;
        UpdateGaugeScanUi();
        UpdateArchiveUi();   // the Save tooltip follows the kind
        bool analysis = _kind != TabKind.Project;

        StartPanel.Visibility = _kind == TabKind.None ? Visibility.Visible : Visibility.Collapsed;
        ExportBtn.Visibility = _kind == TabKind.None ? Visibility.Collapsed : Visibility.Visible;
        var brush = KindBrush(_kind);
        KindBadge.Visibility = brush == null ? Visibility.Collapsed : Visibility.Visible;
        if (brush != null)
        {
            KindBadge.Background = brush;
            KindBadgeText.Text = _kind == TabKind.Analysis ? "🔬 ANALYSIS · existing line" : "📐 PROJECT · RazorBlade design";
            KindBadge.ToolTip = _kind == TabKind.Analysis
                ? "This tab analyses an existing line: scan, weight, density, sink speed. Save puts it in the Line Archive."
                : "This tab is a RazorBlade project for production, saved as a .flp. The magenta outline is its reference line (read-only).";
        }
        HeaderBorder.BorderBrush = brush ?? (System.Windows.Media.Brush)FindResource("BorderBrush2");
        HeaderBorder.BorderThickness = new Thickness(0, 0, 0, brush == null ? 1 : 3);

        // Analysis: the gauge tools; a project has none of them.
        ResetPositionBtn.Visibility = analysis ? Visibility.Visible : Visibility.Collapsed;
        ResetAllBtn.Visibility      = analysis ? Visibility.Visible : Visibility.Collapsed;
        // Project: Save As makes another .flp; an analysis lives in the archive.
        SaveAsBtn.Visibility        = analysis ? Visibility.Collapsed : Visibility.Visible;
        PrototypeBtn.Visibility     = analysis ? Visibility.Collapsed : Visibility.Visible;

        OverlayProjectBtn.Content = analysis ? "Compare with project…" : "Overlay Project";
        OverlayProjectBtn.ToolTip = analysis
            ? "Production check: lay a RazorBlade project (.flp) over this line to compare design and measured profile"
            : "Load another .flp project as a comparison overlay (design profile + reference line)";
        ClearScanBtn.Content = analysis ? "Clear Scan" : "Remove reference";
        ClearScanBtn.ToolTip = analysis
            ? "Discard the scan data in the app only — the master and the position are not touched"
            : "Remove the reference line from this project (the design is kept; the archived line is not touched)";
        SetShowScanLayer(_showScanLayer, updateToggle: true);

        ArchiveReferenceBtn.Visibility = !analysis && _vm.Points.Count > 1 && !_referenceArchived
            ? Visibility.Visible : Visibility.Collapsed;
    }

    // ── Start page and New ───────────────────────────────────────────────────

    private void StartAnalysis_Click(object sender, RoutedEventArgs e) => NewOfKind(TabKind.Analysis);
    private void StartProject_Click(object sender, RoutedEventArgs e) => NewOfKind(TabKind.Project);

    /// <summary>Third choice of the start page (Stefano 31/12/2026). A prototype is not a kind of tab: it lives
    /// in its own window, so this tab stays as it is.</summary>
    private void StartPrototype_Click(object sender, RoutedEventArgs e)
    {
        ShowPrototypeWindow();
        _prototypeWindow!.NewPrototype();
    }

    private void OpenPrototype_Click(object sender, RoutedEventArgs e)
    {
        System.IO.Directory.CreateDirectory(PrototypeAssembler.DefaultFolder);
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = PrototypeAssembler.FileFilter,
            InitialDirectory = PrototypeAssembler.DefaultFolder,
        };
        if (dlg.ShowDialog() == true) OpenFileInTab(dlg.FileName);
    }

    private void NewMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = NewBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        var a = new MenuItem { Header = "🔬  New analysis — scan an existing line" };
        a.Click += (_, _) => NewOfKind(TabKind.Analysis);
        var p = new MenuItem { Header = "📐  New project — RazorBlade line" };
        p.Click += (_, _) => NewOfKind(TabKind.Project);
        m.Items.Add(a);
        m.Items.Add(p);
        var t = new MenuItem { Header = "🧩  New prototype — from pieces of existing lines" };
        t.Click += StartPrototype_Click;
        m.Items.Add(t);
        m.IsOpen = true;
    }

    /// <summary>What is rarely needed on the gauge (31/12/2026). RX by hand is for a line pulled without the motor.</summary>
    private void GaugeMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = GaugeBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Add(string text, RoutedEventHandler run, bool enabled)
        {
            var i = new MenuItem { Header = text, IsEnabled = enabled };
            i.Click += run;
            m.Items.Add(i);
        }
        Add("RX ON — record without the motor (line pulled by hand)", ScanOn_Click, _vm.CanEnableScan);
        Add("RX OFF — stop recording, the motor is not touched", ScanOff_Click, _vm.ScanReceiving);
        m.Items.Add(new Separator());
        Add("Ask the motor status", MotorStatus_Click, _vm.IsConnected);
        m.IsOpen = true;
    }

    /// <summary>All the exports of this tab in one menu (Stefano 28/12/2026: they were in different
    /// places). What cannot be exported yet is greyed and says what is missing.</summary>
    private void ExportMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = ExportBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Add(string text, RoutedEventHandler run, bool ready, string missing)
        {
            var i = new MenuItem { Header = ready ? text : $"{text}  ({missing})", IsEnabled = ready };
            i.Click += run;
            m.Items.Add(i);
        }
        bool scan = _vm.Points.Count > 0;
        if (_kind == TabKind.Project)
        {
            bool segs = ProjectSegments.Count > 0;
            Add("PDF — design sheet…", ExportPdf_Click, segs, "no segments yet");
            Add("CSV — design segments…", ExportSegmentsCsv_Click, segs, "no segments yet");
            if (scan) Add("CSV — reference scan…", ExportCsv_Click, true, "");
            Add("PNG — chart…", ExportPng_Click, segs || scan, "nothing to show yet");
        }
        else
        {
            Add("PDF — analysis sheet…", MeasuredPdf_Click, scan && _measuredResult != null,
                scan ? "set the density first: ⚖ From weight" : "no scan yet");
            Add("CSV — scan points…", ExportCsv_Click, scan, "no scan yet");
            Add("PNG — chart…", ExportPng_Click, scan, "no scan yet");
            m.Items.Add(new Separator());
            Add("🧩 Prototype — use this line as a piece…", ExportToPrototype_Click, scan && !_vm.ScanReceiving,
                scan ? "RX is ON: press STOP first" : "no scan yet");
        }
        m.IsOpen = true;
    }

    /// <summary>A tab of the other kind with something in it is left alone: the new one gets its own tab.</summary>
    private bool BelongsInAnotherTab(TabKind k) =>
        _kind != TabKind.None && _kind != k && (!IsBlank || _vm.IsConnected);   // an analysis holding the gauge keeps it

    private void NewOfKind(TabKind k)
    {
        if (BelongsInAnotherTab(k))
        {
            ShellWindow.OpenNewTab(new MainWindow { PendingKind = k }, Window.GetWindow(this));
            return;
        }
        if (k == TabKind.Project) NewProjectHere();
        else NewAnalysisHere();
    }

    private void RunPendingKind()
    {
        if (PendingKind is not TabKind k) return;
        PendingKind = null;
        if (k == TabKind.Project)
        {
            // Cancelled name: the tab stays blank (start page).
            NewProjectHere();
        }
        else NewAnalysisHere();
    }

    private void NewAnalysisHere()
    {
        if (!ConfirmDiscardIfDirty()) return;
        ClearProjectState();
        UpdateCompModeUI();
        _projectName        = "Untitled";
        _projectCreatedAt   = DateTime.UtcNow;
        _currentProjectPath = null;
        _isDirty            = false;
        SetKind(TabKind.Analysis);
        RefreshPlot();
        RefreshStatusBar();
        TakeGaugeIfFree();
        UiStatus = "New analysis: Reset Position, then SCAN. ⚖ From weight for the density; Save puts the line in the Line Archive.";
    }

    // ── The scan still in the gauge's memory: offered, never opened by itself (28/12/2026) ───

    private void UpdateGaugeScanUi()
    {
        if (RecoverScanStartBtn == null) return;
        int n = _vm.GaugeScanPoints;
        bool offer = n > 1 && _vm.IsConnected && _vm.Points.Count == 0;
        RecoverScanStartBtn.Content = RecoverScanBtn.Content = $"↻ Last scan in the gauge ({n} points)";
        RecoverScanStartBtn.Visibility = offer && _kind == TabKind.None ? Visibility.Visible : Visibility.Collapsed;
        RecoverScanBtn.Visibility = offer && _kind == TabKind.Analysis ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void RecoverScan_Click(object sender, RoutedEventArgs e) => await RecoverGaugeScanAsync();

    private async Task RecoverGaugeScanAsync()
    {
        if (_vm.Points.Count > 0) return;
        _vm.Points.CollectionChanged -= Points_CollectionChanged;
        try { await _vm.LoadHistoryAsync(); }
        finally { _vm.Points.CollectionChanged += Points_CollectionChanged; }
        if (_vm.Points.Count == 0) { UiStatus = "Could not read the scan from the gauge"; return; }
        if (_kind == TabKind.None) SetKind(TabKind.Analysis);
        UpdateGaugeScanUi();
        RefreshPlot();
        RefreshMeasuredLine();
        RefreshStatusBar();
        UiStatus = $"Last scan of the gauge: {_vm.Points.Count} points. Save puts it in the Line Archive.";
    }

    /// <summary>First live points of a scan this tab did not start (app reopened while the gauge runs):
    /// the part already measured is taken from the gauge.</summary>
    private async void JoinScanInProgress()
    {
        if (_joiningScan || _vm.ScanStartedHere || _vm.Points.Count is 0 or > 3 || _kind != TabKind.Analysis
            || _archiveLine != null || _vm.GaugeScanPoints <= 1) return;
        _joiningScan = true;
        try
        {
            _vm.ScanStartedHere = true;   // from here on the gauge's scan is this tab's
            _vm.Points.CollectionChanged -= Points_CollectionChanged;
            try { await _vm.LoadScanInProgressAsync(); }
            finally { _vm.Points.CollectionChanged += Points_CollectionChanged; }
            RefreshPlot();
            QueueMeasuredRefresh();
        }
        finally { _joiningScan = false; }
    }
    private bool _joiningScan;

    /// <summary>An analysis tab connects to the gauge when no other tab holds it.</summary>
    private void TakeGaugeIfFree()
    {
        if (_vm.IsConnected || s_openViews.Any(v => v != this && v._vm.IsConnected)) return;
        _ = _vm.ConnectAsync(initiatedByUser: true);
    }

    // ── Opening files: the kind follows the file ─────────────────────────────

    /// <summary>
    /// Opens a .flp here, or in a new tab when this tab already holds something of the other kind
    /// (an analysis never turns into a project in place, nor the reverse). Asks before discarding.
    /// </summary>
    private void OpenFileInTab(string path)
    {
        if (path.EndsWith(PrototypeAssembler.FileExtension, StringComparison.OrdinalIgnoreCase))
        {
            ShowPrototypeWindow();
            _prototypeWindow!.OpenPrototype(path);
            return;
        }
        FlyLineProject project;
        try { project = ProjectService.Load(path); }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not open project:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        if (BelongsInAnotherTab(KindOf(project)))
        {
            OpenInNewTabRequested?.Invoke(this, path);
            return;
        }
        if (!ConfirmDiscardIfDirty()) return;
        try { LoadProject(project, path); }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not open project:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>After a file is loaded: its kind, and for a project whether its reference is archived.</summary>
    private void AfterFileLoaded(FlyLineProject project, string? path)
    {
        var k = KindOf(project);
        _referenceArchived = false;
        if (k == TabKind.Project && _vm.Points.Count > 1)
        {
            try
            {
                if (_templateLineUid != null && LineArchive.FindByUid(_templateLineUid) != null)
                    _referenceArchived = true;
                else if (LineArchive.FindByScan(_vm.Points) is { } hit)
                {
                    _templateLineUid = hit.Uid;   // link it; written to the file at the next save
                    _referenceArchived = true;
                }
            }
            catch { /* archive unreadable: just offer to archive */ }
        }
        SetKind(k);
        if (k == TabKind.Project && _vm.Points.Count > 1 && !_referenceArchived)
            Dispatcher.InvokeAsync(() => UiStatus =
                "This project's reference scan is not in the Line Archive — 🗄 Archive reference… to put it there",
                System.Windows.Threading.DispatcherPriority.ContextIdle);
        else if (k == TabKind.Analysis && path != null)
            Dispatcher.InvokeAsync(() => UiStatus =
                "Older file with only a scan: opened as an ANALYSIS. Save puts it in the Line Archive (the file is not changed).",
                System.Windows.Threading.DispatcherPriority.ContextIdle);
    }

    // ── Project: the reference line ──────────────────────────────────────────

    private void ReferenceLine_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ArchivePickDialog("Reference line of this project") { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true || dlg.PickedId is not long id) return;
        var line = LineArchive.Get(id);
        if (line == null) { UiStatus = "That line is no longer in the archive"; return; }
        if (_vm.Points.Count > 0 && MessageBox.Show(
                $"Replace the reference line of this project with \"{line.DisplayName}\"?\n\nThe design (nodes, materials) is not touched.",
                "Reference line", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;

        _vm.Points.CollectionChanged -= Points_CollectionChanged;
        _vm.ClearAllData();
        foreach (var p in line.ScanPoints)
            _vm.Points.Add(new MeasurementPoint { X = p.X, RawY = p.RawY, FilteredY = p.FilteredY });
        _vm.Points.CollectionChanged += Points_CollectionChanged;
        _measuredLine = line.Measured;
        _templateLineUid = line.Uid;
        _referenceArchived = true;
        SetShowScanLayer(true, updateToggle: true);
        MarkDirty();
        RefreshMeasuredLine();
        ApplyKindUi();
        RefreshPlot();
        UiStatus = $"Reference line: {line.DisplayName}" +
                   (_segmentNodes.Count == 0 ? " — 📐 Fit from reference to trace its tapers" : "") +
                   (line.Measured is { HasDensity: true } ? "; ⇐ From existing line for its density" : " (not weighed)");
    }

    private void ArchiveReference_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Points.Count(p => p.FilteredY > 0) < 2) return;
        var line = new ArchivedLine
        {
            Model = _projectName == "Untitled" ? "" : _projectName,
            ScannedAt = _projectCreatedAt,
            ImportedFrom = _currentProjectPath ?? "",
        };
        var dlg = new ArchiveLineDialog(line, "Put the reference line in the archive", "Save to archive")
            { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true) return;
        // As in the file: the archive finds it again by its points.
        line.ScanPoints = _vm.Points.Select(p => new MeasurementPoint { X = p.X, RawY = p.RawY, FilteredY = p.FilteredY }).ToList();
        line.Measured = _measuredLine is { HasData: true } ? _measuredLine : null;
        line.WaterIsSalt = _waterIsSalt;
        line.WaterTempC = _waterTempC;
        try { LineArchive.Save(line); }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not save to the archive:\n{ex.Message}", "Line Archive", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        _templateLineUid = line.Uid;
        _referenceArchived = true;
        MarkDirty();   // the project now records which archived line is its reference
        ApplyKindUi();
        ArchiveWindow.SelectIfOpen(line.Id);
        UiStatus = $"Reference archived: {line.DisplayName} — Save the project to keep the link";
    }

    // ── Analysis: copy this line ─────────────────────────────────────────────

    private void NewProjectFromThisLine_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Points.Count(p => p.FilteredY > 0) < 2) { UiStatus = "No scan yet"; return; }
        // The project's reference is an archived line: archive (or update) it first.
        if (_archiveLine is not { Id: > 0 } || _isDirty)
        {
            if (_archiveLine is not { Id: > 0 } && MessageBox.Show(
                    "The new project takes this line as its reference from the Line Archive, so it goes in the archive first.\n\nContinue?",
                    "New project from this line", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
            if (!SaveToArchive(askDetails: _archiveLine is not { Id: > 0 })) return;
        }
        ShellWindow.OpenNewProjectFromLine(_archiveLine!.Id);
    }
}
