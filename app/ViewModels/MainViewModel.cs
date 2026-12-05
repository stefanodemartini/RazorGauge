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
    private string _expectedLengthText = string.Empty;
    private string _lengthDeltaText = string.Empty;
    private bool   _lengthDeltaIsOff;
    private double _measuredLengthCm;
    private string _ppcText = "—";
    private string _ppcSourceText = string.Empty;
    private bool   _ppcIsCalibrated;
    private string _offsetText = "0.00 mm";
    private bool _scanReceiving;
    private bool _isGoToActive;
    private bool _smoothingEnabled = true;

    public ObservableCollection<MeasurementPoint> Points { get; } = new();
    public AppSettings Settings => _settings;

    public string ConnectionStatus { get => _connectionStatus; set => SetProperty(ref _connectionStatus, value); }
    public string MotorState       { get => _motorState;       set => SetProperty(ref _motorState, value); }
    public string CurrentLength    { get => _currentLength;    set => SetProperty(ref _currentLength, value); }

    /// <summary>
    /// The length a run is being checked against, typed in by hand, and how far the measured length
    /// is from it. For validating the measurement on a line whose length is already known, where
    /// the interesting figure is the difference and doing it in the head over 2700 cm invites
    /// exactly the arithmetic slip the check is meant to catch.
    ///
    /// Empty or unparseable means no check is running, and the readout stays blank rather than
    /// comparing against zero.
    /// </summary>
    public string ExpectedLengthText
    {
        get => _expectedLengthText;
        set { if (SetProperty(ref _expectedLengthText, value)) RefreshLengthDelta(); }
    }

    public string LengthDeltaText  { get => _lengthDeltaText;  set => SetProperty(ref _lengthDeltaText, value); }

    /// <summary>True once the difference exceeds a tenth of a percent, so a run that is off stands
    /// out instead of needing to be read.</summary>
    public bool LengthDeltaIsOff   { get => _lengthDeltaIsOff;  set => SetProperty(ref _lengthDeltaIsOff, value); }

    /// <summary>Last length reported by the device, cm. Public so the window can warn when a scan
    /// is enabled at a position that is not zero.</summary>
    public double MeasuredLengthCm => _measuredLengthCm;

    private double? _gotoTargetCm;   // target of the running GOTOPOS, from goto_status active:true

    private void SetMeasuredLength(double cm)
    {
        _measuredLengthCm = cm;
        CurrentLength = $"{cm:0.0} cm";
        RefreshLengthDelta();
    }

    private void RefreshLengthDelta()
    {
        if (!double.TryParse(_expectedLengthText, NumberStyles.Float, CultureInfo.CurrentCulture, out var expected)
         && !double.TryParse(_expectedLengthText, NumberStyles.Float, CultureInfo.InvariantCulture, out expected))
        {
            LengthDeltaText  = string.Empty;
            LengthDeltaIsOff = false;
            return;
        }
        if (expected <= 0)
        {
            LengthDeltaText  = string.Empty;
            LengthDeltaIsOff = false;
            return;
        }

        double delta = _measuredLengthCm - expected;
        double pct   = delta / expected * 100.0;
        LengthDeltaText  = $"{delta:+0.0;-0.0;0.0} cm   {pct:+0.00;-0.00;0.00}%";
        LengthDeltaIsOff = Math.Abs(pct) > 0.1;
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
    /// Only runs when Points is empty. This handler fires on EVERY successful connection, including
    /// an automatic reconnect after a dropped WebSocket — not just the first connect at app startup.
    /// Points already holds data whenever that reconnect happens mid-scan, or a project with its own
    /// ScanPoints was opened before connecting; re-running the fetch would blindly append the device's
    /// history on top (this method has no de-dup, unlike the live-point path), duplicating or
    /// scrambling the curve. Skipping when there is already something to protect is the safe default.
    /// </summary>
    public async Task LoadHistoryAsync()
    {
        if (Points.Count > 0)
        {
            AppendLog("Storico da /export non ricaricato — punti già presenti in sessione (evita duplicati su riconnessione)");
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
                            break;

                        case "scan_enabled":
                            ScanReceiving = root.TryGetProperty("value", out var seEl) && seEl.GetBoolean();
                            AppendLog("Ricezione: " + (ScanReceiving ? "ON" : "OFF"));
                            break;

                        case "goto_status":
                        {
                            var active    = root.TryGetProperty("active",    out var actEl)  && actEl.GetBoolean();
                            var completed = root.TryGetProperty("completed", out var compEl) && compEl.GetBoolean();
                            IsGoToActive = active;
                            if (active)
                            {
                                var target  = root.TryGetProperty("target",  out var tEl) ? tEl.GetDouble()  : 0;
                                var current = root.TryGetProperty("current", out var cEl) ? cEl.GetDouble()  : 0;
                                _gotoTargetCm = target;
                                GotoStatus = $"GOTOPOS attivo: {current:0.0} → {target:0.0} cm";
                            }
                            else
                            {
                                // The live {"cm":N} messages are floor()ed by the firmware (1499.9 → 1499); the final
                                // position carries a decimal, so show it rounded to the nearest cm (1499.9 → 1500).
                                // Firmware 1.0.3 reports completed:false when the slave ends the goto by itself, even on
                                // target: treat "within 0.5 cm of the target" as reached.
                                if (root.TryGetProperty("final_cm", out var finEl))
                                {
                                    var finRaw = finEl.GetDouble();
                                    SetMeasuredLength(Math.Round(finRaw, MidpointRounding.AwayFromZero));
                                    if (_gotoTargetCm is double tgt && Math.Abs(finRaw - tgt) < 0.5) completed = true;
                                    AppendLog($"Posizione finale: {finRaw:0.0} cm");
                                }
                                _gotoTargetCm = null;
                                GotoStatus = completed ? "✔ Target raggiunto" : "Movimento interrotto";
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
                            GotoStatus    = $"GOTOPOS: {cur:0.0}/{tar:0.0} cm — mancano {rem:0.0} cm";
                            SetMeasuredLength(cur);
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
