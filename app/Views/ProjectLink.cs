using System.IO;
using System.Windows;
using System.Windows.Controls;
using DiametroLineaDesktop.Services;
using Microsoft.Win32;
using MessageBox = System.Windows.MessageBox;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// The link between an archived line (an analysis) and a RazorBlade project, set at any time (Stefano
/// 28/12/2026). It is written in the archive only: the .flp is not changed. Shared by the archive
/// window and the analysis tab.
/// </summary>
public static class ProjectLink
{
    public static string NameOf(string path) => path.Length == 0 ? "" : Path.GetFileNameWithoutExtension(path);

    /// <summary>Asks for the project file; null = cancelled.</summary>
    public static string? Pick(Window? owner, string current)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Link to a RazorBlade project",
            Filter = ProjectService.FileFilter,
            InitialDirectory = File.Exists(current) ? Path.GetDirectoryName(current) : ProjectService.DefaultProjectFolder,
        };
        return dlg.ShowDialog(owner) == true ? dlg.FileName : null;
    }

    /// <summary>The entries of the 🔗 menu for a line linked to <paramref name="current"/> ("" = none).</summary>
    public static IEnumerable<MenuItem> Items(string current, Action link, Action remove, Window? owner)
    {
        MenuItem Item(string text, Action run)
        {
            var i = new MenuItem { Header = text.Replace("_", "__") };   // "_" would be an access key
            i.Click += (_, _) => run();
            return i;
        }
        if (current.Length == 0) { yield return Item("🔗  Link to project…", link); yield break; }
        yield return Item($"📐  Open project \"{NameOf(current)}\"", () => Open(current, owner));
        yield return Item("🔗  Link to another project…", link);
        yield return Item("✕  Remove the link", remove);
    }

    public static void Open(string path, Window? owner)
    {
        if (File.Exists(path)) { ShellWindow.OpenProjectFile(path); return; }
        string msg = $"The linked project is not there any more (moved or renamed?):\n{path}\n\nUse 🔗 Link to another project… to pick it again.";
        if (owner != null) MessageBox.Show(owner, msg, "Linked project", MessageBoxButton.OK, MessageBoxImage.Warning);
        else MessageBox.Show(msg, "Linked project", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
