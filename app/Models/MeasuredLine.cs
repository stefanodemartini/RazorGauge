namespace DiametroLineaDesktop.Models;

/// <summary>
/// The EXISTING line as measured (21/12/2026, Stefano: "scan = existing line, design = project").
/// Independent of the design in the same file: nothing here is a compound, a nozzle or a zone.
///
/// The line is one homogeneous body per material: its density is the whole line's, core included,
/// ρ = m / V with V integrated from the scan. Either one material (<see cref="DensityGCm3"/>) or,
/// from separate weighings, a head and a running line (<see cref="HeadDensityGCm3"/> /
/// <see cref="RunningDensityGCm3"/>, boundary <see cref="HeadEndCm"/>). Never more than two:
/// lines with more density sections are compensated lines, i.e. design work.
/// </summary>
public class MeasuredLineData
{
    /// <summary>Single material: whole-line density (g/cm³). 0 = not measured.</summary>
    public double DensityGCm3 { get; set; }

    /// <summary>Two materials (head + running line weighed separately). Null = single material.</summary>
    public double? HeadDensityGCm3 { get; set; }
    public double? RunningDensityGCm3 { get; set; }

    /// <summary>
    /// End of the head (cm from the tip, scan X). With two materials it is where the material
    /// changes; with one it only says which part to report as "head". Null = no head given.
    /// </summary>
    public double? HeadEndCm { get; set; }

    /// <summary>
    /// The stretch of the scan that IS the line (cm, scan positions; Stefano 28/12/2026): leaves out a
    /// joining knot or a loop at an end. Null = the scan's own end. The points outside are kept.
    /// </summary>
    public double? RangeFromCm { get; set; }
    public double? RangeToCm   { get; set; }

    /// <summary>What was put on the scale, for the record (shown in the photograph and the PDF).</summary>
    public List<MeasuredWeighing> Weighings { get; set; } = new();

    public DateTime? MeasuredAt { get; set; }

    public bool IsTwoMaterials => HeadDensityGCm3 is > 0 && RunningDensityGCm3 is > 0 && HeadEndCm is not null;
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasRange => RangeFromCm is not null || RangeToCm is not null;
    /// <summary>Something worth saving, even before the line is weighed.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasData => HasDensity || HasRange || HeadEndCm is not null;
    public bool InRange(double xCm) => xCm >= (RangeFromCm ?? double.MinValue) - 1e-6 && xCm <= (RangeToCm ?? double.MaxValue) + 1e-6;
    public bool HasDensity => IsTwoMaterials || DensityGCm3 > 0;

    /// <summary>Head and running line on the scale one at a time, cut where the head ends (also when the two
    /// densities came out equal and the line is one material).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsWeighedInTwo => Weighings.Count == 2 && Weighings[0].Piece == "Head"
                               && Math.Abs(Weighings[0].ToCm - Weighings[1].FromCm) < 0.5;

    /// <summary>Below this difference two materials are one (same as MainWindow.DensityMergeThreshold).</summary>
    public const double MergeThreshold = 0.02;

    /// <summary>Densities from the two weighings (head first): ρ = m / V each; within the threshold, one
    /// material with (m₁ + m₂) / (V₁ + V₂).</summary>
    public void SetFromTwoWeighings(List<MeasuredWeighing> w)
    {
        double head = w[0].WeightG / w[0].VolumeCm3, run = w[1].WeightG / w[1].VolumeCm3;
        bool one = Math.Abs(head - run) <= MergeThreshold;
        DensityGCm3 = one ? (w[0].WeightG + w[1].WeightG) / (w[0].VolumeCm3 + w[1].VolumeCm3) : 0;
        HeadDensityGCm3 = one ? null : head;
        RunningDensityGCm3 = one ? null : run;
        HeadEndCm = w[0].ToCm;
        Weighings = w;
    }

    /// <summary>Density at a point of the line (cm from the tip).</summary>
    public double DensityAt(double xCm)
        => IsTwoMaterials ? (xCm < HeadEndCm!.Value ? HeadDensityGCm3!.Value : RunningDensityGCm3!.Value) : DensityGCm3;
}

/// <summary>One weighing: a stretch of the scan and its weight; V is the scan volume of that stretch.</summary>
public class MeasuredWeighing
{
    public string Piece { get; set; } = string.Empty;   // "Whole line", "Head", "Running line" ("Stretch": before 31/12/2026)
    public double FromCm { get; set; }
    public double ToCm { get; set; }
    public double WeightG { get; set; }
    public double VolumeCm3 { get; set; }
    /// <summary>Volume of the design nodes over the same stretch minus the scan's, %; null if no nodes.</summary>
    public double? NodesVsScanPct { get; set; }
}
