using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using Brush = System.Windows.Media.Brush;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using ListBox = System.Windows.Controls.ListBox;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;

namespace DiametroLineaDesktop.Views;

/// <summary>Picks one line of the Line Archive (the reference line of a project). Search as you type.</summary>
public sealed class ArchivePickDialog : Window
{
    public long? PickedId { get; private set; }

    private readonly List<ArchivedLine> _all;
    private readonly ListBox _list;
    private readonly TextBox _search;

    private static Brush B(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;

    public ArchivePickDialog(string title)
    {
        Title = title;
        Width = 720; Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = B("#12151C");
        ResizeMode = ResizeMode.CanResizeWithGrip;

        try { _all = LineArchive.ListAll(); }
        catch (Exception ex) { _all = new(); MessageBox.Show($"Could not read the archive:\n{ex.Message}", "Line Archive"); }

        var root = new DockPanel { Margin = new Thickness(14) };

        var head = new TextBlock
        {
            Text = "Pick the archived line this project starts from (its reference: magenta outline, read-only).",
            Foreground = B("#E2E8F4"), FontSize = 12, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap,
        };
        DockPanel.SetDock(head, Dock.Top);
        root.Children.Add(head);

        _search = new TextBox
        {
            FontSize = 13, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8),
            Background = B("#1C2030"), Foreground = B("#E2E8F4"), BorderBrush = B("#2E3548"), CaretBrush = B("#E2E8F4"),
            ToolTip = "Search brand, model, size, source",
        };
        _search.TextChanged += (_, _) => Fill();
        DockPanel.SetDock(_search, Dock.Top);
        root.Children.Add(_search);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var ok = new System.Windows.Controls.Button { Content = "Use this line", Padding = new Thickness(14, 4, 14, 4), IsDefault = true, FontWeight = FontWeights.SemiBold };
        var cancel = new System.Windows.Controls.Button { Content = "Cancel", Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        ok.Click += (_, _) => Accept();
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(buttons);

        _list = new ListBox
        {
            Background = B("#1C2030"), Foreground = B("#E2E8F4"), BorderBrush = B("#2E3548"), FontSize = 12,
        };
        _list.MouseDoubleClick += (_, _) => Accept();
        root.Children.Add(_list);

        Content = root;
        Fill();
        Loaded += (_, _) => _search.Focus();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Down && _search.IsKeyboardFocused && _list.Items.Count > 0)
            {
                _list.SelectedIndex = Math.Max(0, _list.SelectedIndex);
                (_list.ItemContainerGenerator.ContainerFromIndex(_list.SelectedIndex) as ListBoxItem)?.Focus();
                e.Handled = true;
            }
        };
    }

    private void Fill()
    {
        var q = _search.Text.Trim();
        _list.Items.Clear();
        foreach (var l in _all)
        {
            string hay = $"{l.Brand} {l.Model} {l.Size} {l.LineType} {l.Source} {l.Color}";
            if (q.Length > 0 && !q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .All(w => hay.Contains(w, StringComparison.OrdinalIgnoreCase))) continue;
            var s = l.Stats;
            string info = string.Join("  ·  ", new[]
            {
                s.LengthM is double len ? $"{len:0.00} m" : null,
                s.DensityGCm3 is double d ? $"ρ {d:0.000}" + (s.RunningDensityGCm3 is double rd ? $"/{rd:0.000}" : "") : "not weighed",
                s.Grains30Ft is double g ? $"{g:0.0} gr" : null,
                l.Source,
            }.Where(x => x != null));
            var panel = new StackPanel { Margin = new Thickness(2, 3, 2, 3) };
            panel.Children.Add(new TextBlock { Text = l.DisplayName, FontWeight = FontWeights.SemiBold });
            panel.Children.Add(new TextBlock { Text = info, FontSize = 11, Foreground = B("#7A8499") });
            _list.Items.Add(new ListBoxItem { Content = panel, Tag = l.Id });
        }
        if (_list.Items.Count > 0) _list.SelectedIndex = 0;
    }

    private void Accept()
    {
        if (_list.SelectedItem is not ListBoxItem { Tag: long id }) return;
        PickedId = id;
        DialogResult = true;
    }
}
