using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using Microsoft.Win32;
using ScottPlot;
using MessageBox = System.Windows.MessageBox;
using ScottColor = ScottPlot.Color;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// The LINE ARCHIVE window (21/12/2026): every scanned existing line, searchable, with the
/// photograph of the selected one (profile, density, theoretical sink speed) and, when several are
/// selected, their profiles overlaid. From here a line opens in a scan-view tab, becomes the
/// template of a new RazorBlade project, or goes to a PDF / an exported file. One window per app.
/// </summary>
public partial class ArchiveWindow : Window
{
    private static ArchiveWindow? _instance;

    public static void ShowArchive(Window? owner = null)
    {
        if (_instance == null)
        {
            _instance = new ArchiveWindow();
            _instance.Closed += (_, _) => _instance = null;
            _instance.Show();
        }
        if (_instance.WindowState == WindowState.Minimized) _instance.WindowState = WindowState.Normal;
        _instance.Activate();
    }

    /// <summary>Selects a line in the open archive window (after a save from a tab).</summary>
    public static void SelectIfOpen(long id) => _instance?.Select(id);

    private List<ArchiveRow> _all = new();
    private readonly Dictionary<long, ArchivedLine> _full = new();
    private bool _loading;

    private static readonly ScottColor[] Palette =
    {
        new(0x2D, 0x7D, 0xD2), new(0xE0, 0x8A, 0x00), new(0x28, 0xC9, 0x96), new(0xE8, 0x54, 0x54),
        new(0xA8, 0x6B, 0xE0), new(0xF5, 0xD0, 0x30), new(0x60, 0xC0, 0xE8), new(0xC0, 0xC0, 0xC0),
    };

    public ArchiveWindow()
    {
        InitializeComponent();
        SourceFilter.Items.Add("All");
        foreach (var s in ArchiveSources.All) SourceFilter.Items.Add(s);
        SourceFilter.SelectedIndex = 0;
        LineArchive.Changed += OnArchiveChanged;
        Closed += (_, _) => LineArchive.Changed -= OnArchiveChanged;
        Loaded += (_, _) => Reload();
        StyleEmptyPlots();
    }

    private void OnArchiveChanged() => Dispatcher.InvokeAsync(() =>
    {
        _full.Clear();
        Reload();
    });

    private void Reload()
    {
        var keep = SelectedIds();
        try { _all = LineArchive.ListAll().Select(l => new ArchiveRow(l)).ToList(); }
        catch (Exception ex)
        {
            StatusText.Text = $"Cannot open the archive: {ex.Message}";
            return;
        }
        StatusText.Text = $"Archive: {LineArchive.DbPath}";
        ApplyFilter(keep);
    }

    private List<long> SelectedIds() => LinesGrid.SelectedItems.OfType<ArchiveRow>().Select(r => r.Line.Id).ToList();

    private void Filter_Changed(object sender, EventArgs e) { if (IsLoaded) ApplyFilter(SelectedIds()); }

    private void ApplyFilter(List<long> keep)
    {
        string q = SearchBox.Text.Trim();
        string src = SourceFilter.SelectedItem as string ?? "All";
        var rows = _all.Where(r => (src == "All" || r.Line.Source == src) && r.Matches(q)).ToList();
        _loading = true;
        // Latest scan first (Stefano 28/12/2026), until a column is clicked: that order then survives
        // a search or a save, which replace the list.
        var sorts = LinesGrid.Items.SortDescriptions.ToList();
        var arrows = LinesGrid.Columns.Select(c => c.SortDirection).ToList();
        LinesGrid.ItemsSource = rows;
        if (sorts.Count == 0)
        {
            sorts.Add(new(nameof(ArchiveRow.Scanned), System.ComponentModel.ListSortDirection.Descending));
            arrows[LinesGrid.Columns.IndexOf(ScannedColumn)] = System.ComponentModel.ListSortDirection.Descending;
        }
        LinesGrid.Items.SortDescriptions.Clear();
        foreach (var s in sorts) LinesGrid.Items.SortDescriptions.Add(s);
        for (int i = 0; i < arrows.Count; i++) LinesGrid.Columns[i].SortDirection = arrows[i];
        foreach (var r in rows.Where(r => keep.Contains(r.Line.Id))) LinesGrid.SelectedItems.Add(r);
        _loading = false;
        CountText.Text = rows.Count == _all.Count ? $"{_all.Count} lines" : $"{rows.Count} of {_all.Count} lines";
        EmptyPanel.Visibility = _all.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ShowSelection();
    }

    private void Select(long id)
    {
        Reload();
        if (LinesGrid.ItemsSource is not List<ArchiveRow> rows) return;
        var row = rows.FirstOrDefault(r => r.Line.Id == id);
        if (row == null) { SearchBox.Text = ""; SourceFilter.SelectedIndex = 0; rows = (List<ArchiveRow>)LinesGrid.ItemsSource; row = rows.FirstOrDefault(r => r.Line.Id == id); }
        if (row == null) return;
        LinesGrid.SelectedItem = row;
        LinesGrid.ScrollIntoView(row);
    }

    private void LinesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (!_loading) ShowSelection(); }

    private void LinesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject d && FindParent<DataGridRow>(d) != null) Open_Click(sender, e);
    }

    private static T? FindParent<T>(DependencyObject d) where T : DependencyObject
    {
        while (d != null && d is not T) d = System.Windows.Media.VisualTreeHelper.GetParent(d);
        return d as T;
    }

    private ArchivedLine? Full(long id)
    {
        if (_full.TryGetValue(id, out var l)) return l;
        l = LineArchive.Get(id);
        if (l != null) _full[id] = l;
        return l;
    }

    /// <summary>The line the action buttons act on: the first selected.</summary>
    private ArchivedLine? Current
        => LinesGrid.SelectedItem is ArchiveRow r ? Full(r.Line.Id) : null;

    // ── Detail ────────────────────────────────────────────────────────────────

    private void StyleEmptyPlots()
    {
        foreach (var p in new[] { ProfilePlot, SinkPlot })
        {
            p.Plot.Clear();
            p.Refresh();
        }
    }

    private void ShowSelection()
    {
        var rows = LinesGrid.SelectedItems.OfType<ArchiveRow>().ToList();
        ActionsPanel.IsEnabled = rows.Count > 0;
        LinkBtn.Content = SharedProject().Length > 0 ? "🔗 Project ▾" : "🔗 Link to project…";
        if (rows.Count == 0)
        {
            DetailTitle.Text = "Select a line";
            DetailSub.Text = "Several selected: their profiles are overlaid.";
            DensityHighlight.Text = SinkHighlight.Text = "—";
            DetailText.Text = "";
            StyleEmptyPlots();
            return;
        }
        var lines = rows.Take(Palette.Length).Select(r => Full(r.Line.Id)).Where(l => l != null).Cast<ArchivedLine>().ToList();
        if (lines.Count == 0) return;
        var main = lines[0];
        var res = LineArchive.Analyse(main);

        DetailTitle.Text = main.DisplayName + (rows.Count > 1 ? $"   (+{rows.Count - 1} overlaid)" : "");
        DetailSub.Text = string.Join("  ·  ", new[]
        {
            main.LineType, main.Source, main.Color, main.Supplier,
            main.Lot.Length > 0 ? "lot " + main.Lot : "", $"scanned {main.ScannedAt.ToLocalTime():dd/MM/yyyy}",
        }.Where(s => !string.IsNullOrWhiteSpace(s)));
        DensityHighlight.Text = main.Measured is { HasDensity: true } m ? MeasuredLineAnalysis.DensityText(m) : "not weighed";
        SinkHighlightTitle.Text = $"THEORETICAL SINK SPEED — {(main.WaterIsSalt ? "salt" : "fresh")} water {main.WaterTempC:0.#} °C";
        SinkHighlight.Text = res is null ? "— (needs the density)" : MeasuredLineAnalysis.SinkSummaryText(res);

        DrawProfiles(lines);
        DrawSink(res);
        DetailText.Text = DetailFor(main, res);
    }

    private void DrawProfiles(List<ArchivedLine> lines)
    {
        var plot = ProfilePlot.Plot;
        plot.Clear();
        for (int i = 0; i < lines.Count; i++)
        {
            var scan = LineArchive.ScanOf(lines[i]);
            if (scan.Count < 2) continue;
            var sc = plot.Add.Scatter(scan.Select(p => p.X).ToArray(), scan.Select(p => p.D).ToArray());
            sc.Color = Palette[i];
            sc.LineWidth = i == 0 ? 1.6f : 1.2f;
            sc.MarkerSize = 0;
            sc.LegendText = lines[i].DisplayName;
        }
        if (lines[0].Measured?.HeadEndCm is double he)
        {
            var v = plot.Add.VerticalLine(he);
            v.Color = new ScottColor(0xE0, 0x8A, 0x00).WithAlpha(0.8f);
            v.LinePattern = LinePattern.Dashed;
        }
        plot.Title(lines.Count > 1 ? "Profiles (Ø, mm)" : "Profile (Ø, mm)");
        plot.XLabel("Position from the tip (cm)");
        plot.YLabel("Ø mm");
        if (lines.Count > 1) plot.ShowLegend(Alignment.UpperRight); else plot.HideLegend();
        plot.Axes.AutoScale();
        ProfilePlot.Refresh();
    }

    private void DrawSink(MeasuredLineAnalysis.Result? res)
    {
        var plot = SinkPlot.Plot;
        plot.Clear();
        if (res is null) plot.Title("Sink map — needs the density (weigh the line)");
        else
        {
            // The design's coloured Sink Map (Stefano 21/12/2026), on the measured profile.
            SinkMapRenderer.DrawMeasured(plot, res, 11);
            plot.Title("Sink map — theoretical local sink speed (blue = slow, red = fast)");
            plot.XLabel("Position from the tip (cm)");
            plot.YLabel("Ø/2 (mm)");
        }
        SinkPlot.Refresh();
    }

    private static string DetailFor(ArchivedLine l, MeasuredLineAnalysis.Result? r)
    {
        var sb = new StringBuilder();
        var s = l.Stats;
        sb.AppendLine($"PROFILE   {s.LengthM:0.00} m · Ø {s.DMinMm:0.00}–{s.DMaxMm:0.00} mm · {s.PointCount} points");
        if (r != null)
        {
            sb.AppendLine($"MASS      {r.MassG:0.00} g ({r.MassG * LineWeightFamilyCalc.GramsToGrains:0} gr)" +
                          (r.HeadEndCm is not null ? $" · head {r.HeadMassG:0.00} g ({r.HeadMassG * LineWeightFamilyCalc.GramsToGrains:0} gr) · running {r.RunningMassG:0.00} g" : ""));
            sb.AppendLine($"          first 30 ft {r.Grains30Ft:0.0} gr → AFTMA #{r.AfftaLw}{(r.Covers30Ft ? "" : " (scan shorter than 30 ft)")}" +
                          $" · CoM {r.ComCm:0} cm");
            sb.AppendLine($"SINK      local {MeasuredLineAnalysis.LocalRangeText(r)}");
        }
        else sb.AppendLine("MASS      not weighed: open the line in the scan view and use ⚖ From weight");
        foreach (var w in l.Measured?.Weighings ?? new())
            sb.AppendLine($"          weighed {w.Piece} {w.FromCm:0}–{w.ToCm:0} cm: {w.WeightG:0.00} g");

        var decl = new List<string>();
        if (l.DeclaredGrains is double g)
        {
            string cmp = "";
            if (r != null)
            {
                double measured = r.HeadEndCm is not null ? r.HeadMassG * LineWeightFamilyCalc.GramsToGrains : r.Grains30Ft;
                cmp = $" (measured {(r.HeadEndCm is not null ? "head" : "30 ft")} {measured:0} gr, {measured - g:+0;-0;0})";
            }
            decl.Add($"weight {g:0} gr{cmp}");
        }
        if (l.DeclaredHeadM is double hm)
            decl.Add($"head {hm:0.00} m" + (l.Measured?.HeadEndCm is double he ? $" (measured head end {he / 100.0:0.00} m)" : ""));
        if (l.DeclaredLengthM is double lm)
            decl.Add($"length {lm:0.00} m" + (s.LengthM is double ml ? $" (scan {ml:0.00} m)" : ""));
        if (l.DeclaredSink.Length > 0) decl.Add($"sink {l.DeclaredSink}");
        if (l.DeclaredNotes.Length > 0) decl.Add(l.DeclaredNotes);
        if (decl.Count > 0) sb.AppendLine("DECLARED  " + string.Join(" · ", decl));
        if (l.ProjectPath.Length > 0)
            sb.AppendLine($"PROJECT   {l.ProjectPath}{(File.Exists(l.ProjectPath) ? "" : "  (file not found)")}");
        if (l.ImportedFrom.Length > 0) sb.AppendLine($"IMPORTED  from {l.ImportedFrom}");
        if (l.Notes.Length > 0) sb.AppendLine($"\n{l.Notes}");
        return sb.ToString().TrimEnd();
    }

    // ── Actions ───────────────────────────────────────────────────────────────

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (Current is { } l) ShellWindow.OpenArchiveLine(l.Id);
    }

    /// <summary>The selected scans in the comparison window; with one selected it asks for the others.</summary>
    private void Compare_Click(object sender, RoutedEventArgs e)
    {
        var ids = SelectedIds();
        if (ids.Count == 1)
        {
            var more = ArchivePickDialog.PickMany(this, ids);
            if (more.Count == 0) return;
            ids.AddRange(more);
        }
        if (ids.Count > 1) CompareScansWindow.Open(CompareScansWindow.FromArchive(ids));
    }

    private void NewProject_Click(object sender, RoutedEventArgs e)
    {
        if (Current is { } l) ShellWindow.OpenNewProjectFromLine(l.Id);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } l) return;
        var dlg = new ArchiveLineDialog(l, $"Details — {l.DisplayName}") { Owner = this };
        if (dlg.ShowDialog() != true) { _full.Remove(l.Id); return; }
        LineArchive.Save(l);
    }

    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } l) return;
        var res = LineArchive.Analyse(l);
        if (res is null || l.Measured is null)
        {
            MessageBox.Show(this, "The line has no density yet: open it in the scan view and weigh it (⚖ From weight).",
                "Analysis PDF", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dlg = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = $"{Safe(l.DisplayName)}_analysis.pdf" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            ExistingLinePdfExporter.Export(dlg.FileName, l.DisplayName, l.Measured, res);
            StatusText.Text = $"PDF saved: {dlg.FileName}";
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Analysis PDF", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var ids = SelectedIds();
        if (ids.Count == 0) return;
        if (ids.Count == 1)
        {
            var l = Full(ids[0])!;
            var dlg = new SaveFileDialog { Filter = LineArchive.ExportFilter, FileName = Safe(l.DisplayName) + LineArchive.ExportExtension };
            if (dlg.ShowDialog(this) != true) return;
            LineArchive.Export(l, dlg.FileName);
            StatusText.Text = $"Exported: {dlg.FileName}";
            return;
        }
        var fd = new OpenFolderDialog { Title = $"Folder for the {ids.Count} lines" };
        if (fd.ShowDialog(this) != true) return;
        foreach (var id in ids)
        {
            var l = Full(id)!;
            LineArchive.Export(l, Path.Combine(fd.FolderName, Safe(l.DisplayName) + $"_{l.Id}" + LineArchive.ExportExtension));
        }
        StatusText.Text = $"Exported {ids.Count} lines to {fd.FolderName}";
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var rows = LinesGrid.SelectedItems.OfType<ArchiveRow>().ToList();
        if (rows.Count == 0) return;
        string what = rows.Count == 1 ? $"\"{rows[0].Line.DisplayName}\" (scanned {rows[0].Scanned:dd/MM/yyyy})"
            : $"these {rows.Count} lines";
        string list = rows.Count == 1 ? "" : "\n\n" + string.Join("\n", rows.Take(12).Select(r => $"• {r.Line.DisplayName}  ({r.Scanned:dd/MM/yyyy})"))
            + (rows.Count > 12 ? $"\n… and {rows.Count - 12} more" : "");
        if (MessageBox.Show(this, $"Delete {what} from the archive?{list}\n\nA copy of each goes in Archive\\Deleted: " +
                                  "Import line… brings it back.\nThe projects are not touched.",
                "Delete", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
        try { LineArchive.Delete(rows.Select(r => r.Line.Id).ToList()); }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Not deleted:\n{ex.Message}", "Delete", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        StatusText.Text = $"Deleted {rows.Count} — copy in {LineArchive.DeletedFolder}";
    }

    // ── Link to a project ─────────────────────────────────────────────────────

    /// <summary>The project the selected lines share; "" if none, or not the same.</summary>
    private string SharedProject()
    {
        var p = LinesGrid.SelectedItems.OfType<ArchiveRow>().Select(r => r.Line.ProjectPath)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return p.Count == 1 ? p[0] : "";
    }

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        if (SharedProject().Length == 0) { LinkSelected(); return; }
        var m = new ContextMenu { PlacementTarget = LinkBtn, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var i in LinkItems()) m.Items.Add(i);
        m.IsOpen = true;
    }

    private IEnumerable<MenuItem> LinkItems() => ProjectLink.Items(SharedProject(), LinkSelected, () => SetLink(""), this);

    private void LinkSelected()
    {
        if (LinesGrid.SelectedItems.Count == 0) return;
        if (ProjectLink.Pick(this, SharedProject()) is { } path) SetLink(path);
    }

    private void SetLink(string path)
    {
        var ids = SelectedIds();
        try { LineArchive.SetProject(ids, path); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Link to project", MessageBoxButton.OK, MessageBoxImage.Error); return; }
        StatusText.Text = path.Length == 0 ? "Link removed" : $"{ids.Count} linked to {ProjectLink.NameOf(path)}";
    }

    // ── Right click and keyboard ──────────────────────────────────────────────

    private void LinesGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || LinesGrid.SelectedItems.Count == 0) return;
        e.Handled = true;
        Delete_Click(sender, e);
    }

    /// <summary>The right click acts on the row under the mouse, or on the selection if the row is part of it.</summary>
    private void LinesGrid_RightDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject d && FindParent<DataGridRow>(d) is { } row)
        {
            if (!row.IsSelected) LinesGrid.SelectedItem = row.Item;
            e.Handled = true;   // the grid would reduce a multiple selection to this row
        }
    }

    private void LinesGrid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        var m = LinesGrid.ContextMenu!;
        m.Items.Clear();
        if (LinesGrid.SelectedItems.Count == 0) { e.Handled = true; return; }
        void Add(string text, RoutedEventHandler run) { var i = new MenuItem { Header = text }; i.Click += run; m.Items.Add(i); }
        if (LinesGrid.SelectedItems.Count == 1)
        {
            Add("🔬  Open as analysis", Open_Click);
            Add("📐  New project from this line…", NewProject_Click);
            Add("Details…", Edit_Click);
            m.Items.Add(new Separator());
        }
        Add(LinesGrid.SelectedItems.Count == 1 ? "📊  Compare scans…" : $"📊  Compare {LinesGrid.SelectedItems.Count} scans…", Compare_Click);
        foreach (var i in LinkItems()) m.Items.Add(i);
        m.Items.Add(new Separator());
        Add("Export…", Export_Click);
        Add(LinesGrid.SelectedItems.Count == 1 ? "🗑  Delete…" : $"🗑  Delete {LinesGrid.SelectedItems.Count} lines…", Delete_Click);
    }

    private void ImportFlp_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ArchiveImportDialog { Owner = this };
        dlg.ShowDialog();
    }

    private void ImportLine_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = LineArchive.ExportFilter, Multiselect = true };
        if (dlg.ShowDialog(this) != true) return;
        int added = 0, replaced = 0, skipped = 0;
        foreach (var f in dlg.FileNames)
        {
            try
            {
                var l = LineArchive.ReadExport(f, out long? existing);
                if (existing is long id)
                {
                    var r = MessageBox.Show(this, $"\"{l.DisplayName}\" is already in the archive.\n\nReplace it with the file?",
                        "Import", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (r == MessageBoxResult.Cancel) break;
                    if (r == MessageBoxResult.No) { skipped++; continue; }
                    l.Id = id; replaced++;
                }
                else added++;
                LineArchive.Save(l);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"{Path.GetFileName(f)}: {ex.Message}", "Import", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        StatusText.Text = $"Imported: {added} new, {replaced} replaced, {skipped} skipped";
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(LineArchive.Folder);
        Process.Start(new ProcessStartInfo("explorer.exe", LineArchive.Folder) { UseShellExecute = true });
    }

    private static string Safe(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name;
    }
}

/// <summary>One row of the archive list.</summary>
public sealed class ArchiveRow
{
    public ArchivedLine Line { get; }
    public ArchiveRow(ArchivedLine l) => Line = l;

    public string Brand => Line.Brand;
    public string Model => Line.Model;
    public string Size => Line.Size;
    public string Type => Line.LineType;
    public string Lot => Line.Lot;
    public string Project => ProjectLink.NameOf(Line.ProjectPath);
    public string SourceShort => Line.Source switch
    {
        ArchiveSources.RbProduction => "RB prod.",
        ArchiveSources.RbPrototype => "RB proto",
        _ => "Competitor",
    };
    public double? LengthM => Line.Stats.LengthM;
    public double? MassG => Line.Stats.MassG;
    public double? Grains30 => Line.Stats.Grains30Ft;
    public int? Affta => Line.Stats.Affta;
    public DateTime Scanned => Line.ScannedAt.ToLocalTime();

    public string DensityText => Line.Stats.DensityGCm3 is double d
        ? (Line.Stats.RunningDensityGCm3 is double r ? $"{d:0.000} / {r:0.000}" : $"{d:0.000}")
        : "";
    public double DensitySort => Line.Stats.DensityGCm3 ?? -1;

    // Theoretical sink speed: two densities → head and running line in two fields; one density → one field, the whole line.
    private bool TwoDensities => Line.Stats.RunningDensityGCm3 is not null && Line.Stats.SinkHeadIns is not null;
    private double? SinkFirst => TwoDensities ? Line.Stats.SinkHeadIns : Line.Stats.SinkWholeIns;
    private double? SinkRunning => TwoDensities ? Line.Stats.SinkRunningIns : null;
    public string SinkText => SinkFirst is double v ? MeasuredLineAnalysis.SinkText(v) : "";
    public string SinkRunningText => SinkRunning is double v ? MeasuredLineAnalysis.SinkText(v) : "";
    public double SinkSort => SinkFirst ?? -99;
    public double SinkRunningSort => SinkRunning ?? -99;

    public bool Matches(string q)
    {
        if (q.Length == 0) return true;
        var hay = string.Join(" ", Line.Brand, Line.Model, Line.Size, Line.LineType, Line.Source, Line.Color,
            Line.Supplier, Line.Lot, Line.Notes, Line.DeclaredSink, Line.DeclaredNotes, Line.ProjectPath);
        return q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .All(w => hay.Contains(w, StringComparison.OrdinalIgnoreCase));
    }
}
