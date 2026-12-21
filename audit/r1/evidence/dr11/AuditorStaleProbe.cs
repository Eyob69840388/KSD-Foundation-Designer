// KSD-FD-AUDITOR, DR-11 probe for AUD-R1-031 (not part of the product; copied into a local clone of
// tests/Ksd.Reporting.Tests to run). NOT FOR CONSTRUCTION.
//
// Oracle: for every situation the expected stale set is written down by hand from the rule
// "inputs that affect the engine (load, settings, sizing, detailing, profile) changed after the stored design,
// plan position and notes excluded", and cross-checked against the application's own ProjectWorkspace.IsStale.
// The exported files are read with tools independent of DEV's test: pdftotext for PDF, the raw JSON text,
// and the DOCX body text. Every situation goes through save -> close -> reopen -> export, as a user would.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using Ksd.Engineering.Concrete;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Ksd.Reporting.Documents;
using Xunit;
using Xunit.Abstractions;

namespace Ksd.Reporting.Tests
{
    public sealed class AuditorStaleProbe
    {
        private readonly ITestOutputHelper _out;
        public AuditorStaleProbe(ITestOutputHelper o) { _out = o; }

        private const string StaleLabel = "STALE - inputs changed";
        private const string StaleCurrency = "SUPERSEDED (STALE): inputs changed after this revision";
        private static readonly BarSpec Bars = new BarSpec(16, 150);
        private static string Tight(string s) => Regex.Replace(s, @"\s+", "");

        private static string ReadFile(string f)
        {
            switch (Path.GetExtension(f))
            {
                case ".docx": using (var w = WordprocessingDocument.Open(f, false)) return w.MainDocumentPart!.Document.Body!.InnerText;
                case ".json": return Regex.Unescape(File.ReadAllText(f));
                default:
                    var p = Process.Start(new ProcessStartInfo("pdftotext", $"\"{f}\" -") { RedirectStandardOutput = true, UseShellExecute = false })!;
                    var s = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return s;
            }
        }

        /// <summary>The last cell (currency) of the summary table row of a footing.</summary>
        private static string SummaryStatus(string file, string r)
        {
            switch (System.IO.Path.GetExtension(file))
            {
                case ".json":
                    string? found = null;
                    void Walk(System.Text.Json.JsonElement e)
                    {
                        if (e.ValueKind == System.Text.Json.JsonValueKind.Object) foreach (var p in e.EnumerateObject()) Walk(p.Value);
                        else if (e.ValueKind == System.Text.Json.JsonValueKind.Array)
                        {
                            var items = e.EnumerateArray().ToList();
                            if (items.Count == 10 && items.All(i => i.ValueKind == System.Text.Json.JsonValueKind.String) && items[0].GetString() == r && items[1].GetString() == "F01") found = items[9].GetString();
                            else foreach (var x in items) Walk(x);
                        }
                    }
                    using (var j = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file))) Walk(j.RootElement);
                    return found ?? "(row missing)";
                case ".pdf":
                    var p = Process.Start(new ProcessStartInfo("pdftotext", $"-layout \"{file}\" -") { RedirectStandardOutput = true, UseShellExecute = false })!;
                    var lines = p.StandardOutput.ReadToEnd().Split('\n'); p.WaitForExit();
                    var i = Array.FindIndex(lines, l => Regex.IsMatch(l, "^" + r + @"\s+F01\s"));
                    if (i < 0) return "(row missing)";
                    var tail = lines[i].TrimEnd(); return tail.EndsWith("current", StringComparison.Ordinal) ? "current" : tail.EndsWith("SUPERSEDED", StringComparison.Ordinal) && lines.Skip(i + 1).Take(8).TakeWhile(l => !Regex.IsMatch(l, @"^F\d\s")).Any(l => l.Contains("(STALE)")) ? "SUPERSEDED (STALE)" : tail;
                default:
                    using (var w = WordprocessingDocument.Open(file, false))
                        foreach (var row in w.MainDocumentPart!.Document.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.TableRow>())
                        {
                            var cells = row.Elements<DocumentFormat.OpenXml.Wordprocessing.TableCell>().Select(c => c.InnerText).ToList();
                            if (cells.Count == 10 && cells[0] == r && cells[1] == "F01") return cells[9];
                        }
                    return "(row missing)";
            }
        }

        private sealed class Session : IDisposable
        {
            public readonly string Path = T.TempFile();
            public ProjectWorkspace Ws; public ProjectRepository Repo;
            public Session()
            {
                Ws = T.Ws(T.F01("F1", 900), T.F01("F2", 900, 6), T.F01("F3", 900, 12), T.F01("F4", 700, 18));
                foreach (var r in new[] { "F1", "F2", "F3", "F4" }) Design(r);
                Repo = ProjectRepository.Create(Path, Ws.Document); Repo.Save(Ws);
            }
            public void Design(string r) => Ws.Evaluate(r, 2400, 2400, 500, Bars, Bars);
            /// <summary>Save, close, reopen the file in a new workspace (as after restarting the application).</summary>
            public void SaveReopen()
            {
                Repo.Save(Ws); Repo.Dispose();
                Repo = ProjectRepository.Open(Path, out var doc); Ws = new ProjectWorkspace(doc, new TestProfiles());
            }
            public void Dispose() { Repo.Dispose(); try { File.Delete(Path); } catch (IOException) { } }
        }

        /// <summary>Exports and checks every format. stale: footings that must be STALE; gone: footings removed from the project.</summary>
        private int Check(Session s, string name, string[] stale, string[]? gone = null, string? profileHash = "ws")
        {
            gone ??= Array.Empty<string>(); int fails = 0;
            void Expect(bool ok, string what) { if (!ok) { fails++; _out.WriteLine($"  FAIL {name}: {what}"); } }
            var present = s.Ws.Document.Foundations.Select(f => f.Ref).ToList();
            // cross-check the hand oracle against the application
            var app = present.Where(r => s.Ws.IsStale(s.Ws.Document.Get(r))).ToArray();
            Expect(app.SequenceEqual(stale), $"application stale [{string.Join(",", app)}] vs oracle [{string.Join(",", stale)}]");
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ksd-dr11-" + Guid.NewGuid().ToString("N"));
            var files = ProjectReportSet.ExportAll(s.Repo, dir, profileHash == "ws" ? s.Ws.Profile.Hash : profileHash);
            foreach (var ext in new[] { ".docx", ".pdf", ".json" })
            {
                string Text(string start) => Tight(ReadFile(files.Single(f => System.IO.Path.GetFileName(f).StartsWith(start, StringComparison.Ordinal) && f.EndsWith(ext, StringComparison.Ordinal))));
                var sum = Text("project-summary"); var sch = Text("quantity-schedule");
                foreach (var r in present)
                {
                    bool st = stale.Contains(r); var fr = Text("footing-" + r + "-");
                    Expect(st == fr.Contains(Tight(StaleLabel)), $"{ext} footing {r} stale label {(st ? "missing" : "present")}");
                    Expect(st == fr.Contains(Tight("STALE DESIGN: " + r + ".")), $"{ext} footing {r} banner");
                }
                // status cell of each footing row of the summary, read per format
                var sumFile = files.Single(x => System.IO.Path.GetFileName(x) == "project-summary" + ext);
                foreach (var r in present)
                {
                    string cell = SummaryStatus(sumFile, r);
                    bool st = stale.Contains(r);
                    Expect(st ? cell.StartsWith("SUPERSEDED", StringComparison.Ordinal) && cell.Contains("STALE") : cell == "current", $"{ext} summary row {r} status '{cell}'");
                }
                foreach (var t in new[] { ("summary", sum), ("schedule", sch) })
                {
                    bool banner = t.Item2.Contains(Tight("STALE DESIGN: " + string.Join(", ", stale) + "."));
                    Expect(stale.Length == 0 ? !t.Item2.Contains("STALEDESIGN") : banner, $"{ext} {t.Item1} banner");
                    foreach (var r in stale) Expect(t.Item2.Contains(r), $"{ext} {t.Item1} names {r}");
                }
                foreach (var g in gone)
                {
                    var fr = Text("footing-" + g + "-");
                    Expect(fr.Contains(Tight("SUPERSEDED: the foundation is no longer in the project")), $"{ext} removed {g} not marked");
                    Expect(!sum.Contains(g + "F01"), $"{ext} removed {g} still in summary table");
                }
            }
            Directory.Delete(dir, true);
            _out.WriteLine($"{name}: stale=[{string.Join(",", stale)}] gone=[{string.Join(",", gone)}] -> {(fails == 0 ? "PASS" : fails + " FAIL")}");
            return fails;
        }

        [Fact]
        public void Eleven_situations_save_reopen_export()
        {
            int f = 0; using var s = new Session();
            var all = new[] { "F1", "F2", "F3", "F4" }; var none = Array.Empty<string>();
            s.SaveReopen(); f += Check(s, "S01 designed, saved, reopened", none);
            s.Ws.Edit(d => d.Get("F2").Combinations[1].Fz *= 1.05); s.SaveReopen(); f += Check(s, "S02 F2 ULS load +5%", new[] { "F2" });
            s.Ws.Edit(d => d.Settings.Geotechnical!.AllowablePressureKPa = 100); s.SaveReopen(); f += Check(s, "S03 allowable pressure 250->100", all);
            s.Ws.Edit(d => d.Settings.Geotechnical!.AllowablePressureKPa = 250); s.SaveReopen(); f += Check(s, "S04 pressure back to 250 (F2 load still changed)", new[] { "F2" });
            s.Design("F2"); s.SaveReopen(); f += Check(s, "S05 F2 designed again", none);
            s.Ws.Edit(d => { d.Get("F1").X += 3; d.Get("F1").Notes = "moved"; d.Get("F1").RotationDeg = 10; }); s.SaveReopen(); f += Check(s, "S06 F1 moved/rotated/note only", none);
            s.Ws.Edit(d => d.Sizing.PlanIncrementMm = 50); s.SaveReopen(); f += Check(s, "S07 sizing preference changed", all);
            foreach (var r in all) s.Design(r);
            s.SaveReopen(); f += Check(s, "S08 all designed again", none);
            s.Ws.Edit(d => d.Settings.Detailing!.MinCoverDurabilityMm = 35); s.SaveReopen(); f += Check(s, "S09 detailing cover changed", all);
            foreach (var r in all) s.Design(r);
            s.Ws.Edit(d => d.Get("F4").SupportCxM = 0.5); s.SaveReopen(); f += Check(s, "S10 F4 column size changed", new[] { "F4" });
            s.Design("F4"); s.Ws.Edit(d => d.Foundations.Remove(d.Get("F3"))); s.SaveReopen(); f += Check(s, "S11 F3 removed, F4 redesigned", none, new[] { "F3" });
            // profile: export with another profile hash (application profile changed)
            f += CheckProfile(s);
            Assert.Equal(0, f);
        }

        private int CheckProfile(Session s)
        {
            var b = new ReportBuilder(s.Repo) { CurrentProfileHash = "another profile" };
            var rows = b.ProjectSummary().Sections[1].Blocks.OfType<TableBlock>().First().Rows.Where(r => r[0].StartsWith("F", StringComparison.Ordinal)).ToList();
            int bad = rows.Count(r => r[9] != StaleCurrency); var dflt = new ReportBuilder(s.Repo).ProjectSummary().Sections[1].Blocks.OfType<TableBlock>().First().Rows.Count(r => r[9] != "current" && r[0].StartsWith("F", StringComparison.Ordinal));
            _out.WriteLine($"S12 other profile: {rows.Count - bad}/{rows.Count} stale; default exporter (no profile hash) non-current rows {dflt} -> {(bad + dflt == 0 ? "PASS" : "FAIL")}");
            return bad + dflt;
        }

        [Fact]
        public void Approved_design_loses_its_approval_effect_when_stale_and_older_revision_is_unchanged()
        {
            using var s = new Session();
            var badge = s.Ws.Badge(s.Ws.Document.Get("F1"));
            _out.WriteLine("F1 badge before: " + badge.Label);
            var oldRev = s.Ws.Document.Get("F1").Design!.RevisionId!; var b = new ReportBuilder(s.Repo);
            var before = b.Footing(oldRev);
            s.Ws.Edit(d => d.Get("F1").Combinations[1].Fz *= 1.05); s.SaveReopen();
            var stale = new ReportBuilder(s.Repo).Footing(oldRev);
            Assert.Equal(ReportBuilder.Preliminary, stale.Watermark);
            Assert.Contains(stale.Banners, x => x.Text.StartsWith("STALE DESIGN: F1.", StringComparison.Ordinal));
            s.Design("F1"); s.SaveReopen();
            var hist = new ReportBuilder(s.Repo).Footing(oldRev);
            Assert.DoesNotContain(hist.Banners, x => x.Text.Contains("STALE"));
            Assert.Equal(before.Watermark, hist.Watermark);
            _out.WriteLine("older revision after redesign: no stale banner, watermark as before -> PASS");
        }
    }
}
