using System;
using System.IO;
using System.Linq;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Ksd.Domain.CodeProfiles;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Ksd.Reporting.Documents;
using System.Linq;
using Xunit;

namespace Ksd.Reporting.Tests
{
    /// <summary>Batch 11A-C1 item 6: a report made with the controlled TEST-ONLY profile is always PRELIMINARY and carries the TEST-ONLY banner.</summary>
    public sealed class B11AC1_TestProfileReportTests
    {
        [Fact]
        public void Test_only_profile_report_is_preliminary_with_test_banner()
        {
            var d = T.Doc(); d.Info.Name = "C1 test-profile report"; d.Foundations.Add(T.F01("F1", 1500));
            d.Settings.CodeProfileId = TestOnlyProfile.ProfileId;
            var ws = new ProjectWorkspace(d, new ProductionProfileProvider(allowTestOnly: true));
            ws.Evaluate("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var path = T.TempFile();
            var repo = ProjectRepository.Create(path, ws.Document);
            try
            {
                repo.Save(ws);
                var doc = new ReportBuilder(repo) { Clock = () => new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc) }.Footing(ws.Document.Get("F1").Design!.RevisionId!);
                Assert.Equal(ReportBuilder.Preliminary, doc.Watermark);
                Assert.Contains(doc.Banners, x => x.Text.StartsWith("TEST-ONLY CODE PROFILE (" + TestOnlyProfile.ProfileId, StringComparison.Ordinal) && x.Tone == Tone.Failure);
            }
            finally { repo.Dispose(); try { File.Delete(path); } catch (IOException) { } }
        }
    }

    /// <summary>Batch 11A-C1 O-2: every PDF font carries a ToUnicode map, so "²" and "§" copy and search correctly in any viewer.</summary>
    public sealed class B11AC1_PdfTextLayerTests
    {
        [Fact]
        public void Every_pdf_font_has_a_unicode_map_including_superscripts_and_section_signs()
        {
            var t = Samples.Test;
            var doc = Samples.Builder(t).Footing(t.Rev("F4"));
            Assert.Contains(doc.ToJson(), s => s == '\u00B2' || s == '\u00B3');
            Assert.Contains("\u00A7", doc.ToJson());
            var pdf = Path.Combine(Path.GetTempPath(), "ksd-c1-o2-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                lock (Samples.Gate) PdfReport.Write(doc, pdf);
                using var p = PdfReader.Open(pdf, PdfDocumentOpenMode.Import);
                var fonts = p.Internals.GetAllObjects().OfType<PdfDictionary>()
                    .Where(d => d.Elements.GetName("/Type") == "/Font" && d.Elements.GetName("/Subtype") != "/CIDFontType2").ToList();
                Assert.NotEmpty(fonts);
                Assert.All(fonts, f => Assert.True(f.Elements.ContainsKey("/ToUnicode"), "font without ToUnicode: " + f.Elements.GetName("/BaseFont")));
            }
            finally { try { File.Delete(pdf); } catch (IOException) { } }
        }
    }
}

namespace Ksd.Reporting.Tests
{
    /// <summary>
    /// Batch 11A-C1 PM item 7: the content of the exported report is proven equal to the preview (same revision, design and per-check
    /// formal/computed status and unrounded utilization), not merely accompanied by a warning. When the preview is ahead of the saved
    /// revision, the export provably uses the saved revision.
    /// </summary>
    public sealed class B11AC1_PreviewExportConsistencyTests
    {
        private static string N(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();   // "NotVerified" ≡ "NOT VERIFIED"

        [Fact]
        public void Exported_report_content_equals_the_preview_when_saved_and_uses_the_saved_revision_otherwise()
        {
            var ws = T.Ws(T.F01("F1", 1500));
            ws.Evaluate("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var path = T.TempFile();
            var repo = ProjectRepository.Create(path, ws.Document);
            try
            {
                repo.Save(ws);
                var results = new ResultsViewModel(ws) { Reference = "F1" };
                var preview = results.ReportPreview(repo);
                var rev = ws.Document.Get("F1").Design!.RevisionId!;
                Assert.Equal(rev, repo.LatestRevisions()["F1"]);
                var report = new ReportBuilder(repo).Footing(rev);
                var calcs = R.Calcs(report).GroupBy(c => c.CheckId).ToDictionary(g => g.Key, g => g.First());
                Assert.NotEmpty(results.Checks);
                foreach (var c in results.Checks)
                {
                    Assert.True(calcs.ContainsKey(c.CheckId), "report lacks " + c.CheckId);
                    Assert.Equal(N(c.Formal), N(calcs[c.CheckId].Formal));
                    Assert.Equal(N(c.Computed), N(calcs[c.CheckId].Computed));
                    Assert.Equal(c.UtilizationText, calcs[c.CheckId].Utilization);
                }
                Assert.Contains("L = 2600 mm", preview);
                Assert.Contains("2600", report.ToJson());
                Assert.Contains($"revision {rev}", preview);
                Assert.Contains("(matches this preview)", preview);

                // preview ahead of the saved revision: the export must still be the saved revision, and the difference is real
                ws.Evaluate("F1", 3000, 3000, 600, new BarSpec(16, 150), new BarSpec(16, 150));
                var ahead = new ResultsViewModel(ws) { Reference = "F1" };
                Assert.Contains("WARNING", ahead.ReportPreview(repo));
                Assert.Equal(rev, repo.LatestRevisions()["F1"]);
                var again = new ReportBuilder(repo).Footing(repo.LatestRevisions()["F1"]);
                Assert.Equal(report.ContentHash(), again.ContentHash());
                var differs = ahead.Checks.Any(c => calcs.TryGetValue(c.CheckId, out var k) && k.Utilization != c.UtilizationText);
                Assert.True(differs);
            }
            finally { repo.Dispose(); try { File.Delete(path); } catch (IOException) { } }
        }
    }
}
