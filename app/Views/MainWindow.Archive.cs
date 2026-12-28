using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using MessageBox = System.Windows.MessageBox;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// LINE ARCHIVE in the tab (21/12/2026). A tab can be bound to an archived line: opened from the
/// archive, or a scan saved with "Save to archive…". Then the scan view is that line's photograph and
/// Save writes the scan, the weighings and the water back to the archive (the design side of the tab
/// is not stored there: a design is a project, a .flp). "New project from this line" opens a new
/// project tab with the line as template.
/// </summary>
public partial class MainWindow
{
    /// <summary>The archived line this tab shows (metadata; the scan and density live in the tab).</summary>
    private ArchivedLine? _archiveLine;
    /// <summary>The archived line this PROJECT was started from (kept in the .flp).</summary>
    private string? _templateLineUid;

    /// <summary>Set before the tab loads: open this archived line (scan view).</summary>
    public long? PendingArchiveId { get; set; }
    /// <summary>Set before the tab loads: new project with this archived line as template.</summary>
    public long? PendingTemplateId { get; set; }

    public long? ArchiveLineId => _archiveLine?.Id is > 0 ? _archiveLine.Id : null;

    /// <summary>
    /// Radio-button group of the nozzle table, unique per tab. A fixed GroupName is shared by every
    /// tab in the same window (WPF scopes groups by visual root): checking M2 in one tab unchecked
    /// the other tabs' radios. The water and line-type radios now group by their own panel instead
    /// (a fixed name there made two tabs with different water bounce each other forever — found
    /// 21/12/2026 by the archive test, stack overflow).
    /// </summary>
    public string NozzleGroupName { get; } = "ActiveNozzle_" + Guid.NewGuid().ToString("N");

    private void RunPendingArchive()
    {
        if (PendingArchiveId is long a) { PendingArchiveId = null; LoadArchiveLine(a); }
        if (PendingTemplateId is long t) { PendingTemplateId = null; NewProjectFromLine(t); }
    }

    private void UpdateArchiveUi()
    {
        if (SaveToArchiveBtn == null) return;
        bool bound = _archiveLine is { Id: > 0 };
        SaveToArchiveBtn.Content = bound ? "🗄 Save to archive" : "🗄 Save to archive…";
        SaveToArchiveBtn.ToolTip = bound
            ? $"Write the scan, weighings and water back to the archived line \"{_archiveLine!.DisplayName}\" (also Ctrl+S / Save)"
            : "Put this scan (with its weight, density and sink speed) in the line archive";
        ArchiveDetailsBtn.Visibility = bound ? Visibility.Visible : Visibility.Collapsed;
        string project = _archiveLine?.ProjectPath ?? "";
        LinkProjectBtn.Content = new TextBlock   // a TextBlock: "_" in a file name is not an access key
        {
            Text = project.Length == 0 ? "🔗 Link to project…" : $"🔗 {ProjectLink.NameOf(project)} ▾",
            MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis,
        };
        LinkProjectBtn.ToolTip = project.Length == 0
            ? "Link this analysis to the RazorBlade project (.flp) it belongs to. The link is kept in the Line Archive; the project file is not changed."
            : project;
    }

    /// <summary>This tab's scan as it is now (saved or not) against others of the archive.</summary>
    private void CompareScans_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Points.Count(p => p.FilteredY > 0) < 2) { UiStatus = "No scan yet: scan the line first, or select several lines in the Line Archive and Compare"; return; }
        var ids = ArchivePickDialog.PickMany(Window.GetWindow(this), ArchiveLineId is long own ? new[] { own } : Array.Empty<long>());
        if (ids.Count > 0) CompareScansWindow.Open(CompareScansWindow.FromArchive(ids).Prepend(ThisScan()));
    }

    private ArchivedLine ThisScan()
    {
        var a = _archiveLine;
        var line = new ArchivedLine
        {
            Id = ArchiveLineId ?? 0,
            Brand = a?.Brand ?? "", Model = a?.Model ?? (_projectName == "Untitled" ? "This scan" : _projectName), Size = a?.Size ?? "",
            ScannedAt = a?.ScannedAt ?? _projectCreatedAt,
            WaterIsSalt = _waterIsSalt, WaterTempC = _waterTempC,
            Measured = _measuredLine is { HasData: true } ? _measuredLine : null,
            ScanPoints = _vm.Points.Select(p => new MeasurementPoint { X = p.X, RawY = p.RawY, FilteredY = p.FilteredY }).ToList(),
        };
        line.Stats = LineArchive.ComputeStats(line);
        return line;
    }

    private void LinkProject_Click(object sender, RoutedEventArgs e)
    {
        string current = _archiveLine?.ProjectPath ?? "";
        if (current.Length == 0) { LinkToProject(); return; }
        var m = new ContextMenu { PlacementTarget = LinkProjectBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var i in ProjectLink.Items(current, LinkToProject, () => SetProjectLink(""), Window.GetWindow(this))) m.Items.Add(i);
        m.IsOpen = true;
    }

    private void LinkToProject()
    {
        if (_vm.Points.Count(p => p.FilteredY > 0) < 2) { UiStatus = "No scan yet: scan the line first, then link it"; return; }
        if (ProjectLink.Pick(Window.GetWindow(this), _archiveLine?.ProjectPath ?? "") is not { } path) return;
        // The link lives in the archive: a line not archived yet goes there first.
        if (_archiveLine is not { Id: > 0 } && !SaveToArchive(askDetails: true)) return;
        SetProjectLink(path);
    }

    private void SetProjectLink(string path)
    {
        try { LineArchive.SetProject(new[] { _archiveLine!.Id }, path); }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not write to the archive:\n{ex.Message}", "Line Archive", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        UiStatus = path.Length == 0 ? "Link to the project removed" : $"Linked to project {ProjectLink.NameOf(path)}";
    }

    // ── Project: the analyses linked to it (Stefano 28/12/2026) ──────────────

    private List<ArchivedLine> _linkedAnalyses = new();
    private string? _linkedAnalysesFor;

    /// <summary>Reads the linked analyses when the tab's project file changes, or always with <paramref name="force"/>.</summary>
    private void RefreshLinkedAnalyses(bool force = false)
    {
        if (LinkedAnalysesBtn == null) return;
        string? path = _kind == TabKind.Project ? _currentProjectPath : null;
        if (!force && path == _linkedAnalysesFor) return;
        _linkedAnalysesFor = path;
        try { _linkedAnalyses = path == null ? new() : LineArchive.LinkedTo(path); }
        catch { _linkedAnalyses = new(); }   // archive unreadable: the project opens all the same
        int n = _linkedAnalyses.Count;
        LinkedAnalysesBtn.Content = $"🔬 {n} linked {(n == 1 ? "analysis" : "analyses")} ▾";
        LinkedAnalysesBtn.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void LinkedAnalyses_Click(object sender, RoutedEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = LinkedAnalysesBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var l in _linkedAnalyses)
        {
            var s = l.Stats;
            var parts = new List<string> { l.DisplayName, $"scanned {l.ScannedAt.ToLocalTime():dd/MM/yyyy}" };
            if (s.Grains30Ft is double g) parts.Add($"{g:0} gr (30 ft)");
            if (s.SinkHeadIns is double h) parts.Add($"head {MeasuredLineAnalysis.SinkText(h)}");
            else if (s.SinkWholeIns is double w) parts.Add(MeasuredLineAnalysis.SinkText(w));
            else parts.Add("not weighed");
            var i = new MenuItem { Header = new TextBlock { Text = string.Join("  ·  ", parts) } };   // TextBlock: "_" is not an access key
            long id = l.Id;
            i.Click += (_, _) => ShellWindow.OpenArchiveLine(id);
            m.Items.Add(i);
        }
        m.IsOpen = true;
    }

    // The archive changed under an open tab: every tab follows, or its next Save would undo the link
    // or write to a line that is no longer there.
    static MainWindow()
    {
        LineArchive.ProjectLinked += (id, path) =>
        {
            foreach (var v in s_openViews.Where(v => v._archiveLine?.Id == id).ToList())
            {
                v._archiveLine!.ProjectPath = path;
                v.UpdateArchiveUi();
            }
        };
        LineArchive.Changed += () =>
        {
            foreach (var v in s_openViews.Where(v => v._kind == TabKind.Project).ToList())
                v.Dispatcher.InvokeAsync(() => v.RefreshLinkedAnalyses(force: true));
        };
        LineArchive.Deleted += ids =>
        {
            foreach (var v in s_openViews.Where(v => v._archiveLine is { Id: > 0 } l && ids.Contains(l.Id)).ToList())
            {
                v._archiveLine!.Id = 0;   // Save puts it back as a new line
                v.MarkDirty();
                v.UpdateArchiveUi();
                v.UiStatus = "This line was deleted from the archive: Save to archive… puts it back";
            }
        };
    }

    private void OpenArchive_Click(object sender, RoutedEventArgs e) => ArchiveWindow.ShowArchive(Window.GetWindow(this));

    /// <summary>Loads an archived line into this tab, scan view.</summary>
    public void LoadArchiveLine(long id)
    {
        var line = LineArchive.Get(id);
        if (line == null) { UiStatus = "That line is no longer in the archive"; return; }
        var project = new FlyLineProject
        {
            Name = line.DisplayName,
            CreatedAt = line.ScannedAt,
            DensityIsCompound = true,
            ScanPoints = line.ScanPoints,
            MeasuredLine = line.Measured,
            WaterType = line.WaterIsSalt ? "salt" : "fresh",
            WaterTempC = line.WaterTempC,
            IsFullLine = (line.Stats.LengthM ?? 0) > 20,
        };
        LoadProject(project, null);
        _archiveLine = line;
        _archiveLine.ScanPoints = new();   // the tab owns the scan from here on
        _isDirty = false;
        SetKind(TabKind.Analysis);
        UpdateArchiveUi();
        UpdateProjectTitle();
        UiStatus = $"Archived line: {line.DisplayName} — {line.Stats.PointCount} scan points" +
                   (line.Measured is { HasDensity: true } ? "" : " · not weighed yet (⚖ From weight)") +
                   ". Save writes back to the archive.";
    }

    private void SaveToArchive_Click(object sender, RoutedEventArgs e) => SaveToArchive(askDetails: _archiveLine is not { Id: > 0 });

    private void ArchiveDetails_Click(object sender, RoutedEventArgs e) => SaveToArchive(askDetails: true);

    /// <summary>
    /// Writes this tab's scan + measured line + water to the archive: a new record (asks the
    /// details) or the bound one. False if cancelled or failed.
    /// </summary>
    private bool SaveToArchive(bool askDetails)
    {
        var pts = _vm.Points.Where(p => p.FilteredY > 0).ToList();
        if (pts.Count < 2)
        {
            UiStatus = "No scan to archive — scan the line (or open a file with a scan) first";
            return false;
        }
        bool isNew = _archiveLine is not { Id: > 0 };
        var line = _archiveLine ?? new ArchivedLine
        {
            Model = _projectName == "Untitled" ? "" : _projectName,
            ScannedAt = _projectCreatedAt,
            ImportedFrom = _currentProjectPath ?? "",
        };
        if (isNew && _measuredLine is not { HasDensity: true }
            && MessageBox.Show("This line has no density yet (⚖ From weight): the archive will have its profile only, " +
                               "without weight and sink speed. You can weigh it later and save again.\n\nArchive it anyway?",
                               "Save to archive", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
            return false;
        if (askDetails)
        {
            var dlg = new ArchiveLineDialog(line, isNew ? "Save to the line archive" : $"Details — {line.DisplayName}",
                                            isNew ? "Save to archive" : "Save")
                { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() != true) return false;
        }
        line.ScanPoints = _vm.Points.OrderBy(p => p.X)
            .Select(p => new MeasurementPoint { X = p.X, RawY = p.RawY, FilteredY = p.FilteredY }).ToList();
        line.Measured = _measuredLine is { HasData: true } ? _measuredLine : null;
        line.WaterIsSalt = _waterIsSalt;
        line.WaterTempC = _waterTempC;
        try { LineArchive.Save(line); }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not save to the archive:\n{ex.Message}", "Line Archive", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
        line.ScanPoints = new();
        _archiveLine = line;
        if (_kind == TabKind.Analysis || _currentProjectPath == null)
        {
            // An analysis: the archive is where it is saved. An older scan-only .flp opened here
            // becomes this archived line (the file itself is not changed).
            _projectName = line.DisplayName;
            _currentProjectPath = null;
            _isDirty = false;
        }
        UpdateArchiveUi();
        UpdateProjectTitle();
        ArchiveWindow.SelectIfOpen(line.Id);
        string extra = _segmentNodes.Count > 0 && _currentProjectPath == null
            ? " — the design nodes in this tab are not part of the archive (Save As… for a project file)" : "";
        UiStatus = $"{(isNew ? "Archived" : "Archive updated")}: {line.DisplayName}{extra}";
        return true;
    }

    /// <summary>
    /// "New project from this line" (template): a new RazorBlade project whose scan is a copy of the
    /// archived line, design nodes traced from it (Fit from Scan, automatic), the measured density
    /// kept in the scan view for the bridge. The compound is NOT set here: it depends on the core
    /// chosen for the project — pick the core, then ⇐ From existing line.
    /// </summary>
    public void NewProjectFromLine(long id)
    {
        var line = LineArchive.Get(id);
        if (line == null) { UiStatus = "That line is no longer in the archive"; return; }
        var project = new FlyLineProject
        {
            Name = $"{line.DisplayName} (from archive)",
            CreatedAt = DateTime.UtcNow,
            DensityIsCompound = true,
            ScanPoints = line.ScanPoints,
            MeasuredLine = line.Measured,
            WaterType = line.WaterIsSalt ? "salt" : "fresh",
            WaterTempC = line.WaterTempC,
            IsFullLine = (line.Stats.LengthM ?? 0) > 20,
            TemplateLineUid = line.Uid,
        };
        var fit = ScanTaperFit.Fit(LineArchive.ScanOf(line), 0);
        if (fit != null)
            project.DesignNodes = fit.Nodes.Select(n => new ProjectDesignNode { X = n.X, Y = n.Y }).ToList();
        LoadProject(project, null);
        _isDirty = true;
        _referenceArchived = true;   // its reference IS the archived line
        SetKind(TabKind.Project);
        UpdateProjectTitle();
        string msg = $"New project from \"{line.DisplayName}\": " +
                     (fit != null ? $"{fit.Segments} segments traced from the scan (rms {fit.RmsMm:0.00} mm). " : "no nodes (scan too short). ") +
                     (line.Measured is { HasDensity: true }
                         ? "Next: pick the core, then ⇐ From existing line to turn the measured density into the compound. "
                         : "The line was not weighed: set the compound by hand. ") +
                     "Save to keep it as a project file.";
        Dispatcher.InvokeAsync(() => UiStatus = msg, DispatcherPriority.ContextIdle);
    }
}
