namespace DiametroLineaDesktop.Models;

/// <summary>
/// One scanned line in the LINE ARCHIVE (21/12/2026, Stefano: "an archive of the scanned lines, a
/// database to draw from when designing new lines" — other makers' lines, or RazorBlade lines
/// scanned to check production). Each record is an existing line: profile from the scan, weight and
/// density (<see cref="MeasuredLineData"/>, whole line incl. core) and theoretical sink speed. It is
/// never a design: the RazorBlade projects stay .flp files (Design Mode, for production), and a
/// project can start from an archived line as its template.
///
/// Stored in SQLite (Services/LineArchive.cs); exported/imported one line at a time as JSON
/// (*.rgline). The computed fields (length, mass, AFTMA, sink speeds…) are a cache refreshed on
/// every save, so the archive can be searched and sorted without opening each line.
/// </summary>
public class ArchivedLine
{
    /// <summary>Database row id (0 = not saved yet). Not exported.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public long Id { get; set; }

    /// <summary>Stable identity, kept through export/import (no duplicates when a line comes back).</summary>
    public string Uid { get; set; } = Guid.NewGuid().ToString("N");

    // ── What the line is ──────────────────────────────────────────────────────
    public string Brand    { get; set; } = string.Empty;
    public string Model    { get; set; } = string.Empty;
    /// <summary>Size as written by the maker: "#5", "5/6", "WF8F"…</summary>
    public string Size     { get; set; } = string.Empty;
    /// <summary>Floating, Hover, Intermediate, Sinking… (free text, as declared).</summary>
    public string LineType { get; set; } = string.Empty;
    /// <summary>See <see cref="ArchiveSources"/>.</summary>
    public string Source   { get; set; } = ArchiveSources.Competitor;
    public string Color    { get; set; } = string.Empty;
    /// <summary>Who it was bought from or who made it.</summary>
    public string Supplier { get; set; } = string.Empty;
    /// <summary>Lot / reel / serial of the piece measured (production check).</summary>
    public string Lot      { get; set; } = string.Empty;

    /// <summary>The RazorBlade project (.flp) this line was produced from, for "measured vs design".</summary>
    public string ProjectPath { get; set; } = string.Empty;

    // ── Declared by the maker (to compare with the measured values) ───────────
    public double? DeclaredGrains   { get; set; }
    public double? DeclaredHeadM    { get; set; }
    public double? DeclaredLengthM  { get; set; }
    /// <summary>Declared sink rate as written ("1.5–2.5 ips", "S3"…).</summary>
    public string  DeclaredSink     { get; set; } = string.Empty;
    public string  DeclaredNotes    { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    // ── Measured ──────────────────────────────────────────────────────────────
    public DateTime  ScannedAt  { get; set; } = DateTime.UtcNow;
    public DateTime  CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime  ModifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Water the sink speeds are computed in.</summary>
    public bool   WaterIsSalt { get; set; }
    public double WaterTempC  { get; set; } = 20.0;

    public List<MeasurementPoint> ScanPoints { get; set; } = new();
    public MeasuredLineData? Measured { get; set; }

    /// <summary>The .flp this record was imported from (migration), for the record and to avoid importing twice.</summary>
    public string ImportedFrom { get; set; } = string.Empty;

    // ── Cache (recomputed on save; read by the archive list) ─────────────────
    public ArchivedLineStats Stats { get; set; } = new();

    public string DisplayName
    {
        get
        {
            var parts = new[] { Brand, Model, Size }.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim());
            var n = string.Join(" ", parts);
            return n.Length > 0 ? n : "Unnamed line";
        }
    }
}

/// <summary>Values computed from the scan and the density, stored so the list can show and sort them.</summary>
public class ArchivedLineStats
{
    public int     PointCount { get; set; }
    public double? LengthM    { get; set; }
    public double? DMinMm     { get; set; }
    public double? DMaxMm     { get; set; }
    /// <summary>Single material: the line's density; two materials: the head's.</summary>
    public double? DensityGCm3        { get; set; }
    public double? RunningDensityGCm3 { get; set; }
    public double? HeadEndCm          { get; set; }
    public double? MassG       { get; set; }
    public double? Grains30Ft  { get; set; }
    public int?    Affta       { get; set; }
    /// <summary>Theoretical rigid-body sink speed, in/s; negative = floating.</summary>
    public double? SinkWholeIns   { get; set; }
    /// <summary>Head and running line: only for a line with two densities, null when uniform.</summary>
    public double? SinkHeadIns    { get; set; }
    public double? SinkRunningIns { get; set; }
}

public static class ArchiveSources
{
    public const string Competitor   = "Competitor";
    public const string RbProduction = "RazorBlade - production check";
    public const string RbPrototype  = "RazorBlade - prototype";
    public static readonly string[] All = { Competitor, RbProduction, RbPrototype };
}
