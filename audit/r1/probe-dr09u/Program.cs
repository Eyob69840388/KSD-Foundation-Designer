// DR-09: walks through docs/dev/Trial-1/TRIAL-GUIDE.md with the view models (no window): import, G_k, design all, save, reopen, export. Args: out, snapshot, export folder.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Ksd.Reporting.Documents;

sealed class Ui : IUserInteraction { public string? OpenFile(string t, string f) => null; public string? SaveFile(string t, string f, string d) => null; public bool Confirm(string m) => true; public void Inform(string m) { } }
static class P
{
    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var o = new List<string>();
        foreach (var prof in new[] { TestOnlyProfile.ProfileId, "ETH-EC-2015" }) foreach (bool gk in prof == TestOnlyProfile.ProfileId ? new[] { true, false } : new[] { true })
        {
            var d = new ProjectDocument(); d.Info.Name = "Trial walk-through"; d.Settings.CodeProfileId = prof; d.Settings.ReactionsIncludeStemWeight = true;
            d.Settings.Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, AllowableSource = "guide", UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = .4 };
            d.Settings.Detailing = new DetailingInput { AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10, BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = .3, CrackWidthLimitProvenance = "guide", CrackLoadDuration = CrackLoadDuration.LongTerm, CharacteristicTensileStrength5MPa = 2.0, TensileStrengthJustification = "C30/37", TensileStrengthProvenance = "guide", LapsPresent = false };
            d.Settings.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "guide" };
            var ws = new ProjectWorkspace(d, new ProductionProfileProvider(allowTestOnly: true)); var vm = new ImportViewModel(ws, new Ui()); vm.LoadText(File.ReadAllText(a[1])); var s = vm.Session!;
            foreach (var p in s.Supports) p.Selected = true; s.ProposeColumnFootings();
            foreach (var c in s.Combinations.Where(c => c.Name != "RSA-X")) { c.Include = true; c.ConfirmedBy = "owner"; c.Situation = c.Name == "SLS1" ? DesignSituation.SLS : DesignSituation.ULS; if (c.Name == "SLS1") c.SlsType = SlsCombinationType.QuasiPermanent; else c.PermanentFactor = 1.35; }
            s.SupportToFoundingPlaneM = 1.5; foreach (var f in s.Definitions) { f.SupportCxM = .4; f.SupportCyM = .4; }
            int before = s.Validate().Count; bool refused = vm.Apply() == null; s.UnmappedAcknowledgedBy = "owner"; var left = s.Validate(); var ok = vm.Apply();
            var list = new FoundationListViewModel(ws); if (gk) foreach (var f in ws.Document.Foundations.ToArray()) list.DeclarePermanentLoad(f.Ref, 1000, "load take-down rev A");
            var t0 = DateTime.UtcNow; new SizingViewModel(ws).RunAsync(ws.Document.Foundations.Select(f => f.Ref).ToArray(), CancellationToken.None).GetAwaiter().GetResult(); double sec = (DateTime.UtcNow - t0).TotalSeconds;
            var dir = Path.Combine(a[2], prof + (gk ? "" : "-noGk")); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir); var path = Path.Combine(dir, "trial.ksdproj");
            using (var r = ProjectRepository.Create(path, ws.Document)) r.Save(ws); IReadOnlyList<string> files; ProjectDocument back; using (var r = ProjectRepository.Open(path, out back)) files = ProjectReportSet.ExportAll(r, Path.Combine(dir, "reports"));
            var docx = files.Where(f => f.EndsWith(".docx")).ToArray(); string Text(string f) { using var z = ZipFile.OpenRead(f); return string.Join(" ", z.Entries.Where(e => e.FullName.StartsWith("word/") && e.FullName.EndsWith(".xml")).Select(e => { using var sr = new StreamReader(e.Open()); return Regex.Replace(sr.ReadToEnd(), "<[^>]+>", ""); })); }
            int stamped = docx.Count(f => Text(f).Contains("NOT FOR CONSTRUCTION")); int confirmed = docx.Count(f => Regex.IsMatch(Text(f), "CES (149|160)?[^.]{0,30}confirmed", RegexOptions.IgnoreCase) && !Regex.IsMatch(Text(f), "not confirmed", RegexOptions.IgnoreCase)); var pdf = files.Where(f => f.EndsWith(".pdf")).ToArray();
            o.Add($"## {prof}, G_k {(gk ? "declared (1000 kN)" : "not declared")}\n\n- Import without the acknowledgement: {before} message(s), refused: {refused}. With it: {left.Count} message(s), imported: {string.Join(", ", ok?.Footings ?? Array.Empty<string>())}.\n- Sizing of {ws.Document.Foundations.Count} footings: {sec:0.0} s. Saved, reopened, {files.Count} files exported ({docx.Length} DOCX, {pdf.Length} PDF, smallest PDF {(pdf.Length == 0 ? 0 : pdf.Min(f => new FileInfo(f).Length) / 1024)} KB). NOT FOR CONSTRUCTION in {stamped}/{docx.Length} DOCX. DOCX claiming CES confirmation: {confirmed}.\n\n| Footing | Design | Verdict | FAIL | BLOCKED | NOT VERIFIED | PASS | Overhang/h |\n|---|---|---|---|---|---|---|---|\n" + string.Join("\n", ws.Document.Foundations.Select(f => { var st = ws.State(f.Ref)!.Result; var g = f.Design!; string L(CheckStatus q) => st == null ? "-" : string.Join(" ", st.Summary.Rows.Where(x => x.Status == q).Select(x => x.CheckId.Split('-')[0] + "-" + x.CheckId.Split('-')[1])); return $"| {f.Ref} | {g.LMm:0} × {g.BMm:0} × {g.ThicknessMm:0}, {g.BarsX} / {g.BarsY} | {st?.Summary.Verdict} final {st?.Summary.FinalPass} | {L(CheckStatus.Fail)} | {L(CheckStatus.Blocked)} | {L(CheckStatus.NotVerified)} | {L(CheckStatus.Pass)} | {st?.Domain.OverhangRatio:0.00} |"; })));
        }
        var t = "# Walk-through of the trial guide without the window (DR-09)\n\nSample snapshot of the trial package, three supports.\n\n" + string.Join("\n\n", o) + "\n"; File.WriteAllText(a[0], t); Console.OutputEncoding = System.Text.Encoding.UTF8; Console.WriteLine(t); return 0;
    }
}
