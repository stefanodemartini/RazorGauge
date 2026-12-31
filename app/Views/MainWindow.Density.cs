using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DiametroLineaDesktop.Models;

namespace DiametroLineaDesktop.Views;

/// <summary>
/// The project's density shows in four places (box, segments, nozzles, zones) and is set in one
/// (Stefano 31/12/2026). M1 is the Compound ρ box, M2–M4 the Nozzles table: a double click on a density
/// anywhere else goes there instead of doing nothing.
/// </summary>
public partial class MainWindow
{
    private void SetDensityMenu_Click(object sender, RoutedEventArgs e)
    {
        var m = MenuUnder(SetDensityBtn);
        string? none = ProjectSegments.Count == 0 ? "no design nodes yet" : null;
        AddTo(m, "⚖  Weight of the finished line…", () => FromWeight_Click(this, new RoutedEventArgs()), none,
              "Compound for the chosen core, volume from the nodes. An existing line is weighed in its analysis.");
        AddTo(m, "⏬  Sink speed wanted…", () => FromSinkSpeed_Click(this, new RoutedEventArgs()), none,
              "The density that makes this design sink at the speed you want");
        m.IsOpen = true;
    }

    private void DensityCell_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        var d = e.OriginalSource as DependencyObject;
        while (d is Visual && d is not DataGridCell) d = VisualTreeHelper.GetParent(d);
        if (d is not DataGridCell { Column: { } col } cell) return;
        if (cell.DataContext is NozzleZoneVm zone && col.Header?.ToString() == "ρ g/cm³")
            GoToNozzleDensity(zone.NozzleIndex);
        else if (cell.DataContext is ProjectSegment seg && col == SpWeightColumn)
        {
            // One material along the whole segment: its nozzle. Several: only the zones can tell.
            var inside = NozzleZones.Where(z => z.StartCm < seg.EndCm - 1e-6 && z.EndCm > seg.StartCm + 1e-6).ToList();
            if (inside.Count == 0) GoToNozzleDensity(0);
            else if (inside.Count == 1 && inside[0].StartCm <= seg.StartCm + 1e-6 && inside[0].EndCm >= seg.EndCm - 1e-6)
                GoToNozzleDensity(inside[0].NozzleIndex);
            else UiStatus = "This segment has more than one material: set M1 in Compound ρ, M2–M4 in the Nozzles table";
        }
        else return;
        e.Handled = true;
    }

    /// <summary>Opens the density of a nozzle for typing, where it is set.</summary>
    private void GoToNozzleDensity(int index)
    {
        if (index <= 0) { GoToCompoundDensity(); return; }
        if (DensityLocked()) return;
        var nozzle = VisibleNozzles.FirstOrDefault(n => n.Number == index + 1);
        var col = NozzleDefsGrid.Columns.FirstOrDefault(c => c.Header?.ToString() == "ρ g/cm³");
        if (nozzle == null || col == null) return;
        UiStatus = $"{nozzle.DisplayName}: its density is set here, for every zone that uses it";
        Dispatcher.InvokeAsync(() =>
        {
            NozzleDefsGrid.SelectedItem = nozzle;
            NozzleDefsGrid.ScrollIntoView(nozzle, col);
            NozzleDefsGrid.CurrentCell = new DataGridCellInfo(nozzle, col);
            NozzleDefsGrid.Focus();
            NozzleDefsGrid.BeginEdit();
        }, DispatcherPriority.Input);
    }

    private void GoToCompoundDensity()
    {
        if (DensityLocked()) return;
        UiStatus = "M1 is the base material: its density is set here (Compound ρ), typed or with Set from ▾";
        // After the click that asked for it, which would take the focus back to the table.
        Dispatcher.InvokeAsync(() =>
        {
            SharedDensityBox.Focus();
            SharedDensityBox.SelectAll();
        }, DispatcherPriority.Input);
    }

    private bool DensityLocked()
    {
        if (_isCompensatedDerivative) UiStatus = "IsoSink file: its densities are locked, change the original design";
        return _isCompensatedDerivative;
    }
}
