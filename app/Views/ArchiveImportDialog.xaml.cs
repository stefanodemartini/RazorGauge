using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using Microsoft.Win32;
using MessageBox = System.Windows.MessageBox;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// Migration (Stefano 21/12/2026: "review list"): every .flp with a scan, pre-filled from its folder
/// (brand) and name (model, size), to be ticked and corrected before it is copied into the archive.
/// Read-only on the .flp files. The same scan saved in several files (e.g. a line and its design
/// variants) is recognised by the points' hash: only the first copy starts ticked.
/// </summary>
public partial class ArchiveImportDialog : Window
{
    private string _root = ProjectService.DefaultProjectFolder;
    private List<ImportRow> _rows = new();

    public ArchiveImportDialog()
    {
        InitializeComponent();
        SourceColumn.ItemsSource = ArchiveSources.All;
        Loaded += (_, _) => Scan();
    }

    private void Folder_Click(object sender, RoutedEventArgs e)
    {
        var fd = new OpenFolderDialog { InitialDirectory = _root };
        if (fd.ShowDialog(this) != true) return;
        _root = fd.FolderName;
        Scan();
    }

    private void Scan()
    {
        FolderText.Text = _root;
        Cursor = System.Windows.Input.Cursors.Wait;
        try
        {
            var imported = LineArchive.ImportedSources();
            var seen = new Dictionary<string, string>();   // scan hash → first file with it
            _rows = new();
            if (Directory.Exists(_root))
            {
                // Backups last, so the real file (not its backup) counts as the first copy of a scan.
                var files = Directory.EnumerateFiles(_root, "*.flp", SearchOption.AllDirectories)
                    .OrderBy(f => Path.GetFileName(f).Contains(".backup", StringComparison.OrdinalIgnoreCase))
                    .ThenBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
                foreach (var f in files)
                {
                    FlyLineProject p;
                    try { p = ProjectService.Load(f); }
                    catch { continue; }
                    if (p.ScanPoints.Count(q => q.FilteredY > 0) < 2) continue;
                    var row = ImportRow.From(f, _root, p);
                    string hash = Hash(p.ScanPoints);
                    if (imported.Contains(f)) { row.Include = false; row.CanImport = false; row.Note = "already in the archive"; }
                    else if (seen.TryGetValue(hash, out var first)) { row.Include = false; row.Note = $"same scan as {Path.GetRelativePath(_root, first)}"; }
                    else if (Path.GetFileName(f).Contains(".backup", StringComparison.OrdinalIgnoreCase)) { row.Include = false; row.Note = "backup copy"; }
                    seen.TryAdd(hash, f);
                    _rows.Add(row);
                }
            }
            _rows = _rows.OrderBy(r => r.RelPath, StringComparer.OrdinalIgnoreCase).ToList();
            ImportGrid.ItemsSource = _rows;
            UpdateStatus();
        }
        finally { Cursor = null; }
    }

    private static string Hash(List<MeasurementPoint> pts)
    {
        using var sha = SHA1.Create();
        var buf = new byte[pts.Count * 16];
        for (int i = 0; i < pts.Count; i++)
        {
            BitConverter.TryWriteBytes(buf.AsSpan(i * 16, 8), Math.Round(pts[i].X, 3));
            BitConverter.TryWriteBytes(buf.AsSpan(i * 16 + 8, 8), Math.Round(pts[i].FilteredY, 4));
        }
        return Convert.ToHexString(sha.ComputeHash(buf));
    }

    private void UpdateStatus()
    {
        int n = _rows.Count(r => r.Include);
        StatusText.Text = $"{_rows.Count} files with a scan · {_rows.Count(r => !r.CanImport)} already in the archive · {n} ticked";
        ImportButton.IsEnabled = n > 0;
    }

    private void TickAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var r in _rows.Where(r => r.CanImport)) r.Include = true;
        UpdateStatus();
    }

    private void UntickAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var r in _rows) r.Include = false;
        UpdateStatus();
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        ImportGrid.CommitEdit();
        ImportGrid.CommitEdit();
        var todo = _rows.Where(r => r.Include && r.CanImport).ToList();
        var bad = todo.Where(r => string.IsNullOrWhiteSpace(r.Brand) || string.IsNullOrWhiteSpace(r.Model)).ToList();
        if (bad.Count > 0)
        {
            MessageBox.Show(this, $"{bad.Count} ticked file(s) have no brand or model, e.g. {bad[0].RelPath}.\nFill them in (or untick them).",
                "Import", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        int ok = 0;
        var errors = new List<string>();
        Cursor = System.Windows.Input.Cursors.Wait;
        try
        {
            foreach (var r in todo)
            {
                try
                {
                    var p = ProjectService.Load(r.FullPath);
                    var line = new ArchivedLine
                    {
                        Brand = r.Brand.Trim(), Model = r.Model.Trim(), Size = r.Size.Trim(), Source = r.Source,
                        Notes = p.Notes ?? "",
                        ScannedAt = p.CreatedAt, CreatedAt = DateTime.UtcNow,
                        WaterIsSalt = p.WaterType == "salt", WaterTempC = p.WaterTempC > 0 ? p.WaterTempC : 20,
                        ScanPoints = p.ScanPoints.OrderBy(q => q.X).ToList(),
                        Measured = p.MeasuredLine is { HasDensity: true } m ? m : null,
                        ImportedFrom = r.FullPath,
                    };
                    LineArchive.Save(line);
                    r.Include = false; r.CanImport = false; r.Note = "imported";
                    ok++;
                }
                catch (Exception ex) { errors.Add($"{r.RelPath}: {ex.Message}"); }
            }
        }
        finally { Cursor = null; }
        ImportGrid.Items.Refresh();
        UpdateStatus();
        StatusText.Text = $"Imported {ok} line(s). " + StatusText.Text;
        if (errors.Count > 0)
            MessageBox.Show(this, string.Join("\n", errors.Take(15)), "Some files were not imported", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}

public sealed class ImportRow : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void On([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    private bool _include = true;
    public bool Include { get => _include; set { _include = value; On(); } }
    private bool _canImport = true;
    public bool CanImport { get => _canImport; set { _canImport = value; On(); } }

    public string FullPath { get; init; } = "";
    public string RelPath { get; init; } = "";
    private string _brand = "";
    /// <summary>Typing RazorBlade as the brand (files outside the Razorblade folder) also sets the
    /// source, which would otherwise stay "Competitor": prototype, production check if "real".</summary>
    public string Brand
    {
        get => _brand;
        set
        {
            _brand = value; On();
            if (LineArchive.IsRazorBlade(value) && _source == ArchiveSources.Competitor)
                Source = Model.Contains("real", StringComparison.OrdinalIgnoreCase) ? ArchiveSources.RbProduction : ArchiveSources.RbPrototype;
        }
    }
    public string Model { get; set; } = "";
    public string Size { get; set; } = "";
    private string _source = ArchiveSources.Competitor;
    public string Source { get => _source; set { _source = value; On(); } }
    public int Points { get; init; }
    public int Nodes { get; init; }
    public string Density { get; init; } = "";
    private string _note = "";
    public string Note { get => _note; set { _note = value; On(); } }

    private static readonly Regex SizeRx = new(@"#\s*(\d{1,2}(?:/\d{1,2})?)", RegexOptions.Compiled);

    /// <summary>Guess from the path: first folder = brand; "Razorblade" → RazorBlade, "(real)" = production check.</summary>
    public static ImportRow From(string path, string root, FlyLineProject p)
    {
        var rel = Path.GetRelativePath(root, path);
        var parts = rel.Split(Path.DirectorySeparatorChar);
        string brand = parts.Length > 1 ? parts[0] : "";
        string model = Path.GetFileNameWithoutExtension(path).Trim();
        bool rb = brand.Equals("Razorblade", StringComparison.OrdinalIgnoreCase);
        if (rb) brand = "RazorBlade";
        var m = SizeRx.Match(model);
        if (m.Success) model = Regex.Replace(SizeRx.Replace(model, " "), @"\s{2,}", " ").Trim();   // the size goes in its own column
        var ml = p.MeasuredLine;
        return new ImportRow
        {
            FullPath = path, RelPath = rel,
            Brand = brand, Model = model, Size = m.Success ? "#" + m.Groups[1].Value : "",
            Source = !rb ? ArchiveSources.Competitor
                   : model.Contains("real", StringComparison.OrdinalIgnoreCase) ? ArchiveSources.RbProduction
                   : ArchiveSources.RbPrototype,
            Points = p.ScanPoints.Count, Nodes = p.DesignNodes.Count,
            Density = ml is { HasDensity: true } ? (ml.IsTwoMaterials ? $"{ml.HeadDensityGCm3:0.00}/{ml.RunningDensityGCm3:0.00}" : $"{ml.DensityGCm3:0.000}") : "",
        };
    }
}
