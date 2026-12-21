// DR-10, T2c: thinner-footing declaration through import, sizing, saving, reopening, migration, withdrawal and reports. Args: out, snapshot, folder.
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
sealed class FootingRowText { readonly string _t; public FootingRowText(string t) { _t = t; } public int Count(string w) => Regex.Matches(_t, w == "current" ? "\\(Draft\\)\\s*current" : w).Count; }
static class P
{
    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var o = new List<string>();

        {
            var d = new ProjectDocument(); d.Info.Name = "Trial walk-through"; d.Settings.CodeProfileId = TestOnlyProfile.ProfileId; d.Settings.ReactionsIncludeStemWeight = true;
            d.Settings.Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, AllowableSource = "guide", UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = .4 };
            d.Settings.Detailing = new DetailingInput { AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10, BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = .3, CrackWidthLimitProvenance = "guide", CrackLoadDuration = CrackLoadDuration.LongTerm, CharacteristicTensileStrength5MPa = 2.0, TensileStrengthJustification = "C30/37", TensileStrengthProvenance = "guide", LapsPresent = false };
            d.Settings.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "guide" };
            var ws = new ProjectWorkspace(d, new ProductionProfileProvider(allowTestOnly: true)); var vm = new ImportViewModel(ws, new Ui()); vm.LoadText(File.ReadAllText(a[1])); var s = vm.Session!;
            foreach (var p in s.Supports) p.Selected = true; s.ProposeColumnFootings();
            foreach (var c in s.Combinations.Where(c => c.Name != "RSA-X")) { c.Include = true; c.ConfirmedBy = "owner"; c.Situation = c.Name == "SLS1" ? DesignSituation.SLS : DesignSituation.ULS; if (c.Name == "SLS1") c.SlsType = SlsCombinationType.QuasiPermanent; else c.PermanentFactor = 1.35; }
            s.SupportToFoundingPlaneM = 1.5; foreach (var f in s.Definitions) { f.SupportCxM = .4; f.SupportCyM = .4; }
            int before = s.Validate().Count; bool refused = vm.Apply() == null; s.UnmappedAcknowledgedBy = "owner"; var left = s.Validate(); var ok = vm.Apply();
            var list = new FoundationListViewModel(ws); foreach (var f in ws.Document.Foundations.ToArray()) list.DeclarePermanentLoad(f.Ref, 1000, "load take-down rev A");
            var refs = ws.Document.Foundations.Select(f => f.Ref).ToArray(); string F = refs[0];
            if (!Directory.Exists(a[2])) Directory.CreateDirectory(a[2]); void Size() => new SizingViewModel(ws).RunAsync(refs, CancellationToken.None).GetAwaiter().GetResult();
            string Des(string r) { var g = ws.Document.Get(r).Design!; var st = ws.State(r)!.Result!; return $"{g.LMm:0}x{g.BMm:0}x{g.ThicknessMm:0} {g.BarsX}/{g.BarsY}, overhang/h {st.Domain.OverhangRatio:0.000}, final PASS {st.Summary.FinalPass}, compliant badge {ws.Badge(ws.Document.Get(r)).PresentableAsCompliant}"; }
            string Text(string f) { using var z = ZipFile.OpenRead(f); return string.Join(" ", z.Entries.Where(e => e.FullName.StartsWith("word/") && e.FullName.EndsWith(".xml")).Select(e => { using var sr = new StreamReader(e.Open()); return System.Net.WebUtility.HtmlDecode(Regex.Replace(sr.ReadToEnd(), "<[^>]+>", "")); })); }
            Size(); var off = refs.Select(Des).ToArray(); var hash = refs.Select(r => ws.InputHash(ws.Document.Get(r))).ToArray(); bool clean = !ProjectJson.Serialize(ws.Document).Contains("ThinnerFooting");
            const string By = "Eng. Äb \"Q\"", Why = "FEM model rev C, µ < 1"; int refusedNo = new[] { ("", Why), (" ", Why), (By, ""), (By, "  "), (null, Why), (By, (string?)null) }.Count(q => list.AllowThinnerFooting(F, q.Item1, q.Item2) != null); bool untouched = ws.Document.Get(F).ThinnerFooting == null;
            var bad1 = list.AllowThinnerFooting(F, By, Why); var stale = refs.Select(r => ws.IsStale(ws.Document.Get(r))).ToArray(); Size(); var on = refs.Select(Des).ToArray(); var pressure = ws.State(F)!.Result!.Sets.SelectMany(q => q.Details).Where(q => q.Result.MissingInputs.Any(z => z.Contains("FEM required"))).Select(q => q.Result.CheckId + " " + q.Result.Status).Distinct();
            string Save(string n, out ProjectDocument back, out IReadOnlyList<string> files) { var dir = Path.Combine(a[2], n + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(dir); var p = Path.Combine(dir, "t.ksdproj"); using (var r = ProjectRepository.Create(p, ws.Document)) r.Save(ws); using (var r = ProjectRepository.Open(p, out back)) files = ProjectReportSet.ExportAll(r, Path.Combine(dir, "rep")); return p; }
            var path = Save("on", out var back1, out var files1); bool same = ProjectJson.Serialize(back1) == ProjectJson.Serialize(ws.Document); var w2 = new ProjectWorkspace(back1, new ProductionProfileProvider(allowTestOnly: true)); bool st2 = refs.Any(r => w2.IsStale(back1.Get(r)));
            string Rep(IReadOnlyList<string> fs) => string.Join("\n", fs.Where(f => f.EndsWith(".docx")).Select(f => { var t = Text(f); return $"  - {Path.GetFileName(f)}: declaration title {t.Contains("Allow thinner footing (outside analytical domain)")}, engineer {t.Contains(By)}, reason {t.Contains(Why)}, FEM required {t.Contains("FEM required")}, NOT FOR CONSTRUCTION {t.Contains("NOT FOR CONSTRUCTION")}"; }));
            var json = ProjectJson.Serialize(ws.Document); int Mig(string v) { var q = ProjectJson.Deserialize(json.Replace(ProjectDocument.SchemaId, v)); return q.Foundations.Count(f => f.ThinnerFootingAllowed); } var half = ProjectJson.Deserialize(json.Replace(System.Text.Json.JsonSerializer.Serialize(Why), "\"\"")); string halfT = half.Get(F).ThinnerFooting == null ? "removed" : half.Get(F).ThinnerFootingAllowed ? "ON" : "off";
            // the stored revision after the switch is turned off
            IReadOnlyList<string> files3; using (var r = ProjectRepository.Open(path, out var live)) { var w3 = new ProjectWorkspace(live, new ProductionProfileProvider(allowTestOnly: true)); new FoundationListViewModel(w3).WithdrawThinnerFooting(F); r.Save(w3); files3 = ProjectReportSet.ExportAll(r, Path.Combine(Path.GetDirectoryName(path)!, "rep-off")); }
            list.WithdrawThinnerFooting(F); bool hashBack = ws.InputHash(ws.Document.Get(F)) == hash[0]; Size(); var off2 = refs.Select(Des).ToArray();
            o.Add($"- Off: `ThinnerFooting` absent from the file: {clean}.\n- Refused without name or reason: {refusedNo}/6, nothing stored: {untouched}. Accepted with both: {bad1 == null}.\n- Stale after the declaration ({string.Join(", ", refs)}): {string.Join(", ", stale)}.\n\n| Footing | Switch off | {F} on | Off again |\n|---|---|---|---|\n" + string.Join("\n", refs.Select((r, i) => $"| {r} | {off[i]} | {on[i]} | {off2[i]} |")) + $"\n\n- Checks with the FEM note on {F}: {string.Join(", ", pressure)}.\n- Reloaded file identical: {same}; stale after reload: {st2}. Input hash returns to its first value when turned off: {hashBack}.\n- Declaration kept in a version 1 / version 2 file: {Mig(ProjectDocument.SchemaV1)} / {Mig(ProjectDocument.SchemaV2)} (expected 0). Declaration without a reason in an edited file: {halfT}.\n- Reports, switch on:\n{Rep(files1)}\n- Reports after turning it off and saving, revision not designed again:\n{Rep(files3)}");
            // any other input: a lower soil pressure, saved without a new design. What does the project summary say about the old result?
            string cur; { var wx = new ProjectWorkspace(ProjectJson.Deserialize(ProjectJson.Serialize(ws.Document)), new ProductionProfileProvider(allowTestOnly: true)); new SizingViewModel(wx).RunAsync(refs, CancellationToken.None).GetAwaiter().GetResult(); var dir = Path.Combine(a[2], "soil" + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(dir);
                using var r = ProjectRepository.Create(Path.Combine(dir, "t.ksdproj"), wx.Document); r.Save(wx); wx.Edit(z => z.Settings.Geotechnical!.AllowablePressureKPa = 100); r.Save(wx); var fx = ProjectReportSet.ExportAll(r, Path.Combine(dir, "rep")); var tx = Text(fx.Single(f => f.EndsWith("project-summary.docx"))); var after = new FootingRowText(tx);
                cur = $"window: {string.Join(", ", refs.Select(q => wx.Badge(wx.Document.Get(q)).Label))}; project summary: 'current' {after.Count("current")} times in the schedule, SUPERSEDED {after.Count("SUPERSEDED")} times, STALE {after.Count("STALE")} times"; }
            o.Add($"## Any input changed and saved without a new design (allowable soil pressure 250 to 100 kPa)\n\n- {cur}.");
        }
        var t = "# DR-10, T2c: declaration in the workspace, the file and the reports\n\n" + string.Join("\n\n", o) + "\n"; File.WriteAllText(a[0], t); Console.OutputEncoding = System.Text.Encoding.UTF8; Console.WriteLine(t); return 0;
    }
}
