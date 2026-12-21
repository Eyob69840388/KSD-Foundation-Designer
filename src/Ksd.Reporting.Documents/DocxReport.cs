using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace Ksd.Reporting.Documents
{
    /// <summary>A4 Word document via the Open XML SDK: styles, KINSTRUCT header with VML watermark, footer with PAGE/NUMPAGES fields,
    /// repeated table header rows, PNG figures rasterized from the same scenes as the PDF.</summary>
    public static class DocxReport
    {
        private const int TextWidthTw = 9864;       // 210 mm − 2 × 18 mm, twips
        private const long EmuPerMm = 36000;

        public static void Write(ReportDocument report, string path)
        {
            using (var w = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document))
            {
                w.PackageProperties.Title = report.Title;
                w.PackageProperties.Subject = $"{report.ProjectName} {report.ProjectNumber} — {report.Subject} — revision {report.ReportRevision}";
                w.PackageProperties.Creator = "KINSTRUCT — KSD Foundation Designer";
                w.PackageProperties.Keywords = (report.Watermark ?? "") + " content-sha256 " + report.ContentHash();
                var main = w.AddMainDocumentPart();
                main.Document = new Document(new Body());
                Styles(main);
                var body = main.Document.Body!;
                var ctx = new Ctx(main, body);

                Para(body, report.Title, "Title");
                KeyValues(ctx, report.Identification, 2400);
                foreach (var b in report.Banners) Banner(ctx, b.Text, b.Tone);
                foreach (var s in report.Sections)
                {
                    var h = Para(body, $"{s.Number}. {s.Title}", "Heading1");
                    if (s.PageBreakBefore) h.ParagraphProperties!.Append(new PageBreakBefore());
                    foreach (var block in s.Blocks) Render(ctx, block);
                }

                var header = main.AddNewPart<HeaderPart>();
                var hid = main.GetIdOfPart(header);
                WriteXml(header, HeaderXml(report));
                var footer = main.AddNewPart<FooterPart>();
                var fid = main.GetIdOfPart(footer);
                WriteXml(footer, FooterXml(report));
                body.Append(new SectionProperties(
                    new HeaderReference { Type = HeaderFooterValues.Default, Id = hid },
                    new FooterReference { Type = HeaderFooterValues.Default, Id = fid },
                    new PageSize { Width = 11906U, Height = 16838U },
                    new PageMargin { Top = 1361, Bottom = 1134, Left = 1021U, Right = 1021U, Header = 510U, Footer = 510U, Gutter = 0U }));
                main.Document.Save();
            }
        }

        private sealed class Ctx
        {
            public Ctx(MainDocumentPart main, Body body) { Main = main; Body = body; }
            public MainDocumentPart Main { get; }
            public Body Body { get; }
            public uint Figures;
        }

        private static string Hex(string h) => h.TrimStart('#').ToUpperInvariant();

        private static void WriteXml(OpenXmlPart part, string xml)
        {
            using (var s = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xml))) part.FeedData(s);
        }

        private const string Ns = "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" xmlns:v=\"urn:schemas-microsoft-com:vml\" xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"";

        private static string X(string s) => SecurityElement.Escape(s) ?? "";

        private static string HeaderXml(ReportDocument r)
        {
            var wm = r.Watermark == null ? "" :
                "<w:p><w:pPr><w:pStyle w:val=\"Header\"/></w:pPr><w:r><w:pict>" +
                "<v:shapetype id=\"_x0000_t136\" coordsize=\"21600,21600\" o:spt=\"136\" adj=\"10800\" path=\"m@7,l@8,m@5,21600l@6,21600e\">" +
                "<v:formulas><v:f eqn=\"sum #0 0 10800\"/><v:f eqn=\"prod #0 2 1\"/><v:f eqn=\"sum 21600 0 @1\"/><v:f eqn=\"sum 0 0 @2\"/><v:f eqn=\"sum 21600 0 @3\"/><v:f eqn=\"if @0 @3 0\"/><v:f eqn=\"if @0 21600 @1\"/><v:f eqn=\"if @0 0 @2\"/><v:f eqn=\"if @0 @4 21600\"/><v:f eqn=\"mid @5 @6\"/><v:f eqn=\"mid @8 @5\"/><v:f eqn=\"mid @7 @8\"/><v:f eqn=\"mid @6 @7\"/><v:f eqn=\"sum @6 0 @5\"/></v:formulas>" +
                "<v:path textpathok=\"t\" o:connecttype=\"custom\" o:connectlocs=\"@9,0;@10,10800;@11,21600;@12,10800\" o:connectangles=\"270,180,90,0\"/><v:textpath on=\"t\" fitshape=\"t\"/><o:lock v:ext=\"edit\" text=\"t\" shapetype=\"t\"/></v:shapetype>" +
                "<v:shape id=\"PowerPlusWaterMarkObject1\" o:spid=\"_x0000_s2049\" type=\"#_x0000_t136\" style=\"position:absolute;margin-left:0;margin-top:0;width:480pt;height:56pt;rotation:315;z-index:-251657216;mso-position-horizontal:center;mso-position-horizontal-relative:margin;mso-position-vertical:center;mso-position-vertical-relative:margin\" o:allowincell=\"f\" fillcolor=\"#DC2626\" stroked=\"f\">" +
                "<v:fill opacity=\"18%\"/><v:textpath style=\"font-family:&quot;Arial&quot;;font-size:1pt;font-weight:bold\" string=\"" + X(r.Watermark) + "\"/></v:shape></w:pict></w:r></w:p>";
            var banner = r.Watermark == null ? "" :
                $"<w:p><w:pPr><w:pStyle w:val=\"Header\"/><w:jc w:val=\"right\"/></w:pPr><w:r><w:rPr><w:b/><w:color w:val=\"B91C1C\"/><w:sz w:val=\"15\"/></w:rPr><w:t>{X(r.Watermark)}</w:t></w:r></w:p>";
            return $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:hdr {Ns}>{wm}" +
                   $"<w:p><w:pPr><w:pStyle w:val=\"Header\"/><w:pBdr><w:bottom w:val=\"single\" w:sz=\"4\" w:space=\"1\" w:color=\"{Hex(Colour.Brand)}\"/></w:pBdr><w:tabs><w:tab w:val=\"right\" w:pos=\"{TextWidthTw}\"/></w:tabs></w:pPr>" +
                   $"<w:r><w:rPr><w:b/><w:color w:val=\"{Hex(Colour.Brand)}\"/></w:rPr><w:t>KINSTRUCT</w:t></w:r><w:r><w:t xml:space=\"preserve\">  |  KSD Foundation Designer</w:t></w:r><w:r><w:tab/><w:t>{X(r.Title)}</w:t></w:r></w:p>{banner}</w:hdr>";
        }

        private static string FooterXml(ReportDocument r)
        {
            var rev = r.ReportRevision.Length > 60 ? r.ReportRevision.Substring(0, 59) + "…" : r.ReportRevision;
            return $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:ftr {Ns}><w:p><w:pPr><w:pStyle w:val=\"Footer\"/><w:pBdr><w:top w:val=\"single\" w:sz=\"4\" w:space=\"1\" w:color=\"9CA3AF\"/></w:pBdr><w:tabs><w:tab w:val=\"right\" w:pos=\"{TextWidthTw}\"/></w:tabs></w:pPr>" +
                   $"<w:r><w:t xml:space=\"preserve\">{X($"{r.ProjectName} {r.ProjectNumber}  |  {r.Subject}  |  Report revision {rev}")}</w:t></w:r><w:r><w:tab/><w:t xml:space=\"preserve\">Page </w:t></w:r>" +
                   "<w:fldSimple w:instr=\" PAGE \"><w:r><w:t>1</w:t></w:r></w:fldSimple><w:r><w:t xml:space=\"preserve\"> of </w:t></w:r><w:fldSimple w:instr=\" NUMPAGES \"><w:r><w:t>1</w:t></w:r></w:fldSimple></w:p></w:ftr>";
        }

        private static void Styles(MainDocumentPart main)
        {
            var part = main.AddNewPart<StyleDefinitionsPart>();
            string Style(string id, string name, string? basedOn, string ppr, string rpr, bool para = true) =>
                $"<w:style w:type=\"{(para ? "paragraph" : "character")}\" w:styleId=\"{id}\"><w:name w:val=\"{name}\"/>{(basedOn != null ? $"<w:basedOn w:val=\"{basedOn}\"/>" : "")}<w:qFormat/><w:pPr>{ppr}</w:pPr><w:rPr>{rpr}</w:rPr></w:style>";
            var brand = Hex(Colour.Brand);
            var xml = $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:styles {Ns}>" +
                $"<w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"{FontLocator.DocxFamily}\" w:hAnsi=\"{FontLocator.DocxFamily}\" w:cs=\"{FontLocator.DocxFamily}\" w:eastAsia=\"{FontLocator.DocxFamily}\"/><w:sz w:val=\"17\"/><w:szCs w:val=\"17\"/><w:lang w:val=\"en-GB\"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after=\"60\" w:line=\"240\" w:lineRule=\"auto\"/></w:pPr></w:pPrDefault></w:docDefaults>" +
                Style("Normal", "Normal", null, "", "") +
                Style("Title", "Title", "Normal", "<w:spacing w:after=\"120\"/>", $"<w:b/><w:color w:val=\"{brand}\"/><w:sz w:val=\"32\"/>") +
                Style("Heading1", "heading 1", "Normal", $"<w:keepNext/><w:pBdr><w:bottom w:val=\"single\" w:sz=\"6\" w:space=\"1\" w:color=\"{brand}\"/></w:pBdr><w:spacing w:before=\"200\" w:after=\"100\"/><w:outlineLvl w:val=\"0\"/>", $"<w:b/><w:color w:val=\"{brand}\"/><w:sz w:val=\"26\"/>") +
                Style("Heading2", "heading 2", "Normal", "<w:keepNext/><w:spacing w:before=\"160\" w:after=\"60\"/><w:outlineLvl w:val=\"1\"/>", $"<w:b/><w:color w:val=\"{brand}\"/><w:sz w:val=\"20\"/>") +
                Style("Heading3", "heading 3", "Normal", "<w:keepNext/><w:spacing w:before=\"100\" w:after=\"40\"/><w:outlineLvl w:val=\"2\"/>", "<w:b/><w:sz w:val=\"18\"/>") +
                Style("Cell", "Table cell", "Normal", "<w:spacing w:after=\"0\"/>", "<w:sz w:val=\"14\"/><w:szCs w:val=\"14\"/>") +
                Style("Caption", "caption", "Normal", "<w:jc w:val=\"center\"/><w:spacing w:after=\"120\"/>", "<w:i/><w:sz w:val=\"15\"/>") +
                Style("Header", "header", "Normal", "<w:spacing w:after=\"0\"/>", "<w:sz w:val=\"15\"/>") +
                Style("Footer", "footer", "Normal", "<w:spacing w:after=\"0\"/>", "<w:sz w:val=\"14\"/>") +
                "</w:styles>";
            WriteXml(part, xml);
        }

        private static DocumentFormat.OpenXml.Wordprocessing.Paragraph Para(OpenXmlElement parent, string text, string style, string? color = null, bool bold = false, bool italic = false, string? shade = null)
        {
            var ppr = new ParagraphProperties(new ParagraphStyleId { Val = style });
            if (shade != null) ppr.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = Hex(shade), Color = "auto" });
            var p = new DocumentFormat.OpenXml.Wordprocessing.Paragraph(ppr);
            var rpr = new RunProperties();
            if (bold) rpr.Append(new Bold());
            if (italic) rpr.Append(new Italic());
            if (color != null) rpr.Append(new Color { Val = Hex(color) });
            p.Append(new Run(rpr, new Text(text ?? "") { Space = SpaceProcessingModeValues.Preserve }));
            parent.Append(p);
            return p;
        }

        private static Table NewTable(Body body, IList<int> widths, string border)
        {
            var t = new Table(new TableProperties(
                new TableWidth { Width = widths.Sum().ToString(), Type = TableWidthUnitValues.Dxa },
                new TableLayout { Type = TableLayoutValues.Fixed },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4, Color = border }, new BottomBorder { Val = BorderValues.Single, Size = 4, Color = border },
                    new LeftBorder { Val = BorderValues.Single, Size = 4, Color = border }, new RightBorder { Val = BorderValues.Single, Size = 4, Color = border },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = border }, new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = border }),
                new TableCellMarginDefault(new TopMargin { Width = "20", Type = TableWidthUnitValues.Dxa }, new TableCellLeftMargin { Width = 50, Type = TableWidthValues.Dxa },
                    new BottomMargin { Width = "20", Type = TableWidthUnitValues.Dxa }, new TableCellRightMargin { Width = 50, Type = TableWidthValues.Dxa })));
            t.Append(new TableGrid(widths.Select(w => new GridColumn { Width = w.ToString() })));
            body.Append(t);
            return t;
        }

        private static TableCell Cell(int width, string text, string? fill = null, string? color = null, bool bold = false, bool header = false)
        {
            var tcpr = new TableCellProperties(new TableCellWidth { Width = width.ToString(), Type = TableWidthUnitValues.Dxa });
            if (fill != null) tcpr.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = Hex(fill), Color = "auto" });
            var c = new TableCell(tcpr);
            Para(c, text, "Cell", header ? "#FFFFFF" : color, bold || header);
            return c;
        }

        private static void Spacer(Body body) => body.Append(new DocumentFormat.OpenXml.Wordprocessing.Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "40" }, new FontSize { Val = "8" })));

        private static void Banner(Ctx ctx, string text, Tone tone)
        {
            var (fg, bg) = Colour.Of(tone);
            var t = NewTable(ctx.Body, new[] { TextWidthTw }, Hex(fg));
            var c = Cell(TextWidthTw, text, bg, fg, true);
            c.Descendants<RunProperties>().First().Append(new FontSize { Val = "17" });
            t.Append(new TableRow(c));
            Spacer(ctx.Body);
        }

        private static void KeyValues(Ctx ctx, IList<KeyValue> rows, int keyTw)
        {
            if (rows.Count == 0) return;
            var t = NewTable(ctx.Body, new[] { keyTw, TextWidthTw - keyTw }, "D1D5DB");
            foreach (var kv in rows) t.Append(new TableRow(Cell(keyTw, kv.Key, "#F3F4F6", null, true), Cell(TextWidthTw - keyTw, kv.Value)));
            Spacer(ctx.Body);
        }

        private static void Table(Ctx ctx, TableBlock tb)
        {
            if (tb.Title.Length > 0) Para(ctx.Body, tb.Title, "Heading3");
            if (tb.Headers.Count == 0) return;
            var total = tb.Widths.Sum();
            var widths = tb.Widths.Select(w => (int)Math.Floor(TextWidthTw * w / total)).ToList();
            var t = NewTable(ctx.Body, widths, "9CA3AF");
            var head = new TableRow(new TableRowProperties(new TableHeader(), new CantSplit()));
            for (int i = 0; i < tb.Headers.Count; i++) head.Append(Cell(widths[i], tb.Headers[i], Colour.Brand, null, true, true));
            t.Append(head);
            for (int r = 0; r < tb.Rows.Count; r++)
            {
                var tone = r < tb.RowTones.Count ? tb.RowTones[r] : Tone.Normal;
                var (fg, bg) = Colour.Of(tone);
                bool totals = tb.TotalsRow && r == tb.Rows.Count - 1;
                var row = new TableRow(new TableRowProperties(new CantSplit()));
                for (int i = 0; i < tb.Headers.Count; i++)
                    row.Append(Cell(widths[i], i < tb.Rows[r].Count ? tb.Rows[r][i] : "", tone == Tone.Normal ? null : bg, tone == Tone.Failure || tone == Tone.Warning ? fg : null, totals));
                t.Append(row);
            }
            if (tb.Note.Length > 0) Para(ctx.Body, tb.Note, "Cell", "#4B5563", italic: true);
            Spacer(ctx.Body);
        }

        private static void Render(Ctx ctx, Block block)
        {
            switch (block)
            {
                case Heading h: Para(ctx.Body, h.Text, "Heading2"); break;
                case Paragraph p:
                    if (p.Tone == Tone.Normal) Para(ctx.Body, p.Text, "Normal");
                    else { var (fg, bg) = Colour.Of(p.Tone); Para(ctx.Body, p.Text, "Normal", fg, italic: p.Tone == Tone.Note, shade: p.Tone == Tone.Note ? null : bg); }
                    break;
                case BannerBlock b: Banner(ctx, b.Text, b.Tone); break;
                case KeyValueBlock kv: KeyValues(ctx, kv.Rows, 2950); break;
                case TableBlock tb: Table(ctx, tb); break;
                case CalcBlock c: Calc(ctx, c); break;
                case FigureBlock f: Figure(ctx, f); break;
            }
        }

        private static void Calc(Ctx ctx, CalcBlock c)
        {
            var (fg, _) = Colour.Of(c.Tone);
            var h = Para(ctx.Body, $"{c.CheckId} — {c.Title}  ", "Heading2");
            h.Append(new Run(new RunProperties(new Color { Val = Hex(fg) }), new Text($"[{c.StatusLabel}]")));
            var kv = new List<KeyValue>
            {
                new KeyValue("Clause", c.Clause), new KeyValue("Method", c.Method), new KeyValue("Acceptance", c.Acceptance), new KeyValue("Applicability", c.Applicability),
                new KeyValue("Formal / computed status", $"{c.Formal} / {c.Computed}{(c.UnderlyingFailure ? " — UNDERLYING CALCULATED FAILURE" : "")}"),
                new KeyValue("Utilization", c.Utilization.Length == 0 ? "not computed" : $"U = {c.Utilization} (stored, unrounded; ≈ {c.UtilizationRounded})"),
                new KeyValue("Demand / resistance", c.Demand.Length + c.Resistance.Length == 0 ? "see trace" : $"{c.Demand}  vs  {c.Resistance}"),
                new KeyValue("Governing combination / location", $"{c.GoverningCase} / {c.Location}"),
                new KeyValue("Reason", c.Reason), new KeyValue("Action required", c.Action),
            };
            if (c.UnresolvedParameters.Count > 0) kv.Add(new KeyValue("Unresolved parameters", string.Join("; ", c.UnresolvedParameters)));
            if (c.ProvisionalParameters.Count > 0) kv.Add(new KeyValue("Provisional parameters", string.Join("; ", c.ProvisionalParameters)));
            KeyValues(ctx, kv.Where(k => k.Value.Length > 0).ToList(), 2400);
            if (c.UnderlyingFailure) Banner(ctx, $"{c.CheckId}: the calculation FAILS (U = {c.Utilization}) although the formal status is {c.Formal}.", Tone.Failure);
            if (c.Steps.Count > 0)
            {
                var t = new TableBlock { Title = "Calculation (stored engine trace; governing combination and location)" }
                    .Columns(("Symbol", 1.1), ("Equation / definition", 3.2), ("Substitution (stored values)", 3.0), ("Value", 1.0), ("Unit", 0.7), ("Source", 1.6));
                foreach (var s in c.Steps) t.Row(s.Symbol, s.Equation, s.Substitution, s.Display, s.Unit, s.Source);
                t.Note = "Values shown to 4 significant figures; every decision uses the stored unrounded values (JSON export carries them in full).";
                Table(ctx, t);
            }
            if (c.Locations != null) Table(ctx, c.Locations);
        }

        private static void Figure(Ctx ctx, FigureBlock f)
        {
            var png = SceneRenderer.ToPng(f.Scene);
            var part = ctx.Main.AddImagePart(ImagePartType.Png);
            using (var s = new MemoryStream(png)) part.FeedData(s);
            var rid = ctx.Main.GetIdOfPart(part);
            var id = ++ctx.Figures;
            long cx = (long)(Math.Min(174, f.Scene.Width) * EmuPerMm), cy = (long)(cx * f.Scene.Height / f.Scene.Width);
            var drawing = new Drawing(new DW.Inline(
                new DW.Extent { Cx = cx, Cy = cy }, new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                new DW.DocProperties { Id = id, Name = "Figure " + id, Description = f.Caption },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(new A.GraphicData(new PIC.Picture(
                    new PIC.NonVisualPictureProperties(new PIC.NonVisualDrawingProperties { Id = id, Name = $"figure-{f.Id}.png" }, new PIC.NonVisualPictureDrawingProperties()),
                    new PIC.BlipFill(new A.Blip { Embed = rid }, new A.Stretch(new A.FillRectangle())),
                    new PIC.ShapeProperties(new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = cx, Cy = cy }), new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
                { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
            { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });
            ctx.Body.Append(new DocumentFormat.OpenXml.Wordprocessing.Paragraph(new ParagraphProperties(new KeepNext(), new Justification { Val = JustificationValues.Center }, new SpacingBetweenLines { Before = "80" }), new Run(drawing)));
            Para(ctx.Body, $"Figure {id}. {f.Caption}", "Caption");
        }
    }

    /// <summary>Writes a report in every supported format: DOCX, PDF, structured JSON and one SVG per figure.</summary>
    public static class ReportExporter
    {
        public static IReadOnlyList<string> Export(ReportDocument report, string directory, string baseName)
        {
            Directory.CreateDirectory(directory);
            var files = new List<string>();
            string P(string ext) => Path.Combine(directory, baseName + ext);
            PdfReport.Write(report, P(".pdf")); files.Add(P(".pdf"));
            DocxReport.Write(report, P(".docx")); files.Add(P(".docx"));
            File.WriteAllText(P(".json"), report.ToJson()); files.Add(P(".json"));
            var figs = report.AllBlocks().OfType<FigureBlock>().ToList();
            if (figs.Count > 0)
            {
                var fd = Path.Combine(directory, "figures");
                Directory.CreateDirectory(fd);
                var seen = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var f in figs)
                {
                    seen[f.Id] = seen.TryGetValue(f.Id, out var n) ? n + 1 : 1;
                    var fp = Path.Combine(fd, $"{baseName}-{f.Id}{(seen[f.Id] > 1 ? "-" + seen[f.Id] : "")}.svg");
                    File.WriteAllText(fp, SceneRenderer.ToSvg(f.Scene));
                    files.Add(fp);
                }
            }
            return files;
        }
    }
}

namespace Ksd.Reporting.Documents
{
    /// <summary>Exports the complete report set of a saved project: every foundation's latest stored revision, every stored group, the project summary and the quantity schedule.</summary>
    public static class ProjectReportSet
    {
        public static IReadOnlyList<string> ExportAll(Ksd.Presentation.ProjectRepository repo, string directory, string? currentProfileHash = null)
        {
            var b = new ReportBuilder(repo) { CurrentProfileHash = currentProfileHash };
            var files = new List<string>();
            foreach (var kv in repo.LatestRevisions().OrderBy(k => k.Key, StringComparer.Ordinal))
                files.AddRange(ReportExporter.Export(b.Footing(kv.Value), directory, $"footing-{Safe(kv.Key)}-{ReportBuilder.ShortId(kv.Value)}"));
            var g = repo.GetGroupingRecord();
            if (g != null) foreach (var grp in g.Groups.Where(x => x.Common != null)) files.AddRange(ReportExporter.Export(b.Group(grp.Id), directory, "group-" + Safe(grp.Id)));
            files.AddRange(ReportExporter.Export(b.ProjectSummary(), directory, "project-summary"));
            files.AddRange(ReportExporter.Export(b.QuantitySchedule(), directory, "quantity-schedule"));
            return files;
        }

        private static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_').ToArray());
    }
}
