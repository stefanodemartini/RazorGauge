using System.IO;
using System.Text.Json;
using DiametroLineaDesktop.Models;
using Microsoft.Data.Sqlite;

namespace DiametroLineaDesktop.Services;

/// <summary>
/// The LINE ARCHIVE: every scanned existing line in one SQLite file (21/12/2026, Stefano's choice:
/// SQLite + JSON export, this PC only). Metadata and the computed values are plain columns, so the
/// archive can be searched and sorted (and read by any SQLite tool / Python's sqlite3); the profile
/// is a compact blob (X, raw Ø, filtered Ø as little-endian doubles) and the weighings a JSON text.
///
/// Location: Documents\FlyLineProfiler\Archive\LineArchive.db. Not in a synced folder (OneDrive /
/// Dropbox must not copy an open database). A copy goes to Archive\Backups at the first use in each
/// session; the last <see cref="BackupsKept"/> are kept.
/// </summary>
public static class LineArchive
{
    public const int SchemaVersion = 1;
    public const int BackupsKept = 20;
    public const string ExportExtension = ".rgline";
    public const string ExportFilter = "RazorGauge archived line (*.rgline)|*.rgline";

    /// <summary>RAZORGAUGE_ARCHIVE_DIR overrides the folder (tests, or an archive kept elsewhere).</summary>
    public static string Folder =>
        Environment.GetEnvironmentVariable("RAZORGAUGE_ARCHIVE_DIR") is { Length: > 0 } dir ? dir
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "FlyLineProfiler", "Archive");
    public static string DbPath => Path.Combine(Folder, "LineArchive.db");

    /// <summary>Raised after any insert / update / delete, so open archive views refresh.</summary>
    public static event Action? Changed;

    private static bool _ready;
    private static readonly object _lock = new();
    private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };

    private static SqliteConnection Open()
    {
        lock (_lock)
        {
            if (!_ready)
            {
                Directory.CreateDirectory(Folder);
                bool existed = File.Exists(DbPath);
                using (var c = new SqliteConnection($"Data Source={DbPath}"))
                {
                    c.Open();
                    if (existed) Backup(c);
                    CreateSchema(c);
                }
                _ready = true;
            }
        }
        var conn = new SqliteConnection($"Data Source={DbPath}");
        conn.Open();
        return conn;
    }

    private static void CreateSchema(SqliteConnection c)
    {
        Exec(c, """
            CREATE TABLE IF NOT EXISTS meta (key TEXT PRIMARY KEY, value TEXT);
            CREATE TABLE IF NOT EXISTS lines (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                uid TEXT NOT NULL UNIQUE,
                brand TEXT NOT NULL DEFAULT '', model TEXT NOT NULL DEFAULT '', size TEXT NOT NULL DEFAULT '',
                line_type TEXT NOT NULL DEFAULT '', source TEXT NOT NULL DEFAULT '',
                color TEXT NOT NULL DEFAULT '', supplier TEXT NOT NULL DEFAULT '', lot TEXT NOT NULL DEFAULT '',
                project_path TEXT NOT NULL DEFAULT '',
                declared_grains REAL, declared_head_m REAL, declared_length_m REAL,
                declared_sink TEXT NOT NULL DEFAULT '', declared_notes TEXT NOT NULL DEFAULT '',
                notes TEXT NOT NULL DEFAULT '',
                scanned_at TEXT NOT NULL, created_at TEXT NOT NULL, modified_at TEXT NOT NULL,
                water_salt INTEGER NOT NULL DEFAULT 0, water_temp_c REAL NOT NULL DEFAULT 20,
                measured_json TEXT,
                points BLOB NOT NULL, point_count INTEGER NOT NULL,
                imported_from TEXT NOT NULL DEFAULT '',
                length_m REAL, d_min_mm REAL, d_max_mm REAL,
                density REAL, density_running REAL, head_end_cm REAL,
                mass_g REAL, grains_30ft REAL, affta INTEGER,
                sink_whole_ips REAL, sink_head_ips REAL, sink_running_ips REAL
            );
            CREATE INDEX IF NOT EXISTS ix_lines_brand ON lines(brand, model);
            CREATE INDEX IF NOT EXISTS ix_lines_imported ON lines(imported_from);
            """);
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO meta(key, value) VALUES ('schema_version', $v)";
        cmd.Parameters.AddWithValue("$v", SchemaVersion.ToString());
        cmd.ExecuteNonQuery();
    }

    private static void Exec(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    /// <summary>Consistent copy of the database (SQLite backup API), oldest copies removed.</summary>
    private static void Backup(SqliteConnection c)
    {
        try
        {
            var dir = Path.Combine(Folder, "Backups");
            Directory.CreateDirectory(dir);
            var dest = Path.Combine(dir, $"LineArchive_{DateTime.Now:yyyyMMdd_HHmmss}.db");
            using (var b = new SqliteConnection($"Data Source={dest}"))
            {
                b.Open();
                c.BackupDatabase(b);
            }
            SqliteConnection.ClearAllPools();
            foreach (var old in new DirectoryInfo(dir).GetFiles("LineArchive_*.db")
                         .OrderByDescending(f => f.Name).Skip(BackupsKept))
                old.Delete();
        }
        catch { /* a failed backup must never stop the archive from opening */ }
    }

    // ── Read ──────────────────────────────────────────────────────────────────

    private const string ListColumns =
        "id, uid, brand, model, size, line_type, source, color, supplier, lot, project_path, " +
        "declared_grains, declared_head_m, declared_length_m, declared_sink, declared_notes, notes, " +
        "scanned_at, created_at, modified_at, water_salt, water_temp_c, imported_from, point_count, " +
        "length_m, d_min_mm, d_max_mm, density, density_running, head_end_cm, mass_g, grains_30ft, affta, " +
        "sink_whole_ips, sink_head_ips, sink_running_ips";

    /// <summary>All lines, latest scan first (dates are stored as UTC ISO text), WITHOUT profile and weighings (fast, for the list). Use <see cref="Get"/> for one line.</summary>
    public static List<ArchivedLine> ListAll()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT {ListColumns} FROM lines ORDER BY scanned_at DESC, id DESC";
        var list = new List<ArchivedLine>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadHeader(r));
        return list;
    }

    /// <summary>The lines linked to this project file, latest scan first (no profile, as <see cref="ListAll"/>).</summary>
    public static List<ArchivedLine> LinkedTo(string projectPath)
    {
        string full = Path.GetFullPath(projectPath);
        return ListAll().Where(l => l.ProjectPath.Length > 0
            && string.Equals(Path.GetFullPath(l.ProjectPath), full, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>The whole line: profile and weighings included. Null if it no longer exists.</summary>
    public static ArchivedLine? Get(long id)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT {ListColumns}, points, measured_json FROM lines WHERE id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return ReadWhole(r);
    }

    /// <summary>Every line with profile and weighings, latest scan first (the prototype piece library).
    /// A row that cannot be read is left out: it must not hide the others.</summary>
    public static List<ArchivedLine> ListAllWithScan()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT {ListColumns}, points, measured_json FROM lines ORDER BY scanned_at DESC, id DESC";
        var list = new List<ArchivedLine>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            try { list.Add(ReadWhole(r)); } catch { /* damaged row */ }
        return list;
    }

    private static ArchivedLine ReadWhole(SqliteDataReader r)
    {
        var line = ReadHeader(r);
        int n = r.GetOrdinal("points");
        line.ScanPoints = UnpackPoints((byte[])r.GetValue(n));
        int mj = r.GetOrdinal("measured_json");
        if (!r.IsDBNull(mj))
            line.Measured = JsonSerializer.Deserialize<MeasuredLineData>(r.GetString(mj), _json);
        return line;
    }

    /// <summary>Paths of the .flp files already imported (migration list).</summary>
    public static HashSet<string> ImportedSources()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT imported_from FROM lines WHERE imported_from <> ''";
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var r = cmd.ExecuteReader();
        while (r.Read()) set.Add(r.GetString(0));
        return set;
    }

    /// <summary>
    /// The archived line holding exactly this scan (same points, byte for byte), else null: tells an
    /// older project whether its reference scan is already in the archive. Tried as given and sorted
    /// by X, the two orders the archive is written in (import keeps the file's order).
    /// </summary>
    public static (long Id, string Uid)? FindByScan(IEnumerable<MeasurementPoint> points)
    {
        var list = points.ToList();
        if (list.Count < 2) return null;
        using var c = Open();
        foreach (var pts in new[] { list, list.OrderBy(p => p.X).ToList() })
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT id, uid FROM lines WHERE point_count = $n AND points = $p LIMIT 1";
            cmd.Parameters.AddWithValue("$n", pts.Count);
            cmd.Parameters.AddWithValue("$p", PackPoints(pts));
            using var r = cmd.ExecuteReader();
            if (r.Read()) return (r.GetInt64(0), r.GetString(1));
        }
        return null;
    }

    public static long? FindByUid(string uid)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id FROM lines WHERE uid = $u";
        cmd.Parameters.AddWithValue("$u", uid);
        return cmd.ExecuteScalar() is long id ? id : null;
    }

    private static ArchivedLine ReadHeader(SqliteDataReader r)
    {
        string S(string col) => r.IsDBNull(r.GetOrdinal(col)) ? "" : r.GetString(r.GetOrdinal(col));
        double? D(string col) => r.IsDBNull(r.GetOrdinal(col)) ? null : r.GetDouble(r.GetOrdinal(col));
        DateTime T(string col) => DateTime.TryParse(S(col), null, System.Globalization.DateTimeStyles.RoundtripKind, out var t) ? t : DateTime.MinValue;
        int affta = r.GetOrdinal("affta");
        return new ArchivedLine
        {
            Id = r.GetInt64(r.GetOrdinal("id")), Uid = S("uid"),
            Brand = S("brand"), Model = S("model"), Size = S("size"), LineType = S("line_type"), Source = S("source"),
            Color = S("color"), Supplier = S("supplier"), Lot = S("lot"), ProjectPath = S("project_path"),
            DeclaredGrains = D("declared_grains"), DeclaredHeadM = D("declared_head_m"), DeclaredLengthM = D("declared_length_m"),
            DeclaredSink = S("declared_sink"), DeclaredNotes = S("declared_notes"), Notes = S("notes"),
            ScannedAt = T("scanned_at"), CreatedAt = T("created_at"), ModifiedAt = T("modified_at"),
            WaterIsSalt = r.GetInt64(r.GetOrdinal("water_salt")) != 0, WaterTempC = r.GetDouble(r.GetOrdinal("water_temp_c")),
            ImportedFrom = S("imported_from"),
            Stats = new ArchivedLineStats
            {
                PointCount = (int)r.GetInt64(r.GetOrdinal("point_count")),
                LengthM = D("length_m"), DMinMm = D("d_min_mm"), DMaxMm = D("d_max_mm"),
                DensityGCm3 = D("density"), RunningDensityGCm3 = D("density_running"), HeadEndCm = D("head_end_cm"),
                MassG = D("mass_g"), Grains30Ft = D("grains_30ft"),
                Affta = r.IsDBNull(affta) ? null : (int)r.GetInt64(affta),
                SinkWholeIns = D("sink_whole_ips"), SinkHeadIns = D("sink_head_ips"), SinkRunningIns = D("sink_running_ips"),
            },
        };
    }

    // ── Write ─────────────────────────────────────────────────────────────────

    /// <summary>Inserts (Id 0) or updates the line; recomputes the cached values first. Returns the id.</summary>
    /// <summary>"Razorblade", "razor blade", "RAZORBLADE"... all mean our own lines.</summary>
    public static bool IsRazorBlade(string? brand) =>
        string.Equals((brand ?? "").Replace(" ", "").Trim(), "RazorBlade", StringComparison.OrdinalIgnoreCase);

    public static long Save(ArchivedLine line)
    {
        if (line.ScanPoints.Count(p => p.FilteredY > 0) < 2)
            throw new InvalidOperationException("A line needs a scan (at least two points) to go in the archive.");
        if (IsRazorBlade(line.Brand)) line.Brand = "RazorBlade";   // one spelling, or the filter splits it
        line.ModifiedAt = DateTime.UtcNow;
        line.Stats = ComputeStats(line);
        var s = line.Stats;

        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = line.Id == 0
            ? """
              INSERT INTO lines (uid, brand, model, size, line_type, source, color, supplier, lot, project_path,
                declared_grains, declared_head_m, declared_length_m, declared_sink, declared_notes, notes,
                scanned_at, created_at, modified_at, water_salt, water_temp_c, measured_json, points, point_count,
                imported_from, length_m, d_min_mm, d_max_mm, density, density_running, head_end_cm, mass_g,
                grains_30ft, affta, sink_whole_ips, sink_head_ips, sink_running_ips)
              VALUES ($uid, $brand, $model, $size, $type, $source, $color, $supplier, $lot, $project,
                $dg, $dh, $dl, $ds, $dn, $notes, $scanned, $created, $modified, $salt, $temp, $measured, $points, $n,
                $imported, $len, $dmin, $dmax, $rho, $rhorun, $he, $mass, $gr, $affta, $sw, $sh, $sr);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE lines SET uid=$uid, brand=$brand, model=$model, size=$size, line_type=$type, source=$source,
                color=$color, supplier=$supplier, lot=$lot, project_path=$project, declared_grains=$dg,
                declared_head_m=$dh, declared_length_m=$dl, declared_sink=$ds, declared_notes=$dn, notes=$notes,
                scanned_at=$scanned, created_at=$created, modified_at=$modified, water_salt=$salt, water_temp_c=$temp,
                measured_json=$measured, points=$points, point_count=$n, imported_from=$imported, length_m=$len,
                d_min_mm=$dmin, d_max_mm=$dmax, density=$rho, density_running=$rhorun, head_end_cm=$he, mass_g=$mass,
                grains_30ft=$gr, affta=$affta, sink_whole_ips=$sw, sink_head_ips=$sh, sink_running_ips=$sr
              WHERE id = $id;
              SELECT $id;
              """;
        object N(double? v) => v is double d && !double.IsNaN(d) && !double.IsInfinity(d) ? d : DBNull.Value;
        var p = cmd.Parameters;
        p.AddWithValue("$id", line.Id);
        p.AddWithValue("$uid", line.Uid);
        p.AddWithValue("$brand", line.Brand.Trim());
        p.AddWithValue("$model", line.Model.Trim());
        p.AddWithValue("$size", line.Size.Trim());
        p.AddWithValue("$type", line.LineType.Trim());
        p.AddWithValue("$source", line.Source);
        p.AddWithValue("$color", line.Color.Trim());
        p.AddWithValue("$supplier", line.Supplier.Trim());
        p.AddWithValue("$lot", line.Lot.Trim());
        p.AddWithValue("$project", line.ProjectPath);
        p.AddWithValue("$dg", N(line.DeclaredGrains));
        p.AddWithValue("$dh", N(line.DeclaredHeadM));
        p.AddWithValue("$dl", N(line.DeclaredLengthM));
        p.AddWithValue("$ds", line.DeclaredSink);
        p.AddWithValue("$dn", line.DeclaredNotes);
        p.AddWithValue("$notes", line.Notes);
        p.AddWithValue("$scanned", line.ScannedAt.ToUniversalTime().ToString("o"));
        p.AddWithValue("$created", line.CreatedAt.ToUniversalTime().ToString("o"));
        p.AddWithValue("$modified", line.ModifiedAt.ToUniversalTime().ToString("o"));
        p.AddWithValue("$salt", line.WaterIsSalt ? 1 : 0);
        p.AddWithValue("$temp", line.WaterTempC);
        p.AddWithValue("$measured", line.Measured is { HasData: true } m ? JsonSerializer.Serialize(m, _json) : DBNull.Value);
        p.AddWithValue("$points", PackPoints(line.ScanPoints));
        p.AddWithValue("$n", line.ScanPoints.Count);
        p.AddWithValue("$imported", line.ImportedFrom);
        p.AddWithValue("$len", N(s.LengthM));
        p.AddWithValue("$dmin", N(s.DMinMm));
        p.AddWithValue("$dmax", N(s.DMaxMm));
        p.AddWithValue("$rho", N(s.DensityGCm3));
        p.AddWithValue("$rhorun", N(s.RunningDensityGCm3));
        p.AddWithValue("$he", N(s.HeadEndCm));
        p.AddWithValue("$mass", N(s.MassG));
        p.AddWithValue("$gr", N(s.Grains30Ft));
        p.AddWithValue("$affta", s.Affta is int a ? a : DBNull.Value);
        p.AddWithValue("$sw", N(s.SinkWholeIns));
        p.AddWithValue("$sh", N(s.SinkHeadIns));
        p.AddWithValue("$sr", N(s.SinkRunningIns));
        line.Id = Convert.ToInt64(cmd.ExecuteScalar());
        Changed?.Invoke();
        return line.Id;
    }

    /// <summary>Raised with the ids just deleted: a tab still showing one of them keeps its scan, unsaved.</summary>
    public static event Action<IReadOnlyCollection<long>>? Deleted;
    /// <summary>Raised when a line is linked to a project (id, path; "" = no project).</summary>
    public static event Action<long, string>? ProjectLinked;

    public static string DeletedFolder => Path.Combine(Folder, "Deleted");

    /// <summary>
    /// Deletes the lines. Each one is first written to Archive\Deleted as a *.rgline, so it can come
    /// back with "Import line…"; if that copy cannot be written nothing is deleted (it throws).
    /// </summary>
    public static void Delete(IReadOnlyCollection<long> ids)
    {
        Directory.CreateDirectory(DeletedFolder);
        foreach (var id in ids)
            if (Get(id) is { } line)
            {
                var name = string.Concat(line.DisplayName.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
                Export(line, Path.Combine(DeletedFolder, $"{name}_{DateTime.Now:yyyyMMdd_HHmmss}_{id}{ExportExtension}"));
            }
        using (var c = Open())
        using (var t = c.BeginTransaction())
        {
            foreach (var id in ids)
            {
                using var cmd = c.CreateCommand();
                cmd.Transaction = t;
                cmd.CommandText = "DELETE FROM lines WHERE id = $id";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
            t.Commit();
        }
        Deleted?.Invoke(ids);
        Changed?.Invoke();
    }

    /// <summary>Links lines to a RazorBlade project (.flp), or removes the link (""). Only that field is written.</summary>
    public static void SetProject(IReadOnlyCollection<long> ids, string path)
    {
        using (var c = Open())
        using (var t = c.BeginTransaction())
        {
            foreach (var id in ids)
            {
                using var cmd = c.CreateCommand();
                cmd.Transaction = t;
                cmd.CommandText = "UPDATE lines SET project_path = $p, modified_at = $m WHERE id = $id";
                cmd.Parameters.AddWithValue("$p", path);
                cmd.Parameters.AddWithValue("$m", DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
            t.Commit();
        }
        foreach (var id in ids) ProjectLinked?.Invoke(id, path);
        Changed?.Invoke();
    }

    // ── Computed values ───────────────────────────────────────────────────────

    /// <summary>The line's profile: the scan, without the ends left out of the analysis (knots, loops).</summary>
    public static List<(double X, double D)> ScanOf(ArchivedLine line)
        => WholeScanOf(line).Where(p => line.Measured?.InRange(p.X) ?? true).ToList();

    private static List<(double X, double D)> WholeScanOf(ArchivedLine line)
        => line.ScanPoints.Where(p => p.FilteredY > 0).OrderBy(p => p.X).Select(p => (p.X, p.FilteredY)).ToList();

    public static MeasuredLineAnalysis.Result? Analyse(ArchivedLine line)
        => MeasuredLineAnalysis.Compute(WholeScanOf(line), line.Measured, line.WaterIsSalt, line.WaterTempC);

    public static ArchivedLineStats ComputeStats(ArchivedLine line)
    {
        var scan = ScanOf(line);
        var s = new ArchivedLineStats { PointCount = line.ScanPoints.Count };
        if (scan.Count >= 2)
        {
            s.LengthM = (scan[^1].X - scan[0].X) / 100.0;
            s.DMinMm = scan.Min(p => p.D);
            s.DMaxMm = scan.Max(p => p.D);
        }
        var m = line.Measured;
        if (m is { HasDensity: true })
        {
            s.DensityGCm3 = m.IsTwoMaterials ? m.HeadDensityGCm3 : m.DensityGCm3;
            s.RunningDensityGCm3 = m.IsTwoMaterials ? m.RunningDensityGCm3 : null;
            s.HeadEndCm = m.HeadEndCm;
            if (Analyse(line) is { } r)
            {
                s.MassG = r.MassG;
                s.Grains30Ft = r.Grains30Ft;
                s.Affta = r.AfftaLw > 0 ? r.AfftaLw : null;
                s.SinkWholeIns = r.WholeSinkIns;
                // Head and running line only with two densities; a uniform line has one speed (Stefano 28/12/2026).
                bool two = m.IsTwoMaterials && r.HeadEndCm is not null;
                s.SinkHeadIns = two ? r.HeadSinkIns : null;
                s.SinkRunningIns = two ? r.RunningSinkIns : null;
            }
        }
        return s;
    }

    // ── Profile blob ──────────────────────────────────────────────────────────

    private static byte[] PackPoints(List<MeasurementPoint> pts)
    {
        var buf = new byte[pts.Count * 24];
        var span = buf.AsSpan();
        for (int i = 0; i < pts.Count; i++)
        {
            BitConverter.TryWriteBytes(span.Slice(i * 24, 8), pts[i].X);
            BitConverter.TryWriteBytes(span.Slice(i * 24 + 8, 8), pts[i].RawY);
            BitConverter.TryWriteBytes(span.Slice(i * 24 + 16, 8), pts[i].FilteredY);
        }
        return buf;
    }

    private static List<MeasurementPoint> UnpackPoints(byte[] buf)
    {
        int n = buf.Length / 24;
        var list = new List<MeasurementPoint>(n);
        for (int i = 0; i < n; i++)
            list.Add(new MeasurementPoint
            {
                X = BitConverter.ToDouble(buf, i * 24),
                RawY = BitConverter.ToDouble(buf, i * 24 + 8),
                FilteredY = BitConverter.ToDouble(buf, i * 24 + 16),
            });
        return list;
    }

    // ── Export / import (one line as JSON) ────────────────────────────────────

    public static void Export(ArchivedLine line, string path)
    {
        line.Stats = ComputeStats(line);
        File.WriteAllText(path, JsonSerializer.Serialize(line, _json), System.Text.Encoding.UTF8);
    }

    /// <summary>Reads an exported line. Same Uid already in the archive → returns its id in <paramref name="existingId"/>.</summary>
    public static ArchivedLine ReadExport(string path, out long? existingId)
    {
        var line = JsonSerializer.Deserialize<ArchivedLine>(File.ReadAllText(path), _json)
                   ?? throw new InvalidDataException("Not an archived line.");
        if (string.IsNullOrWhiteSpace(line.Uid)) line.Uid = Guid.NewGuid().ToString("N");
        existingId = FindByUid(line.Uid);
        return line;
    }
}
