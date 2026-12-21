using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using DocumentFormat.OpenXml.Packaging;
using Ksd.Engineering.Concrete;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Ksd.Reporting.Documents;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace Ksd.Reporting.Tests
{
    /// <summary>
    /// R1-T2d, AUD-R1-031: a design whose inputs changed after it was stored must be shown as stale in every report, as in the application.
    /// The texts are read back from the exported files, without white space (PDF and table cells wrap lines).
    /// </summary>
    public sealed class T2d_StaleReportTests
    {
        private const string Superseded = "SUPERSEDED (STALE): inputs changed after this revision";
        private static readonly string[] Refs = { "F1", "F2", "F3" };
        private static readonly BarSpec Bars = new BarSpec(16, 150);

        private sealed class Project : IDisposable
        {
            private readonly string _path = T.TempFile();
            public readonly ProjectWorkspace Ws; public readonly ProjectRepository Repo;
            public Project()
            {
                Ws = T.Ws(T.F01("F1", 900), T.F01("F2", 900, 6), T.F01("F3", 900, 12));
                foreach (var r in Refs) Design(r);
                Repo = ProjectRepository.Create(_path, Ws.Document); Repo.Save(Ws);
            }
            public void Design(string r) => Ws.Evaluate(r, 2400, 2400, 500, Bars, Bars);
            public string Rev(string r) => Ws.Document.Get(r).Design!.RevisionId!;
            public ReportBuilder Builder => new ReportBuilder(Repo);
            public void Dispose() { Repo.Dispose(); try { File.Delete(_path); } catch (IOException) { } }

            /// <summary>Exports the whole set and returns the text of every file of one format, by file name start (footing-F1, project-summary, quantity-schedule).</summary>
            public Func<string, string> Export(string ext)
            {
                var dir = Path.Combine(Path.GetTempPath(), "ksd-t2d-" + Guid.NewGuid().ToString("N"));
                try
                {
                    IReadOnlyList<string> files;
                    lock (Samples.Gate) files = ProjectReportSet.ExportAll(Repo, dir, Ws.Profile.Hash);
                    var texts = files.Where(f => Path.GetExtension(f) == ext).ToDictionary(f => Path.GetFileName(f), f => Tight(Read(f)));
                    return start => texts.Single(x => x.Key.StartsWith(start, StringComparison.Ordinal)).Value;
                }
                finally { Directory.Delete(dir, true); }
            }
        }

        private static string Tight(string s) => Regex.Replace(s, @"\s+", "");
        private static int Count(string text, string part) => Regex.Matches(text, Regex.Escape(Tight(part))).Count;

        private static string Read(string file)
        {
            switch (Path.GetExtension(file))
            {
                case ".docx": using (var w = WordprocessingDocument.Open(file, false)) return w.MainDocumentPart!.Document.Body!.InnerText;
                case ".json":
                    // the structured content, one value after the other (a table row is an array of cells)
                    var sb = new StringBuilder();
                    void Walk(System.Text.Json.JsonElement e)
                    {
                        if (e.ValueKind == System.Text.Json.JsonValueKind.Object) foreach (var p in e.EnumerateObject()) Walk(p.Value);
                        else if (e.ValueKind == System.Text.Json.JsonValueKind.Array) foreach (var x in e.EnumerateArray()) Walk(x);
                        else sb.Append(e).Append(' ');
                    }
                    using (var j = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file))) Walk(j.RootElement);
                    return sb.ToString();
                default: return PdfText(file);
            }
        }

        /// <summary>Text of the page contents, decoded with the ToUnicode map of each font.</summary>
        private static string PdfText(string file)
        {
            var sb = new StringBuilder();
            using var pdf = PdfReader.Open(file, PdfDocumentOpenMode.Import);
            var maps = new Dictionary<PdfDictionary, Dictionary<int, string>>();
            foreach (var page in pdf.Pages)
            {
                var fonts = page.Elements.GetDictionary("/Resources")!.Elements.GetDictionary("/Font")!; Dictionary<int, string>? map = null;
                var content = Encoding.GetEncoding("ISO-8859-1").GetString(page.Contents.CreateSingleContent().Stream.UnfilteredValue);
                foreach (Match m in Regex.Matches(content, @"(/\w+)\s+-?[\d.]+\s+Tf|<([0-9A-Fa-f]+)>\s*Tj"))
                {
                    if (m.Groups[1].Success)
                    {
                        var font = fonts.Elements.GetDictionary(m.Groups[1].Value)!;
                        if (!maps.TryGetValue(font, out map)) maps[font] = map = ToUnicode(font);
                        continue;
                    }
                    var hex = m.Groups[2].Value;
                    for (int i = 0; i + 4 <= hex.Length; i += 4) sb.Append(map![Hex(hex.Substring(i, 4))]);
                }
            }
            return sb.ToString();
        }

        private static int Hex(string s) => int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        private static Dictionary<int, string> ToUnicode(PdfDictionary font)
        {
            var cmap = Encoding.ASCII.GetString(font.Elements.GetDictionary("/ToUnicode")!.Stream.UnfilteredValue); var map = new Dictionary<int, string>();
            foreach (Match block in Regex.Matches(cmap, @"beginbfrange(.*?)endbfrange", RegexOptions.Singleline))
                foreach (Match m in Regex.Matches(block.Groups[1].Value, @"<(\w+)>\s*<(\w+)>\s*<(\w+)>"))
                    for (int c = Hex(m.Groups[1].Value), u = Hex(m.Groups[3].Value); c <= Hex(m.Groups[2].Value); c++, u++) map[c] = char.ConvertFromUtf32(u);
            foreach (Match block in Regex.Matches(cmap, @"beginbfchar(.*?)endbfchar", RegexOptions.Singleline))
                foreach (Match m in Regex.Matches(block.Groups[1].Value, @"<(\w+)>\s*<(\w+)>")) map[Hex(m.Groups[1].Value)] = char.ConvertFromUtf32(Hex(m.Groups[2].Value));
            return map;
        }

        private static void Check(Project p, string ext, params string[] stale)
        {
            var label = StatusPresenter.Stale.Label;
            Assert.Equal(stale, Refs.Where(r => p.Ws.Badge(p.Ws.Document.Get(r)).Label == label));                  // what the application shows
            var text = p.Export(ext);
            var summary = text("project-summary"); var schedule = text("quantity-schedule");
            foreach (var r in Refs)
            {
                bool old = stale.Contains(r); var id = ReportBuilder.ShortId(p.Rev(r));
                Assert.Equal(old ? 1 : 0, Count(summary, $"{id} (Draft){Superseded}"));                           // the row of the footing
                Assert.Equal(old ? 0 : 1, Count(summary, $"{id} (Draft)current"));
                var footing = text("footing-" + r + "-");
                Assert.Equal(old, footing.Contains(Tight("Design status: " + label)));
                Assert.Equal(old, footing.Contains(Tight("STALE DESIGN: " + r + ".")));
                Assert.Contains("RC03-FLEXURE", footing);                                                         // the stored calculation stays
            }
            var banner = "STALE DESIGN: " + string.Join(", ", stale) + ". The inputs changed after the stored design";
            foreach (var t in new[] { summary, schedule })
            {
                Assert.Equal(stale.Length > 0 ? 1 : 0, Count(t, banner));
                Assert.Equal(stale.Length > 0, t.Contains(Tight(label)));
                Assert.Contains(Tight(ReportBuilder.Preliminary), t);
            }
            Assert.Equal(stale.Length, Count(summary, label));
            if (stale.Length == 1) Assert.Equal(1, Count(schedule, stale[0] + ": " + label));                     // the three footings share one mark
        }

        [Theory]
        [InlineData(".docx")]
        [InlineData(".pdf")]
        [InlineData(".json")]
        public void A_design_whose_inputs_changed_is_stale_in_the_exported_file_until_it_is_designed_again(string ext)
        {
            using var p = new Project();
            Check(p, ext);
            p.Ws.Edit(d => d.Get("F2").Combinations[0].Fz *= 1.01); p.Repo.Save(p.Ws);                             // one footing
            Check(p, ext, "F2");
            p.Design("F2"); p.Repo.Save(p.Ws);
            Check(p, ext);
            p.Ws.Edit(d => d.Settings.Geotechnical!.AllowablePressureKPa = 100); p.Repo.Save(p.Ws);               // the auditor's case: all footings
            Check(p, ext, Refs);
            foreach (var r in Refs) p.Design(r);
            p.Repo.Save(p.Ws);
            Check(p, ext);
        }

        [Fact]
        public void Warning_colours_layout_and_statement_follow_the_stale_status()
        {
            using var p = new Project();
            p.Ws.Edit(d => d.Get("F2").Combinations[0].Fz *= 1.01); p.Repo.Save(p.Ws);
            var s = p.Builder.ProjectSummary(); var table = s.Sections[1].Blocks.OfType<TableBlock>().First();
            Assert.Equal(new[] { "current", Superseded, "current" }, table.Rows.Select(r => r[9]));
            Assert.True(table.RowTones[1] >= Tone.Warning);
            Assert.True(s.Banners.Single(b => b.Text.StartsWith("STALE DESIGN: F2.", StringComparison.Ordinal)).Tone == Tone.Warning);
            Assert.Equal(ReportBuilder.Preliminary, s.Watermark);
            var f = p.Builder.Footing(p.Rev("F2"));
            Assert.StartsWith(StatusPresenter.Stale.Label, f.Sections[13].Blocks.OfType<BannerBlock>().First().Text);
            // moving a footing or a note is no design input: same rule as the application
            p.Ws.Edit(d => { d.Get("F1").X += 1; d.Get("F1").Notes = "moved"; }); p.Repo.Save(p.Ws);
            Assert.Equal("current", p.Builder.ProjectSummary().Sections[1].Blocks.OfType<TableBlock>().First().Rows[0][9]);
        }

        [Fact]
        public void Older_revisions_stay_as_they_were_and_the_preview_warns_before_the_export()
        {
            using var p = new Project();
            var old = p.Rev("F2"); var hash = p.Builder.Footing(old).ContentHash();
            p.Ws.Edit(d => d.Get("F2").Combinations[0].Fz *= 1.01); p.Repo.Save(p.Ws);
            Assert.NotEqual(hash, p.Builder.Footing(old).ContentHash());                                           // the latest revision: stale
            var results = new ResultsViewModel(p.Ws) { Reference = "F2" };
            Assert.Contains("exported reports show this design as STALE", results.ReportPreview(p.Repo));
            p.Design("F2"); p.Repo.Save(p.Ws);
            Assert.NotEqual(old, p.Rev("F2"));
            Assert.Equal(hash, p.Builder.Footing(old).ContentHash());                                              // now a historical record again
        }

        [Fact]
        public void A_change_of_the_code_profile_makes_the_reports_stale()
        {
            using var p = new Project();
            var b = new ReportBuilder(p.Repo) { CurrentProfileHash = "another profile" };
            Assert.All(b.ProjectSummary().Sections[1].Blocks.OfType<TableBlock>().First().Rows, r => Assert.Equal(Superseded, r[9]));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]      // a grouping record saved before R1-T2d has no input hash
        public async System.Threading.Tasks.Task A_grouping_result_is_stale_when_a_member_input_changed(bool withoutHash)
        {
            var ws = T.Ws(T.F01("F1", 900), T.F01("F2", 880, 6)); var path = T.TempFile();
            await ws.GroupAsync(new[] { "F1", "F2" }, CancellationToken.None);
            var g = ws.Grouping!.Groups.Single(x => x.MemberRefs.Count == 2).Id; ws.ApplyGroup(g);
            using (var repo = ProjectRepository.Create(path, ws.Document))
            {
                repo.Save(ws);
                if (withoutHash)
                {
                    var rec = repo.GetGroupingRecord()!; rec.InputHash = null; rec.MemberRefs = null; rec.ProfileHash = null;
                    repo.Store.AddSnapshot(repo.ProjectId, ProjectRepository.GroupingResultKind, ProjectJson.Serialize(rec));
                }
                var b = new ReportBuilder(repo);
                Assert.DoesNotContain("STALE", b.Group(g).ToJson()); Assert.DoesNotContain("STALE", b.ProjectSummary().ToJson());
                ws.Edit(d => d.Get("F2").Combinations[0].Fz *= 1.01); repo.Save(ws);
                Assert.True(ws.GroupingStale);
                var report = b.Group(g);
                Assert.Contains(report.Banners, x => x.Text.StartsWith("STALE GROUPING", StringComparison.Ordinal)); Assert.Contains(report.Banners, x => x.Text.StartsWith("STALE DESIGN: F2.", StringComparison.Ordinal));
                Assert.Contains("STALE", b.ProjectSummary().Sections[3].Blocks.OfType<TableBlock>().Single().Rows.Single(r => r[0] == g)[2]);
            }
            File.Delete(path);
        }
    }
}
