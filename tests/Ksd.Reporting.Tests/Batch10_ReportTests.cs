using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Ksd.Reporting.Documents;
using PdfSharp.Pdf.IO;
using Xunit;

namespace Ksd.Reporting.Tests
{
    internal static class R
    {
        public static string S(double? v) => v.HasValue ? v.Value.ToString("R", CultureInfo.InvariantCulture) : "";
        public static IEnumerable<CalcBlock> Calcs(ReportDocument d) => d.AllBlocks().OfType<CalcBlock>();
        public static FigureBlock Fig(ReportDocument d, string id) => d.AllBlocks().OfType<FigureBlock>().First(f => f.Id == id);
        public static string Tmp(string ext) => Path.Combine(Path.GetTempPath(), "ksd-b10-" + Guid.NewGuid().ToString("N") + ext);
        public static string Sha(string path) { using (var h = SHA256.Create()) using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))   /* F-1: the store may hold the file open (Windows) */ return Convert.ToHexString(h.ComputeHash(f)); }
        public static (double MinX, double MaxX, double MinY, double MaxY) Box(PolyShape p)
        {
            var xs = p.Points.Where((_, i) => i % 2 == 0).ToList(); var ys = p.Points.Where((_, i) => i % 2 == 1).ToList();
            return (xs.Min(), xs.Max(), ys.Min(), ys.Max());
        }
    }

    // ------------------------------------------------------------------ content: individual and group generation, consistency
    public sealed class B10_ContentTests
    {
        [Fact]
        public void Individual_report_has_all_15_sections_identification_and_every_stored_check()
        {
            var t = Samples.Test; var rev = t.Rev("F1");
            var doc = Samples.Builder(t).Footing(rev);
            Assert.Equal(Enumerable.Range(1, 15).Select(i => i.ToString(CultureInfo.InvariantCulture)), doc.Sections.Select(s => s.Number));
            Assert.Equal("Materials and geotechnical parameters", doc.Sections[1].Title);
            Assert.Equal("Material quantities", doc.Sections[14].Title);
            var revInfo = t.Repo.Store.GetRevision(rev);
            Assert.Contains(doc.Identification, k => k.Value.Contains(revInfo.ProfileHash));
            Assert.Contains(doc.Identification, k => k.Key == "Input snapshot" && k.Value.Contains(revInfo.SnapshotId));
            Assert.Contains(doc.Identification, k => k.Key == "Engine version" && k.Value == revInfo.EngineVersion);
            Assert.Contains(doc.Identification, k => k.Key == "Calculation revision" && k.Value.StartsWith(rev, StringComparison.Ordinal));
            var stored = t.Repo.Store.GetResults(rev);
            // every stored check is presented: as a calculation, or as a not-applicable paragraph with its reason
            foreach (var r in stored)
                Assert.True(R.Calcs(doc).Any(c => c.CheckId == r.CheckId) || doc.AllBlocks().OfType<Paragraph>().Any(p => p.Text.StartsWith(r.CheckId, StringComparison.Ordinal)), r.CheckId);
            Assert.All(doc.Sections.Skip(6).Take(7), s => Assert.NotEmpty(s.Blocks));
        }

        [Fact]
        public void Report_numbers_equal_stored_values_and_engine_results_exactly()
        {
            var t = Samples.Test;
            foreach (var f in new[] { "F1", "F4", "F5" })
            {
                var rev = t.Rev(f);
                var doc = Samples.Builder(t).Footing(rev);
                var engine = t.Ws.State(f)!.Result!.Summary.Rows.ToDictionary(r => r.CheckId);
                foreach (var r in t.Repo.Store.GetResults(rev))
                {
                    var c = R.Calcs(doc).SingleOrDefault(x => x.CheckId == r.CheckId);
                    if (c == null) continue;
                    Assert.Equal(R.S(r.Utilization), c.Utilization);                  // report = stored (unrounded)
                    Assert.Equal(R.S(engine[r.CheckId].Utilization), c.Utilization);  // stored = engine
                    Assert.Equal(r.Status, c.Formal);
                    Assert.Equal(engine[r.CheckId].GoverningLoadCase ?? "", c.GoverningCase);
                    if (c.Steps.Count > 0)
                    {
                        var u = c.Steps.LastOrDefault(s => s.Symbol == "U");
                        if (u != null && r.Utilization.HasValue) Assert.Equal(r.Utilization!.Value, double.Parse(u.Value, CultureInfo.InvariantCulture));
                    }
                }
            }
        }

        [Fact]
        public void RC04_report_carries_the_stored_eligibility_method_trace()
        {
            // EV-04C-I01 item 11: the report renders the stored RC04 trace (Method B quantities, or the reason for the Method A fallback)
            var t = Samples.Test;
            var doc = Samples.Builder(t).Footing(t.Rev("F1"));
            var rc04 = R.Calcs(doc).Single(c => c.CheckId == "RC04-ONE-WAY-SHEAR");
            Assert.Contains(rc04.Steps, s => s.Symbol == "sigma_face" || s.Symbol == "method_B");
            var asl = rc04.Steps.First(s => s.Symbol == "A_sl,eligible");
            Assert.Contains("Method", asl.Equation);
        }

        [Fact]
        public void Calculations_show_clause_equations_substitution_and_units()
        {
            var t = Samples.Test;
            var doc = Samples.Builder(t).Footing(t.Rev("F1"));
            var rc04 = R.Calcs(doc).Single(c => c.CheckId == "RC04-ONE-WAY-SHEAR");
            Assert.Contains("6.2.2", rc04.Clause);
            Assert.All(rc04.Steps, s => Assert.False(string.IsNullOrWhiteSpace(s.Equation), s.Symbol));
            Assert.Equal("kN", rc04.Steps.Last(s => s.Symbol == "V_Ed").Unit);
            Assert.Equal("mm", rc04.Steps.First(s => s.Symbol == "d").Unit);
            Assert.StartsWith("V_Ed = ", rc04.Demand); Assert.StartsWith("V_Rd,c = ", rc04.Resistance);
            Assert.Contains("V_Ed = ", rc04.Steps.Last(s => s.Symbol == "U").Substitution);   // numerical substitution from stored values
            Assert.NotNull(rc04.Locations); Assert.Equal(4, rc04.Locations!.Rows.Count);           // all locations retained
            var d = rc04.Steps.First(s => s.Symbol == "d");
            Assert.Equal(ReportBuilder.Sig(double.Parse(d.Value, CultureInfo.InvariantCulture)), d.Display);
            Assert.All(R.Calcs(doc), c => Assert.False(string.IsNullOrWhiteSpace(c.Clause), c.CheckId));
        }

        [Fact]
        public void Group_report_lists_governing_member_and_combination_from_the_grouping_result()
        {
            var t = Samples.Test;
            var doc = Samples.Builder(t).Group(t.GroupId);
            var engine = t.Ws.Grouping!.Groups.Single(g => g.Id == t.GroupId).Governing;
            var table = doc.Sections.Single(s => s.Number == "3").Blocks.OfType<TableBlock>().Single();
            Assert.Equal(engine.Count, table.Rows.Count);
            foreach (var g in engine)
            {
                var row = table.Rows.Single(r => r[0] == g.CheckId);
                Assert.Equal(g.MemberRef, row[1]); Assert.Equal(g.LoadCase, row[2]); Assert.Equal(R.S(g.Utilization), row[5]);
                Assert.Equal(row[5], row[6]);   // member's applied group revision gives the same unrounded U
            }
            Assert.Contains(table.Rows, r => r[0] == "GT01-BEARING-SLS" && r[1] == "F3");   // heaviest member governs bearing
            // access to every member's detailed calculation retained
            foreach (var m in new[] { "F1", "F2", "F3" }) Assert.Contains(doc.AllBlocks().OfType<Paragraph>(), p => p.Text.Contains($"individual footing report for {m}, revision {t.Rev(m)}"));
        }

        [Fact]
        public void Project_summary_and_quantity_schedule_reflect_stored_records()
        {
            var t = Samples.Test; var b = Samples.Builder(t);
            var ps = b.ProjectSummary();
            var rows = ps.Sections[1].Blocks.OfType<TableBlock>().Single().Rows;
            Assert.Equal(5, rows.Count);
            Assert.All(rows, r => Assert.Equal("current", r[9]));
            var qs = b.QuantitySchedule();
            var sched = qs.Sections[0].Blocks.OfType<TableBlock>().First();
            Assert.Equal("F1, F2, F3", sched.Rows[0][1]);                // identical grouped designs share one mark
            var total = sched.Rows.Last();
            var expected = new[] { "F1", "F2", "F3", "F4", "F5" }.Sum(f => t.Repo.GetRevisionRecord(t.Rev(f))!.ConcreteM3);
            Assert.Equal(expected.ToString("0.000", CultureInfo.InvariantCulture), total[5]);
        }

        [Fact]
        public void Json_export_round_trips_with_identical_content_hash()
        {
            var t = Samples.Test;
            var doc = Samples.Builder(t).Footing(t.Rev("F4"));
            var back = ReportDocument.FromJson(doc.ToJson());
            Assert.Equal(doc.ContentHash(), back.ContentHash());
            Assert.Contains(back.AllBlocks(), x => x is FigureBlock);
        }
    }

    // ------------------------------------------------------------------ safeguards
    public sealed class B10_SafeguardTests
    {
        [Fact]
        public void Preliminary_watermark_and_test_profile_banner_on_unverified_test_profile_reports()
        {
            var t = Samples.Test; var b = Samples.Builder(t);
            foreach (var doc in new[] { b.Footing(t.Rev("F1")), b.Group(t.GroupId), b.ProjectSummary(), b.QuantitySchedule() })
            {
                Assert.Equal(ReportBuilder.Preliminary, doc.Watermark);
                Assert.Contains(doc.Banners, x => x.Text.StartsWith("TEST-ONLY CODE PROFILE", StringComparison.Ordinal) && x.Tone == Tone.Failure);
            }
            var f1 = b.Footing(t.Rev("F1"));
            Assert.Contains(f1.Banners, x => x.Text.StartsWith("UNVERIFIED CODE PARAMETERS", StringComparison.Ordinal));
            Assert.Contains(f1.Banners, x => x.Text.StartsWith("NOT VERIFIED:", StringComparison.Ordinal));
        }

        [Fact]
        public void Underlying_calculated_failures_are_prominent_under_blocked_production_status()
        {
            var p = Samples.Prod;
            var doc = Samples.Builder(p).Footing(p.Rev("P1"));
            Assert.Equal(ReportBuilder.Preliminary, doc.Watermark);
            Assert.DoesNotContain(doc.Banners, x => x.Text.StartsWith("TEST-ONLY", StringComparison.Ordinal));
            var under = R.Calcs(doc).Where(c => c.UnderlyingFailure).ToList();
            Assert.NotEmpty(under);
            Assert.All(under, c => { Assert.Equal("FAIL", c.Computed); Assert.NotEqual("FAIL", c.Formal); Assert.Equal(Tone.Failure, c.Tone); Assert.Contains("CALCULATED FAIL", c.StatusLabel); });
            Assert.Contains(doc.Banners, x => x.Text.StartsWith("CALCULATED FAILURE", StringComparison.Ordinal) && x.Text.Contains(under[0].CheckId));
            Assert.Contains(doc.Banners, x => x.Text.StartsWith("BLOCKED:", StringComparison.Ordinal));
            Assert.Contains(doc.Sections[13].Blocks.OfType<BannerBlock>(), x => x.Text.Contains("calculation FAILS"));
            Assert.Contains(doc.Sections[13].Blocks.OfType<KeyValueBlock>().SelectMany(k => k.Rows), r => r.Value == "NOT A VERIFIED DESIGN — NOT FOR CONSTRUCTION.");
        }

        [Fact]
        public void Approved_record_of_an_unverified_design_never_produces_an_approved_design_report()
        {
            var t = SampleProject.Production();
            try
            {
                var rev = t.Rev("P1");
                t.Repo.Store.Approve(rev, "eng");   // record-level approval (not a compliance claim)
                var doc = Samples.Builder(t).Footing(rev);
                Assert.Equal(ReportBuilder.Preliminary, doc.Watermark);
                Assert.Contains(doc.Banners, x => x.Text.Contains("RECORD is approved, but the design is NOT VERIFIED"));
            }
            finally { t.Dispose(); }
        }

        [Fact]
        public void Eccentric_punching_is_reported_and_drawn()
        {
            var t = Samples.Test;                                                // R1-T2 (P1): the F4 sample (moment and H) was BLOCKED before
            var doc = Samples.Builder(t).Footing(t.Rev("F4"));
            var rc06 = R.Calcs(doc).Single(c => c.CheckId == "RC06-PUNCHING-FOOTING");
            Assert.NotEqual("BLOCKED", rc06.Formal);
            Assert.Contains(rc06.Steps, s => s.Symbol == "beta(a*)");
            Assert.Contains(R.Fig(doc, "critical-sections").Scene.Shapes, s => s.Tag == "rc06-perimeter");
        }

        [Fact]
        public void Declared_G_k_is_printed_with_its_source_and_split()      // R1-T4
        {
            ReportDocument Doc(double? gk, string? src)
            {
                var f = T.F01("F7", 900); f.ColumnPermanentKN = gk; f.ColumnPermanentSource = src; var ws = T.Ws(f);      // ULS N 1260, γ_G 1.35
                ws.Evaluate("F7", 2400, 2400, 500, new BarSpec(16, 150), new BarSpec(16, 150));
                using var repo = ProjectRepository.Create(T.TempFile(), ws.Document); repo.Save(ws);
                return new ReportBuilder(repo).Footing(ws.Document.Get("F7").Design!.RevisionId!);
            }
            TableBlock? Split(ReportDocument d) => d.AllBlocks().OfType<TableBlock>().SingleOrDefault(t => t.Title.StartsWith("Minimum normal force", StringComparison.Ordinal));
            string Gk(ReportDocument d) => d.AllBlocks().OfType<KeyValueBlock>().SelectMany(b => b.Rows).Single(r => r.Key.Contains("G_k")).Value;

            var ok = Doc(800, "take-down rev A");
            Assert.Contains("800", Gk(ok)); Assert.Contains("take-down rev A", Gk(ok));
            var row = Split(ok)!.Rows.Single(r => r[0] == "ULS");
            Assert.Equal(new[] { "1260.0", "800.0", "180.0", "800.0", "" }, new[] { row[1], row[3], row[4], row[5], row[6] });
            Assert.Contains("not checked against the load combination", Split(ok)!.Note);
            var uplift = Split(Doc(1000, "take-down rev A"))!.Rows.Single(r => r[0] == "ULS");        // N_var = 1260 − 1350 = −90, N_min = 910
            Assert.Equal(new[] { "-90.0", "910.0", "WARNING: N_var < 0" }, new[] { uplift[4], uplift[5], uplift[6] });
            foreach (var none in new[] { Doc(null, null), Doc(800, " ") }) { Assert.Contains("NOT DECLARED", Gk(none)); Assert.Null(Split(none)); }
        }

        [Fact]
        public void Thinner_footing_declaration_is_printed_in_the_schedule_and_the_footing_section()      // R1-T2c
        {
            (string Footing, string Summary) Text(bool on)
            {
                var f = T.F01("F7", 900); if (on) f.ThinnerFooting = new ThinnerFootingDeclaration { Engineer = "engineer A", Reason = "FEM model rev B", DeclaredUtc = new DateTime(2026, 12, 21) };
                var ws = T.Ws(f, T.F01("F8", 900)); foreach (var r in new[] { "F7", "F8" }) ws.Evaluate(r, 2400, 2400, 450, new BarSpec(16, 150), new BarSpec(16, 150));      // overhang/h = 1.0/0.45 = 2.222
                using var repo = ProjectRepository.Create(T.TempFile(), ws.Document); repo.Save(ws); var b = new ReportBuilder(repo);
                string S(ReportDocument d) => string.Join("\n", d.AllBlocks().SelectMany(x => x is KeyValueBlock k ? k.Rows.Select(r => r.Key + " = " + r.Value) : x is TableBlock t ? new[] { t.Title }.Concat(t.Rows.Select(r => string.Join("|", r))) : Array.Empty<string>()));
                return (S(b.Footing(ws.Document.Get("F7").Design!.RevisionId!)), S(b.ProjectSummary()));
            }
            var a = Text(true); const string title = "Allow thinner footing (outside analytical domain)";
            Assert.Contains(title + " = DECLARED by engineer A (2026-12-21). Reason: FEM model rev B.", a.Footing); Assert.Contains("FEM required", a.Footing);
            Assert.Contains("Declarations: " + title, a.Summary); Assert.Contains("F7|2.222|engineer A|2026-12-21|FEM model rev B", a.Summary); Assert.DoesNotContain("F8|2.222", a.Summary);
            var off = Text(false); Assert.DoesNotContain(title, off.Footing); Assert.DoesNotContain(title, off.Summary);
        }

        [Fact]
        public void Stem_declaration_SLS_type_and_unmapped_combinations_are_printed()      // R1-T10
        {
            string All(bool? stem, bool import)
            {
                var ws = T.Ws(T.F01("F7", 900)); ws.Edit(d =>
                {
                    d.Settings.ReactionsIncludeStemWeight = stem;
                    if (import) d.Imports.Add(new ImportProvenance { UnmappedCombinations = { "ENV-X" }, UnmappedAcknowledgedBy = "engineer A", UnmappedAcknowledgedUtc = new DateTime(2026, 12, 19) });
                });
                ws.Evaluate("F7", 2400, 2400, 500, new BarSpec(16, 150), new BarSpec(16, 150));
                using var repo = ProjectRepository.Create(T.TempFile(), ws.Document); repo.Save(ws);
                var doc = new ReportBuilder(repo).Footing(ws.Document.Get("F7").Design!.RevisionId!);
                return string.Join("\n", doc.AllBlocks().SelectMany(b => b is KeyValueBlock k ? k.Rows.Select(r => r.Key + " = " + r.Value) : b is TableBlock t ? t.Rows.Select(r => string.Join("|", r)) : Array.Empty<string>()));
            }
            var a = All(null, true);
            Assert.Contains("NOT DECLARED (open item, CI-10)", a); Assert.Contains("SLS (quasi-permanent)", a);
            Assert.Contains("ENV-X. Acknowledged by engineer A (2026-12-19)", a);
            Assert.Contains("added by KSD", All(false, false));
        }

        [Theory]
        [InlineData(0, 0, 0, 1)]     // closed
        [InlineData(5, 0, 0, 2)]     // two straight lines
        [InlineData(3, 1, 0, 1)]     // open to the +x edge
        [InlineData(4, -1, 1, 1)]    // open to the −x+y corner
        public void Governing_perimeter_shape_is_drawn_inside_the_footing(int type, int fx, int fy, int lines)
        {
            var rec = new RevisionRecord { LMm = 2000, BMm = 2000, SupportCxM = 0.4, SupportCyM = 0.4 };
            var s = Figures.CriticalSections(rec, Array.Empty<(string, double, string)>(), (0.5, 3, "NOT VERIFIED"), "", type, fx, fy);
            var f = R.Box(s.Shapes.OfType<PolyShape>().First(x => x.Tag == "footing")); var p = s.Shapes.OfType<PolyShape>().Where(x => x.Tag == "rc06-perimeter").ToArray();
            Assert.Equal(lines, p.Length);
            foreach (var b in p.Select(x => R.Box(x))) { Assert.True(b.MinX >= f.MinX - 1e-6 && b.MaxX <= f.MaxX + 1e-6 && b.MinY >= f.MinY - 1e-6 && b.MaxY <= f.MaxY + 1e-6); }
            if (type != 0) Assert.All(p, x => Assert.False(x.Closed));
        }

        [Fact]
        public void Unsupported_punching_is_flagged_and_not_drawn_as_a_completed_check()
        {
            // partial base contact (e ≈ 0.6 m > L/6) is still outside the punching scope
            var f6 = T.F01("F6", 900); foreach (var c in f6.Combinations) if (c.Situation == DesignSituation.ULS) c.My = 800;
            var ws = T.Ws(f6); ws.Evaluate("F6", 2400, 2400, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            using var repo = ProjectRepository.Create(T.TempFile(), ws.Document); repo.Save(ws);
            var doc = new ReportBuilder(repo).Footing(ws.Document.Get("F6").Design!.RevisionId!);
            var rc06 = R.Calcs(doc).Single(c => c.CheckId == "RC06-PUNCHING-FOOTING");
            Assert.Equal("BLOCKED", rc06.Formal);
            Assert.Contains(doc.Banners, x => x.Text.StartsWith("UNSUPPORTED ENGINEERING CONDITION", StringComparison.Ordinal) && x.Text.Contains("RC06"));
            var fig = R.Fig(doc, "critical-sections").Scene;
            Assert.DoesNotContain(fig.Shapes, s => s.Tag == "rc06-perimeter");
            Assert.Contains(fig.Shapes.OfType<TextShape>(), s => s.Text.Contains("RC06") && s.Stroke != "#1F2937");
        }
    }

    // ------------------------------------------------------------------ graphics generated from geometry and results
    public sealed class B10_GraphicsTests
    {
        [Fact]
        public void Plan_section_and_critical_section_graphics_match_stored_geometry_and_traces()
        {
            var t = Samples.Test; var rev = t.Rev("F1");
            var doc = Samples.Builder(t).Footing(rev);
            var rec = t.Repo.GetRevisionRecord(rev)!;
            var plan = R.Fig(doc, "plan").Scene;
            var foot = R.Box(plan.Shapes.OfType<PolyShape>().Single(s => s.Tag == "footing"));
            var sup = R.Box(plan.Shapes.OfType<PolyShape>().Single(s => s.Tag == "support"));
            double scale = (foot.MaxX - foot.MinX) / (rec.LMm / 1000);
            Assert.Equal(rec.LMm / rec.BMm, (foot.MaxX - foot.MinX) / (foot.MaxY - foot.MinY), 6);
            Assert.Equal(rec.SupportCxM, (sup.MaxX - sup.MinX) / scale, 6);
            Assert.Equal(rec.BarCountX, plan.Shapes.Count(s => s.Tag == "bar-x"));
            Assert.Equal(rec.BarCountY, plan.Shapes.Count(s => s.Tag == "bar-y"));
            Assert.Contains(plan.Shapes.OfType<TextShape>(), s => s.Text.Contains($"L = {rec.LMm:0} mm"));

            var cs = R.Fig(doc, "critical-sections").Scene;
            var cf = R.Box(cs.Shapes.OfType<PolyShape>().First(s => s.Tag == "footing"));
            double k = (cf.MaxX - cf.MinX) / (rec.LMm / 1000), cx = (cf.MinX + cf.MaxX) / 2;
            var rc04 = R.Calcs(doc).Single(c => c.CheckId == "RC04-ONE-WAY-SHEAR");
            var xcr = double.Parse(rc04.Steps.First(s => s.Symbol == "x_cr").Value, CultureInfo.InvariantCulture);
            // the governing RC04 section may lie in either direction (EV-04 C changed the governing direction of this sample): an x-section is a
            // vertical line at |x − x_c| = x_cr, a y-section a horizontal line at |y − y_c| = y_cr
            double cyc = (cf.MinY + cf.MaxY) / 2;
            Assert.Contains(cs.Shapes.OfType<LineShape>().Where(s => s.Tag == "rc04-section"), l =>
                (Math.Abs(Math.Abs(l.X1 - cx) / k - Math.Abs(xcr)) < 1e-6 && Math.Abs(l.X1 - l.X2) < 1e-9)
                || (Math.Abs(Math.Abs(l.Y1 - cyc) / k - Math.Abs(xcr)) < 1e-6 && Math.Abs(l.Y1 - l.Y2) < 1e-9));
            var rc06 = R.Calcs(doc).Single(c => c.CheckId == "RC06-PUNCHING-FOOTING");
            var a = double.Parse(rc06.Steps.First(s => s.Symbol == "a*").Value, CultureInfo.InvariantCulture);
            var per = R.Box(cs.Shapes.OfType<PolyShape>().Single(s => s.Tag == "rc06-perimeter"));
            Assert.Equal(rec.SupportCxM + 2 * a, (per.MaxX - per.MinX) / k, 3);

            var sec = R.Fig(doc, "sections").Scene;
            Assert.Contains(sec.Shapes.OfType<TextShape>(), s => s.Tag == "dim-cover" && s.Text.Contains(rec.CoverMm.ToString("0", CultureInfo.InvariantCulture)));
            Assert.Contains(sec.Shapes.OfType<TextShape>(), s => s.Tag == "dim-d");
        }

        [Fact]
        public void Pressure_figure_uses_the_stored_contact_solution_and_svg_carries_tags()
        {
            var t = Samples.Test; var rev = t.Rev("F4");
            var doc = Samples.Builder(t).Footing(rev);
            var rec = t.Repo.GetRevisionRecord(rev)!;
            var fig = doc.AllBlocks().OfType<FigureBlock>().First(f => f.Id.StartsWith("pressure-", StringComparison.Ordinal));
            var load = rec.Loads.Single(l => "pressure-" + l.CombinationId == fig.Id);
            Assert.Contains(fig.Scene.Shapes, s => s.Tag == "contact-polygon");
            Assert.Contains(fig.Scene.Shapes.OfType<TextShape>(), s => s.Text.Contains(load.MaxPressureKPa!.Value.ToString("0.0", CultureInfo.InvariantCulture)));
            var svg = SceneRenderer.ToSvg(fig.Scene);
            Assert.Contains("data-tag=\"contact-polygon\"", svg);
            Assert.StartsWith("<svg", svg);
        }

        [Fact]
        public void Layout_places_every_footing_at_its_stored_coordinates()
        {
            var t = Samples.Test;
            var fig = R.Fig(Samples.Builder(t).ProjectSummary(), "layout").Scene;
            var boxes = new[] { "F1", "F2", "F3" }.Select(f => R.Box(fig.Shapes.OfType<PolyShape>().Single(s => s.Tag == "layout-footing:" + f))).ToList();
            // EV-04C-I01: the scale is taken from F1's stored plan length (the sized plan depends on the RC04 eligibility method)
            double k = (boxes[0].MaxX - boxes[0].MinX) / (t.Repo.GetRevisionRecord(t.Rev("F1"))!.LMm / 1000);
            Assert.Equal(6.0, ((boxes[1].MinX + boxes[1].MaxX) - (boxes[0].MinX + boxes[0].MaxX)) / 2 / k, 6);
            Assert.Equal(12.0, ((boxes[2].MinX + boxes[2].MaxX) - (boxes[0].MinX + boxes[0].MaxX)) / 2 / k, 6);
        }
    }

    // ------------------------------------------------------------------ Word and PDF rendering
    public sealed class B10_RenderingTests
    {
        [Fact]
        public void Docx_and_pdf_are_valid_with_header_footer_watermark_repeated_headers_and_figures()
        {
            var t = Samples.Test;
            var doc = Samples.Builder(t).Footing(t.Rev("F1"));
            string pdf = R.Tmp(".pdf"), docx = R.Tmp(".docx");
            try
            {
                lock (Samples.Gate) { PdfReport.Write(doc, pdf); DocxReport.Write(doc, docx); }
                using (var p = PdfReader.Open(pdf, PdfDocumentOpenMode.Import))
                {
                    Assert.True(p.PageCount >= 5);
                    Assert.Contains(doc.ContentHash(), p.Info.Keywords);
                    Assert.Contains(ReportBuilder.Preliminary, p.Info.Keywords);
                }
                using (var w = WordprocessingDocument.Open(docx, false))
                {
                    var main = w.MainDocumentPart!;
                    var header = main.HeaderParts.Single().Header!.OuterXml;
                    Assert.Contains("KINSTRUCT", header); Assert.Contains("PowerPlusWaterMarkObject", header); Assert.Contains(ReportBuilder.Preliminary, header);
                    var footer = main.FooterParts.Single().Footer!.OuterXml;
                    Assert.Contains(" PAGE ", footer); Assert.Contains(" NUMPAGES ", footer); Assert.Contains(doc.ReportRevision, footer);
                    var body = main.Document.Body!;
                    Assert.True(body.Descendants<TableHeader>().Count() > 5);
                    Assert.Equal(doc.AllBlocks().OfType<FigureBlock>().Count(), main.ImageParts.Count());
                    var size = body.Elements<SectionProperties>().Single().GetFirstChild<PageSize>()!;
                    Assert.Equal(11906U, size.Width!.Value); Assert.Equal(16838U, size.Height!.Value);   // A4
                    Assert.Contains("RC04-ONE-WAY-SHEAR", body.InnerText);
                }
            }
            finally { File.Delete(pdf); File.Delete(docx); }
        }

        [Fact]
        public void Long_tables_break_across_pages_with_repeated_headers()
        {
            var t = Samples.Test;
            var doc = Samples.Builder(t).Footing(t.Rev("F5"));
            var combos = doc.Sections[3].Blocks.OfType<TableBlock>().First();
            Assert.Equal(60, combos.Rows.Count);
            var bigLocations = R.Calcs(doc).Select(c => c.Locations).Where(l => l != null).Max(l => l!.Rows.Count);
            Assert.True(bigLocations >= 59 * 4);
            string pdf = R.Tmp(".pdf"), docx = R.Tmp(".docx");
            try
            {
                lock (Samples.Gate) { PdfReport.Write(doc, pdf); DocxReport.Write(doc, docx); }
                using (var p = PdfReader.Open(pdf, PdfDocumentOpenMode.Import)) Assert.True(p.PageCount > 25);
                // the MigraDoc model marks header rows for repetition on every page
                var model = PdfReport.Build(doc, Path.GetTempPath());
                var tables = model.Sections[0].Elements.OfType<MigraDoc.DocumentObjectModel.Tables.Table>().ToList();
                Assert.All(tables.Where(x => x.Rows.Count > 40), x => Assert.True(x.Rows[0].HeadingFormat));
                using (var w = WordprocessingDocument.Open(docx, false))
                    Assert.All(w.MainDocumentPart!.Document.Body!.Elements<Table>().Where(x => x.Elements<TableRow>().Count() > 40),
                        x => Assert.NotNull(x.Elements<TableRow>().First().TableRowProperties?.GetFirstChild<TableHeader>()));
            }
            finally { File.Delete(pdf); File.Delete(docx); }
        }

        [Fact]
        public void Figures_render_to_vector_pdf_png_and_svg()
        {
            var t = Samples.Test;
            var scene = R.Fig(Samples.Builder(t).Footing(t.Rev("F1")), "plan").Scene;
            var png = SceneRenderer.ToPng(scene, 4);
            Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png.Take(4));
            var pdf = R.Tmp(".pdf");
            try
            {
                lock (Samples.Gate) SceneRenderer.ToPdf(scene, pdf);
                using (var p = PdfReader.Open(pdf, PdfDocumentOpenMode.Import)) Assert.Equal(scene.Width, p.Pages[0].Width.Millimeter, 1);
            }
            finally { File.Delete(pdf); }
        }
    }

    // ------------------------------------------------------------------ historical integrity, missing data, Save / Save As
    public sealed class B10_HistoryTests
    {
        [Fact]
        public void Historical_revision_reports_are_unchanged_after_redesign_and_resave()
        {
            var t = SampleProject.Production();
            try
            {
                var oldRev = t.Rev("P1");
                var before = Samples.Builder(t).Footing(oldRev).ContentHash();
                t.Ws.Evaluate("P1", 2800, 2800, 550, new BarSpec(16, 150), new BarSpec(16, 150));
                t.Repo.Save(t.Ws);
                var newRev = t.Rev("P1");
                Assert.NotEqual(oldRev, newRev);
                Assert.Equal(before, Samples.Builder(t).Footing(oldRev).ContentHash());       // stored, not recalculated
                Assert.NotEqual(before, Samples.Builder(t).Footing(newRev).ContentHash());
                Assert.Equal(2400, t.Repo.GetRevisionRecord(oldRev)!.LMm);
                Assert.Equal(newRev, t.Repo.LatestRevisions()["P1"]);
            }
            finally { t.Dispose(); }
        }

        [Fact]
        public void Recalculation_differences_are_reported_without_replacing_the_stored_record()
        {
            var t = Samples.Test; var rev = t.Rev("F1");
            var stored = t.Repo.GetRevisionRecord(rev)!;
            var now = t.Ws.State("F1")!.Result!.Summary;
            Assert.Empty(ProjectWorkspace.CompareWithStored(now, stored));
            var altered = ProjectJson.Deserialize<RevisionRecord>(ProjectJson.Serialize(stored));
            altered.Rows[0].Utilization = (altered.Rows[0].Utilization ?? 0) + 1e-12;
            var diff = ProjectWorkspace.CompareWithStored(now, altered);
            Assert.Single(diff);
            Assert.Contains(altered.Rows[0].CheckId, diff[0]);
        }

        [Fact]
        public void Revision_without_stored_record_reports_missing_data_and_still_renders()
        {
            var t = Samples.Test;
            var b = Samples.Builder(t); b.RecordSource = _ => null;   // as for a revision saved before Batch 10
            var doc = b.Footing(t.Rev("F1"));
            Assert.Equal(ReportBuilder.Preliminary, doc.Watermark);
            Assert.Contains(doc.Banners, x => x.Text.StartsWith("Revision saved before Batch 10", StringComparison.Ordinal));
            Assert.DoesNotContain(doc.AllBlocks(), x => x is FigureBlock f && f.Id != "critical-sections");
            Assert.Contains(doc.Sections[4].Blocks.OfType<Paragraph>(), p => p.Text.Contains("not stored"));
            Assert.Contains(doc.Sections[14].Blocks.OfType<Paragraph>(), p => p.Text.Contains("not stored"));
            Assert.NotEmpty(R.Calcs(doc));                                                    // stored checks still reported
            var pdf = R.Tmp(".pdf"); var docx = R.Tmp(".docx");
            try { lock (Samples.Gate) { PdfReport.Write(doc, pdf); DocxReport.Write(doc, docx); } Assert.True(new FileInfo(pdf).Length > 0 && new FileInfo(docx).Length > 0); }
            finally { File.Delete(pdf); File.Delete(docx); }
            Assert.Throws<KeyNotFoundException>(() => Samples.Builder(t).Group("G99"));
            var p = SampleProject.Production();
            try { Assert.Throws<InvalidOperationException>(() => Samples.Builder(p).Group("G01")); } finally { p.Dispose(); }
        }

        [Fact]
        public void Save_as_copies_all_revisions_and_leaves_the_original_unchanged()
        {
            var t = SampleProject.Production();
            var copy = R.Tmp(".ksdproj");
            try
            {
                var rev = t.Rev("P1");
                var shaBefore = R.Sha(t.Path);
                var hash = Samples.Builder(t).Footing(rev).ContentHash();
                using (var c = t.Repo.SaveAs(copy))
                {
                    Assert.Equal(t.Repo.History().Select(h => h.RevisionId), c.History().Select(h => h.RevisionId));
                    Assert.Equal(hash, new ReportBuilder(c) { Clock = () => new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc) }.Footing(rev).ContentHash());
                }
                Assert.Equal(shaBefore, R.Sha(t.Path));
                Assert.Throws<InvalidOperationException>(() => t.Repo.SaveAs(copy));   // never overwrites
                // normal Save after Save As keeps working on the original
                t.Ws.Evaluate("P1", 2500, 2500, 450, new BarSpec(12, 200), new BarSpec(12, 200));
                var rep = t.Repo.Save(t.Ws);
                Assert.Single(rep.NewRevisions);
                Assert.Equal("Draft", t.Repo.History().Single(h => h.RevisionId == rev).Status);
            }
            finally { t.Dispose(); File.Delete(copy); }
        }
    }
}

namespace Ksd.Reporting.Tests
{
    public sealed class B10_ExportSetTests
    {
        [Fact]
        public void Project_report_set_exports_every_footing_group_summary_and_schedule()
        {
            var t = Samples.Test;
            var dir = Path.Combine(Path.GetTempPath(), "ksd-b10-set-" + Guid.NewGuid().ToString("N"));
            try
            {
                IReadOnlyList<string> files;
                lock (Samples.Gate) files = ProjectReportSet.ExportAll(t.Repo, dir);
                foreach (var f in new[] { "F1", "F2", "F3", "F4", "F5" }) Assert.Contains(files, x => Path.GetFileName(x).StartsWith($"footing-{f}-", StringComparison.Ordinal) && x.EndsWith(".pdf", StringComparison.Ordinal));
                Assert.Contains(files, x => Path.GetFileName(x) == $"group-{t.GroupId}.docx");
                Assert.Contains(files, x => Path.GetFileName(x) == "project-summary.pdf");
                Assert.Contains(files, x => Path.GetFileName(x) == "quantity-schedule.json");
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
