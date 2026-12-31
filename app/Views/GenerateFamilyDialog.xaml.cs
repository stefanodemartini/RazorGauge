using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DiametroLineaDesktop.Services;

namespace DiametroLineaDesktop.Views;

public enum FamilyKind { Class, Speed, Density }

/// <summary>
/// One window for the three families (Stefano, 31/12/2026; before, one window each): choose what changes
/// from one line to the next, then the classes or the values. Each kind keeps its own list while switching.
/// </summary>
public partial class GenerateFamilyDialog : Window
{
    /// <summary>Slider and texts of a family made from a list of values.</summary>
    private sealed record Range(double Min, double Max, double Step, double Large, string Unit, string MinText, string MaxText);

    private static readonly Range SpeedRange   = new(0, 10, 0.05, 0.5, "in/s", "Floating", "10.0 in/s");
    private static readonly Range DensityRange = new(SinkingSpeedCalc.RhoFloor, SinkingSpeedCalc.RhoCeiling, 0.01, 0.05, "g/cm³",
        $"{SinkingSpeedCalc.RhoFloor:0.00}", $"{SinkingSpeedCalc.RhoCeiling:0.00}");

    private static FamilyKind s_last = FamilyKind.Class;   // reopens on the kind used last

    private readonly List<CheckBox> _checkboxes = new();
    private readonly List<double> _speeds = new();      // in/s; 0 = floating
    private readonly List<double> _densities = new();   // g/cm³
    private readonly List<double> _nozzleDensities;     // the project's own M1–M4
    private readonly int _currentLw;

    // The value that will be added, per kind: the slider's, or the exact one typed in the box.
    private double _speed = 1.5, _density = 1.10;
    private bool _syncing;

    public FamilyKind Kind { get; private set; }
    public List<int> SelectedWeights => _checkboxes.Where(cb => cb.IsChecked == true).Select(cb => (int)cb.Tag!).ToList();
    public IReadOnlyList<double> SelectedSpeedsIns => _speeds;
    public IReadOnlyList<double> SelectedDensities => _densities;
    /// <summary>By density: the variants rescale to hold the source's line-weight class.</summary>
    public bool KeepClassMass => KeepClassRadio.IsChecked == true;

    public GenerateFamilyDialog(int currentLw, IEnumerable<double> nozzleDensities)
    {
        InitializeComponent();
        _currentLw = currentLw;
        _nozzleDensities = nozzleDensities.Where(d => d > 0).Select(d => Math.Round(d, 2)).Distinct().ToList();
        AddNozzlesBtn.IsEnabled = _nozzleDensities.Count > 0;

        for (int lw = 1; lw <= 14; lw++)
        {
            bool current = lw == currentLw;
            var cb = new CheckBox { Tag = lw, Content = $"#{lw}", IsEnabled = !current };
            if (current) { cb.Content = $"#{lw} (this)"; cb.Opacity = 0.5; }
            cb.Checked   += (_, _) => UpdateOk();
            cb.Unchecked += (_, _) => UpdateOk();
            _checkboxes.Add(cb);
            WeightsGrid.Children.Add(cb);
        }
        (s_last switch { FamilyKind.Speed => BySpeedRadio, FamilyKind.Density => ByDensityRadio, _ => ByClassRadio }).IsChecked = true;
    }

    private List<double> Values => Kind == FamilyKind.Speed ? _speeds : _densities;
    private Range Limits => Kind == FamilyKind.Speed ? SpeedRange : DensityRange;
    private double Value
    {
        get => Kind == FamilyKind.Speed ? _speed : _density;
        set { if (Kind == FamilyKind.Speed) _speed = value; else _density = value; }
    }

    private void Kind_Changed(object sender, RoutedEventArgs e)
    {
        Kind = BySpeedRadio.IsChecked == true ? FamilyKind.Speed : ByDensityRadio.IsChecked == true ? FamilyKind.Density : FamilyKind.Class;
        KindText.Text = Kind switch
        {
            FamilyKind.Speed   => "Same taper shape, same weight. The density is found for each speed and the diameters follow; one material per line.",
            FamilyKind.Density => "Same taper shape in the materials you have. The sink speed each one reaches is computed; one material per line.",
            _ => "Same taper shape, same materials and zones. All the diameters scale to the weight of each class."
                 + (_currentLw > 0 ? $" This design is a #{_currentLw}." : ""),
        };
        bool list = Kind != FamilyKind.Class;
        AddBtn.IsDefault = list; OkBtn.IsDefault = !list;   // Enter: adds the typed value, or generates the ticked classes
        WeightsGrid.Visibility = list ? Visibility.Collapsed : Visibility.Visible;
        ValuesPanel.Visibility = list ? Visibility.Visible : Visibility.Collapsed;
        ConstraintPanel.Visibility = AddNozzlesBtn.Visibility = Kind == FamilyKind.Density ? Visibility.Visible : Visibility.Collapsed;
        if (list)
        {
            var r = Limits;
            _syncing = true;
            ValueSlider.Minimum = Math.Min(r.Min, ValueSlider.Minimum);   // never min > max on the way
            ValueSlider.Maximum = r.Max;
            ValueSlider.Minimum = r.Min;
            ValueSlider.TickFrequency = ValueSlider.SmallChange = r.Step;
            ValueSlider.LargeChange = r.Large;
            _syncing = false;
            MinLabel.Text = r.MinText; MaxLabel.Text = r.MaxText; UnitLabel.Text = r.Unit;
            SetValue(Value);
            RefreshList();
        }
        UpdateOk();
    }

    // ── The value being chosen ──────────────────────────────────────────────────────────────

    private void ValueSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing || ValueBox == null) return;   // set from code: keep the typed value, not the snapped one
        Value = Math.Round(ValueSlider.Value, 2);
        ShowValue();
    }

    private void SetValue(double v)
    {
        Value = Math.Round(Math.Clamp(v, Limits.Min, Limits.Max), 2);
        _syncing = true;
        ValueSlider.Value = Value;
        _syncing = false;
        ShowValue();
    }

    private void ShowValue()
    {
        bool still = Kind == FamilyKind.Speed && Value < 0.05;
        ValueBox.Text = still ? "0" : Value.ToString("0.00", CultureInfo.InvariantCulture);
        HintLabel.Text = still ? "Floating"
            : Kind == FamilyKind.Density && Value <= 1.00 ? "lighter than water: this line will float" : "";
    }

    /// <summary>Reads the typed value (dot or comma), kept within the slider's range; a bad entry goes back.</summary>
    private void CommitBox()
    {
        bool ok = double.TryParse(ValueBox.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v)
                  && double.IsFinite(v);
        SetValue(ok ? v : Value);
    }

    private void ValueBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => CommitBox();

    // ── The list ────────────────────────────────────────────────────────────────────────────

    private void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        if (Kind == FamilyKind.Class) return;   // Enter while ticking classes
        CommitBox();   // Enter presses Add before the box loses focus
        Add(Kind == FamilyKind.Speed && Value < 0.05 ? 0 : Value);
    }

    private void AddNozzlesBtn_Click(object sender, RoutedEventArgs e)
    {
        foreach (double d in _nozzleDensities) Add(d);
    }

    private void Add(double v)
    {
        if (Values.Contains(v)) return;
        Values.Add(v);
        Values.Sort();
        RefreshList();
    }

    private void RemoveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (ValuesListBox.SelectedIndex < 0) return;
        Values.RemoveAt(ValuesListBox.SelectedIndex);
        RefreshList();
    }

    private void ValuesListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete) RemoveBtn_Click(sender, e);
    }

    private void RefreshList()
    {
        ValuesListBox.ItemsSource = Values.Select(v => Kind == FamilyKind.Speed
            ? v <= 0 ? "Floating" : $"{v:0.00} in/s"
            : $"{v:0.00} g/cm³" + (v <= 1.00 ? "   (floating)" : "")).ToList();
        UpdateOk();
    }

    private void UpdateOk()
    {
        int n = Kind == FamilyKind.Class ? SelectedWeights.Count : Values.Count;
        OkBtn.IsEnabled = n > 0;
        OkBtn.Content = n > 0 ? $"Generate {n}" : "Generate";
    }

    private void OkBtn_Click(object sender, RoutedEventArgs e)
    {
        s_last = Kind;
        DialogResult = true;
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
