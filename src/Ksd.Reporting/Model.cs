using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ksd.Reporting
{
    /// <summary>
    /// Renderer-neutral report content (FD-02 reporting layer). Built only from stored revisions, input snapshots, code profiles and
    /// calculation traces; renderers (DOCX, PDF, future Excel/exchange) only lay it out. Serializable as JSON for structured export.
    /// </summary>
    public enum ReportKind { Footing, Group, ProjectSummary, QuantitySchedule }

    public enum Tone { Normal, Note, Ok, Caution, Warning, Failure }

    public sealed class ReportDocument
    {
        public const string SchemaId = "ksd.report/1";
        public string Schema { get; set; } = SchemaId;
        public ReportKind Kind { get; set; }
        public string Title { get; set; } = "";
        public string Subject { get; set; } = "";
        public string ProjectName { get; set; } = "";
        public string ProjectNumber { get; set; } = "";
        /// <summary>Report revision: the calculation revision(s) the report is generated from (never a recalculation).</summary>
        public string ReportRevision { get; set; } = "";
        /// <summary>Diagonal page watermark (null only for a verified, approved revision).</summary>
        public string? Watermark { get; set; }
        public List<Banner> Banners { get; set; } = new List<Banner>();
        public List<KeyValue> Identification { get; set; } = new List<KeyValue>();
        public List<ReportSection> Sections { get; set; } = new List<ReportSection>();
        public DateTime GeneratedUtc { get; set; }

        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            WriteIndented = true, Converters = { new JsonStringEnumConverter() }, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        public string ToJson() => JsonSerializer.Serialize(this, Json);
        public static ReportDocument FromJson(string json) => JsonSerializer.Deserialize<ReportDocument>(json, Json)!;

        /// <summary>SHA-256 of the content with the generation time removed: identical for every regeneration from the same stored revision.</summary>
        public string ContentHash()
        {
            var t = GeneratedUtc; GeneratedUtc = default;
            try
            {
                using (var h = SHA256.Create())
                    return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(ToJson())).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
            }
            finally { GeneratedUtc = t; }
        }

        public IEnumerable<Block> AllBlocks() => Sections.SelectMany(s => s.Blocks);
    }

    public sealed class Banner
    {
        public Banner() { }
        public Banner(string text, Tone tone) { Text = text; Tone = tone; }
        public string Text { get; set; } = "";
        public Tone Tone { get; set; }
    }

    public sealed class KeyValue
    {
        public KeyValue() { }
        public KeyValue(string key, string value) { Key = key; Value = value; }
        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
    }

    public sealed class ReportSection
    {
        public ReportSection() { }
        public ReportSection(string number, string title) { Number = number; Title = title; }
        public string Number { get; set; } = "";
        public string Title { get; set; } = "";
        /// <summary>Start the section on a new page (renderers honour it).</summary>
        public bool PageBreakBefore { get; set; }
        public List<Block> Blocks { get; set; } = new List<Block>();
        public ReportSection Add(Block b) { Blocks.Add(b); return this; }
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "block")]
    [JsonDerivedType(typeof(Paragraph), "paragraph")]
    [JsonDerivedType(typeof(BannerBlock), "banner")]
    [JsonDerivedType(typeof(KeyValueBlock), "keyValues")]
    [JsonDerivedType(typeof(TableBlock), "table")]
    [JsonDerivedType(typeof(CalcBlock), "calculation")]
    [JsonDerivedType(typeof(FigureBlock), "figure")]
    [JsonDerivedType(typeof(Heading), "heading")]
    public abstract class Block { }

    public sealed class Heading : Block
    {
        public Heading() { }
        public Heading(string text) { Text = text; }
        public string Text { get; set; } = "";
    }

    public sealed class Paragraph : Block
    {
        public Paragraph() { }
        public Paragraph(string text, Tone tone = Tone.Normal) { Text = text; Tone = tone; }
        public string Text { get; set; } = "";
        public Tone Tone { get; set; }
    }

    public sealed class BannerBlock : Block
    {
        public BannerBlock() { }
        public BannerBlock(string text, Tone tone) { Text = text; Tone = tone; }
        public string Text { get; set; } = "";
        public Tone Tone { get; set; }
    }

    public sealed class KeyValueBlock : Block
    {
        public List<KeyValue> Rows { get; set; } = new List<KeyValue>();
        public KeyValueBlock Add(string k, string v) { Rows.Add(new KeyValue(k, v)); return this; }
    }

    public sealed class TableBlock : Block
    {
        public string Title { get; set; } = "";
        public List<string> Headers { get; set; } = new List<string>();
        /// <summary>Relative column widths (renderers scale to the page width).</summary>
        public List<double> Widths { get; set; } = new List<double>();
        public List<List<string>> Rows { get; set; } = new List<List<string>>();
        public List<Tone> RowTones { get; set; } = new List<Tone>();
        /// <summary>Last row is a totals row.</summary>
        public bool TotalsRow { get; set; }
        public string Note { get; set; } = "";

        public TableBlock Columns(params (string Header, double Width)[] cols) { foreach (var c in cols) { Headers.Add(c.Header); Widths.Add(c.Width); } return this; }
        public TableBlock Row(Tone tone, params string[] cells) { Rows.Add(cells.ToList()); RowTones.Add(tone); return this; }
        public TableBlock Row(params string[] cells) => Row(Tone.Normal, cells);
    }

    /// <summary>One check presented as a hand calculation: clause, method, every trace step (equation, inputs, value, unit, source), demand vs resistance, statuses.</summary>
    public sealed class CalcBlock : Block
    {
        public string CheckId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Clause { get; set; } = "";
        public string Method { get; set; } = "";
        public string Acceptance { get; set; } = "";
        public string Applicability { get; set; } = "";
        public string Formal { get; set; } = "";
        public string Computed { get; set; } = "";
        public string StatusLabel { get; set; } = "";
        public Tone Tone { get; set; }
        public bool UnderlyingFailure { get; set; }
        /// <summary>Unrounded utilization exactly as stored ("R" format); empty when not computed.</summary>
        public string Utilization { get; set; } = "";
        public string UtilizationRounded { get; set; } = "";
        public string GoverningCase { get; set; } = "";
        public string Location { get; set; } = "";
        public string Demand { get; set; } = "";
        public string Resistance { get; set; } = "";
        public string Reason { get; set; } = "";
        public string Action { get; set; } = "";
        public List<string> UnresolvedParameters { get; set; } = new List<string>();
        public List<string> ProvisionalParameters { get; set; } = new List<string>();
        public List<CalcStep> Steps { get; set; } = new List<CalcStep>();
        public TableBlock? Locations { get; set; }
    }

    public sealed class CalcStep
    {
        public string Symbol { get; set; } = "";
        /// <summary>Equation or definition as recorded by the engine.</summary>
        public string Equation { get; set; } = "";
        /// <summary>Values of the earlier trace symbols the equation refers to (numerical substitution from stored values).</summary>
        public string Substitution { get; set; } = "";
        /// <summary>Stored value, full precision ("R").</summary>
        public string Value { get; set; } = "";
        /// <summary>Display value (4 significant figures); decisions always use <see cref="Value"/>.</summary>
        public string Display { get; set; } = "";
        public string Unit { get; set; } = "";
        public string Source { get; set; } = "";
    }

    public sealed class FigureBlock : Block
    {
        public FigureBlock() { }
        public FigureBlock(string id, string caption, Scene scene) { Id = id; Caption = caption; Scene = scene; }
        public string Id { get; set; } = "";
        public string Caption { get; set; } = "";
        public Scene Scene { get; set; } = new Scene();
    }

    // ------------------------------------------------------------------ vector scene (mm, y down)
    public sealed class Scene
    {
        public double Width { get; set; } = 170;
        public double Height { get; set; } = 110;
        public List<Shape> Shapes { get; set; } = new List<Shape>();
        public T Add<T>(T s) where T : Shape { Shapes.Add(s); return s; }
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "shape")]
    [JsonDerivedType(typeof(LineShape), "line")]
    [JsonDerivedType(typeof(PolyShape), "poly")]
    [JsonDerivedType(typeof(CircleShape), "circle")]
    [JsonDerivedType(typeof(TextShape), "text")]
    public abstract class Shape
    {
        public string Stroke { get; set; } = "#1F2937";
        public double StrokeWidth { get; set; } = 0.3;
        public bool Dashed { get; set; }
        /// <summary>Fill colour "#RRGGBB" or null.</summary>
        public string? Fill { get; set; }
        /// <summary>Semantic tag (e.g. "footing", "support", "rc04-section", "rc06-perimeter") so tests can check graphics against geometry.</summary>
        public string Tag { get; set; } = "";
    }

    public sealed class LineShape : Shape
    {
        public double X1 { get; set; }
        public double Y1 { get; set; }
        public double X2 { get; set; }
        public double Y2 { get; set; }
        public bool ArrowStart { get; set; }
        public bool ArrowEnd { get; set; }
    }

    public sealed class PolyShape : Shape
    {
        public List<double> Points { get; set; } = new List<double>();   // x0, y0, x1, y1, ...
        public bool Closed { get; set; } = true;
    }

    public sealed class CircleShape : Shape
    {
        public double Cx { get; set; }
        public double Cy { get; set; }
        public double R { get; set; }
    }

    public enum Anchor { Start, Middle, End }

    public sealed class TextShape : Shape
    {
        public double X { get; set; }
        public double Y { get; set; }
        public string Text { get; set; } = "";
        public double Size { get; set; } = 2.6;   // mm cap-height-ish (≈ 7.4 pt)
        public Anchor Anchor { get; set; }
        public bool Bold { get; set; }
        public double Rotation { get; set; }
    }
}
