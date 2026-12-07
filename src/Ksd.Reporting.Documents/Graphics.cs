using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using SkiaSharp;

namespace Ksd.Reporting.Documents
{
    /// <summary>Locates a free system font with Greek and mathematical glyphs (Arial on Windows, DejaVu/Liberation on Linux). Never bundled.</summary>
    public static class FontLocator
    {
        public static string Regular => Find(false);
        public static string Bold => Find(true);
        /// <summary>Family name written into DOCX (Word substitutes if absent).</summary>
        public const string DocxFamily = "Arial";

        private static string Find(bool bold)
        {
            var dir = Environment.GetEnvironmentVariable("KSD_REPORT_FONT_DIR");
            var names = bold
                ? new[] { "arialbd.ttf", "DejaVuSans-Bold.ttf", "LiberationSans-Bold.ttf" }
                : new[] { "arial.ttf", "DejaVuSans.ttf", "LiberationSans-Regular.ttf" };
            var dirs = new List<string>();
            if (!string.IsNullOrEmpty(dir)) dirs.Add(dir!);
            var win = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            if (!string.IsNullOrEmpty(win)) dirs.Add(win);
            dirs.AddRange(new[] { @"C:\Windows\Fonts", "/usr/share/fonts/truetype/dejavu", "/usr/share/fonts/truetype/liberation", "/usr/share/fonts/dejavu", "/usr/share/fonts/liberation-sans" });
            foreach (var d in dirs)
                foreach (var n in names)
                {
                    var p = Path.Combine(d, n);
                    if (File.Exists(p)) return p;
                }
            throw new FileNotFoundException("No report font found (Arial, DejaVu Sans or Liberation Sans). Set KSD_REPORT_FONT_DIR.");
        }
    }

    /// <summary>PDFsharp font resolver: every family maps to the located regular/bold faces.</summary>
    internal sealed class KsdFontResolver : IFontResolver
    {
        private static readonly object Gate = new object();
        private static bool _installed;
        private readonly byte[] _regular = File.ReadAllBytes(FontLocator.Regular);
        private readonly byte[] _bold = File.ReadAllBytes(FontLocator.Bold);

        public static void Install()
        {
            lock (Gate)
            {
                if (_installed) return;
                if (GlobalFontSettings.FontResolver == null) GlobalFontSettings.FontResolver = new KsdFontResolver();
                GlobalFontSettings.DefaultFontEncoding = PdfFontEncoding.Unicode;   // O-2: MigraDoc text too
                _installed = true;
            }
        }

        /// <summary>
        /// Batch 11A-C1 O-2: fonts drawn directly with PDFsharp (figures, watermark) default to Automatic encoding, which writes WinAnsi-only
        /// runs as simple TrueType fonts without a ToUnicode map, so viewers could not map "²" and "§" when copying or searching text.
        /// Unicode (Identity-H) always writes ToUnicode. MigraDoc body text is already Unicode.
        /// </summary>
        public static readonly XPdfFontOptions UnicodeText = new XPdfFontOptions(PdfFontEncoding.Unicode);

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new FontResolverInfo(isBold ? "Ksd#B" : "Ksd#R");
        public byte[] GetFont(string faceName) => faceName == "Ksd#B" ? _bold : _regular;
    }

    internal static class Colour
    {
        public static (byte R, byte G, byte B) Parse(string? hex)
        {
            if (string.IsNullOrEmpty(hex)) return (0, 0, 0);
            var h = hex!.TrimStart('#');
            return (byte.Parse(h.Substring(0, 2), NumberStyles.HexNumber), byte.Parse(h.Substring(2, 2), NumberStyles.HexNumber), byte.Parse(h.Substring(4, 2), NumberStyles.HexNumber));
        }

        public static (string Fg, string Bg) Of(Tone t) => t switch
        {
            Tone.Note => ("#374151", "#F3F4F6"),
            Tone.Ok => ("#065F46", "#D1FAE5"),
            Tone.Caution => ("#92400E", "#FEF3C7"),
            Tone.Warning => ("#9A3412", "#FFEDD5"),
            Tone.Failure => ("#991B1B", "#FEE2E2"),
            _ => ("#111827", "#FFFFFF"),
        };

        public const string Brand = "#1E3A5F";
    }

    /// <summary>Renders a <see cref="Scene"/> (mm, y down) to vector PDF (PDFsharp), raster PNG (Skia) and SVG text. One geometry, three outputs.</summary>
    public static class SceneRenderer
    {
        private const double ArrowLength = 1.6, ArrowHalf = 0.55;

        // ------------------------------------------------------------------ PDF (vector)
        public static void ToPdf(Scene scene, string path)
        {
            KsdFontResolver.Install();
            using (var pdf = new PdfDocument())
            {
                var page = pdf.AddPage();
                page.Width = XUnit.FromMillimeter(scene.Width);
                page.Height = XUnit.FromMillimeter(scene.Height);
                using (var g = XGraphics.FromPdfPage(page))
                {
                    g.ScaleTransform(72 / 25.4);
                    foreach (var s in scene.Shapes) Draw(g, s);
                }
                pdf.Save(path);
            }
        }

        private static XColor X(string? hex) { var (r, gr, b) = Colour.Parse(hex); return XColor.FromArgb(r, gr, b); }

        private static XPen Pen(Shape s)
        {
            var p = new XPen(X(s.Stroke), Math.Max(0.05, s.StrokeWidth));
            if (s.Dashed) p.DashStyle = XDashStyle.Dash;
            return p;
        }

        private static void Draw(XGraphics g, Shape shape)
        {
            switch (shape)
            {
                case LineShape l:
                    g.DrawLine(Pen(l), l.X1, l.Y1, l.X2, l.Y2);
                    var brush = new XSolidBrush(X(l.Stroke));
                    if (l.ArrowEnd) g.DrawPolygon(brush, Arrow(l.X1, l.Y1, l.X2, l.Y2).Select(p => new XPoint(p.Item1, p.Item2)).ToArray(), XFillMode.Winding);
                    if (l.ArrowStart) g.DrawPolygon(brush, Arrow(l.X2, l.Y2, l.X1, l.Y1).Select(p => new XPoint(p.Item1, p.Item2)).ToArray(), XFillMode.Winding);
                    break;
                case PolyShape p:
                    var pts = Pairs(p.Points).Select(q => new XPoint(q.Item1, q.Item2)).ToArray();
                    if (pts.Length < 2) break;
                    if (p.Closed)
                    {
                        if (p.Fill != null) g.DrawPolygon(Pen(p), new XSolidBrush(X(p.Fill)), pts, XFillMode.Winding);
                        else g.DrawPolygon(Pen(p), pts);
                    }
                    else g.DrawLines(Pen(p), pts);
                    break;
                case CircleShape c:
                    if (c.Fill != null) g.DrawEllipse(Pen(c), new XSolidBrush(X(c.Fill)), c.Cx - c.R, c.Cy - c.R, 2 * c.R, 2 * c.R);
                    else g.DrawEllipse(Pen(c), c.Cx - c.R, c.Cy - c.R, 2 * c.R, 2 * c.R);
                    break;
                case TextShape t:
                    var font = new XFont("Ksd", t.Size, t.Bold ? XFontStyleEx.Bold : XFontStyleEx.Regular, KsdFontResolver.UnicodeText);
                    var fmt = t.Anchor == Anchor.Middle ? XStringFormats.BaseLineCenter : t.Anchor == Anchor.End ? XStringFormats.BaseLineRight : XStringFormats.BaseLineLeft;
                    var state = g.Save();
                    if (Math.Abs(t.Rotation) > 1e-9) g.RotateAtTransform(t.Rotation, new XPoint(t.X, t.Y));
                    var lines = t.Text.Split('\n');
                    for (int i = 0; i < lines.Length; i++) g.DrawString(lines[i], font, new XSolidBrush(X(t.Stroke)), t.X, t.Y + i * t.Size * 1.2, fmt);
                    g.Restore(state);
                    break;
            }
        }

        // ------------------------------------------------------------------ PNG (raster, for DOCX)
        public static byte[] ToPng(Scene scene, double pixelsPerMm = 12)
        {
            int w = (int)Math.Ceiling(scene.Width * pixelsPerMm), h = (int)Math.Ceiling(scene.Height * pixelsPerMm);
            using (var regular = SKTypeface.FromFile(FontLocator.Regular))
            using (var bold = SKTypeface.FromFile(FontLocator.Bold))
            using (var bmp = new SKBitmap(w, h))
            using (var c = new SKCanvas(bmp))
            {
                c.Clear(SKColors.White);
                c.Scale((float)pixelsPerMm);
                foreach (var s in scene.Shapes) Draw(c, s, regular, bold);
                using (var img = SKImage.FromBitmap(bmp))
                using (var data = img.Encode(SKEncodedImageFormat.Png, 100))
                    return data.ToArray();
            }
        }

        private static SKColor S(string? hex) { var (r, g, b) = Colour.Parse(hex); return new SKColor(r, g, b); }

        private static SKPaint Stroke(Shape s)
        {
            var p = new SKPaint { Color = S(s.Stroke), StrokeWidth = (float)Math.Max(0.05, s.StrokeWidth), IsStroke = true, IsAntialias = true };
            if (s.Dashed) p.PathEffect = SKPathEffect.CreateDash(new[] { 1.5f, 1.0f }, 0);
            return p;
        }

        private static SKPaint FillPaint(string hex) => new SKPaint { Color = S(hex), IsStroke = false, IsAntialias = true };

        private static SKPath Path(IEnumerable<(double, double)> pts, bool closed)
        {
            var path = new SKPath(); bool first = true;
            foreach (var (x, y) in pts) { if (first) path.MoveTo((float)x, (float)y); else path.LineTo((float)x, (float)y); first = false; }
            if (closed) path.Close();
            return path;
        }

        private static void Draw(SKCanvas c, Shape shape, SKTypeface regular, SKTypeface bold)
        {
            switch (shape)
            {
                case LineShape l:
                    using (var p = Stroke(l)) c.DrawLine((float)l.X1, (float)l.Y1, (float)l.X2, (float)l.Y2, p);
                    using (var f = FillPaint(l.Stroke))
                    {
                        if (l.ArrowEnd) using (var a = Path(Arrow(l.X1, l.Y1, l.X2, l.Y2), true)) c.DrawPath(a, f);
                        if (l.ArrowStart) using (var a = Path(Arrow(l.X2, l.Y2, l.X1, l.Y1), true)) c.DrawPath(a, f);
                    }
                    break;
                case PolyShape poly:
                    using (var path = Path(Pairs(poly.Points), poly.Closed))
                    {
                        if (poly.Closed && poly.Fill != null) using (var f = FillPaint(poly.Fill)) c.DrawPath(path, f);
                        using (var p = Stroke(poly)) c.DrawPath(path, p);
                    }
                    break;
                case CircleShape ci:
                    if (ci.Fill != null) using (var f = FillPaint(ci.Fill)) c.DrawCircle((float)ci.Cx, (float)ci.Cy, (float)ci.R, f);
                    using (var p = Stroke(ci)) c.DrawCircle((float)ci.Cx, (float)ci.Cy, (float)ci.R, p);
                    break;
                case TextShape t:
                    using (var p = new SKPaint { Color = S(t.Stroke), Typeface = t.Bold ? bold : regular, TextSize = (float)t.Size, IsAntialias = true,
                        TextAlign = t.Anchor == Anchor.Middle ? SKTextAlign.Center : t.Anchor == Anchor.End ? SKTextAlign.Right : SKTextAlign.Left })
                    {
                        c.Save();
                        if (Math.Abs(t.Rotation) > 1e-9) c.RotateDegrees((float)t.Rotation, (float)t.X, (float)t.Y);
                        var lines = t.Text.Split('\n');
                        for (int i = 0; i < lines.Length; i++) c.DrawText(lines[i], (float)t.X, (float)(t.Y + i * t.Size * 1.2), p);
                        c.Restore();
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ SVG (vector, structured export)
        public static string ToSvg(Scene scene)
        {
            string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            string E(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
            string St(Shape s, bool fill) => $"stroke=\"{s.Stroke}\" stroke-width=\"{N(Math.Max(0.05, s.StrokeWidth))}\"{(s.Dashed ? " stroke-dasharray=\"1.5 1\"" : "")} fill=\"{(fill && s.Fill != null ? s.Fill : "none")}\"";
            string T(Shape s) => s.Tag.Length > 0 ? $" data-tag=\"{E(s.Tag)}\"" : "";
            var sb = new StringBuilder();
            sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{N(scene.Width)}mm\" height=\"{N(scene.Height)}mm\" viewBox=\"0 0 {N(scene.Width)} {N(scene.Height)}\" font-family=\"Arial, DejaVu Sans, sans-serif\">\n");
            sb.Append($"<rect width=\"{N(scene.Width)}\" height=\"{N(scene.Height)}\" fill=\"#FFFFFF\"/>\n");
            foreach (var shape in scene.Shapes)
                switch (shape)
                {
                    case LineShape l:
                        sb.Append($"<line x1=\"{N(l.X1)}\" y1=\"{N(l.Y1)}\" x2=\"{N(l.X2)}\" y2=\"{N(l.Y2)}\" {St(l, false)}{T(l)}/>\n");
                        if (l.ArrowEnd) sb.Append($"<polygon points=\"{string.Join(" ", Arrow(l.X1, l.Y1, l.X2, l.Y2).Select(p => N(p.Item1) + "," + N(p.Item2)))}\" fill=\"{l.Stroke}\"/>\n");
                        if (l.ArrowStart) sb.Append($"<polygon points=\"{string.Join(" ", Arrow(l.X2, l.Y2, l.X1, l.Y1).Select(p => N(p.Item1) + "," + N(p.Item2)))}\" fill=\"{l.Stroke}\"/>\n");
                        break;
                    case PolyShape p:
                        sb.Append($"<{(p.Closed ? "polygon" : "polyline")} points=\"{string.Join(" ", Pairs(p.Points).Select(q => N(q.Item1) + "," + N(q.Item2)))}\" {St(p, p.Closed)}{T(p)}/>\n");
                        break;
                    case CircleShape c:
                        sb.Append($"<circle cx=\"{N(c.Cx)}\" cy=\"{N(c.Cy)}\" r=\"{N(c.R)}\" {St(c, true)}{T(c)}/>\n");
                        break;
                    case TextShape t:
                        var anchor = t.Anchor == Anchor.Middle ? "middle" : t.Anchor == Anchor.End ? "end" : "start";
                        var rot = Math.Abs(t.Rotation) > 1e-9 ? $" transform=\"rotate({N(t.Rotation)} {N(t.X)} {N(t.Y)})\"" : "";
                        var lines = t.Text.Split('\n');
                        for (int i = 0; i < lines.Length; i++)
                            sb.Append($"<text x=\"{N(t.X)}\" y=\"{N(t.Y + i * t.Size * 1.2)}\" font-size=\"{N(t.Size)}\" text-anchor=\"{anchor}\" fill=\"{t.Stroke}\"{(t.Bold ? " font-weight=\"bold\"" : "")}{rot}{T(t)}>{E(lines[i])}</text>\n");
                        break;
                }
            sb.Append("</svg>\n");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ helpers
        internal static IEnumerable<(double, double)> Pairs(IList<double> flat)
        {
            for (int i = 0; i + 1 < flat.Count; i += 2) yield return (flat[i], flat[i + 1]);
        }

        internal static (double, double)[] Arrow(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-9) return new[] { (x2, y2), (x2, y2), (x2, y2) };
            double ux = dx / len, uy = dy / len, a = Math.Min(ArrowLength, len / 2.5), h = ArrowHalf * a / ArrowLength;
            return new[] { (x2, y2), (x2 - ux * a - uy * h, y2 - uy * a + ux * h), (x2 - ux * a + uy * h, y2 - uy * a - ux * h) };
        }
    }
}
