// DR-09: save and reload of the declarations (T4, T10), Method B by profile (T9), combination type, stem weight and acknowledgement (T10).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Integration.Import;
using Ksd.Presentation;
using Ksd.Presentation.Model;

static class P
{
    static readonly Random Rnd = new Random(20261219);
    static T Pick<T>(params T[] a) => a[Rnd.Next(a.Length)];
    static FootingCombination Copy(FootingCombination c, Action<FoundationLoadInput> f, SlsCombinationType? t = null)
    {
        var o = new FoundationLoadInput(); foreach (var p in typeof(FoundationLoadInput).GetProperties().Where(p => p.CanWrite && p.CanRead)) p.SetValue(o, p.GetValue(c.Input)); f(o); return new FootingCombination(o, c.Situation, t ?? c.SlsType);
    }
    static Dictionary<string, (double? U, CheckStatus S, string Miss)> Map(FootingDesignResult r) => r.Sets.SelectMany(s => s.Details).GroupBy(d => d.Result.CheckId + "|" + d.LoadCaseId + "|" + System.Text.RegularExpressions.Regex.Replace(d.Location, @"a = [0-9.Ee-]+ m", "a")).ToDictionary(g => g.Key, g => (g.First().Result.Utilization?.Value, g.First().Result.Status, string.Join(";", g.First().Result.MissingInputs)));
    static bool Same(double? a, double? b) => a.HasValue == b.HasValue && (!a.HasValue || Math.Abs(a!.Value - b!.Value) <= 1e-9 * Math.Max(1, Math.Abs(b.Value)));

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var o = new List<string>(); var bad = new List<string>(); void Bad(string s) { if (bad.Count < 15) bad.Add(s); }

        // 1. stem weight: added by KSD must equal the same weight put by hand into the support reaction (all checks except RC09 and GT02, which treat it on purpose differently)
        int n = 0, rec = 0, okS = 0, rc09 = 0, ok09 = 0, und = 0, okU = 0, pass = 0, pend = 0; var passIds = new SortedSet<string>();
        for (int i = 0; i < 300; i++)
        {
            double cx = Pick(.3, .4, .6), cy = Pick(.4, .5), h = Pick(.5, .6, .8), L = Math.Round(1.6 + 2 * Rnd.NextDouble(), 2), B = Math.Round(L * (.8 + .4 * Rnd.NextDouble()), 2), Df = h + Pick(.5, 1.0, 2.0), g = Pick(1.0, 1.35), N = Math.Round(L * B * (100 + 250 * Rnd.NextDouble())), w = 25 * cx * cy * (Df - h);
            double my = N * L * .05 * Rnd.NextDouble(), hx = N * .05 * Rnd.NextDouble(); double? gk = i % 3 == 0 ? null : .6 * N / g;
            FootingDesignResult Run(bool? stem, double extra) { var m = Wp1.Build(new Wp1.Case("S" + i, L, B, h, cx, cy, Df, 16, 125, 30, N, g), 0, hx, my);
                m.Combinations = m.Combinations.Select(c => Copy(c, x => { x.StructuralActionIncludesStemWeight = stem; if (gk != null) { x.ColumnPermanentCharacteristicKN = gk; x.ColumnPermanentProvenance = "audit"; } var a = x.StructuralAction; x.StructuralAction = new PointAction(a.At, new ForceVector(a.F.KN.X, a.F.KN.Y, a.F.KN.Z - extra * x.PermanentFactor), a.M, "S"); })).ToArray(); return m.Design(); }
            var add = Map(Run(false, 0)); var hand = Map(Run(true, w)); var incl = Map(Run(true, 0)); var none = Map(Run(null, 0)); n++;
            foreach (var k in add.Keys)
            {
                if (k.StartsWith("RC09")) { rc09++; if (Same(add[k].U, incl[k].U)) ok09++; else Bad($"S{i} {k}: {add[k].U} / {incl[k].U}"); }
                else if (!k.StartsWith("GT02")) { rec++; if (hand.TryGetValue(k, out var q) && Same(add[k].U, q.U) && add[k].S == q.S) okS++; else Bad($"S{i} {k}: added {add[k].U} {add[k].S}, by hand {(hand.ContainsKey(k) ? hand[k].U + " " + hand[k].S : "no record")}"); }
            }
            foreach (var k in none.Keys) { und++; if (incl.TryGetValue(k, out var q) && Same(none[k].U, q.U)) okU++; else Bad($"S{i} undeclared {k}"); if (none[k].S == CheckStatus.Pass) { pass++; passIds.Add(k.Split('|')[0]); } if (none[k].Miss.Contains("CI-10")) pend++; }
        }
        o.Add($"## Stem weight (CI-10)\n\n- {n} random columns. Added by KSD against the same weight put into the support reaction by hand: {okS}/{rec} records agree (U and status). RC09 leaves the added weight out: {ok09}/{rc09}.\n- Not declared: U equals the \"included\" result in {okU}/{und} records; {pend} records carry the open item; {pass} records still PASS, in: {string.Join(", ", passIds)}.");

        // 2. RC11 on quasi-permanent combinations only
        int cr = 0, okC = 0, noQp = 0, noQpPass = 0;
        for (int i = 0; i < 300; i++)
        {
            var m = Wp1.Build(new Wp1.Case("C" + i, 2.4, 2.4, .6, .4, .4, 1.5, 16, 125, 30, 1200, 1.35)); var t = Enumerable.Range(0, 4).Select(_ => (SlsCombinationType)Rnd.Next(4)).ToArray();
            m.Combinations = t.Select((x, j) => Copy(m.Combinations[0], y => { y.LoadCaseId = "Q" + j; }, x)).Append(m.Combinations[1]).ToArray(); var r = m.Design();
            var want = t.Select((x, j) => (x, j)).Where(q => q.x == SlsCombinationType.QuasiPermanent).Select(q => "Q" + q.j).ToHashSet(); var got = r[Detailing.CrackCheckId]!.Details.Select(d => d.LoadCaseId).Where(q => q.StartsWith("Q")).ToHashSet(); var gt = r[GeotechnicalChecks.BearingSls]!.Details.Select(d => d.LoadCaseId).ToHashSet();
            cr++; if (want.SetEquals(got) && gt.SetEquals(new[] { "Q0", "Q1", "Q2", "Q3" })) okC++; else Bad($"C{i}: want {string.Join(",", want)} got {string.Join(",", got)}"); if (want.Count == 0) { noQp++; if (r.Summary.Rows.Single(x => x.CheckId == Detailing.CrackCheckId).Status == CheckStatus.Pass) noQpPass++; }
        }
        o.Add($"## Crack width on quasi-permanent combinations (CI-7)\n\n- {okC}/{cr} random sets of four SLS combinations: RC11 uses exactly the quasi-permanent ones and GT01-SLS uses all four. No quasi-permanent combination: {noQp} sets, {noQpPass} with RC11 PASS.");

        // 3. acknowledgement of unmapped combinations
        int im = 0, okI = 0, pas = 0;
        for (int i = 0; i < 400; i++)
        {
            var names = Enumerable.Range(0, 5).Select(j => "K" + j).ToArray(); var mapd = names.Where((_, j) => j == 0 || Rnd.Next(3) == 0).ToHashSet(); var ack = names.Where(_ => Rnd.Next(2) == 0).ToArray(); bool foreign = i % 10 == 0; if (foreign) ack = ack.Append("OLD").ToArray();
            var snap = new ReactionSnapshot(new SourceIdentity("ETABS", "22.7.0", 22.7, "audit.EDB", true, "kN_m_C", DateTime.UtcNow), "test", new[] { new SourceSupport("1", 0, 0, 0, new[] { true, true, true, true, true, true }, false) }, names.Select(q => new SourceCombination(q, SourceComboType.LinearAdditive, "0")).ToArray(), names.Select(q => new SourceReactionRow("1", q, "", 0, 0, 0, 1200, 0, 0, 0)).ToArray(), DateTime.UtcNow) { Origin = "simulated" };
            var b = Wp1.Build(new Wp1.Case("I" + i, 2.4, 2.4, .6, .4, .4, .6, 16, 125, 30, 1200, 1.35)); var def = new FootingSourceDefinition { FootingRef = "I", Type = FoundationType.F01, SupportNames = new[] { "1" }, CentreX = 0, CentreY = 0, FoundingLevelZ = -.6, Support = new ColumnFootprint(Length.Metres(.4), Length.Metres(.4), Length.Metres(0), Length.Metres(0)), Template = b.Combinations[1].Input };
            if (ack.Length > 0) def.UnmappedAcknowledgement = new UnmappedAcknowledgement(ack, "engineer", DateTime.UtcNow);
            var imp = ReactionImport.Map(snap, def, mapd.Select(q => new CombinationMapping(q, DesignSituation.ULS, 1.35, 1, 1, "engineer")).ToArray()); var want = names.Where(q => !mapd.Contains(q) && !ack.Contains(q)).ToHashSet(); var got = imp.Findings.Where(f => f.Severity == ImportSeverity.OpenItem).Select(f => f.Combination!).ToHashSet();
            im++; if (want.SetEquals(got) && imp.Complete == (want.Count == 0 && !foreign)) okI++; else Bad($"I{i}: want {string.Join(",", want)} got {string.Join(",", got)} complete {imp.Complete} foreign {foreign}; {string.Join(" / ", imp.Findings.Select(f => f.ToString()))}");
            if (!imp.Blocked && want.Count > 0) { ReactionImport.ApplyTo(imp, b); var r = b.Design(); if (r.Summary.FinalPass || r.Summary.Rows.Any(x => x.Status == CheckStatus.Pass)) pas++; }
        }
        o.Add($"## Unmapped combinations (CI-5)\n\n- {okI}/{im} random imports: open items are exactly the combinations neither mapped nor acknowledged, and the import is complete only without them. An acknowledgement that names an unknown combination blocks the import. Footings with such an open item that show any summary PASS: {pas}.");

        // 4. Method B by profile
        int mp = 0, prodB = 0, prodPass = 0, testB = 0, testFinal = 0;
        for (int i = 0; i < 200; i++)
        {
            var m = Wp1.Build(new Wp1.Case("B" + i, Math.Round(2 + 1.5 * Rnd.NextDouble(), 2), Math.Round(2 + 1.5 * Rnd.NextDouble(), 2), Pick(.5, .6, .7), .4, .4, 1.5, 16, 100, 30, 900 + 1500 * Rnd.NextDouble(), 1.35)); var tr = m.Design(); m.Profile = EthEc2015.Seed(); var pr = m.Design(); mp++;
            bool UsesB(FootingDesignResult r) => r[OneWayShear.CheckId]!.Details.Any(d => d.Trace.Any(t => t.Symbol == "sigma_A")); if (UsesB(tr)) testB++; if (UsesB(pr)) prodB++; if (tr.Summary.FinalPass) testFinal++;
            if (pr[Detailing.AnchorageCheckId]!.Details.Any(d => d.Location.StartsWith("bottom bars") && d.Result.Status == CheckStatus.Pass) || pr.Summary.FinalPass) prodPass++;
        }
        var seed = new ProductionProfileProvider().Get(EthEc2015.ProfileId); var avail = new ProductionProfileProvider().Available;
        o.Add($"## Method B by profile (T9)\n\n- {mp} footings. Production profile: Method B used in {prodB}, bottom-bar anchorage or footing PASS in {prodPass}; P33 value {(seed.Get("P33").Value?.ToString() ?? "none")} ({seed.Get("P33").Resolution}), P34 value {(seed.Get("P34").Value?.ToString() ?? "none")} ({seed.Get("P34").Resolution}). TEST-ONLY profile: Method B used in {testB}, final PASS in {testFinal}.\n- Profiles offered without the test switch: {string.Join(", ", avail)}.");

        // 5. save, close, reopen: G_k bit by bit, with its source, and the same design
        int sv = 0, okV = 0, okD = 0; var path = Path.Combine(Path.GetTempPath(), "ksd-audit-" + Guid.NewGuid().ToString("N") + ".ksdproj");
        var doc = new ProjectDocument(); doc.Info.Name = "audit"; doc.Settings.CodeProfileId = TestOnlyProfile.ProfileId; var b0 = Wp1.Build(new Wp1.Case("V", 2.4, 2.4, .6, .4, .4, 1.5, 16, 125, 30, 1200, 1.35)); doc.Settings.Geotechnical = b0.Geotechnical!; doc.Settings.Detailing = b0.Detailing!; doc.Settings.Interface = b0.Interface!; doc.Settings.ReactionsIncludeStemWeight = false;
        string[] src = { "ETABS DEAD + SDL, rev. 3", "\"quoted\" \\ back, µ–é 中", "line 1\nline 2", "x" }; var want5 = new Dictionary<string, (double? G, string? S, SlsCombinationType T)>();
        for (int i = 0; i < 40; i++)
        {
            double? g = i % 8 == 7 ? null : i % 8 == 6 ? 0 : 1000 * Rnd.NextDouble() / 3; string? s = g == null ? null : src[i % 4]; var ty = (SlsCombinationType)(i % 4); want5["V" + i] = (g, s, ty);
            doc.Foundations.Add(new FoundationRecord { Ref = "V" + i, Type = FoundationType.F01, SupportCxM = .4, SupportCyM = .4, X = 5 * i, ColumnPermanentKN = g, ColumnPermanentSource = s, Combinations = { new CombinationRecord { Id = "SLS", Situation = DesignSituation.SLS, SlsType = ty, PermanentFactor = 1, SurchargeFactor = 1, UpliftFactor = 1, Fz = -800, ConfirmedBy = "a" }, new CombinationRecord { Id = "ULS", Situation = DesignSituation.ULS, PermanentFactor = 1.35, SurchargeFactor = 1, UpliftFactor = 1, Fz = -1120, Fx = 20, My = 30, ConfirmedBy = "a" } } });
        }
        string Sig(ProjectWorkspace w) => string.Join("\n", w.Document.Foundations.Select(f => { var bar = new BarSpec(16, 125); w.Evaluate(f.Ref, 2400, 2400, 600, bar, bar); return f.Ref + string.Join(",", Map(w.State(f.Ref)!.Result!).OrderBy(q => q.Key, StringComparer.Ordinal).Select(q => q.Key + "=" + q.Value.U?.ToString("R") + q.Value.S)); }));
        var ws = new ProjectWorkspace(doc, new ProductionProfileProvider(allowTestOnly: true)); var sig1 = Sig(ws); using (var repo = ProjectRepository.Create(path, ws.Document)) repo.Save(ws);
        ProjectDocument back; using (ProjectRepository.Open(path, out back)) { }
        foreach (var f in back.Foundations) { sv++; var w = want5[f.Ref]; bool same = (f.ColumnPermanentKN.HasValue == w.G.HasValue) && (w.G == null || BitConverter.DoubleToInt64Bits(f.ColumnPermanentKN!.Value) == BitConverter.DoubleToInt64Bits(w.G.Value)) && f.ColumnPermanentSource == w.S && f.Combinations[0].SlsType == w.T; if (same) okV++; else Bad($"{f.Ref}: {f.ColumnPermanentKN} / {w.G}"); }
        int stale = back.Foundations.Count(f => new ProjectWorkspace(back, new ProductionProfileProvider(allowTestOnly: true)).IsStale(f)); var sig2 = Sig(new ProjectWorkspace(back, new ProductionProfileProvider(allowTestOnly: true))); okD = sig1.Split('\n').Zip(sig2.Split('\n')).Count(q => q.First == q.Second);
        var v1 = ProjectJson.Serialize(doc).Replace(ProjectDocument.SchemaId, ProjectDocument.SchemaV1); var old = ProjectJson.Deserialize(v1); File.Delete(path);
        o.Add($"## Save, close and reopen (T4, T10)\n\n- {okV}/{sv} foundations reload with the identical G_k (bit by bit, null and 0 kept apart), source text and SLS type. {okD}/{sig1.Split('\n').Length} designs are identical after reload; stale after reload: {stale}. Stem declaration: {(back.Settings.ReactionsIncludeStemWeight?.ToString() ?? "null")} (stored False).\n- Version 1 file: G_k declared in {old.Foundations.Count(f => f.ColumnPermanentKN != null || f.ColumnPermanentSource != null)} of {old.Foundations.Count} foundations (expected 0).");
        var t9 = "# T9, T10 and storage (engine under DR-09)\n\nTEST-ONLY parameters unless stated.\n\n" + string.Join("\n\n", o) + "\n" + (bad.Count > 0 ? "\nDisagreements (first 15):\n\n- " + string.Join("\n- ", bad) + "\n" : "");
        File.WriteAllText(args[0], t9); Console.OutputEncoding = System.Text.Encoding.UTF8; Console.WriteLine(t9); return 0;
    }
}
