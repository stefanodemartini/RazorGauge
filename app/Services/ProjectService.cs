using System.IO;
using System.Text;
using System.Text.Json;
using DiametroLineaDesktop.Models;

namespace DiametroLineaDesktop.Services;

public static class ProjectService
{
    public static string DefaultProjectFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                     "FlyLineProfiler", "Projects");

    public const string FileFilter    = "RazorGauge project (*.flp)|*.flp";
    /// <summary>
    /// Resta ".flp" anche dopo che il prodotto si chiama RazorGauge: cambiarla renderebbe
    /// invisibili tutti i progetti gia salvati e romperebbe le associazioni di sistema, in cambio
    /// di nulla. L'estensione identifica il formato, non il nome commerciale.
    /// </summary>
    public const string FileExtension = ".flp";

    private static readonly JsonSerializerOptions _opts = new() { WriteIndented = true };

    public static void Save(FlyLineProject project, string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        project.ModifiedAt = DateTime.UtcNow;
        File.WriteAllText(path, JsonSerializer.Serialize(project, _opts), Encoding.UTF8);
    }

    public static FlyLineProject Load(string path)
    {
        var json = File.ReadAllText(path, Encoding.UTF8);
        var project = JsonSerializer.Deserialize<FlyLineProject>(json, _opts)
               ?? throw new InvalidDataException("Invalid or empty project file.");
        // Files before 19/11/2026 store the density of the finished line as one body; from now on
        // every density is the compound's. Converted here, once, at conserved mass, for the app
        // and the CLI alike; the next save writes the compound values and the flag.
        LastLoadConvertedDensities = LineCore.ConvertLineDensitiesToCompound(project);
        LastLoadConvertedExistingLine = ConvertLegacyExistingLine(project);
        return project;
    }

    /// <summary>True when the last <see cref="Load"/> moved the legacy "Existing line" densities.</summary>
    public static bool LastLoadConvertedExistingLine { get; private set; }

    /// <summary>
    /// A file saved on 21/12/2026 with the short-lived "Existing line" switch on carries the measured
    /// line's densities in the DESIGN fields: the line density as the shared density and, for a head
    /// weighed apart, a zone on a nozzle labelled "Head" from the start of the line. Moves them to
    /// <see cref="FlyLineProject.MeasuredLine"/> and takes that zone and nozzle out of the design.
    /// The shared density stays as it was (the design keeps a starting value); the weights were
    /// never saved, so <see cref="MeasuredLineData.Weighings"/> stays empty.
    /// </summary>
    private static bool ConvertLegacyExistingLine(FlyLineProject p)
    {
        if (!p.IsExistingLine) return false;
        p.IsExistingLine = false;
        if (p.MeasuredLine is { HasDensity: true }) return true;

        var m = new MeasuredLineData { DensityGCm3 = p.SharedDensityGCm3 };
        var headZone = p.NozzleZones.FirstOrDefault(z =>
            z.NozzleIndex > 0 && z.NozzleIndex < p.NozzleDefinitions.Count
            && p.NozzleDefinitions[z.NozzleIndex].Label == "Head"
            && p.NozzleDefinitions[z.NozzleIndex].DensityGCm3 > 0);
        if (headZone != null)
        {
            var noz = p.NozzleDefinitions[headZone.NozzleIndex];
            m.HeadDensityGCm3 = noz.DensityGCm3;
            m.RunningDensityGCm3 = p.SharedDensityGCm3;
            m.HeadEndCm = headZone.EndCm;
            m.DensityGCm3 = 0;
            p.NozzleZones.Remove(headZone);
            noz.DensityGCm3 = 0;
            noz.Label = string.Empty;
        }
        p.MeasuredLine = m.HasDensity ? m : null;
        return true;
    }

    /// <summary>True when the last <see cref="Load"/> converted line densities to compound.</summary>
    public static bool LastLoadConvertedDensities { get; private set; }

    public static FlyLineProject New(string name = "Untitled") =>
        new() { Name = name, CreatedAt = DateTime.UtcNow, ModifiedAt = DateTime.UtcNow, DensityIsCompound = true };
}
