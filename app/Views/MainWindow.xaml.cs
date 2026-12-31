using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using WpfColor    = System.Windows.Media.Color;
using ScottColor  = ScottPlot.Color;
// WinForms is referenced only for ColorDialog — disambiguate the colliding event types
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using KeyEventArgs   = System.Windows.Input.KeyEventArgs;
using MessageBox     = System.Windows.MessageBox;
using Microsoft.Win32;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;
using DiametroLineaDesktop.ViewModels;
using ScottPlot;
using static DiametroLineaDesktop.Services.ChartGeometry;

namespace DiametroLineaDesktop.Views;

public partial class MainWindow : System.Windows.Controls.UserControl, INotifyPropertyChanged
{
    private readonly MainViewModel _vm = new();
    private bool _plotInitialized = false;
    private bool _autoFitEnabled = true;
    private bool _chartControlsInitialized = false;
    private readonly List<ImportedSeries> _importedSeries = new();
    private string _lastImportedFile = "-";
    private string _uiStatus = "Ready";

    // Layer visibility
    private bool _showScanLayer    = true;
    private bool _showDesignLayer  = true;
    private bool _showSinkSpeedMap = false;
    private bool _inCompMode          = false;
    private bool _isCompensatedDerivative = false; // true when the loaded file is itself a forked IsoSink snapshot
    // True when the segments carry real per-slice materials that are NOT a live target-speed
    // compensation: a design whose zones have their own density, or a loaded IsoSink snapshot whose baked
    // materials are already stated in its own Nozzles/Zones (so SyncNozzleDensitiesFromComp must
    // not overwrite them). Either way the coloured per-slice profile is what gets drawn.
    private bool _zoneDerivedComp     = false;
    private double[]? _compMaterialDensities; // the real materials of the compensation being written — ramps excluded
    private CompCompound[]? _compCompounds;   // its nozzles: (material, colour) pairs, see CompoundsOf
    private Func<double, string>? _compColorAt; // NC colour zones carried into the IsoSink file being written; null = one colour
    private bool _lastZoneAdaptChoice = true; // "adjust diameters to preserve mass" — sticky across edits

    // Segment drawing — node.Y stores FULL DIAMETER in mm (not radius)
    private readonly List<(double X, double Y)> _segmentNodes = new();
    // Multi-step undo: snapshots of the full node list (index 0 = oldest, ^1 = newest)
    private readonly List<List<(double X, double Y)>> _undoHistory = new();
    private const int MaxUndoSteps = 100;
    private bool _segmentDrawMode = false;

    // Segment table (bound to Project DataGrid in XAML)
    public ObservableCollection<ProjectSegment> ProjectSegments { get; } = new();

    // What the Segments DataGrid (and the PDF table) actually show — identical to ProjectSegments
    // for a normal design, but grouped into material-zone rows for a loaded compensated snapshot
    // (see BuildDisplaySegments). ProjectSegments itself stays at full ~1cm precision everywhere
    // else (totals, sink speed, the chart) — only this reporting view is summarized.
    public ObservableCollection<ProjectSegment> DisplaySegments { get; } = new();

    // Node table — editable DataGrid in Project panel (also bound in XAML)
    public ObservableCollection<DesignNode> DesignNodes { get; } = new();
    private bool _syncingNodes = false;

    // Nozzle materials (fixed 4) + zone assignments
    public ObservableCollection<NozzleDefinitionVm> Nozzles    { get; } = new();
    public ObservableCollection<NozzleZoneVm>       NozzleZones { get; } = new();
    /// <summary>What the Zones table shows: the real zones in order along the line, with the base
    /// material (M1) stretches between them as read-only rows — see <see cref="RebuildZoneSequence"/>.</summary>
    public ObservableCollection<NozzleZoneVm>       ZoneSequence { get; } = new();
    // Subset of Nozzles actually shown in the grid: only the materials the flyline really needs
    // (M1 alone for a single-material line; more only when distinct colours/densities are in use).
    public ObservableCollection<NozzleDefinitionVm> VisibleNozzles { get; } = new();
    private int _activeNozzleIndex = 0;
    // Two densities closer than this are treated as the same material (same nozzle) —
    // below the practical resolution of blending/extrusion in production.
    // A project made from a prototype holds real pieces, not materials to extrude: exact there
    // (0.0005 = the same density typed or rounded differently).
    private double DensityMergeThreshold => _exactDensities ? 0.0005 : 0.02;
    private bool _exactDensities;

    /// <summary>M1 never appears as a row in NozzleZones — it's the implicit base material, not an
    /// explicit zone (same reasoning as the chart legend and the PDF materials card). Shown as a
    /// pinned caption above the zones grid so it isn't read as "missing".</summary>
    public string M1ZoneColorHex => Nozzles.Count > 0 ? Nozzles[0].ColorHex : "888888";
    public string M1ZoneSummaryText => Nozzles.Count > 0
        ? $"M1 · ρ {Nozzles[0].DensityGCm3:0.00} g/cm³ · default — fills the line wherever no zone below applies"
        : string.Empty;

    private void NotifyM1ZoneSummaryChanged()
    {
        OnPropertyChanged(nameof(M1ZoneColorHex));
        OnPropertyChanged(nameof(M1ZoneSummaryText));
    }

    private string _colorNote = string.Empty;
    public string ColorNote
    {
        get => _colorNote;
        set { _colorNote = value; OnPropertyChanged(nameof(ColorNote)); MarkDirty(); }
    }

    private string _coreType = string.Empty;
    public string CoreType
    {
        get => _coreType;
        set
        {
            _coreType = value;
            OnPropertyChanged(nameof(CoreType));
            // Picking a catalogue entry fills the diameter in; picking a generic one clears it, so
            // a core with no known size draws nothing instead of keeping the previous one's.
            var spec = CoreCatalog.Find(value);
            // A new catalogue entry brings its own density; a typed core keeps none until set.
            _coreDensityGCm3 = null;
            CoreDiameterMm = spec?.NominalMm;
            OnPropertyChanged(nameof(CoreSpecText));
            MarkDirty();
            RecomputeForCore();
            RefreshPlot();
        }
    }

    private bool _showCore = true;
    /// <summary>Whether the core is drawn in the design chart. The PDF lists the core whenever one
    /// is picked, regardless of this switch (since 16/11/2026: hiding it from the chart had silently
    /// dropped it from the manufacturer's sheet).</summary>
    public bool ShowCore
    {
        get => _showCore;
        set
        {
            if (_showCore == value) return;
            _showCore = value;
            OnPropertyChanged(nameof(ShowCore));
            MarkDirty();
            RefreshPlot();
        }
    }

    private double? _coreDiameterMm;
    /// <summary>Null when the core has no known diameter — nothing is drawn and nothing is claimed.</summary>
    public double? CoreDiameterMm
    {
        get => _coreDiameterMm;
        set
        {
            if (Nullable.Equals(_coreDiameterMm, value)) return;
            _coreDiameterMm = value is double d && d > 0 ? d : null;
            OnPropertyChanged(nameof(CoreDiameterMm));
            OnPropertyChanged(nameof(CoreSpecText));
            MarkDirty();
            RecomputeForCore();
            RefreshPlot();
        }
    }

    /// <summary>The file's own core density, or null to take the catalogue's (see LineCore.FromProject).</summary>
    private double? _coreDensityGCm3;

    /// <summary>
    /// Core + coating: points the physics at the current core and recomputes everything that
    /// depends on it — speeds (zones, baked C slices, Sink column and map), masses, AFTMA. Every
    /// stored density is the compound, so changing the core changes the line's real mass.
    /// </summary>
    private void RecomputeForCore()
    {
        LineCore.Current = CurrentCoreModel();
        if (ProjectSegments.Count == 0) return;
        OnWaterChanged();      // same recompute a water change needs: speeds, zones, C slices, map
        RefreshTotals();
        RefreshAfftaBadge();
        RefreshAnalysisPlot();
    }

    private CoreModel? CurrentCoreModel()
    {
        double? rho = _coreDensityGCm3 ?? CoreCatalog.Find(_coreType)?.DensityGCm3;
        return _coreDiameterMm is > 0 && rho is > 0 ? new CoreModel(_coreDiameterMm.Value, rho.Value) : null;
    }

    /// <summary>What the picker shows under the combo: the supplier's range when the core came from
    /// the catalogue, the bare diameter when it was typed, nothing when it has none.</summary>
    public string CoreSpecText
    {
        get
        {
            var spec = CoreCatalog.Find(_coreType);
            if (spec != null)
            {
                var mass = spec.GramsPerMeter is double g
                    ? $" · {g:0.00} g/m · ρ {spec.DensityGCm3:0.00}{(spec.Estimated ? " (estimated)" : "")}"
                    : string.Empty;
                return _coreDiameterMm is double d && Math.Abs(d - spec.NominalMm) > 1e-9
                    ? $"{spec.RangeText}{mass} · using {d:0.000} mm"
                    : $"{spec.RangeText}{mass} · using {spec.NominalMm:0.000} mm";
            }
            return _coreDiameterMm is double dm ? $"Ø {dm:0.000} mm" : "no diameter — core not drawn";
        }
    }

    private string _laserMark = string.Empty;
    public string LaserMark
    {
        get => _laserMark;
        set { _laserMark = value; OnPropertyChanged(nameof(LaserMark)); MarkDirty(); }
    }

    /// <summary>Printed when the laser-mark field is empty; shown in grey inside it. Follows the
    /// project name, so it is never saved in the file. A measured line gets none.</summary>
    public string LaserMarkDefault =>
        _kind == TabKind.Project ? LineFileName.Parse(_projectName).ToLaserMark() : string.Empty;

    private string _laserMarkFromTip = string.Empty;
    public string LaserMarkFromTip
    {
        get => _laserMarkFromTip;
        set { _laserMarkFromTip = value; OnPropertyChanged(nameof(LaserMarkFromTip)); MarkDirty(); }
    }

    private string _laserMarkFromEnd = string.Empty;
    public string LaserMarkFromEnd
    {
        get => _laserMarkFromEnd;
        set { _laserMarkFromEnd = value; OnPropertyChanged(nameof(LaserMarkFromEnd)); MarkDirty(); }
    }

    // Hover measurement annotation on the chart (re-created each mouse move)
    private ScottPlot.Plottables.Text?         _hoverLabel;
    private ScottPlot.Plottables.VerticalLine? _hoverLine;

    // Node drag state
    private double? _draggingNodeX    = null;
    private double? _dragStartNodeX   = null; // original X at drag start, for label remap
    private const double DragHitRadiusPx = 12.0;

    // Label drag state — allows repositioning labels like Excel chart labels
    private double?                _draggingLabelNodeX   = null;
    private System.Windows.Point   _labelDragStartMouse;
    private (double LX, double LY) _labelDragStartOffset;
    private const double           LabelHitRadiusPx = 26.0;
    // Per-node label positions in DATA coordinates (keyed by node X); persisted in project file
    private readonly Dictionary<double, (double LX, double LY)> _nodeLabelOffsets = new();

    // Project state
    private string? _currentProjectPath = null;
    private bool    _isDirty            = false;
    private string  _projectName        = "Untitled";
    private DateTime _projectCreatedAt  = DateTime.UtcNow;
    private bool    _designMode         = false;   // = Kind == Project (MainWindow.Workspace.cs)
    // Design line color is always derived from M1 (Nozzles[0])
    private ScottColor DesignColor
    {
        get
        {
            if (Nozzles.Count > 0)
            {
                try
                {
                    var hex = Nozzles[0].ColorHex;
                    return new ScottColor(
                        Convert.ToByte(hex[0..2], 16),
                        Convert.ToByte(hex[2..4], 16),
                        Convert.ToByte(hex[4..6], 16));
                }
                catch { }
            }
            return new ScottColor(220, 50, 50);
        }
    }

    // Persists user-edited segment names and specific weights across RefreshSegmentTable() calls.
    // Key: the segment's StartCm (its left boundary node's X). NOT the order index — inserting a
    // node earlier in the line used to shift every downstream segment's index by one, silently
    // reattaching each name/weight/Head flag to the wrong physical segment. A start-X key only
    // ever affects the one segment actually split by the new node; every other segment, before or
    // after it, keeps its own identity untouched. Same key space as _nodeLabelOffsets, which
    // already uses this pattern (see RemapLabelOffset) — dragging a node must remap both together.
    private readonly Dictionary<double, (string Name, double SpecWeight, bool IsHead)> _segmentMetadata = new();

    private bool   _useSharedDensity = true; // always true — uniform material density
    private double _sharedDensity    = 0.0;

    // NC nozzle state: saved before each comp sync, restored when switching back to NC mode
    private readonly string[] _ncNozzleColors = { "DC3232", "F5F5F5", "28A428", "3296FF" };
    private readonly string[] _ncNozzleLabels = { "", "", "", "" };
    // True only between SyncNozzleDensitiesFromComp overwriting the nozzles and UpdateCompModeUI
    // putting them back — otherwise there is nothing to restore, and "restoring" the defaults
    // above wiped the user's own M1 colour every time the last real zone was removed.
    private bool _ncNozzleSnapshotTaken = false;

    private bool   _waterIsSalt = false;
    private double _waterTempC  = 20.0;
    private double _compTargetSpeedIns = 1.0; // current comp target in in/s (display only)
    private double _compMinSpeedMs     = 0;   // min NC sink speed across segments
    private double _compMaxSpeedMs     = 0;   // max NC sink speed across segments
    private double _compTargetSpeedMs  = 0;   // user-selected target (0 = use max)
    private LineDensityClass _lineType = LineDensityClass.Floating;
    private bool   _isFullLine = false;
    private string _afftaBadge = "AFTMA: —";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string UiStatus
    {
        get => _uiStatus;
        set { _uiStatus = value; OnPropertyChanged(nameof(UiStatus)); }
    }

    public string ImportedSeriesStatus   => $"Serie importate: {_importedSeries.Count}";
    public string LastImportedFileStatus => $"Ultimo CSV: {_lastImportedFile}";
    public string AutoFitStatus          => $"Auto-fit: {(_autoFitEnabled ? "ON" : "OFF")}";
    public string SmoothingAlphaStatus   => $"Alpha: {_vm.Settings.Chart.SmoothingAlpha:0.00}";
    public string LineWidthStatus        => $"Spessore: {_vm.Settings.Chart.LineWidth}";
    public string FilteredOpacityStatus  => $"Filtro: {_vm.Settings.Chart.FilteredOpacity:0.00}";
    public string RawOpacityStatus       => $"Raw: {_vm.Settings.Chart.RawOpacity:0.00}";
    public string DrawModeStatus         => _segmentDrawMode ? "DISEGNO SEGMENTI ATTIVO" : string.Empty;
    public string SegmentNodesStatus     => _segmentNodes.Count > 0 ? $"Nodi: {_segmentNodes.Count}" : string.Empty;

    /// <summary>
    /// The line's declared behaviour in the water. Kept in sync with the physics by
    /// UpdateSinkingSpeeds once any density is set, the way the two-way flag always was.
    /// </summary>
    public LineDensityClass LineType
    {
        get => _lineType;
        set
        {
            if (_lineType == value) return;
            _lineType = value;
            OnPropertyChanged(nameof(LineType));
            OnPropertyChanged(nameof(IsFloatingType));
            OnPropertyChanged(nameof(IsNeutralType));
            OnPropertyChanged(nameof(IsSinkingType));
            OnPropertyChanged(nameof(IsSinking));
            UpdateLineTypeUI();
            MarkDirty();
        }
    }

    // One per radio button. A setter only acts on being checked: WPF also fires the unchecked
    // sibling, and acting on that would write the type twice per click, the second time wrongly.
    public bool IsFloatingType
    {
        get => _lineType == LineDensityClass.Floating;
        set { if (value) LineType = LineDensityClass.Floating; }
    }
    public bool IsNeutralType
    {
        get => _lineType == LineDensityClass.Neutral;
        set { if (value) LineType = LineDensityClass.Neutral; }
    }
    public bool IsSinkingType
    {
        get => _lineType == LineDensityClass.Sinking;
        set { if (value) LineType = LineDensityClass.Sinking; }
    }

    /// <summary>"Anything but floating" — what the compensation tools and the saved file care
    /// about. A neutral line is density-engineered, so it keeps them.</summary>
    public bool IsSinking => _lineType != LineDensityClass.Floating;
    public bool IsFullLine
    {
        get => _isFullLine;
        set { _isFullLine = value; OnPropertyChanged(nameof(IsFullLine)); UpdateLineTypeUI(); RefreshSegmentTable(); RefreshPlot(); }
    }
    public string AfftaBadge
    {
        get => _afftaBadge;
        private set { _afftaBadge = value; OnPropertyChanged(nameof(AfftaBadge)); }
    }

    private string _hoverCoordsStatus = string.Empty;
    public  string HoverCoordsStatus
    {
        get => _hoverCoordsStatus;
        set { _hoverCoordsStatus = value; OnPropertyChanged(nameof(HoverCoordsStatus)); }
    }

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        InitializeChartControls();

        _vm.OnConnected += async () =>
        {
            _vm.Points.CollectionChanged -= Points_CollectionChanged;
            await _vm.OnConnectedHistoryAsync();
            _vm.Points.CollectionChanged += Points_CollectionChanged;
            Dispatcher.Invoke(() =>
            {
                // Points arrived live while connecting (the gauge is scanning now): it is an analysis.
                if (_kind == TabKind.None && _vm.Points.Count > 0) SetKind(TabKind.Analysis);
                JoinScanInProgress();
                UpdateGaugeScanUi();
                RefreshPlot();
            });
        };

        _vm.OnDataCleared += () => Dispatcher.Invoke(RefreshPlot);

        Loaded += async (_, _) =>
        {
            // A tab's view gets Loaded again whenever it moves to another window (Chrome-style
            // tabs): everything below is one-time setup, so it runs on the first Loaded only.
            if (_loadedOnce) return;
            _loadedOnce = true;
            ApplyDesignMode();   // apply immediately so UI never flashes in scan mode
            SetupPlot();
            UpdateLineTypeUI();
            _autoFitEnabled = _vm.Settings.Chart.AutoFit;
            _vm.Points.CollectionChanged += Points_CollectionChanged;
            _vm.PropertyChanged += (s, e) =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    RefreshStatusBar();
                    if (e.PropertyName == nameof(MainViewModel.ScanReceiving))
                    {
                        RefreshPlot();
                        UpdateRangeUi();
                    }
                    if (e.PropertyName == nameof(MainViewModel.GaugeScanPoints))
                        UpdateGaugeScanUi();
                    if (e.PropertyName is nameof(MainViewModel.PositionCursorCm) or nameof(MainViewModel.GotoTargetCm))
                        UpdatePositionCursor();
                    if (e.PropertyName == nameof(MainViewModel.ConnectionStatus))
                    {
                        bool connected = _vm.ConnectionStatus.Contains("Connesso", StringComparison.OrdinalIgnoreCase)
                                      || _vm.ConnectionStatus.Contains("OK",       StringComparison.OrdinalIgnoreCase);
                        ConnLed.Fill = connected
                            ? new System.Windows.Media.SolidColorBrush((WpfColor)System.Windows.Media.ColorConverter.ConvertFromString("#28C996"))
                            : new System.Windows.Media.SolidColorBrush((WpfColor)System.Windows.Media.ColorConverter.ConvertFromString("#E85454"));
                    }
                });
            };
            // Only the first tab connects to the gauge: one WebSocket, one place where scans land.
            if (_isPrimaryTab) await _vm.InitializeAsync();
            RefreshPlot();
            RefreshStatusBar();
            UpdateProjectTitle();
            // A tab opened with "+": load its file now that the plot exists.
            if (PendingOpenPath is { } pending)
            {
                PendingOpenPath = null;
                try { LoadProjectFromFile(pending); }
                catch (Exception ex)
                {
                    MessageBox.Show($"Could not open project:\n{ex.Message}", "Error",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            RunPendingArchive();
            RunPendingKind();
            // Open .flp passed on the command line (double-click via file association)
            var args = Environment.GetCommandLineArgs();
            if (_isPrimaryTab && args.Length > 1 && System.IO.File.Exists(args[1])
                && args[1].EndsWith(".flp", StringComparison.OrdinalIgnoreCase))
            {
                try { LoadProjectFromFile(args[1]); }
                catch (Exception ex)
                {
                    MessageBox.Show($"Could not open project:\n{ex.Message}", "Error",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        };


        // Ctrl+Z → undo node changes (ignored while typing in a textbox/grid cell)
        PreviewKeyDown += (_, ke) =>
        {
            if (ke.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control
                && Keyboard.FocusedElement is not System.Windows.Controls.TextBox)
            {
                UndoChange();
                ke.Handled = true;
            }
        };
    }

    private void InitializeChartControls()
    {
        CoreTypeCombo.ItemsSource = CoreCatalog.PickerItems;
        SmoothingToggle.IsChecked = _vm.SmoothingEnabled;
        SmoothingAlphaSlider.Value = Math.Clamp(_vm.Settings.Chart.SmoothingAlpha, SmoothingAlphaSlider.Minimum, SmoothingAlphaSlider.Maximum);
        LineWidthSlider.Value = Math.Clamp(_vm.Settings.Chart.LineWidth, (int)LineWidthSlider.Minimum, (int)LineWidthSlider.Maximum);
        FilteredOpacitySlider.Value = Math.Clamp(_vm.Settings.Chart.FilteredOpacity, FilteredOpacitySlider.Minimum, FilteredOpacitySlider.Maximum);
        RawOpacitySlider.Value = Math.Clamp(_vm.Settings.Chart.RawOpacity, RawOpacitySlider.Minimum, RawOpacitySlider.Maximum);
        _chartControlsInitialized = true;
    }

    private void OnPropertyChanged(string propertyName)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private void RefreshStatusBar()
    {
        OnPropertyChanged(nameof(ImportedSeriesStatus));
        OnPropertyChanged(nameof(LastImportedFileStatus));
        OnPropertyChanged(nameof(AutoFitStatus));
        OnPropertyChanged(nameof(SmoothingAlphaStatus));
        OnPropertyChanged(nameof(LineWidthStatus));
        OnPropertyChanged(nameof(FilteredOpacityStatus));
        OnPropertyChanged(nameof(RawOpacityStatus));
        OnPropertyChanged(nameof(DrawModeStatus));
        OnPropertyChanged(nameof(SegmentNodesStatus));
    }

    private void SetupPlot()
    {
        if (_plotInitialized) return;
        var plot = PlotControl.Plot;
        plot.Clear();
        plot.XLabel("Length (cm)");
        plot.YLabel("Diameter (mm)");
        plot.ShowLegend();

        PlotControl.PreviewMouseLeftButtonDown  += PlotControl_PreviewMouseLeftButtonDown;
        PlotControl.PreviewMouseRightButtonDown += PlotControl_PreviewMouseRightButtonDown;
        PlotControl.PreviewMouseMove            += PlotControl_PreviewMouseMove;
        PlotControl.PreviewMouseLeftButtonUp    += PlotControl_PreviewMouseLeftButtonUp;
        PlotControl.PreviewMouseDoubleClick     += PlotControl_PreviewMouseDoubleClick;
        InitGotoChartMenu();
        PlotControl.MouseLeave                  += (_, _) =>
        {
            HoverCoordsStatus = string.Empty;
            UpdateHoverAnnotation(null, 0, 0);
        };

        _plotInitialized = true;

        // Initialize 4 fixed nozzle definitions
        for (int ni = 1; ni <= 4; ni++)
        {
            string[] defaultColors = { "DC3232", "F5F5F5", "28A428", "3296FF" };
            var noz = new NozzleDefinitionVm { Number = ni, ColorHex = defaultColors[ni - 1] };
            // IsActive is only "which nozzle a new zone would use" — pure UI selection, never
            // written to the file. Letting it mark the document dirty made a brand-new, untouched
            // project dirty the moment M1 was selected below, so closing the app always asked to
            // save a project nobody had edited.
            noz.PropertyChanged += (_, ev) =>
            {
                RefreshPlot();
                if (ev.PropertyName != nameof(NozzleDefinitionVm.IsActive)) MarkDirty();
                UpdateNozzleBadge();
                if (noz.Number == 1) NotifyM1ZoneSummaryChanged();
                QueueZoneSequence(); // swatches, labels and densities of the rows
            };
            Nozzles.Add(noz);
        }
        Nozzles[0].IsActive = true;
        RefreshVisibleNozzles();
        NozzleZones.CollectionChanged += (_, e) =>
        {
            if (e.NewItems != null)
                foreach (NozzleZoneVm z in e.NewItems)
                    z.PropertyChanged += (_, ev) =>
                    {
                        UpdateNozzleUsageLabels();
                        // Only a moved/reassigned zone changes the sequence — the derived-cell
                        // notifications raised by the rebuild itself must not queue another one.
                        if (ev.PropertyName is nameof(NozzleZoneVm.StartCm) or nameof(NozzleZoneVm.EndCm)
                                            or nameof(NozzleZoneVm.NozzleIndex))
                            QueueZoneSequence();
                    };
            QueueZoneSequence();
            RefreshPlot(); MarkDirty(); UpdateNozzleUsageLabels(); RefreshVisibleNozzles();
            NotifyM1ZoneSummaryChanged();
        };

        PlotControl.Refresh();

        // Analysis chart setup
        var ap = AnalysisPlotControl.Plot;
        ap.Title("Mass Distribution");
        ap.XLabel("Position (cm)");
        ap.YLabel("gr/ft");
        AnalysisPlotControl.Refresh();

        RefreshMeasuredLine();   // existing line panel: its first text
    }

    private void Points_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            // Scan data landing in a blank tab (a scan running on the gauge): it is an analysis.
            if (_kind == TabKind.None && e.Action == NotifyCollectionChangedAction.Add && _plotInitialized)
                SetKind(TabKind.Analysis);
            // Scan thrown away: its analysed stretch means nothing on the next one.
            if (e.Action == NotifyCollectionChangedAction.Reset && _measuredLine is { HasRange: true })
                _measuredLine.RangeFromCm = _measuredLine.RangeToCm = null;
            JoinScanInProgress();
            if (_vm.Points.Count <= 1) UpdateGaugeScanUi();
            RefreshPlot();
            if (e.Action == NotifyCollectionChangedAction.Add)
                MarkDirty();
            QueueMeasuredRefresh();   // existing line photograph follows the scan (debounced)
        });
    }

    private void RefreshPlot()
    {
        if (!_plotInitialized) return;
        try { RefreshPlotCore(); }
        catch (Exception ex)
        {
            UiStatus = $"Chart error: {ex.GetType().Name}: {ex.Message}";
            Console.Error.WriteLine($"[RefreshPlot] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private void RefreshPlotCore()
    {
        var plot = PlotControl.Plot;
        plot.Clear();

        var pts = _vm.Points.Where(p => IsOnChart(p.X)).OrderBy(p => p.X).ToList();
        var displayedYs = GetDisplayedSeries(pts);  // full diameters

        // Design layer first so scan can render on top of it.
        if (_showDesignLayer && _designMode)
        {
            RenderSegmentOverlay(plot);
            DrawCoreBand(plot);
        }
        UpdateCoreWallWarning();

        // Scan + imported series (always on top in design mode so they're not buried).
        if (_showScanLayer && pts.Count > 0)
        {
            double[] xs = pts.Select(p => p.X).ToArray();

            if (_vm.Settings.Chart.ShowFilteredSeries)
            {
                var alpha = (float)Math.Clamp(_vm.Settings.Chart.FilteredOpacity, 0.0, 1.0);
                // In design mode: magenta outline (9/12/2026, was yellow: unreadable on the white background).
                var col = _designMode
                    ? new ScottColor(220, 0, 150).WithAlpha(0.95f)
                    : Colors.Blue.WithAlpha(alpha);
                int lw = _designMode ? 2 : _vm.Settings.Chart.LineWidth;

                double[] topYs = displayedYs.Select(y =>  y / 2.0).ToArray();
                double[] botYs = displayedYs.Select(y => -y / 2.0).ToArray();

                if (!_designMode)
                    DrawLineFill(plot, xs, topYs, botYs, col);

                var top = plot.Add.Scatter(xs, topYs);
                top.LegendText = _designMode ? "Reference line" : "Scan";
                top.LineWidth  = lw;
                top.MarkerSize = 0;
                top.Color      = col;

                var bot = plot.Add.Scatter(xs, botYs);
                bot.LineWidth  = lw;
                bot.MarkerSize = 0;
                bot.Color      = col;
            }

            if (_vm.Settings.Chart.ShowRawSeries)
            {
                var rawAlpha = (float)Math.Clamp(_vm.Settings.Chart.RawOpacity, 0.0, 1.0);
                var rawCol   = Colors.Orange.WithAlpha(rawAlpha);

                var rawTop = plot.Add.Scatter(xs, pts.Select(p =>  p.RawY / 2.0).ToArray());
                rawTop.LegendText = "Raw";
                rawTop.LineWidth  = 1;
                rawTop.MarkerSize = 0;
                rawTop.Color      = rawCol;

                var rawBot = plot.Add.Scatter(xs, pts.Select(p => -p.RawY / 2.0).ToArray());
                rawBot.LineWidth  = 1;
                rawBot.MarkerSize = 0;
                rawBot.Color      = rawCol;
            }

            var hline = plot.Add.HorizontalLine(0);
            hline.Color     = Colors.Gray.WithAlpha(0.4f);
            hline.LineWidth = 0.8f;

            if (_vm.ScanReceiving && displayedYs.Length > 0)
            {
                double lastX    = pts[^1].X;
                double lastDiam = displayedYs[^1];
                var ann = plot.Add.Text($"Ø {lastDiam:0.##} mm\n{lastX:0.#} cm",
                                        lastX, lastDiam / 2.0);
                ann.LabelFontSize        = 11;
                ann.LabelBold            = true;
                ann.LabelFontColor       = Colors.DarkRed;
                ann.LabelBackgroundColor = Colors.White.WithAlpha(0.90f);
                ann.LabelBorderColor     = Colors.DarkRed;
                ann.LabelBorderWidth     = 1f;
                ann.LabelPadding         = 4;
                ann.OffsetX              = 10;
                ann.OffsetY              = -10;
            }
        }

        // Imported comparison series.  Design overlays are always visible; scan-type
        // series (imported CSVs and "(scan)" overlays) follow the Show/Hide Scan button.
        foreach (var series in _importedSeries)
        {
            bool isScanSeries = !series.Name.EndsWith("(design)", StringComparison.OrdinalIgnoreCase);
            if (isScanSeries && !_showScanLayer) continue;

            double[] halfYs = series.Ys.Select(y =>  y / 2.0).ToArray();
            double[] negYs  = series.Ys.Select(y => -y / 2.0).ToArray();

            if (!_designMode)
            {
                DrawLineFill(plot, series.Xs, halfYs, negYs, series.Color);

                var top = plot.Add.Scatter(series.Xs, halfYs);
                top.LegendText = series.Name;
                top.LineWidth  = 2;
                top.MarkerSize = 0;
                top.Color      = series.Color.WithAlpha(0.85f);

                var bot = plot.Add.Scatter(series.Xs, negYs);
                bot.LineWidth  = 2;
                bot.MarkerSize = 0;
                bot.Color      = series.Color.WithAlpha(0.85f);
                continue;
            }

            // Design mode: no fill at all — a tinted silhouette over the design changed the design's
            // own colours and blurred where each outline actually runs. The overlay is instead a
            // dashed outline in its own colour on a dark halo, drawn on top: the design keeps its
            // solid outline and fill untouched, and the two edges read apart even where they are
            // a few hundredths of a mm from each other.
            foreach (double[] ys in new[] { halfYs, negYs })
            {
                var halo = plot.Add.Scatter(series.Xs, ys);
                halo.LineWidth  = 5.5f;
                halo.MarkerSize = 0;
                halo.Color      = new ScottColor(0, 0, 0).WithAlpha(0.55f);

                var line = plot.Add.Scatter(series.Xs, ys);
                line.LineWidth   = 2.5f;
                line.MarkerSize  = 0;
                line.Color       = series.Color;
                line.LinePattern = ScottPlot.LinePattern.Dashed;
                if (ReferenceEquals(ys, halfYs)) line.LegendText = series.Name;
            }
        }

        // Orientation labels — always show in design mode so the user knows which end is which
        if (_designMode && _segmentNodes.Count >= 2)
        {
            var sorted = _segmentNodes.OrderBy(n => n.X).ToList();
            double xMin = sorted[0].X;
            double xMax = sorted[^1].X;
            double yTop = sorted.Max(n => n.Y) / 2.0;

            // Anchored so the text box sits entirely outside the profile's own X range (left of
            // xMin, right of xMax) — arrows still point inward at the actual end — so it never
            // overlaps the dimension chain, S1 tag or node labels that live inside that range.
            var tipLbl = plot.Add.Text("FLY TIP >", xMin, yTop);
            tipLbl.LabelFontSize        = 10;
            tipLbl.LabelBold            = true;
            tipLbl.LabelFontColor       = new ScottColor(80, 200, 255);
            tipLbl.LabelBackgroundColor = ScottPlot.Colors.Transparent;
            tipLbl.LabelBorderColor     = ScottPlot.Colors.Transparent;
            tipLbl.LabelAlignment       = Alignment.UpperRight;

            var reelLbl = plot.Add.Text("< REEL", xMax, yTop);
            reelLbl.LabelFontSize        = 10;
            reelLbl.LabelBold            = true;
            reelLbl.LabelFontColor       = new ScottColor(80, 200, 255);
            reelLbl.LabelBackgroundColor = ScottPlot.Colors.Transparent;
            reelLbl.LabelBorderColor     = ScottPlot.Colors.Transparent;
            reelLbl.LabelAlignment       = Alignment.UpperLeft;
        }

        plot.XLabel("Length (cm)");
        plot.YLabel("Diameter (mm)");
        plot.ShowLegend();

        bool hasAnyData = pts.Count > 0 || _segmentNodes.Count > 0 || _importedSeries.Count > 0;
        if (!hasAnyData)
        {
            // Empty project: reset to a neutral default so the axes don't accumulate
            plot.Axes.SetLimits(0, 1000, -5, 5);
        }
        else if (_autoFitEnabled)
        {
            plot.Axes.AutoScale();
            // Add extra bottom margin so node labels don't clip against the canvas edge
            var yRange = plot.Axes.GetLimits().Rect.Height;
            var limits = plot.Axes.GetLimits();
            plot.Axes.SetLimitsY(limits.Bottom - yRange * 0.12, limits.Top + yRange * 0.18);
        }
        DrawPositionCursor(plot);   // after the fit: the cursor never changes the zoom
        DrawMeasuredHeadBoundary(plot);
        DrawAnalysisRange(plot);
        PlotControl.Refresh();
        RefreshStatusBar();
    }

    // ScottPlot 5 WPF: Refresh() dispatches async via InvalidateVisual, so AutoScale()
    // called inside RefreshPlot doesn't always compute correct bounds before the render.
    // Call this after RefreshPlot() in operations that must guarantee the view fits the data.
    // Note: always forces a fit regardless of _autoFitEnabled (that flag only gates live-scan updates).
    private void FitAfterRefresh()
    {
        PlotControl.Plot.Axes.AutoScale();
        PlotControl.Refresh();
    }

    /// <summary>
    /// Called after adding/dragging a node.  Guarantees the chart X range is wide
    /// enough that the user can click at new integer positions to place more nodes.
    /// Without this, AutoScale collapses to just the node span (e.g. X:[0,1]) and
    /// every subsequent click rounds to an already-existing node X, replacing it.
    /// </summary>
    private void EnsureWideDrawingView(double anchorX)
    {
        const double MinViewWidth = 1500.0; // cm — enough to cover any fly line

        var lim = PlotControl.Plot.Axes.GetLimits();

        // Derive a span that covers all nodes + generous margins.
        double nodesXMin = _segmentNodes.Count > 0 ? _segmentNodes.Min(n => n.X) : anchorX;
        double nodesXMax = _segmentNodes.Count > 0 ? _segmentNodes.Max(n => n.X) : anchorX;
        double wantLeft  = Math.Min(nodesXMin - 150, 0);
        double wantRight = Math.Max(nodesXMax + 500, wantLeft + MinViewWidth);

        // Only intervene when the current X range is too narrow.
        // (If the user scrolled/zoomed to a useful view, respect it.)
        if (lim.Rect.Width < MinViewWidth)
        {
            PlotControl.Plot.Axes.SetLimits(wantLeft, wantRight, lim.Bottom, lim.Top);
            PlotControl.Refresh();
        }
    }

    // Redraw after a node add/drag without disturbing the user's pan/zoom.
    // The view is captured before the edit and restored afterwards, so placing
    // each node no longer re-fits or zooms the chart.  Only a degenerate view
    // (the fresh-project default, ~[0,1]) is widened so the first nodes are
    // placeable; once a real view exists it is always preserved.
    private void RefreshPlotPreservingView(double anchorX)
    {
        const double DegenerateWidth = 50.0; // cm — below this the view isn't a real one

        var before = PlotControl.Plot.Axes.GetLimits();
        bool viewUsable = before.Rect.Width >= DegenerateWidth;

        RefreshPlot();

        if (viewUsable)
        {
            PlotControl.Plot.Axes.SetLimits(before.Left, before.Right, before.Bottom, before.Top);
            PlotControl.Refresh();
        }
        else
        {
            EnsureWideDrawingView(anchorX);
        }
    }

    /// <summary>
    /// The core, drawn inside the coating at its true size — design chart only, where the taper is
    /// being shaped. A braided core runs one diameter the whole length, so it is a constant band in
    /// the same ±d/2 system the profile itself uses, which is what makes "in proportion" free here.
    ///
    /// Nothing is drawn when the core has no known diameter: a generic or hand-named core gets no
    /// invented size. And where the core is thicker than the coating around it the band simply
    /// sticks out of the profile — that is not a drawing glitch but the design saying it cannot be
    /// built there, so it is left visible rather than clipped away.
    /// </summary>
    /// <summary>
    /// Shown under the core picker while designing: red when the core leaves less than
    /// <see cref="LineCore.MinCoatWallMm"/> of coating per side at the thinnest point of the line.
    /// Core max = thinnest Ø − 2 × wall (Stefano, 20/11/2026: the core follows the line, down to a
    /// 0.60 mm finished line). Empty when there is no core diameter or no design.
    /// </summary>
    public string CoreWallWarning { get; private set; } = string.Empty;

    private void UpdateCoreWallWarning()
    {
        string text = string.Empty;
        if (_designMode && _coreDiameterMm is double core && core > 0)
        {
            double dMin = double.PositiveInfinity, atCm = double.NaN;
            void Take(double d, double x) { if (d > 0 && d < dMin) { dMin = d; atCm = x; } }
            foreach (var seg in ProjectSegments)
            {
                Take(seg.StartDiameterMm, seg.StartCm);
                Take(seg.EndDiameterMm, seg.StartCm + seg.LengthCm);
                var ds = seg.CompSliceDiamsMm; var xs = seg.CompSliceXsCm;
                for (int i = 0; i < ds.Length && i < xs.Length; i++) Take(ds[i], xs[i]);
            }
            if (double.IsInfinity(dMin)) foreach (var n in _segmentNodes) Take(n.Y, n.X);

            if (!double.IsInfinity(dMin))
            {
                double wall = (dMin - core) / 2.0;
                double maxCore = dMin - 2.0 * LineCore.MinCoatWallMm;
                if (wall < LineCore.MinCoatWallMm - 1e-9)
                    text = $"⚠ Core too thick: thinnest Ø {dMin:0.000} mm at {atCm:0} cm leaves {wall:0.000} mm of coating per side " +
                           $"(min {LineCore.MinCoatWallMm:0.00}). Core max here: {Math.Max(0, maxCore):0.00} mm.";
            }
        }
        if (text != CoreWallWarning) { CoreWallWarning = text; OnPropertyChanged(nameof(CoreWallWarning)); }
    }

    private void DrawCoreBand(ScottPlot.Plot plot)
    {
        if (!_showCore) return;
        if (_coreDiameterMm is not double core || core <= 0) return;
        if (_segmentNodes.Count < 2) return;

        var sorted = _segmentNodes.OrderBy(n => n.X).ToList();
        double x0 = sorted[0].X, x1 = sorted[^1].X;
        if (x1 <= x0) return;

        double half = core / 2.0;
        var xs  = new[] { x0, x1 };
        var top = new[] { half, half };
        var bot = new[] { -half, -half };

        // Pale and flat against the shaded coating, so it reads as something underneath rather than
        // as another profile competing with it.
        var coreCol = new ScottColor(235, 235, 240).WithAlpha(0.92f);
        DrawLineFill(plot, xs, top, bot, coreCol);

        var edgeT = plot.Add.Scatter(xs, top);
        edgeT.Color = new ScottColor(120, 120, 135); edgeT.LineWidth = 1f; edgeT.MarkerSize = 0;
        edgeT.LegendText = $"Core Ø {core:0.000} mm";
        var edgeB = plot.Add.Scatter(xs, bot);
        edgeB.Color = new ScottColor(120, 120, 135); edgeB.LineWidth = 1f; edgeB.MarkerSize = 0;
    }

    // ── Analysis chart: mass/unit-length + cumulative grain weight ────────────
    private void RefreshAnalysisPlot()
    {
        if (!_plotInitialized || !_designMode) return;
        var segs = ProjectSegments;
        var ap   = AnalysisPlotControl.Plot;
        ap.Clear();

        if (segs.Count == 0) { AnalysisPlotControl.Refresh(); return; }

        const double GramsToGrains = 15.4324;
        const double CmToFt        = 1.0 / 30.48;
        const double AfftaBoundCm  = 914.4;   // 30 ft

        // ── Compute gr/ft per segment ──────────────────────────────────────
        var grPerFtList = new List<double>();
        foreach (var seg in segs)
        {
            double v = (seg.MassG > 0 && seg.LengthCm > 0)
                ? (seg.MassG * GramsToGrains) / (seg.LengthCm * CmToFt)
                : 0;
            grPerFtList.Add(v);
        }
        double maxGrPerFt = grPerFtList.Max();
        if (maxGrPerFt <= 0) maxGrPerFt = 1;

        // ── Compute cumulative grains ──────────────────────────────────────
        var cumXs = new List<double>();
        var cumRaw = new List<double>(); // actual grains
        double running = 0;
        cumXs.Add(segs[0].StartCm); cumRaw.Add(0);
        foreach (var seg in segs)
        {
            running += seg.MassG * GramsToGrains;
            cumXs.Add(seg.EndCm);
            cumRaw.Add(running);
        }
        double totalGrains = running;
        // Scale cumulative line to 90% of the bar height range so it fits on same axis
        double scale = totalGrains > 0 ? (maxGrPerFt * 0.9) / totalGrains : 1;
        double[] cumScaled = cumRaw.Select(v => v * scale).ToArray();

        // ── Per-segment gr/ft bars + per-segment CoM dots ─────────────────
        double totalMassWeightedX = 0;
        double totalMassForCoM    = 0;

        for (int i = 0; i < segs.Count; i++)
        {
            var seg = segs[i];
            bool isHead = !_isFullLine || seg.IsHead;

            if (grPerFtList[i] > 0)
            {
                var rect = ap.Add.Rectangle(seg.StartCm, seg.EndCm, 0, grPerFtList[i]);
                rect.FillColor = isHead
                    ? new ScottColor(220, 80, 80).WithAlpha(0.55f)
                    : new ScottColor(80, 140, 220).WithAlpha(0.45f);
                rect.LineWidth = 0;
            }

            // Per-segment center of mass (exact frustum formula)
            if (seg.MassG > 0 && seg.LengthCm > 0)
            {
                double r1 = seg.StartDiameterMm / 2.0;
                double r2 = seg.EndDiameterMm   / 2.0;
                double denom = r1 * r1 + r1 * r2 + r2 * r2;
                double f = denom > 0
                    ? (r1 * r1 + 2 * r1 * r2 + 3 * r2 * r2) / (4.0 * denom)
                    : 0.5;
                double comX = seg.StartCm + f * seg.LengthCm;

                // Accumulate for total CoM — head segments only
                if (isHead)
                {
                    totalMassWeightedX += seg.MassG * comX;
                    totalMassForCoM    += seg.MassG;
                }

                // Draw a small tick at the CoM position at bar height
                if (grPerFtList[i] > 0)
                {
                    double barH = grPerFtList[i];
                    var tick = ap.Add.Scatter(new[] { comX }, new[] { barH });
                    tick.MarkerSize  = 7;
                    tick.MarkerShape = ScottPlot.MarkerShape.FilledDiamond;
                    tick.Color       = isHead
                        ? new ScottColor(255, 120, 120)
                        : new ScottColor(120, 180, 255);
                    tick.LineWidth   = 0;
                }
            }
        }

        // ── Cumulative line (scaled, same axis) ────────────────────────────
        var cumLine = ap.Add.Scatter(cumXs.ToArray(), cumScaled);
        cumLine.LegendText = $"Cumul. (total {totalGrains:0} gr)";
        cumLine.LineWidth  = 2;
        cumLine.MarkerSize = 0;
        cumLine.Color      = new ScottColor(80, 220, 160);

        // ── Total center of mass vertical line ─────────────────────────────
        if (totalMassForCoM > 0)
        {
            double totalComX = totalMassWeightedX / totalMassForCoM;
            var headSegs  = segs.Where(s => !_isFullLine || s.IsHead).ToList();
            double headStart = headSegs.Count > 0 ? headSegs[0].StartCm  : segs[0].StartCm;
            double headEnd   = headSegs.Count > 0 ? headSegs[^1].EndCm   : segs[^1].EndCm;
            double comPct    = (totalComX - headStart) / (headEnd - headStart) * 100.0;

            string comChar = FlyLinePdfExporter.ClassifyCom(comPct);
            var comColor = comPct switch
            {
                < 40   => new ScottColor(255, 100, 100),
                < 47   => new ScottColor(100, 220, 100),
                <= 53  => new ScottColor(100, 200, 255),
                <= 60  => new ScottColor(255, 180, 50),
                _      => new ScottColor(255, 80, 80),
            };

            var comLine = ap.Add.VerticalLine(totalComX);
            comLine.Color       = comColor.WithAlpha(0.9f);
            comLine.LineWidth   = 2f;
            comLine.LinePattern = ScottPlot.LinePattern.Dashed;

            var comLbl = ap.Add.Text($"CoM {comPct:0.0}%  {comChar}", totalComX, maxGrPerFt);
            comLbl.LabelFontSize        = 9;
            comLbl.LabelBold            = true;
            comLbl.LabelFontColor       = comColor;
            comLbl.LabelBackgroundColor = new ScottColor(20, 20, 30).WithAlpha(0.75f);
            comLbl.LabelBorderColor     = ScottPlot.Colors.Transparent;
            comLbl.LabelAlignment       = Alignment.UpperCenter;
        }

        // ── AFTMA 30 ft boundary ───────────────────────────────────────────
        var vline = ap.Add.VerticalLine(AfftaBoundCm);
        vline.Color       = new ScottColor(255, 200, 50).WithAlpha(0.85f);
        vline.LineWidth   = 1.5f;
        vline.LinePattern = ScottPlot.LinePattern.Dashed;

        // Use the same frustum-volume formula as ComputeAfftaBadge so the two numbers always agree
        double grAt30   = 0;
        double covered30 = 0;
        foreach (var seg in segs)
        {
            if (covered30 >= AfftaBoundCm || seg.StartCm >= AfftaBoundCm) break;
            double segLen  = seg.LengthCm;
            double usedLen = Math.Min(segLen, AfftaBoundCm - covered30);
            if (usedLen <= 0 || seg.SpecWeightGCm3 <= 0) { covered30 += usedLen; continue; }
            double frac   = usedLen / segLen;
            double r1     = seg.StartDiameterMm / 2.0;
            double r2p    = r1 + (seg.EndDiameterMm / 2.0 - r1) * frac;
            double lenMm  = usedLen * 10.0;
            double volMm3 = Math.PI * lenMm / 3.0 * (r1*r1 + r1*r2p + r2p*r2p);
            grAt30   += (volMm3 / 1000.0 * seg.SpecWeightGCm3
                         + LineCore.CoreMassCorrectionG(seg.StartDiameterMm, r2p * 2, usedLen, seg.SpecWeightGCm3))
                        * GramsToGrains;
            covered30 += usedLen;
        }
        var lbl = ap.Add.Text($"30ft: {grAt30:0} gr", AfftaBoundCm, 0);
        lbl.LabelFontSize        = 9;
        lbl.LabelFontColor       = new ScottColor(255, 200, 50);
        lbl.LabelBackgroundColor = ScottPlot.Colors.Transparent;
        lbl.LabelBorderColor     = ScottPlot.Colors.Transparent;
        lbl.LabelAlignment       = Alignment.LowerLeft;
        lbl.OffsetX              = 4;

        ap.Title("Mass Distribution  |  red = head  blue = running  * = segment CoM  - = total CoM");
        ap.XLabel("Position (cm)");
        ap.YLabel("gr / ft");
        ap.ShowLegend();
        ap.Axes.AutoScale();
        AnalysisPlotControl.Refresh();
    }

    // ── Project helpers ──────────────────────────────────────────────────────

    private void UpdateProjectTitle()
    {
        var star = _isDirty ? " *" : string.Empty;
        string icon = _kind == TabKind.Analysis ? "🔬 " : _kind == TabKind.Project ? "📐 " : "";
        TabHeader = $"{icon}{_projectName}{star}";
        RefreshLinkedAnalyses();
        OnPropertyChanged(nameof(LaserMarkDefault));
        if (ProjectNameText != null)
            ProjectNameText.Text = $"{_projectName}{star}";
    }

    private void MarkDirty()
    {
        _isDirty = true;
        UpdateProjectTitle();
    }

    private bool ConfirmDiscardIfDirty()
    {
        if (!_isDirty) return true;
        if (_kind == TabKind.Analysis)
        {
            // A scan is never "nothing to lose", untitled or not.
            if (_vm.Points.Count < 2) return true;
            return MessageBox.Show(
                $"The line \"{_projectName}\" has changes that are not in the Line Archive.\nDiscard them and continue?",
                "Unsaved analysis", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
        }
        // Never prompt for an untitled project that was never saved — nothing meaningful to lose
        if (_currentProjectPath == null && _projectName == "Untitled") return true;
        var r = MessageBox.Show(
            $"Project \"{_projectName}\" has unsaved changes.\nDiscard and continue?",
            "Unsaved Changes", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return r == MessageBoxResult.Yes;
    }

    private void ClearProjectState()
    {
        _vm.Points.CollectionChanged -= Points_CollectionChanged;
        _vm.ClearAllData();
        _importedSeries.Clear();
        _segmentNodes.Clear();
        _undoHistory.Clear();
        _nodeLabelOffsets.Clear();
        string[] defaultNozzleColors = { "DC3232", "F5F5F5", "28A428", "3296FF" };
        for (int ni = 0; ni < Nozzles.Count; ni++)
        {
            Nozzles[ni].ColorHex    = defaultNozzleColors[ni];
            Nozzles[ni].DensityGCm3 = 0;
            Nozzles[ni].Label       = string.Empty;
            _ncNozzleColors[ni]     = defaultNozzleColors[ni];
            _ncNozzleLabels[ni]     = string.Empty;
        }
        _ncNozzleSnapshotTaken = false;
        NozzleZones.Clear();
        SetActiveNozzle(0);
        _zoneDerivedComp     = false;
        _lastZoneAdaptChoice = true;
        _exactDensities      = false;
        UpdateNozzleBadge();
        _colorNote = string.Empty;
        OnPropertyChanged(nameof(ColorNote));
        _coreType = string.Empty;
        OnPropertyChanged(nameof(CoreType));
        _coreDiameterMm = null;
        _coreDensityGCm3 = null;
        LineCore.Current = null;
        _measuredLine = null;
        _measuredResult = null;
        _archiveLine = null;
        _templateLineUid = null;
        if (MeasuredSummaryText != null) RefreshMeasuredLine();
        UpdateArchiveUi();
        OnPropertyChanged(nameof(CoreDiameterMm));
        OnPropertyChanged(nameof(CoreSpecText));
        _laserMark = string.Empty;
        OnPropertyChanged(nameof(LaserMark));
        _laserMarkFromTip = string.Empty;
        OnPropertyChanged(nameof(LaserMarkFromTip));
        _laserMarkFromEnd = string.Empty;
        OnPropertyChanged(nameof(LaserMarkFromEnd));
        foreach (var seg in ProjectSegments) seg.PropertyChanged -= OnSegmentPropertyChanged;
        _segmentMetadata.Clear();
        ProjectSegments.Clear();
        // The segments table (and the PDF built from it) binds to DisplaySegments, not
        // ProjectSegments directly (see RefreshDisplaySegments — it groups a loaded IsoSink snapshot's
        // fine slices into zone rows). Clearing only ProjectSegments left the table showing the
        // previous project's rows after Close, since nothing ever told DisplaySegments to empty too.
        DisplaySegments.Clear();
        DesignNodes.Clear();
        TotalVolumeText   = string.Empty;
        _lastImportedFile = "-";
        _useSharedDensity = true;
        _sharedDensity    = 0.0;
        _waterIsSalt      = false;
        _isCompensatedDerivative = false;
        _inCompMode       = false;
        // _zoneDerivedComp/_inCompMode were just reset, but the node table's read-only lock, the
        // hidden "+ Add Node" and the Comp. columns only follow them through UpdateCompModeUI —
        // every caller must run it once the new project is in place (Load does it after its
        // segments exist, New/Close right after this), or a zone-locked project leaves the next
        // one locked.

        // Clear analysis chart
        if (_plotInitialized)
        {
            AnalysisPlotControl.Plot.Clear();
            AnalysisPlotControl.Refresh();
        }
        _waterTempC       = 20.0;
        OnPropertyChanged(nameof(UseSharedDensity));
        OnPropertyChanged(nameof(SharedDensity));
        OnPropertyChanged(nameof(WaterIsSalt));
        OnPropertyChanged(nameof(WaterTempC));
        _vm.Points.CollectionChanged += Points_CollectionChanged;
    }

    /// <summary>
    /// Assembles a <see cref="FlyLineProject"/> from live MainWindow state. Comp-related fields
    /// are passed in explicitly (rather than read from live state) so the same builder can produce
    /// both the base NC file and a forked compensated-snapshot file — see <see cref="SaveProjectToFile"/>.
    /// </summary>
    private FlyLineProject BuildProjectObject(
        List<ImportedSeries> seriesToSave,
        double compTargetSpeedMs, bool showCompProfile, bool isCompensatedDerivative,
        string? nameOverride = null, bool zoneDensityAdaptDiameters = true)
    {
        return new FlyLineProject
        {
            Version            = 1,
            DensityIsCompound  = true,
            CoreDensityGCm3    = _coreDensityGCm3,
            MeasuredLine       = _measuredLine,
            TemplateLineUid    = _templateLineUid,
            Name               = nameOverride ?? _projectName,
            CreatedAt          = _projectCreatedAt,
            UseSharedDensity   = _useSharedDensity,
            SharedDensityGCm3  = _sharedDensity,
            IsSinking          = _lineType != LineDensityClass.Floating,
            LineType           = _lineType.ToLabel(),
            IsFullLine         = _isFullLine,
            WaterType          = _waterIsSalt ? "salt" : "fresh",
            WaterTempC         = _waterTempC,
            ScanPoints = _vm.Points
                           .OrderBy(p => p.X)
                           .Select(p => new MeasurementPoint { X = p.X, RawY = p.RawY, FilteredY = p.FilteredY })
                           .ToList(),
            ImportedSeries = seriesToSave
                               .Select(s => new ProjectImportedSeries
                               {
                                   Name     = s.Name,
                                   Xs       = s.Xs,
                                   Ys       = s.Ys,
                                   ColorHex = $"#{s.Color.R:X2}{s.Color.G:X2}{s.Color.B:X2}"
                               })
                               .ToList(),
            DesignNodes = _segmentNodes
                            .OrderBy(n => n.X)
                            .Select(n => new ProjectDesignNode { X = n.X, Y = n.Y })
                            .ToList(),
            NodeLabelOffsets = _nodeLabelOffsets
                            .Select(kv => new NodeLabelOffset { NodeX = kv.Key, LX = kv.Value.LX, LY = kv.Value.LY })
                            .ToList(),
            DesignLineColorHex = Nozzles.Count > 0 ? Nozzles[0].ColorHex : "DC3232",
            ColorNote     = _colorNote,
            CoreType      = _coreType,
            CoreDiameterMm = _coreDiameterMm,
            ShowCore      = _showCore,
            LaserMark     = _laserMark,
            LaserMarkFromTipMm = _laserMarkFromTip,
            LaserMarkFromEndMm = _laserMarkFromEnd,
            NozzleDefinitions = Nozzles.Select(n => new NozzleDefinition
                              { ColorHex = n.ColorHex, DensityGCm3 = n.DensityGCm3,
                                Label = n.Label == "N/A" ? string.Empty : n.Label })
                              .ToList(),
            NozzleZones = NozzleZones.Select(z => new NozzleZone
                          { StartCm = z.StartCm, EndCm = z.EndCm, NozzleIndex = z.NozzleIndex })
                          .ToList(),
            SegmentMetadata = ProjectSegments
                                .Select(s => new ProjectSegmentMeta
                                {
                                    StartCm    = s.StartCm,
                                    EndCm      = s.EndCm,
                                    Name       = s.Name,
                                    SpecWeight = s.SpecWeightGCm3,
                                    IsHead     = s.IsHead
                               })
                               .ToList(),
            CompTargetSpeedMs       = compTargetSpeedMs,
            ShowCompProfile         = showCompProfile,
            IsCompensatedDerivative = isCompensatedDerivative,
            ZoneDensityAdaptDiameters = zoneDensityAdaptDiameters,
            ExactDensities          = _exactDensities && !isCompensatedDerivative,   // an IsoSink file is for production
        };
    }

    /// <summary>
    /// Builds the forked compensated-snapshot project with its OWN independent geometry — one
    /// node roughly every 1cm (a slice boundary), each carrying that slice's own density in
    /// SegmentMetadata — instead of the NC source's nodes plus a recipe to regenerate C on load.
    /// This is the real, full-precision saved geometry — the diameter for every slice, kept exactly
    /// as the ideal continuous solve calculated it (see QuantizeCompensationToRealMaterials, which
    /// only ever snaps density, never diameter). Grouping
    /// that down to a handful of material-zone rows is a DISPLAY concern only (see
    /// BuildDisplaySegments, used by the table and the PDF) — it must never feed back into what
    /// gets saved here, or the taper actually produced silently straightens out inside each zone.
    /// "C e NC sono due file distinti, completamente": reopening this file needs no recomputation
    /// and no dependency on the source file at all.
    /// </summary>
    private FlyLineProject BuildCompensatedSnapshotProject(List<ImportedSeries> seriesToSave, string name)
    {
        var nodes = new List<ProjectDesignNode>();
        var meta  = new List<ProjectSegmentMeta>();

        foreach (var seg in ProjectSegments.OrderBy(s => s.StartCm).Where(s => s.HasCompensation))
        {
            int ns = seg.CompSliceDiamsMm.Length;
            if (ns == 0) continue;

            // A slice's diameter is measured at its own CENTER, not at the segment's true edge —
            // using the last/first slice's own value as-is for the boundary node leaves the taper's
            // last half-slice of change unaccounted for, which is exactly what showed up as a small
            // but real step at every segment boundary. Extrapolate from the two nearest slice
            // centers instead (see ProjectSegment.ExtrapolateBoundaryStart/End — same helper the
            // chart, table and PDF now all read the boundary through), so the boundary node reflects
            // where the taper actually is at that exact X.
            double ExtrapStart(ProjectSegment s) => ProjectSegment.ExtrapolateBoundaryStart(s.CompSliceDiamsMm);
            double ExtrapEnd(ProjectSegment s)   => ProjectSegment.ExtrapolateBoundaryEnd(s.CompSliceDiamsMm);

            // Contiguous with the previous segment (the normal case): continue the same polyline —
            // share its last node as this segment's start instead of adding a second point at the
            // same position, which would otherwise leave one orphan node with no density behind it
            // and shift every following segment's restored density by one index. The two segments
            // were compensated independently, so their own extrapolated values at this shared X
            // essentially never match exactly — reconcile by averaging them instead of silently
            // keeping whichever segment's node happened to be added first (the other half of the
            // same step bug).
            bool continuous = nodes.Count > 0 && Math.Abs(seg.StartCm - nodes[^1].X) < 1e-6;
            if (!continuous)
            {
                nodes.Add(new ProjectDesignNode { X = seg.StartCm, Y = ExtrapStart(seg) });
            }
            else
            {
                var prevSeg = ProjectSegments.OrderBy(s => s.StartCm)
                    .Where(s => s.HasCompensation).LastOrDefault(s => Math.Abs(s.EndCm - seg.StartCm) < 1e-6);
                double prevEnd = prevSeg != null ? ExtrapEnd(prevSeg) : ExtrapStart(seg);
                nodes[^1] = new ProjectDesignNode { X = nodes[^1].X, Y = (prevEnd + ExtrapStart(seg)) / 2.0 };
            }

            for (int i = 0; i < ns; i++)
            {
                bool lastSlice = i == ns - 1;
                double xEnd = lastSlice
                    ? seg.EndCm
                    : seg.StartCm + (seg.CompSliceXsCm[i] + seg.CompSliceXsCm[i + 1]) / 2.0;
                double dEnd = lastSlice
                    ? ExtrapEnd(seg)
                    : (seg.CompSliceDiamsMm[i] + seg.CompSliceDiamsMm[i + 1]) / 2.0;
                double xBeforeThisPiece = nodes[^1].X;
                if (xEnd <= xBeforeThisPiece) xEnd = xBeforeThisPiece + 1e-4; // keep X strictly increasing
                nodes.Add(new ProjectDesignNode { X = xEnd, Y = dEnd });

                meta.Add(new ProjectSegmentMeta
                {
                    StartCm = xBeforeThisPiece, EndCm = xEnd,
                    Name = seg.Name, SpecWeight = seg.CompSliceDensities[i], IsHead = seg.IsHead
                });
            }
        }

        var project = BuildProjectObject(seriesToSave, compTargetSpeedMs: 0.0,
            showCompProfile: true, isCompensatedDerivative: true, nameOverride: name,
            zoneDensityAdaptDiameters: _lastZoneAdaptChoice);
        project.DesignNodes       = nodes;
        project.SegmentMetadata   = meta;
        project.UseSharedDensity  = false;
        project.SharedDensityGCm3 = 0;
        project.NozzleZones       = ZonesFromBakedMaterials(meta, project.NozzleDefinitions, _compColorAt);
        return project;
    }

    /// <summary>
    /// The IsoSink file's zones, rebuilt from where each real material actually is. Copying the NC
    /// design's own zones instead (BuildProjectObject's default) put them on a profile whose
    /// materials the physics solve chose from scratch: the chart and the M{n} tags colour by zone,
    /// so a stale NC zone painted M2 where the slice is really M4, and every other material showed
    /// as M1 — two colours on screen against four nozzles in the table. A run of the M1 material
    /// needs no zone (M1 is the implicit base everywhere no zone covers).
    /// With colour carried over (<paramref name="colorAt"/>), a slice goes to the nearest-density
    /// nozzle OF ITS OWN COLOUR — two nozzles may share a density and differ only in pigment.
    /// </summary>
    private static List<NozzleZone> ZonesFromBakedMaterials(
        List<ProjectSegmentMeta> meta, List<NozzleDefinition> nozzles, Func<double, string>? colorAt = null)
    {
        int NozzleFor(double rho, string? hex)
        {
            int best = -1; double bestDiff = double.MaxValue;
            for (int pass = 0; pass < 2 && best < 0; pass++)
                for (int i = 0; i < nozzles.Count; i++)
                {
                    if (nozzles[i].DensityGCm3 <= 0) continue;
                    if (pass == 0 && hex != null
                        && !string.Equals(nozzles[i].ColorHex, hex, StringComparison.OrdinalIgnoreCase)) continue;
                    double diff = Math.Abs(nozzles[i].DensityGCm3 - rho);
                    if (diff < bestDiff) { bestDiff = diff; best = i; }
                }
            return Math.Max(best, 0);
        }

        var zones = new List<NozzleZone>();
        foreach (var m in meta)
        {
            int idx = NozzleFor(m.SpecWeight, colorAt?.Invoke((m.StartCm + m.EndCm) / 2));
            if (zones.Count > 0 && zones[^1].NozzleIndex == idx && Math.Abs(zones[^1].EndCm - m.StartCm) < 1e-6)
                zones[^1].EndCm = m.EndCm;
            else
                zones.Add(new NozzleZone { StartCm = m.StartCm, EndCm = m.EndCm, NozzleIndex = idx });
        }
        zones.RemoveAll(z => z.NozzleIndex == 0);
        return zones;
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }

    private void SaveProjectToFile(string path)
    {
        // Overlays are comparison aids, not project data — only persist them on request
        var seriesToSave = _importedSeries;
        if (_importedSeries.Count > 0)
        {
            string names = string.Join("\n", _importedSeries.Select(s => "  • " + s.Name));
            var answer = MessageBox.Show(
                $"Include the comparison overlays in the saved project?\n\n{names}\n\n" +
                "Yes — overlays reappear when you reopen this project\n" +
                "No — save the project without them (overlays stay on screen)",
                "Save Overlays?", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
                seriesToSave = new List<ImportedSeries>();
        }

        // No IsoSink fork here any more. An IsoSink profile is only ever produced by the Compensate button,
        // which writes its own file immediately ("C e NC sono due file distinti, completamente"),
        // and zone materials are part of the design, so they belong in this very file.
        //
        // Re-saving an already-baked snapshot just persists its current (already independent)
        // state as-is — its own DesignNodes/SegmentMetadata are the compensated geometry, not a
        // recipe, so there is nothing left to recompute on the next load.
        var project = BuildProjectObject(seriesToSave,
            compTargetSpeedMs: 0.0,
            showCompProfile:   _isCompensatedDerivative && _inCompMode,
            isCompensatedDerivative: _isCompensatedDerivative,
            zoneDensityAdaptDiameters: _lastZoneAdaptChoice);

        ProjectService.Save(project, path);
        _currentProjectPath = path;
        _isDirty            = false;
        RecentFilesService.Add(path);
        UpdateProjectTitle();
        UiStatus = $"Project saved: {Path.GetFileName(path)}";
    }

    private void LoadProjectFromFile(string path) => LoadProject(ProjectService.Load(path), path);

    /// <summary>Loads a project object into the tab. <paramref name="path"/> null = not from a file (an archived line, a template).</summary>
    private void LoadProject(FlyLineProject project, string? path)
    {
        bool densitiesConverted = path != null && ProjectService.LastLoadConvertedDensities;

        ClearProjectState();
        // Core + coating: the physics of everything rebuilt below reads this core.
        _coreDensityGCm3 = project.CoreDensityGCm3;
        LineCore.Current = LineCore.FromProject(project);

        _vm.Points.CollectionChanged -= Points_CollectionChanged;
        foreach (var pt in project.ScanPoints)
            _vm.Points.Add(new MeasurementPoint { X = pt.X, RawY = pt.RawY, FilteredY = pt.FilteredY });

        foreach (var s in project.ImportedSeries)
        {
            _importedSeries.Add(new ImportedSeries
            {
                Name  = s.Name,
                Xs    = s.Xs,
                Ys    = s.Ys,
                Color = ParseColorHex(s.ColorHex, _importedSeries.Count)
            });
        }

        foreach (var n in project.DesignNodes)
            _segmentNodes.Add((n.X, n.Y));

        // Restore label offsets — skip stale entries (LX==0 && LY==0 means old-format data)
        _nodeLabelOffsets.Clear();
        foreach (var lo in project.NodeLabelOffsets)
            if (lo.LX != 0 || lo.LY != 0)
                _nodeLabelOffsets[lo.NodeX] = (lo.LX, lo.LY);

        // Restore nozzle definitions (4 fixed slots)
        string[] defaultNozzleCols = { "DC3232", "F5F5F5", "28A428", "3296FF" };
        for (int ni = 0; ni < 4; ni++)
        {
            if (ni < project.NozzleDefinitions.Count)
            {
                var nd = project.NozzleDefinitions[ni];
                Nozzles[ni].ColorHex    = nd.ColorHex;
                Nozzles[ni].DensityGCm3 = nd.DensityGCm3;
                Nozzles[ni].Label       = nd.Label;
            }
            else
            {
                // Backward compat: old .flp files had DesignLineColorHex but no NozzleDefinitions
                string col = (ni == 0 && !string.IsNullOrWhiteSpace(project.DesignLineColorHex))
                    ? project.DesignLineColorHex
                    : defaultNozzleCols[ni];
                Nozzles[ni].ColorHex    = col;
                Nozzles[ni].DensityGCm3 = 0;
                Nozzles[ni].Label       = string.Empty;
            }
        }
        NozzleZones.Clear();
        foreach (var z in project.NozzleZones)
            NozzleZones.Add(new NozzleZoneVm(Nozzles)
                { StartCm = z.StartCm, EndCm = z.EndCm, NozzleIndex = z.NozzleIndex });
        // Migrate legacy ColorSections — map each unique colour to its own nozzle slot (up to 4)
        if (NozzleZones.Count == 0 && project.ColorSections.Count > 0)
        {
            var colorToNozzle = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int nextSlot = 0;
            foreach (var cs in project.ColorSections)
            {
                string hex = (cs.ColorHex ?? "DC3232").TrimStart('#').ToUpperInvariant();
                if (!colorToNozzle.ContainsKey(hex) && nextSlot < 4)
                {
                    Nozzles[nextSlot].ColorHex = hex;
                    if (!string.IsNullOrWhiteSpace(cs.Label))
                        Nozzles[nextSlot].Label = cs.Label;
                    colorToNozzle[hex] = nextSlot++;
                }
                int nozzleIdx = colorToNozzle.TryGetValue(hex, out int idx) ? idx : 0;
                NozzleZones.Add(new NozzleZoneVm(Nozzles)
                    { StartCm = cs.StartCm, EndCm = cs.EndCm, NozzleIndex = nozzleIdx });
            }
        }

        // Migration: files saved before nozzle density was correctly scoped to M1-plus-real-zones
        // may have M2-M4 stuck at a stale copied-over density with no zone actually using them.
        // A compensated-derivative snapshot's densities are its own real data — leave those alone.
        if (!project.IsCompensatedDerivative)
        {
            var usedByZone = new HashSet<int>(NozzleZones.Select(z => z.NozzleIndex));
            for (int i = 1; i < Nozzles.Count; i++)
                if (!usedByZone.Contains(i)) Nozzles[i].DensityGCm3 = 0;
        }

        SetActiveNozzle(0);
        UpdateNozzleBadge();
        _colorNote = project.ColorNote ?? string.Empty;
        OnPropertyChanged(nameof(ColorNote));
        _coreType = project.CoreType ?? string.Empty;
        // A label from an older catalogue is shown under the current one, so the picker selects it.
        if (CoreCatalog.Find(_coreType) is CoreSpec current) _coreType = current.Label;
        // A file older than the catalogue has no diameter of its own; recover it from the entry its
        // CoreType names, if it names one.
        _coreDiameterMm = project.CoreDiameterMm ?? CoreCatalog.Find(_coreType)?.NominalMm;
        _showCore = project.ShowCore;
        OnPropertyChanged(nameof(CoreType));
        OnPropertyChanged(nameof(CoreDiameterMm));
        OnPropertyChanged(nameof(CoreSpecText));
        OnPropertyChanged(nameof(ShowCore));
        _laserMark = project.LaserMark ?? string.Empty;
        OnPropertyChanged(nameof(LaserMark));
        _laserMarkFromTip = project.LaserMarkFromTipMm ?? string.Empty;
        OnPropertyChanged(nameof(LaserMarkFromTip));
        _laserMarkFromEnd = project.LaserMarkFromEndMm ?? string.Empty;
        OnPropertyChanged(nameof(LaserMarkFromEnd));

        // Restore segment metadata (names, spec weights, head flag) — keyed by StartCm, exactly as
        // it was written by BuildProjectObject, so it lines up with the segments RefreshSegmentTable
        // is about to rebuild from project.DesignNodes below.
        _segmentMetadata.Clear();
        foreach (var m in project.SegmentMetadata)
            _segmentMetadata[m.StartCm] = (m.Name, m.SpecWeight, m.IsHead);

        // Normal designs always use one shared material; a compensated snapshot instead carries
        // each segment's own baked density (restored above into _segmentMetadata) — see
        // BuildCompensatedSnapshotProject / the compensated-profile restore block below.
        _useSharedDensity = !project.IsCompensatedDerivative;
        _sharedDensity    = project.SharedDensityGCm3;
        // Old projects may have had per-segment densities with SharedDensityGCm3 = 0 — infer from meta
        if (_sharedDensity <= 0 && project.SegmentMetadata.Any(m => m.SpecWeight > 0))
            _sharedDensity = project.SegmentMetadata.Where(m => m.SpecWeight > 0).Average(m => m.SpecWeight);
        // M1's density normally only gets mirrored from the shared-density field by
        // ApplySharedDensity(), which fires off the SharedDensity property setter — a UI-driven
        // path a plain file load never goes through (this sets the private field directly). Without
        // this, MaybeApplyZoneDensityChange below reads Nozzles[0].DensityGCm3 as whatever was last
        // saved in NozzleDefinitions[0] (0 for a design that never used zones before), its
        // baseDensity <= 0 guard fires, and any zone on this file silently does nothing on load.
        if (_useSharedDensity && Nozzles.Count > 0)
            Nozzles[0].DensityGCm3 = _sharedDensity;
        _lineType         = LineDensityClassExtensions.ParseOr(
            project.LineType,
            project.IsSinking ? LineDensityClass.Sinking : LineDensityClass.Floating);
        _isFullLine       = project.IsFullLine;
        _waterIsSalt      = project.WaterType == "salt";
        _waterTempC       = project.WaterTempC;
        OnPropertyChanged(nameof(UseSharedDensity));
        OnPropertyChanged(nameof(SharedDensity));
        OnPropertyChanged(nameof(IsSinking));
        OnPropertyChanged(nameof(IsFullLine));
        OnPropertyChanged(nameof(WaterIsSalt));
        OnPropertyChanged(nameof(WaterTempC));

        // The file's real name on disk is the ground truth, not whatever "Name" was written inside
        // it at the last save — "Save As" already keeps the two in sync going forward, but a file
        // renamed from outside the app (Explorer, etc.) would otherwise keep showing the stale
        // name, and every family/compensated file generated afterward is named after this field.
        _projectName        = path != null ? Path.GetFileNameWithoutExtension(path) : project.Name;
        _projectCreatedAt   = project.CreatedAt;
        _currentProjectPath = path;
        _isDirty            = false;
        _isCompensatedDerivative = project.IsCompensatedDerivative;
        _lastImportedFile   = _importedSeries.Count > 0 ? _importedSeries[^1].Name : "-";
        if (path != null) RecentFilesService.Add(path);
        _templateLineUid = project.TemplateLineUid;

        _vm.Points.CollectionChanged += Points_CollectionChanged;

        RefreshPlot();
        FitAfterRefresh();
        RefreshSegmentTable();
        // A baked compensated snapshot is locked (IsCompensatedDerivative) even though it now has
        // real per-segment density — you edit material by going back to the source, not by
        // hand-editing slice densities here.
        SpWeightColumn.IsReadOnly = _useSharedDensity || _isCompensatedDerivative;

        // Restore compensated profile if one was saved.
        _lastZoneAdaptChoice = project.ZoneDensityAdaptDiameters;
        _exactDensities      = project.ExactDensities;
        if (project.CompTargetSpeedMs > 0 && _lineType != LineDensityClass.Floating && ProjectSegments.Any(s => s.SpecWeightGCm3 > 0))
        {
            // Legacy recipe-based fork (files saved before compensated snapshots became
            // self-contained): recompute C from the NC source geometry + the saved target speed.
            _compTargetSpeedMs = project.CompTargetSpeedMs;
            ComputeCompensationForLegacyFile();
            _inCompMode = project.ShowCompProfile;
            UpdateCompModeUI();
        }
        else if (project.IsCompensatedDerivative && !_useSharedDensity)
        {
            // Baked compensated snapshot — "C e NC sono due file distinti, completamente": each
            // segment already carries its own real density (SegmentMetadata), so there is nothing
            // to recompute. Wrap each segment as a trivial one-slice compensation purely so the
            // existing C-mode rendering/UI (colours, Comp. Sink column, badge, fork-on-save) treats
            // this file's own data as authoritative.
            BakeLoadedSegmentsAsCompensation();
            _zoneDerivedComp = true;
            _inCompMode      = project.ShowCompProfile;
            UpdateCompModeUI();
        }
        else
        {
            // Plain NC design: zones with their own material are part of it, so rebuild that
            // profile now — silently, reusing the mass choice saved with the file. Loading is not
            // an edit, so the dirty flag must survive it.
            bool wasDirty = _isDirty;
            MaybeApplyZoneDensityChange(forcePrompt: false);
            // Without a real zone that returns early without touching the UI — align it here
            // (ClearProjectState only reset the flags).
            UpdateCompModeUI();
            _isDirty = wasDirty;
        }
        WarnIfZonesOverlap(); // a hand-edited or older file could carry an invalid overlap
        WarnIfNozzleDensitiesCollide(); // an IsoSink file from before the 2-decimal rounding

        RefreshStatusBar();
        UpdateProjectTitle();
        UiStatus = $"Project loaded: {_projectName}  ({project.ScanPoints.Count} scan pts, {project.ImportedSeries.Count} series, {project.DesignNodes.Count} nodes)";
        if (densitiesConverted)
        {
            // The numbers on screen are no longer the ones in the file: save to keep them.
            MarkDirty();
            UiStatus += " — densities converted to compound (core + coating), same total mass. Save to keep.";
        }
        // Existing line (scan view): its own measured densities, independent of the design.
        _measuredLine = project.MeasuredLine;
        RefreshMeasuredLine();
        if (path != null && ProjectService.LastLoadConvertedExistingLine)
        {
            MarkDirty();
            UiStatus += " — the measured densities saved with the old \"Existing line\" switch are now in the scan view " +
                        "(Existing Line panel); the head zone was removed from the design. Save to keep.";
        }
        if (path != null) RunPendingRegenerate(path);
        AfterFileLoaded(project, path);   // analysis or project, reference in the archive?
    }

    private static ScottColor ParseColorHex(string hex, int fallbackIndex)
    {
        try
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 6)
            {
                byte r = Convert.ToByte(hex[..2], 16);
                byte g = Convert.ToByte(hex[2..4], 16);
                byte b = Convert.ToByte(hex[4..6], 16);
                return new ScottColor(r, g, b);
            }
        }
        catch { /* fall through to default */ }
        return PickImportColor(fallbackIndex);
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Same rule ConfirmDiscardIfDirty already applies everywhere else: an untitled project that
        // was never saved has nothing worth prompting about. Checking _isDirty alone made closing
        // an empty session pop a save prompt that can't be answered on a remote machine.
        bool worthPrompting = _kind == TabKind.Analysis
            ? _isDirty && _vm.Points.Count >= 2   // an unarchived scan is always worth asking about
            : _isDirty && !(_currentProjectPath == null && _projectName == "Untitled");
        if (worthPrompting && _kind == TabKind.Analysis)
        {
            var ra = MessageBox.Show(
                $"The line \"{_projectName}\" has changes that are not in the Line Archive.\nSave to the archive before closing?",
                "Unsaved analysis", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
            if (ra == MessageBoxResult.Cancel
                || (ra == MessageBoxResult.Yes && !SaveToArchive(askDetails: _archiveLine is not { Id: > 0 })))
                e.Cancel = true;
            return;
        }
        if (worthPrompting)
        {
            var r = MessageBox.Show(
                $"Project \"{_projectName}\" has unsaved changes.\nSave before closing?",
                "Unsaved Changes",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Warning);

            if (r == MessageBoxResult.Cancel)
            {
                e.Cancel = true;
                return;
            }
            if (r == MessageBoxResult.Yes)
                SaveProject_Click(this, new RoutedEventArgs());
        }
    }

    // ── Project button handlers ───────────────────────────────────────────────

    /// <summary>New RazorBlade project in this tab (asks the name). False if cancelled.</summary>
    private bool NewProjectHere()
    {
        if (!ConfirmDiscardIfDirty()) return false;

        // Ask for project name
        var name = Microsoft.VisualBasic.Interaction.InputBox(
            "Enter a name for the new project:",
            "New Project",
            "Untitled");
        if (string.IsNullOrWhiteSpace(name)) return false;

        ClearProjectState();
        UpdateCompModeUI();
        _projectName        = name.Trim();
        _projectCreatedAt   = DateTime.UtcNow;
        _currentProjectPath = null;
        _isDirty            = false;
        SetKind(TabKind.Project);

        RefreshPlot();
        RefreshStatusBar();
        UpdateProjectTitle();
        UiStatus = $"New project: {_projectName} — 📎 Reference line… to start from an archived line, or Draw Segments";
        return true;
    }

    private void OpenProject_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter      = "Projects and prototypes (*.flp, *.flproto)|*.flp;*.flproto|" + ProjectService.FileFilter + "|" + PrototypeAssembler.FileFilter,
            Title       = "Open FlyLine Project",
            InitialDirectory = ProjectService.DefaultProjectFolder
        };
        if (dlg.ShowDialog() != true) return;
        OpenFileInTab(dlg.FileName);   // asks before discarding; other kind -> its own tab
    }

    private void RecentBtn_Click(object sender, RoutedEventArgs e)
    {
        RecentPopup.IsOpen = true;
    }

    private void RecentPopup_Opened(object sender, EventArgs e)
    {
        RecentItemsPanel.Children.Clear();
        var recent = RecentFilesService.GetAll();

        if (recent.Count == 0)
        {
            RecentItemsPanel.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text       = "No recent files",
                Foreground = new System.Windows.Media.SolidColorBrush(
                                 System.Windows.Media.Color.FromRgb(0x7A, 0x84, 0x99)),
                FontSize   = 12,
                Margin     = new Thickness(12, 10, 12, 10)
            });
            return;
        }

        foreach (var path in recent)
        {
            var nameBlock = new System.Windows.Controls.TextBlock
            {
                Text       = System.IO.Path.GetFileNameWithoutExtension(path),
                FontSize   = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new System.Windows.Media.SolidColorBrush(
                                 System.Windows.Media.Color.FromRgb(0xE2, 0xE8, 0xF4))
            };
            var pathBlock = new System.Windows.Controls.TextBlock
            {
                Text          = path,
                FontSize      = 10,
                TextTrimming  = TextTrimming.CharacterEllipsis,
                Foreground    = new System.Windows.Media.SolidColorBrush(
                                    System.Windows.Media.Color.FromRgb(0x7A, 0x84, 0x99))
            };
            var inner = new StackPanel();
            inner.Children.Add(nameBlock);
            inner.Children.Add(pathBlock);

            var btn = new Button
            {
                Tag                      = path,
                Content                  = inner,
                HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left,
                Background               = System.Windows.Media.Brushes.Transparent,
                BorderThickness          = new Thickness(0),
                Cursor                   = System.Windows.Input.Cursors.Hand,
                Padding                  = new Thickness(12, 6, 12, 6)
            };
            btn.Click += RecentFile_Click;
            RecentItemsPanel.Children.Add(btn);
        }
    }

    private void RecentFile_Click(object sender, RoutedEventArgs e)
    {
        RecentPopup.IsOpen = false;

        string path = (string)((Button)sender).Tag!;
        if (!System.IO.File.Exists(path))
        {
            MessageBox.Show($"File not found:\n{path}", "Recent Files",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
            RecentFilesService.Remove(path);
            return;
        }
        OpenFileInTab(path);
    }

    private void ClearRecentFiles_Click(object sender, RoutedEventArgs e)
    {
        RecentPopup.IsOpen = false;
        RecentFilesService.Clear();
        UiStatus = "Recent file history cleared";
    }

    private void SaveProject_Click(object sender, RoutedEventArgs e)
    {
        if (_kind == TabKind.Analysis)
        {
            // An analysis is saved in the Line Archive, never as a project file (23/12/2026).
            SaveToArchive(askDetails: _archiveLine is not { Id: > 0 });
            return;
        }
        if (_kind == TabKind.None) return;
        if (_currentProjectPath != null)
        {
            try { SaveProjectToFile(_currentProjectPath); }
            catch (Exception ex)
            {
                MessageBox.Show($"Save failed:\n{ex.Message}", "Error",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else if (_archiveLine != null)
        {
            // A line opened from (or saved to) the Line Archive: Save writes back to the archive.
            SaveToArchive(askDetails: false);
        }
        else
        {
            SaveProjectAs_Click(sender, e);
        }
    }

    private void CloseProject_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscardIfDirty()) return;

        ClearProjectState();
        UpdateCompModeUI();
        _projectName        = "Untitled";
        _projectCreatedAt   = DateTime.UtcNow;
        _currentProjectPath = null;
        _isDirty            = false;

        RefreshPlot();
        RefreshStatusBar();
        UpdateProjectTitle();
        UiStatus = "Project closed";
    }

    private void ApplyDesignMode()
    {
        var scanVis   = _designMode ? Visibility.Collapsed : Visibility.Visible;
        var designVis = _designMode ? Visibility.Visible   : Visibility.Collapsed;

        // Scan-only elements
        ScanButtonsPanel.Visibility    = scanVis;
        ConnectionPanel.Visibility     = scanVis;
        MetricsStrip.Visibility        = scanVis;
        LogExpander.Visibility         = scanVis;

        // Keep the metrics row height at 0 when hidden so it doesn't reserve space
        MainGrid.RowDefinitions[2].Height = _designMode
            ? new GridLength(0)
            : new GridLength(72);

        // Design-only elements
        DesignToolsPanel.Visibility          = designVis;
        DesignProjectExpander.Visibility     = designVis;
        ExistingLineExpander.Visibility      = scanVis;   // scan = existing line, design = project
        AnalysisChartPanel.Visibility        = designVis;
        MainGrid.RowDefinitions[4].Height    = _designMode ? new GridLength(180) : new GridLength(0);

        // A project shows its reference line (magenta outline): it is why it is there. 23/12/2026,
        // was hidden on entering design mode, when the scan could be anything.
        SetShowScanLayer(true, updateToggle: true);

        ApplyKindUi();
        RefreshPlot();
        RefreshAnalysisPlot();
    }

    private void SetShowScanLayer(bool show, bool updateToggle)
    {
        _showScanLayer = show;
        string what = _kind == TabKind.Project ? "Reference" : "Scan";
        if (updateToggle && ShowScanBtn != null)
            ShowScanBtn.Content = show ? $"Hide {what}" : $"Show {what}";
    }

    private string GetChartTitle()
    {
        string mode;
        if (_designMode)
            mode = _inCompMode
                 ? $"IsoSink  {_compTargetSpeedIns:0.00} in/s — density gradient"
                 : _zoneDerivedComp ? "Design — zone materials"
                 : "Design";
        else
            mode = "Existing line";
        return $"{_projectName}  —  {mode}";
    }

    private void SaveProjectAs_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(ProjectService.DefaultProjectFolder);

        var dlg = new SaveFileDialog
        {
            Filter           = ProjectService.FileFilter,
            DefaultExt       = ProjectService.FileExtension,
            FileName         = _projectName,
            InitialDirectory = ProjectService.DefaultProjectFolder,
            Title            = "Save FlyLine Project As"
        };
        if (dlg.ShowDialog() != true) return;

        // Save As creates a new project identity: adopt the chosen file name
        _projectName = Path.GetFileNameWithoutExtension(dlg.FileName);

        try { SaveProjectToFile(dlg.FileName); }
        catch (Exception ex)
        {
            MessageBox.Show($"Save failed:\n{ex.Message}", "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // DrawLineFill moved to Services/ChartGeometry (see the note further down where the other
    // pure chart helpers used to live) — the `using static` import keeps every call site here
    // resolving to it unqualified.

    private double[] GetDisplayedSeries(IReadOnlyList<MeasurementPoint> points)
    {
        if (points.Count == 0)
            return Array.Empty<double>();

        if (!_vm.SmoothingEnabled)
            return points.Select(p => p.FilteredY).ToArray();

        double alpha = Math.Clamp(_vm.Settings.Chart.SmoothingAlpha, 0.0, 1.0);
        double? ema = null;
        var values = new double[points.Count];

        for (int i = 0; i < points.Count; i++)
        {
            double sample = points[i].FilteredY;
            ema = ema is null ? sample : alpha * sample + (1 - alpha) * ema.Value;
            values[i] = Math.Round(ema.Value, 3);
        }

        return values;
    }

    // ── Scan layer renderer ─────────────────────────────────────────────────
    // In scan mode: filled gradient band (same as before).
    // In design mode: outline only on top of the design fill so the scan stays visible.
    private void RenderScanLayer(Plot plot, List<MeasurementPoint> pts, double[] displayedYs)
    {
        if (!_showScanLayer || pts.Count == 0) return;

        double[] xs    = pts.Select(p => p.X).ToArray();
        bool     inDesign = _designMode;

        if (_vm.Settings.Chart.ShowFilteredSeries)
        {
            var alpha = (float)Math.Clamp(_vm.Settings.Chart.FilteredOpacity, 0.0, 1.0);
            // In design mode magenta (9/12/2026, was yellow-green) so the scan outline
            // reads against both the white background and the design fill.
            var col = inDesign
                ? new ScottColor(220, 0, 150).WithAlpha(0.95f)
                : Colors.Blue.WithAlpha(alpha);
            int lw = inDesign ? 2 : _vm.Settings.Chart.LineWidth;

            double[] topYs = displayedYs.Select(y =>  y / 2.0).ToArray();
            double[] botYs = displayedYs.Select(y => -y / 2.0).ToArray();

            if (!inDesign)
                DrawLineFill(plot, xs, topYs, botYs, col);

            var top = plot.Add.Scatter(xs, topYs);
            top.LegendText = inDesign ? "Reference line" : "Scan";
            top.LineWidth  = lw;
            top.MarkerSize = 0;
            top.Color      = col;

            var bot = plot.Add.Scatter(xs, botYs);
            bot.LineWidth  = lw;
            bot.MarkerSize = 0;
            bot.Color      = col;
        }

        if (_vm.Settings.Chart.ShowRawSeries)
        {
            var rawAlpha = (float)Math.Clamp(_vm.Settings.Chart.RawOpacity, 0.0, 1.0);
            var rawCol   = Colors.Orange.WithAlpha(rawAlpha);

            var rawTop = plot.Add.Scatter(xs, pts.Select(p =>  p.RawY / 2.0).ToArray());
            rawTop.LegendText = "Raw";
            rawTop.LineWidth  = 1;
            rawTop.MarkerSize = 0;
            rawTop.Color      = rawCol;

            var rawBot = plot.Add.Scatter(xs, pts.Select(p => -p.RawY / 2.0).ToArray());
            rawBot.LineWidth  = 1;
            rawBot.MarkerSize = 0;
            rawBot.Color      = rawCol;
        }

        // Centre axis
        var hline = plot.Add.HorizontalLine(0);
        hline.Color     = Colors.Gray.WithAlpha(0.4f);
        hline.LineWidth = 0.8f;

        // Live scan annotation
        if (_vm.ScanReceiving && displayedYs.Length > 0)
        {
            double lastX    = pts[^1].X;
            double lastDiam = displayedYs[^1];
            var ann = plot.Add.Text($"Ø {lastDiam:0.##} mm\n{lastX:0.#} cm",
                                    lastX, lastDiam / 2.0);
            ann.LabelFontSize        = 11;
            ann.LabelBold            = true;
            ann.LabelFontColor       = Colors.DarkRed;
            ann.LabelBackgroundColor = Colors.White.WithAlpha(0.90f);
            ann.LabelBorderColor     = Colors.DarkRed;
            ann.LabelBorderWidth     = 1f;
            ann.LabelPadding         = 4;
            ann.OffsetX              = 10;
            ann.OffsetY              = -10;
        }

        // Imported comparison series
        foreach (var series in _importedSeries)
        {
            double[] halfYs = series.Ys.Select(y =>  y / 2.0).ToArray();
            double[] negYs  = series.Ys.Select(y => -y / 2.0).ToArray();

            if (!inDesign)
                DrawLineFill(plot, series.Xs, halfYs, negYs, series.Color);

            var top = plot.Add.Scatter(series.Xs, halfYs);
            top.LegendText = series.Name;
            top.LineWidth  = 2;
            top.MarkerSize = 0;
            top.Color      = series.Color;

            var bot = plot.Add.Scatter(series.Xs, negYs);
            bot.LineWidth  = 2;
            bot.MarkerSize = 0;
            bot.Color      = series.Color;
        }
    }

    // ── Sink-speed heat-map overlay ──────────────────────────────────────────
    // Each ~12 cm slice is drawn as a colour-coded trapezoid, inserted between
    // the gradient fill and the profile outline so it's always visible.
    // Colour = individual cylinder terminal speed for that slice's diameter:
    //   blue (slow/floating) → cyan → green → yellow → red (fast sinking)
    private void RenderSinkSpeedOverlay(Plot plot, List<(double X, double Y)> sorted)
        => RenderOriginalSpeedMap(plot, sorted);

    /// <summary>
    /// Returns the min/max per-cylinder sink speed across the original uncompensated profile,
    /// using the same per-slice CylinderSinkSpeed method as RenderOriginalSpeedMap so the
    /// colour scale is always consistent.
    /// </summary>
    private (double minV, double maxV) ComputeOriginalSpeedRange(List<(double X, double Y)> sorted)
    {
        double minV = double.MaxValue, maxV = double.MinValue;
        for (int si = 0; si < sorted.Count - 1; si++)
        {
            double x0 = sorted[si].X, x1 = sorted[si + 1].X;
            double d0 = sorted[si].Y, d1 = sorted[si + 1].Y;
            double lenCm = x1 - x0;
            if (lenCm <= 0) continue;
            var seg = ProjectSegments.FirstOrDefault(
                s => Math.Abs(s.StartCm - x0) < 0.05 && Math.Abs(s.EndCm - x1) < 0.05);
            if (seg == null || seg.SpecWeightGCm3 <= 0) continue;
            int n = Math.Max(1, (int)Math.Ceiling(lenCm / 12.0));
            for (int i = 0; i < n; i++)
            {
                double tm = (i + 0.5) / n;
                double dm = d0 + tm * (d1 - d0);
                double v  = Math.Max(0, SinkingSpeedCalc.CylinderSinkSpeed(_waterIsSalt, _waterTempC, dm, seg.SpecWeightGCm3));
                if (!double.IsNaN(v)) { minV = Math.Min(minV, v); maxV = Math.Max(maxV, v); }
            }
        }
        if (minV == double.MaxValue) { minV = 0; maxV = 1; }
        if (Math.Abs(maxV - minV) < 1e-10) maxV = minV + 1e-10;
        return (minV, maxV);
    }

    /// <summary>
    /// Colours the original (uncompensated) profile by local sink speed using a
    /// relative scale (blue = slowest section, red = fastest section in this profile).
    /// </summary>
    private void RenderOriginalSpeedMap(Plot plot, List<(double X, double Y)> sorted)
    {
        // ── Pass 1: collect all slice speeds for colour normalisation ──────
        var slices = new List<(double xStart, double xEnd, double dStart, double dEnd, double speed)>();

        for (int si = 0; si < sorted.Count - 1; si++)
        {
            double x0 = sorted[si].X, x1 = sorted[si + 1].X;
            double d0 = sorted[si].Y, d1 = sorted[si + 1].Y;
            double lenCm = x1 - x0;
            if (lenCm <= 0) continue;

            var seg = ProjectSegments.FirstOrDefault(
                s => Math.Abs(s.StartCm - x0) < 0.05 && Math.Abs(s.EndCm - x1) < 0.05);
            if (seg == null || seg.SpecWeightGCm3 <= 0) continue;

            int n = Math.Max(1, (int)Math.Ceiling(lenCm / 12.0));
            for (int i = 0; i < n; i++)
            {
                double t0 = (double)i / n, t1 = (i + 1.0) / n, tm = (t0 + t1) / 2.0;
                double xs = x0 + t0 * lenCm,     xe = x0 + t1 * lenCm;
                double ds = d0 + t0 * (d1 - d0), de = d0 + t1 * (d1 - d0);
                double dm = d0 + tm * (d1 - d0);

                double v = Math.Max(0, SinkingSpeedCalc.CylinderSinkSpeed(
                    _waterIsSalt, _waterTempC, dm, seg.SpecWeightGCm3));
                if (!double.IsNaN(v))
                    slices.Add((xs, xe, ds, de, v));
            }
        }

        if (slices.Count == 0) return;

        double minV  = slices.Min(s => s.speed);
        double maxV  = slices.Max(s => s.speed);
        double range = Math.Max(maxV - minV, 1e-10);

        // ── Pass 2: draw trapezoids ────────────────────────────────────────
        foreach (var (xs, xe, ds, de, v) in slices)
        {
            double t    = (v - minV) / range;
            var    fill = SpeedColor(t).WithAlpha(0.70f);
            var    poly = plot.Add.Polygon(new ScottPlot.Coordinates[]
            {
                new(xs,  ds / 2.0),
                new(xe,  de / 2.0),
                new(xe, -de / 2.0),
                new(xs, -ds / 2.0),
            });
            poly.FillColor = fill;
            poly.LineWidth = 0;
            poly.LineColor = Colors.Transparent;
        }

        // ── Gradient legend ────────────────────────────────────────────────
        double minIns = minV * 39.3701, maxIns = maxV * 39.3701;
        if (maxIns - minIns < 1e-6)
        {
            // Uniform or all-floating — single legend entry
            var entry = plot.Add.Scatter(new double[] {}, new double[] {});
            entry.Color      = SpeedColor(0);
            entry.LineWidth  = 8;
            entry.LegendText = maxIns < 1e-6 ? "Floating" : $"{maxIns:0.000} in/s";
        }
        else
        {
            for (int stop = 0; stop < 4; stop++)
            {
                double t     = stop / 3.0;
                double speed = minIns + t * (maxIns - minIns);
                var entry    = plot.Add.Scatter(new double[] {}, new double[] {});
                entry.Color      = SpeedColor(t);
                entry.LineWidth  = 8;
                entry.LegendText = $"{speed:0.000} in/s";
            }
        }
    }

    /// <summary>
    /// Sink-speed heat-map for a compensated profile — same per-point local-cylinder model as
    /// RenderOriginalSpeedMap (and the Sink column, see task 05/10), but reading each compensated
    /// slice's own (diameter, density) directly instead of re-slicing every 12cm, since compensated
    /// data is already at ~1cm resolution.
    /// </summary>
    private void RenderCompSinkSpeedMap(Plot plot, List<ProjectSegment> compSegs)
    {
        var slices = new List<(double xStart, double xEnd, double dStart, double dEnd, double speed)>();

        foreach (var seg in compSegs)
        {
            int ns = seg.CompSliceXsCm.Length;
            if (ns == 0) continue;
            double half = ns > 1 ? (seg.CompSliceXsCm[1] - seg.CompSliceXsCm[0]) / 2.0 : seg.LengthCm / 2.0;
            double eps = half * 0.18; // overlap neighbours to hide anti-alias seams
            for (int i = 0; i < ns; i++)
            {
                double xAbs = seg.StartCm + seg.CompSliceXsCm[i];
                double x0   = xAbs - half - eps, x1 = xAbs + half + eps;
                double d0   = i > 0    ? (seg.CompSliceDiamsMm[i-1] + seg.CompSliceDiamsMm[i])   / 2.0 : seg.CompSliceDiamsMm[i];
                double d1   = i < ns-1 ? (seg.CompSliceDiamsMm[i]   + seg.CompSliceDiamsMm[i+1]) / 2.0 : seg.CompSliceDiamsMm[i];
                double v = Math.Max(0, SinkingSpeedCalc.CylinderSinkSpeed(
                    _waterIsSalt, _waterTempC, seg.CompSliceDiamsMm[i], seg.CompSliceDensities[i]));
                if (!double.IsNaN(v))
                    slices.Add((x0, x1, d0, d1, v));
            }
        }

        if (slices.Count == 0) return;

        double minV  = slices.Min(s => s.speed);
        double maxV  = slices.Max(s => s.speed);
        double range = Math.Max(maxV - minV, 1e-10);

        foreach (var (xs, xe, ds, de, v) in slices)
        {
            double t    = (v - minV) / range;
            var    fill = SpeedColor(t).WithAlpha(0.70f);
            var    poly = plot.Add.Polygon(new ScottPlot.Coordinates[]
            {
                new(xs,  ds / 2.0),
                new(xe,  de / 2.0),
                new(xe, -de / 2.0),
                new(xs, -ds / 2.0),
            });
            poly.FillColor = fill;
            poly.LineWidth = 0;
            poly.LineColor = Colors.Transparent;
        }

        double minIns = minV * 39.3701, maxIns = maxV * 39.3701;
        if (maxIns - minIns < 1e-6)
        {
            // The expected, healthy case for a genuine physics compensation: one colour, one speed.
            var entry = plot.Add.Scatter(Array.Empty<double>(), Array.Empty<double>());
            entry.Color      = SpeedColor(0);
            entry.LineWidth  = 8;
            entry.LegendText = maxIns < 1e-6 ? "Floating" : $"{maxIns:0.000} in/s — uniform";
        }
        else
        {
            for (int stop = 0; stop < 4; stop++)
            {
                double t     = stop / 3.0;
                double speed = minIns + t * (maxIns - minIns);
                var entry    = plot.Add.Scatter(Array.Empty<double>(), Array.Empty<double>());
                entry.Color      = SpeedColor(t);
                entry.LineWidth  = 8;
                entry.LegendText = $"{speed:0.000} in/s";
            }
        }
    }

    /// <summary>Maps t ∈ [0,1] to the blue→red Sink Map ramp — one definition, shared with the PDF.</summary>
    private static ScottColor SpeedColor(double t) => SinkMapRenderer.SpeedColor(t);

    // InterpolateProfileY, TryParseHexColor, DensityColor and DrawLineFill used to live here as
    // private static methods — moved verbatim to Services/ChartGeometry so the headless PDF path
    // (ChartRenderer, used by the CLI) can call the exact same code instead of a second copy. The
    // `using static` import above brings the names back into scope unqualified, so every call site
    // below is unchanged.

    private void RenderNozzleZones(Plot plot, List<(double X, double Y)> sorted)
    {
        foreach (var zone in NozzleZones)
        {
            if (zone.EndCm <= zone.StartCm) continue;
            if (!TryParseHexColor(zone.ColorHex, out var zoneColor)) continue;

            var pts = new List<(double X, double Y)>
                { (zone.StartCm, InterpolateProfileY(sorted, zone.StartCm)) };
            foreach (var n in sorted.Where(n => n.X > zone.StartCm && n.X < zone.EndCm))
                pts.Add(n);
            pts.Add((zone.EndCm, InterpolateProfileY(sorted, zone.EndCm)));

            double[] sxs  = pts.Select(p => p.X).ToArray();
            double[] stop = pts.Select(p =>  p.Y / 2.0).ToArray();
            double[] sbot = pts.Select(p => -p.Y / 2.0).ToArray();

            DrawLineFill(plot, sxs, stop, sbot, zoneColor, solid: true);

            var tl = plot.Add.Scatter(sxs, stop); tl.Color = zoneColor; tl.LineWidth = 1.5f; tl.MarkerSize = 0;
            var bl = plot.Add.Scatter(sxs, sbot); bl.Color = zoneColor; bl.LineWidth = 1.5f; bl.MarkerSize = 0;
        }
    }

    // TryParseHexColor and DensityColor moved to Services/ChartGeometry (see the note above
    // RenderNozzleZones) — `using static` keeps every call site here unqualified.

    /// <summary>Zones and nozzles as the plain, UI-free models <see cref="ChartGeometry"/> takes — built
    /// once per render call, not per slice, even though several of its callers loop per-slice.</summary>
    private List<NozzleZone> CurrentZonesForChart() =>
        NozzleZones.Select(z => new NozzleZone { StartCm = z.StartCm, EndCm = z.EndCm, NozzleIndex = z.NozzleIndex }).ToList();
    private List<NozzleDefinition> CurrentNozzlesForChart() =>
        Nozzles.Select(n => new NozzleDefinition { ColorHex = n.ColorHex, DensityGCm3 = n.DensityGCm3, Label = n.Label }).ToList();

    /// <summary>Which densities are a nozzle-to-nozzle ramp in what is shown now (see ChartGeometry.TransitionTest).</summary>
    private Func<double, bool> CurrentTransitionTest() =>
        ChartGeometry.TransitionTest(
            ProjectSegments.Where(s => s.HasCompensation).SelectMany(s => s.CompSliceDensities),
            CurrentNozzlesForChart());

    private List<(double X, double Y)> GetTaperShapeBoundaries(List<(double X, double Y)> sorted) =>
        ChartGeometry.GetTaperShapeBoundaries(ProjectSegments, sorted);

    private List<(double X, double Y)> GetCompNodes() => ChartGeometry.GetCompNodes(ProjectSegments);

    // Segment overlay rendering
    // node.Y stores full diameter in mm; chart Y axis is radius (diameter/2)
    private void RenderSegmentOverlay(Plot plot)
    {
        if (_segmentNodes.Count == 0) return;

        var sorted = _segmentNodes.OrderBy(n => n.X).ToList();
        double[] xs        = sorted.Select(n => n.X).ToArray();
        double[] halfYs    = sorted.Select(n =>  n.Y / 2.0).ToArray();
        double[] negHalfYs = sorted.Select(n => -n.Y / 2.0).ToArray();

        var designColor = DesignColor;
        bool hasComp    = ProjectSegments.Any(s => s.HasCompensation);
        // Draw the per-slice (coloured) profile whenever real per-slice materials exist: a loaded
        // compensated snapshot, or an NC design whose zones carry their own material. There is no
        // C/NC view switch any more — what is drawn is always what this file actually is.
        bool inComp     = (_inCompMode || _zoneDerivedComp) && hasComp;

        if (sorted.Count >= 2)
        {
            if (!inComp)
            {
                // ── Profilo originale / design (NC mode) ────────────────────
                DrawLineFill(plot, xs, halfYs, negHalfYs, designColor, solid: true);
                if (NozzleZones.Count > 0)
                    RenderNozzleZones(plot, sorted);

                if (_showSinkSpeedMap)
                    RenderSinkSpeedOverlay(plot, sorted);

                var topLine = plot.Add.Scatter(xs, halfYs);
                topLine.LegendText = $"Design ({sorted.Count} nodes)";
                topLine.Color = designColor; topLine.LineWidth = 2.5f; topLine.MarkerSize = 0;

                var botLine = plot.Add.Scatter(xs, negHalfYs);
                botLine.Color = designColor; botLine.LineWidth = 2.5f; botLine.MarkerSize = 0;

                foreach (var node in sorted)
                {
                    var tick = plot.Add.Scatter(
                        new[] { node.X, node.X }, new[] { node.Y / 2.0, -node.Y / 2.0 });
                    tick.Color = designColor.WithAlpha(0.25f);
                    tick.LineWidth = 0.8f; tick.MarkerSize = 0;
                }
            }
            else
            {
                // ── Profilo per-slice con gradiente densità ─────────────────
                var cn = GetCompNodes();
                if (cn.Count >= 2)
                {
                    double[] cxs  = cn.Select(n => n.X).ToArray();
                    double[] cyts = cn.Select(n =>  n.Y / 2.0).ToArray();
                    double[] cybs = cn.Select(n => -n.Y / 2.0).ToArray();

                    var compSegs = ProjectSegments.OrderBy(s => s.StartCm)
                        .Where(s => s.HasCompensation).ToList();

                    // Density gradient and Sink Map colour the same area — showing both at once
                    // would just add the two tints together, and the two legends would clutter each
                    // other. Mutually exclusive, same toggle as NC mode.
                    if (_showSinkSpeedMap)
                    {
                        // A genuine physics compensation should render as one uniform colour
                        // (CompensateProfile solves every slice for exactly this local model's
                        // target speed); real colour variation is a sign a slice fell short (e.g.
                        // clamped at RhoFloor), so this doubles as a sanity check.
                        RenderCompSinkSpeedMap(plot, compSegs);
                    }
                    else
                    {
                        // Gradiente densità: ogni slice da 1 cm colorata per densità richiesta
                        double minDens = compSegs.SelectMany(s => s.CompSliceDensities).DefaultIfEmpty(0).Min();
                        double maxDens = compSegs.SelectMany(s => s.CompSliceDensities).DefaultIfEmpty(1).Max();
                        double densRng = Math.Max(maxDens - minDens, 1e-9);
                        // Once per render, not per slice — an IsoSink file has thousands of slices.
                        var zonesNow = CurrentZonesForChart(); var nozzlesNow = CurrentNozzlesForChart();
                        var isTransition = CurrentTransitionTest();

                        ChartGeometry.DrawCompensatedProfile(plot, compSegs, (x, d) =>
                            ChartGeometry.GetSliceColor(x, d, minDens, densRng, zonesNow, nozzlesNow, isTransition));

                        // No colour legend for the materials: nozzles are told apart by the NOZZLE
                        // strip under the profile (pattern + density), and an IsoSink file's nozzles all
                        // share the line's one colour — a legend of four identical swatches said nothing.
                    }

                    // Outline del profilo compensato sopra il gradiente
                    var ctl = plot.Add.Scatter(cxs, cyts);
                    // A zone-material design has no single target speed — each zone reaches its own
                    // A loaded IsoSink file carries no target speed (it was baked away) — naming one here
                    // showed whatever value happened to be left in memory.
                    ctl.LegendText = _isCompensatedDerivative ? "IsoSink profile"
                        : _inCompMode ? $"IsoSink {_compTargetSpeedIns:0.00} in/s"
                        : "Zone materials";
                    ctl.Color = designColor; ctl.LineWidth = 2.5f; ctl.MarkerSize = 0;
                    var cbl = plot.Add.Scatter(cxs, cybs);
                    cbl.Color = designColor; cbl.LineWidth = 2.5f; cbl.MarkerSize = 0;

                    foreach (var n in GetTaperShapeBoundaries(cn))
                    {
                        var tick = plot.Add.Scatter(
                            new[] { n.X, n.X }, new[] { n.Y / 2.0, -n.Y / 2.0 });
                        tick.Color = designColor.WithAlpha(0.25f);
                        tick.LineWidth = 0.8f; tick.MarkerSize = 0;
                    }
                }
            }
        }

        // ── Label nodi ──────────────────────────────────────────────────────
        if (!inComp)
        {
            // Nodi originali
            var markers = plot.Add.Scatter(xs, halfYs);
            markers.Color = designColor; markers.LineWidth = 0;
            markers.MarkerSize = 9; markers.MarkerShape = MarkerShape.OpenCircle;
            var markersInner = plot.Add.Scatter(xs, halfYs);
            markersInner.Color = designColor.WithAlpha(0.85f); markersInner.LineWidth = 0;
            markersInner.MarkerSize = 5; markersInner.MarkerShape = MarkerShape.FilledCircle;

            for (int ni = 0; ni < sorted.Count; ni++)
            {
                var node = sorted[ni];
                double chartYBottom = -node.Y / 2.0;
                double gap = node.Y * 0.40;
                double defaultLX = node.X;
                double defaultLY = chartYBottom - gap * (ni % 2 == 0 ? 1.0 : 2.2);

                var (lx, ly) = _nodeLabelOffsets.TryGetValue(node.X, out var saved)
                               ? saved : (defaultLX, defaultLY);

                var leaderColor = new ScottColor(100, 100, 100);
                var leader = plot.Add.Scatter(
                    new double[] { node.X, lx },
                    new double[] { chartYBottom * 0.85, ly });
                leader.Color = leaderColor; leader.LineWidth = 1.2f; leader.MarkerSize = 0;

                var lbl = plot.Add.Text($"Ø {node.Y:0.##}  {node.X:0.#} cm", lx, ly);
                lbl.LabelFontSize = 11; lbl.LabelBold = true;
                lbl.LabelFontColor       = new ScottColor(50, 50, 50);
                lbl.LabelAlignment       = Alignment.UpperCenter;
                lbl.LabelBackgroundColor = ScottPlot.Colors.White.WithAlpha(0.95f);
                lbl.LabelBorderColor     = leaderColor;
                lbl.LabelBorderWidth     = 1f;
                lbl.LabelPadding = 3; lbl.OffsetX = 0; lbl.OffsetY = 0;
            }

            // Etichette S1, S2… — mai disegnate qui prima: la modalità NC/design mostrava le
            // etichette Ø/posizione ma non i tapers, a differenza del PDF (RenderPdfChart, ramo
            // else) che le disegna sempre. Un nodo design = un vertice di taper reale, quindi qui
            // basta iterare `sorted` direttamente, senza passare da GetTaperShapeBoundaries (serve
            // solo per raggruppare le tante slice da 1cm di un file IsoSink caricato in modalità comp).
            var segLabelColorNc = new ScottColor(40, 40, 40);
            for (int si = 0; si < sorted.Count - 1; si++)
            {
                double cx      = (sorted[si].X + sorted[si + 1].X) / 2.0;
                double topAtCx = InterpolateProfileY(sorted, cx) / 2.0;
                double gap     = InterpolateProfileY(sorted, cx) * 0.08;
                var sl = plot.Add.Text($"S{si + 1}", cx, topAtCx + gap);
                sl.LabelFontSize = 15; sl.LabelBold = false;
                sl.LabelFontColor       = segLabelColorNc;
                sl.LabelAlignment       = Alignment.LowerCenter;
                sl.LabelBackgroundColor = ScottPlot.Colors.Transparent;
                sl.LabelBorderWidth     = 0; sl.LabelPadding = 2;
                sl.OffsetX = 0; sl.OffsetY = 0;
            }

            // Quote di lunghezza — una catena continua sotto il profilo, un segmento per taper
            // fisico reale (stessi confini delle etichette S sopra), stile disegno tecnico.
            ChartGeometry.DrawLengthDimensionChain(plot, sorted, sorted, segLabelColorNc, 15f);
        }
        else
        {
            // All positions below read the Y (diameter) off the COMPENSATED profile, not the drawn
            // one — a zone-derived comp can reshape a segment's diameter away from what's drawn (see
            // ApplyZoneDensities), and reading `sorted` here left every label/divider/tag showing the
            // pre-compensation diameter, silently stale the moment adaptation actually changed a
            // segment's shape.
            var compNodes = GetCompNodes();

            // Ø/position labels, markers and dividers only where the SLOPE changes (taper
            // boundaries, solid lines). Nozzle changes are a different event — they have their own
            // dashed boundaries and length chain in the NOZZLE strip below (DrawProductionStrips),
            // so a producer can never mistake one for the other.
            var labelNodes = GetTaperShapeBoundaries(compNodes);

            double[] cnxs = labelNodes.Select(n => n.X).ToArray();
            double[] cnts = labelNodes.Select(n =>  n.Y / 2.0).ToArray();

            var markers = plot.Add.Scatter(cnxs, cnts);
            markers.Color = designColor; markers.LineWidth = 0;
            markers.MarkerSize = 9; markers.MarkerShape = MarkerShape.OpenCircle;
            var markersInner = plot.Add.Scatter(cnxs, cnts);
            markersInner.Color = designColor.WithAlpha(0.85f); markersInner.LineWidth = 0;
            markersInner.MarkerSize = 5; markersInner.MarkerShape = MarkerShape.FilledCircle;

            double lowestLabel = 0;
            for (int ni = 0; ni < labelNodes.Count; ni++)
            {
                var node = labelNodes[ni];
                double chartYBottom = -node.Y / 2.0;
                double gap = node.Y * 0.40;
                // A dragged label keeps its place here too (same offsets the PDF already honours);
                // before, this branch always redrew the default spot, so an IsoSink file's labels looked
                // stuck. FindLabelAt uses the same nodes and defaults (NodeLabelAnchors).
                var (lx, ly) = _nodeLabelOffsets.TryGetValue(node.X, out var savedC)
                               ? savedC : (node.X, chartYBottom - gap * (ni % 2 == 0 ? 1.0 : 2.2));
                lowestLabel = Math.Min(lowestLabel, ly);

                var leaderColor = new ScottColor(100, 100, 100);
                var leader = plot.Add.Scatter(
                    new double[] { node.X, lx },
                    new double[] { chartYBottom * 0.85, ly });
                leader.Color = leaderColor; leader.LineWidth = 1.2f; leader.MarkerSize = 0;

                var lbl = plot.Add.Text($"Ø {node.Y:0.##}  {node.X:0.#} cm", lx, ly);
                lbl.LabelFontSize = 11; lbl.LabelBold = true;
                lbl.LabelFontColor       = new ScottColor(50, 50, 50);
                lbl.LabelAlignment       = Alignment.UpperCenter;
                lbl.LabelBackgroundColor = ScottPlot.Colors.White.WithAlpha(0.95f);
                lbl.LabelBorderColor     = leaderColor;
                lbl.LabelBorderWidth     = 1f;
                lbl.LabelPadding = 3; lbl.OffsetX = 0; lbl.OffsetY = 0;
            }

            var dividerColor  = new ScottColor(80, 80, 80);
            foreach (var node in labelNodes)
            {
                var div = plot.Add.Scatter(
                    new double[] { node.X, node.X },
                    new double[] { node.Y / 2.0, -node.Y / 2.0 });
                div.Color = dividerColor; div.LineWidth = 1.2f; div.MarkerSize = 0;
            }

            // Etichette S — SEMPRE e SOLO i tapers fisici reali, col nome del segmento (lo stesso
            // che usano la fascia TAPER e il PDF), mai i cambi di colore/densità.
            var segLabelColor = new ScottColor(40, 40, 40);
            for (int si = 0; si < labelNodes.Count - 1; si++)
            {
                double cx      = (labelNodes[si].X + labelNodes[si + 1].X) / 2.0;
                double topAtCx = InterpolateProfileY(compNodes, cx) / 2.0;
                double gap     = InterpolateProfileY(compNodes, cx) * 0.08;
                string name    = ProjectSegments.FirstOrDefault(sg => cx >= sg.StartCm && cx <= sg.EndCm)?.Name;
                var sl = plot.Add.Text(string.IsNullOrWhiteSpace(name) ? $"S{si + 1}" : name, cx, topAtCx + gap);
                sl.LabelFontSize = 15; sl.LabelBold = false;
                sl.LabelFontColor       = segLabelColor;
                sl.LabelAlignment       = Alignment.LowerCenter;
                sl.LabelBackgroundColor = ScottPlot.Colors.Transparent;
                sl.LabelBorderWidth     = 0; sl.LabelPadding = 2;
                sl.OffsetX = 0; sl.OffsetY = 0;
            }

            // Quote di lunghezza sopra il profilo: solo i taper. Quelle degli ugelli sono nella
            // fascia NOZZLE.
            ChartGeometry.DrawLengthDimensionChain(plot, labelNodes, compNodes, segLabelColor, 15f);

            // Production strips — TAPER / NOZZLE · DENSITY / COLOR under the Ø labels. They replace
            // the M{n} badges that sat on the profile in the nozzle's colour: with four nozzles
            // sharing one pigment that colour said nothing. Nozzle information is material, so it
            // follows the same rule as the material colouring: never together with the Sink Map.
            if (!_showSinkSpeedMap)
            {
                double maxD = compNodes.Max(n => n.Y);
                var schedule = ProductionSchedule.Build(ProjectSegments, compNodes,
                    CurrentZonesForChart(), CurrentNozzlesForChart());
                ChartGeometry.DrawProductionStrips(plot, schedule, lowestLabel - maxD * 0.45, maxD * 0.5, 11f, 8f);
            }
        }
    }

    /// <summary>
    /// K-means quantization of a 1-D set of values into at most <paramref name="k"/> clusters.
    /// Returns the centroids sorted ascending. Used to reduce density values to max 4 materials.
    /// </summary>
    private static double[] Quantize1D(IEnumerable<double> values, int k = 4)
    {
        var arr = values.Where(v => v > 0).OrderBy(v => v).ToArray();
        if (arr.Length == 0) return Array.Empty<double>();
        k = Math.Min(k, arr.Length);
        if (k == 1) return new[] { arr.Average() };
        // Initial centroids evenly spaced across the VALUE range, not across the sorted array: a
        // compensated line is mostly one long running line at a single density, so quantile picks
        // landed two centroids on that same value — one stayed empty and two real materials were
        // merged into one that exists nowhere.
        double[] c = new double[k];
        for (int i = 0; i < k; i++)
            c[i] = arr[0] + (arr[^1] - arr[0]) * i / (k - 1);
        // K-means iterations
        for (int iter = 0; iter < 50; iter++)
        {
            double[] sums  = new double[k];
            int[]   counts = new int[k];
            foreach (var v in arr)
            {
                int best = 0; double bestD = Math.Abs(v - c[0]);
                for (int j = 1; j < k; j++) { double d = Math.Abs(v - c[j]); if (d < bestD) { bestD = d; best = j; } }
                sums[best] += v; counts[best]++;
            }
            bool changed = false;
            for (int j = 0; j < k; j++)
                if (counts[j] > 0) { double nc = sums[j] / counts[j]; if (Math.Abs(nc - c[j]) > 1e-9) changed = true; c[j] = nc; }
            if (!changed) break;
        }
        return c.OrderBy(v => v).ToArray();
    }

    /// <summary>
    /// Like <see cref="Quantize1D"/> but picks the smallest cluster count (1..maxK) such that no
    /// two adjacent density levels are closer than <paramref name="mergeThreshold"/> — i.e. it never
    /// invents distinct nozzles for a difference too small to matter in production.
    /// </summary>
    private static double[] QuantizeAdaptive(IEnumerable<double> values, double mergeThreshold, int maxK = 4)
    {
        var arr = values.Where(v => v > 0).ToArray();
        if (arr.Length == 0) return Array.Empty<double>();
        double[] c = Quantize1D(arr, Math.Min(maxK, arr.Length));
        while (c.Length > 1)
        {
            double minGap = double.MaxValue;
            for (int i = 0; i < c.Length - 1; i++)
                minGap = Math.Min(minGap, c[i + 1] - c[i]);
            if (minGap >= mergeThreshold) break;
            c = Quantize1D(arr, c.Length - 1);
        }
        return c;
    }

    /// <summary>
    /// Builds ProjectSegments from the current sorted node list and refreshes the
    /// bound DataGrid + the total-volume label.
    /// </summary>
    // Preserves compensation data across RefreshSegmentTable() rebuilds (keyed by 0-based index)
    private readonly record struct CompSnapshot(
        double StartCm, double[] SliceXsCm, double[] SliceDiamsMm,
        double[] SliceDensities, bool[] Clamped, double TargetSpeedMs,
        double ExactBoundaryStartDiamMm, double ExactBoundaryEndDiamMm,
        ProjectSegment.ProducedPiece[]? ProducedPieces);

    private void RefreshSegmentTable()
    {
        // Save current user edits (name, spec weight, head flag) and compensation data, keyed by
        // each segment's own StartCm — not its index — so a node inserted earlier in the line
        // can't shift this metadata onto the wrong segment (see _segmentMetadata's own comment).
        var compSnapshots = new Dictionary<double, CompSnapshot>();
        for (int si = 0; si < ProjectSegments.Count; si++)
        {
            var s = ProjectSegments[si];
            _segmentMetadata[s.StartCm] = (s.Name, s.SpecWeightGCm3, s.IsHead);
            if (s.HasCompensation)
                compSnapshots[s.StartCm] = new CompSnapshot(
                    s.CompStartCm, s.CompSliceXsCm, s.CompSliceDiamsMm,
                    s.CompSliceDensities, s.CompSliceClamped, s.CompensatedTargetSpeedMs,
                    s.ExactBoundaryStartDiamMm, s.ExactBoundaryEndDiamMm, s.ProducedPieces?.ToArray());
            s.PropertyChanged -= OnSegmentPropertyChanged;
        }

        ProjectSegments.Clear();

        var sorted = _segmentNodes.OrderBy(n => n.X).ToList();
        for (int i = 0; i < sorted.Count - 1; i++)
        {
            double startCm = sorted[i].X;
            var seg = new ProjectSegment
            {
                Index           = i + 1,
                StartCm         = startCm,
                EndCm           = sorted[i + 1].X,
                StartDiameterMm = sorted[i].Y,
                EndDiameterMm   = sorted[i + 1].Y,
            };

            if (_segmentMetadata.TryGetValue(startCm, out var meta))
            {
                // Automatic names follow position (no gaps, no duplicates); a typed name is kept.
                // An IsoSink file's slices carry their NC taper's name on purpose — never renumbered.
                seg.Name           = _isCompensatedDerivative ? meta.Name : SegmentNaming.For(meta.Name, i);
                seg.SpecWeightGCm3 = _useSharedDensity ? _sharedDensity : meta.SpecWeight;
                seg.IsHead         = meta.IsHead;
            }
            else
            {
                seg.Name           = $"S{i + 1}";
                seg.SpecWeightGCm3 = _useSharedDensity ? _sharedDensity : 0.0;
            }

            // Shooting head: all segments are head by definition
            if (!_isFullLine) seg.IsHead = true;

            // Restore compensation data for the segment that still starts at the same X — a
            // segment newly split off by an inserted node has no snapshot and simply has none
            // (correct: it genuinely wasn't compensated before, restoring by index would have
            // silently attached some other segment's slices to it).
            if (compSnapshots.TryGetValue(startCm, out var cs))
                seg.SetCompensation(cs.StartCm, cs.SliceXsCm, cs.SliceDiamsMm, cs.SliceDensities, cs.Clamped, cs.TargetSpeedMs,
                    cs.ExactBoundaryStartDiamMm, cs.ExactBoundaryEndDiamMm,
                    // Only while the segment still ends where it did: the pieces are absolute
                    // positions, and a moved end node changes what is produced
                    cs.ProducedPieces is { Length: > 0 } pp && Math.Abs(pp[^1].EndCm - seg.EndCm) < 1e-6 ? pp : null);

            seg.PropertyChanged += OnSegmentPropertyChanged;
            ProjectSegments.Add(seg);
        }

        // If comp data was lost (node count changed), exit comp view
        if (!ProjectSegments.Any(s => s.HasCompensation) && _inCompMode)
        {
            _inCompMode = false;
            UpdateCompModeUI();
        }

        RefreshTotals();
        UpdateSinkingSpeeds();
        RefreshAfftaBadge();
        RefreshAnalysisPlot();
        RefreshDisplaySegments();

        // Keep the editable node DataGrid in sync — same source the chart itself is using (see
        // SyncNodeTableData's comment), or a zone-derived design would show as-drawn diameters here
        // right after any edit re-ran this method, even though UpdateCompModeUI had just put the
        // real produced ones there on load.
        SyncNodeTableData();
    }

    /// <summary>
    /// Populates DisplaySegments — what the Segments table (and the PDF built from it) actually
    /// show. A normal design mirrors ProjectSegments 1:1. A loaded compensated snapshot has one
    /// ProjectSegment per ~1cm physical slice (real, full-precision data — see
    /// BuildCompensatedSnapshotProject); this groups consecutive slices sharing the same real
    /// material into one row per zone, so the table shows the handful of materials a producer needs
    /// instead of hundreds of slice rows. ProjectSegments itself is never touched — the chart,
    /// totals and every calculation keep reading the full-precision data unchanged.
    /// </summary>
    private void RefreshDisplaySegments()
    {
        DisplaySegments.Clear();
        if (!_isCompensatedDerivative)
        {
            foreach (var s in ProjectSegments) DisplaySegments.Add(s);
            return;
        }

        var sorted = ProjectSegments.OrderBy(s => s.StartCm).ToList();
        // A nozzle-to-nozzle ramp has a different density every cm — one row for the whole
        // transition, not thirty (see ChartGeometry.TransitionTest).
        // From the segments' own densities, not their compensation slices: on load this can run
        // before BakeLoadedSegmentsAsCompensation has wrapped them.
        var isTransition = ChartGeometry.TransitionTest(sorted.Select(s => s.SpecWeightGCm3), CurrentNozzlesForChart());
        bool SameRow(double a, double b) =>
            isTransition(a) ? isTransition(b) : !isTransition(b) && Math.Abs(a - b) < 1e-6;
        // A row never crosses a taper change or the head/running-line boundary either: its mass
        // is a frustum between its two end diameters, which only holds within one taper.
        bool SameGroup(ProjectSegment a, ProjectSegment b) =>
            SameRow(a.SpecWeightGCm3, b.SpecWeightGCm3) && a.Name == b.Name && a.IsHead == b.IsHead;
        var groups = new List<(int I, int J)>();
        for (int g = 0; g < sorted.Count; )
        {
            int h = g;
            while (h + 1 < sorted.Count && SameGroup(sorted[g], sorted[h + 1])) h++;
            groups.Add((g, h));
            g = h + 1;
        }
        // A sliver of pure material (< 2 cm) left between a nozzle ramp and a taper boundary is a
        // row of no use to a producer (seen: "S8 1 cm" after a 30 cm ramp). It joins the ramp row
        // next to it in the same taper — the row's mass still comes from its real slices.
        const double SliverCm = 2.0;
        bool IsRampGroup((int I, int J) gr) => isTransition(sorted[gr.I].SpecWeightGCm3);
        bool SameTaper((int I, int J) a, (int I, int J) b) =>
            sorted[a.I].Name == sorted[b.I].Name && sorted[a.I].IsHead == sorted[b.I].IsHead;
        for (int g = 0; g < groups.Count; g++)
        {
            var gr = groups[g];
            if (IsRampGroup(gr) || sorted[gr.J].EndCm - sorted[gr.I].StartCm >= SliverCm) continue;
            if (g > 0 && IsRampGroup(groups[g - 1]) && SameTaper(groups[g - 1], gr))
            { groups[g - 1] = (groups[g - 1].I, gr.J); groups.RemoveAt(g); g--; }
            else if (g + 1 < groups.Count && IsRampGroup(groups[g + 1]) && SameTaper(groups[g + 1], gr))
            { groups[g + 1] = (gr.I, groups[g + 1].J); groups.RemoveAt(g); g--; }
        }

        int zoneIdx = 0;
        foreach (var (i, j) in groups)
        {
            var first = sorted[i]; var last = sorted[j];
            var pieces = sorted.GetRange(i, j - i + 1);
            // Mass-weighted (ρ·d²·L) average — the one density that gives this row its real mass.
            double vol  = pieces.Sum(s => (s.StartDiameterMm * s.StartDiameterMm + s.EndDiameterMm * s.EndDiameterMm) / 2.0 * s.LengthCm);
            double rho  = vol > 0
                ? pieces.Sum(s => s.SpecWeightGCm3 * (s.StartDiameterMm * s.StartDiameterMm + s.EndDiameterMm * s.EndDiameterMm) / 2.0 * s.LengthCm) / vol
                : first.SpecWeightGCm3;
            var zone = new ProjectSegment
            {
                Index           = ++zoneIdx,
                StartCm         = first.StartCm,
                EndCm           = last.EndCm,
                StartDiameterMm = first.StartDiameterMm,
                EndDiameterMm   = last.EndDiameterMm,
                Name            = first.Name,
                SpecWeightGCm3  = rho,
                IsHead          = first.IsHead,
            };
            double speed = SinkingSpeedCalc.RigidBodySinkSpeed(_waterIsSalt, _waterTempC,
                pieces.Select(s => (s.StartDiameterMm + s.EndDiameterMm) / 2.0).ToArray(),
                pieces.Select(s => s.LengthCm).ToArray(),
                pieces.Select(s => s.SpecWeightGCm3).ToArray());
            // The row's mass is its real slices', not one frustum between its two end diameters
            // (that lost the compensated belly in between).
            zone.SetCompensation(first.StartCm,
                new[] { 0.0, last.EndCm - first.StartCm },
                new[] { first.StartDiameterMm, last.EndDiameterMm },
                new[] { rho, rho },
                new[] { false, false }, speed, first.StartDiameterMm, last.EndDiameterMm,
                pieces.Select(s => new ProjectSegment.ProducedPiece(
                    s.StartCm, s.EndCm, s.StartDiameterMm, s.EndDiameterMm, s.SpecWeightGCm3)).ToArray());

            DisplaySegments.Add(zone);
        }
    }

    private void OnSegmentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ProjectSegment.IsHead) or nameof(ProjectSegment.SpecWeightGCm3))
        {
            Dispatcher.BeginInvoke(() => { RefreshTotals(); UpdateSinkingSpeeds(); RefreshAfftaBadge(); RefreshAnalysisPlot(); });
            MarkDirty();
        }
    }
    /// <summary>
    /// Single source of truth for which values the Position/Diameter grid mirrors: the real
    /// produced boundary diameters (matching what the chart draws once HasCompensation is set)
    /// whenever comp mode is on OR a zone's own material has reshaped the diameters in NC mode
    /// (zonesInNc) — otherwise the as-drawn design values. Must stay in sync with the same
    /// c/zonesInNc logic in UpdateCompModeUI, which also drives IsReadOnly/AddNodeButton for the
    /// same reason — duplicating this condition inline is exactly how it drifted out of sync before.
    /// </summary>
    private void SyncNodeTableData()
    {
        bool hasComp    = ProjectSegments.Any(s => s.HasCompensation);
        bool c          = _inCompMode && hasComp;
        bool zonesInNc  = !c && hasComp && _zoneDerivedComp;
        if (c || zonesInNc) SyncCompNodesToDesignList();
        else                 SyncDesignNodesToList();
    }

    private void SyncCompNodesToDesignList()
    {
        if (_syncingNodes) return;
        _syncingNodes = true;
        try
        {
            DesignNodes.Clear();
            var segs = ProjectSegments.OrderBy(s => s.StartCm)
                                      .Where(s => s.HasCompensation).ToList();
            for (int i = 0; i < segs.Count; i++)
                DesignNodes.Add(new DesignNode
                {
                    PositionCm = segs[i].StartCm,
                    DiameterMm = segs[i].EffectiveBoundaryStartDiamMm   // the node itself, not the first slice's centre
                });
            if (segs.Count > 0)
                DesignNodes.Add(new DesignNode
                {
                    PositionCm = segs[^1].EndCm,
                    DiameterMm = segs[^1].EffectiveBoundaryEndDiamMm
                });
        }
        finally { _syncingNodes = false; }
    }

    private void SyncDesignNodesToList()
    {
        if (_syncingNodes) return;
        _syncingNodes = true;
        try
        {
            DesignNodes.Clear();
            foreach (var n in _segmentNodes.OrderBy(n => n.X))
                DesignNodes.Add(new DesignNode { PositionCm = n.X, DiameterMm = n.Y });
        }
        finally { _syncingNodes = false; }
    }

    /// <summary>Rebuild _segmentNodes from the DesignNodes DataGrid (after user edits a cell).</summary>
    private void SyncListFromDesignNodes()
    {
        _segmentNodes.Clear();
        foreach (var dn in DesignNodes)
            _segmentNodes.Add((Math.Round(dn.PositionCm, 1), Math.Round(dn.DiameterMm, 3)));
    }

    // Add node directly from table — appends a new row with sensible defaults
    // ── Nozzle system ────────────────────────────────────────────────────────

    private NozzleDefinitionVm? _editingNozzle;

    private void UpdateNozzleBadge()
    {
        int active = Nozzles.Count(n => n.DensityGCm3 > 0 || NozzleZones.Any(z => z.NozzleIndex == n.Number - 1));
        if (IsLoaded && NozzleCountBadge != null)
            NozzleCountBadge.Text = $"{Math.Min(active, 4)}/4";
        RefreshVisibleNozzles();
    }

    /// <summary>
    /// Shows only the nozzles the flyline actually needs: M1 always, plus any higher slot that
    /// carries a real density, is assigned to a zone, or is the one currently selected for a new
    /// zone (via the active-nozzle radio or "+ Add material"). A mono-material line therefore
    /// shows a single row instead of 4 mostly-empty ones.
    /// </summary>
    private void RefreshVisibleNozzles()
    {
        int used = 1;
        for (int i = 1; i < Nozzles.Count; i++)
        {
            bool inUse = Nozzles[i].DensityGCm3 > 0
                         || NozzleZones.Any(z => z.NozzleIndex == i)
                         || i == _activeNozzleIndex;
            if (inUse) used = i + 1;
        }
        if (VisibleNozzles.Count != used || !VisibleNozzles.SequenceEqual(Nozzles.Take(used)))
        {
            VisibleNozzles.Clear();
            for (int i = 0; i < used; i++)
                VisibleNozzles.Add(Nozzles[i]);
        }
    }

    private void UpdateNozzleUsageLabels()
    {
        var usedIndices = new HashSet<int>(NozzleZones.Select(z => z.NozzleIndex));
        for (int i = 0; i < Nozzles.Count; i++)
        {
            bool inUse = usedIndices.Contains(i) || Nozzles[i].DensityGCm3 > 0;
            if (!inUse && Nozzles[i].Label != "N/A")
                Nozzles[i].Label = "N/A";
            else if (inUse && Nozzles[i].Label == "N/A")
                Nozzles[i].Label = string.Empty;
        }
    }

    private void SetActiveNozzle(int index)
    {
        _activeNozzleIndex = index;
        for (int i = 0; i < Nozzles.Count; i++)
            Nozzles[i].IsActive = (i == index);
        RefreshVisibleNozzles();
    }

    private void NozzleRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is int num)
            SetActiveNozzle(num - 1);
    }

    /// <summary>Reveals the next hidden nozzle slot so it can be configured and used for a new zone.</summary>
    private void AddNozzleMaterial_Click(object sender, RoutedEventArgs e)
    {
        if (VisibleNozzles.Count >= Nozzles.Count) return;
        // A new slot starts at M1's density, not 0: a zone put on ρ = 0 counted as a real,
        // different material and locked the node table until a density was typed in.
        int index = VisibleNozzles.Count; // setting the density reveals the slot and grows the list
        if (Nozzles[index].DensityGCm3 <= 0 && Nozzles[0].DensityGCm3 > 0)
            Nozzles[index].DensityGCm3 = Nozzles[0].DensityGCm3;
        SetActiveNozzle(index);
        MarkDirty();
    }

    private void NozzleColorBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn &&
            btn.Tag is NozzleDefinitionVm noz)
        {
            _editingNozzle = noz;
            SectionHexBox.Text       = noz.ColorHex.TrimStart('#');
            SectionHexBox.Background = System.Windows.Media.Brushes.Transparent;
            SectionColorPopup.IsOpen = true;
            SectionHexBox.Focus();
            SectionHexBox.SelectAll();
        }
    }

    private void SectionSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string hex)
            ApplyNozzleColor(hex.TrimStart('#'));
    }

    private void ApplySectionHexColor_Click(object sender, RoutedEventArgs e)
        => ApplyNozzleHexInput();

    private void SectionHexBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)  { ApplyNozzleHexInput(); e.Handled = true; }
        if (e.Key == Key.Escape) { SectionColorPopup.IsOpen = false; e.Handled = true; }
    }

    private void ApplyNozzleHexInput()
    {
        string hex = SectionHexBox.Text.Trim().TrimStart('#');
        if (hex.Length == 6 && ApplyNozzleColor(hex))
            SectionColorPopup.IsOpen = false;
        else
            SectionHexBox.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(255, 220, 220));
    }

    private bool ApplyNozzleColor(string hex6)
    {
        if (_editingNozzle == null) return false;
        try
        {
            byte r = Convert.ToByte(hex6[0..2], 16);
            byte g = Convert.ToByte(hex6[2..4], 16);
            byte b = Convert.ToByte(hex6[4..6], 16);
            _ = r; _ = g; _ = b;
            _editingNozzle.ColorHex = hex6.ToUpperInvariant();
            SectionColorPopup.IsOpen = false;
            NozzleDefsGrid.Items.Refresh();
            // Refresh zone grid swatches (derived from nozzle)
            NozzleZonesGrid.Items.Refresh();
            RefreshPlot();
            MarkDirty();
            return true;
        }
        catch { return false; }
    }

    private void AddNozzleZone_Click(object sender, RoutedEventArgs e)
    {
        double start = NozzleZones.Count > 0 ? NozzleZones.Max(z => z.EndCm) : 0.0;
        double lineLen = _segmentNodes.Count >= 2
            ? _segmentNodes.Max(n => n.X) - _segmentNodes.Min(n => n.X)
            : 1000.0;
        double end = Math.Round(start + lineLen / 4.0, 1);
        var newZone = new NozzleZoneVm(Nozzles)
        {
            StartCm    = Math.Round(start, 1),
            EndCm      = end,
            NozzleIndex = _activeNozzleIndex
        };
        NozzleZones.Add(newZone);
        UpdateNozzleBadge();
        MarkDirty();

        double baseDensity = Nozzles.Count > 0 ? Nozzles[0].DensityGCm3 : 0;
        bool introducesDensity = baseDensity > 0 && Math.Abs(newZone.DensityGCm3 - baseDensity) > DensityMergeThreshold;
        MaybeApplyZoneDensityChange(forcePrompt: introducesDensity);
    }

    // Set by NozzleDefsGrid_BeginningEdit, read by NozzleDefsGrid_CellEditEnding — WPF's DataGrid
    // fires CellEditEnding with EditAction.Commit whenever a cell's edit session ends, even when the
    // user typed nothing and just pressed Enter/Tab through it. Without this, that reopened the
    // "Adjust diameters?" dialog and reran the zone recompute on every pass through the density
    // column, not only on an actual change.
    private double _preEditNozzleDensity = double.NaN;

    private void NozzleDefsGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit) return;
        bool isDensityColumn = e.Column.Header?.ToString() == "ρ g/cm³";
        var editedNozzle = e.Row.Item as NozzleDefinitionVm;
        double preEditDensity = _preEditNozzleDensity;
        _preEditNozzleDensity = double.NaN;

        // The grid's own TwoWay binding hasn't pushed the typed text into DensityGCm3 yet at this
        // point — not even after a Dispatcher.InvokeAsync (its commit runs at a lower priority than
        // Normal, and how much of a gap that leaves is timing-dependent, not guaranteed — a change
        // elsewhere in this same handler that happened to add a bit of synchronous work before the
        // deferred read was enough to flip this from "always stale" to "always fresh" and back).
        // Read what was actually typed straight from the editing TextBox — trying the current
        // culture first (what the grid's own converter would use) and falling back to invariant
        // (a "." decimal point typed under a comma-decimal culture) — and write it into the model
        // ourselves right here, synchronously, so every reader downstream (ApplyZoneDensities
        // included) sees the real value regardless of whenever the grid's own binding gets to it.
        bool changed = false;
        if (isDensityColumn && editedNozzle != null && !double.IsNaN(preEditDensity)
            && e.EditingElement is System.Windows.Controls.TextBox tb)
        {
            const System.Globalization.NumberStyles styles = System.Globalization.NumberStyles.Float;
            bool parsed = double.TryParse(tb.Text, styles, System.Globalization.CultureInfo.CurrentCulture, out double typedDensity)
                       || double.TryParse(tb.Text, styles, System.Globalization.CultureInfo.InvariantCulture, out typedDensity);
            changed = parsed && Math.Abs(typedDensity - preEditDensity) > 1e-9;
            if (changed) editedNozzle.DensityGCm3 = typedDensity;
        }

        Dispatcher.InvokeAsync(() =>
        {
            NozzleZonesGrid.Items.Refresh(); MarkDirty(); UpdateNozzleBadge();
            bool willRecomputeZone = changed && editedNozzle!.Number > 1
                && NozzleZones.Any(z => z.NozzleIndex == editedNozzle.Number - 1);
            if (willRecomputeZone)
                // ApplyZoneDensities (called from here) does its own RefreshPlot() once the new
                // density has actually been solved — refreshing here first would draw one frame from
                // the OLD compensation while the confirm dialog is still open, which is exactly the
                // stale value a reader glancing at the table/chart before clicking Yes would see.
                MaybeApplyZoneDensityChange(forcePrompt: true);
            else
                RefreshPlot();
        });
    }

    /// <summary>M1's density is the whole-line base material — it's set from the "Material ρ"
    /// controls (direct entry / from weight / from sink speed), not typed into this grid, so the
    /// two inputs can't drift out of sync.</summary>
    private void NozzleDefsGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
    {
        if (e.Column.Header?.ToString() != "ρ g/cm³" || e.Row.Item is not NozzleDefinitionVm nz) return;
        if (nz.Number == 1) { e.Cancel = true; return; }
        _preEditNozzleDensity = nz.DensityGCm3;
    }

    private void NozzleZonesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit) return;

        // Same trap as NozzleDefsGrid_CellEditEnding (see its comment): the grid's own TwoWay
        // binding hasn't pushed the typed Start/End text into StartCm/EndCm yet at this point, not
        // even after a Dispatcher.InvokeAsync — its commit runs at a lower priority than Normal, so
        // RefreshPlot() below would draw the *previous* boundary, one edit behind, forever. Read
        // what was actually typed straight from the editing TextBox and write it into the model
        // ourselves, synchronously, so RefreshPlot/MaybeApplyZoneDensityChange see the real value.
        if (e.Row.Item is NozzleZoneVm editedZone && e.EditingElement is System.Windows.Controls.TextBox tb)
        {
            string? header = e.Column.Header?.ToString();
            if (header == "Start (cm)" || header == "End (cm)")
            {
                const System.Globalization.NumberStyles styles = System.Globalization.NumberStyles.Float;
                bool parsed = double.TryParse(tb.Text, styles, System.Globalization.CultureInfo.CurrentCulture, out double typed)
                           || double.TryParse(tb.Text, styles, System.Globalization.CultureInfo.InvariantCulture, out typed);
                if (parsed)
                {
                    if (header == "Start (cm)") editedZone.StartCm = typed;
                    else editedZone.EndCm = typed;
                }
            }
        }

        Dispatcher.InvokeAsync(() =>
        {
            RefreshPlot();
            MarkDirty();
            MaybeApplyZoneDensityChange(forcePrompt: false);
            WarnIfZonesOverlap();
        });
    }

    /// <summary>
    /// A physical stretch of line can only be one material at a time — two zones covering the
    /// same cm range is never a legitimate design, only a slip while hand-editing Start/End.
    /// Warns rather than silently picking one (which is what ApplyZoneDensities/RenderNozzleZones
    /// otherwise do, by list order) — doesn't revert the edit, so the offending numbers stay
    /// visible in the grid to fix directly.
    /// </summary>
    /// <summary>
    /// An IsoSink file written before nozzle densities were rounded at the source (18/11/2026) can hold
    /// two materials that differ only in the 3rd decimal — e.g. 1.016 and 1.020 — which now both
    /// read "1.02": two nozzles of a multi-density line with what is, at the spec's precision, the
    /// same density. Said on opening, with a way out: an IsoSink file is locked, so "regenerate" means
    /// opening its NC design and running Compensate there — offered as one click (see
    /// <see cref="RegenerateCompFile"/>). Nozzles with exactly the same density (a colour split,
    /// one material in two pigments) are fine.
    /// </summary>
    private void WarnIfNozzleDensitiesCollide()
    {
        if (_exactDensities) return;   // real pieces: 1.018 and 1.022 are two lines, nothing to regenerate
        var used = Nozzles.Select((n, i) => (Idx: i, Rho: n.DensityGCm3)).Where(n => n.Rho > 0).ToList();
        var pairs = new List<string>();
        for (int i = 0; i < used.Count; i++)
            for (int j = i + 1; j < used.Count; j++)
                if (Math.Abs(used[i].Rho - used[j].Rho) > 1e-9
                    && Math.Round(used[i].Rho, 2) == Math.Round(used[j].Rho, 2))
                    pairs.Add($"  • M{used[i].Idx + 1} ρ {used[i].Rho:0.000} and M{used[j].Idx + 1} ρ {used[j].Rho:0.000} " +
                              $"→ both {Math.Round(used[i].Rho, 2):0.00} g/cm³");
        if (pairs.Count == 0) return;

        string? cPath = _currentProjectPath;
        // After the load has finished and the tab is in its window: regenerating opens another tab.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (cPath == null || _currentProjectPath != cPath) return;
            var answer = MessageBox.Show(
                "At 2 decimals some nozzles of this file have the same density:\n" + string.Join("\n", pairs) + "\n\n" +
                "The file was written before densities were rounded at the source, so it pays for a " +
                "multi-density line with nozzles that are, at the compounder's precision, the same material.\n\n" +
                "Regenerate it now? Its design opens in a new tab and Compensate starts with the same " +
                "speed and number of densities — you confirm in the dialog, the matching densities are " +
                "merged into one and the freed nozzle can be used to differentiate colors.",
                "Nozzles with the same density", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer == MessageBoxResult.Yes) RegenerateCompFile(cPath);
        }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    /// <summary>A regenerate request waiting for its NC design to finish loading in a tab.</summary>
    private static (string NcPath, double Ips, int Densities, DateTime At)? s_pendingRegenerate;

    /// <summary>
    /// Regenerates an IsoSink file from its NC design. An IsoSink file doesn't record its design, but its name
    /// did until 28/12/2026: "&lt;design&gt; IsoSink|C 0.50ips[ 3noz].flp" next to "&lt;design&gt;.flp". When that file isn't
    /// there (renamed, moved) the design is asked for. The design opens in a tab of its own and,
    /// once loaded, Compensate starts preset to the IsoSink file's speed and density count.
    /// </summary>
    private void RegenerateCompFile(string cPath)
    {
        string folder = Path.GetDirectoryName(cPath) ?? "";
        var m = System.Text.RegularExpressions.Regex.Match(Path.GetFileNameWithoutExtension(cPath),
            @"^(?<base>.+) (?:IsoSink|C) (?<ips>\d+(?:[.,]\d+)?)ips(?: (?<n>[234])noz)?$");
        double ips = _compTargetSpeedIns > 0 ? _compTargetSpeedIns : 0;
        int densities = Nozzles.Count(n => n.DensityGCm3 > 0) is var k && k >= 2 ? Math.Min(k, 4) : 4;
        string? ncPath = null;
        // Current names say the speed and nozzle count but not the design's own speed, so the
        // design is asked for; only the older "<design> IsoSink 0.50ips" names lead to it.
        var parsed = LineFileName.Parse(Path.GetFileNameWithoutExtension(cPath));
        if (parsed.SinkIps is double named) ips = named;
        if (parsed.IsIsoSink) densities = parsed.Nozzles ?? 4;
        if (m.Success)
        {
            if (double.TryParse(m.Groups["ips"].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                ips = v;
            densities = m.Groups["n"].Success ? int.Parse(m.Groups["n"].Value) : 4;
            string guess = Path.Combine(folder, m.Groups["base"].Value + ProjectService.FileExtension);
            if (File.Exists(guess)) ncPath = guess;
        }
        if (ncPath == null)
        {
            MessageBox.Show("The design this IsoSink file was made from was not found next to it.\n\nChoose it.",
                            "Regenerate", MessageBoxButton.OK, MessageBoxImage.Information);
            var dlg = new OpenFileDialog
            {
                Title = "Design (NC) of " + Path.GetFileName(cPath),
                Filter = $"RazorGauge project (*{ProjectService.FileExtension})|*{ProjectService.FileExtension}",
                InitialDirectory = folder,
            };
            if (dlg.ShowDialog() != true) return;
            ncPath = dlg.FileName;
        }

        s_pendingRegenerate = (Path.GetFullPath(ncPath), ips, densities, DateTime.Now);
        OpenInNewTabRequested?.Invoke(this, ncPath);
    }

    /// <summary>Called at the end of every project load: runs a regenerate request waiting for this file.</summary>
    private void RunPendingRegenerate(string loadedPath)
    {
        if (s_pendingRegenerate is not { } r) return;
        // A request that didn't reach its design (load refused, dirty tab kept) must not fire later.
        if ((DateTime.Now - r.At).TotalSeconds > 60) { s_pendingRegenerate = null; return; }
        if (!string.Equals(Path.GetFullPath(loadedPath), r.NcPath, StringComparison.OrdinalIgnoreCase)) return;
        s_pendingRegenerate = null;
        if (_isCompensatedDerivative) return;
        Dispatcher.BeginInvoke(new Action(() => RunCompensate(r.Ips, r.Densities)),
                               System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    private void WarnIfZonesOverlap()
    {
        var zones = NozzleZones.Where(z => z.EndCm > z.StartCm).ToList();
        for (int i = 0; i < zones.Count; i++)
            for (int j = i + 1; j < zones.Count; j++)
            {
                var a = zones[i]; var b = zones[j];
                if (a.StartCm < b.EndCm && b.StartCm < a.EndCm)
                {
                    MessageBox.Show(
                        $"Zone {a.StartCm:0.0}–{a.EndCm:0.0} cm and zone {b.StartCm:0.0}–{b.EndCm:0.0} cm overlap.\n\n" +
                        "A physical stretch of line can only be one material — adjust the boundaries " +
                        "so they don't overlap. Until then, whichever zone the app picks for the shared " +
                        "stretch is arbitrary.",
                        "Overlapping zones", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return; // one warning is enough — fix it and the next edit will re-check
                }
            }
    }

    /// <summary>
    /// The Zones table as the line's full sequence: every real zone in order of position, and every
    /// stretch the zones leave to the base material (M1, from the line start to its end) as a
    /// read-only row in its place. With M1 pinned above the table instead, its longest stretch
    /// (often the middle of the line) appeared nowhere and had to be read from a gap in the numbers.
    /// The real rows are the very NozzleZones objects, so editing one edits the zone.
    /// </summary>
    private void RebuildZoneSequence()
    {
        var real = NozzleZones.OrderBy(z => z.StartCm).ThenBy(z => z.EndCm).ToList();
        var rows = new List<NozzleZoneVm>();
        double lineStart = _segmentNodes.Count > 0 ? _segmentNodes.Min(n => n.X) : 0;
        double lineEnd   = _segmentNodes.Count > 0 ? _segmentNodes.Max(n => n.X)
                         : real.Count > 0 ? real.Max(z => z.EndCm) : 0;
        const double minGapCm = 0.05;
        double cursor = lineStart;
        void Gap(double a, double b)
        {
            if (b - a > minGapCm)
                rows.Add(new NozzleZoneVm(Nozzles) { IsImplicit = true, NozzleIndex = 0, StartCm = a, EndCm = b });
        }
        foreach (var z in real)
        {
            Gap(cursor, z.StartCm);
            rows.Add(z);
            cursor = Math.Max(cursor, z.EndCm);
        }
        Gap(cursor, lineEnd);

        // Unchanged: leave the grid alone (keeps selection and any edit in progress).
        bool same = rows.Count == ZoneSequence.Count && rows.Zip(ZoneSequence).All(p =>
            p.First.IsImplicit ? p.Second.IsImplicit && Math.Abs(p.First.StartCm - p.Second.StartCm) < 1e-9
                                 && Math.Abs(p.First.EndCm - p.Second.EndCm) < 1e-9
                               : ReferenceEquals(p.First, p.Second));
        if (same)
        {
            // Nozzle colour/density may have changed: refresh the cells, not the rows — rebuilding
            // the rows (Items.Refresh) drops the keyboard focus and Del stopped reaching the grid.
            foreach (var r in ZoneSequence) r.NotifyNozzleChanged();
            return;
        }
        var selected = NozzleZonesGrid?.SelectedItem;
        ZoneSequence.Clear();
        foreach (var r in rows) ZoneSequence.Add(r);
        if (selected is NozzleZoneVm { IsImplicit: false } sz && NozzleZonesGrid != null) NozzleZonesGrid.SelectedItem = sz;
    }

    private bool _zoneSequenceQueued;
    /// <summary>Rebuilds the sequence once, after the current edit/commit has finished.</summary>
    private void QueueZoneSequence()
    {
        if (_zoneSequenceQueued) return;
        _zoneSequenceQueued = true;
        Dispatcher.BeginInvoke(new Action(() => { _zoneSequenceQueued = false; RebuildZoneSequence(); }),
                               System.Windows.Threading.DispatcherPriority.Background);
    }

    /// <summary>The base-material rows are derived from the zones around them: not editable.</summary>
    private void NozzleZonesGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
    {
        if (e.Row.Item is NozzleZoneVm { IsImplicit: true }) e.Cancel = true;
    }

    private void NozzleZonesGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || sender is not DataGrid dg) return;
        // A cell being typed into keeps Del for its text
        if (e.OriginalSource is System.Windows.Controls.TextBox) return;
        RemoveSelectedZone();
        e.Handled = true;
    }

    private void RemoveZone_Click(object sender, RoutedEventArgs e) => RemoveSelectedZone();

    /// <summary>Removes the zone selected in the Zones table. An M1 row is not a zone: it is the
    /// base material between zones, so there is nothing to remove — said, not silently ignored.</summary>
    private void RemoveSelectedZone()
    {
        if (NozzleZonesGrid.SelectedItem is not NozzleZoneVm zone)
        {
            UiStatus = "Select a zone in the Zones table first";
            return;
        }
        if (zone.IsImplicit)
        {
            UiStatus = "M1 rows are the base material between zones — remove or move the zones around it";
            return;
        }
        NozzleZones.Remove(zone);
        UpdateNozzleBadge();
        RefreshPlot();
        MarkDirty();
        MaybeApplyZoneDensityChange(forcePrompt: false);
        UiStatus = $"Zone {zone.NozzleLabel} {zone.StartCm:0.0}–{zone.EndCm:0.0} cm removed";
    }

    /// <summary>
    /// Decides whether the current Nozzle Zones imply a real (non-cosmetic) density difference from
    /// the base material, and if so (re-)applies it as a per-slice profile — see <see cref="ApplyZoneDensities"/>.
    /// When <paramref name="forcePrompt"/> is true and a real difference exists, asks once whether to
    /// mass-adjust the affected diameters; otherwise silently reuses the last answer given.
    /// </summary>
    private void MaybeApplyZoneDensityChange(bool forcePrompt)
    {
        // A loaded IsoSink snapshot's segments already carry their own baked materials — they are not
        // zone-derived and must never be cleared or re-solved from the zone grid.
        if (_isCompensatedDerivative) return;

        double baseDensity = Nozzles.Count > 0 ? Nozzles[0].DensityGCm3 : 0;
        if (baseDensity <= 0 || ProjectSegments.Count == 0) return;

        bool anyRealZone = NozzleZones.Any(z => z.EndCm > z.StartCm
            && Math.Abs(z.DensityGCm3 - baseDensity) > DensityMergeThreshold);

        if (!anyRealZone)
        {
            if (_zoneDerivedComp)
            {
                foreach (var seg in ProjectSegments) seg.ClearCompensation();
                _zoneDerivedComp = false;
                UpdateSinkingSpeeds();
                UpdateCompModeUI();
                RefreshPlot();
                MarkDirty();
            }
            return;
        }

        if (forcePrompt)
        {
            var result = MessageBox.Show(
                "One or more zones now use a material density different from the base line (M1).\n\n" +
                "Adjust the diameters in those zones to preserve their current mass?\n\n" +
                "Yes — diameters change so each zone keeps the mass it has now (recommended)\n" +
                "No — keep the drawn diameters; the zone's weight will change instead",
                "Zone density change", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes);
            _lastZoneAdaptChoice = result == MessageBoxResult.Yes;
        }

        ApplyZoneDensities(_lastZoneAdaptChoice);
    }

    /// <summary>
    /// For a just-loaded baked compensated snapshot (segments already have their own real,
    /// per-segment density restored from SegmentMetadata — see <see cref="BuildCompensatedSnapshotProject"/>),
    /// wraps each segment as a trivial one-slice "compensation" so the existing C-mode
    /// rendering/UI (colours, Comp. Sink column, nozzle badge, fork-on-save) treats this file's
    /// own data as authoritative. No physics or zone recompute — the geometry IS the result.
    /// </summary>
    private void BakeLoadedSegmentsAsCompensation()
    {
        foreach (var seg in ProjectSegments)
        {
            if (seg.SpecWeightGCm3 <= 0 || seg.LengthCm <= 0) continue;
            double speed = SinkingSpeedCalc.RigidBodySinkSpeed(_waterIsSalt, _waterTempC,
                new[] { seg.StartDiameterMm, seg.EndDiameterMm },
                new[] { seg.LengthCm / 2.0, seg.LengthCm / 2.0 },
                new[] { seg.SpecWeightGCm3, seg.SpecWeightGCm3 });
            seg.SetCompensation(seg.StartCm,
                new[] { 0.0, seg.LengthCm },
                new[] { seg.StartDiameterMm, seg.EndDiameterMm },
                new[] { seg.SpecWeightGCm3, seg.SpecWeightGCm3 },
                new[] { false, false },
                speed, seg.StartDiameterMm, seg.EndDiameterMm); // exact ends, never extrapolated
        }
    }

    /// <summary>
    /// Builds a per-slice profile straight from the manually-assigned zone densities: outside any zone,
    /// slices keep the base (M1) density and the drawn diameter; inside a zone, slices use that
    /// zone's density, with the diameter mass-conserved from the original taper
    /// (ρ_new·d_new² = ρ_orig·d_orig², same convention as the physics Compensate button) unless
    /// <paramref name="adaptDiameters"/> is false, in which case the drawn diameters are kept as-is.
    ///
    /// A zone sits at its full nominal density end to end — no blending, no ramp — so continuity at
    /// its edge instead comes from also reshaping the segment immediately outside the zone: that
    /// segment's near end (touching the zone) takes the zone's own exact mass-conserving value, its
    /// far end stays exactly as drawn, and it stays a straight line between them. Same technique as
    /// <see cref="LineDesignBuilder.Build"/>'s zone handling for the CLI — "pin the zone edge to a
    /// node, scale every node inside the zone by the same constant factor" — adapted to a live
    /// overlay that must never write into DesignNodes (see the class-level "two independent
    /// compensation systems" note). Two adjacent segments evaluating a shared boundary X resolve to
    /// bit-identical values (same pure computation, same input), so there is no step to approximate
    /// away. Unlike the physics Compensate button, each segment ends up at whatever sink speed its
    /// own materials produce — there is no single shared target.
    /// </summary>
    private void ApplyZoneDensities(bool adaptDiameters)
    {
        double baseDensity = Nozzles.Count > 0 ? Nozzles[0].DensityGCm3 : 0;
        if (baseDensity <= 0) return;

        var validSegs = ProjectSegments.Where(s => s.LengthCm > 0 && s.StartDiameterMm > 0 && s.EndDiameterMm > 0)
                                        .OrderBy(s => s.StartCm).ToList();
        foreach (var s in ProjectSegments.Except(validSegs)) s.ClearCompensation();
        if (validSegs.Count == 0)
        {
            _zoneDerivedComp = false;
            UpdateSinkingSpeeds();
            UpdateCompModeUI();
            RefreshPlot();
            MarkDirty();
            return;
        }

        double lineMinX = validSegs[0].StartCm, lineMaxX = validSegs[^1].EndCm;
        const double eps = 1e-6;

        // A zone within DensityMergeThreshold of the base is the same material for every purpose
        // below — treated as no zone at all, not as a (pointless) near-base scale factor.
        var realZones = NozzleZones
            .Where(z => z.EndCm > z.StartCm && Math.Abs(z.DensityGCm3 - baseDensity) > DensityMergeThreshold)
            .OrderBy(z => z.StartCm).ToList();

        // The density at any exact X — "which zone (if any) contains this point", hard-edged.
        double HardDensity(double x)
        {
            var zone = NozzleZones.FirstOrDefault(z => x >= z.StartCm && x < z.EndCm);
            double r = zone != null ? zone.DensityGCm3 : baseDensity;
            return Math.Abs(r - baseDensity) <= DensityMergeThreshold ? baseDensity : r;
        }

        const double sliceLenCm = 1.0;
        bool anyClampedSlice = false;
        bool conflictAtEdge  = false;

        if (!adaptDiameters)
        {
            // Diameter never depends on density in this mode — nothing to reshape, drawn shape as-is.
            foreach (var seg in validSegs)
            {
                int    n  = Math.Max(1, (int)Math.Ceiling(seg.LengthCm / sliceLenCm));
                double dl = seg.LengthCm / n;
                var xs = new double[n]; var diams = new double[n];
                var dens = new double[n]; var clamped = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    double t = (i + 0.5) / n;
                    xs[i]    = (i + 0.5) * dl;
                    diams[i] = seg.StartDiameterMm + t * (seg.EndDiameterMm - seg.StartDiameterMm);
                    dens[i]  = HardDensity(seg.StartCm + (i + 0.5) * dl);
                }
                double segSpeed = SinkingSpeedCalc.RigidBodySinkSpeed(_waterIsSalt, _waterTempC,
                    diams, Enumerable.Repeat(dl, n).ToArray(), dens);

                // Mass: the drawn taper cut exactly at every zone edge inside it, each piece at its
                // own material — a 1 cm slice straddling an edge would otherwise count whole at one.
                var cuts = new SortedSet<double> { seg.StartCm, seg.EndCm };
                foreach (var z in NozzleZones)
                {
                    if (z.StartCm > seg.StartCm + eps && z.StartCm < seg.EndCm - eps) cuts.Add(z.StartCm);
                    if (z.EndCm   > seg.StartCm + eps && z.EndCm   < seg.EndCm - eps) cuts.Add(z.EndCm);
                }
                double DrawnAt(double x) => seg.StartDiameterMm
                    + (x - seg.StartCm) / seg.LengthCm * (seg.EndDiameterMm - seg.StartDiameterMm);
                var cl = cuts.ToList();
                var pieces = new ProjectSegment.ProducedPiece[cl.Count - 1];
                for (int p = 0; p + 1 < cl.Count; p++)
                    pieces[p] = new ProjectSegment.ProducedPiece(cl[p], cl[p + 1], DrawnAt(cl[p]), DrawnAt(cl[p + 1]),
                        HardDensity((cl[p] + cl[p + 1]) / 2.0));

                seg.SetCompensation(seg.StartCm, xs, diams, dens, clamped, segSpeed,
                    seg.StartDiameterMm, seg.EndDiameterMm, pieces);
            }
        }
        else
        {
            // Mass-preserving scale at one exact X: 1.0 outside every zone; a zone's own factor
            // inside or at the edge of exactly one zone; the average of the two factors where two
            // differently-dense zones share an edge with no base-material gap between them — that
            // single shared node can't hold both exact values, and splitting the difference is
            // gentler for a live preview than LineDesignBuilder's hard refusal for the same case.
            // Core + coating: the section keeps its mass with the core inside, so the factor
            // depends on the drawn diameter (thin sections are mostly core and change less). With
            // no core it reduces exactly to √(ρ_base/ρ_zone).
            double FactorFor(NozzleZoneVm z, double dOrig)
            {
                double rhoZone = Math.Max(z.DensityGCm3, SinkingSpeedCalc.RhoFloor);
                if (LineCore.Current is null || dOrig <= 0) return Math.Sqrt(baseDensity / rhoZone);
                double dNew = LineCore.DiameterForMassPerLength(LineCore.MassPerLengthGPerCm(dOrig, baseDensity), rhoZone);
                return double.IsNaN(dNew) ? Math.Sqrt(baseDensity / rhoZone) : dNew / dOrig;
            }
            double FactorAt(double x)
            {
                var claiming = realZones.Where(z => x >= z.StartCm - eps && x <= z.EndCm + eps).ToList();
                if (claiming.Count == 0) return 1.0;
                double dOrig = OrigDiamAt(x);
                if (claiming.Count == 1) return FactorFor(claiming[0], dOrig);
                if (claiming.Max(z => z.DensityGCm3) - claiming.Min(z => z.DensityGCm3) > DensityMergeThreshold)
                    conflictAtEdge = true;
                return claiming.Average(z => FactorFor(z, dOrig));
            }

            // Drawn diameter at one exact X, interpolated within whichever segment contains it.
            double OrigDiamAt(double x)
            {
                var seg = validSegs.FirstOrDefault(s => x >= s.StartCm - eps && x <= s.EndCm + eps) ?? validSegs[^1];
                double t = seg.LengthCm > eps ? Math.Clamp((x - seg.StartCm) / seg.LengthCm, 0, 1) : 0;
                return seg.StartDiameterMm + t * (seg.EndDiameterMm - seg.StartDiameterMm);
            }

            // Every point the resolved (scaled) diameter is needed at: every segment's own two
            // ends, plus any real zone edge that falls strictly inside the line — even mid-segment,
            // since the same material can start or end anywhere along a taper, not only at a slope
            // change.
            var xs = new SortedSet<double>();
            foreach (var s in validSegs) { xs.Add(s.StartCm); xs.Add(s.EndCm); }
            foreach (var z in realZones)
            {
                if (z.StartCm > lineMinX + eps && z.StartCm < lineMaxX - eps) xs.Add(z.StartCm);
                if (z.EndCm   > lineMinX + eps && z.EndCm   < lineMaxX - eps) xs.Add(z.EndCm);
            }
            var xList = xs.ToList();
            var resolvedDiam = xList.ToDictionary(x => x, x => OrigDiamAt(x) * FactorAt(x));

            foreach (var seg in validSegs)
            {
                var localXs = xList.Where(x => x >= seg.StartCm - eps && x <= seg.EndCm + eps).ToList();
                if (localXs.Count < 2) localXs = new List<double> { seg.StartCm, seg.EndCm };

                var allXs = new List<double>(); var allDiams = new List<double>();
                var allDens = new List<double>(); var allLens = new List<double>(); var allClamped = new List<bool>();
                var produced = new List<ProjectSegment.ProducedPiece>();

                for (int p = 0; p < localXs.Count - 1; p++)
                {
                    double px0 = localXs[p], px1 = localXs[p + 1];
                    double pieceLen = px1 - px0;
                    if (pieceLen <= eps) continue; // a float sliver where a zone edge nearly matches a node

                    double pd0 = resolvedDiam[px0], pd1 = resolvedDiam[px1];
                    double pieceRho = HardDensity((px0 + px1) / 2.0);
                    bool   wasClamped = pieceRho < SinkingSpeedCalc.RhoFloor;
                    if (wasClamped) pieceRho = SinkingSpeedCalc.RhoFloor;
                    // Exactly what is extruded here: straight from pd0 to pd1, at pieceRho
                    produced.Add(new ProjectSegment.ProducedPiece(px0, px1, pd0, pd1, pieceRho));

                    int    n  = Math.Max(1, (int)Math.Ceiling(pieceLen / sliceLenCm));
                    double dl = pieceLen / n;
                    for (int i = 0; i < n; i++)
                    {
                        double t = (i + 0.5) / n;
                        allXs.Add(px0 + t * pieceLen - seg.StartCm);
                        allDiams.Add(pd0 + t * (pd1 - pd0));
                        allDens.Add(pieceRho);
                        allLens.Add(dl);
                        allClamped.Add(wasClamped);
                    }
                }

                var diams = allDiams.ToArray(); var dens = allDens.ToArray();
                var clamped = allClamped.ToArray(); var xsArr = allXs.ToArray(); var lens = allLens.ToArray();
                double segSpeed = SinkingSpeedCalc.RigidBodySinkSpeed(_waterIsSalt, _waterTempC, diams, lens, dens);
                seg.SetCompensation(seg.StartCm, xsArr, diams, dens, clamped, segSpeed,
                    resolvedDiam[seg.StartCm], resolvedDiam[seg.EndCm], produced.ToArray());
                if (seg.HasClampedSlices) anyClampedSlice = true;
            }
        }

        // A zone with its own material is part of the DESIGN, not a compensation: the window stays
        // in NC mode (grids editable, density panel visible) and only the drawn profile shows the
        // real per-slice materials. Saving keeps it in this same NC file — no IsoSink fork.
        _zoneDerivedComp = true;
        UpdateSinkingSpeeds();
        UpdateCompModeUI();
        // The produced masses just changed: totals, AFTMA and the weight chart read them
        RefreshTotals();
        RefreshAfftaBadge();
        RefreshAnalysisPlot();
        RefreshPlot();
        MarkDirty();
        UiStatus = "Zone densities applied — each zone's own sink speed is shown in the segments table."
            + (anyClampedSlice ? " ⚠ A zone's density was below the practical floor (0.88 g/cm³) and was clamped." : string.Empty)
            + (conflictAtEdge ? " ⚠ Two adjacent zones of different density share an edge with no gap — that node was set to the average of both." : string.Empty);
    }

    private void AddNode_Click(object sender, RoutedEventArgs e)
    {
        // Default X = last node position + 100 cm, Y = last node diameter or 1.0 mm
        double newX = DesignNodes.Count > 0
            ? DesignNodes.Max(n => n.PositionCm) + 100.0
            : 0.0;
        double newY = DesignNodes.Count > 0
            ? DesignNodes.OrderByDescending(n => n.PositionCm).First().DiameterMm
            : 1.0;

        PushUndo();
        var node = new DesignNode { PositionCm = Math.Round(newX, 1), DiameterMm = Math.Round(newY, 3) };
        DesignNodes.Add(node);
        SyncListFromDesignNodes();
        RefreshPlot();
        RefreshSegmentTable();
        MarkDirty();

        // Scroll to and begin editing the new row
        NodesDataGrid.ScrollIntoView(node);
        NodesDataGrid.SelectedItem = node;
        NodesDataGrid.CurrentCell  = new DataGridCellInfo(node, NodesDataGrid.Columns[0]);
        NodesDataGrid.BeginEdit();
    }

    // DataGrid event handlers for the editable nodes grid
    private void NodesDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction == DataGridEditAction.Cancel) return;
        PushUndo(); // snapshot taken before the deferred sync applies the edit

        // Editing Position moves a node's X — the key both _nodeLabelOffsets and _segmentMetadata
        // are stored under (see RemapSegmentMetadata's comment). Capture the pre-edit X now, while
        // the binding source still holds it (the deferred read below only sees the new value), so
        // it can be remapped once the edit commits — table edits must reach the chart exactly like
        // a drag on the chart does, in both directions.
        double? oldX = NodesDataGrid.Columns.IndexOf(e.Column) == 0 && e.Row.Item is DesignNode edited
            ? edited.PositionCm
            : null;

        // Defer so DataGrid can commit the edited value before we read it
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (oldX.HasValue && e.Row.Item is DesignNode dn)
            {
                double newX = Math.Round(dn.PositionCm, 1);
                RemapLabelOffset(oldX.Value, newX);
                RemapSegmentMetadata(oldX.Value, newX);
            }
            SyncListFromDesignNodes();
            RefreshPlot();
            RefreshSegmentTable();
        }), System.Windows.Threading.DispatcherPriority.Background);
    }

    private void NodesDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete) return;
        if (NodesDataGrid.SelectedItem is not DesignNode dn) return;
        PushUndo();
        DesignNodes.Remove(dn);
        SyncListFromDesignNodes();
        RefreshPlot();
        RefreshSegmentTable();
        TriggerCompRecompute();
        e.Handled = true;
    }

    private string _totalVolumeText = string.Empty;
    public string TotalVolumeText
    {
        get => _totalVolumeText;
        set { _totalVolumeText = value; OnPropertyChanged(nameof(TotalVolumeText)); }
    }

    // Hover description of the taper character (null hides the tooltip entirely)
    private string? _taperDescription;
    public string? TaperDescription
    {
        get => _taperDescription;
        set { _taperDescription = value; OnPropertyChanged(nameof(TaperDescription)); }
    }

    // True for a normal design (one shared material); false only for a loaded compensated
    // snapshot, whose segments each carry their own baked density (see BuildCompensatedSnapshotProject).
    public bool UseSharedDensity => _useSharedDensity;

    public double SharedDensity
    {
        get => _sharedDensity;
        set
        {
            double previous = _sharedDensity;
            _sharedDensity = value;
            OnPropertyChanged(nameof(SharedDensity));
            // Only the density box reaches this setter. FromWeight/FromSinkSpeed set the field
            // directly because there the density is being solved *from* a target — rescaling the
            // diameters underneath would fight the very thing that was just solved for. Loading a
            // project sets the field directly too.
            MaybeRescaleDiametersForDensityChange(previous, value);
            ApplySharedDensity();
            TriggerCompRecompute();
            MarkDirty();
        }
    }

    // Sticky, like the zone dialog's: asked once per change, remembered for the next one.
    private bool _lastDensityRescaleChoice = true;

    /// <summary>
    /// Changing the line's material and keeping its mass means changing its diameters — the same
    /// identity the whole design rests on, ρ_new·d_new² = ρ_old·d_old², here applied to the line as
    /// a whole rather than inside a zone. Every diameter scales by the one constant
    /// <c>√(ρ_old/ρ_new)</c>, which is exactly what the family generators do, so the mass is held at
    /// every x and not merely on average: denser material, thinner line, same weight.
    ///
    /// Unlike a nozzle zone — a live overlay recomputed on load — this writes into DesignNodes,
    /// because it IS the design. Hence PushUndo, and hence the prompt: it is not reversible by
    /// typing the old number back, since the rescale would then apply a second time.
    ///
    /// The sink speed is not an input here. It is recomputed from the geometry that comes out and
    /// reported, because that is the consequence worth seeing.
    /// </summary>
    private void MaybeRescaleDiametersForDensityChange(double previousDensity, double newDensity)
    {
        if (_isCompensatedDerivative) return;             // baked IsoSink file: its geometry is the answer
        if (previousDensity <= 0 || newDensity <= 0) return;
        if (DesignNodes.Count == 0) return;
        // Core + coating: each section keeps its mass with the core inside, so the factor depends
        // on the diameter (thin sections are mostly core and move less). No core: √(ρ_old/ρ_new).
        double NewDiam(double d)
        {
            if (LineCore.Current is null) return d * Math.Sqrt(previousDensity / newDensity);
            double dn = LineCore.DiameterForMassPerLength(LineCore.MassPerLengthGPerCm(d, previousDensity), newDensity);
            return double.IsNaN(dn) ? d * Math.Sqrt(previousDensity / newDensity) : dn;
        }
        var factors = DesignNodes.Where(n => n.DiameterMm > 0).Select(n => NewDiam(n.DiameterMm) / n.DiameterMm).ToList();
        if (factors.Count == 0) return;
        double fMin = factors.Min(), fMax = factors.Max();
        if (Math.Abs(fMin - 1.0) < 1e-6 && Math.Abs(fMax - 1.0) < 1e-6) return;
        string factorText = fMax - fMin < 5e-5 ? $"×{(fMin + fMax) / 2:0.0000}" : $"×{fMin:0.0000}–{fMax:0.0000}";

        double speedBefore = CurrentWholeLineSinkSpeedIns();

        var answer = MessageBox.Show(
            $"Material density {previousDensity:0.00} → {newDensity:0.00} g/cm³.\n\n" +
            $"Adjust every diameter by {factorText} so the line keeps the mass it has now?\n\n" +
            "Yes — diameters change, weight stays (recommended)\n" +
            "No — keep the drawn diameters; the line's weight changes instead",
            "Material density change", MessageBoxButton.YesNo, MessageBoxImage.Question,
            _lastDensityRescaleChoice ? MessageBoxResult.Yes : MessageBoxResult.No);

        _lastDensityRescaleChoice = answer == MessageBoxResult.Yes;
        if (!_lastDensityRescaleChoice) return;

        PushUndo();
        foreach (var node in DesignNodes)
            node.DiameterMm = Math.Round(NewDiam(node.DiameterMm), 4);

        SyncListFromDesignNodes();
        RefreshSegmentTable();
        RefreshPlot();

        // ApplySharedDensity, which the caller runs next, pushes the new density into the segments
        // the table just rebuilt; only then is the speed the new geometry's own.
        Dispatcher.InvokeAsync(() =>
        {
            double speedAfter = CurrentWholeLineSinkSpeedIns();
            UiStatus = $"ρ {previousDensity:0.00} → {newDensity:0.00} g/cm³ · diameters {factorText}" +
                       $" · mass held · sink {FormatIns(speedBefore)} → {FormatIns(speedAfter)}";
        });
    }

    /// <summary>The whole line as one rigid body — its sections are joined and share one
    /// equilibrium speed, so this is not the average of the per-segment isolated figures.</summary>
    private double CurrentWholeLineSinkSpeedIns()
    {
        var diams = new List<double>();
        var lens  = new List<double>();
        var dens  = new List<double>();
        foreach (var seg in ProjectSegments.OrderBy(s => s.StartCm))
        {
            if (seg.LengthCm <= 0 || seg.SpecWeightGCm3 <= 0) continue;
            int n = Math.Max(1, (int)Math.Ceiling(seg.LengthCm));
            double dl = seg.LengthCm / n;
            for (int i = 0; i < n; i++)
            {
                double t = (i + 0.5) / n;
                diams.Add(seg.StartDiameterMm + t * (seg.EndDiameterMm - seg.StartDiameterMm));
                lens.Add(dl);
                dens.Add(seg.SpecWeightGCm3);
            }
        }
        if (diams.Count == 0) return double.NaN;
        double v = SinkingSpeedCalc.RigidBodySinkSpeed(_waterIsSalt, _waterTempC, diams, lens, dens);
        return double.IsNaN(v) || v <= 0 ? double.NaN : v * 39.3701;
    }

    private static string FormatIns(double ins)
        => double.IsNaN(ins) ? "floating" : $"{ins:0.00} ips";

    private void ApplySharedDensity()
    {
        foreach (var seg in ProjectSegments)
            seg.SpecWeightGCm3 = _sharedDensity;
        RefreshTotals();
        UpdateSinkingSpeeds();
        // Mirror the desired/measured density onto M1 immediately, even before compensation
        // is run — a mono-material line has nothing to compute, M1 IS the material.
        if (!_inCompMode && Nozzles.Count > 0)
        {
            Nozzles[0].DensityGCm3 = _sharedDensity;
            UpdateNozzleBadge();
        }
    }

    private void FromWeight_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectSegments.Count == 0)
        {
            UiStatus = "No segments yet — add design nodes first";
            return;
        }

        // Design: the result is the compound for the chosen core, V from the nodes. The measured
        // (existing) line has its own From weight in the scan view — see MainWindow.ExistingLine.
        var ordered = ProjectSegments.OrderBy(s => s.StartCm).ToList();
        var dlg = new WeightToDensityDialog(ordered, Array.Empty<(double, double)>(), existingLine: false)
            { Owner = Window.GetWindow(this) };
        try
        {
            if (dlg.ShowDialog() != true) return;
        }
        finally { dlg.Close(); }

        double density = dlg.ResultDensity;

        // Always apply as uniform material density (single ρ along the entire line)
        _sharedDensity = density;
        OnPropertyChanged(nameof(SharedDensity));
        SpWeightColumn.IsReadOnly = true;
        ApplySharedDensity();
        TriggerCompRecompute();
        MarkDirty();
        UiStatus = LineCore.Current is null
            ? $"Density set to {density:0.00} g/cm³ from measured weight (no core: m / V)"
            : $"Compound density set to {density:0.00} g/cm³ from measured weight (core subtracted)";
    }

    private void FromSinkSpeed_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectSegments.Count == 0)
        {
            UiStatus = "No segments yet — add design nodes first";
            return;
        }

        var ordered = ProjectSegments.OrderBy(s => s.StartCm).ToList();
        var dlg = new SinkSpeedToDensityDialog(ordered, _waterIsSalt, _waterTempC) { Owner = Window.GetWindow(this) };
        try
        {
            if (dlg.ShowDialog() != true) return;
        }
        finally { dlg.Close(); }

        double density = dlg.ResultDensity;
        _sharedDensity = density;
        OnPropertyChanged(nameof(SharedDensity));
        SpWeightColumn.IsReadOnly = true;
        ApplySharedDensity();
        TriggerCompRecompute();
        MarkDirty();
        UiStatus = $"Material density set to {density:0.00} g/cm³ from target sink speed";
    }

    // ── Water / sinking speed ────────────────────────────────────────────────

    public bool WaterIsSalt
    {
        get => _waterIsSalt;
        set
        {
            _waterIsSalt = value;
            OnPropertyChanged(nameof(WaterIsSalt));
            OnWaterChanged();
        }
    }

    public double WaterTempC
    {
        get => _waterTempC;
        set
        {
            double clamped = Math.Clamp(value, 0.0, 40.0);
            if (clamped != value)
                UiStatus = $"Temperature clamped to {clamped:0.#}°C (valid range 0–40°C)";
            _waterTempC = clamped;
            OnPropertyChanged(nameof(WaterTempC));
            OnWaterChanged();
        }
    }

    // The binding commits on LostFocus, but clicking the chart or the table doesn't move keyboard
    // focus in WPF — without Enter the typed temperature never reached the calculation.
    private void WaterTempBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box) return;
        box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        box.SelectAll();
        e.Handled = true;
    }

    private void OnWaterChanged()
    {
        if (_measuredLine is { HasDensity: true }) RefreshMeasuredLine();   // existing line: same water
        // A zone-derived or baked-C segment carries a rigid-body speed solved once, for the water
        // in force at that moment — UpdateSinkingSpeeds only reads it back. Re-solve it for the new
        // water first, or those sections keep showing the old speed.
        if (_zoneDerivedComp && !_isCompensatedDerivative)
        {
            ApplyZoneDensities(_lastZoneAdaptChoice); // also updates speeds, plot and dirty flag
            return;
        }
        if (_zoneDerivedComp && _isCompensatedDerivative)
        {
            BakeLoadedSegmentsAsCompensation();
            // An IsoSink file's table shows grouped rows built apart from ProjectSegments, each with its
            // own speed solved at build time — rebuild them or the table keeps the old water's.
            RefreshDisplaySegments();
        }

        UpdateSinkingSpeeds();
        // The Sink column and the Sink Map now read the very same numbers (see
        // UpdateSinkingSpeeds) — leaving the map uncoloured with the old water's speeds while
        // the table already shows the new ones would be a visible, self-contradicting split.
        if (_showSinkSpeedMap) RefreshPlot();
        MarkDirty();
    }

    private void UpdateSinkingSpeeds()
    {
        bool anyComputed = false;
        bool anySinking  = false;
        double fastestIns = 0.0;

        foreach (var seg in ProjectSegments)
        {
            if (seg.SpecWeightGCm3 <= 0)
            {
                seg.SinkSpeedMs      = double.NaN;
                seg.SinkSpeedStartMs = double.NaN;
                seg.SinkSpeedEndMs   = double.NaN;
                continue;
            }

            // With zone materials active the drawn taper and the shared density no longer describe
            // this section — it's a real, physically joined piece with its own per-slice materials,
            // so its true speed is the rigid-body one already solved by ApplyZoneDensities, not the
            // local per-point model below.
            if (_zoneDerivedComp && !_isCompensatedDerivative && seg.HasCompensation)
            {
                seg.SinkSpeedMs      = Math.Max(0, seg.CompensatedTargetSpeedMs);
                seg.SinkSpeedStartMs = double.NaN;
                seg.SinkSpeedEndMs   = double.NaN;
            }
            else
            {
                // Local (isolated-cylinder) model — the same one the chart's Sink Map colours by —
                // evaluated at this segment's own Start/End diameter. A whole-segment "rigid body"
                // average would hide exactly the taper-driven variation the map makes visible.
                seg.SinkSpeedMs      = double.NaN;
                seg.SinkSpeedStartMs = Math.Max(0, SinkingSpeedCalc.CylinderSinkSpeed(
                    _waterIsSalt, _waterTempC, seg.StartDiameterMm, seg.SpecWeightGCm3));
                seg.SinkSpeedEndMs   = Math.Max(0, SinkingSpeedCalc.CylinderSinkSpeed(
                    _waterIsSalt, _waterTempC, seg.EndDiameterMm, seg.SpecWeightGCm3));
            }

            anyComputed = true;
            double repSpeed = !double.IsNaN(seg.SinkSpeedStartMs)
                ? Math.Max(seg.SinkSpeedStartMs, seg.SinkSpeedEndMs)
                : seg.SinkSpeedMs;
            if (!double.IsNaN(repSpeed) && repSpeed > 0)
            {
                anySinking = true;
                fastestIns = Math.Max(fastestIns, repSpeed * 39.3701);
            }
        }

        // Auto-sync the line type to the physics — only when at least one segment has a density
        // set (don't override the choice when nothing is computed). The fastest section decides:
        // a line with one sinking section is not a floating line, which is also why a sink tip
        // reads as sinking here while the per-section column keeps showing the sections apart.
        if (anyComputed)
        {
            var solved = anySinking
                ? SinkingSpeedCalc.ClassifyIns(fastestIns)
                : LineDensityClass.Floating;
            if (_lineType != solved)
            {
                _lineType = solved;
                OnPropertyChanged(nameof(LineType));
                OnPropertyChanged(nameof(IsFloatingType));
                OnPropertyChanged(nameof(IsNeutralType));
                OnPropertyChanged(nameof(IsSinkingType));
                OnPropertyChanged(nameof(IsSinking));
                UpdateLineTypeUI();
                MarkDirty();
            }
        }

        // NC min/max sink speeds — the achievable range offered by the Compensate dialog. Pulls
        // in both local extremes (Start and End) of every uniform-density segment, not just one
        // number per segment, so a taper's own internal spread is part of the range too.
        var validSpeeds = new List<double>();
        foreach (var s in ProjectSegments)
        {
            if (s.SpecWeightGCm3 <= 0) continue;
            if (!double.IsNaN(s.SinkSpeedStartMs))
            {
                if (s.SinkSpeedStartMs > 0) validSpeeds.Add(s.SinkSpeedStartMs);
                if (s.SinkSpeedEndMs   > 0) validSpeeds.Add(s.SinkSpeedEndMs);
            }
            else if (!double.IsNaN(s.SinkSpeedMs) && s.SinkSpeedMs > 0)
            {
                validSpeeds.Add(s.SinkSpeedMs);
            }
        }
        if (validSpeeds.Count > 0)
        {
            _compMinSpeedMs = validSpeeds.Min();
            _compMaxSpeedMs = validSpeeds.Max();
        }
    }

    /// <summary>
    /// Re-applies the zone materials after something that changes the underlying geometry or the
    /// base density. There is no live physics compensation to refresh any more — pressing
    /// "Compensate" writes an IsoSink file and leaves this design in pure NC state — so the only
    /// derived profile a normal design can carry is the zone-material one.
    /// </summary>
    private void TriggerCompRecompute()
    {
        if (_isCompensatedDerivative) return; // a loaded IsoSink snapshot is frozen — its geometry IS the result
        if (_zoneDerivedComp) MaybeApplyZoneDensityChange(forcePrompt: false);
    }

    /// <summary>
    /// The density that gives a section its present mass on the drawn diameters. With adapted zones that
    /// is the base material (they hold M1's mass by construction); with zones on diameters kept as drawn
    /// — a prototype — it is the zones' own, volume-weighted when an edge falls inside the section.
    /// </summary>
    private double CompSourceDensity(ProjectSegment seg)
    {
        if (_lastZoneAdaptChoice || seg.ProducedPieces is not { Count: > 0 } pieces) return seg.SpecWeightGCm3;
        double vol = 0, sum = 0;
        foreach (var p in pieces)
        {
            double v = (p.StartDiamMm * p.StartDiamMm + p.StartDiamMm * p.EndDiamMm + p.EndDiamMm * p.EndDiamMm) * (p.EndCm - p.StartCm);
            vol += v; sum += v * p.DensityGCm3;
        }
        return vol > 0 ? sum / vol : seg.SpecWeightGCm3;
    }

    /// <summary>
    /// Solves the mass-preserving per-slice compensation for <paramref name="targetSpeedMs"/> and
    /// stores it on the segments. Pure computation: it does not switch the window into any kind of
    /// "compensated view" — the caller either saves the result to an IsoSink file and then clears it, or
    /// (legacy recipe files) is loading an IsoSink file that owns this state permanently.
    /// </summary>
    private (int Count, bool AnyClamped) ComputeCompensationSlices(double targetSpeedMs)
    {
        bool anyClampedSlice = false;
        foreach (var seg in ProjectSegments)
        {
            if (seg.SpecWeightGCm3 <= 0 || seg.LengthCm <= 0)
            {
                seg.ClearCompensation();
                continue;
            }

            var (sliceXs, sliceDiams, sliceDens, clamped) = SinkingSpeedCalc.CompensateProfile(
                _waterIsSalt, _waterTempC,
                seg.StartDiameterMm, seg.EndDiameterMm,
                seg.LengthCm,
                CompSourceDensity(seg),
                targetSpeedMs);

            seg.SetCompensation(seg.StartCm, sliceXs, sliceDiams, sliceDens, clamped, targetSpeedMs);
            if (seg.HasClampedSlices) anyClampedSlice = true;
        }
        return (ProjectSegments.Count(s => s.HasCompensation), anyClampedSlice);
    }

    /// <summary>
    /// The continuous solve above is the theoretically ideal profile — a different density on
    /// every ~1cm slice — but a real line can only be extruded from a handful of actual materials
    /// (the same ≤4 nozzles already shown in the Materials legend). This constrains it to that
    /// reality WITHOUT ever touching the diameter: quantizes the continuous density curve down to
    /// at most 4 real values and assigns each slice its nearest one, leaving that slice's diameter
    /// exactly as the ideal continuous solve produced it. An earlier version instead corrected
    /// diameter per slice by mass-conservation (ρ_new·d_new² = ρ_ideal·d_ideal², as still used for
    /// hand-assigned zones in <see cref="ApplyZoneDensities"/>) — but because the *assignment* jumps
    /// discretely at a material boundary while idealDens is continuous, that correction produced a
    /// visible diameter step exactly where two materials meet. Leaving diameter untouched removes
    /// that step everywhere, at the cost of a larger, uncorrected achieved-speed error per slice —
    /// an explicit tradeoff: a real, deliverable taper with imperfect sink speed beats a
    /// theoretically ideal speed with a manufacturing-breaking diameter discontinuity.
    /// </summary>
    private (bool anyAtFloor, double worstSpeedErrIns) QuantizeCompensationToRealMaterials(
        double targetSpeedMs, int nozzleCount)
    {
        var compSegs = ProjectSegments.Where(s => s.HasCompensation).OrderBy(s => s.StartCm).ToList();
        _compMaterialDensities = null;
        if (compSegs.Count == 0) return (false, 0.0);

        // Diameter is left exactly as the ideal continuous solve gave it — no mass-conserving
        // correction for the assigned material. That correction is what caused a real, measured
        // diameter jump wherever the assigned material changes (idealDens is continuous, but the
        // nearest-cluster assignment isn't, so ρ_new·d_new²=ρ_ideal·d_ideal² applied slice-by-slice
        // snaps to a different value on each side of the boundary). Leaving diameter untouched
        // keeps it perfectly smooth everywhere — the tradeoff, confirmed acceptable, is that a
        // slice's achieved speed only approximates the target when its assigned material isn't
        // exactly the one the physics wanted there.
        var diams = compSegs.Select(s => s.CompSliceDiamsMm.ToArray()).ToList();
        var dens  = QuantizeSliceDensities(
            compSegs.Select(s => new CompSliceRun(s.StartCm, s.EndCm, s.CompSliceXsCm, s.CompSliceDensities)).ToList(),
            nozzleCount, _compColorAt, Nozzles[0].ColorHex, out var materials, out var compounds);
        if (materials.Length == 0) return (false, 0.0);
        _compMaterialDensities = materials;
        _compCompounds         = compounds;

        bool   anyAtFloor      = false;
        double worstSpeedErrMs = 0.0;
        for (int k = 0; k < compSegs.Count; k++)
        {
            var seg     = compSegs[k];
            var clamped = new bool[dens[k].Length];
            double achievedSum = 0.0; int achievedCount = 0;

            for (int i = 0; i < dens[k].Length; i++)
            {
                clamped[i] = dens[k][i] <= SinkingSpeedCalc.RhoFloor + 1e-6
                          || dens[k][i] >= SinkingSpeedCalc.RhoCeiling - 1e-6;
                if (clamped[i]) anyAtFloor = true;

                double achieved = SinkingSpeedCalc.CylinderSinkSpeed(_waterIsSalt, _waterTempC, diams[k][i], dens[k][i]);
                if (!double.IsNaN(achieved))
                {
                    worstSpeedErrMs = Math.Max(worstSpeedErrMs, Math.Abs(achieved - targetSpeedMs));
                    achievedSum += achieved; achievedCount++;
                }
            }
            // Store this segment's own average ACHIEVED speed (not the nominal target) — the Sink
            // column and PDF read this per segment, and it's now an approximation, not exact.
            double segAchieved = achievedCount > 0 ? achievedSum / achievedCount : targetSpeedMs;
            seg.SetCompensation(seg.CompStartCm, seg.CompSliceXsCm, diams[k], dens[k], clamped, segAchieved);
        }
        return (anyAtFloor, worstSpeedErrMs * 39.3701);
    }

    /// <summary>
    /// Length of the passage from one nozzle to the next, in cm. An extruder can't switch material
    /// at a point — one nozzle closes while the other opens — so the IsoSink file says so: across this
    /// band the density goes linearly from one material to the other.
    /// </summary>
    private const double NozzleTransitionCm = 30.0;

    /// <summary>
    /// Replaces each hard material change with a linear density ramp <see cref="NozzleTransitionCm"/>
    /// long, centred on the change. A ramp takes at most half of either neighbouring material run,
    /// so even a run shorter than the band keeps some pure material in its middle and two ramps
    /// never overlap. Only density changes — diameter stays the continuous solve, so no step
    /// appears; the ramp's sink speed lies between its two materials'.
    /// </summary>
    /// <summary>One segment's ideal slices: slice centres are offsets from <c>StartCm</c>.</summary>
    private sealed record CompSliceRun(double StartCm, double EndCm, double[] XsCm, double[] Densities);

    /// <summary>
    /// The quantisation step of the Compensate pass, pure: the continuous ideal densities reduced
    /// to <paramref name="nozzleCount"/> real materials (k-means), each slice given its nearest one,
    /// then a 30 cm ramp at every change. Shared by the real C-file write and by the Compensate
    /// dialog's preview, so the preview's errors are those of the file that would be written.
    /// </summary>
    private static List<double[]> QuantizeSliceDensities(List<CompSliceRun> runs, int nozzleCount,
        Func<double, string>? colorAt, string baseHex, out double[] materials, out CompCompound[] compounds)
    {
        // Nozzle densities are specified to the compounder at 2 decimals (g/cm³): round the k-means
        // centres here, so the slices, the file, the legend and the dialog's error preview all use
        // the density that will really be extruded. Two centres closer than 0.01 merge into one.
        double[] qDens = Quantize1D(runs.SelectMany(r => r.Densities), Math.Clamp(nozzleCount, 1, 4))
                         .Select(d => Math.Round(d, 2)).Distinct().ToArray();
        if (qDens.Length == 0)
        {
            materials = Array.Empty<double>(); compounds = Array.Empty<CompCompound>();
            return new List<double[]>();
        }

        var dens = runs.Select(r => r.Densities
                         .Select(d => qDens.MinBy(c => Math.Abs(c - d))).ToArray()).ToList();
        materials = dens.SelectMany(d => d).Distinct().OrderBy(d => d).ToArray();
        compounds = CompoundsOf(runs, dens, colorAt, baseHex);
        ApplyNozzleTransitions(runs, dens);
        return dens;
    }

    /// <summary>One nozzle of an IsoSink file: a material (density) in one pigment.</summary>
    private sealed record CompCompound(double Rho, string Hex);

    /// <summary>
    /// The nozzles an IsoSink line needs: every distinct (material, colour) pair along it, the colour
    /// coming from the NC design's colour zones (<paramref name="colorAt"/>; null = one colour).
    /// A colour zone lying on one material costs one nozzle, one crossing two materials costs two.
    /// Order: the base colour's materials by density (M1 = the lightest — the base wherever no zone
    /// covers), then the coloured ones in order of first appearance along the line.
    /// </summary>
    private static CompCompound[] CompoundsOf(List<CompSliceRun> runs, List<double[]> pureDens,
                                              Func<double, string>? colorAt, string baseHex)
    {
        var seen = new List<(CompCompound C, double FirstX)>();
        for (int k = 0; k < runs.Count; k++)
            for (int i = 0; i < pureDens[k].Length; i++)
            {
                double x = runs[k].StartCm + runs[k].XsCm[i];
                var c = new CompCompound(pureDens[k][i], colorAt?.Invoke(x) ?? baseHex);
                if (!seen.Any(s => SameCompound(s.C, c))) seen.Add((c, x));
            }
        bool IsBase(CompCompound c) => string.Equals(c.Hex, baseHex, StringComparison.OrdinalIgnoreCase);
        return seen.Where(s => IsBase(s.C)).OrderBy(s => s.C.Rho)
                   .Concat(seen.Where(s => !IsBase(s.C)).OrderBy(s => s.FirstX))
                   .Select(s => s.C).ToArray();
    }

    private static bool SameCompound(CompCompound a, CompCompound b) =>
        Math.Abs(a.Rho - b.Rho) < 1e-9 && string.Equals(a.Hex, b.Hex, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The NC design's colour zones as a colour-at-X function (the zone nozzle's own pigment, M1's
    /// elsewhere), or null when the design has none. Only colour matters here: a zone's own density
    /// never reaches an IsoSink file (the physics re-solves the whole line).
    /// </summary>
    private Func<double, string>? NcColorAt()
    {
        string baseHex = Nozzles[0].ColorHex;
        var spans = NozzleZones
            .Where(z => z.EndCm > z.StartCm && z.NozzleIndex > 0 && z.NozzleIndex < Nozzles.Count
                        && !string.Equals(Nozzles[z.NozzleIndex].ColorHex, baseHex, StringComparison.OrdinalIgnoreCase))
            .Select(z => (z.StartCm, z.EndCm, Hex: Nozzles[z.NozzleIndex].ColorHex))
            .ToList();
        if (spans.Count == 0) return null;
        return x => spans.FirstOrDefault(s => x >= s.StartCm && x < s.EndCm).Hex ?? baseHex;
    }

    /// <summary>
    /// For the Compensate dialog: the speed deviation an IsoSink file at <paramref name="targetSpeedMs"/>
    /// would have with 2, 3 and 4 densities (index 0 = 2), and how many nozzles that line needs
    /// once the NC colour zones are kept (&gt; 4 = the colours don't fit). Solved on local copies —
    /// the design's segments are not touched.
    /// </summary>
    private (double WorstIns, double MeanIns, int Nozzles, double[] Densities)[] PreviewCompensationErrors(double targetSpeedMs)
    {
        var colorAt = NcColorAt();
        string baseHex = Nozzles[0].ColorHex;
        var runs  = new List<CompSliceRun>();
        var diams = new List<double[]>();
        foreach (var seg in ProjectSegments.OrderBy(s => s.StartCm))
        {
            if (seg.SpecWeightGCm3 <= 0 || seg.LengthCm <= 0) continue;
            var (xs, d, rho, _) = SinkingSpeedCalc.CompensateProfile(
                _waterIsSalt, _waterTempC, seg.StartDiameterMm, seg.EndDiameterMm,
                seg.LengthCm, CompSourceDensity(seg), targetSpeedMs);
            if (xs.Length == 0) continue;
            runs.Add(new CompSliceRun(seg.StartCm, seg.EndCm, xs, rho));
            diams.Add(d);
        }

        var result = new (double, double, int, double[])[3];
        for (int n = 2; n <= 4; n++)
        {
            var dens = QuantizeSliceDensities(runs, n, colorAt, baseHex, out var materials, out var compounds);
            double worst = 0, sum = 0; int count = 0;
            for (int k = 0; k < dens.Count; k++)
                for (int i = 0; i < dens[k].Length; i++)
                {
                    double v = SinkingSpeedCalc.CylinderSinkSpeed(_waterIsSalt, _waterTempC, diams[k][i], dens[k][i]);
                    if (double.IsNaN(v)) continue;
                    double err = Math.Abs(v - targetSpeedMs);
                    worst = Math.Max(worst, err); sum += err; count++;
                }
            result[n - 2] = (worst * 39.3701, count > 0 ? sum / count * 39.3701 : 0, compounds.Length, materials);
        }
        return result;
    }

    private static void ApplyNozzleTransitions(List<CompSliceRun> runs, List<double[]> dens)
    {
        var flat = new List<(int K, int I, double X)>();
        for (int k = 0; k < runs.Count; k++)
            for (int i = 0; i < dens[k].Length; i++)
                flat.Add((k, i, runs[k].StartCm + runs[k].XsCm[i]));
        flat = flat.OrderBy(f => f.X).ToList();
        if (flat.Count < 2) return;

        double Rho(int f) => dens[flat[f].K][flat[f].I];

        // Material changes: boundary X (midpoint between the two slice centres) and the two materials
        var changes = new List<(double X, double Left, double Right)>();
        for (int f = 0; f + 1 < flat.Count; f++)
            if (Math.Abs(Rho(f + 1) - Rho(f)) > 1e-9)
                changes.Add(((flat[f].X + flat[f + 1].X) / 2.0, Rho(f), Rho(f + 1)));
        if (changes.Count == 0) return;

        double lineStart = runs.Min(s => s.StartCm), lineEnd = runs.Max(s => s.EndCm);
        var ramps = new List<(double A, double B, double Left, double Right)>();
        for (int c = 0; c < changes.Count; c++)
        {
            double runLeft  = changes[c].X - (c > 0 ? changes[c - 1].X : lineStart);
            double runRight = (c + 1 < changes.Count ? changes[c + 1].X : lineEnd) - changes[c].X;
            double hl = Math.Min(NozzleTransitionCm / 2.0, runLeft  / 2.0);
            double hr = Math.Min(NozzleTransitionCm / 2.0, runRight / 2.0);
            ramps.Add((changes[c].X - hl, changes[c].X + hr, changes[c].Left, changes[c].Right));
        }

        foreach (var (k, i, x) in flat)
            foreach (var r in ramps)
                if (x > r.A && x < r.B)
                {
                    dens[k][i] = r.Left + (r.Right - r.Left) * (x - r.A) / (r.B - r.A);
                    break;
                }
    }

    /// <summary>
    /// Legacy path only: a pre-snapshot IsoSink file stored a target speed instead of its own geometry,
    /// so opening it has to re-run the solve and then stay in compensated view.
    /// </summary>
    private void ComputeCompensationForLegacyFile()
    {
        UpdateSinkingSpeeds(); // also updates _compMinSpeedMs / _compMaxSpeedMs
        if (_compMaxSpeedMs <= 0) return;

        if (_compTargetSpeedMs <= 0) _compTargetSpeedMs = _compMaxSpeedMs;
        _compTargetSpeedMs  = Math.Clamp(_compTargetSpeedMs, _compMinSpeedMs, _compMaxSpeedMs);
        _compTargetSpeedIns = _compTargetSpeedMs * 39.3701;
        ComputeCompensationSlices(_compTargetSpeedMs);
    }

    /// <summary>
    /// After computing a compensated profile, auto-populate nozzle M1–M4 with the real materials
    /// actually baked into the segments, so the manufacturer sees exactly what's used — never a
    /// re-quantized approximation of it, which could legitimately show fewer materials in the
    /// legend than the geometry really uses (see QuantizeCompensationToRealMaterials, the only
    /// place that decides how many/which materials exist; called right before this by
    /// WriteCompensatedFile, so CompSliceDensities is already the final, real, ≤4-value set here).
    /// Every nozzle gets the line's own colour (see below); labels are auto-generated from the density.
    /// </summary>
    private void SyncNozzleDensitiesFromComp()
    {
        var compSegs = ProjectSegments.Where(s => s.HasCompensation).ToList();
        if (compSegs.Count == 0) return;

        // The real materials — never the ramp densities between them (a 30 cm transition holds a
        // different density every cm). Set by QuantizeCompensationToRealMaterials while an IsoSink file
        // is being written; any other caller has no ramps, so its distinct densities are the materials.
        double[] qDens = (_compMaterialDensities ?? compSegs.SelectMany(s => s.CompSliceDensities).Distinct().ToArray())
            .Where(d => d > 0).OrderBy(d => d).ToArray();
        if (qDens.Length == 0) return;

        // Save current NC state before overwriting with comp-derived values.
        // Skip slots whose label already starts with "ρ " — those are comp-derived and
        // must not be saved as NC state (avoids loading a C-saved file and poisoning the snapshot).
        for (int i = 0; i < 4; i++)
        {
            if (!Nozzles[i].Label.StartsWith("ρ ") && Nozzles[i].Label != "N/A")
            {
                _ncNozzleColors[i] = Nozzles[i].ColorHex;
                _ncNozzleLabels[i] = Nozzles[i].Label;
            }
        }
        _ncNozzleSnapshotTaken = true;

        // One pigment for every nozzle: the line's own colour (the NC design's M1, snapshotted
        // just above). Four nozzles spent on four densities leave none for a colour change — "4
        // ugelli = 4 densità ⇒ colore unico". The old blue→red density gradient painted a
        // single-colour line as four colours that exist nowhere; the design sheet now tells
        // nozzles apart by pattern (NozzlePattern), never by colour.
        // Fewer densities than nozzles leaves room for colour: then each nozzle is one (material,
        // colour) pair, set by QuantizeCompensationToRealMaterials (CompoundsOf) — several nozzles
        // may share a density, told apart by pigment.
        string lineColor = _ncNozzleColors[0];
        var compounds = _compCompounds is { Length: > 0 and <= 4 } cc ? cc
                      : qDens.Select(d => new CompCompound(d, lineColor)).ToArray();
        qDens = compounds.Select(c => c.Rho).ToArray();

        for (int i = 0; i < qDens.Length && i < 4; i++)
        {
            Nozzles[i].ColorHex    = compounds[i].Hex;
            // Never re-rounded here: the slices carry these exact values, and an exact match is how
            // a material is told from a transition ramp (ChartGeometry.TransitionTest). They are
            // already at 2 decimals — QuantizeSliceDensities rounds the k-means centres at the source.
            Nozzles[i].DensityGCm3 = qDens[i];
            if (string.IsNullOrWhiteSpace(Nozzles[i].Label) || Nozzles[i].Label.StartsWith("ρ ")
                || Nozzles[i].Label == "N/A")
                Nozzles[i].Label = $"ρ {qDens[i]:0.00}";
        }
        // Clear unused nozzle slot densities (keep colours and custom labels)
        for (int i = qDens.Length; i < 4; i++)
        {
            Nozzles[i].DensityGCm3 = 0;
            if (Nozzles[i].Label.StartsWith("ρ ") || Nozzles[i].Label == "N/A")
                Nozzles[i].Label = string.Empty;
        }
        NozzleDefsGrid?.Items.Refresh();
        UpdateNozzleBadge();
        MarkDirty();
    }

    private void UpdateCompModeUI()
    {
        if (!IsLoaded) return;
        bool hasComp = ProjectSegments.Any(s => s.HasCompensation);
        bool c       = _inCompMode && hasComp;

        // "Compensate" always writes a fresh IsoSink file — there is no in-window IsoSink state to recompute
        CompensateBtn.Content = "⚖ Compensate…";
        // A compensated snapshot file can't be compensated again — edit the original design instead
        CompensateBtn.IsEnabled = !_isCompensatedDerivative;
        CompensateBtn.ToolTip = _isCompensatedDerivative
            ? "This file is already an IsoSink line — edit the original design instead"
            : "Solve the IsoSink (compensated) profile for a uniform sink speed and write it to its own separate file — this design is left untouched";
        NcDensityPanel.IsEnabled = !_isCompensatedDerivative;

        // Sink Map applies to both NC and C — a compensated profile should show as one uniform
        // colour (see RenderCompSinkSpeedMap); any variation is a real sign a slice fell short of
        // the target (e.g. clamped at RhoFloor), so it stays available as a sanity check.
        NcDensityPanel.Visibility     = c ? Visibility.Collapsed : Visibility.Visible;

        // Nozzle densities: a zone-derived profile already has real, user-authored materials in
        // Nozzles/NozzleZones — leave them untouched. Only the physics (target-speed) path invents
        // materials from the density gradient and needs to sync/restore them here.
        if (!_zoneDerivedComp)
        {
            if (c)
                SyncNozzleDensitiesFromComp();
            else
            {
                // Restore NC nozzle colors and labels saved before the last comp sync.
                // M1 always carries the single shared density. A slot a real zone points to holds
                // its own genuine material (colour + density, already correctly loaded/edited) and
                // must never be touched here — this snapshot only ever captured a *physics-comp*
                // overwrite, never a real zone's data, so restoring it into a zone slot would
                // silently clobber the user's own material with the base density/default colour.
                double ncDens = _sharedDensity > 0 ? _sharedDensity : 0;
                Nozzles[0].DensityGCm3 = ncDens;
                if (_ncNozzleSnapshotTaken)
                {
                    var usedByZone = new HashSet<int>(NozzleZones.Select(z => z.NozzleIndex));
                    for (int i = 0; i < 4; i++)
                    {
                        if (i > 0 && usedByZone.Contains(i)) continue;
                        Nozzles[i].ColorHex = _ncNozzleColors[i];
                        Nozzles[i].Label    = _ncNozzleLabels[i];
                        if (i > 0) Nozzles[i].DensityGCm3 = 0;
                    }
                    _ncNozzleSnapshotTaken = false;
                }
                NozzleDefsGrid?.Items.Refresh();
                UpdateNozzleBadge();
            }
        }

        // Un design con zone a materiale proprio resta in NC (colonne di disegno, editabili) ma
        // mostra ANCHE diametri e densità reali: con l'adattamento di massa i diametri prodotti non
        // sono quelli disegnati, e il produttore ha bisogno di vederli.
        bool zonesInNc = !c && hasComp && _zoneDerivedComp;

        // NodesDataGrid: in comp mode OR when a zone's own material has reshaped the diameters
        // (zonesInNc), show the real produced boundary diameters, read-only — otherwise this table
        // kept the as-drawn values while the chart (which always renders CompSliceDiamsMm once
        // HasCompensation is set) had already moved on to the adapted ones, so table and chart
        // disagreed right after opening a zone-derived file.
        bool showCompNodes = c || zonesInNc;
        AddNodeButton.Visibility   = showCompNodes ? Visibility.Collapsed : Visibility.Visible;
        NodesDataGrid.IsReadOnly   = showCompNodes;
        SyncNodeTableData();

        // SegmentsDataGrid: Sink e Comp. Sink entrambe ultime a destra nei rispettivi modi.
        // NC: Start/End/Shape/Taper/SpW/Sink   C: CompStart/CompEnd/ρStart/ρFine/CompSink
        //
        // La colonna Comp. Sink resta nascosta nel caso zonesInNc perché lì Sink riporta già la
        // velocità reale per zona.
        //
        // Le colonne si toccano solo se la visibilità cambia davvero: spostarle a vuoto (ora che
        // questa funzione gira anche a ogni apertura file) ha fatto crashare il layout della
        // tabella (ArgumentOutOfRange in DataGridCellsPanel.ArrangeOverride, 29/10/2026).
        bool changed = false;
        changed |= SetColumnVisible(OrigStartDiamColumn, !c);
        changed |= SetColumnVisible(OrigEndDiamColumn,   !c);
        changed |= SetColumnVisible(ShapeColumn,         !c);
        changed |= SetColumnVisible(TaperColumn,         !c);
        changed |= SetColumnVisible(SpWeightColumn,      !c);
        changed |= SetColumnVisible(OrigSinkColumn,      !c);
        changed |= SetColumnVisible(CompStartDiamColumn, c || zonesInNc);
        changed |= SetColumnVisible(CompEndDiamColumn,   c || zonesInNc);
        changed |= SetColumnVisible(CompStartDensColumn, c || zonesInNc);
        changed |= SetColumnVisible(CompEndDensColumn,   c || zonesInNc);
        changed |= SetColumnVisible(CompSinkColumn,      c);
        if (changed) RestoreSegmentsColumnOrder();
    }

    private static bool SetColumnVisible(System.Windows.Controls.DataGridColumn col, bool visible)
    {
        var v = visible ? Visibility.Visible : Visibility.Collapsed;
        if (col.Visibility == v) return false;
        col.Visibility = v;
        return true;
    }

    // Ripristina l'ordine fisico delle colonne nella Columns collection al loro ordine XAML.
    // WPF DataGrid modifica i DisplayIndex quando si cambia Visibility; rimuovere e reinserire
    // la colonna nella posizione corretta è l'unico modo affidabile per ripristinare l'ordine.
    private void RestoreSegmentsColumnOrder()
    {
        var cols = SegmentsDataGrid.Columns;
        // Pos: 0=#  1=Head  2=Name  3=Length  4=Volume  5=Mass
        //      6=OrigStart  7=OrigEnd  8=Shape  9=Taper  10=SpWeight  11=OrigSink (ultima NC)
        //      12=CompStart 13=CompEnd 14=CompStartDens 15=CompEndDens 16=CompSink (ultima C)
        var desired = new[]
        {
            (col: (System.Windows.Controls.DataGridColumn)HeadColumn,         idx: 1),
            (col: (System.Windows.Controls.DataGridColumn)OrigStartDiamColumn,idx: 6),
            (col: (System.Windows.Controls.DataGridColumn)OrigEndDiamColumn,  idx: 7),
            (col: (System.Windows.Controls.DataGridColumn)ShapeColumn,        idx: 8),
            (col: (System.Windows.Controls.DataGridColumn)TaperColumn,        idx: 9),
            (col: (System.Windows.Controls.DataGridColumn)SpWeightColumn,     idx:10),
            (col: (System.Windows.Controls.DataGridColumn)OrigSinkColumn,     idx:11),
            (col: (System.Windows.Controls.DataGridColumn)CompStartDiamColumn,idx:12),
            (col: (System.Windows.Controls.DataGridColumn)CompEndDiamColumn,  idx:13),
            (col: (System.Windows.Controls.DataGridColumn)CompStartDensColumn,idx:14),
            (col: (System.Windows.Controls.DataGridColumn)CompEndDensColumn,  idx:15),
            (col: (System.Windows.Controls.DataGridColumn)CompSinkColumn,     idx:16),
        };
        foreach (var (col, idx) in desired)
        {
            int current = cols.IndexOf(col);
            if (current != idx)
                cols.Move(current, idx);
        }
    }

    // ── Line type / format ────────────────────────────────────────────────────


    private void UpdateLineTypeUI()
    {
        if (!IsLoaded) return;
        // Hide compensation tools for floating lines
        bool hasAnyDensity = ProjectSegments.Any(s => s.SpecWeightGCm3 > 0);
        SinkingToolsPanel.Visibility = (hasAnyDensity && _lineType == LineDensityClass.Floating)
            ? Visibility.Collapsed : Visibility.Visible;
        HeadColumn.Visibility = _isFullLine ? Visibility.Visible : Visibility.Collapsed;

        // Exit comp mode when the profile is floating
        if (_lineType == LineDensityClass.Floating && _inCompMode)
        {
            _inCompMode = false;
            foreach (var seg in ProjectSegments) seg.ClearCompensation();
            UpdateCompModeUI();
        }
    }

    private void RefreshAfftaBadge() => AfftaBadge = ComputeAfftaBadge();

    private string ComputeAfftaBadge()
    {
        var (lw, grains) = LineWeightFamilyCalc.ClassifyAffta(BuildEffectiveSegmentsForFamilySource());
        if (lw == 0) return "AFTMA: —";

        double targetGr = LineWeightFamilyCalc.Targets.First(t => t.Lw == lw).Gr;
        bool ok = Math.Abs(targetGr - grains) <= 6.0;
        return $"AFTMA  LW {lw}   {grains:0.0} gr   {(ok ? "✓" : "✗ (target " + targetGr + " gr)")}";
    }

    /// <summary>Current AFTMA line-weight class number, or 0 if it can't be computed (no density set).</summary>
    private int ComputeCurrentAfftaLw() => LineWeightFamilyCalc.ClassifyAffta(BuildEffectiveSegmentsForFamilySource()).Lw;

    /// <summary>
    /// Segments for mass-based calculations (AFTMA class, family generation) that correctly
    /// account for a zone with its own density instead of assuming one uniform material: every
    /// segment takes the density of the zone it actually sits in — split first where a zone
    /// boundary falls inside it — and keeps its own outside any zone. Positions/diameters are
    /// otherwise identical to <see cref="ProjectSegments"/> — only used as a calculation input,
    /// never rendered.
    /// </summary>
    private List<ProjectSegment> BuildEffectiveSegmentsForFamilySource()
    {
        var zones = NozzleZones.Where(z => z.EndCm > z.StartCm).OrderBy(z => z.StartCm).ToList();
        var result = new List<ProjectSegment>();

        foreach (var seg in ProjectSegments.OrderBy(s => s.StartCm))
        {
            // A live zone design knows exactly what it produces (ApplyZoneDensities): those pieces,
            // with their adapted diameters — not the drawn ones at the zone's density, which
            // overstated a denser zone's weight by about ρ_zone/ρ_base − 1 (16/11/2026).
            if (seg.ProducedPieces is { Count: > 0 } produced)
            {
                foreach (var p in produced)
                    result.Add(new ProjectSegment
                    {
                        Index = seg.Index, StartCm = p.StartCm, EndCm = p.EndCm,
                        StartDiameterMm = p.StartDiamMm, EndDiameterMm = p.EndDiamMm,
                        Name = seg.Name, SpecWeightGCm3 = p.DensityGCm3, IsHead = seg.IsHead
                    });
                continue;
            }
            if (seg.LengthCm <= 0 || zones.Count == 0) { result.Add(seg); continue; }

            var cuts = new SortedSet<double> { seg.StartCm, seg.EndCm };
            foreach (var z in zones)
            {
                if (z.StartCm > seg.StartCm && z.StartCm < seg.EndCm) cuts.Add(z.StartCm);
                if (z.EndCm   > seg.StartCm && z.EndCm   < seg.EndCm) cuts.Add(z.EndCm);
            }

            // No boundary inside is NOT the same as "no zone applies": a segment can sit entirely
            // within one. Returning it unchanged here kept SpecWeightGCm3 — the design's base
            // density, which a zone never writes to — so a zone covering whole segments was left
            // out of the mass entirely, and the AFTMA class was computed as if the line were made
            // of one material. Always let the loop below assign the density, splitting or not.
            var xs = cuts.ToList();
            for (int i = 0; i < xs.Count - 1; i++)
            {
                double x0 = xs[i], x1 = xs[i + 1];
                double t0 = (x0 - seg.StartCm) / seg.LengthCm;
                double t1 = (x1 - seg.StartCm) / seg.LengthCm;
                double d0 = seg.StartDiameterMm + t0 * (seg.EndDiameterMm - seg.StartDiameterMm);
                double d1 = seg.StartDiameterMm + t1 * (seg.EndDiameterMm - seg.StartDiameterMm);
                double xMid = (x0 + x1) / 2.0;
                var zone = zones.FirstOrDefault(z => xMid >= z.StartCm && xMid < z.EndCm);
                // Outside every zone a segment keeps its own density rather than M1's — identical
                // for a shared-density design, and correct for one carrying per-segment materials.
                double density = zone != null ? zone.DensityGCm3 : seg.SpecWeightGCm3;

                result.Add(new ProjectSegment
                {
                    Index = seg.Index, StartCm = x0, EndCm = x1,
                    StartDiameterMm = d0, EndDiameterMm = d1,
                    Name = seg.Name, SpecWeightGCm3 = density, IsHead = seg.IsHead
                });
            }
        }
        return result;
    }

    private void ReverseNodes_Click(object sender, RoutedEventArgs e)
    {
        if (_segmentNodes.Count < 2) return;

        // Capture current metadata before reversing
        var segData = ProjectSegments.OrderBy(s => s.StartCm).ToList();
        double totalLen = _segmentNodes.Max(n => n.X);

        PushUndo();
        // Mirror node positions, keep diameters
        var mirrored = _segmentNodes
            .Select(n => (Math.Round(totalLen - n.X, 1), n.Y))
            .OrderBy(n => n.Item1)
            .ToList();
        _segmentNodes.Clear();
        foreach (var n in mirrored) _segmentNodes.Add(n);

        // Remap metadata: after reversal, new (ascending) segment ri — starting at mirrored[ri] —
        // holds the metadata of old segment (count-1-ri). Key by the new StartCm so it lines up
        // with what RefreshSegmentTable is about to read back out of the mirrored node list.
        _segmentMetadata.Clear();
        for (int ri = 0; ri < segData.Count; ri++)
            _segmentMetadata[mirrored[ri].Item1] = (segData[segData.Count - 1 - ri].Name,
                                    segData[segData.Count - 1 - ri].SpecWeightGCm3,
                                    segData[segData.Count - 1 - ri].IsHead);

        // Nozzle zones are a material assigned to a physical stretch of the line — that material
        // must travel with the geometry when it's mirrored, exactly like every node did above.
        // [StartCm, EndCm) mirrors to [totalLen-EndCm, totalLen-StartCm); left unmapped, a zone's
        // absolute cm range would silently keep pointing at whatever now sits at those same
        // numbers — a completely different, wrong stretch of the reversed line.
        foreach (var zone in NozzleZones)
        {
            double newStart = Math.Round(totalLen - zone.EndCm,   1);
            double newEnd   = Math.Round(totalLen - zone.StartCm, 1);
            zone.StartCm = newStart;
            zone.EndCm   = newEnd;
        }

        RefreshSegmentTable();
        RefreshPlot();
        TriggerCompRecompute();
        MarkDirty();
        UiStatus = "Profile reversed — position 0 is now the fly tip";
    }

    // ── Label hit-test helper ────────────────────────────────────────────────
    /// <summary>
    /// The Ø labels RefreshPlot actually draws, with their default spot: every design node, or —
    /// on a compensated profile (IsoSink file, zones with their own material) — only the taper-shape
    /// boundaries, read off the compensated diameters. Hit-test and drag start must use exactly
    /// this list, or a click lands on labels that are not there.
    /// </summary>
    private List<(double X, double DefaultLX, double DefaultLY, double Y)> NodeLabelAnchors()
    {
        bool inComp = (_inCompMode || _zoneDerivedComp) && ProjectSegments.Any(s => s.HasCompensation);
        var nodes = inComp
            ? GetTaperShapeBoundaries(GetCompNodes())
            : _segmentNodes.OrderBy(n => n.X).Select(n => (n.X, n.Y)).ToList();
        var list = new List<(double, double, double, double)>(nodes.Count);
        for (int ni = 0; ni < nodes.Count; ni++)
        {
            var (x, y) = nodes[ni];
            list.Add((x, x, -y / 2.0 - y * 0.40 * (ni % 2 == 0 ? 1.0 : 2.2), y));
        }
        return list;
    }

    /// <summary>
    /// Returns the node X of the label under pos. A label is hit anywhere on its box (drawn hanging
    /// below its anchor, UpperCenter) or within LabelHitRadiusPx of the anchor; when boxes overlap
    /// (nodes 30 cm apart at the tip), the one whose box centre is nearest wins, so each can be
    /// grabbed by its own visible part. Before, the first label in range always won and the one
    /// underneath could never be picked up.
    /// </summary>
    private double? FindLabelAt(System.Windows.Point pos)
    {
        if (!_designMode || _segmentNodes.Count == 0) return null;
        double? best = null;
        double bestDist = double.MaxValue;
        foreach (var (nodeX, defaultLX, defaultLY, nodeY) in NodeLabelAnchors())
        {
            var (lx, ly) = _nodeLabelOffsets.TryGetValue(nodeX, out var saved)
                           ? saved : (defaultLX, defaultLY);
            try
            {
                var px = PlotControl.Plot.GetPixel(new ScottPlot.Coordinates(lx, ly));
                // Same text RefreshPlot draws ("Ø 1.02  30 cm"), 11 pt bold ≈ 7 px a character.
                string text = $"Ø {nodeY:0.##}  {nodeX:0.#} cm";
                double halfW = text.Length * 7.0 / 2 + 4;
                const double boxH = 22;
                double cx = px.X, cy = px.Y + boxH / 2;
                bool inBox = Math.Abs(pos.X - cx) <= halfW && pos.Y >= px.Y - 4 && pos.Y <= px.Y + boxH + 2;
                double dAnchor = Math.Sqrt((pos.X - px.X) * (pos.X - px.X) + (pos.Y - px.Y) * (pos.Y - px.Y));
                if (!inBox && dAnchor > LabelHitRadiusPx) continue;
                double d = Math.Sqrt((pos.X - cx) * (pos.X - cx) + (pos.Y - cy) * (pos.Y - cy));
                if (d < bestDist) { bestDist = d; best = nodeX; }
            }
            catch { }
        }
        return best;
    }

    // Segment drawing mouse handlers
    private void PlotControl_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (RangeMouseDown(e)) return;   // ends of the analysis (scan view)

        // ── Label drag (design mode, any sub-mode) ──────────────────────────
        if (_designMode)
        {
            var labelHit = FindLabelAt(e.GetPosition(PlotControl));
            if (labelHit.HasValue)
            {
                _draggingLabelNodeX  = labelHit.Value;
                _labelDragStartMouse = e.GetPosition(PlotControl);
                var anchor = NodeLabelAnchors().First(a => a.X == labelHit.Value);
                _labelDragStartOffset = _nodeLabelOffsets.TryGetValue(labelHit.Value, out var cur)
                    ? cur
                    : (anchor.DefaultLX, anchor.DefaultLY);
                PlotControl.CaptureMouse();
                UiStatus   = $"Drag label for node at {labelHit.Value:0} cm";
                e.Handled  = true;
                return;
            }
        }

        var pos    = e.GetPosition(PlotControl);
        var coords = PlotControl.Plot.GetCoordinates(new Pixel((float)pos.X, (float)pos.Y));

        // Node drag works in design mode even with Draw Segments off.
        // Click within DragHitRadiusPx of an existing node → start drag.
        if (_designMode || _segmentDrawMode)
        {
            var hit = FindNearestNode(pos);
            if (hit.HasValue)
            {
                PushUndo();
                _dragStartNodeX = hit.Value.X;
                _draggingNodeX  = hit.Value.X;
                PlotControl.CaptureMouse();
                UiStatus = $"Drag node at {hit.Value.X:0} cm";
                e.Handled = true;
                return;
            }
        }

        // Adding new nodes still requires Draw Segments mode
        if (!_segmentDrawMode) return;

        // No nearby node → add new node
        // coords.Y is in radius (chart Y = diameter/2), so diameter = coords.Y * 2
        double snappedX  = Math.Round(coords.X);
        double diameter;

        if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
        {
            // Shift: lock diameter to nearest existing node → level (cylinder) segment
            var anchor = _segmentNodes
                .OrderBy(n => Math.Abs(n.X - snappedX))
                .FirstOrDefault();
            diameter = anchor == default
                ? Math.Round(Math.Abs(coords.Y) * 2.0, 3)
                : anchor.Y;
        }
        else
        {
            diameter = Math.Max(0.001, Math.Round(Math.Abs(coords.Y) * 2.0, 3));
        }

        PushUndo();
        _segmentNodes.RemoveAll(n => n.X == snappedX);
        _segmentNodes.Add((snappedX, diameter));

        // Redraw but keep the current pan/zoom so placing a node doesn't re-fit
        // the chart (widens only the degenerate fresh-project view).
        RefreshPlotPreservingView(snappedX);

        RefreshSegmentTable();
        MarkDirty();
        var hint = (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
                   ? "  [SHIFT — level]" : string.Empty;
        UiStatus = $"Node added: {snappedX:0} cm  Ø {diameter:0.00} mm  ({_segmentNodes.Count} nodes){hint}";
        e.Handled = true;
    }

    private void PlotControl_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        var pos    = e.GetPosition(PlotControl);
        var coords = PlotControl.Plot.GetCoordinates(new Pixel((float)pos.X, (float)pos.Y));

        if (RangeMouseMove(e)) return;

        // Always update hover readout from nearest raw data point
        UpdateHoverCoords(coords.X, coords.Y);

        // ── Label drag ──────────────────────────────────────────────────────
        if (_draggingLabelNodeX.HasValue)
        {
            var curPos = e.GetPosition(PlotControl);
            try
            {
                var startData = PlotControl.Plot.GetCoordinates(
                    new ScottPlot.Pixel((float)_labelDragStartMouse.X, (float)_labelDragStartMouse.Y));
                var curData = PlotControl.Plot.GetCoordinates(
                    new ScottPlot.Pixel((float)curPos.X, (float)curPos.Y));
                double dx = curData.X - startData.X;
                double dy = curData.Y - startData.Y;
                _nodeLabelOffsets[_draggingLabelNodeX.Value] =
                    (_labelDragStartOffset.LX + dx, _labelDragStartOffset.LY + dy);
                RefreshPlot();
            }
            catch { }
            e.Handled = true;
            return;
        }

        if (_draggingNodeX == null) return;

        double newX        = Math.Round(coords.X);
        double newDiameter = Math.Round(Math.Abs(coords.Y) * 2.0, 3);

        // Update the dragged node in-place
        _segmentNodes.RemoveAll(n => n.X == _draggingNodeX.Value);
        _segmentNodes.RemoveAll(n => n.X == newX);
        _segmentNodes.Add((newX, newDiameter));
        _draggingNodeX = newX;

        RefreshPlotPreservingView(newX);
        RefreshSegmentTable();
        UiStatus = $"Node: {newX:0} cm  Ø {newDiameter:0.00} mm";
        e.Handled = true;
    }

    private void UpdateHoverCoords(double plotX, double plotY = double.NaN)
    {
        var parts = new List<string>();
        double? designDiam = null;
        double? scanDiam    = null;

        // ── Design layer: interpolated diameter between the two surrounding nodes ──
        if (_designMode && _segmentNodes.Count >= 2)
        {
            var sorted = _segmentNodes.OrderBy(n => n.X).ToList();
            if (plotX >= sorted[0].X && plotX <= sorted[^1].X)
            {
                // Which segment (S1, S2, …) is the cursor inside?
                int segIdx = -1;
                for (int i = 0; i < sorted.Count - 1; i++)
                {
                    if (plotX >= sorted[i].X && plotX <= sorted[i + 1].X) { segIdx = i; break; }
                }
                designDiam = InterpolateProfileY(sorted, plotX);
                string segName = segIdx >= 0 ? $"S{segIdx + 1}  " : "";
                parts.Add($"{segName}Design Ø {designDiam:0.00} mm");
            }
        }

        // ── Scan layer: nearest measured point ──────────────────────────────
        var pts = _vm.Points.Where(p => IsOnChart(p.X)).ToList();
        if (pts.Count > 0)
        {
            var orderedPoints = pts.OrderBy(p => p.X).ToList();
            var displayedYs = GetDisplayedSeries(orderedPoints);
            int nearestIndex = orderedPoints
                .Select((point, index) => new { point, index })
                .OrderBy(item => Math.Abs(item.point.X - plotX))
                .First()
                .index;
            scanDiam = displayedYs[nearestIndex];
            parts.Add($"Scan Ø {scanDiam:0.00} mm");
        }

        // ── Scan-vs-design difference (caliper sinks into the supple coating) ──
        if (designDiam is double dd && scanDiam is double sd && dd > 0)
        {
            double deltaPct = (sd - dd) / dd * 100.0;
            parts.Add($"Δ {deltaPct:+0.0;-0.0;0.0}%");
        }

        // ── Imported/overlay series: interpolated diameter at cursor X ──────
        foreach (var s in _importedSeries)
        {
            bool isScanSeries = !s.Name.EndsWith("(design)", StringComparison.OrdinalIgnoreCase);
            if (isScanSeries && !_showScanLayer) continue;
            if (s.Xs.Length < 2 || plotX < s.Xs[0] || plotX > s.Xs[^1]) continue;
            for (int i = 0; i < s.Xs.Length - 1; i++)
            {
                if (plotX >= s.Xs[i] && plotX <= s.Xs[i + 1])
                {
                    double span = s.Xs[i + 1] - s.Xs[i];
                    double t    = span > 0 ? (plotX - s.Xs[i]) / span : 0;
                    double d    = s.Ys[i] + t * (s.Ys[i + 1] - s.Ys[i]);
                    parts.Add($"{s.Name} Ø {d:0.00} mm");
                    break;
                }
            }
        }

        if (parts.Count == 0)
        {
            HoverCoordsStatus = string.Empty;
            UpdateHoverAnnotation(null, plotX, plotY);
            return;
        }
        HoverCoordsStatus = $"{string.Join("   |   ", parts)}  @  {plotX:0.0} cm";

        // On-chart annotation suppressed while drawing nodes — it sits on top of the scan
        // profile at the exact spot the user needs to see and click.  The status bar still shows all values.
        string? chartText = _segmentDrawMode ? null : $"{string.Join("\n", parts)}\n@ {plotX:0.0} cm";
        UpdateHoverAnnotation(chartText, plotX, plotY);
    }

    /// <summary>
    /// Draws/updates the hover measurement on the chart: a dotted vertical tracking
    /// line at the cursor X and a small label box with the measurements.
    /// Pass null text to remove the annotation.
    /// </summary>
    private void UpdateHoverAnnotation(string? text, double x, double y)
    {
        var plot = PlotControl.Plot;
        bool hadAnnotation = _hoverLabel != null || _hoverLine != null;

        if (_hoverLabel != null) { plot.Remove(_hoverLabel); _hoverLabel = null; }
        if (_hoverLine  != null) { plot.Remove(_hoverLine);  _hoverLine  = null; }

        if (string.IsNullOrEmpty(text))
        {
            if (hadAnnotation) PlotControl.Refresh();
            return;
        }

        _hoverLine = plot.Add.VerticalLine(x);
        _hoverLine.Color       = new ScottColor(120, 120, 120).WithAlpha(0.45f);
        _hoverLine.LineWidth   = 1f;
        _hoverLine.LinePattern = LinePattern.Dotted;

        // Anchor the label near the cursor; flip side past the middle so it stays inside the view
        var lim = plot.Axes.GetLimits();
        bool rightHalf = x > (lim.Left + lim.Right) / 2.0;
        double ly = double.IsNaN(y) ? (lim.Bottom + lim.Top) / 2.0 : y;

        _hoverLabel = plot.Add.Text(text, x, ly);
        _hoverLabel.LabelFontSize        = 11;
        _hoverLabel.LabelBold            = false;
        _hoverLabel.LabelFontColor       = new ScottColor(30, 30, 30);
        _hoverLabel.LabelBackgroundColor = ScottPlot.Colors.White.WithAlpha(0.92f);
        _hoverLabel.LabelBorderColor     = new ScottColor(120, 120, 120);
        _hoverLabel.LabelBorderWidth     = 1f;
        _hoverLabel.LabelPadding         = 5;
        _hoverLabel.LabelAlignment       = rightHalf ? Alignment.MiddleRight : Alignment.MiddleLeft;
        _hoverLabel.OffsetX              = rightHalf ? -12 : 12;
        _hoverLabel.OffsetY              = 0;

        PlotControl.Refresh();
    }

    private void PlotControl_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (RangeMouseUp(e)) return;

        // ── End label drag ──────────────────────────────────────────────────
        if (_draggingLabelNodeX.HasValue)
        {
            PlotControl.ReleaseMouseCapture();
            _draggingLabelNodeX = null;
            MarkDirty();
            e.Handled = true;
            return;
        }

        if (_draggingNodeX == null) return;
        PlotControl.ReleaseMouseCapture();
        RemapLabelOffset(_dragStartNodeX!.Value, _draggingNodeX.Value);
        RemapSegmentMetadata(_dragStartNodeX!.Value, _draggingNodeX.Value);
        _dragStartNodeX = null;
        RefreshSegmentTable();
        TriggerCompRecompute();
        MarkDirty();
        UiStatus = $"Node placed at {_draggingNodeX.Value:0} cm  ({_segmentNodes.Count} nodes total)";
        _draggingNodeX = null;
        e.Handled = true;
    }

    private void PlotControl_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_segmentDrawMode) return;
        if (_segmentNodes.Count == 0) return;

        var pos    = e.GetPosition(PlotControl);
        var coords = PlotControl.Plot.GetCoordinates(new Pixel((float)pos.X, (float)pos.Y));

        var closest = _segmentNodes.OrderBy(n => Math.Abs(n.X - coords.X)).First();
        PushUndo();
        _segmentNodes.Remove(closest);

        RefreshPlot();
        RefreshSegmentTable();
        TriggerCompRecompute();
        MarkDirty();
        UiStatus = $"Node removed at {closest.X:0} cm  ({_segmentNodes.Count} remaining)";
        e.Handled = true;
    }

    // Segment menu handlers
    private void ToggleDrawMode_Click(object sender, RoutedEventArgs e)
    {
        _segmentDrawMode = MenuDrawSegments.IsChecked ?? false;
        PlotControl.Cursor = _segmentDrawMode ? Cursors.Cross : Cursors.Arrow;
        UiStatus = _segmentDrawMode
            ? "Draw mode ON  —  left click = add node,  right click = remove node,  SHIFT = level segment"
            : "Draw mode OFF";
        RefreshStatusBar();
    }

    /// <summary>Shift a saved label offset when its node's X position changes.</summary>
    private void RemapLabelOffset(double oldX, double newX)
    {
        if (oldX == newX) return;
        if (_nodeLabelOffsets.TryGetValue(oldX, out var offset))
        {
            _nodeLabelOffsets.Remove(oldX);
            _nodeLabelOffsets[newX] = (offset.LX + (newX - oldX), offset.LY);
        }
    }

    /// <summary>
    /// Same pattern as <see cref="RemapLabelOffset"/>, for the segment metadata keyed by StartCm
    /// (see _segmentMetadata's own comment). A dragged node is the StartCm of one segment for the
    /// whole gesture, so RefreshSegmentTable's per-tick save/restore (old key vs. the not-yet-
    /// remapped new key) can't find that segment's name mid-drag — same harmless, self-healing
    /// flicker the label offset already has. Calling this once at drag-end, before the final
    /// RefreshSegmentTable(), restores the correct key so nothing is actually lost.
    /// </summary>
    private void RemapSegmentMetadata(double oldX, double newX)
    {
        if (oldX == newX) return;
        if (_segmentMetadata.TryGetValue(oldX, out var meta))
        {
            _segmentMetadata.Remove(oldX);
            _segmentMetadata[newX] = meta;
        }
    }

    /// <summary>Snapshot the node list before a change so it can be rolled back.</summary>
    private void PushUndo()
    {
        if (_undoHistory.Count >= MaxUndoSteps)
            _undoHistory.RemoveAt(0); // drop oldest to keep room for new snapshot
        _undoHistory.Add(_segmentNodes.ToList());
    }

    /// <summary>Roll back the last node change (add, move, delete, edit, reverse, clear…).</summary>
    private void UndoChange()
    {
        if (_undoHistory.Count == 0)
        {
            UiStatus = "Nothing to undo";
            return;
        }
        var snapshot = _undoHistory[^1];
        _undoHistory.RemoveAt(_undoHistory.Count - 1);
        _segmentNodes.Clear();
        _segmentNodes.AddRange(snapshot);
        RefreshPlot();
        RefreshSegmentTable();
        TriggerCompRecompute();
        MarkDirty();
        UiStatus = $"Undo  ({_segmentNodes.Count} nodes, {_undoHistory.Count} steps left)";
    }

    private void UndoLastNode_Click(object sender, RoutedEventArgs e) => UndoChange();

    /// <summary>
    /// "Fit from Scan": traces the scan's tapers with straight segments (<see cref="ScanTaperFit"/>)
    /// and makes them the design nodes — an ordinary design from then on, edited by hand like any
    /// other. Undoable. The scan itself is not touched.
    /// </summary>
    private void FitFromScan_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Points.Count < 10)
        {
            MessageBox.Show("No scan to fit: acquire or import a scan first.", "Fit from Scan",
                            MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (_inCompMode)
        {
            MessageBox.Show("This is an IsoSink profile. Fit from Scan writes the design nodes: open the design (NC) file.",
                            "Fit from Scan", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var input = Microsoft.VisualBasic.Interaction.InputBox(
            "Number of straight segments (0 = automatic: adds segments while each one still improves the fit by 5% or more).",
            "Fit from Scan", "0");
        if (string.IsNullOrWhiteSpace(input)) return;
        if (!int.TryParse(input.Trim(), out int segs) || segs < 0 || segs > ScanTaperFit.MaxSegments)
        {
            MessageBox.Show($"Enter a whole number from 0 to {ScanTaperFit.MaxSegments}.", "Fit from Scan",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var fit = ScanTaperFit.Fit(ScanForMeasure(), segs);
        if (fit is null) { UiStatus = "Fit from Scan: not enough valid scan points"; return; }

        if (_segmentNodes.Count > 0)
        {
            var answer = MessageBox.Show(
                $"Replace the current design ({_segmentNodes.Count} nodes) with {fit.Nodes.Count} nodes traced from the scan?\n\n" +
                "Undo brings the old design back.",
                "Fit from Scan", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;
        }

        PushUndo();
        _segmentNodes.Clear();
        _segmentNodes.AddRange(fit.Nodes);
        RefreshSegmentTable();
        RefreshPlot();
        TriggerCompRecompute();
        MarkDirty();
        UiStatus = $"Fit from Scan: {fit.Segments} segments, rms {fit.RmsMm * 1000:0.0} µm, worst {fit.MaxErrMm * 1000:0} µm — edit the nodes as usual";
    }

    private void ClearSegments_Click(object sender, RoutedEventArgs e)
    {
        PushUndo();   // Clear is undoable too
        _segmentNodes.Clear();
        ProjectSegments.Clear();
        DesignNodes.Clear();
        TotalVolumeText = string.Empty;
        RefreshPlot();
        MarkDirty();
        UiStatus = "Design cleared";
    }

    /// <summary>Opens the full Windows colour dialog; returns 6-char hex or null if cancelled.</summary>
    private string? ShowColorDialog(string currentHex)
    {
        var dlg = new System.Windows.Forms.ColorDialog
        {
            FullOpen = true,   // open with the custom-colour panel already expanded
            AnyColor = true
        };
        try
        {
            string h = currentHex.TrimStart('#');
            if (h.Length == 6)
                dlg.Color = System.Drawing.Color.FromArgb(
                    Convert.ToByte(h[0..2], 16), Convert.ToByte(h[2..4], 16), Convert.ToByte(h[4..6], 16));
        }
        catch { }

        return dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK
            ? $"{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}"
            : null;
    }

    private void PickSectionColor_Click(object sender, RoutedEventArgs e)
    {
        var hex = ShowColorDialog(SectionHexBox.Text);
        if (hex == null) return;
        SectionHexBox.Text = hex;
        if (ApplyNozzleColor(hex)) SectionColorPopup.IsOpen = false;
    }

    // ── PDF export ──────────────────────────────────────────────────────────
    /// <summary>
    /// Renders a clean chart image for PDF: thinner profile lines, no legend box.
    /// </summary>
    /// <summary>
    /// Renders the same chart image whether it's the GUI or the headless CLI asking — this is a
    /// thin wrapper gathering the window's own state into a <see cref="ChartRenderInput"/> and
    /// handing it to <see cref="ChartRenderer.RenderPdfChart"/>, which is the entire implementation
    /// (also used directly by the CLI's `flyline pdf` command). Kept as one shared implementation
    /// on purpose: the on-screen chart and the PDF chart used to be independently-maintained copies
    /// of the same logic, and the same bug had to be found and fixed twice more than once because
    /// of it.
    /// </summary>
    private byte[] RenderPdfChart(SheetLanguage language = SheetLanguage.English)
    {
        bool pdfUseComp = (_inCompMode || _zoneDerivedComp) && ProjectSegments.Any(s => s.HasCompensation);
        var input = new ChartRenderInput
        {
            ScanPoints          = _vm.Points.Where(p => IsOnChart(p.X)).ToList(),
            DesignNodes         = _segmentNodes.OrderBy(n => n.X).ToList(),
            Segments            = ProjectSegments.ToList(),
            NozzleZones         = CurrentZonesForChart(),
            Nozzles             = CurrentNozzlesForChart(),
            UseCompensatedView  = pdfUseComp,
            NodeLabelOffsets    = new Dictionary<double, (double LX, double LY)>(_nodeLabelOffsets),
            Language            = language,
        };
        return ChartRenderer.RenderPdfChart(input);
    }

    private void ExportPdf_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectSegments.Count == 0)
        {
            MessageBox.Show("No design segments to export.", "Export PDF", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // No NC-or-C question any more: a file is one or the other, and the sheet documents what
        // this file actually is — the per-slice materials of an IsoSink snapshot or of a zoned design.
        bool exportComp = (_inCompMode || _zoneDerivedComp)
                          && ProjectSegments.Any(s => s.HasCompensation);

        // The sink speed map is never added implicitly (it used to follow the on-screen Sink Map
        // toggle): it is asked, every time, and goes at the end as a section of its own.
        var sinkAnswer = MessageBox.Show(
            "Include the sink speed map in the PDF?\n\n" +
            "It is added at the end of the document as a separate section: the profile coloured by the " +
            "local sink speed of each section (blue = slowest, red = fastest), with its in/s scale.",
            "Export PDF", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.No);
        if (sinkAnswer == MessageBoxResult.Cancel) return;
        bool includeSinkMap = sinkAnswer == MessageBoxResult.Yes;

        // The sheet's language is picked in the file-type list of the Save dialog — the app
        // itself stays in English. The last choice is remembered.
        var languages = new[] { SheetLanguage.English, SheetLanguage.Chinese, SheetLanguage.Bilingual };
        var lastLang  = SheetText.Parse(_vm.Settings.Design.PdfLanguage);
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter      = "PDF — English (*.pdf)|*.pdf|PDF — 中文 (*.pdf)|*.pdf|PDF — English + 中文 (*.pdf)|*.pdf",
            FilterIndex = Array.IndexOf(languages, lastLang) + 1,
            DefaultExt  = ".pdf",
            FileName    = SanitizeFileName(SheetText.PdfName(_projectName, _isCompensatedDerivative)) + ".pdf"
        };
        if (dlg.ShowDialog() != true) return;
        var language = languages[Math.Clamp(dlg.FilterIndex - 1, 0, languages.Length - 1)];
        _vm.Settings.Design.PdfLanguage = SheetText.Code(language);
        _vm.SaveSettings();

        try
        {
            var pdfNozzleDefs  = Nozzles.Select(n => new NozzleDefinition
                { ColorHex = n.ColorHex, DensityGCm3 = n.DensityGCm3, Label = n.Label }).ToList();
            var pdfNozzleZones = NozzleZones.Select(z => new NozzleZone
                { StartCm = z.StartCm, EndCm = z.EndCm, NozzleIndex = z.NozzleIndex }).ToList();
            string designHex = Nozzles.Count > 0 ? Nozzles[0].ColorHex : "DC3232";
            // Append mark positions (mm from tip / from rear end) to the laser-mark text
            var markPos = new List<string>();
            if (!string.IsNullOrWhiteSpace(_laserMarkFromTip))
                markPos.Add($"{_laserMarkFromTip.Trim()} mm from tip");
            if (!string.IsNullOrWhiteSpace(_laserMarkFromEnd))
                markPos.Add($"{_laserMarkFromEnd.Trim()} mm from end");
            string laserMark = _kind == TabKind.Project
                ? LineFileName.LaserMarkOrDefault(_laserMark, _projectName) : _laserMark;
            string laserMarkText = laserMark;
            if (markPos.Count > 0)
                laserMarkText = string.IsNullOrWhiteSpace(laserMark)
                    ? $"at {string.Join(" and ", markPos)}"
                    : $"{laserMark}   —   at {string.Join(" and ", markPos)}";
            // The on-screen chart already renders exactly what this file is — no mode switch needed
            byte[] chartBytes = RenderPdfChart(language);
            // Read the real per-segment speed straight off the data being exported, not the
            // window's own _compTargetSpeedIns — that field is never restored when an IsoSink snapshot is
            // freshly loaded (self-contained files carry no "recipe" to read it back from) and can
            // otherwise hold a stale value left over from a different design compensated earlier in
            // the same session (see task 10). A uniform physics compensation gives every segment
            // the same speed; a zone-derived profile gives each its own.
            var segSpeedsIns = ProjectSegments.Where(s => s.HasCompensation)
                .Select(s => s.CompensatedTargetSpeedMs * 39.3701).Where(v => v > 0).ToList();
            bool uniformSegSpeed = segSpeedsIns.Count > 0 && (segSpeedsIns.Max() - segSpeedsIns.Min()) < 0.001;
            string compNote = !exportComp ? ""
                : SheetText.CompNote(language, uniformSegSpeed ? segSpeedsIns[0] : null, _isCompensatedDerivative);
            // DisplaySegments — grouped into material zones for a loaded compensated snapshot, so
            // the PDF table shows the handful of real materials a producer needs, not one row per
            // ~1cm slice. Identical to ProjectSegments for a normal design (see RefreshDisplaySegments).
            // A compensated export computes everything (taper table, nozzle table, masses, head)
            // from the full-precision slices: a grouped DisplaySegments row spans several tapers,
            // and its two end diameters alone lost the belly in between — the head and total
            // weight of every IsoSink sheet came out wrong that way.
            FlyLinePdfExporter.Export(dlg.FileName, _projectName, chartBytes,
                exportComp ? ProjectSegments.ToList() : DisplaySegments.ToList(),
                _lineType, _isFullLine, _waterIsSalt, _waterTempC, AfftaBadge, _colorNote,
                pdfNozzleDefs, pdfNozzleZones, designHex,
                // The PDF always states the core when one is picked (Stefano, 16/11/2026): "Show"
                // only decides whether it is drawn in the app's chart.
                _coreType,
                _coreDiameterMm,
                laserMarkText, exportComp, compNote, language,
                includeSinkMap ? SinkMapRenderer.Render(ProjectSegments, _waterIsSalt, _waterTempC, language) : null,
                isIsoSink: _isCompensatedDerivative);
            UiStatus = $"PDF exported: {System.IO.Path.GetFileName(dlg.FileName)}" + (includeSinkMap ? " (with sink speed map)" : "");
        }
        catch (Exception ex)
        {
            try { if (System.IO.File.Exists(dlg.FileName)) System.IO.File.Delete(dlg.FileName); } catch { }
            MessageBox.Show($"PDF export failed:\n{ex.Message}", "Export PDF", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void GenerateLineFamily_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectSegments.Count == 0 || ProjectSegments.All(s => s.SpecWeightGCm3 <= 0))
        {
            MessageBox.Show("Set material density first — the AFTMA class can't be computed without it.",
                            "Generate Family", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_currentProjectPath == null)
        {
            MessageBox.Show("Save the project first — generated files are named after it.",
                            "Generate Family", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int currentLw = ComputeCurrentAfftaLw();
        var dlg = new GenerateLineFamilyDialog(currentLw) { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true || dlg.SelectedWeights.Count == 0) return;

        // Mass from the effective segments (zones split in, each piece at its real density); shape
        // from the drawn ones. Using the split pieces as geometry wrote every zone boundary into the
        // new profile as a node — two stray 5 cm segments where a zone started/ended (18/11/2026).
        var variants = dlg.SelectedWeights.Select(lw =>
            ($"#{lw}", ClassFamilyMember(lw), "target not reachable by scaling this profile", (string?)null)).ToList();

        SaveFamilyVariants("Generate Family", variants);
    }

    /// <summary>This design scaled to an AFTMA class, its zones and materials kept.</summary>
    private LineWeightFamilyCalc.FamilyGenerationResult ClassFamilyMember(int lw)
    {
        double targetGr = LineWeightFamilyCalc.Targets.First(t => t.Lw == lw).Gr;
        var (effective, sourceGrams) = LineWeightFamilyCalc.PrepareSource(BuildEffectiveSegmentsForFamilySource());
        var drawn  = DrawnSegmentsForFamily();
        var result = LineWeightFamilyCalc.GenerateFamilyMember(drawn, sourceGrams, targetGr);
        if (!result.Achieved || _lastZoneAdaptChoice || !_zoneDerivedComp) return result;

        // Zones on diameters kept as drawn: the factor is solved on the real materials (with a core it
        // depends on them), then applied to the drawn taper.
        var real = LineWeightFamilyCalc.GenerateFamilyMember(effective, sourceGrams, targetGr);
        double s = real.Segments[0].StartDiameterMm / effective[0].StartDiameterMm;
        for (int i = 0; i < drawn.Count; i++)
        {
            result.Segments[i].StartDiameterMm = drawn[i].StartDiameterMm * s;
            result.Segments[i].EndDiameterMm   = drawn[i].EndDiameterMm   * s;
        }
        result.AchievedGrains = real.AchievedGrains;
        return result;
    }

    /// <summary>
    /// The mirror of <see cref="GenerateSinkSpeedFamily_Click"/>: there a target speed is the input
    /// and the density is solved for it; here the densities are the input — the materials actually
    /// in the shop — and the speed each one reaches is the result.
    /// </summary>
    private void GenerateDensityFamily_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectSegments.Count == 0)
        {
            MessageBox.Show("No segments yet — add design nodes first.",
                            "Generate Family by Density", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_currentProjectPath == null)
        {
            MessageBox.Show("Save the project first — generated files are named after it.",
                            "Generate Family by Density", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (ProjectSegments.All(s => s.SpecWeightGCm3 <= 0))
        {
            MessageBox.Show("Set material density first — the source line's mass can't be computed without it.",
                            "Generate Family by Density", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new GenerateDensityFamilyDialog(Nozzles.Select(n => n.DensityGCm3)) { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true || dlg.SelectedDensities.Count == 0) return;

        // Mass from the effective segments (zones split in, each piece at its real density); shape
        // from the drawn ones. Using the split pieces as geometry wrote every zone boundary into the
        // new profile as a node — two stray 5 cm segments where a zone started/ended (18/11/2026).
        var (_, sourceGrams) = LineWeightFamilyCalc.PrepareSource(BuildEffectiveSegmentsForFamilySource());
        var sorted = DrawnSegmentsForFamily();
        double sourceGrains = sourceGrams * LineWeightFamilyCalc.GramsToGrains;
        bool keepClass = dlg.KeepClassMass;

        var variants = dlg.SelectedDensities.Select(rho =>
        {
            var result = LineWeightFamilyCalc.GenerateDensityFamilyMember(
                sorted, _waterIsSalt, _waterTempC, rho, sourceGrains, keepClass);

            string speed = double.IsNaN(result.AchievedSpeedMs)
                ? "floating"
                : $"{result.AchievedSpeedMs * 39.3701:0.00}ips";
            string label = $"{rho:0.00}gcm3 {speed}";

            string? warning = !result.Achieved || !double.IsNaN(result.AchievedSpeedMs)
                ? null
                : "lighter than water — this variant floats at any diameter";
            return (label, result, "mass could not be held at this density", warning);
        }).ToList();

        SaveFamilyVariants("Generate Family by Density", variants, postProcess: (project, result, label) =>
        {
            project.IsSinking = !label.EndsWith("floating", StringComparison.Ordinal);
            // Each variant is one uniform material by construction, so the source's M1-M4 would be
            // stale: give M1 the density this variant actually uses (other nozzles emptied), and drop the
            // source's zones, which described materials this line no longer has.
            double newDensity = result.Segments.Count > 0 ? result.Segments[0].SpecWeightGCm3 : 0;
            SingleMaterialNozzles(project, newDensity);
            project.NozzleZones.Clear();
            project.ExactDensities = false;   // one material to extrude, no longer the pieces
            project.ZoneDensityAdaptDiameters = true;
        });
    }

    private void GenerateSinkSpeedFamily_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectSegments.Count == 0)
        {
            MessageBox.Show("No segments yet — add design nodes first.",
                            "Generate Family by Sink Speed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_currentProjectPath == null)
        {
            MessageBox.Show("Save the project first — generated files are named after it.",
                            "Generate Family by Sink Speed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (ProjectSegments.All(s => s.SpecWeightGCm3 <= 0))
        {
            MessageBox.Show("Set material density first — the source line's mass can't be computed without it.",
                            "Generate Family by Sink Speed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new GenerateSinkSpeedFamilyDialog { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true || dlg.SelectedSpeedsIns.Count == 0) return;

        // Mass from the effective segments (zones split in, each piece at its real density); shape
        // from the drawn ones. Using the split pieces as geometry wrote every zone boundary into the
        // new profile as a node — two stray 5 cm segments where a zone started/ended (18/11/2026).
        var (_, sourceGrams) = LineWeightFamilyCalc.PrepareSource(BuildEffectiveSegmentsForFamilySource());
        var sorted = DrawnSegmentsForFamily();
        double sourceGrains = sourceGrams * LineWeightFamilyCalc.GramsToGrains;

        var variants = dlg.SelectedSpeedsIns.Select(ips =>
        {
            double targetMs = ips / 39.3701;
            string label = ips <= 0 ? "Floating" : $"{ips:0.00}ips";
            var result = LineWeightFamilyCalc.GenerateSinkSpeedFamilyMember(
                sorted, _waterIsSalt, _waterTempC, targetMs, sourceGrains);

            string? warning = null;
            if (result.Achieved && !result.SpeedAchievable)
            {
                double density = result.Segments.Count > 0 ? result.Segments[0].SpecWeightGCm3 : 0;
                warning = density <= 1.05
                    ? "target speed too slow to reach even at the practical minimum density — speed is approximate"
                    : "required density hit the practical 2.5 g/cm³ ceiling — speed is approximate";
            }
            return (label, result, "target not reachable while conserving the line's mass", warning);
        }).ToList();

        SaveFamilyVariants("Generate Family by Sink Speed", variants, postProcess: (project, result, label) =>
        {
            project.IsSinking = label != "Floating";
            // The source's M1-M4 nozzle densities describe its OWN material — a sink-speed
            // variant gets a newly-solved uniform density, so the material panel must follow it
            // rather than keep showing the source's now-stale values.
            double newDensity = result.Segments.Count > 0 ? result.Segments[0].SpecWeightGCm3 : 0;
            SingleMaterialNozzles(project, newDensity);
            // A source zone with its own material has no meaning any more: this variant is one
            // new uniform density by definition (see GenerateSinkSpeedFamilyMember's own comment),
            // so M1 just got that number and the other nozzles were emptied. Leaving the zone rows in
            // place would show a still-coloured "zone" pointing at a material that is now
            // identical to the rest of the line — a stale, confusing leftover, not a real one.
            project.NozzleZones.Clear();
            project.ExactDensities = false;   // one material to extrude, no longer the pieces
            project.ZoneDensityAdaptDiameters = true;
        });
    }

    /// <summary>
    /// Shared save/report flow for both family generators: warns once about any files that
    /// would be overwritten, then saves each achieved variant and summarizes what happened.
    /// </summary>
    private void SaveFamilyVariants(
        string dialogTitle,
        List<(string Label, LineWeightFamilyCalc.FamilyGenerationResult Result, string SkipReason, string? Warning)> variants,
        Action<FlyLineProject, LineWeightFamilyCalc.FamilyGenerationResult, string>? postProcess = null)
    {
        string folder = Path.GetDirectoryName(_currentProjectPath)!;
        var source = LineFileName.Parse(Path.GetFileNameWithoutExtension(_currentProjectPath)!);

        // Variants whose names come out equal (two densities at the same rounded speed) also
        // carry what tells them apart.
        var nameOf = variants.Select(v => v.Label).Distinct().ToDictionary(l => l, l => source.AsVariant(l).ToString());
        foreach (var twins in nameOf.GroupBy(n => n.Value, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).ToList())
            foreach (var (label, _) in twins)
                nameOf[label] = (source.AsVariant(label) with { DensityGCm3 = LineFileName.Parse(label).DensityGCm3 }).ToString();
        string PathOf(string label) => Path.Combine(folder, SanitizeFileName(nameOf[label]) + ProjectService.FileExtension);
        // The part being changed replaces the source's own, so a variant with the source's class
        // or speed gets the source's very name: it must never be written over the open design.
        bool IsSource(string label) => string.Equals(Path.GetFullPath(PathOf(label)),
            Path.GetFullPath(_currentProjectPath!), StringComparison.OrdinalIgnoreCase);

        var wouldOverwrite = variants
            .Where(v => v.Result.Achieved && !IsSource(v.Label))
            .Select(v => PathOf(v.Label))
            .Where(File.Exists)
            .Select(Path.GetFileName)
            .ToList();
        if (wouldOverwrite.Count > 0)
        {
            var answer = MessageBox.Show(
                $"{wouldOverwrite.Count} file(s) already exist and will be overwritten:\n\n" +
                string.Join("\n", wouldOverwrite) + "\n\nContinue?",
                dialogTitle, MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;
        }

        var generated = new List<string>();
        var generatedPaths = new List<string>();
        var notes     = new List<string>();

        foreach (var (label, result, skipReason, warning) in variants)
        {
            if (!result.Achieved)
            {
                notes.Add($"{label} — {skipReason}");
                continue;
            }

            if (IsSource(label))
            {
                notes.Add($"{label} — not written: it would have this design's own name ({nameOf[label]})");
                continue;
            }

            var project = BuildFamilyMemberProject(result, nameOf[label]);
            postProcess?.Invoke(project, result, label);
            string filePath = PathOf(label);
            ProjectService.Save(project, filePath);
            generated.Add(Path.GetFileName(filePath));
            generatedPaths.Add(filePath);
            if (warning != null) notes.Add($"{label} — {warning}");
        }

        string summary = generated.Count > 0
            ? $"Generated {generated.Count} file(s):\n" + string.Join("\n", generated)
              + $"\n\nFolder:  {folder}"
            : "No files generated.";
        if (notes.Count > 0)
            summary += "\n\nNotes:\n" + string.Join("\n", notes);
        UiStatus = $"{dialogTitle}: {generated.Count} generated";
        var icon = notes.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information;
        if (generated.Count == 0)
        {
            MessageBox.Show(summary, dialogTitle, MessageBoxButton.OK, icon);
            return;
        }
        summary += generated.Count == 1
            ? "\n\nOpen the generated file now? (it opens in a new tab, this design stays open)"
            : "\n\nOpen the generated files now? (each in a new tab, this design stays open)";
        if (MessageBox.Show(summary, dialogTitle, MessageBoxButton.YesNo, icon) == MessageBoxResult.Yes)
            // Each new tab goes right after this one, so open them last-first: the tabs then read
            // in generation order and the first file is the one left in front.
            foreach (var p in Enumerable.Reverse(generatedPaths)) OpenInNewTabRequested?.Invoke(this, p);
    }

    /// <summary>Builds a standalone NC project for one generated family member.</summary>
    /// <summary>The drawn taper, one segment per pair of design nodes, at the design's own density —
    /// the shape a family member is scaled from (never the zone-split pieces, see the callers).</summary>
    private List<ProjectSegment> DrawnSegmentsForFamily() => ProjectSegments
        .OrderBy(s => s.StartCm)
        .Select(seg => new ProjectSegment
        {
            Index = seg.Index, StartCm = seg.StartCm, EndCm = seg.EndCm,
            StartDiameterMm = seg.StartDiameterMm, EndDiameterMm = seg.EndDiameterMm,
            Name = seg.Name, SpecWeightGCm3 = seg.SpecWeightGCm3, IsHead = seg.IsHead,
        }).ToList();

    /// <summary>A one-material variant: M1 carries its density, the other nozzles are emptied —
    /// four nozzles at the same density read as a 4-nozzle line that needs none of them.</summary>
    private static void SingleMaterialNozzles(FlyLineProject project, double density)
    {
        for (int i = 0; i < project.NozzleDefinitions.Count; i++)
        {
            var n = project.NozzleDefinitions[i];
            if (i == 0) { n.DensityGCm3 = density; continue; }
            n.DensityGCm3 = 0;
            n.Label = string.Empty;
        }
    }

    private FlyLineProject BuildFamilyMemberProject(LineWeightFamilyCalc.FamilyGenerationResult result, string name)
    {
        var segs   = result.Segments;
        var remap  = result.RemapCm;

        // Laser-mark-from-tip is a free-text mm value; remap it only if it parses as a number.
        string remappedFromTip = _laserMarkFromTip;
        if (double.TryParse(_laserMarkFromTip, NumberStyles.Float, CultureInfo.InvariantCulture, out double tipMm))
        {
            double newTipMm = remap(tipMm / 10.0) * 10.0;
            remappedFromTip = newTipMm.ToString("0.#", CultureInfo.InvariantCulture);
        }

        return new FlyLineProject
        {
            Version            = 1,
            DensityIsCompound  = true,
            CoreDensityGCm3    = _coreDensityGCm3,
            Name               = name,
            CreatedAt          = DateTime.UtcNow,
            UseSharedDensity   = _useSharedDensity,
            SharedDensityGCm3  = segs.Count > 0 ? segs[0].SpecWeightGCm3 : _sharedDensity,
            IsSinking          = _lineType != LineDensityClass.Floating,
            LineType           = _lineType.ToLabel(),
            IsFullLine         = _isFullLine,
            WaterType          = _waterIsSalt ? "salt" : "fresh",
            WaterTempC         = _waterTempC,
            DesignNodes        = BuildDesignNodesFromSegments(segs),
            DesignLineColorHex = Nozzles.Count > 0 ? Nozzles[0].ColorHex : "DC3232",
            ColorNote          = _colorNote,
            CoreType           = _coreType,
            CoreDiameterMm     = _coreDiameterMm,
            ShowCore           = _showCore,
            LaserMark          = _laserMark,
            LaserMarkFromTipMm = remappedFromTip,
            LaserMarkFromEndMm = _laserMarkFromEnd,
            NozzleDefinitions  = Nozzles.Select(n => new NozzleDefinition
                                 { ColorHex = n.ColorHex, DensityGCm3 = n.DensityGCm3,
                                   Label = n.Label == "N/A" ? string.Empty : n.Label })
                                 .ToList(),
            NozzleZones = NozzleZones.Select(z => new NozzleZone
                          { StartCm = remap(z.StartCm), EndCm = remap(z.EndCm), NozzleIndex = z.NozzleIndex })
                          .ToList(),
            SegmentMetadata = segs.Select(s => new ProjectSegmentMeta
                              {
                                  StartCm    = s.StartCm,
                                  EndCm      = s.EndCm,
                                  Name       = s.Name,
                                  SpecWeight = s.SpecWeightGCm3,
                                  IsHead     = s.IsHead
                              }).ToList(),
            CompTargetSpeedMs       = 0.0,
            ShowCompProfile         = false,
            IsCompensatedDerivative = false,
            // The variant keeps the zones, so also how they are read: without these a prototype's
            // diameters were reshaped on opening and the class came out wrong (31/12/2026).
            ZoneDensityAdaptDiameters = _lastZoneAdaptChoice,
            ExactDensities            = _exactDensities,
        };
    }

    private static List<ProjectDesignNode> BuildDesignNodesFromSegments(List<ProjectSegment> segs)
    {
        var nodes = new List<ProjectDesignNode>();
        if (segs.Count == 0) return nodes;
        var sorted = segs.OrderBy(s => s.StartCm).ToList();
        nodes.Add(new ProjectDesignNode { X = sorted[0].StartCm, Y = sorted[0].StartDiameterMm });
        foreach (var s in sorted)
            nodes.Add(new ProjectDesignNode { X = s.EndCm, Y = s.EndDiameterMm });
        return nodes;
    }

    // Export segments: full segment table with geometry
    private void ExportSegmentsCsv_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectSegments.Count == 0)
        {
            MessageBox.Show("No segments to export. Add at least two nodes.",
                            "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Filter     = "CSV files (*.csv)|*.csv",
            DefaultExt = ".csv",
            FileName   = "flyline_design.csv"
        };
        if (dlg.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine("Segment,Start cm,End cm,Length cm,Start dia mm,End dia mm,Shape,Taper mm/m,Volume cm3");
        foreach (var seg in ProjectSegments)
            sb.AppendLine(FormattableString.Invariant(
                $"{seg.Index},{seg.StartCm:0.0},{seg.EndCm:0.0},{seg.LengthCm:0.0},{seg.StartDiameterMm:0.000},{seg.EndDiameterMm:0.000},{seg.Shape},{seg.TaperMmPerMeter:0.000},{seg.VolumeMm3 / 1000.0:0.00}"));

        double totalCm3 = ProjectSegments.Sum(s => s.VolumeMm3) / 1000.0;
        sb.AppendLine(FormattableString.Invariant($"TOTAL,,,,,,,,{totalCm3:0.00}"));

        File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
        UiStatus = $"Design exported: {ProjectSegments.Count} segments";
        MessageBox.Show($"Exported {ProjectSegments.Count} segments.\n{dlg.FileName}", "Export Design");
    }

    private void SaveNodes_Click(object sender, RoutedEventArgs e)
    {
        if (_segmentNodes.Count == 0)
        {
            MessageBox.Show("No nodes to save.", "Warning",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Filter     = "Node files (*.nodes.csv)|*.nodes.csv|CSV files (*.csv)|*.csv",
            DefaultExt = ".nodes.csv",
            FileName   = "flyline_nodes.nodes.csv"
        };
        if (dlg.ShowDialog() != true) return;

        var sorted = _segmentNodes.OrderBy(n => n.X).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("Position cm,Diameter mm");
        foreach (var node in sorted)
            sb.AppendLine(FormattableString.Invariant($"{node.X:0.0},{node.Y:0.000}"));

        File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
        UiStatus = $"Nodes saved ({sorted.Count})";
    }

    private void LoadNodes_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Node files (*.nodes.csv;*.csv)|*.nodes.csv;*.csv",
            Title  = "Load design nodes"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var lines = File.ReadAllLines(dlg.FileName, Encoding.UTF8)
                            .Where(l => !string.IsNullOrWhiteSpace(l))
                            .Skip(1)  // skip header
                            .ToList();

            var loaded = new List<(double X, double Y)>();

            foreach (var line in lines)
            {
                var parts = line.Split(',');
                if (parts.Length < 2) continue;
                if (double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double x) &&
                    double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double y))
                    loaded.Add((x, y));
            }

            if (loaded.Count == 0)
            {
                MessageBox.Show("No valid nodes found in file.", "Warning",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_segmentNodes.Count > 0)
            {
                var res = MessageBox.Show(
                    $"Replace the {_segmentNodes.Count} existing nodes with the {loaded.Count} loaded nodes?",
                    "Load Nodes", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes) return;
            }

            _segmentNodes.Clear();
            _undoHistory.Clear();
            _segmentNodes.AddRange(loaded);

            RefreshPlot();
            FitAfterRefresh();
            RefreshSegmentTable();
            MarkDirty();
            UiStatus = $"Loaded {loaded.Count} nodes from {Path.GetFileName(dlg.FileName)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error reading file:\n{ex.Message}", "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
    private (double X, double Y)? FindNearestNode(System.Windows.Point screenPos)
    {
        (double X, double Y)? best = null;
        double bestDist = DragHitRadiusPx;

        foreach (var node in _segmentNodes)
        {
            // node.Y is diameter; chart plots it at radius = Y/2
            Pixel nodePx = PlotControl.Plot.GetPixel(new Coordinates(node.X, node.Y / 2.0));
            double dx = nodePx.X - screenPos.X;
            double dy = nodePx.Y - screenPos.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = node;
            }
        }
        return best;
    }

    // Double-click a node to edit its coordinates directly
    private void PlotControl_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;

        var pos = e.GetPosition(PlotControl);
        var hit = FindNearestNode(pos);
        if (!hit.HasValue) return;

        // Cancel any drag that started on the first click of the double-click
        if (_draggingNodeX != null)
        {
            PlotControl.ReleaseMouseCapture();
            _draggingNodeX = null;
        }

        var result = ShowNodeEditDialog(hit.Value.X, hit.Value.Y);
        if (result == null) { e.Handled = true; return; }

        PushUndo();
        _segmentNodes.RemoveAll(n => n.X == hit.Value.X);
        _segmentNodes.RemoveAll(n => n.X == result.Value.cm);
        _segmentNodes.Add((result.Value.cm, result.Value.mm));
        RemapLabelOffset(hit.Value.X, result.Value.cm);
        RemapSegmentMetadata(hit.Value.X, result.Value.cm);

        RefreshPlot();
        RefreshSegmentTable();
        UiStatus = $"Node edited: {result.Value.cm:0.0} cm  Ø {result.Value.mm:0.00} mm  ({_segmentNodes.Count} nodes)";
        e.Handled = true;
    }

    // Small modal dialog for editing a node's coordinates
    private (double cm, double mm)? ShowNodeEditDialog(double currentCm, double currentMm)
    {
        var win = new Window
        {
            Title  = "Edit Node",
            Width  = 260,
            Height = 145,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner       = Window.GetWindow(this),
            ResizeMode  = ResizeMode.NoResize,
            ShowInTaskbar = false
        };

        var grid = new Grid { Margin = new Thickness(12, 10, 12, 10) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());

        var addLabel = (string text, int row) =>
        {
            var lbl = new System.Windows.Controls.Label
            {
                Content = text,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
                Padding = new Thickness(0, 2, 8, 2)
            };
            Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0);
            grid.Children.Add(lbl);
        };
        var addBox = (string text, int row) =>
        {
            var tb = new TextBox
            {
                Text = text,
                Margin = new Thickness(0, 2, 0, 2),
                VerticalContentAlignment = System.Windows.VerticalAlignment.Center
            };
            Grid.SetRow(tb, row); Grid.SetColumn(tb, 1);
            grid.Children.Add(tb);
            return tb;
        };

        addLabel("Position (cm):", 0);
        var txtCm = addBox(currentCm.ToString("0.0", CultureInfo.InvariantCulture), 0);

        addLabel("Diameter (mm):", 1);
        var txtMm = addBox(currentMm.ToString("0.000", CultureInfo.InvariantCulture), 1);

        var btnPanel = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right
        };
        var btnOk     = new Button { Content = "OK",     Width = 64, IsDefault = true,
                                     Margin = new Thickness(0, 0, 6, 0) };
        var btnCancel = new Button { Content = "Cancel", Width = 64, IsCancel = true };
        btnPanel.Children.Add(btnOk);
        btnPanel.Children.Add(btnCancel);
        Grid.SetRow(btnPanel, 3); Grid.SetColumnSpan(btnPanel, 2);
        grid.Children.Add(btnPanel);

        win.Content = grid;

        bool confirmed = false;
        btnOk.Click     += (_, _) => { confirmed = true; win.Close(); };
        btnCancel.Click += (_, _) => win.Close();

        win.Loaded += (_, _) => { txtCm.Focus(); txtCm.SelectAll(); };
        try { win.ShowDialog(); }
        finally { win.Close(); }

        if (!confirmed) return null;

        if (!double.TryParse(txtCm.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double cm) ||
            !double.TryParse(txtMm.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double mm))
        {
            MessageBox.Show("Invalid values.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }

        return (Math.Round(cm, 1), Math.Round(mm, 3));
    }

    private static double InterpolateSegment(List<(double X, double Y)> nodes, double x)
    {
        if (x <= nodes[0].X)  return nodes[0].Y;
        if (x >= nodes[^1].X) return nodes[^1].Y;
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            if (x >= nodes[i].X && x <= nodes[i + 1].X)
            {
                double t = (x - nodes[i].X) / (nodes[i + 1].X - nodes[i].X);
                return nodes[i].Y + t * (nodes[i + 1].Y - nodes[i].Y);
            }
        }
        return nodes[^1].Y;
    }

    private async Task<bool> Send(string cmd) => await _vm.SendCommandAsync(cmd);

    // Connection
    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (!CanTakeGauge()) return;
        UiStatus = "Connecting...";
        await _vm.ConnectAsync(initiatedByUser: true);
        UiStatus = "Connection requested";
    }

    private async void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        await _vm.DisconnectAsync();
        UiStatus = "Disconnected";
    }

    // Motor / scan commands
    private static readonly System.Net.Http.HttpClient EncoderHttp = new() { Timeout = TimeSpan.FromSeconds(3) };

    /// <summary>
    /// Device position in cm read from /encoder, or null if it cannot be read. The live {"cm"} messages
    /// arrive only while scanning or during a GOTOPOS, so after a FAST rewind MeasuredLengthCm is stale:
    /// the scan-start check asks the device instead.
    /// </summary>
    private async Task<double?> ReadDevicePositionCmAsync()
    {
        try
        {
            var b = _vm.Settings.Backend;
            var json = await EncoderHttp.GetStringAsync($"http://{b.Host}:{b.HttpPort}/encoder");
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("cm", out var cm) ? cm.GetDouble() : null;
        }
        catch { return null; }
    }

    private async void StartScan_Click(object sender, RoutedEventArgs e)
    {
        // 18/12/2026: a scan was started by mistake without Reset Position and every point came out
        // 3638 cm too far (SA Med #5, fixed by hand in the file). Ask before starting away from zero.
        // If the position cannot be read the scan starts as before: the check must never block a scan.
        var pos = await ReadDevicePositionCmAsync();
        bool fromZero = pos is not double p0 || Math.Abs(p0) < 1.0;
        bool needResetPos = false;
        if (pos is double cmNow && Math.Abs(cmNow) >= 1.0)
        {
            var answer = MessageBox.Show(
                $"The position is {cmNow:0.0} cm, not 0.\n\n" +
                "Yes = start the scan from 0\n" +
                "No = start from here (e.g. resuming a scan)\n" +
                "Cancel = do not start",
                "Start Scan", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
            if (answer == MessageBoxResult.Cancel) { UiStatus = "Scan not started"; return; }
            fromZero = needResetPos = answer == MessageBoxResult.Yes;
        }

        // Nothing here but a scan still in the gauge (no longer loaded at start-up): never lose it, nor
        // let its tail end up in the new one.
        if (_vm.Points.Count == 0 && await _vm.ReadGaugeScanCountAsync() is > 1 and var stored)
        {
            if (!fromZero) await RecoverGaugeScanAsync();   // resuming: its first part is in the gauge
            else
            {
                var old = MessageBox.Show(
                    $"The gauge still holds the last scan ({stored} points).\n\n" +
                    "Yes = delete it and start the new scan\n" +
                    "No = do not start: show me that scan\n" +
                    "Cancel = do not start",
                    "Start Scan", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
                if (old == MessageBoxResult.No) { await RecoverGaugeScanAsync(); return; }
                if (old != MessageBoxResult.Yes) { UiStatus = "Scan not started"; return; }
                if (!await Send("reset")) { UiStatus = "Reset All not sent — scan not started"; return; }
                _vm.GaugeScanCleared();
                needResetPos = false;   // reset also zeroes the position
                fromZero = false;       // nothing left to ask about
                _vm.AppendLog("Reset All prima dello scan (scan in memoria cancellato)");
            }
        }

        // 18/12/2026 (same day): Yes sent only resetpos, so the previous scan (4075 points) stayed in the app
        // and on the master and the new run overwrote it cm by cm — point count frozen, chart apparently not
        // moving. A run from 0 over old points now asks whether to clear them first (= Reset All).
        if (fromZero && _vm.Points.Count > 0)
        {
            var clear = MessageBox.Show(
                $"The previous scan ({_vm.Points.Count} points) is still loaded" + (_isDirty ? " and NOT SAVED" : "") + ".\n" +
                "A scan from 0 overwrites it centimetre by centimetre.\n\n" +
                "Yes = delete it (app and master) and start a new scan\n" +
                "No = keep it and scan over it\n" +
                "Cancel = do not start (save the project first)",
                "Start Scan", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
            if (clear == MessageBoxResult.Cancel) { UiStatus = "Scan not started"; return; }
            if (clear == MessageBoxResult.Yes)
            {
                // The tab shows an archived line: the new scan is another one, it must not be saved over it.
                if (_archiveLine is { Id: > 0 })
                {
                    NewAnalysisHere();
                    if (_archiveLine != null) { UiStatus = "Scan not started"; return; }   // cancelled
                }
                if (!await Send("reset")) { UiStatus = "Reset All not sent — scan not started"; return; }
                _vm.ClearAllData();
                _vm.GaugeScanCleared();
                MarkDirty();
                needResetPos = false;   // reset also zeroes the position
                _vm.AppendLog("Reset All prima dello scan (scan precedente cancellato)");
            }
        }

        if (needResetPos)
        {
            if (!await Send("resetpos")) { UiStatus = "Reset Position not sent — scan not started"; return; }
            _vm.AppendLog($"Reset Position prima dello scan (era a {pos:0.0} cm)");
        }

        if (!await Send("motor scan"))
        {
            UiStatus = "SCAN not sent — check the ESP32 connection";
            return;
        }
        _vm.ScanStartedHere = true;

        if (!await Send("scan_on"))
        {
            UiStatus = "Motor command sent, but scan receiving could not be enabled";
            return;
        }

        UiStatus = "SCAN sent";
    }

    // Discard acquired scan data only (no device command) so a fresh scan can be run.
    // Design nodes, segments and settings are kept intact.
    private void ClearScan_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Points.Count == 0)
        {
            UiStatus = "No scan data to clear";
            return;
        }

        if (_kind == TabKind.Project)
        {
            if (MessageBox.Show("Remove the reference line from this project?\n\nThe design is kept; the archived line is not touched.",
                    "Remove reference", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            _vm.ClearAllData();
            _templateLineUid = null;
            _referenceArchived = false;
            _measuredLine = null;
            RefreshMeasuredLine();
            ApplyKindUi();
            MarkDirty();
            RefreshStatusBar();
            UiStatus = "Reference line removed";
            return;
        }

        var answer = MessageBox.Show(
            $"Discard the current scan ({_vm.Points.Count} points) so you can run a new one?",
            "Clear Scan", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        _vm.ClearAllData();
        MarkDirty();
        RefreshStatusBar();
        UiStatus = "Scan cleared — ready for a new scan";
    }

    private async void Stop_Click(object sender, RoutedEventArgs e)
    {
        await Send("motor stop");
        await Send("scan_off");
        UiStatus = "STOP sent";
    }

    private async void ScanOn_Click(object sender, RoutedEventArgs e)
    {
        _vm.ScanStartedHere = true;
        await Send("scan_on");

        // Receiving off never stopped the encoder, only the recording, so any line fed through
        // meanwhile is already in the position. Enabling here means the scan starts from there and
        // every point carries that head start — the one failure that looks like a measurement error
        // and is not. Said plainly rather than left to be noticed later in the chart.
        double at = _vm.MeasuredLengthCm;
        UiStatus = Math.Abs(at) < 0.5
            ? "Receiving ON — position 0"
            : $"Receiving ON at {at:0.0} cm — the scan starts from here. Reset Position first for a run from zero.";
    }

    private async void ScanOff_Click(object sender, RoutedEventArgs e)
    {
        await Send("scan_off");
        UiStatus = "Receiving OFF";
    }

    private async void FastS_Click(object sender, RoutedEventArgs e)
    {
        await Send("motor fast_s");
        UiStatus = "FAST same direction";
    }

    private async void FastO_Click(object sender, RoutedEventArgs e)
    {
        await Send("motor fast_o");
        UiStatus = "FAST opposite direction";
    }

    private async void MotorStatus_Click(object sender, RoutedEventArgs e)
    {
        await Send("motor status");
        UiStatus = "Motor status requested";
    }

    // Tools

    /// <summary>
    /// Zeroes the length without clearing the scan — the device's own "resetpos", which the app
    /// could not reach before: its only reset was the destructive one.
    ///
    /// Worth a button of its own because the position is what a measured run is referenced to. A run
    /// started from a stale position reads short by exactly that stale amount, and nothing says so:
    /// a 100 cm run once read 98 for this reason alone, while the same rig over 1000 cm read 1000.
    /// </summary>
    private async void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        await Send("resetpos");
        UiStatus = "Position zeroed — scan data kept";
    }

    // "Reset All": the device's destructive "reset" (position to 0 AND its stored points cleared)
    // plus the app's scan. Was "Clear Chart" with no confirmation — the most destructive of the
    // three buttons and the only one that never asked.
    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            "Zero the position and delete the scan data in the app AND on the master" +
            (_vm.Points.Count > 0 ? $" ({_vm.Points.Count} points)" : "") + "?\n\n" +
            "Your design (nodes, segments, colours) is kept.\n" +
            "To zero the position only, use Reset Position.",
            "Reset All", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        if (await Send("reset")) _vm.GaugeScanCleared();
        _vm.ClearAllData();
        MarkDirty();
        UiStatus = "Position zeroed and chart cleared";
    }

    private async void ReadRaw_Click(object sender, RoutedEventArgs e)
    {
        await Send("readraw");
        _vm.AppendLog("Note: readraw response appears on the device serial console");
        UiStatus = "Raw read requested";
    }

    private async void SetDisplayZero_Click(object sender, RoutedEventArgs e)
    {
        await Send("setdisplayzero");
        UiStatus = "Display zero set";
    }

    private async void ResetOffset_Click(object sender, RoutedEventArgs e)
    {
        await Send("resetoffset");
        UiStatus = "Offset reset";
    }

    private async void SetOffset_Click(object sender, RoutedEventArgs e)
    {
        var input = Microsoft.VisualBasic.Interaction.InputBox(
            "Enter offset value in mm (use dot as decimal separator):",
            "Set Offset",
            "0.00");

        if (string.IsNullOrWhiteSpace(input)) return;

        if (TryParseDouble(input, out var offset))
        {
            await Send($"setoffset {offset.ToString("0.000", CultureInfo.InvariantCulture)}");
            UiStatus = $"Offset set: {offset:0.000} mm";
        }
        else
        {
            MessageBox.Show("Invalid value. Use dot as decimal separator (e.g. 0.25).",
                            "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // GOTOPOS: dialog, cursor and chart menu in MainWindow.Goto.cs

    // CSV import / export
    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter      = "CSV files (*.csv)|*.csv",
            DefaultExt  = ".csv",
            FileName    = "flyline_scan_export.csv"
        };
        if (dlg.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine("Lunghezza cm,Diametro mm");
        var orderedPoints = _vm.Points.OrderBy(p => p.X).ToList();
        var displayedYs = GetDisplayedSeries(orderedPoints);
        for (int i = 0; i < orderedPoints.Count; i++)
        {
            var p = orderedPoints[i];
            sb.AppendLine(FormattableString.Invariant($"{p.X:0.0},{displayedYs[i]:0.000}"));
        }

        File.WriteAllText(dlg.FileName, sb.ToString());
        UiStatus = "CSV exported";
        MessageBox.Show($"CSV exported to:\n{dlg.FileName}");
    }

    private void ExportPng_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter     = "PNG files (*.png)|*.png",
            DefaultExt = ".png",
            FileName   = "flyline_plot.png"
        };
        if (dlg.ShowDialog() != true) return;

        PlotControl.Plot.SavePng(dlg.FileName, 1400, 800);
        UiStatus = "PNG exported";
        MessageBox.Show($"PNG exported to:\n{dlg.FileName}");
    }

    private void ImportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter      = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*",
            Multiselect = false,
            Title       = "Import comparison CSV"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var series = LoadImportedSeries(dlg.FileName);
            _importedSeries.Add(series);
            _lastImportedFile = Path.GetFileName(dlg.FileName);
            UiStatus = $"CSV imported: {series.Name} ({series.Xs.Length} points)";
            RefreshPlot();
            FitAfterRefresh();
            MarkDirty();
            MessageBox.Show($"CSV imported: {series.Name} ({series.Xs.Length} points)", "Import CSV");
        }
        catch (Exception ex)
        {
            UiStatus = "CSV import error";
            MessageBox.Show("CSV import error:\n" + ex.Message, "Error");
        }
    }

    /// <summary>
    /// Loads another .flp project as comparison overlays: its design profile
    /// (from nodes) and/or its scan trace are added to _importedSeries, so they
    /// render, list in the legend and clear exactly like imported CSVs.
    /// </summary>
    private void OverlayProject_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter           = ProjectService.FileFilter,
            Title            = "Overlay project for comparison",
            InitialDirectory = ProjectService.DefaultProjectFolder
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var proj      = ProjectService.Load(dlg.FileName);
            bool hasDesign = proj.DesignNodes.Count >= 2;
            bool hasScan   = proj.ScanPoints.Count > 0;

            if (!hasDesign && !hasScan)
            {
                MessageBox.Show("The selected project contains no design nodes and no scan points.",
                                "Overlay Project", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var selection = OverlaySelection.Both;
            if (hasDesign && hasScan)
            {
                var choiceDlg = new OverlaySelectDialog(proj.Name) { Owner = Window.GetWindow(this) };
                if (choiceDlg.ShowDialog() != true) return;
                selection = choiceDlg.Selection;
            }
            else
            {
                selection = hasDesign ? OverlaySelection.Design : OverlaySelection.Scan;
            }

            int added = 0;

            if (hasDesign && selection is OverlaySelection.Design or OverlaySelection.Both)
            {
                var sorted = proj.DesignNodes.OrderBy(n => n.X).ToList();
                _importedSeries.Add(new ImportedSeries
                {
                    Name  = $"{proj.Name} (design)",
                    Xs    = sorted.Select(n => n.X).ToArray(),
                    Ys    = sorted.Select(n => n.Y).ToArray(),
                    Color = PickImportColor(_importedSeries.Count)
                });
                added++;
            }

            if (hasScan && selection is OverlaySelection.Scan or OverlaySelection.Both)
            {
                var pts = proj.ScanPoints.Where(p => proj.MeasuredLine?.InRange(p.X) ?? true).OrderBy(p => p.X).ToList();
                _importedSeries.Add(new ImportedSeries
                {
                    Name  = $"{proj.Name} (scan)",
                    Xs    = pts.Select(p => p.X).ToArray(),
                    Ys    = pts.Select(p => p.FilteredY).ToArray(),
                    Color = PickImportColor(_importedSeries.Count)
                });
                added++;
            }

            _lastImportedFile = Path.GetFileName(dlg.FileName);
            RefreshPlot();
            FitAfterRefresh();
            RefreshStatusBar();
            MarkDirty();
            UiStatus = $"Overlay loaded: {proj.Name}  ({added} series)";
        }
        catch (Exception ex)
        {
            UiStatus = "Overlay import error";
            MessageBox.Show("Could not load project overlay:\n" + ex.Message, "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // Chart controls
    private void FitPlot_Click(object sender, RoutedEventArgs e)
    {
        PlotControl.Plot.Axes.AutoScale();
        PlotControl.Refresh();
        UiStatus = "Axes fitted";
    }

    private void ClearImported_Click(object sender, RoutedEventArgs e)
    {
        if (_importedSeries.Count == 0)
        {
            UiStatus = "No overlays to remove";
            return;
        }

        // With multiple overlays, let the user confirm what gets removed
        if (_importedSeries.Count > 1)
        {
            string names = string.Join("\n", _importedSeries.Select(s => "  • " + s.Name));
            var answer = MessageBox.Show(
                $"Remove all {_importedSeries.Count} overlays?\n\n{names}",
                "Clear Overlays", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;
        }

        int removed = _importedSeries.Count;
        _importedSeries.Clear();
        _lastImportedFile = "-";
        RefreshPlot();
        MarkDirty();
        UiStatus = $"Removed {removed} overlay(s)";
    }

    private void ShowScanBtn_Click(object sender, RoutedEventArgs e)
    {
        SetShowScanLayer(!_showScanLayer, updateToggle: true);
        RefreshPlot();
        UiStatus = _showScanLayer ? "Scan layer visible" : "Scan layer hidden";
    }

    private void ShowDesignLayer_Click(object sender, RoutedEventArgs e)
    {
        _showDesignLayer = ShowDesignToggle.IsChecked ?? true;
        RefreshPlot();
        UiStatus = _showDesignLayer ? "Design layer visible" : "Design layer hidden";
    }

    private void ShowSinkMap_Click(object sender, RoutedEventArgs e)
    {
        _showSinkSpeedMap = SinkMapToggle.IsChecked ?? false;
        RefreshPlot();
        UiStatus = _showSinkSpeedMap ? "Sink speed map ON" : "Sink speed map OFF";
    }


    /// <summary>
    /// "C e NC sono due file distinti, completamente": compensating no longer switches this window
    /// into a preview of the result. It asks for a target speed, solves the profile, writes it to
    /// its own sibling IsoSink file and restores this design exactly as it was — same flow as the family
    /// generators, so an IsoSink profile only ever exists as a file on disk.
    /// </summary>
    private void Compensate_Click(object sender, RoutedEventArgs e) => RunCompensate(null, null);

    /// <param name="presetIns">Initial target speed (in/s); null = the fastest section's.</param>
    /// <param name="presetDensities">Initial density count; null = the last one chosen.</param>
    private void RunCompensate(double? presetIns, int? presetDensities)
    {
        const string title = "Compensate";

        if (ProjectSegments.Count == 0)
        {
            MessageBox.Show("No segments to compensate — draw design nodes first.",
                            title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (ProjectSegments.All(s => s.SpecWeightGCm3 <= 0))
        {
            MessageBox.Show("Set the material density (g/cm³) first — compensation needs it.",
                            title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_currentProjectPath == null)
        {
            MessageBox.Show("Save the project first — the IsoSink file is named after it.",
                            title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        UpdateSinkingSpeeds(); // refreshes _compMinSpeedMs / _compMaxSpeedMs
        if (_compMaxSpeedMs <= 0)
        {
            MessageBox.Show("No section has a valid sink speed — set the material density first.",
                            title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // The physics pass solves the whole line from the base material and the drawn diameters,
        // so it cannot carry a zone's own material over into the result.
        if (_zoneDerivedComp && NozzleZones.Any(z => z.EndCm > z.StartCm))
        {
            var proceed = MessageBox.Show(
                "This design has zones with their own material.\n\n" +
                (_lastZoneAdaptChoice
                    ? "A target-speed compensation re-solves the whole line from the base material (M1) " +
                      "and the drawn diameters, so the zone materials will NOT appear in the IsoSink file.\n\n"
                    : "A target-speed compensation keeps the mass each section has now, but with new materials and " +
                      "diameters: the zone materials will NOT appear in the IsoSink file.\n\n") +
                "Continue anyway?",
                title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (proceed != MessageBoxResult.Yes) return;
        }

        // Every nozzle is one compound (density + colour). The design's colour zones are kept in
        // the IsoSink file when (material, colour) pairs fit in 4 nozzles — the dialog shows, per density
        // count, how many nozzles the line would need; checked again below, after the choice.
        var colorZones = NozzleZones
            .Where(z => z.EndCm > z.StartCm && z.NozzleIndex > 0 && z.NozzleIndex < Nozzles.Count
                        && !string.Equals(Nozzles[z.NozzleIndex].ColorHex, Nozzles[0].ColorHex, StringComparison.OrdinalIgnoreCase))
            .ToList();

        string folder   = Path.GetDirectoryName(_currentProjectPath)!;
        // Commercial name + sink rate + IsoSink + class (see LineFileName). Fewer than 4 nozzles
        // adds " 3noz" / " 2noz", so files at the same speed don't overwrite each other.
        var source = LineFileName.Parse(Path.GetFileNameWithoutExtension(_currentProjectPath)!);
        string NameFor(double ips, int n) => source.AsIsoSink(ips, n).ToString();

        var dlg = new CompensateDialog(
            _compMinSpeedMs * 39.3701,
            _compMaxSpeedMs * 39.3701,
            presetIns ?? _compMaxSpeedMs * 39.3701,
            Math.Clamp(presetDensities ?? _vm.Settings.Design.CompNozzleCount, 2, 4),
            (ips, n) => SanitizeFileName(NameFor(ips, n)) + ProjectService.FileExtension,
            ips => PreviewCompensationErrors(ips / 39.3701),
            hasColorZones: colorZones.Count > 0)
        { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true) return;

        double targetIns   = dlg.SelectedSpeedIns;
        double targetMs    = targetIns / 39.3701;
        int    nozzleCount = dlg.SelectedNozzleCount;
        _vm.Settings.Design.CompNozzleCount = nozzleCount;
        _vm.SaveSettings();

        // Colour zones: kept when the (material, colour) pairs fit in 4 nozzles, else the IsoSink line
        // falls back to one colour (M1's) — said, never silent.
        bool keepColors = false;
        if (colorZones.Count > 0)
        {
            int needed = PreviewCompensationErrors(targetMs)[nozzleCount - 2].Nozzles;
            keepColors = needed <= 4;
            if (!keepColors)
            {
                string list = string.Join("\n", colorZones.Select(z =>
                    $"  • M{z.NozzleIndex + 1} #{Nozzles[z.NozzleIndex].ColorHex.ToUpperInvariant()}  {z.StartCm:0}–{z.EndCm:0} cm"));
                var proceed = MessageBox.Show(
                    "This design has color zones:\n" + list + "\n\n" +
                    $"With {nozzleCount} densities they would need {needed} nozzles (each nozzle is one density in one color, " +
                    "and a color zone crossing two densities needs two). Only 4 exist, so the whole IsoSink line " +
                    $"will be #{Nozzles[0].ColorHex.ToUpperInvariant()} (M1).\n\n" +
                    "Choose fewer nozzles in the dialog to keep the colors.\n\nContinue with one color?",
                    title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
                if (proceed != MessageBoxResult.Yes) return;
            }
        }
        string compName  = NameFor(targetIns, nozzleCount);
        string compPath  = Path.Combine(folder,
            SanitizeFileName(compName) + ProjectService.FileExtension);

        // Only if this (NC) design is itself named "IsoSink": never write over the open file.
        if (string.Equals(Path.GetFullPath(compPath), Path.GetFullPath(_currentProjectPath), StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show($"The IsoSink file would have this design's own name:\n{Path.GetFileName(compPath)}\n\n" +
                            "Rename this design first (without \"IsoSink\").",
                            title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (File.Exists(compPath))
        {
            var answer = MessageBox.Show(
                $"{Path.GetFileName(compPath)} already exists and will be overwritten.\n\nContinue?",
                title, MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;
        }

        WriteCompensatedFile(compPath, compName, targetIns, targetMs, nozzleCount, keepColors, title);
    }

    /// <summary>
    /// Solves the compensation, saves it as its own file, then puts this design back exactly as it
    /// was — segments, nozzle materials, zone profile and dirty flag included. Nothing about the
    /// open project changes; the only output is the file.
    /// </summary>
    private void WriteCompensatedFile(string compPath, string compName,
                                      double targetIns, double targetMs, int nozzleCount,
                                      bool keepColors, string title)
    {
        // Snapshot everything the solve is about to overwrite in place
        var savedNozzles = Nozzles.Select(n => (n.ColorHex, n.Label, n.DensityGCm3)).ToList();
        bool savedZoneComp   = _zoneDerivedComp;
        bool savedDirty      = _isDirty;
        double savedTargetMs = _compTargetSpeedMs, savedTargetIns = _compTargetSpeedIns;

        int compCount;
        bool anyClamped;
        double worstSpeedErrIns;
        double[] usedDensities = Array.Empty<double>();
        int usedNozzles = 0;
        double minWallMm = double.NaN, minWallAtCm = 0; // thinnest coating wall of the solved line
        try
        {
            _compTargetSpeedMs  = targetMs;
            _compTargetSpeedIns = targetIns;
            _zoneDerivedComp    = false; // the target-speed pass supersedes the zone-based profile
            _compColorAt        = keepColors ? NcColorAt() : null; // read before the nozzles are overwritten
            (compCount, anyClamped) = ComputeCompensationSlices(targetMs);
            if (compCount == 0)
            {
                MessageBox.Show("Compensation produced no sections — set the material density first.",
                                title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // The ideal continuous solve above needs an unbounded number of materials — no real
            // line can be extruded that way. Constrain it to a handful of real, manufacturable
            // materials (the 2–4 nozzles chosen in the dialog), leaving every
            // slice's diameter exactly as the continuous solve produced it (never touched by the
            // quantization) so the saved taper has no diameter discontinuity anywhere, including at
            // material boundaries — the achieved speed absorbs the discretization error instead.
            // Quantization re-flags clamped slices against the REAL assigned material, superseding
            // the continuous-solve flag ComputeCompensationSlices returned above.
            (anyClamped, worstSpeedErrIns) = QuantizeCompensationToRealMaterials(targetMs, nozzleCount);
            usedDensities = _compMaterialDensities?.ToArray() ?? Array.Empty<double>();
            usedNozzles   = _compCompounds?.Length ?? usedDensities.Length;
            if (LineCore.Current is CoreModel core)
                foreach (var seg in ProjectSegments.Where(s => s.HasCompensation))
                    for (int i = 0; i < seg.CompSliceDiamsMm.Length; i++)
                    {
                        double w = (seg.CompSliceDiamsMm[i] - core.DiameterMm) / 2.0;
                        if (double.IsNaN(minWallMm) || w < minWallMm) { minWallMm = w; minWallAtCm = seg.StartCm + seg.CompSliceXsCm[i]; }
                    }

            // The IsoSink file's material list is the quantized density gradient, not this design's
            // nozzles — sync it in so BuildProjectObject picks it up, then restore below.
            SyncNozzleDensitiesFromComp();

            var compProject = BuildCompensatedSnapshotProject(new List<ImportedSeries>(), compName);
            ProjectService.Save(compProject, compPath);
            RecentFilesService.Add(compPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not write the IsoSink file:\n{ex.Message}",
                            title, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        finally
        {
            // Back to a pure NC design: drop the solved slices, then rebuild whatever profile this
            // design actually had. The nozzle restore comes last on purpose — UpdateCompModeUI has
            // its own NC-restore branch, and the values snapshotted here are the authoritative ones.
            foreach (var seg in ProjectSegments) seg.ClearCompensation();
            _zoneDerivedComp    = savedZoneComp;
            _compMaterialDensities = null;
            _compCompounds      = null;
            _compColorAt        = null;
            _compTargetSpeedMs  = savedTargetMs;
            _compTargetSpeedIns = savedTargetIns;
            // The zone profile is rebuilt from the nozzle densities: put the design's own back first, or
            // it is solved with the IsoSink file's (wrong masses on screen until the next edit).
            for (int i = 0; i < savedNozzles.Count && i < Nozzles.Count; i++)
                Nozzles[i].DensityGCm3 = savedNozzles[i].DensityGCm3;
            if (savedZoneComp) MaybeApplyZoneDensityChange(forcePrompt: false);
            UpdateSinkingSpeeds();
            UpdateCompModeUI();
            for (int i = 0; i < savedNozzles.Count && i < Nozzles.Count; i++)
            {
                Nozzles[i].ColorHex    = savedNozzles[i].ColorHex;
                Nozzles[i].Label       = savedNozzles[i].Label;
                Nozzles[i].DensityGCm3 = savedNozzles[i].DensityGCm3;
            }
            NozzleDefsGrid?.Items.Refresh();
            UpdateNozzleBadge();
            RefreshSegmentTable();
            RefreshPlot();
            _isDirty = savedDirty; // the design itself never changed
            UpdateProjectTitle();
        }

        string clampWarn = anyClamped
            ? $"\n\n⚠ One or more sections hit a compound limit (floor {SinkingSpeedCalc.RhoFloor:0.00} or ceiling {SinkingSpeedCalc.RhoCeiling:0.00} g/cm³) — their diameter, and so their actual speed, departs further from the target than the rest. At the ceiling the target is out of reach there: the core takes too much of the section."
            : string.Empty;
        // Two densities that coincide at 2 decimals were merged into one material: the line has
        // fewer densities than were chosen. Said, with the nozzles it leaves free for colours.
        string mergeWarn = string.Empty;
        if (usedDensities.Length > 0 && usedDensities.Length < nozzleCount)
        {
            int free = Math.Max(0, 4 - usedNozzles);
            mergeWarn = $"\n\n⚠ {nozzleCount} densities were chosen, but at 2 decimals only {usedDensities.Length} are distinct " +
                        $"({string.Join(" / ", usedDensities.Select(d => d.ToString("0.00")))} g/cm³): some nozzles would have had " +
                        $"the same density, so they were merged — this line is the same as with {usedDensities.Length} densities." +
                        (free > 0 ? $" {free} nozzle{(free > 1 ? "s are" : " is")} free and can be used to differentiate colors." : "");
        }
        // Core + coating: a section squeezed onto its core leaves a coating too thin to extrude.
        string wallWarn = !double.IsNaN(minWallMm) && minWallMm < LineCore.MinCoatWallMm
            ? $"\n\n⚠ Thinnest coating wall {minWallMm:0.000} mm per side at {minWallAtCm:0} cm (core {LineCore.Current?.DiameterMm:0.00} mm) — " +
              $"below {LineCore.MinCoatWallMm:0.00} mm it may not be buildable. Use a thinner core or a slower target."
            : string.Empty;
        UiStatus = $"IsoSink file saved: {Path.GetFileName(compPath)}  ({targetIns:0.000} in/s, worst deviation {worstSpeedErrIns:0.000} in/s)";
        var openIt = MessageBox.Show(
            $"IsoSink file saved.\n\n" +
            $"Name:    {Path.GetFileName(compPath)}\n" +
            $"Folder:  {Path.GetDirectoryName(compPath)}\n\n" +
            $"{compCount} section(s) compensated toward {targetIns:0.000} in/s, using at most 4 real materials, " +
            $"with a {NozzleTransitionCm:0} cm transition wherever one nozzle hands over to the next.\n" +
            $"Diameters stay close to the original taper (mass-conserving, same rule as a zone) — actual " +
            $"sink speed is an approximation, worst deviation {worstSpeedErrIns:0.000} in/s.\n" +
            "This design is unchanged — open the IsoSink file to see or print the IsoSink profile." +
            clampWarn + mergeWarn + wallWarn +
            "\n\nOpen the IsoSink file now? (it opens in a new tab, this design stays open)",
            title, MessageBoxButton.YesNo,
            anyClamped || mergeWarn.Length > 0 || wallWarn.Length > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        if (openIt == MessageBoxResult.Yes) OpenInNewTabRequested?.Invoke(this, compPath);
    }

    private void AutoFitToggle_Click(object sender, RoutedEventArgs e)
    {
        bool isChecked = AutoFitToggle.IsChecked ?? true;
        _autoFitEnabled = isChecked;
        _vm.Settings.Chart.AutoFit = _autoFitEnabled;
        _vm.SaveSettings();
        RefreshPlot();
        UiStatus = _autoFitEnabled ? "Auto-fit ON" : "Auto-fit OFF";
    }

    private void SmoothingToggle_Click(object sender, RoutedEventArgs e)
    {
        bool enabled = SmoothingToggle.IsChecked ?? true;
        _vm.SmoothingEnabled = enabled;
        RefreshPlot();
        UiStatus = enabled ? "Smoothing EMA ON" : "Smoothing EMA OFF";
    }

    private void SmoothingAlphaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_chartControlsInitialized || !IsLoaded)
            return;

        double alpha = Math.Round(e.NewValue, 2);
        if (Math.Abs(_vm.Settings.Chart.SmoothingAlpha - alpha) < 0.0001)
            return;

        _vm.Settings.Chart.SmoothingAlpha = alpha;
        _vm.SaveSettings();
        RefreshStatusBar();
        RefreshPlot();
        UiStatus = $"Smoothing alpha = {alpha:0.00}";
    }

    private void ResetSmoothingAlpha_Click(object sender, RoutedEventArgs e)
    {
        SmoothingAlphaSlider.Value = 0.10;
        UiStatus = "Smoothing alpha reset to 0.10";
    }

    private void LineWidthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_chartControlsInitialized || !IsLoaded)
            return;

        int lineWidth = (int)Math.Round(e.NewValue);
        if (_vm.Settings.Chart.LineWidth == lineWidth)
            return;

        _vm.Settings.Chart.LineWidth = lineWidth;
        _vm.SaveSettings();
        RefreshStatusBar();
        RefreshPlot();
        UiStatus = $"Line width = {lineWidth}";
    }

    private void FilteredOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_chartControlsInitialized || !IsLoaded)
            return;

        double opacity = Math.Round(e.NewValue, 2);
        if (Math.Abs(_vm.Settings.Chart.FilteredOpacity - opacity) < 0.0001)
            return;

        _vm.Settings.Chart.FilteredOpacity = opacity;
        _vm.SaveSettings();
        RefreshStatusBar();
        RefreshPlot();
        UiStatus = $"Filtered opacity = {opacity:0.00}";
    }

    private void RawOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_chartControlsInitialized || !IsLoaded)
            return;

        double opacity = Math.Round(e.NewValue, 2);
        if (Math.Abs(_vm.Settings.Chart.RawOpacity - opacity) < 0.0001)
            return;

        _vm.Settings.Chart.RawOpacity = opacity;
        _vm.SaveSettings();
        RefreshStatusBar();
        RefreshPlot();
        UiStatus = $"Raw opacity = {opacity:0.00}";
    }

    // Settings
    private void FitView_Click(object sender, RoutedEventArgs e)
    {
        FitAfterRefresh();
    }

    private void SegmentsDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit) return;
        // A loaded compensated snapshot shows grouped zone rows here (DisplaySegments), not the
        // real per-slice ProjectSegments — editing one wouldn't map back to real geometry, and this
        // file is meant to be read-only baked data anyway (edit the NC source instead).
        if (_isCompensatedDerivative) return;
        if (e.Row.Item is not ProjectSegment seg) return;
        if (e.EditingElement is not TextBox tb) return;

        string text    = tb.Text.Trim();
        int    colIdx  = SegmentsDataGrid.Columns.IndexOf(e.Column);

        // Column layout (see MainWindow.xaml): 0=#, 1=Head, 2=Name, 3=Length, 4=Volume(RO),
        // 5=Mass(RO), 6=Start Ø, 7=End Ø, 8=Shape(RO), 9=Taper(RO), 10=Sp.W., 11=Sink(RO),
        // 12-16=Comp.* (RO). These indices drifted out of sync with the switch below once Length/
        // Volume/Mass were inserted at 3-5 — Start Ø/End Ø edits silently did nothing and a typed
        // Length was applied as a diameter, while a real edit still landed on the Sp.W. handler
        // meant for what is now Taper (read-only, so that branch never even ran).
        // Col 2 = Name, Col 10 = Sp.W. — handled by direct binding, no node sync needed
        if (colIdx == 2 || colIdx == 10)
        {
            // When not in shared-density mode and Sp.W. was edited, apply to just this segment
            if (colIdx == 10 && !_useSharedDensity && TryParseDouble(text, out double spw) && spw >= 0)
                seg.SpecWeightGCm3 = spw;
            Dispatcher.BeginInvoke(RefreshTotals);
            Dispatcher.BeginInvoke((Action)MarkDirty);
            return;
        }

        // Col 3 = Length, Col 6 = Start Ø, Col 7 = End Ø
        if (colIdx != 3 && colIdx != 6 && colIdx != 7) return;
        if (!TryParseDouble(text, out double newVal) || newVal <= 0) return;

        Dispatcher.BeginInvoke(() =>
        {
            switch (colIdx)
            {
                case 6: // Start Ø — change the Y of the start node
                {
                    int idx = _segmentNodes.FindIndex(n => Math.Abs(n.X - seg.StartCm) < 0.05);
                    if (idx >= 0) _segmentNodes[idx] = (_segmentNodes[idx].X, newVal);
                    break;
                }
                case 7: // End Ø — change the Y of the end node (shared with next segment's start)
                {
                    int idx = _segmentNodes.FindIndex(n => Math.Abs(n.X - seg.EndCm) < 0.05);
                    if (idx >= 0) _segmentNodes[idx] = (_segmentNodes[idx].X, newVal);
                    break;
                }
                case 3: // Length — move the end node's X position
                {
                    double newEndCm = Math.Round(seg.StartCm + newVal, 1);
                    int idx = _segmentNodes.FindIndex(n => Math.Abs(n.X - seg.EndCm) < 0.05);
                    if (idx >= 0)
                    {
                        double oldEndX = _segmentNodes[idx].X;
                        _segmentNodes[idx] = (newEndCm, _segmentNodes[idx].Y);
                        // This node is the shared boundary — moving it is the same kind of edit as
                        // dragging it on the chart, so it needs the same key remap (see
                        // RemapSegmentMetadata's comment) for the segment that starts here.
                        RemapLabelOffset(oldEndX, newEndCm);
                        RemapSegmentMetadata(oldEndX, newEndCm);
                    }
                    break;
                }
            }

            // _segmentNodes was just edited directly above — push it into the DesignNodes
            // collection that backs the Position/Diameter grid, or that table keeps showing the
            // pre-edit values until some unrelated action happens to resync it.
            SyncDesignNodesToList();
            RefreshPlot();
            RefreshSegmentTable();
            MarkDirty();
        });
    }

    private void RefreshTotals()
    {
        QueueZoneSequence(); // the line's ends bound the first and last M1 stretch
        if (ProjectSegments.Count == 0) { TotalVolumeText = string.Empty; TaperDescription = null; return; }

        double totalVol  = ProjectSegments.Sum(s => s.VolumeCm3);
        bool   hasMass   = ProjectSegments.All(s => s.SpecWeightGCm3 > 0);
        double totalMass = hasMass ? ProjectSegments.Sum(s => s.MassG) : 0;

        var headSegs  = ProjectSegments.Where(s => s.IsHead).ToList();
        bool hasHeads = headSegs.Count > 0;
        double headVol  = hasHeads ? headSegs.Sum(s => s.VolumeCm3) : 0;
        double headMass = hasMass && hasHeads ? headSegs.Sum(s => s.MassG) : 0;
        // Sum of the flagged pieces' own lengths — not the span from the first to the last, so a
        // non-flagged gap between two head segments is not counted.
        double headLenCm = hasHeads ? headSegs.Sum(s => s.LengthCm) : 0;

        var sb = new System.Text.StringBuilder();
        sb.Append($"Total: {totalVol:0.00} cm³");
        if (hasMass) sb.Append($"  |  {totalMass:0.00} g");
        if (hasHeads)
        {
            sb.Append($"  |  Head: {headLenCm:0.#} cm ({headLenCm / 30.48:0.0} ft) · {headVol:0.00} cm³");
            if (hasMass) sb.Append($" / {headMass:0.00} g");
        }

        // Centre of mass of the head (whole line if no head flagged), % from front tip
        var comSegs = hasHeads ? headSegs : ProjectSegments.ToList();
        var (comPct, rgPct, _) = FlyLinePdfExporter.ComputeMassCentroid(comSegs);
        if (comPct >= 0)
            sb.Append($"  |  CoM: {comPct:0.0}%  Rg: {rgPct:0.0}%  —  {FlyLinePdfExporter.ClassifyCom(comPct)}");
        string desc = FlyLinePdfExporter.DescribeTaper(comPct, rgPct);
        TaperDescription = string.IsNullOrEmpty(desc) ? null : desc;

        // Set tooltip directly — ElementName bindings don't resolve inside ToolTips
        TotalsText.ToolTip = TaperDescription == null
            ? null
            : new System.Windows.Controls.TextBlock
              {
                  Text = TaperDescription,
                  MaxWidth = 420,
                  TextWrapping = TextWrapping.Wrap,
                  FontSize = 12
              };

        sb.Append($"  |  {ProjectSegments.Count} segments");

        TotalVolumeText = sb.ToString();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var copy = _vm.CloneSettings();
        var win  = new SettingsWindow(copy) { Owner = Window.GetWindow(this) };
        if (win.ShowDialog() == true)
        {
            _vm.ApplySettings(win.EditableSettings);
            _autoFitEnabled = _vm.Settings.Chart.AutoFit;
            RefreshPlot();
            UiStatus = "Settings saved";
            MessageBox.Show("Settings saved.", "Settings");
        }
    }

    private SensorWindow? _sensorWindow;

    /// <summary>Opens (or brings back) the Sensor window: the master's /diag page inside the app.</summary>
    private void SensorCard_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_sensorWindow is { IsLoaded: true })
        {
            if (_sensorWindow.WindowState == WindowState.Minimized) _sensorWindow.WindowState = WindowState.Normal;
            _sensorWindow.Activate();
            return;
        }
        _sensorWindow = new SensorWindow(
            () => $"http://{_vm.Settings.Backend.Host}:{_vm.Settings.Backend.HttpPort}",
            () => _vm.MotorState.StartsWith("SCAN", StringComparison.OrdinalIgnoreCase)
               || _vm.MotorState.StartsWith("GOTO", StringComparison.OrdinalIgnoreCase))
        { Owner = Window.GetWindow(this) };
        _sensorWindow.Closed += (_, _) => _sensorWindow = null;
        _sensorWindow.Show();
    }

    /// <summary>One for all tabs (30/12/2026): lines from several analyses end up in the same prototype.</summary>
    private static PrototypeWindow? _prototypeWindow;

    private void Prototype_Click(object sender, RoutedEventArgs e) => ShowPrototypeWindow();

    /// <summary>Opens (or brings back) the separate prototype-assembly window.</summary>
    private void ShowPrototypeWindow()
    {
        // The tab that opened it may be closed before it: then any other open tab answers.
        MainWindow Host() => s_openViews.Contains(this) ? this : s_openViews.LastOrDefault() ?? this;
        if (_prototypeWindow is { IsLoaded: true })
        {
            if (_prototypeWindow.WindowState == WindowState.Minimized) _prototypeWindow.WindowState = WindowState.Normal;
            _prototypeWindow.Activate();
            return;
        }

        _prototypeWindow = new PrototypeWindow(
            getLibraryFolder: () => Host()._vm.Settings.Prototype.LibraryFolder,
            setLibraryFolder: folder =>
            {
                var vm = Host()._vm;
                var s = vm.CloneSettings();
                s.Prototype.LibraryFolder = folder;
                vm.ApplySettings(s);
            },
            openInProfiler: path =>
            {
                var host = Host();
                host.ActivateRequested?.Invoke(host);
                host.OpenFileInTab(path);
            });
        // Not owned: an owned window always floats above this one, which hides the line just
        // opened here with "Open in Profiler". Closing is chained by hand instead (below).
        _prototypeWindow.Closed += (_, _) => _prototypeWindow = null;
        _prototypeWindow.Show();
    }

    /// <summary>Closes the prototype window with the last tab; if it refuses (unsaved, Cancel), so do we.</summary>
    private void MainWindow_ClosingPrototype(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (e.Cancel || _prototypeWindow == null || s_openViews.Any(v => v != this)) return;
        _prototypeWindow.Close();
        if (_prototypeWindow != null) e.Cancel = true;
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => ExitRequested?.Invoke(this);

    // Log
    private void TxtLog_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (ChkAutoScroll.IsChecked == true)
            TxtLog.ScrollToEnd();
    }

    private void ClearLog_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.LogText = string.Empty;
    }

    // CSV helpers
    private ImportedSeries LoadImportedSeries(string fileName)
    {
        var xs = new List<double>();
        var ys = new List<double>();

        string[] rawLines = File.ReadAllLines(fileName);

        // Detect column layout from the first non-empty line
        // Supported formats:
        //   Lunghezza cm,Diametro mm                     → xCol=0, yCol=1
        //   Dataset,Lunghezza cm,Diametro mm,Display mm  → xCol=1, yCol=2
        //   ,x,y,...  (multi-dataset, data rows)         → xCol=1, yCol=2
        int xCol = 0, yCol = 1, startRow = 0;
        for (int i = 0; i < rawLines.Length; i++)
        {
            var line = rawLines[i].Trim();
            if (string.IsNullOrWhiteSpace(line)) continue;
            var lower = line.ToLowerInvariant();
            if (lower.StartsWith("dataset") || lower.StartsWith(","))
            {
                xCol = 1; yCol = 2;
                startRow = i + 1;
            }
            else if (char.IsLetter(line[0]))
            {
                xCol = 0; yCol = 1;
                startRow = i + 1;
            }
            // else: no header, start from row i (startRow stays 0)
            break;
        }

        foreach (var rawLine in rawLines.Skip(startRow))
        {
            if (string.IsNullOrWhiteSpace(rawLine)) continue;
            var parts = rawLine.Trim()
                               .Split(new[] { ';', ',', '\t' }, StringSplitOptions.None)
                               .Select(p => p.Trim().Trim('"')).ToArray();

            if (parts.Length <= Math.Max(xCol, yCol)) continue;
            if (!TryParseDouble(parts[xCol], out double x)) continue;
            if (!TryParseDouble(parts[yCol], out double y)) continue;

            xs.Add(x);
            ys.Add(y);
        }

        if (xs.Count == 0)
            throw new InvalidOperationException("Nessun dato valido trovato nel file.");

        return new ImportedSeries
        {
            Name  = Path.GetFileNameWithoutExtension(fileName),
            Xs    = xs.ToArray(),
            Ys    = ys.ToArray(),
            Color = PickImportColor(_importedSeries.Count)
        };
    }

    private static bool TryParseDouble(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
        double.TryParse(text, NumberStyles.Float, CultureInfo.GetCultureInfo("it-IT"), out value);

    private static ScottColor PickImportColor(int index)
    {
        ScottColor[] palette = { Colors.Green, Colors.Red, Colors.Purple, Colors.Brown, Colors.Cyan, Colors.Magenta };
        return palette[index % palette.Length];
    }

    private void AboutBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new AboutDialog { Owner = Window.GetWindow(this) };
        dlg.ShowDialog();
    }

    private class ImportedSeries
    {
        public string     Name  { get; set; } = "";
        public double[]   Xs    { get; set; } = Array.Empty<double>();
        public double[]   Ys    { get; set; } = Array.Empty<double>();
        public ScottColor Color { get; set; } = Colors.Green;
    }
}
