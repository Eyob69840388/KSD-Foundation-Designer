using System;
using System.IO;
using System.Linq;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Ksd.Domain.CodeProfiles;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Ksd.Reporting.Documents;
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
