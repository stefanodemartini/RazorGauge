using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using DiametroLineaDesktop.Helpers;
using DiametroLineaDesktop.Models;
using DiametroLineaDesktop.Services;

namespace DiametroLineaDesktop.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly SettingsService _settingsService = new();
    private readonly BackendClient _backend = new();
    // Shared by every tab: one settings file on disk, so one copy in memory — otherwise a tab
    // opened earlier would save its stale copy over changes made in another tab.
    private static AppSettings? s_settings;
    private AppSettings _settings { get => s_settings!; set => s_settings = value; }

    private bool _shouldReconnect;
    private CancellationTokenSource? _reconnectCts;
    private double? _ema;

    // ── Events for the view ──────────────────────────────────────────────────
    public event Action? OnConnected;
    public event Action? OnDataCleared;

    // ── Observable properties ────────────────────────────────────────────────
    private string _connectionStatus = "Disconnesso";
    private string _motorState = "--";
    private string _currentLength = "0 cm";
    private string _currentDiameter = "0.00 mm";
    private string _currentDisplay = "0.00 mm";
    private string _speed = "0.00 cm/s";
    private string _speedStatus = "—";
    private string _pointsCount = "0";
    private string _gotoStatus = "";
    private string _lastUpdate = "--";
    private string _logText = "";
    private string _displayZeroText = "0.00 mm";
    private double _measuredLengthCm;
    private string _ppcText = "—";
    private string _ppcSourceText = string.Empty;
    private bool   _ppcIsCalibrated;
    private string _offsetText = "0.00 mm";
    private bool _scanReceiving;
    private bool _isGoToActive;
    private bool _smoothingEnabled = false;   // 9/12/2026: OFF all'avvio (richiesta di Stefano)

    public ObservableCollection<MeasurementPoint> Points { get; } = new();
    public AppSettings Settings => _settings;

    public string ConnectionStatus { get => _connectionStatus; set => SetProperty(ref _connectionStatus, value); }
    public string MotorState       { get => _motorState;       set => SetProperty(ref _motorState, value); }
    public string CurrentLength    { get => _currentLength;    set => SetProperty(ref _currentLength, value); }

    /// <summary>Last length reported by the device, cm. Public so the window can warn when a scan
    /// is enabled at a position that is not zero.</summary>
    public double MeasuredLengthCm => _measuredLengthCm;

    private double? _gotoTargetCm;   // target of the running GOTOPOS, from goto_status active:true

    // 21/12/2026 — position cursor on the scan chart, ONLY WHILE A GOTOPOS RUNS (goto_pos from master 1.0.21 with
    // decimals, else the integer {"cm"} / goto_progress of older firmware). Stefano 21/12: it must disappear when the
    // GOTO ends (the final position stays in the GoTo status and in the log). Also cleared on FAST / SCAN.
    // REFERENCE = ENCODER WHEEL AXIS (Stefano 21/12): mark 0 of the line on the wheel axis is 0, and a GOTO X stops with
    // the point X of the line on the wheel axis. The firmware positions are the point under the laser, MEAS_OFFSET_CM
    // (2.80 cm) behind: axis = laser + AxisOffsetCm. Same X as the scan chart (scan X = distance from mark 0).
    private double? _positionCursorCm;
    private bool    _gotoPosWithDecimals;   // goto_pos seen in the current goto: ignore the integer messages

    /// <summary>Wheel axis minus laser position, cm. Read from /encoder (ticks/ppc - cm) by the window; 2.80 by default
    /// (MEAS_OFFSET_CM of master 1.0.8+).</summary>
    public double AxisOffsetCm { get; set; } = 2.8;
    private double Ax(double laserCm) => laserCm + AxisOffsetCm;

    /// <summary>Point of the line on the encoder wheel axis (cm), or null when not known. Drawn as a cursor on the chart.</summary>
    public double? PositionCursorCm
    {
        get => _positionCursorCm;
        private set => SetProperty(ref _positionCursorCm, value);
    }

    /// <summary>Target of the running GOTOPOS on the wheel axis (cm), or null.</summary>
    public double? GotoTargetCm
    {
        get => _gotoTargetCm;
        private set => SetProperty(ref _gotoTargetCm, value);
    }


    private void SetMeasuredLength(double cm)
    {
        _measuredLengthCm = cm;
        CurrentLength = $"{cm:0.0} cm";
    }

    public string CurrentDiameter  { get => _currentDiameter;  set => SetProperty(ref _currentDiameter, value); }
    public string CurrentDisplay   { get => _currentDisplay;   set => SetProperty(ref _currentDisplay, value); }
    public string Speed            { get => _speed;            set => SetProperty(ref _speed, value); }
    public string SpeedStatus      { get => _speedStatus;      set => SetProperty(ref _speedStatus, value); }
    public string PointsCount      { get => _pointsCount;      set => SetProperty(ref _pointsCount, value); }
    public string GotoStatus       { get => _gotoStatus;       set => SetProperty(ref _gotoStatus, value); }

    private string _sensorStatus = "—";
    private string _sensorDetail = string.Empty;
    private bool   _sensorWarning;

    /// <summary>
    /// Optical sensor health, from the firmware's {"type":"sensor"} message (master 1.0.10+). Dirt on the chip window
    /// shows as a narrow dip of a few pixels; the firmware watches for it with the gorge empty (light changed since the
    /// reference) and on every gauge_ref (dip already in the reference). On 5/12/2026 a dirty chip made the same pin
    /// read 1.528–1.59 mm depending on where it sat — hence a warning that cannot be missed.
    /// </summary>
    public string SensorStatus     { get => _sensorStatus;     set => SetProperty(ref _sensorStatus, value); }
    /// <summary>What to do about it, shown under the status (tooltip-length text).</summary>
    public string SensorDetail     { get => _sensorDetail;     set => SetProperty(ref _sensorDetail, value); }
    public bool   SensorWarning    { get => _sensorWarning;    set => SetProperty(ref _sensorWarning, value); }

    private void OnSensorMessage(JsonElement root)
    {
        bool   dirty    = root.TryGetProperty("dirty",    out var dEl)  && dEl.ValueKind == JsonValueKind.True;
        bool   refDirty = root.TryGetProperty("refDirty", out var rdEl) && rdEl.ValueKind == JsonValueKind.True;
        int    px       = root.TryGetProperty("px",       out var pEl)  ? pEl.GetInt32()  : -1;
        double dip      = root.TryGetProperty("dip",      out var dpEl) ? dpEl.GetDouble() : 0;
        int    refPx    = root.TryGetProperty("refPx",    out var rpEl) ? rpEl.GetInt32()  : -1;
        double refDip   = root.TryGetProperty("refDip",   out var rqEl) ? rqEl.GetDouble() : 0;

        bool was = SensorWarning;
        if (refDirty)
        {
            SensorStatus = "⚠ Clean the sensor";
            SensorDetail = $"Probable dirt on the chip window (pixel {refPx}, dip {refDip:0}% in the reference). " +
                           "Clean it (isopropyl alcohol, board off), then redo the reference with the gorge empty and the door closed.";
        }
        else if (dirty)
        {
            SensorStatus = "⚠ Light changed";
            SensorDetail = $"With the gorge empty the light differs from the reference at pixel {px} (dip {dip:0}%): " +
                           "dirt on the chip or an old reference. Redo the reference (gorge empty, door closed); " +
                           "if the warning comes back, clean the chip window.";
        }
        else
        {
            SensorStatus = "OK";
            SensorDetail = "Sensor clean: no narrow dips in the reference nor in the empty-gorge light.";
        }
        SensorWarning = refDirty || dirty;

        if (SensorWarning) AppendLog($"SENSORE: {SensorStatus} — {SensorDetail}");
        else if (was)      AppendLog("SENSORE: avviso rientrato, sensore OK");
    }
    public string LastUpdate       { get => _lastUpdate;       set => SetProperty(ref _lastUpdate, value); }
    public string LogText          { get => _logText;          set => SetProperty(ref _logText, value); }
    public string DisplayZeroText  { get => _displayZeroText;  set => SetProperty(ref _displayZeroText, value); }

    /// <summary>
    /// Pulses-per-cm the device is actually using, and whether it comes from its EEPROM calibration
    /// or from the wheel formula. Surfaced because it silently scales every length the app records:
    /// a stale calibration shifts all measurements with nothing on screen to say so.
    /// </summary>
    public string PpcText          { get => _ppcText;          set => SetProperty(ref _ppcText, value); }
    public string PpcSourceText    { get => _ppcSourceText;    set => SetProperty(ref _ppcSourceText, value); }
    public bool   PpcIsCalibrated  { get => _ppcIsCalibrated;  set => SetProperty(ref _ppcIsCalibrated, value); }
    public string OffsetText       { get => _offsetText;       set => SetProperty(ref _offsetText, value); }

    public bool SmoothingEnabled
    {
        get => _smoothingEnabled;
        set
        {
            if (SetProperty(ref _smoothingEnabled, value))
                _ema = null; // reset EMA state when toggled
        }
    }

    /// <summary>"RX ON" / "RX OFF" — the state spelled out, not inferred from which button is
    /// greyed. Receiving off stops the recording but never the encoder: the position keeps
    /// advancing, which is the trap this makes visible.</summary>
    public string ScanStateText => ScanReceiving ? "RX ON" : "RX OFF";

    public bool ScanReceiving
    {
        get => _scanReceiving;
        set
        {
            if (SetProperty(ref _scanReceiving, value))
            {
                OnPropertyChanged(nameof(CanEnableScan));
                OnPropertyChanged(nameof(ScanStateText));
            }
        }
    }

    public bool IsGoToActive
    {
        get => _isGoToActive;
        set
        {
            if (SetProperty(ref _isGoToActive, value))
            {
                OnPropertyChanged(nameof(CanControl));
                OnPropertyChanged(nameof(CanEnableScan));
            }
        }
    }

    // Motor controls are unavailable until the device WebSocket is connected, and during GOTOPOS.
    public bool IsConnected   => _backend.IsConnected;
    public bool CanControl    => _backend.IsConnected && !_isGoToActive;
    public bool CanEnableScan => _backend.IsConnected && !_scanReceiving && !_isGoToActive;

    // ── Constructor ──────────────────────────────────────────────────────────
    public MainViewModel()
    {
        s_settings ??= _settingsService.Load();

        _backend.Connected += () =>
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                ConnectionStatus = "Connesso";
                AppendLog("WebSocket connesso");
                OnPropertyChanged(nameof(CanControl));
                OnPropertyChanged(nameof(CanEnableScan));
                OnConnected?.Invoke();
            });
        };

        _backend.Disconnected += () =>
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                ConnectionStatus = "Disconnesso";
                AppendLog("WebSocket disconnesso");
                OnPropertyChanged(nameof(CanControl));
                OnPropertyChanged(nameof(CanEnableScan));
                if (_shouldReconnect && _settings.Backend.ReconnectSeconds > 0)
                    ScheduleReconnect();
            });
        };

        _backend.RawMessageReceived += OnRawMessage;
    }

    // ── Auto-reconnect ───────────────────────────────────────────────────────
    private void ScheduleReconnect()
    {
        _reconnectCts?.Cancel();
        _reconnectCts = new CancellationTokenSource();
        var token = _reconnectCts.Token;
        ConnectionStatus = $"Riconnessione tra {_settings.Backend.ReconnectSeconds}s…";
        Task.Delay(TimeSpan.FromSeconds(_settings.Backend.ReconnectSeconds), token)
            .ContinueWith(async t =>
            {
                if (!t.IsCanceled)
                    await ConnectAsync(initiatedByUser: false);
            }, TaskScheduler.Default);
    }

    // ── Public API ───────────────────────────────────────────────────────────
    public async Task InitializeAsync()
    {
        if (!_settings.Backend.AutoConnect)
        {
            ConnectionStatus = "Pronto";
            AppendLog("AutoConnect disattivato");
            return;
        }
        await ConnectAsync(initiatedByUser: true);
    }

    public async Task ConnectAsync(bool initiatedByUser = true)
    {
        if (initiatedByUser) _shouldReconnect = true;
        _reconnectCts?.Cancel();

        try
        {
            ConnectionStatus = "Connessione in corso…";
            AppendLog($"Connessione a ws://{_settings.Backend.Host}:{_settings.Backend.WebSocketPort}/");
            await _backend.ConnectAsync(_settings.Backend);

            if (_settings.Backend.LoadParamsOnConnect)
                await _backend.SendAsync("getparams");
            if (_settings.Backend.LoadMotorStatusOnConnect)
                await _backend.SendAsync("motor status");
        }
        catch (Exception ex)
        {
            ConnectionStatus = "Errore connessione";
            AppendLog("Errore: " + ex.Message);
            if (_shouldReconnect && _settings.Backend.ReconnectSeconds > 0)
                ScheduleReconnect();
        }
    }

    public async Task DisconnectAsync()
    {
        _shouldReconnect = false;
        _reconnectCts?.Cancel();
        try
        {
            await _backend.DisconnectAsync();
            ConnectionStatus = "Disconnesso";
        }
        catch (Exception ex)
        {
            AppendLog("Errore disconnessione: " + ex.Message);
        }
    }

    /// <summary>
    /// Fetches /export from the ESP32 HTTP server and populates Points with the full history.
    /// Call this from the view after subscribing to OnConnected, with CollectionChanged temporarily unhooked.
    ///
    /// Full load only when Points is empty (with points already there: FillGapsFromExportAsync, 18/12/2026). This handler fires on EVERY successful connection, including
    /// an automatic reconnect after a dropped WebSocket — not just the first connect at app startup.
    /// Points already holds data whenever that reconnect happens mid-scan, or a project with its own
    /// ScanPoints was opened before connecting; re-running the fetch would blindly append the device's
    /// history on top (this method has no de-dup, unlike the live-point path), duplicating or
    /// scrambling the curve. Skipping when there is already something to protect is the safe default.
    /// </summary>
    /// <summary>Points of the scan still in the gauge's memory, as last read (0 = none or unknown).</summary>
    public int GaugeScanPoints
    {
        get => _gaugeScanPoints;
        private set => SetProperty(ref _gaugeScanPoints, value);
    }
    private int _gaugeScanPoints;

    /// <summary>A scan was started from this tab: the gauge's memory is this tab's scan.</summary>
    public bool ScanStartedHere { get; set; }

    /// <summary>
    /// On every connection (28/12/2026, Stefano: at start-up the app must show its start page, not the last
    /// scan). A tab with points recovers what it missed, a tab that started a scan loads it; an empty one only
    /// learns that the gauge holds a scan: it is loaded on request (<see cref="LoadHistoryAsync"/>).
    /// </summary>
    public async Task OnConnectedHistoryAsync()
    {
        if (Points.Count > 0 || ScanStartedHere) await LoadHistoryAsync();
        else await ReadGaugeScanCountAsync();
    }

    public async Task<int> ReadGaugeScanCountAsync()
    {
        var csv = await _backend.FetchExportCsvAsync(_settings.Backend);
        int n = csv is null ? 0 : ParseExport(csv).Count;
        GaugeScanPoints = n;
        if (n > 0) AppendLog($"Il RazorGauge ha in memoria uno scan di {n} punti (non caricato)");
        return n;
    }

    public void GaugeScanCleared() => GaugeScanPoints = 0;

    private static List<(double X, double Y)> ParseExport(string csv)
    {
        var list = new List<(double X, double Y)>();
        foreach (var rawLine in csv.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = rawLine.Trim('\r', ' ', '"').Split(',');
            if (parts.Length >= 2 && TryParseDouble(parts[0], out double x) && TryParseDouble(parts[1], out double y)) list.Add((x, y));
        }
        return list;
    }

    /// <summary>
    /// The app was opened while the gauge was already scanning: the live points start halfway, the cm before
    /// them are in the gauge. Adds every cm this tab does not have.
    /// </summary>
    public async Task LoadScanInProgressAsync()
    {
        var csv = await _backend.FetchExportCsvAsync(_settings.Backend);
        if (csv is null) { AppendLog("Scan in corso: /export non disponibile, inizio non recuperato"); return; }
        var have = Points.Select(p => (long)Math.Round(p.X)).ToHashSet();
        var all = Points.Concat(ParseExport(csv).Where(p => !have.Contains((long)Math.Round(p.X)))
                                                .Select(p => new MeasurementPoint { X = p.X, RawY = p.Y, FilteredY = p.Y }))
                        .OrderBy(p => p.X).ToList();
        int added = all.Count - Points.Count;
        Points.Clear();
        foreach (var p in all) Points.Add(p);
        PointsCount = Points.Count.ToString();
        AppendLog($"Scan in corso: caricati dal master {added} cm precedenti");
    }

    public async Task LoadHistoryAsync()
    {
        if (Points.Count > 0)
        {
            await FillGapsFromExportAsync();
            return;
        }

        AppendLog("Caricamento storico da /export…");
        try
        {
            var csv = await _backend.FetchExportCsvAsync(_settings.Backend);
            if (csv is null)
            {
                AppendLog("Storico non disponibile (HTTP /export fallito)");
                return;
            }

            var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            int count = 0;
            bool first = true;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim('\r', ' ', '"');
                if (string.IsNullOrEmpty(line)) continue;

                // Skip header row
                if (first)
                {
                    first = false;
                    if (line.Length > 0 && char.IsLetter(line[0])) continue;
                }

                var parts = line.Split(',');
                if (parts.Length < 2) continue;
                if (!TryParseDouble(parts[0], out double x)) continue;
                if (!TryParseDouble(parts[1], out double y)) continue;

                // History is already EMA-smoothed by firmware; store as-is and seed the live EMA
                Points.Add(new MeasurementPoint { X = x, RawY = y, FilteredY = y });
                _ema = y;
                count++;
            }

            PointsCount = Points.Count.ToString();
            AppendLog($"Storico caricato: {count} punti");
        }
        catch (Exception ex)
        {
            AppendLog("Errore caricamento storico: " + ex.Message);
        }
    }

    /// <summary>
    /// Reconnect with points already in the session (18/12/2026, master 1.0.17): the master keeps recording every cm
    /// even while the network is down, but the live messages of that stretch never reached the app. Adds from /export
    /// only the cm the session is missing, in cm order — and only if this is the same scan: on the cm both sides have,
    /// at least 90% of the diameters must match within 0.002 mm (live points are the firmware's own values), with at
    /// least 20 cm in common. Otherwise (a project opened before connecting, another scan on the master) nothing is
    /// touched, as before.
    /// </summary>
    private async Task FillGapsFromExportAsync()
    {
        try
        {
            var csv = await _backend.FetchExportCsvAsync(_settings.Backend);
            if (csv is null)
            {
                AppendLog("Riconnessione: /export non disponibile, buchi non recuperati");
                return;
            }

            var device = new List<(double X, double Y)>();
            foreach (var rawLine in csv.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = rawLine.Trim('\r', ' ', '"').Split(',');
                if (parts.Length < 2) continue;
                if (!TryParseDouble(parts[0], out double x) || !TryParseDouble(parts[1], out double y)) continue;
                device.Add((x, y));
            }

            var have = new Dictionary<long, double>();
            foreach (var p in Points) have[(long)Math.Round(p.X)] = p.FilteredY;

            int common = 0, same = 0;
            var missing = new List<(double X, double Y)>();
            foreach (var d in device)
            {
                if (have.TryGetValue((long)Math.Round(d.X), out var y))
                {
                    common++;
                    if (Math.Abs(y - d.Y) <= 0.002) same++;
                }
                else missing.Add(d);
            }

            if (common < 20 || same < 0.9 * common)
            {
                AppendLog($"Riconnessione: storico del master diverso dai punti in sessione ({same}/{common} uguali) — non unito");
                return;
            }
            if (missing.Count == 0)
            {
                AppendLog("Riconnessione: nessun cm mancante rispetto al master");
                return;
            }

            foreach (var m in missing)
            {
                int i = 0;
                while (i < Points.Count && Points[i].X < m.X) i++;
                Points.Insert(i, new MeasurementPoint { X = m.X, RawY = m.Y, FilteredY = m.Y });
            }
            PointsCount = Points.Count.ToString();
            AppendLog($"Riconnessione: recuperati dal master {missing.Count} cm mancanti (da {missing.Min(m => m.X):0} a {missing.Max(m => m.X):0})");
        }
        catch (Exception ex)
        {
            AppendLog("Riconnessione: errore nel recupero dei buchi: " + ex.Message);
        }
    }

    public async Task<bool> SendCommandAsync(string cmd)
    {
        AppendLog("> " + cmd);
        try
        {
            await _backend.SendAsync(cmd);
            return true;
        }
        catch (Exception ex)
        {
            AppendLog("Errore invio: " + ex.Message);
            return false;
        }
    }

    public void ClearAllData()
    {
        Points.Clear();
        ScanStartedHere = false;
        _ema = null;
        PointsCount = "0";
        OnDataCleared?.Invoke();
    }

    public void SaveSettings()
    {
        try { _settingsService.Save(_settings); AppendLog("Impostazioni salvate"); }
        catch (Exception ex) { AppendLog("Errore salvataggio: " + ex.Message); }
    }

    public AppSettings CloneSettings() => new AppSettings
    {
        Backend = new BackendSettings
        {
            ProfileName           = _settings.Backend.ProfileName,
            Host                  = _settings.Backend.Host,
            WebSocketPort         = _settings.Backend.WebSocketPort,
            HttpPort              = _settings.Backend.HttpPort,
            AutoConnect           = _settings.Backend.AutoConnect,
            ReconnectSeconds      = _settings.Backend.ReconnectSeconds,
            ConnectTimeoutSeconds = _settings.Backend.ConnectTimeoutSeconds,
            LoadParamsOnConnect        = _settings.Backend.LoadParamsOnConnect,
            LoadMotorStatusOnConnect   = _settings.Backend.LoadMotorStatusOnConnect
        },
        Chart = new ChartSettings
        {
            ShowFilteredSeries = _settings.Chart.ShowFilteredSeries,
            ShowRawSeries      = _settings.Chart.ShowRawSeries,
            AutoFit            = _settings.Chart.AutoFit,
            Theme              = _settings.Chart.Theme,
            XAxisUnit          = _settings.Chart.XAxisUnit,
            SmoothingAlpha     = _settings.Chart.SmoothingAlpha,
            LineWidth          = _settings.Chart.LineWidth,
            FilteredOpacity    = _settings.Chart.FilteredOpacity,
            RawOpacity         = _settings.Chart.RawOpacity
        },
        Prototype = new PrototypeSettings
        {
            LibraryFolder = _settings.Prototype.LibraryFolder
        }
    };

    public void ApplySettings(AppSettings newSettings)
    {
        _settings = newSettings;
        SaveSettings();
        AppendLog("Nuove impostazioni applicate");
    }

    // ── Message dispatcher ───────────────────────────────────────────────────
    private void OnRawMessage(string msg)
    {
        App.Current.Dispatcher.Invoke(() =>
        {
            try
            {
                LastUpdate = DateTime.Now.ToLongTimeString();

                using var doc = BackendClient.TryParseJson(msg);
                if (doc is null) return;
                var root = doc.RootElement;

                if (root.TryGetProperty("type", out var typeEl))
                {
                    switch (typeEl.GetString())
                    {
                        case "params":
                            var dz  = root.TryGetProperty("displayZero", out var dzEl)  ? dzEl.GetDouble()  : 0;
                            var off = root.TryGetProperty("offset",      out var offEl) ? offEl.GetDouble() : 0;
                            DisplayZeroText = $"{dz:0.00} mm";
                            OffsetText      = $"{off:0.00} mm";

                            string ppcLog = string.Empty;
                            if (root.TryGetProperty("ppc", out var ppcEl))
                            {
                                var ppc = ppcEl.GetDouble();
                                PpcIsCalibrated = root.TryGetProperty("ppcCalibrated", out var pcEl)
                                                  && pcEl.ValueKind == System.Text.Json.JsonValueKind.True;
                                PpcText       = $"{ppc:0.0000}";
                                PpcSourceText = PpcIsCalibrated ? "calibrated" : "formula";
                                ppcLog = $", ppc={ppc:0.0000} ({PpcSourceText})";
                            }
                            AppendLog($"Params ricevuti: zeroDisplay={dz:0.00} mm, offset={off:0.00} mm{ppcLog}");
                            break;

                        case "speed":
                            if (root.TryGetProperty("speed", out var spEl))
                            {
                                var spd = spEl.GetDouble();
                                Speed = $"{spd:0.00} cm/s";
                                SpeedStatus = spd < 0.5  ? "Troppo lenta" :
                                              spd > 2.5  ? "Troppo alta"  : "Ottimale";
                            }
                            break;

                        case "motor":
                            var mode = root.TryGetProperty("mode", out var mEl) ? mEl.GetString() ?? "--" : "--";
                            var dir  = root.TryGetProperty("dir",  out var dEl) ? dEl.GetString() ?? "--" : "--";
                            MotorState = $"{mode} {dir}";
                            // The line moves with no position messages: a cursor would show a stale place.
                            if (mode.StartsWith("FAST", StringComparison.OrdinalIgnoreCase)
                                || mode.Equals("SCAN", StringComparison.OrdinalIgnoreCase))
                                PositionCursorCm = null;
                            break;

                        case "scan_enabled":
                            ScanReceiving = root.TryGetProperty("value", out var seEl) && seEl.GetBoolean();
                            AppendLog("Ricezione: " + (ScanReceiving ? "ON" : "OFF"));
                            break;

                        case "goto_status":
                        {
                            var active    = root.TryGetProperty("active",    out var actEl)  && actEl.GetBoolean();
                            var completed = root.TryGetProperty("completed", out var compEl) && compEl.GetBoolean();
                            // Master >= 1.0.21 refuses a target behind the line: the motor only pulls forward.
                            if (!active && root.TryGetProperty("reason", out var rsEl) && rsEl.GetString() == "behind")
                            {
                                IsGoToActive = false;
                                var here = root.TryGetProperty("final_cm", out var hEl) ? Ax(hEl.GetDouble()) : double.NaN;
                                var tb   = root.TryGetProperty("target",   out var tbEl) ? Ax(tbEl.GetDouble()) : double.NaN;
                                GotoStatus = $"GOTO rifiutato: {tb:0.00} cm è dietro la linea ({here:0.00} cm)";
                                AppendLog(GotoStatus + " — il motore tira solo in avanti; riportare la linea a mano");
                                PositionCursorCm = null;
                                GotoTargetCm = null;
                                break;
                            }
                            IsGoToActive = active;
                            if (active)
                            {
                                var target  = root.TryGetProperty("target",  out var tEl) ? Ax(tEl.GetDouble()) : 0;
                                var current = root.TryGetProperty("current", out var cEl) ? Ax(cEl.GetDouble()) : 0;
                                GotoTargetCm = target;
                                _gotoPosWithDecimals = false;
                                PositionCursorCm = current;
                                GotoStatus = $"GOTOPOS attivo: {current:0.00} → {target:0.00} cm";
                            }
                            else
                            {
                                // The live {"cm":N} messages are floor()ed by the firmware (1499.9 → 1499); the final
                                // position carries a decimal, so show it rounded to the nearest cm (1499.9 → 1500).
                                // Firmware 1.0.3 reports completed:false when the slave ends the goto by itself, even on
                                // target: treat "within 0.5 cm of the target" as reached.
                                if (root.TryGetProperty("final_cm", out var finEl))
                                {
                                    SetMeasuredLength(Math.Round(finEl.GetDouble(), MidpointRounding.AwayFromZero));
                                    var finRaw = Ax(finEl.GetDouble());   // wheel axis from here on
                                    PositionCursorCm = null;   // GOTO over: no cursor (Stefano 21/12)
                                    double? err = _gotoTargetCm is double tgt ? finRaw - tgt : null;
                                    if (err is double e0 && Math.Abs(e0) < 0.5) completed = true;
                                    AppendLog(err is double e1
                                        ? $"Posizione finale: {finRaw:0.00} cm (bersaglio {finRaw - e1:0.00}, scarto {e1:+0.00;-0.00;0.00} cm)"
                                        : $"Posizione finale: {finRaw:0.00} cm");
                                    GotoStatus = completed ? $"✔ Target raggiunto: {finRaw:0.00} cm"
                                               : err is double e2 && e2 > 0
                                                   ? $"Target superato di {e2:0.00} cm — la linea va riportata indietro a mano"
                                                   : $"Movimento interrotto a {finRaw:0.00} cm";
                                }
                                else
                                    GotoStatus = completed ? "✔ Target raggiunto" : "Movimento interrotto";
                                GotoTargetCm = null;
                                AppendLog(GotoStatus);
                            }
                            break;
                        }

                        case "sensor":
                            OnSensorMessage(root);
                            break;

                        case "goto_progress":
                        {
                            var rem = root.TryGetProperty("remaining_cm", out var remEl) ? remEl.GetDouble() : 0;
                            var cur = root.TryGetProperty("current_cm",   out var curEl) ? curEl.GetDouble() : 0;
                            var tar = root.TryGetProperty("target_cm",    out var tarEl) ? tarEl.GetDouble() : 0;
                            if (!_gotoPosWithDecimals)
                            {
                                GotoStatus = $"GOTOPOS: {Ax(cur):0.0}/{Ax(tar):0.0} cm — mancano {rem:0.0} cm";
                                PositionCursorCm = Ax(cur);
                            }
                            SetMeasuredLength(cur);
                            break;
                        }

                        case "goto_pos":   // master >= 1.0.21, every 200 ms during a GOTOPOS
                        {
                            if (!root.TryGetProperty("cm", out var gpEl) || !_isGoToActive) break;
                            SetMeasuredLength(gpEl.GetDouble());
                            var pos = Ax(gpEl.GetDouble());
                            _gotoPosWithDecimals = true;
                            PositionCursorCm = pos;
                            var tgt = root.TryGetProperty("target", out var gtEl) ? Ax(gtEl.GetDouble()) : _gotoTargetCm ?? pos;
                            GotoStatus = $"GOTOPOS: {pos:0.00} → {tgt:0.00} cm — mancano {Math.Abs(tgt - pos):0.00} cm";
                            break;
                        }

                        case "watchdog":   // master >= 1.0.22: it stopped the motor itself
                        {
                            var why  = root.TryGetProperty("reason", out var wrEl) ? wrEl.GetString() : "";
                            var wm   = root.TryGetProperty("mode", out var wmEl) ? wmEl.GetString() : "";
                            var wcm  = root.TryGetProperty("cm", out var wcEl) ? $" a {Ax(wcEl.GetDouble()):0.00} cm" : "";
                            var text = why == "encoder"
                                ? $"MOTORE FERMATO DAL MASTER: encoder fermo da 5 s ({wm}){wcm} — la linea non avanzava (slitta sulla ruota, impuntata o finita)"
                                : $"MOTORE FERMATO DAL MASTER ({why}){wcm}";
                            MotorState = "STOP (watchdog)";
                            AppendLog(text);
                            break;
                        }

                        case "setpos":     // master >= 1.0.21, answer to "setpos <cm>"
                        {
                            bool ok = root.TryGetProperty("ok", out var okEl) && okEl.ValueKind == System.Text.Json.JsonValueKind.True;
                            if (ok && root.TryGetProperty("cm", out var spCm))
                            {
                                SetMeasuredLength(spCm.GetDouble());
                                AppendLog($"Posizione impostata: {Ax(spCm.GetDouble()):0.00} cm sull'asse della ruota");
                            }
                            else AppendLog("setpos rifiutato dal master (goto o scan attivo)");
                            break;
                        }
                    }
                    return;
                }

                // Live measurement point: {cm, diameter, rawDisplay, totalPoints}
                if (root.TryGetProperty("cm", out var cmEl))
                {
                    var x = cmEl.GetDouble();
                    SetMeasuredLength(x);
                    // Firmware before 1.0.21 sends only these integer cm during a GOTOPOS.
                    if (_isGoToActive && !_gotoPosWithDecimals && !root.TryGetProperty("diameter", out _))
                        PositionCursorCm = Ax(x);

                    if (root.TryGetProperty("diameter", out var diaEl))
                    {
                        var y   = diaEl.GetDouble();
                        var raw = root.TryGetProperty("rawDisplay", out var rawEl) ? rawEl.GetDouble() : y;
                        CurrentDiameter = $"{y:0.00} mm";
                        CurrentDisplay  = $"{raw:0.00} mm";
                        AddLivePoint(x, raw, y);
                    }

                    if (root.TryGetProperty("totalPoints", out var tpEl))
                        PointsCount = tpEl.GetInt32().ToString();
                }
            }
            catch (Exception ex)
            {
                AppendLog("Errore parsing: " + ex.Message);
            }
        });
    }

    private void AddLivePoint(double x, double rawY, double firmwareY)
    {
        _ema = null;
        var measured = Math.Round(firmwareY, 3);

        // Remove existing point at same cm to trigger CollectionChanged (→ plot refresh)
        var existing = Points.FirstOrDefault(p => Math.Abs(p.X - x) < 0.0001);
        if (existing is not null)
            Points.Remove(existing);

        Points.Add(new MeasurementPoint { X = x, RawY = rawY, FilteredY = measured });
        PointsCount = Points.Count.ToString();
    }

    private static bool TryParseDouble(string text, out double value) =>
        double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
        double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.GetCultureInfo("it-IT"), out value);

    public void AppendLog(string line) =>
        LogText += (string.IsNullOrWhiteSpace(LogText) ? "" : Environment.NewLine) + line;
}
