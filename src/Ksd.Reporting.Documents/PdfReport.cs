using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Ksd.Reporting.Documents
{
    /// <summary>A4 PDF via MigraDoc: KINSTRUCT header, footer with project, subject, report revision and "Page X of Y", repeated table
    /// headers, vector figures (each scene drawn by PDFsharp and placed as a PDF form) and a diagonal watermark drawn on every page.</summary>
    public static class PdfReport
    {
        internal const double TextWidthMm = 174;

        public static void Write(ReportDocument report, string path)
        {
            KsdFontResolver.Install();
            var tmp = Path.Combine(Path.GetTempPath(), "ksd-report-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            try
            {
                var doc = Build(report, tmp);
                var renderer = new PdfDocumentRenderer { Document = doc };
                renderer.RenderDocument();
                var pdf = renderer.PdfDocument;
                pdf.Info.Title = report.Title;
                pdf.Info.Subject = $"{report.ProjectName} {report.ProjectNumber} — {report.Subject} — revision {report.ReportRevision}";
                pdf.Info.Author = "KINSTRUCT — KSD Foundation Designer";
                pdf.Info.Keywords = (report.Watermark ?? "") + " content-sha256 " + report.ContentHash();
                if (report.Watermark != null) foreach (PdfPage page in pdf.Pages) Watermark(page, report.Watermark);
                pdf.Save(path);
            }
            finally { try { Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        private static void Watermark(PdfPage page, string text)
        {
            using (var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
            {
                double w = page.Width.Point, h = page.Height.Point;
                var font = new XFont("Ksd", 34, XFontStyleEx.Bold, KsdFontResolver.UnicodeText);
                var size = g.MeasureString(text, font);
                double diag = Math.Sqrt(w * w + h * h) * 0.82, scale = Math.Min(1.6, diag / size.Width);
                var state = g.Save();
                g.TranslateTransform(w / 2, h / 2);
                g.RotateTransform(-Math.Atan2(h, w) * 180 / Math.PI);
                g.ScaleTransform(scale);
                g.DrawString(text, font, new XSolidBrush(XColor.FromArgb(46, 220, 38, 38)), 0, 0, XStringFormats.Center);
                g.Restore(state);
            }
        }

        private static Color C(string hex) { var (r, g, b) = Colour.Parse(hex); return new Color(r, g, b); }

        internal static Document Build(ReportDocument report, string figureDir)
        {
            var doc = new Document();
            doc.Info.Title = report.Title;
            var normal = doc.Styles[StyleNames.Normal]!;
            normal.Font.Name = "Ksd"; normal.Font.Size = 8.5; normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(3);
            var h1 = doc.Styles[StyleNames.Heading1]!;
            h1.Font.Size = 13; h1.Font.Bold = true; h1.Font.Color = C(Colour.Brand); h1.ParagraphFormat.SpaceBefore = Unit.FromPoint(10); h1.ParagraphFormat.SpaceAfter = Unit.FromPoint(5); h1.ParagraphFormat.KeepWithNext = true;
            h1.ParagraphFormat.Borders.Bottom.Width = 0.75; h1.ParagraphFormat.Borders.Bottom.Color = C(Colour.Brand);
            var h2 = doc.Styles[StyleNames.Heading2]!;
            h2.Font.Size = 10; h2.Font.Bold = true; h2.Font.Color = C(Colour.Brand); h2.ParagraphFormat.SpaceBefore = Unit.FromPoint(8); h2.ParagraphFormat.SpaceAfter = Unit.FromPoint(3); h2.ParagraphFormat.KeepWithNext = true;
            var h3 = doc.Styles[StyleNames.Heading3]!;
            h3.Font.Size = 9; h3.Font.Bold = true; h3.ParagraphFormat.SpaceBefore = Unit.FromPoint(5); h3.ParagraphFormat.SpaceAfter = Unit.FromPoint(2); h3.ParagraphFormat.KeepWithNext = true;
            var cell = doc.Styles.AddStyle("Cell", StyleNames.Normal);
            cell.Font.Size = 7; cell.ParagraphFormat.SpaceAfter = 0;

            var sec = doc.AddSection();
            var ps = sec.PageSetup;
            ps.PageFormat = PageFormat.A4; ps.PageWidth = Unit.FromMillimeter(210); ps.PageHeight = Unit.FromMillimeter(297);
            ps.LeftMargin = ps.RightMargin = Unit.FromMillimeter(18); ps.TopMargin = Unit.FromMillimeter(24); ps.BottomMargin = Unit.FromMillimeter(20);
            ps.HeaderDistance = Unit.FromMillimeter(9); ps.FooterDistance = Unit.FromMillimeter(9);

            var hp = sec.Headers.Primary.AddParagraph();
            hp.Format.TabStops.AddTabStop(Unit.FromMillimeter(TextWidthMm), TabAlignment.Right);
            hp.Format.Borders.Bottom.Width = 0.5; hp.Format.Borders.Bottom.Color = C(Colour.Brand); hp.Format.Font.Size = 7.5;
            hp.AddFormattedText("KINSTRUCT", TextFormat.Bold).Color = C(Colour.Brand);
            hp.AddText("  |  KSD Foundation Designer\t" + report.Title);
            if (report.Watermark != null)
            {
                var wp = sec.Headers.Primary.AddParagraph(report.Watermark);
                wp.Format.Font.Size = 7.5; wp.Format.Font.Bold = true; wp.Format.Font.Color = C("#B91C1C"); wp.Format.Alignment = ParagraphAlignment.Right;
            }
            var fp = sec.Footers.Primary.AddParagraph();
            fp.Format.TabStops.AddTabStop(Unit.FromMillimeter(TextWidthMm), TabAlignment.Right);
            fp.Format.Borders.Top.Width = 0.5; fp.Format.Borders.Top.Color = C("#9CA3AF"); fp.Format.Font.Size = 7;
            fp.AddText($"{report.ProjectName} {report.ProjectNumber}  |  {report.Subject}  |  Report revision {Short(report.ReportRevision, 60)}\tPage ");
            fp.AddPageField(); fp.AddText(" of "); fp.AddNumPagesField();

            // title block
            var title = sec.AddParagraph(report.Title);
            title.Format.Font.Size = 16; title.Format.Font.Bold = true; title.Format.Font.Color = C(Colour.Brand); title.Format.SpaceAfter = Unit.FromPoint(6);
            KeyValues(sec, report.Identification, 42);
            foreach (var b in report.Banners) Banner(sec, b.Text, b.Tone);

            var figures = 0;
            foreach (var s in report.Sections)
            {
                var head = sec.AddParagraph($"{s.Number}. {s.Title}", StyleNames.Heading1);
                if (s.PageBreakBefore) head.Format.PageBreakBefore = true;
                foreach (var block in s.Blocks) Render(sec, block, figureDir, ref figures);
            }
            return doc;
        }

        private static string Short(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";

        /// <summary>MigraDoc breaks lines only at spaces: split tokens longer than <paramref name="max"/> characters so they cannot overflow a cell.</summary>
        internal static void AddWrapped(MigraDoc.DocumentObjectModel.Paragraph p, string text, int max)
        {
            var words = (text ?? "").Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                var w = words[i];
                if (i > 0) p.AddText(" ");
                while (w.Length > max) { p.AddText(w.Substring(0, max)); p.AddLineBreak(); w = w.Substring(max); }
                p.AddText(w);
            }
        }

        private static void Banner(Section sec, string text, Tone tone)
        {
            var (fg, bg) = Colour.Of(tone);
            var t = sec.AddTable();
            t.Borders.Width = 0.75; t.Borders.Color = C(fg);
            t.LeftPadding = t.RightPadding = Unit.FromMillimeter(2); t.TopPadding = t.BottomPadding = Unit.FromMillimeter(1.2);
            t.AddColumn(Unit.FromMillimeter(TextWidthMm));
            var row = t.AddRow(); row.Shading.Color = C(bg);
            var p = row.Cells[0].AddParagraph(); p.Format.Font.Bold = true; p.Format.Font.Color = C(fg); p.Format.Font.Size = 8.5;
            AddWrapped(p, text, 70);
            sec.AddParagraph().Format.SpaceAfter = Unit.FromPoint(2);
        }

        private static void KeyValues(Section sec, IList<KeyValue> rows, double keyMm)
        {
            if (rows.Count == 0) return;
            var t = sec.AddTable();
            t.Borders.Width = 0.25; t.Borders.Color = C("#D1D5DB");
            t.LeftPadding = t.RightPadding = Unit.FromMillimeter(1.2); t.TopPadding = t.BottomPadding = Unit.FromMillimeter(0.6);
            t.AddColumn(Unit.FromMillimeter(keyMm)); t.AddColumn(Unit.FromMillimeter(TextWidthMm - keyMm));
            foreach (var kv in rows)
            {
                var r = t.AddRow();
                r.Cells[0].Shading.Color = C("#F3F4F6");
                var k = r.Cells[0].AddParagraph(kv.Key); k.Style = "Cell"; k.Format.Font.Bold = true; k.Format.Font.Size = 7.5;
                var v = r.Cells[1].AddParagraph(); v.Style = "Cell"; v.Format.Font.Size = 7.5; AddWrapped(v, kv.Value, 64);
            }
            sec.AddParagraph().Format.SpaceAfter = Unit.FromPoint(2);
        }

        internal static void Table(Section sec, TableBlock tb)
        {
            if (tb.Title.Length > 0) { var tp = sec.AddParagraph(tb.Title, StyleNames.Heading3); }
            if (tb.Headers.Count == 0) return;
            var total = tb.Widths.Sum();
            var widths = tb.Widths.Select(w => TextWidthMm * w / total).ToList();
            var t = sec.AddTable();
            t.Borders.Width = 0.25; t.Borders.Color = C("#9CA3AF");
            t.LeftPadding = t.RightPadding = Unit.FromMillimeter(0.8); t.TopPadding = t.BottomPadding = Unit.FromMillimeter(0.4);
            foreach (var w in widths) t.AddColumn(Unit.FromMillimeter(w));
            var head = t.AddRow(); head.HeadingFormat = true; head.Shading.Color = C(Colour.Brand);
            for (int i = 0; i < tb.Headers.Count; i++)
            {
                var p = head.Cells[i].AddParagraph(); p.Style = "Cell"; p.Format.Font.Bold = true; p.Format.Font.Color = Colors.White;
                AddWrapped(p, tb.Headers[i], Math.Max(4, (int)((widths[i] - 1.6) / 1.75)));
            }
            for (int r = 0; r < tb.Rows.Count; r++)
            {
                var row = t.AddRow();
                var tone = r < tb.RowTones.Count ? tb.RowTones[r] : Tone.Normal;
                var (fg, bg) = Colour.Of(tone);
                if (tone != Tone.Normal) row.Shading.Color = C(bg);
                bool totals = tb.TotalsRow && r == tb.Rows.Count - 1;
                for (int i = 0; i < tb.Headers.Count; i++)
                {
                    var p = row.Cells[i].AddParagraph(); p.Style = "Cell";
                    if (tone == Tone.Failure || tone == Tone.Warning) p.Format.Font.Color = C(fg);
                    if (totals) p.Format.Font.Bold = true;
                    AddWrapped(p, i < tb.Rows[r].Count ? tb.Rows[r][i] : "", Math.Max(4, (int)((widths[i] - 1.6) / 1.6)));
                }
            }
            if (tb.Note.Length > 0) { var n = sec.AddParagraph(tb.Note); n.Format.Font.Size = 7; n.Format.Font.Italic = true; n.Format.Font.Color = C("#4B5563"); n.Format.SpaceBefore = Unit.FromPoint(1); }
            sec.AddParagraph().Format.SpaceAfter = Unit.FromPoint(2);
        }

        private static void Render(Section sec, Block block, string figureDir, ref int figures)
        {
            switch (block)
            {
                case Heading h: sec.AddParagraph(h.Text, StyleNames.Heading2); break;
                case Paragraph p:
                {
                    var para = sec.AddParagraph();
                    if (p.Tone != Tone.Normal)
                    {
                        var (fg, bg) = Colour.Of(p.Tone);
                        para.Format.Font.Color = C(fg);
                        if (p.Tone != Tone.Note) para.Format.Shading.Color = C(bg);
                        if (p.Tone == Tone.Note) para.Format.Font.Italic = true;
                    }
                    AddWrapped(para, p.Text, 90);
                    break;
                }
                case BannerBlock b: Banner(sec, b.Text, b.Tone); break;
                case KeyValueBlock kv: KeyValues(sec, kv.Rows, 52); break;
                case TableBlock tb: Table(sec, tb); break;
                case CalcBlock c: Calc(sec, c); break;
                case FigureBlock f:
                {
                    var file = Path.Combine(figureDir, $"fig{++figures}.pdf");
                    SceneRenderer.ToPdf(f.Scene, file);
                    var fp = sec.AddParagraph(); fp.Format.Alignment = ParagraphAlignment.Center; fp.Format.KeepWithNext = true; fp.Format.SpaceBefore = Unit.FromPoint(4);
                    var img = fp.AddImage(Path.GetFullPath(file));
                    img.Width = Unit.FromMillimeter(Math.Min(TextWidthMm, f.Scene.Width)); img.LockAspectRatio = true;
                    var cap = sec.AddParagraph($"Figure {figures}. {f.Caption}");
                    cap.Format.Font.Size = 7.5; cap.Format.Font.Italic = true; cap.Format.Alignment = ParagraphAlignment.Center; cap.Format.SpaceAfter = Unit.FromPoint(6);
                    break;
                }
            }
        }

        private static void Calc(Section sec, CalcBlock c)
        {
            var (fg, bg) = Colour.Of(c.Tone);
            var head = sec.AddParagraph(); head.Style = StyleNames.Heading2;
            head.AddText($"{c.CheckId} — {c.Title}  ");
            var badge = head.AddFormattedText($"[{c.StatusLabel}]"); badge.Color = C(fg);
            var kv = new List<KeyValue>
            {
                new KeyValue("Clause", c.Clause),
                new KeyValue("Method", c.Method), new KeyValue("Acceptance", c.Acceptance), new KeyValue("Applicability", c.Applicability),
                new KeyValue("Formal / computed status", $"{c.Formal} / {c.Computed}{(c.UnderlyingFailure ? " — UNDERLYING CALCULATED FAILURE" : "")}"),
                new KeyValue("Utilization", c.Utilization.Length == 0 ? "not computed" : $"U = {c.Utilization} (stored, unrounded; ≈ {c.UtilizationRounded})"),
                new KeyValue("Demand / resistance", c.Demand.Length + c.Resistance.Length == 0 ? "see trace" : $"{c.Demand}  vs  {c.Resistance}"),
                new KeyValue("Governing combination / location", $"{c.GoverningCase} / {c.Location}"),
                new KeyValue("Reason", c.Reason), new KeyValue("Action required", c.Action),
            };
            if (c.UnresolvedParameters.Count > 0) kv.Add(new KeyValue("Unresolved parameters", string.Join("; ", c.UnresolvedParameters)));
            if (c.ProvisionalParameters.Count > 0) kv.Add(new KeyValue("Provisional parameters", string.Join("; ", c.ProvisionalParameters)));
            KeyValues(sec, kv.Where(k => k.Value.Length > 0).ToList(), 42);
            if (c.UnderlyingFailure) Banner(sec, $"{c.CheckId}: the calculation FAILS (U = {c.Utilization}) although the formal status is {c.Formal}.", Tone.Failure);
            if (c.Steps.Count > 0)
            {
                var t = new TableBlock { Title = "Calculation (stored engine trace; governing combination and location)" }
                    .Columns(("Symbol", 1.1), ("Equation / definition", 3.2), ("Substitution (stored values)", 3.0), ("Value", 1.0), ("Unit", 0.7), ("Source", 1.6));
                foreach (var s in c.Steps) t.Row(s.Symbol, s.Equation, s.Substitution, s.Display, s.Unit, s.Source);
                t.Note = "Values shown to 4 significant figures; every decision uses the stored unrounded values (JSON export carries them in full).";
                Table(sec, t);
            }
            if (c.Locations != null) Table(sec, c.Locations);
        }
    }
}
