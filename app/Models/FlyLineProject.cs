namespace DiametroLineaDesktop.Models;

/// <summary>
/// Serializable model for a RazorGauge project (.flp file).
/// Contains the acquired scan profile, any imported comparison series,
/// and the design nodes drawn over the profile.
/// </summary>
public class FlyLineProject
{
    /// <summary>Schema version — increment when adding breaking fields so loaders can migrate.</summary>
    public int Version { get; set; } = 1;

    public string   Name       { get; set; } = "Untitled";
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public string   Notes      { get; set; } = string.Empty;

    /// <summary>Shared density mode: all segments use the same g/cm³ value.</summary>
    public bool   UseSharedDensity    { get; set; } = true;
    public double SharedDensityGCm3   { get; set; } = 0.0;

    /// <summary>Line type and format.</summary>
    /// <summary>
    /// Kept for files and app versions that predate <see cref="LineType"/>, and still written on
    /// save as "anything but floating" so an older build keeps showing a neutral line's
    /// compensation tools rather than hiding them.
    /// </summary>
    public bool IsSinking  { get; set; } = false;

    /// <summary>
    /// "Floating", "Neutral" or "Sinking". Absent in files written before it existed, which are
    /// read from <see cref="IsSinking"/> instead.
    /// </summary>
    public string LineType { get; set; } = string.Empty;
    public bool IsFullLine { get; set; } = false;   // false = shooting head, true = full line

    /// <summary>Sinking speed calculation settings.</summary>
    public string WaterType { get; set; } = "fresh";   // "fresh" | "salt"
    public double WaterTempC { get; set; } = 20.0;

    public List<MeasurementPoint>      ScanPoints        { get; set; } = new();
    public List<ProjectImportedSeries> ImportedSeries    { get; set; } = new();
    public List<ProjectDesignNode>     DesignNodes       { get; set; } = new();
    /// <summary>Persists user-edited segment names, specific weights and head flag across saves.</summary>
    public List<ProjectSegmentMeta>    SegmentMetadata   { get; set; } = new();
    /// <summary>Persists manually repositioned node label offsets (px).</summary>
    public List<NodeLabelOffset>       NodeLabelOffsets  { get; set; } = new();
    /// <summary>Hex colour of the design profile line, e.g. "DC3232".</summary>
    public string DesignLineColorHex { get; set; } = "DC3232";
    /// <summary>Free-text colour description shown in the PDF (e.g. "Red / White / Green in equal parts").</summary>
    public string ColorNote { get; set; } = string.Empty;
    /// <summary>Core material (e.g. "Braided multifilament nylon", "GSP (Spectra/Dyneema) braid").</summary>
    public string CoreType { get; set; } = string.Empty;

    /// <summary>
    /// Core diameter in mm — the nominal of the picked <see cref="CoreCatalog"/> entry, or whatever
    /// was typed over it. Null for a generic or hand-named core, which then draws nothing rather
    /// than guessing a size.
    /// </summary>
    public double? CoreDiameterMm { get; set; }

    /// <summary>
    /// Apparent density of the core (g/cm³, air in the braid included). Null = take it from the
    /// catalogue entry CoreType names; still null there = no core in the physics.
    /// </summary>
    public double? CoreDensityGCm3 { get; set; }

    /// <summary>
    /// True when every density in this file is the density of the compound (core + coating model,
    /// since 19/11/2026). False — every older file — means they are the density of the finished
    /// line as one homogeneous body; ProjectService.Load converts such a file at
    /// conserved mass (see <see cref="LineCore.ConvertLineDensitiesToCompound"/>).
    /// </summary>
    public bool DensityIsCompound { get; set; }

    /// <summary>
    /// The measured existing line (scan view): its own densities, independent of the design's.
    /// Null = not measured. See <see cref="MeasuredLineData"/>.
    /// </summary>
    public MeasuredLineData? MeasuredLine { get; set; }

    /// <summary>
    /// The archived line (Line Archive, <see cref="ArchivedLine.Uid"/>) this project was started from
    /// as a template ("New project from this line"). Null = drawn from scratch. A record of origin only:
    /// the project keeps its own copy of the scan and never changes the archived line.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? TemplateLineUid { get; set; }

    /// <summary>
    /// LEGACY, read only: a few hours on 21/12/2026 the app had an "Existing line / Design" switch
    /// that turned the design's own density into the line's. A file saved with it on is converted
    /// at load (ProjectService.Load): its densities move to <see cref="MeasuredLine"/>. Never written.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsExistingLine { get; set; }

    /// <summary>Whether the core is drawn in the design chart and printed on the PDF. Defaults to
    /// true, which costs nothing on a project that has no core diameter to show.</summary>
    public bool ShowCore { get; set; } = true;
    /// <summary>Text laser-marked on the line, shown in the PDF.</summary>
    public string LaserMark { get; set; } = string.Empty;
    /// <summary>Mark position: mm from the tip (X = 0). Empty = no mark at the tip side.</summary>
    public string LaserMarkFromTipMm { get; set; } = string.Empty;
    /// <summary>Mark position: mm from the rear end of the line. Empty = no mark at the rear side.</summary>
    public string LaserMarkFromEndMm { get; set; } = string.Empty;
    /// <summary>Coloured bands — legacy field kept for migration of old .flp files.</summary>
    public List<LineColorSection> ColorSections { get; set; } = new();

    /// <summary>Up to 4 nozzle materials, each with a fixed colour + density.</summary>
    public List<NozzleDefinition> NozzleDefinitions { get; set; } = new();
    /// <summary>Zone assignments: each zone uses one nozzle for its entire length.</summary>
    public List<NozzleZone>       NozzleZones       { get; set; } = new();

    /// <summary>Target sink speed (m/s) for the compensated profile. 0 = no IsoSink profile saved.</summary>
    public double CompTargetSpeedMs  { get; set; } = 0.0;
    /// <summary>Whether the compensated view was active when the project was last saved.</summary>
    public bool   ShowCompProfile    { get; set; } = false;
    /// <summary>True if this file is a forked compensated snapshot — it must not be compensated further.</summary>
    public bool   IsCompensatedDerivative { get; set; } = false;
    /// <summary>
    /// When a zone was given its own density (rather than a whole-line target-speed compensation),
    /// whether its diameters were mass-adjusted (true, the default) or left as drawn (false).
    /// Re-applied silently on load so a zone-derived profile doesn't need re-confirming every time.
    /// </summary>
    public bool   ZoneDensityAdaptDiameters { get; set; } = true;
    /// <summary>
    /// Project made from a prototype (Stefano, 31/12/2026): its materials are real pieces of line, not
    /// compounds to extrude, so densities closer than the production threshold (0.02) stay distinct.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool   ExactDensities { get; set; }
}

/// <summary>One nozzle = one material: a fixed (colour, density) compound.</summary>
public class NozzleDefinition
{
    public string ColorHex    { get; set; } = "DC3232";   // 6-char RGB, no '#'
    public double DensityGCm3 { get; set; } = 0.0;
    public string Label       { get; set; } = string.Empty;
}

/// <summary>A zone on the line that is extruded by a single nozzle.</summary>
public class NozzleZone
{
    public double StartCm    { get; set; }
    public double EndCm      { get; set; }
    public int    NozzleIndex { get; set; }   // 0-based index into NozzleDefinitions
}

public class ProjectImportedSeries
{
    public string   Name     { get; set; } = string.Empty;
    public double[] Xs       { get; set; } = Array.Empty<double>();
    public double[] Ys       { get; set; } = Array.Empty<double>();
    /// <summary>RGB hex color string, e.g. "#28C996".</summary>
    public string   ColorHex { get; set; } = "#28C996";
}

public class ProjectDesignNode
{
    public double X { get; set; }   // position in cm
    public double Y { get; set; }   // full diameter in mm
}

public class NodeLabelOffset
{
    public double NodeX { get; set; }
    public double LX    { get; set; }   // absolute data-coord X of label anchor
    public double LY    { get; set; }   // absolute data-coord Y of label anchor
}

public class LineColorSection
{
    public double StartCm  { get; set; }
    public double EndCm    { get; set; }
    public string ColorHex { get; set; } = "DC3232";  // 6-char RGB hex, no #
    public string Label    { get; set; } = string.Empty;
}

public class ProjectSegmentMeta
{
    public double StartCm    { get; set; }
    public double EndCm      { get; set; }
    public string Name       { get; set; } = string.Empty;
    public double SpecWeight { get; set; } = 0.0;
    public bool   IsHead     { get; set; } = false;
}
