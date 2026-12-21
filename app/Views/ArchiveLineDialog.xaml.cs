using System.Globalization;
using System.IO;
using System.Windows;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using Microsoft.Win32;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// The details of an archived line (what it is, what the maker declares, the RazorBlade project it
/// comes from). Edits the given <see cref="ArchivedLine"/> in place on Save; nothing is written to
/// the database here — the caller saves.
/// </summary>
public partial class ArchiveLineDialog : Window
{
    private readonly ArchivedLine _line;

    public static readonly string[] LineTypes =
        { "Floating", "Hover", "Intermediate", "Sinking", "Sink tip", "Floating / Sinking", "Neutral" };

    public ArchiveLineDialog(ArchivedLine line, string heading, string okText = "Save")
    {
        InitializeComponent();
        _line = line;
        HeadingText.Text = heading;
        OkButton.Content = okText;

        List<ArchivedLine> all;
        try { all = LineArchive.ListAll(); } catch { all = new(); }
        foreach (var b in all.Select(l => l.Brand).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s))
            BrandBox.Items.Add(b);
        foreach (var s in all.Select(l => l.Supplier).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s))
            SupplierBox.Items.Add(s);
        foreach (var t in LineTypes) TypeBox.Items.Add(t);
        foreach (var s in ArchiveSources.All) SourceBox.Items.Add(s);

        BrandBox.Text = line.Brand;
        ModelBox.Text = line.Model;
        SizeBox.Text = line.Size;
        TypeBox.Text = line.LineType;
        SourceBox.SelectedItem = ArchiveSources.All.Contains(line.Source) ? line.Source : ArchiveSources.Competitor;
        ColorBox.Text = line.Color;
        SupplierBox.Text = line.Supplier;
        LotBox.Text = line.Lot;
        ScannedPicker.SelectedDate = line.ScannedAt == default ? DateTime.Today : line.ScannedAt.ToLocalTime().Date;
        DeclGrainsBox.Text = Fmt(line.DeclaredGrains);
        DeclHeadBox.Text = Fmt(line.DeclaredHeadM);
        DeclLengthBox.Text = Fmt(line.DeclaredLengthM);
        DeclSinkBox.Text = line.DeclaredSink;
        DeclNotesBox.Text = line.DeclaredNotes;
        ProjectBox.Text = line.ProjectPath;
        NotesBox.Text = line.Notes;
        Loaded += (_, _) => (string.IsNullOrWhiteSpace(line.Brand) ? (UIElement)BrandBox : ModelBox).Focus();
    }

    private static string Fmt(double? v) => v is double d ? d.ToString("0.##", CultureInfo.InvariantCulture) : "";

    private static bool TryNum(string text, out double? v)
    {
        v = null;
        text = text.Trim().Replace(',', '.');
        if (text.Length == 0) return true;
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) || d < 0) return false;
        v = d;
        return true;
    }

    private void BrowseProject_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = ProjectService.FileFilter,
            InitialDirectory = File.Exists(ProjectBox.Text) ? Path.GetDirectoryName(ProjectBox.Text) : ProjectService.DefaultProjectFolder,
        };
        if (dlg.ShowDialog(this) == true) ProjectBox.Text = dlg.FileName;
    }

    private void ClearProject_Click(object sender, RoutedEventArgs e) => ProjectBox.Text = "";

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(BrandBox.Text) || string.IsNullOrWhiteSpace(ModelBox.Text))
        {
            ErrorText.Text = "Brand and model are needed.";
            return;
        }
        if (!TryNum(DeclGrainsBox.Text, out var gr) || !TryNum(DeclHeadBox.Text, out var hm) || !TryNum(DeclLengthBox.Text, out var lm))
        {
            ErrorText.Text = "Declared weight and lengths: numbers (or empty).";
            return;
        }
        _line.Brand = BrandBox.Text.Trim();
        _line.Model = ModelBox.Text.Trim();
        _line.Size = SizeBox.Text.Trim();
        _line.LineType = TypeBox.Text.Trim();
        _line.Source = SourceBox.SelectedItem as string ?? ArchiveSources.Competitor;
        _line.Color = ColorBox.Text.Trim();
        _line.Supplier = SupplierBox.Text.Trim();
        _line.Lot = LotBox.Text.Trim();
        if (ScannedPicker.SelectedDate is DateTime d && d.Date != _line.ScannedAt.ToLocalTime().Date)
            _line.ScannedAt = DateTime.SpecifyKind(d.Date.AddHours(12), DateTimeKind.Local).ToUniversalTime();
        _line.DeclaredGrains = gr;
        _line.DeclaredHeadM = hm;
        _line.DeclaredLengthM = lm;
        _line.DeclaredSink = DeclSinkBox.Text.Trim();
        _line.DeclaredNotes = DeclNotesBox.Text.Trim();
        _line.ProjectPath = ProjectBox.Text.Trim();
        _line.Notes = NotesBox.Text;
        DialogResult = true;
    }
}
