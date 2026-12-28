using DiametroLineaDesktop.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ScottPlot;
using ScottColor = ScottPlot.Color;

namespace DiametroLineaDesktop.Services;

/// <summary>
/// Analysis PDF of an EXISTING line (21/12/2026): the "photograph" of the scan view — measured
/// profile, densities and what was weighed, theoretical sink speed. Not the manufacturer's sheet
/// (FlyLinePdfExporter): no compound, no core, no nozzle. English only.
/// </summary>
public static class ExistingLinePdfExporter
{
    public static void Export(string outputPath, string projectName, MeasuredLineData line, MeasuredLineAnalysis.Result r)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        byte[] profilePng = ProfileChart(r, line);
        byte[] sinkPng = SinkChart(r);
        string ips(double v) => MeasuredLineAnalysis.SinkText(v);
        string water = $"{(r.IsSalt ? "Salt" : "Fresh")} water, {r.TempC:0.#} °C";

        Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(18);
            page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(8.5f).FontColor("#222222"));
            page.Content().Column(col =>
            {
                col.Spacing(6);
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("EXISTING LINE — MEASURED PROFILE  ").FontSize(14).Bold();
                        t.Span(string.IsNullOrWhiteSpace(projectName) ? "" : projectName).FontSize(14);
                    });
                    row.ConstantItem(220).AlignRight().Text($"RazorGauge · {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor("#777777");
                });
                col.Item().Text("Profile from the scan; density from the scale (whole line, core included — one homogeneous body per material); " +
                                "sink speeds are theoretical (model), not measured.").FontSize(8).Italic().FontColor("#555555");
                col.Item().LineHorizontal(0.5f).LineColor("#BBBBBB");

                // Highlight (Stefano 21/12/2026): density and theoretical sink speed first, large.
                col.Item().Row(hl =>
                {
                    hl.Spacing(10);
                    hl.RelativeItem().Background("#FFF2DC").Border(1).BorderColor("#E08A00").Padding(8).Column(c =>
                    {
                        c.Item().Text("DENSITY (whole line, core included)").FontSize(8).Bold().FontColor("#9A5A00");
                        c.Item().Text(MeasuredLineAnalysis.DensityText(line)).FontSize(15).Bold().FontColor("#7A4300");
                    });
                    hl.RelativeItem().Background("#E3F0FB").Border(1).BorderColor("#2D7DD2").Padding(8).Column(c =>
                    {
                        c.Item().Text($"THEORETICAL SINK SPEED — {water}").FontSize(8).Bold().FontColor("#1F5FA8");
                        c.Item().Text(MeasuredLineAnalysis.SinkSummaryText(r)).FontSize(15).Bold().FontColor("#143F70");
                    });
                });

                col.Item().Image(profilePng).FitWidth();

                col.Item().Row(row =>
                {
                    row.Spacing(12);
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(2);
                        c.Item().Text("DENSITY").Bold().FontSize(9.5f);
                        if (line.IsTwoMaterials)
                        {
                            c.Item().Text($"Head  {r.StartCm:0}–{line.HeadEndCm:0} cm:  ρ {line.HeadDensityGCm3:0.000} g/cm³");
                            c.Item().Text($"Running line  {line.HeadEndCm:0}–{r.EndCm:0} cm:  ρ {line.RunningDensityGCm3:0.000} g/cm³");
                        }
                        else
                            c.Item().Text($"Line  {r.StartCm:0}–{r.EndCm:0} cm:  ρ {line.DensityGCm3:0.000} g/cm³");
                        if (line.Weighings.Count > 0)
                        {
                            c.Item().PaddingTop(4).Table(t =>
                            {
                                t.ColumnsDefinition(cd =>
                                {
                                    cd.RelativeColumn(2.2f); cd.RelativeColumn(2); cd.RelativeColumn(1.4f);
                                    cd.RelativeColumn(1.6f); cd.RelativeColumn(1.4f); cd.RelativeColumn(1.6f);
                                });
                                foreach (var h in new[] { "Weighed", "Stretch (cm)", "Weight (g)", "V scan (cm³)", "ρ (g/cm³)", "Nodes vs scan" })
                                    t.Cell().BorderBottom(0.5f).BorderColor("#999999").Text(h).Bold().FontSize(7.5f);
                                foreach (var w in line.Weighings)
                                {
                                    t.Cell().Text(w.Piece);
                                    t.Cell().Text($"{w.FromCm:0}–{w.ToCm:0}");
                                    t.Cell().Text($"{w.WeightG:0.00}");
                                    t.Cell().Text($"{w.VolumeCm3:0.000}");
                                    t.Cell().Text(w.VolumeCm3 > 0 ? $"{w.WeightG / w.VolumeCm3:0.000}" : "—");
                                    t.Cell().Text(w.NodesVsScanPct is double p ? $"{p:+0.00;-0.00;0.00} %" : "—");
                                }
                            });
                        }
                        c.Item().PaddingTop(6).Text("LINE").Bold().FontSize(9.5f);
                        c.Item().Text($"Length {r.LengthCm / 100.0:0.00} m · Ø {r.DiamsMm.Min():0.00}–{r.DiamsMm.Max():0.00} mm · V {r.VolumeCm3:0.000} cm³");
                        if (r.IsPartOfScan)
                            c.Item().Text($"Analysed stretch {r.StartCm:0.#}–{r.EndCm:0.#} cm of the scan ({r.ScanStartCm:0.#}–{r.ScanEndCm:0.#} cm); the rest is left out");
                        c.Item().Text($"Mass {r.MassG:0.00} g ({r.MassG * LineWeightFamilyCalc.GramsToGrains:0} gr)" +
                                      (r.HeadEndCm is not null ? $" · head {r.HeadMassG:0.00} g · running line {r.RunningMassG:0.00} g" : ""));
                        c.Item().Text($"First 30 ft: {r.Grains30Ft:0.0} gr → AFTMA #{r.AfftaLw}" +
                                      (r.Covers30Ft ? "" : " (scan shorter than 30 ft)"));
                        c.Item().Text($"Centre of mass {r.ComCm:0} cm from the tip ({100.0 * (r.ComCm - r.StartCm) / r.LengthCm:0.0} %)");
                        if (line.MeasuredAt is DateTime t0) c.Item().Text($"Measured {t0.ToLocalTime():dd/MM/yyyy HH:mm}").FontColor("#777777");
                    });
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(2);
                        c.Item().Text($"SINK SPEED (theoretical — {water})").Bold().FontSize(9.5f);
                        c.Item().Text($"Whole line (rigid body): {ips(r.WholeSinkIns)}");
                        if (r.HeadEndCm is not null)
                        {
                            c.Item().Text($"Head (rigid body): {ips(r.HeadSinkIns)}");
                            c.Item().Text($"Running line (rigid body): {ips(r.RunningSinkIns)}");
                        }
                        c.Item().Text($"Local, each point as an isolated cylinder: {MeasuredLineAnalysis.LocalRangeText(r)}");
                        c.Item().Text("Rigid body = the stretch as one body at one equilibrium speed. Local = where the line would sink " +
                                      "faster or slower, not how it moves. Floating = lighter than the water: it does not sink.").FontSize(7.5f).Italic().FontColor("#555555");
                        c.Item().PaddingTop(4).Image(sinkPng).FitWidth();
                    });
                });
            });
        })).GeneratePdf(outputPath);
    }

    private static byte[] ProfileChart(MeasuredLineAnalysis.Result r, MeasuredLineData line)
    {
        // The measured profile as a solid body: the sink speed is only in the chart below (Stefano 28/12/2026).
        var plt = new Plot();
        DrawSolidProfile(plt, r);
        if (line.HeadEndCm is double he)
        {
            var v = plt.Add.VerticalLine(he);
            v.Color = new ScottColor(0xE0, 0x8A, 0x00); v.LinePattern = LinePattern.Dashed; v.LineWidth = 1.5f;
            v.Text = line.IsTwoMaterials ? $"head ρ {line.HeadDensityGCm3:0.000} | running ρ {line.RunningDensityGCm3:0.000}" : "head end";
            v.LabelFontSize = 18; v.LabelBackgroundColor = new ScottColor(0xE0, 0x8A, 0x00);
        }
        plt.Title("Measured profile (scan), radius ± D/2", size: 24);
        plt.XLabel("Position from the tip (cm)", size: 20);
        plt.YLabel("mm", size: 20);
        plt.Axes.Bottom.TickLabelStyle.FontSize = 16;
        plt.Axes.Left.TickLabelStyle.FontSize = 16;
        double maxD = r.DiamsMm.Max(), pad = (r.Xs[^1] - r.Xs[0]) * 0.02;
        plt.Axes.SetLimits(r.Xs[0] - pad, r.Xs[^1] + pad, -maxD * 0.65, maxD * 0.65);
        return plt.GetImage(3200, 640).GetImageBytes(ScottPlot.ImageFormat.Png);
    }

    /// <summary>
    /// The profile filled as a solid: cylinder shading (dark edges, light axis) from nested bodies, the
    /// diagonal hatch of a cut section over it, and the outline. No colour here carries a value.
    /// </summary>
    private static void DrawSolidProfile(Plot plt, MeasuredLineAnalysis.Result r)
    {
        ScottPlot.Plottables.Polygon Body(double k)
        {
            var pts = new List<Coordinates>(r.Xs.Length * 2);
            for (int i = 0; i < r.Xs.Length; i++) pts.Add(new(r.Xs[i], k * r.DiamsMm[i] / 2.0));
            for (int i = r.Xs.Length - 1; i >= 0; i--) pts.Add(new(r.Xs[i], -k * r.DiamsMm[i] / 2.0));
            var p = plt.Add.Polygon(pts.ToArray());
            p.LineWidth = 0;
            return p;
        }
        const int steps = 24;
        for (int s = 0; s < steps; s++)
        {
            double k = 1.0 - (double)s / steps;
            double light = Math.Sqrt(1.0 - k * k);   // Lambert: 0 at the edge, 1 on the axis
            byte Mix(int dark, int bright) => (byte)(dark + (bright - dark) * light);
            Body(k).FillColor = new ScottColor(Mix(0x8A, 0xE6), Mix(0x93, 0xEA), Mix(0xA0, 0xEF));
        }

        // 45° hatch on the printed sheet, clipped to the profile (ScottPlot's own hatch cannot be
        // laid over the shading: it covers it). Scale: see ProfileChart's limits and image size.
        double maxD = r.DiamsMm.Max(), x0 = r.Xs[0], x1 = r.Xs[^1];
        double cmPerPx = (x1 - x0) * 1.04 / 2960.0, mmPerPx = maxD * 1.3 / 490.0;
        double half = maxD / 2.0, run = maxD / mmPerPx * cmPerPx;   // cm covered by one diagonal
        double Radius(double x)
        {
            int k = Array.BinarySearch(r.Xs, x);
            if (k >= 0) return r.DiamsMm[k] / 2.0;
            k = ~k;
            if (k == 0 || k >= r.Xs.Length) return 0;
            double t = (x - r.Xs[k - 1]) / (r.Xs[k] - r.Xs[k - 1]);
            return (r.DiamsMm[k - 1] + t * (r.DiamsMm[k] - r.DiamsMm[k - 1])) / 2.0;
        }
        var ink = new ScottColor(0x3C, 0x46, 0x55).WithAlpha(0.45);
        const int samples = 200;
        for (double start = x0 - run; start < x1; start += 20 * cmPerPx)
        {
            Coordinates? from = null, to = null;
            for (int s = 0; s <= samples + 1; s++)
            {
                double x = start + run * s / samples, y = -half + maxD * s / samples;
                if (s <= samples && Math.Abs(y) <= Radius(x)) { from ??= new(x, y); to = new(x, y); continue; }
                if (from is { } f && to is { } e)
                {
                    var l = plt.Add.Line(f, e);
                    l.Color = ink; l.LineWidth = 2f;
                }
                from = to = null;
            }
        }

        var outline = Body(1.0);
        outline.FillColor = ScottPlot.Colors.Transparent;
        outline.LineColor = new ScottColor(0x28, 0x2E, 0x38);
        outline.LineWidth = 2f;
    }

    private static byte[] SinkChart(MeasuredLineAnalysis.Result r)
    {
        var plt = new Plot();
        DrawSinkChart(plt, r, 2f);
        plt.Title("Theoretical sink speed (in/s)", size: 22);
        plt.XLabel("Position from the tip (cm)", size: 18);
        plt.YLabel("in/s", size: 18);
        plt.Axes.Bottom.TickLabelStyle.FontSize = 15;
        plt.Axes.Left.TickLabelStyle.FontSize = 15;
        plt.Legend.FontSize = 16;
        return plt.GetImage(1600, 700).GetImageBytes(ScottPlot.ImageFormat.Png);
    }

    /// <summary>
    /// The theoretical sink speed chart, shared by the scan-view panel and the PDF. A negative speed
    /// is never drawn as such (Stefano 21/12/2026: always "floating"): the floating stretches of the
    /// local curve lie on 0 in a separate colour labelled "floating", and a floating rigid-body
    /// stretch is drawn on 0 with "floating" in its label.
    /// </summary>
    public static void DrawSinkChart(Plot plt, MeasuredLineAnalysis.Result r, float scale)
    {
        var blue = new ScottColor(0x2D, 0x7D, 0xD2);
        var floatCol = new ScottColor(0x00, 0xA8, 0xA8);
        // Local curve in contiguous runs: sinking runs at their speed, floating runs on 0.
        bool legendSink = false, legendFloat = false;
        int i = 0;
        while (i < r.Xs.Length)
        {
            if (double.IsNaN(r.LocalSinkIns[i])) { i++; continue; }
            bool floating = r.LocalSinkIns[i] < 0;
            var xs = new List<double>(); var ys = new List<double>();
            while (i < r.Xs.Length && !double.IsNaN(r.LocalSinkIns[i]) && (r.LocalSinkIns[i] < 0) == floating)
            {
                xs.Add(r.Xs[i]); ys.Add(floating ? 0 : r.LocalSinkIns[i]); i++;
            }
            var sc = plt.Add.Scatter(xs.ToArray(), ys.ToArray());
            sc.MarkerSize = 0;
            sc.Color = floating ? floatCol : blue;
            sc.LineWidth = (floating ? 3f : 1.2f) * scale / 1.6f;
            if (floating && !legendFloat) { sc.LegendText = "local: floating"; legendFloat = true; }
            if (!floating && !legendSink) { sc.LegendText = "local (isolated cylinder)"; legendSink = true; }
        }
        void Flat(double a, double b, double v, ScottColor c, string name)
        {
            if (double.IsNaN(v)) return;
            var l = plt.Add.Line(a, Math.Max(v, 0), b, Math.Max(v, 0));
            l.Color = c; l.LineWidth = 2.5f * scale / 1.6f;
            if (v < 0) l.LinePattern = LinePattern.Dashed;
            l.LegendText = $"{name} {MeasuredLineAnalysis.SinkText(v)}";
        }
        if (r.HeadEndCm is double he)
        {
            Flat(r.StartCm, he, r.HeadSinkIns, new ScottColor(0xC8, 0x20, 0x20), "head");
            Flat(he, r.EndCm, r.RunningSinkIns, new ScottColor(0x20, 0x90, 0x40), "running line");
            var v = plt.Add.VerticalLine(he);
            v.Color = new ScottColor(0xE0, 0x8A, 0x00); v.LinePattern = LinePattern.Dashed; v.LineWidth = 1.2f;
        }
        Flat(r.StartCm, r.EndCm, r.WholeSinkIns, new ScottColor(0x40, 0x40, 0x40), "whole line");
        plt.Add.HorizontalLine(0).Color = ScottPlot.Colors.Gray.WithAlpha(0.5f);
        plt.ShowLegend(Alignment.UpperRight);
        plt.Axes.AutoScale();
        var lim = plt.Axes.GetLimits();
        double top = Math.Max(lim.Top, 0.5);
        plt.Axes.SetLimitsY(-0.08 * top, top * 1.35);   // room for the legend; nothing below 0 to show
    }
}
