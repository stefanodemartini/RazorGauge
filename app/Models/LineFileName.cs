using System.Globalization;
using System.Text.RegularExpressions;

namespace DiametroLineaDesktop.Models;

/// <summary>
/// The one naming rule of the line files (Stefano, 28/12/2026):
/// <c>commercial name + sink rate [+ IsoSink] + #AFTMA class</c>, e.g.
/// "Bellaria Special Opt.2 1.00ips IsoSink #7". A generator REPLACES the part it changes; it never
/// appends to the source's name (that gave "... Opt.2 #7 0.50 ips #7 1.00ips IsoSink 1.00ips").
/// Optional extras: "3noz" / "2noz" after IsoSink (fewer than 4 nozzles), "1.10gcm3" and a
/// closing "(note)" at the end.
/// </summary>
public sealed record LineFileName
{
    /// <summary>Commercial name, version/option included ("Bellaria Special Opt.2").</summary>
    public string  Model       { get; init; } = "";
    public double? SinkIps     { get; init; }
    public bool    IsFloating  { get; init; }
    public bool    IsIsoSink   { get; init; }
    /// <summary>Nozzle count of an IsoSink line when it is not the usual 4.</summary>
    public int?    Nozzles     { get; init; }
    /// <summary>AFTMA class, digits as written ("7").</summary>
    public string? AftmaClass  { get; init; }
    public double? DensityGCm3 { get; init; }
    /// <summary>Closing parentheses, brackets included ("(real)").</summary>
    public string  Note        { get; init; } = "";

    private const RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex OldIsoRx   = new(@"[ _]C(?= \d+(?:[.,]\d+)?\s?(?:ips|ins)\b|$)", RegexOptions.CultureInvariant);
    private static readonly Regex IsoRx      = new(@"(?<![a-z0-9])iso[ -]?sink(?![a-z0-9])", Opt);
    private static readonly Regex NozzleRx   = new(@"(?<![a-z0-9])([234])noz(?![a-z0-9])", Opt);
    private static readonly Regex DensityRx  = new(@"(?<![\w.,])(\d+(?:[.,]\d+)?)\s?gcm3(?![a-z0-9])", Opt);
    private static readonly Regex SpeedRx    = new(@"(?<![\w.,])(\d+(?:[.,]\d+)?)\s?(?:ips|ins)(?![a-z0-9])", Opt);
    private static readonly Regex ClassRx    = new(@"#\s?(\d{1,2})(?!\d)", Opt);
    private static readonly Regex FloatingRx = new(@"\(floating\)|(?<![a-z0-9])floating(?![a-z0-9])", Opt);
    private static readonly Regex NoteRx     = new(@"(?:\s*\([^()]*\))+\s*$", Opt);

    /// <summary>Reads a name in any order, old ones included. A part written more than once is
    /// what the old generators left behind: the last one is what the file actually is.</summary>
    public static LineFileName Parse(string name)
    {
        string rest = name;
        Match? Take(Regex rx)
        {
            var all = rx.Matches(rest);
            if (all.Count == 0) return null;
            rest = rx.Replace(rest, " ");
            return all[^1];
        }
        static double Num(Match m) => double.Parse(m.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);

        bool oldIso   = Take(OldIsoRx) != null;
        bool iso      = Take(IsoRx) != null || oldIso;
        var  noz      = Take(NozzleRx);
        var  density  = Take(DensityRx);
        var  speed    = Take(SpeedRx);
        var  cls      = Take(ClassRx);
        bool floating = Take(FloatingRx) != null;
        string note   = Take(NoteRx)?.Value.Trim() ?? "";
        string model  = Regex.Replace(rest, @"\s+", " ").Trim(' ', '_');

        return new LineFileName
        {
            Model       = model,
            SinkIps     = speed != null ? Num(speed) : null,
            IsFloating  = floating && speed == null,
            IsIsoSink   = iso,
            Nozzles     = noz != null ? int.Parse(noz.Groups[1].Value) : null,
            AftmaClass  = cls?.Groups[1].Value,
            DensityGCm3 = density != null ? Num(density) : null,
            Note        = note,
        };
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Model.Length > 0) parts.Add(Model);
        if (SinkIps is double v) parts.Add(v.ToString("0.00", CultureInfo.InvariantCulture) + "ips");
        else if (IsFloating)     parts.Add("Floating");
        if (IsIsoSink)
        {
            parts.Add("IsoSink");
            if (Nozzles is int n && n < 4) parts.Add($"{n}noz");
        }
        if (AftmaClass != null)         parts.Add("#" + AftmaClass);
        if (DensityGCm3 is double rho)  parts.Add(rho.ToString("0.00", CultureInfo.InvariantCulture) + "gcm3");
        if (Note.Length > 0)            parts.Add(Note);
        return string.Join(" ", parts);
    }

    /// <summary>The source's name with the class filled in from the line's own weight when the
    /// name doesn't say it (0 = not classifiable, left out).</summary>
    public static LineFileName ForSource(string sourceName, int computedClass)
    {
        var n = Parse(sourceName);
        return n.AftmaClass == null && computedClass > 0 ? n with { AftmaClass = computedClass.ToString() } : n;
    }

    /// <summary>The IsoSink line compensated from this one.</summary>
    public LineFileName AsIsoSink(double ips, int nozzles) => this with
        { SinkIps = ips, IsFloating = false, IsIsoSink = true, Nozzles = nozzles, DensityGCm3 = null };

    /// <summary>A family member: the parts named in <paramref name="label"/> ("#7", "1.00ips",
    /// "Floating", "1.10gcm3 0.45ips") replace the source's. Always one plain NC design. The density
    /// stays in the name only where the sink rate can't tell two variants apart (floating ones).</summary>
    public LineFileName AsVariant(string label)
    {
        var v = Parse(label);
        bool newSpeed = v.SinkIps != null || v.IsFloating;
        return this with
        {
            SinkIps     = newSpeed ? v.SinkIps : SinkIps,
            IsFloating  = newSpeed ? v.IsFloating : IsFloating,
            IsIsoSink   = false,
            Nozzles     = null,
            AftmaClass  = v.AftmaClass ?? AftmaClass,
            DensityGCm3 = v.IsFloating ? v.DensityGCm3 : newSpeed ? null : DensityGCm3,
        };
    }
}
