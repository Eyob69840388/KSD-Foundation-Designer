using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Ksd.Presentation.Model;

namespace Ksd.Reporting
{
    /// <summary>Maps model coordinates (m, y up) into a scene rectangle (mm, y down) at one uniform scale.</summary>
    internal sealed class Viewport
    {
        public Viewport(double minX, double minY, double maxX, double maxY, double left, double top, double width, double height)
        {
            double dx = Math.Max(1e-9, maxX - minX), dy = Math.Max(1e-9, maxY - minY);
            Scale = Math.Min(width / dx, height / dy);
            OffX = left + (width - dx * Scale) / 2 - minX * Scale;
            OffY = top + (height - dy * Scale) / 2 + maxY * Scale;
        }
        public double Scale { get; }            // mm per m
        private double OffX { get; }
        private double OffY { get; }
        public double X(double x) => OffX + x * Scale;
        public double Y(double y) => OffY - y * Scale;
        public List<double> Pts(IEnumerable<(double X, double Y)> pts) => pts.SelectMany(p => new[] { X(p.X), Y(p.Y) }).ToList();
    }

    /// <summary>Trace values of one stored calculation record.</summary>
    public sealed class TraceValues
    {
        private readonly Dictionary<string, double> _v;
        public TraceValues(IEnumerable<CalcStep> steps) { _v = new Dictionary<string, double>(StringComparer.Ordinal); foreach (var s in steps) if (!_v.ContainsKey(s.Symbol) && double.TryParse(s.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) _v[s.Symbol] = d; }
        public double? this[string symbol] => _v.TryGetValue(symbol, out var d) ? d : (double?)null;
    }

    /// <summary>Engineering figures generated from the stored revision record and stored traces (never from recalculation).</summary>
    public static class Figures
    {
        public const string Ink = "#1F2937", Muted = "#6B7280", Accent = "#0B4F8A", Concrete = "#E5E7EB", Steel = "#B91C1C", Fail = "#C62828", Soil = "#A16207", Ok = "#2E7D32";

        private static string F0(double v) => v.ToString("0", CultureInfo.InvariantCulture);
        private static string F3(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        private static void Rect(Scene s, Viewport v, double cx, double cy, double w, double h, string tag, string? fill = null, double width = 0.35, string stroke = Ink, bool dashed = false) =>
            s.Add(new PolyShape { Points = v.Pts(new[] { (cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2) }), Fill = fill, StrokeWidth = width, Stroke = stroke, Dashed = dashed, Tag = tag });

        private static void Dim(Scene s, double x1, double y1, double x2, double y2, string text, double offsetMm, string tag)
        {
            // dimension line offset perpendicular, with extension ticks and centred text
            double dx = x2 - x1, dy = y2 - y1, len = Math.Sqrt(dx * dx + dy * dy); if (len < 1e-9) return;
            double nx = -dy / len * offsetMm, ny = dx / len * offsetMm;
            s.Add(new LineShape { X1 = x1, Y1 = y1, X2 = x1 + nx * 1.15, Y2 = y1 + ny * 1.15, StrokeWidth = 0.15, Stroke = Muted, Tag = tag });
            s.Add(new LineShape { X1 = x2, Y1 = y2, X2 = x2 + nx * 1.15, Y2 = y2 + ny * 1.15, StrokeWidth = 0.15, Stroke = Muted, Tag = tag });
            s.Add(new LineShape { X1 = x1 + nx, Y1 = y1 + ny, X2 = x2 + nx, Y2 = y2 + ny, StrokeWidth = 0.2, Stroke = Ink, ArrowStart = true, ArrowEnd = true, Tag = tag });
            double rot = Math.Atan2(dy, dx) * 180 / Math.PI; if (rot > 90 || rot < -90) rot += 180;
            double tx = (x1 + x2) / 2 + nx * 1.6, ty = (y1 + y2) / 2 + ny * 1.6;
            s.Add(new TextShape { X = tx, Y = ty + (Math.Abs(rot) < 1 ? 0.9 : 0), Text = text, Anchor = Anchor.Middle, Rotation = Math.Abs(rot) < 1 ? 0 : rot, Size = 2.4, Tag = tag });
        }

        private static void Label(Scene s, double x, double y, string text, double size = 2.4, Anchor a = Anchor.Start, string color = Ink, bool bold = false, string tag = "") =>
            s.Add(new TextShape { X = x, Y = y, Text = text, Size = size, Anchor = a, Stroke = color, Bold = bold, Tag = tag });

        /// <summary>Plan with dimensions, support and the actual bottom bar arrangement (both layers, layer order stated).</summary>
        public static Scene Plan(RevisionRecord r)
        {
            var s = new Scene { Width = 170, Height = 120 };
            double L = r.LMm / 1000, B = r.BMm / 1000;
            var v = new Viewport(-L / 2, -B / 2, L / 2, B / 2, 22, 10, 112, 92);
            Rect(s, v, 0, 0, L, B, "footing", Concrete, 0.45);
            double c = r.CoverMm / 1000;
            // bars spanning X are distributed across B; bars spanning Y across L (Detailing.Arrange)
            foreach (var y in Positions(r.BarCountX, B, c, r.BarsX.DiameterMm / 1000))
                s.Add(new LineShape { X1 = v.X(-L / 2 + c), Y1 = v.Y(y), X2 = v.X(L / 2 - c), Y2 = v.Y(y), Stroke = r.OuterLayer == LayerDirectionX ? Steel : "#E57373", StrokeWidth = 0.18, Tag = "bar-x" });
            foreach (var x in Positions(r.BarCountY, L, c, r.BarsY.DiameterMm / 1000))
                s.Add(new LineShape { X1 = v.X(x), Y1 = v.Y(-B / 2 + c), X2 = v.X(x), Y2 = v.Y(B / 2 - c), Stroke = r.OuterLayer == LayerDirectionX ? "#E57373" : Steel, StrokeWidth = 0.18, Tag = "bar-y" });
            Rect(s, v, r.SupportX0M, r.SupportY0M, r.SupportCxM, r.SupportCyM, "support", "#6B7280", 0.4);
            Dim(s, v.X(-L / 2), v.Y(-B / 2), v.X(L / 2), v.Y(-B / 2), $"L = {F0(r.LMm)} mm", 7, "dim-L");
            Dim(s, v.X(-L / 2), v.Y(B / 2), v.X(-L / 2), v.Y(-B / 2), $"B = {F0(r.BMm)} mm", 7, "dim-B");
            Dim(s, v.X(r.SupportX0M - r.SupportCxM / 2), v.Y(B / 2), v.X(r.SupportX0M + r.SupportCxM / 2), v.Y(B / 2), $"{(r.Type.ToString() == "F02" ? "wall" : "column")} {F0(r.SupportCxM * 1000)}", -5, "dim-support");
            // axes
            s.Add(new LineShape { X1 = 8, Y1 = 112, X2 = 18, Y2 = 112, ArrowEnd = true, StrokeWidth = 0.25, Tag = "axis" }); Label(s, 19, 113, "X");
            s.Add(new LineShape { X1 = 8, Y1 = 112, X2 = 8, Y2 = 102, ArrowEnd = true, StrokeWidth = 0.25, Tag = "axis" }); Label(s, 7, 100, "Y", a: Anchor.Middle);
            double lx = 138;
            Label(s, lx, 18, "Bottom reinforcement", 2.6, bold: true);
            Label(s, lx, 23, $"X: {r.BarCountX} T{F0(r.BarsX.DiameterMm)} @ {F0(r.BarsX.SpacingMm)}", 2.4, color: Steel);
            Label(s, lx, 27, $"Y: {r.BarCountY} T{F0(r.BarsY.DiameterMm)} @ {F0(r.BarsY.SpacingMm)}", 2.4, color: Steel);
            Label(s, lx, 31, $"outer (lowest) layer: {r.OuterLayer}", 2.2, color: Muted);
            Label(s, lx, 35, $"cover c = {F0(r.CoverMm)} mm", 2.2, color: Muted);
            Label(s, lx, 39, $"h = {F0(r.ThicknessMm)} mm", 2.2, color: Muted);
            Label(s, lx, 46, "Footing axes; plan rotation", 2.0, color: Muted);
            Label(s, lx, 49.5, $"{F3(r.RotationDeg)}° in the project layout.", 2.0, color: Muted);
            return s;
        }

        private const Ksd.Engineering.Concrete.LayerDirection LayerDirectionX = Ksd.Engineering.Concrete.LayerDirection.X;

        internal static IEnumerable<double> Positions(int n, double width, double cover, double dia)
        {
            if (n <= 0) yield break;
            if (n == 1) { yield return 0; yield break; }
            double first = -width / 2 + cover + dia / 2, last = width / 2 - cover - dia / 2;
            for (int i = 0; i < n; i++) yield return first + (last - first) * i / (n - 1);
        }

        /// <summary>Sections X-X and Y-Y: thickness, support stub, ground, both bottom layers in their order, cover and effective depths from the traces.</summary>
        public static Scene Sections(RevisionRecord r, double? dX, double? dY)
        {
            var s = new Scene { Width = 170, Height = 95 };
            View(s, r, true, dX, dY, 4, 6, 78, 80);
            View(s, r, false, dX, dY, 88, 6, 78, 80);
            return s;
        }

        private static void View(Scene s, RevisionRecord r, bool alongX, double? dX, double? dY, double left, double top, double w, double h)
        {
            double span = (alongX ? r.LMm : r.BMm) / 1000, t = r.ThicknessMm / 1000, D = r.FoundingDepthM, c = r.CoverMm / 1000;
            double sup = alongX ? r.SupportCxM : r.SupportCyM, sup0 = alongX ? r.SupportX0M : r.SupportY0M;
            double top3 = Math.Max(D, t + 0.4);
            var v = new Viewport(-span / 2 - 0.15, -0.12, span / 2 + 0.15, top3 + 0.1, left + 8, top + 6, w - 10, h - 14);
            string name = alongX ? "Section X-X (along X)" : "Section Y-Y (along Y)";
            Label(s, left + w / 2, top + 2, name, 2.6, Anchor.Middle, bold: true);
            // ground and backfill line at the founding depth above the base
            s.Add(new LineShape { X1 = v.X(-span / 2 - 0.15), Y1 = v.Y(D), X2 = v.X(span / 2 + 0.15), Y2 = v.Y(D), Stroke = Soil, Dashed = true, StrokeWidth = 0.25, Tag = "ground" });
            Label(s, v.X(span / 2 + 0.12), v.Y(D) - 1, $"ground (D = {F3(D)} m)", 2.0, Anchor.End, Soil);
            Rect(s, v, 0, t / 2, span, t, "footing-section", Concrete, 0.45);
            // support stub (broken)
            double stubTop = Math.Min(top3, D + 0.25);
            s.Add(new PolyShape { Points = v.Pts(new[] { (sup0 - sup / 2, t), (sup0 + sup / 2, t), (sup0 + sup / 2, stubTop), (sup0 - sup / 2, stubTop) }), Fill = "#9CA3AF", StrokeWidth = 0.35, Tag = "support-section" });
            // layers: outer layer lowest
            bool xOuter = r.OuterLayer == LayerDirectionX;
            double phiX = r.BarsX.DiameterMm / 1000, phiY = r.BarsY.DiameterMm / 1000;
            double yX = xOuter ? c + phiX / 2 : c + phiY + phiX / 2, yY = xOuter ? c + phiX + phiY / 2 : c + phiY / 2;
            // bars spanning the cut direction appear as a line; the others as dots
            double lineY = alongX ? yX : yY, dotY = alongX ? yY : yX;
            var dots = alongX ? Positions(r.BarCountY, span, c, phiY) : Positions(r.BarCountX, span, c, phiX);
            double dotDia = alongX ? phiY : phiX;
            s.Add(new LineShape { X1 = v.X(-span / 2 + c), Y1 = v.Y(lineY), X2 = v.X(span / 2 - c), Y2 = v.Y(lineY), Stroke = Steel, StrokeWidth = Math.Max(0.35, (alongX ? phiX : phiY) * v.Scale), Tag = alongX ? "bar-x" : "bar-y" });
            foreach (var p in dots) s.Add(new CircleShape { Cx = v.X(p), Cy = v.Y(dotY), R = Math.Max(0.35, dotDia / 2 * v.Scale), Fill = Steel, Stroke = Steel, StrokeWidth = 0.1, Tag = alongX ? "bar-y-dot" : "bar-x-dot" });
            Dim(s, v.X(-span / 2), v.Y(0), v.X(span / 2), v.Y(0), $"{(alongX ? "L" : "B")} = {F0(span * 1000)} mm", 6, "dim-span");
            Dim(s, v.X(-span / 2), v.Y(t), v.X(-span / 2), v.Y(0), $"h = {F0(t * 1000)}", 4.5, "dim-h");
            double ex = span / 2;
            Dim(s, v.X(ex), v.Y(0), v.X(ex), v.Y(c), $"c = {F0(c * 1000)}", -4, "dim-cover");
            double? d = alongX ? dX : dY;
            if (d.HasValue) Dim(s, v.X(ex), v.Y(t), v.X(ex), v.Y(t - d.Value / 1000), $"d = {F0(d.Value)}", -9, "dim-d");
            Label(s, left + 2, top + h - 1, $"{(alongX ? "X" : "Y")} bars (line) {(alongX == xOuter ? "outer layer" : "inner layer")}; dots: {(alongX ? "Y" : "X")} bars", 2.0, color: Muted);
        }

        /// <summary>Critical sections in plan: RC04 one-way shear sections and the RC06 punching control perimeter, drawn only where the stored check was computed.</summary>
        public static Scene CriticalSections(RevisionRecord r, IReadOnlyList<(string Location, double XCr, string Status)> rc04, (double A, double U, string Status)? rc06, string rc06Note, int rc06Type = 0, int facingX = 0, int facingY = 0)
        {
            var s = new Scene { Width = 170, Height = 115 };
            double L = r.LMm / 1000, B = r.BMm / 1000;
            var v = new Viewport(-L / 2, -B / 2, L / 2, B / 2, 10, 8, 112, 96);
            Rect(s, v, 0, 0, L, B, "footing", Concrete, 0.45);
            Rect(s, v, r.SupportX0M, r.SupportY0M, r.SupportCxM, r.SupportCyM, "support", "#6B7280", 0.5);
            foreach (var sec in rc04)
            {
                bool isX = sec.Location.StartsWith("X", StringComparison.Ordinal);
                bool minus = sec.Location.Length > 1 && (sec.Location[1] == '-' || sec.Location[1] == '−');
                double pos = minus ? -Math.Abs(sec.XCr) : Math.Abs(sec.XCr);
                string col = sec.Status == "FAIL" ? Fail : Accent;
                if (isX && Math.Abs(pos) < L / 2)
                    s.Add(new LineShape { X1 = v.X(pos), Y1 = v.Y(-B / 2), X2 = v.X(pos), Y2 = v.Y(B / 2), Dashed = true, Stroke = col, StrokeWidth = 0.35, Tag = "rc04-section" });
                else if (!isX && Math.Abs(pos) < B / 2)
                    s.Add(new LineShape { X1 = v.X(-L / 2), Y1 = v.Y(pos), X2 = v.X(L / 2), Y2 = v.Y(pos), Dashed = true, Stroke = col, StrokeWidth = 0.35, Tag = "rc04-section" });
            }
            if (rc06.HasValue)
            {
                double a = rc06.Value.A, cx = r.SupportCxM, cy = r.SupportCyM, x0 = r.SupportX0M, y0 = r.SupportY0M;
                double hx = cx / 2, hy = cy / 2; string stroke = rc06.Value.Status == "FAIL" ? Fail : Accent;
                void Draw(List<(double X, double Y)> p, bool closed) => s.Add(new PolyShape { Points = v.Pts(p), Closed = closed, Stroke = stroke, StrokeWidth = 0.45, Tag = "rc06-perimeter" });
                IEnumerable<(double X, double Y)> Arc(int sx, int sy, double a0, int n) =>
                    Enumerable.Range(0, n + 1).Select(i => a0 + i * Math.PI / 2 / n).Select(t => (x0 + sx * hx + a * Math.Cos(t), y0 + sy * hy + a * Math.Sin(t)));
                if (rc06Type == 0)
                    Draw(Arc(1, 1, 0, 8).Concat(Arc(-1, 1, Math.PI / 2, 8)).Concat(Arc(-1, -1, Math.PI, 8)).Concat(Arc(1, -1, 1.5 * Math.PI, 8)).ToList(), true);
                else if (rc06Type == 5)
                    foreach (int k in new[] { 1, -1 })
                        Draw(L - cx < B - cy ? new List<(double, double)> { (-L / 2, y0 + k * (hy + a)), (L / 2, y0 + k * (hy + a)) } : new List<(double, double)> { (x0 + k * (hx + a), -B / 2), (x0 + k * (hx + a), B / 2) }, false);
                else
                {
                    // walk the offset line; for an open shape the sides facing the edge are replaced by lines that run to it
                    var walk = new List<(double X, double Y)>();
                    foreach (var (sx, sy, a0) in new[] { (1, 1, 0.0), (-1, 1, 0.5), (-1, -1, 1.0), (1, -1, 1.5) })
                    {
                        bool fx = sx == facingX, fy = sy == facingY;
                        if (!fx && !fy) walk.AddRange(Arc(sx, sy, a0 * Math.PI, 48));
                        else walk.Add((fx ? sx * L : x0 + sx * (hx + a), fy ? sy * B : y0 + sy * (hy + a)));
                    }
                    walk.Add(walk[0]);
                    bool In((double X, double Y) p) => Math.Abs(p.X) <= L / 2 + 1e-9 && Math.Abs(p.Y) <= B / 2 + 1e-9;
                    var part = new List<(double X, double Y)>();
                    for (int i = 0; i + 1 < walk.Count; i++)
                    {
                        const int n = 40;                                             // split each step so that the cut at the footing edge is sharp
                        for (int j = 0; j < n; j++)
                        {
                            (double X, double Y) p = (walk[i].X + (walk[i + 1].X - walk[i].X) * j / n, walk[i].Y + (walk[i + 1].Y - walk[i].Y) * j / n);
                            if (In(p)) { if (j == 0 || part.Count == 0 || j % 10 == 0) part.Add(p); }
                            else if (part.Count > 0) { if (part.Count > 1) Draw(part, false); part = new List<(double X, double Y)>(); }
                        }
                    }
                    if (part.Count > 1) Draw(part, false);
                }
            }
            double lx = 126;
            Label(s, lx, 14, "Legend", 2.6, bold: true);
            s.Add(new LineShape { X1 = lx, Y1 = 19, X2 = lx + 8, Y2 = 19, Dashed = true, Stroke = Accent, StrokeWidth = 0.35 }); Label(s, lx + 10, 20, "RC04 section (d from face)", 2.1);
            s.Add(new LineShape { X1 = lx, Y1 = 24, X2 = lx + 8, Y2 = 24, Stroke = Accent, StrokeWidth = 0.45 }); Label(s, lx + 10, 25, "RC06 governing perimeter", 2.1);
            Label(s, lx, 29, "red = calculated FAIL", 2.1, color: Fail);
            double y = 37;
            foreach (var sec in rc04) { Label(s, lx, y, $"RC04 {sec.Location.Split(' ')[0]}: x = {F3(sec.XCr)} m ({sec.Status})", 2.0, color: sec.Status == "FAIL" ? Fail : Ink); y += 3.6; }
            if (rc06.HasValue) { Label(s, lx, y + 1, $"RC06: a* = {F3(rc06.Value.A)} m,", 2.0, color: rc06.Value.Status == "FAIL" ? Fail : Ink); Label(s, lx, y + 4.6, $"u = {F3(rc06.Value.U)} m ({rc06.Value.Status})", 2.0, color: rc06.Value.Status == "FAIL" ? Fail : Ink); }
            else { Label(s, lx, y + 1, "RC06 perimeter not drawn:", 2.0, color: Fail, bold: true); foreach (var (line, i) in Wrap(rc06Note, 34).Select((l, i) => (l, i))) Label(s, lx, y + 4.6 + 3.4 * i, line, 1.9, color: Fail); }
            return s;
        }

        internal static IEnumerable<string> Wrap(string text, int width)
        {
            var line = "";
            foreach (var w in (text ?? "").Split(' '))
            {
                if (line.Length + w.Length + 1 > width && line.Length > 0) { yield return line; line = w; }
                else line = line.Length == 0 ? w : line + " " + w;
            }
            if (line.Length > 0) yield return line;
        }

        /// <summary>Effective contact pressure p = A + Bx·x + By·y over the stored compression-contact polygon (engine coefficients), with the footing outline.</summary>
        public static Scene SoilPressure(RevisionRecord r, LoadRecord load)
        {
            var s = new Scene { Width = 170, Height = 105 };
            double L = r.LMm / 1000, B = r.BMm / 1000;
            var v = new Viewport(-L / 2, -B / 2, L / 2, B / 2, 10, 8, 105, 88);
            Rect(s, v, 0, 0, L, B, "footing", null, 0.45);
            var poly = load.ContactPolygon.Select(p => (p[0], p[1])).ToList();
            if (poly.Count >= 3 && load.CoefA.HasValue && load.CoefBx.HasValue && load.CoefBy.HasValue)
            {
                double A = load.CoefA.Value, bx = load.CoefBx.Value, by = load.CoefBy.Value;
                double P(double x, double y) => A + bx * x + by * y;
                double pmin = poly.Min(p => P(p.Item1, p.Item2)), pmax = poly.Max(p => P(p.Item1, p.Item2));
                int n = 24;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        double x = -L / 2 + (i + 0.5) * L / n, y = -B / 2 + (j + 0.5) * B / n;
                        if (!Inside(poly, x, y)) continue;
                        double f = pmax - pmin < 1e-9 ? 0.5 : (P(x, y) - pmin) / (pmax - pmin);
                        s.Add(new PolyShape { Points = v.Pts(new[] { (x - L / n / 2, y - B / n / 2), (x + L / n / 2, y - B / n / 2), (x + L / n / 2, y + B / n / 2), (x - L / n / 2, y + B / n / 2) }), Fill = Ramp(f), Stroke = Ramp(f), StrokeWidth = 0.05, Tag = "pressure-cell" });
                    }
                s.Add(new PolyShape { Points = v.Pts(poly), Closed = true, Stroke = Soil, StrokeWidth = 0.5, Tag = "contact-polygon" });
                foreach (var p in poly.Distinct())
                    Label(s, v.X(p.Item1) + (p.Item1 > 0 ? -1 : 1), v.Y(p.Item2) + (p.Item2 > 0 ? 3.2 : -1.2), $"{P(p.Item1, p.Item2):0.0}", 2.1, p.Item1 > 0 ? Anchor.End : Anchor.Start, Ink, tag: "vertex-pressure");
                double lx = 122, ly = 16;
                Label(s, lx, ly, "Effective contact pressure (kPa)", 2.4, bold: true);
                for (int k = 0; k < 10; k++) s.Add(new PolyShape { Points = new List<double> { lx, ly + 4 + k * 3, lx + 6, ly + 4 + k * 3, lx + 6, ly + 7 + k * 3, lx, ly + 7 + k * 3 }, Fill = Ramp(1 - k / 9.0), Stroke = Ramp(1 - k / 9.0), StrokeWidth = 0.05 });
                Label(s, lx + 8, ly + 6.5, $"{pmax:0.0} (max)", 2.1); Label(s, lx + 8, ly + 33, $"{pmin:0.0} (min)", 2.1);
                Label(s, lx, ly + 41, $"contact fraction {(load.ContactFraction ?? 0):0.000}", 2.1);
                Label(s, lx, ly + 45, $"N' = {load.EffectiveVerticalKN:0.0} kN", 2.1);
                Label(s, lx, ly + 49, $"p'max = {load.MaxPressureKPa:0.0} kPa", 2.1);
                Label(s, lx, ly + 53, $"gross max = {load.GrossMaxKPa:0.0} kPa", 2.1);
                Label(s, lx, ly + 59, "Rigid base, linear pressure over", 1.9, color: Muted);
                Label(s, lx, ly + 62, "the compression-contact polygon.", 1.9, color: Muted);
            }
            else Label(s, 20, 50, "Contact solution not stored for this combination: no pressure distribution is illustrated.", 2.6, color: Fail, bold: true);
            return s;
        }

        private static bool Inside(IReadOnlyList<(double X, double Y)> poly, double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].Y > y) != (poly[j].Y > y) && x < (poly[j].X - poly[i].X) * (y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X) inside = !inside;
            return inside;
        }

        private static string Ramp(double f)
        {
            f = Math.Max(0, Math.Min(1, f));
            int rr = (int)(255 - f * (255 - 0xC2)), gg = (int)(244 - f * (244 - 0x41)), bb = (int)(214 - f * (214 - 0x0C));
            return $"#{rr:X2}{gg:X2}{bb:X2}";
        }

        /// <summary>Anchorage of the bottom bars at the footing edge (RC12, §9.8.2.2 strut-and-tie): stored x, l_avail and l_bd.</summary>
        public static Scene Anchorage(RevisionRecord r, TraceValues t, string status, string where)
        {
            var s = new Scene { Width = 170, Height = 62 };
            double proj = (t["projection"] ?? 0) / 1000, x = (t["x"] ?? 0) / 1000, lav = (t["l_avail"] ?? 0) / 1000, lbd = (t["l_bd"] ?? 0) / 1000;
            double h = r.ThicknessMm / 1000, c = r.CoverMm / 1000, phi = (t["phi"] ?? 16) / 1000;
            var v = new Viewport(-0.25, -0.05, proj + 0.1, h + 0.25, 10, 6, 150, 46);
            s.Add(new PolyShape { Points = v.Pts(new[] { (-0.25, 0.0), (proj, 0.0), (proj, h), (-0.25, h) }), Fill = Concrete, StrokeWidth = 0.4, Tag = "footing-edge" });
            s.Add(new PolyShape { Points = v.Pts(new[] { (-0.25, h), (0.0, h), (0.0, h + 0.22), (-0.25, h + 0.22) }), Fill = "#9CA3AF", StrokeWidth = 0.35, Tag = "support-section" });
            Label(s, v.X(-0.125), v.Y(h + 0.1), "support", 2.0, Anchor.Middle);
            double yb = c + phi / 2;
            s.Add(new LineShape { X1 = v.X(-0.25), Y1 = v.Y(yb), X2 = v.X(proj - c), Y2 = v.Y(yb), Stroke = Steel, StrokeWidth = Math.Max(0.4, phi * v.Scale), Tag = "bar" });
            double xs = proj - x;   // critical section at x from the edge
            s.Add(new LineShape { X1 = v.X(xs), Y1 = v.Y(-0.03), X2 = v.X(xs), Y2 = v.Y(h + 0.03), Dashed = true, Stroke = Accent, StrokeWidth = 0.3, Tag = "anchorage-section" });
            Dim(s, v.X(0), v.Y(h), v.X(proj), v.Y(h), $"projection = {F0(proj * 1000)} mm", -4, "dim-projection");
            Dim(s, v.X(xs), v.Y(h), v.X(proj), v.Y(h), $"x = {F0(x * 1000)}", -9, "dim-x");
            Dim(s, v.X(xs), v.Y(0), v.X(xs + lav), v.Y(0), $"l_avail = {F0(lav * 1000)}", 4, "dim-lavail");
            bool fail = status == "FAIL";
            s.Add(new LineShape { X1 = v.X(xs), Y1 = v.Y(0) + 9, X2 = v.X(xs + lbd), Y2 = v.Y(0) + 9, Stroke = fail ? Fail : Ok, StrokeWidth = 0.5, ArrowEnd = true, Tag = "lbd-required" });
            Label(s, v.X(xs + lbd) + 1.5, v.Y(0) + 10, $"l_bd required = {F0(lbd * 1000)} mm ({status})", 2.2, color: fail ? Fail : Ok, bold: true);
            Label(s, 12, 4, $"{where}", 2.1, color: Muted);
            return s;
        }

        /// <summary>Group or project layout: stored placements, outlines (rotated), supports and labels.</summary>
        public static Scene Layout(IReadOnlyList<RevisionRecord> items, Func<RevisionRecord, string> label, Func<RevisionRecord, Tone> tone)
        {
            var s = new Scene { Width = 170, Height = 120 };
            if (items.Count == 0) { Label(s, 20, 50, "No stored designs.", 2.6, color: Fail); return s; }
            var corners = items.SelectMany(r => Corners(r, r.LMm / 1000, r.BMm / 1000, 0, 0)).ToList();
            var v = new Viewport(corners.Min(p => p.X) - 0.5, corners.Min(p => p.Y) - 1.6, corners.Max(p => p.X) + 0.5, corners.Max(p => p.Y) + 0.5, 6, 6, 158, 108);
            foreach (var r in items)
            {
                var col = tone(r) == Tone.Failure ? "#F8C9C9" : tone(r) == Tone.Warning ? "#FDDCB5" : tone(r) == Tone.Ok ? "#D8F0DC" : "#FFF1C2";
                s.Add(new PolyShape { Points = v.Pts(Corners(r, r.LMm / 1000, r.BMm / 1000, 0, 0)), Fill = col, StrokeWidth = 0.35, Tag = "layout-footing:" + r.FootingRef });
                s.Add(new PolyShape { Points = v.Pts(Corners(r, r.SupportCxM, r.SupportCyM, r.SupportX0M, r.SupportY0M)), Fill = "#6B7280", StrokeWidth = 0.2, Tag = "layout-support:" + r.FootingRef });
                var lines = label(r).Split('\n');
                var bottom = Corners(r, r.LMm / 1000, r.BMm / 1000, 0, 0).Max(p => v.Y(p.Y));   // labels under the outline, clear of the support
                for (int i = 0; i < lines.Length; i++) Label(s, v.X(r.X), bottom + 3 + i * 2.8, lines[i], i == 0 ? 2.3 : 1.9, Anchor.Middle, Ink, i == 0, "layout-label");
            }
            Label(s, 6, 118, $"Scale 1:{(1000 / v.Scale):0} at 170 mm figure width; coordinates in the ETABS global system (m).", 1.9, color: Muted);
            return s;
        }

        internal static IEnumerable<(double X, double Y)> Corners(RevisionRecord r, double l, double b, double x0, double y0)
        {
            double a = r.RotationDeg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            foreach (var (px, py) in new[] { (-l / 2, -b / 2), (l / 2, -b / 2), (l / 2, b / 2), (-l / 2, b / 2) })
                yield return (r.X + (px + x0) * c - (py + y0) * s, r.Y + (px + x0) * s + (py + y0) * c);
        }
    }
}
