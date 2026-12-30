using System.Globalization;
using System.Text;
using DiametroLineaDesktop.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DiametroLineaDesktop.Services;

/// <summary>
/// The prototype's bench sheet on paper (Stefano, 31/12/2026): A4, same content and wording as the CUT
/// LIST in the Prototype window (both read <see cref="PrototypeAssembler.CuttingPlan"/>), plus a drawing of
/// every physical piece with its cuts and one of the finished line. English, like the other sheets.
/// Lengths are to scale along the line; thickness is exaggerated.
/// </summary>
public static class CutListPdfExporter
{
    private const double W = 540;          // drawing width, points
    private const string Ink = "#222222", Muted = "#666666", Red = "#C02020";

    /// <param name="fileName">The .flproto's name: used as title when the prototype still has the default one.</param>
    public static void Export(string outputPath, PrototypeProject proto, AssemblyResult r, string? fileName = null)
    {
        bool unnamed = proto.Name.Trim() is "" or "Prototype";
        string title = unnamed && !string.IsNullOrWhiteSpace(fileName) ? fileName : proto.Name;
        QuestPDF.Settings.License = LicenseType.Community;
        double splice = proto.JointAllowanceCm;
        bool joined = r.Joints.Count > 0 && splice > 0;
        double maxD = Math.Max(0.1, r.Pieces.Max(p => p.Piece.Ds.Max()));

        Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginHorizontal(27); page.MarginVertical(20);
            page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(9.5f).FontColor(Ink));
            page.Footer().PaddingTop(8).Row(f =>
            {
                f.RelativeItem().Text($"{title} · cut list").FontSize(8).FontColor(Muted);
                f.RelativeItem().AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
                    t.Span("page "); t.CurrentPageNumber(); t.Span(" / "); t.TotalPages();
                });
            });
            page.Content().Column(col =>
            {
                col.Spacing(6);
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("PROTOTYPE — CUT LIST  ").FontSize(15).Bold();
                        t.Span(title).FontSize(15);
                    });
                    row.ConstantItem(130).AlignRight().Text(Inv($"RazorGauge · {DateTime.Now:dd/MM/yyyy HH:mm}")).FontSize(8).FontColor(Muted);
                });
                col.Item().LineHorizontal(0.7f).LineColor("#999999");

                if (r.Warnings.Count > 0)
                    col.Item().Border(1).BorderColor(Red).Background("#FDECEC").Padding(6).Column(c =>
                    {
                        c.Item().Text("CHECK BEFORE CUTTING").Bold().FontColor(Red);
                        foreach (var w in r.Warnings) c.Item().Text("• " + w).FontSize(8.5f);
                    });

                // ── 1. Cutting ──
                Heading(col, "1. CUTTING");
                col.Item().Text(t =>
                {
                    t.Span("Measure every piece from its ");
                    t.Span("MARKED end").Bold();
                    t.Span(" (the end that went into the scanner first).");
                    if (joined) t.Span(Inv($" Lengths include {splice:0.#} cm for the splice at every joined end."));
                    t.Span(" On every piece you cut, mark again the end nearest to the marked end: the assembly refers to it.");
                });
                foreach (var g in PrototypeAssembler.CuttingPlan(r))
                    col.Item().ShowEntire().PaddingTop(4).Column(c =>
                    {
                        c.Spacing(3);
                        c.Item().Text(t =>
                        {
                            t.Span(g.Piece.Name).Bold().FontSize(11);
                            t.Span(Inv($"   {g.LengthCm:0.#} cm")).FontColor(Muted);
                        });
                        c.Item().Svg(PieceDrawing(g, maxD)).FitWidth();
                        c.Item().Table(t =>
                        {
                            t.ColumnsDefinition(cd =>
                            {
                                cd.ConstantColumn(22); cd.ConstantColumn(62); cd.ConstantColumn(62); cd.ConstantColumn(74);
                                cd.ConstantColumn(16); cd.RelativeColumn();
                            });
                            Head(t.Cell(), ""); Head(t.Cell(), "from (cm)", right: true); Head(t.Cell(), "to (cm)", right: true);
                            Head(t.Cell(), "length (cm)", right: true); Head(t.Cell(), ""); Head(t.Cell(), "use");
                            foreach (var row in g.Rows)
                            {
                                bool keep = row.Piece != null;
                                string color = keep ? Ink : Muted;
                                if (keep) Tick(Cell(t.Cell())); else Cell(t.Cell());
                                Cell(t.Cell()).AlignRight().Text(Inv($"{row.From:0.#}")).FontColor(color);
                                Cell(t.Cell()).AlignRight().Text(Inv($"{row.To:0.#}")).FontColor(color);
                                var len = Cell(t.Cell()).AlignRight().Text(Inv($"{row.To - row.From:0.#}")).FontColor(color);
                                if (keep) len.Bold();
                                Cell(t.Cell());
                                Cell(t.Cell()).Column(u =>
                                {
                                    var x = u.Item().Text(row.Use).FontColor(color);
                                    if (keep) x.Bold();
                                    foreach (var p in row.Problems) u.Item().Text("! " + p).FontColor(Red).FontSize(8.5f);
                                });
                            }
                        });
                    });

                // ── 2. Assembly ──
                Heading(col, "2. ASSEMBLY   tip → back, splice in this order");
                col.Item().Text((joined ? Inv($"At every splice, strip {splice:0.#} cm of coating from both ends to expose the core, then join them with the needle. ") : "")
                                + "▼ in the drawing: the marked end of each piece.");
                col.Item().Svg(LineDrawing(r, maxD)).FitWidth();
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd =>
                    {
                        cd.ConstantColumn(22); cd.ConstantColumn(28); cd.RelativeColumn(); cd.ConstantColumn(74);
                        cd.ConstantColumn(94); cd.ConstantColumn(84);
                    });
                    t.Header(h =>
                    {
                        Head(h.Cell(), ""); Head(h.Cell(), "pos"); Head(h.Cell(), "piece"); Head(h.Cell(), "in line (cm)", right: true);
                        Head(h.Cell(), "Ø tip → back (mm)", right: true); Head(h.Cell(), "marked end", right: true);
                    });
                    for (int i = 0; i < r.Pieces.Count; i++)
                    {
                        var p = r.Pieces[i];
                        Cell(t.Cell());
                        Cell(t.Cell()).Text($"{p.Number}").Bold();
                        Cell(t.Cell()).Text(p.Name);
                        Cell(t.Cell()).AlignRight().Text(Inv($"{p.KeptCm:0.#}"));
                        Cell(t.Cell()).AlignRight().Text(Inv($"{p.DLeftMm:0.00} → {p.DRightMm:0.00}"));
                        Cell(t.Cell()).AlignRight().Text(p.Piece.Flipped ? "at back" : "at tip").Bold();
                        if (i >= r.Joints.Count) continue;
                        var j = r.Joints[i];
                        double step = Math.Abs(j.StepMm);
                        string flag = step > 0.08 ? "   ! big step" : step > 0.03 ? "   !" : "";
                        Tick(Cell(t.Cell().Background("#F3F3F3")));
                        Cell(t.Cell().ColumnSpan(5).Background("#F3F3F3"))
                            .Text(Inv($"splice {i + 1}   Ø {j.DLeftMm:0.00} | {j.DRightMm:0.00}   step {j.StepMm:+0.00;-0.00;0.00} mm{flag}"))
                            .FontColor(step > 0.08 ? Red : Ink);
                    }
                });

                // ── 3. Finished line ──
                col.Item().ShowEntire().Column(c =>
                {
                    c.Spacing(4);
                    Heading(c, "3. FINISHED LINE");
                    c.Item().Text(Inv($"{r.LengthCm / 100.0:0.00} m ({r.LengthCm:0.#} cm)   {r.Pieces.Count} piece{(r.Pieces.Count == 1 ? "" : "s")}, {r.Joints.Count} splice{(r.Joints.Count == 1 ? "" : "s")}")).Bold();
                    c.Item().Text(r.MassG.HasValue
                        ? Inv($"mass {r.MassG:0.00} g  ({r.MassGrains:0} gr)")
                        : "mass: not available (a piece has no density)");
                });
            });
        })).GeneratePdf(outputPath);
    }

    private static void Heading(ColumnDescriptor col, string text) =>
        col.Item().EnsureSpace(90).PaddingTop(6).Text(text).FontSize(12).Bold();

    private static void Head(IContainer c, string text, bool right = false)
    {
        c = c.BorderBottom(0.7f).BorderColor("#888888").PaddingVertical(2);
        (right ? c.AlignRight() : c).Text(text).FontSize(8).FontColor(Muted);
    }

    private static IContainer Cell(IContainer c) => c.BorderBottom(0.3f).BorderColor("#CCCCCC").PaddingVertical(4);

    /// <summary>Box to tick by hand once the cut or the splice is done.</summary>
    private static void Tick(IContainer c) => c.Width(10).Height(10).Border(0.8f).BorderColor(Ink);

    // ── Drawings ─────────────────────────────────────────────────────────────

    /// <summary>A physical piece from its marked end: kept stretches in the piece's colour with their
    /// position number, the rest grey, a red line with its distance at every cut.</summary>
    private static string PieceDrawing(PrototypeAssembler.CutGroup g, double maxD)
    {
        const double left = 8, right = 8, mid = 36, half = 13;
        double sx = (W - left - right) / g.LengthCm;
        double X(double cm) => left + cm * sx;
        var s = new StringBuilder();
        Text(s, left, 11, "MARKED END", 8, "start", Ink, bold: true);
        Mark(s, left, 14);

        foreach (var row in g.Rows.OrderBy(q => q.Piece != null))
            Body(s, row.From, row.To, g.Piece.DiameterAtSource, X, mid, half / maxD,
                 row.Piece is { } p ? "#" + p.ColorHex : "#E4E4E4", dashed: row.Piece == null);
        foreach (var row in g.Rows.Where(q => q.Piece != null))
            Number(s, X((row.From + row.To) / 2), mid, row.Piece!.Number);

        // Ends that are really cut: not the two ends of the piece itself.
        var cuts = g.Rows.SelectMany(q => new[] { q.From, q.To }).Where(c => c > 0.05 && c < g.LengthCm - 0.05)
                    .Select(c => Math.Round(c, 1)).Distinct().OrderBy(c => c).ToList();
        foreach (double c in cuts)
            s.Append(Inv($"<line x1='{X(c):0.##}' y1='{mid - half - 5:0.##}' x2='{X(c):0.##}' y2='{mid + half + 5:0.##}' stroke='{Red}' stroke-width='1.2'/>"));
        double bottom = Labels(s, cuts.Select(c => (X(c), Inv($"{c:0.#}"), Red))
            .Prepend((X(0), "0", Muted)).Append((X(g.LengthCm), Inv($"{g.LengthCm:0.#} cm"), Muted)), mid + half + 14);
        return Svg(s, bottom);
    }

    /// <summary>The finished line, tip on the left: pieces in order, splices with their distance from the tip.</summary>
    private static string LineDrawing(AssemblyResult r, double maxD)
    {
        const double left = 8, right = 8, mid = 37, half = 15;
        double sx = (W - left - right) / r.LengthCm;
        double X(double cm) => left + cm * sx;
        var s = new StringBuilder();
        Text(s, left, 11, "TIP", 8, "start", Ink, bold: true);
        Text(s, W - right, 11, "BACK", 8, "end", Ink, bold: true);
        foreach (var p in r.Pieces)
            Body(s, p.StartInLineCm, p.StartInLineCm + p.KeptCm,
                 x => p.Piece.DiameterAtSource(p.Piece.ToSourceX(p.Piece.VisibleStart + x - p.StartInLineCm)),
                 X, mid, half / maxD, "#" + p.ColorHex, dashed: false);
        foreach (var p in r.Pieces)   // just inside its end, so two meeting at a splice stay apart
        {
            double a = X(p.StartInLineCm), b = X(p.StartInLineCm + p.KeptCm), inset = Math.Min(6, (b - a) / 2);
            Mark(s, p.Piece.Flipped ? b - inset : a + inset, 13);
        }
        foreach (var p in r.Pieces) Number(s, X(p.StartInLineCm + p.KeptCm / 2), mid, p.Number);
        var joints = r.Pieces.Skip(1).Select(p => p.StartInLineCm).ToList();
        foreach (double c in joints)
            s.Append(Inv($"<line x1='{X(c):0.##}' y1='{mid - half - 5:0.##}' x2='{X(c):0.##}' y2='{mid + half + 5:0.##}' stroke='{Ink}' stroke-width='1.2'/>"));
        double bottom = Labels(s, joints.Select(c => (X(c), Inv($"{c:0.#}"), Ink))
            .Prepend((X(0), "0", Muted)).Append((X(r.LengthCm), Inv($"{r.LengthCm:0.#} cm"), Muted)), mid + half + 14);
        return Svg(s, bottom);
    }

    private static void Body(StringBuilder s, double from, double to, Func<double, double> diameter, Func<double, double> x,
                             double mid, double ptPerMm, string fill, bool dashed)
    {
        int n = Math.Clamp((int)((x(to) - x(from)) * 1.5), 2, 800);
        var top = new StringBuilder();
        var bottom = new List<string>();
        for (int i = 0; i <= n; i++)
        {
            double cm = from + (to - from) * i / n, h = diameter(cm) * ptPerMm;
            top.Append(i == 0 ? 'M' : 'L').Append(Inv($"{x(cm):0.##} {mid - h:0.##} "));
            bottom.Add(Inv($"L{x(cm):0.##} {mid + h:0.##} "));
        }
        bottom.Reverse();
        s.Append($"<path d='{top}{string.Concat(bottom)}Z' fill='{fill}' fill-opacity='{(dashed ? "1" : "0.55")}' stroke='{(dashed ? "#999999" : Ink)}' stroke-width='0.7'{(dashed ? " stroke-dasharray='3 2'" : "")}/>");
    }

    private static void Mark(StringBuilder s, double x, double y) =>
        s.Append(Inv($"<path d='M{x - 4:0.##} {y:0.##} L{x + 4:0.##} {y:0.##} L{x:0.##} {y + 6:0.##} Z' fill='{Ink}'/>"));

    private static void Number(StringBuilder s, double x, double y, int n)
    {
        s.Append(Inv($"<circle cx='{x:0.##}' cy='{y:0.##}' r='8' fill='#FFFFFF' stroke='{Ink}' stroke-width='1'/>"));
        Text(s, x, y + 3.4, n.ToString(CultureInfo.InvariantCulture), 10, "middle", Ink, bold: true);
    }

    /// <summary>Distances under the drawing; one that would touch its neighbour goes a row lower.</summary>
    private static double Labels(StringBuilder s, IEnumerable<(double X, string T, string Color)> labels, double y)
    {
        var rowEnd = new List<double>();
        foreach (var (x, t, color) in labels)
        {
            double w = t.Length * 5.2, a = Math.Clamp(x - w / 2, 0, W - w);
            int k = rowEnd.FindIndex(e => e + 4 <= a);
            if (k < 0) { k = rowEnd.Count; rowEnd.Add(0); }
            rowEnd[k] = a + w;
            Text(s, a + w / 2, y + k * 10, t, 9, "middle", color, bold: false);
        }
        return y + (rowEnd.Count - 1) * 10 + 4;
    }

    private static void Text(StringBuilder s, double x, double y, string t, double size, string anchor, string color, bool bold) =>
        s.Append(Inv($"<text x='{x:0.##}' y='{y:0.##}' font-family='Arial' font-size='{size}' text-anchor='{anchor}' fill='{color}'{(bold ? " font-weight='bold'" : "")}>{System.Security.SecurityElement.Escape(t)}</text>"));

    private static string Svg(StringBuilder body, double height) =>
        Inv($"<svg xmlns='http://www.w3.org/2000/svg' width='{W}' height='{height:0.##}' viewBox='0 0 {W} {height:0.##}'>{body}</svg>");

    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
}
