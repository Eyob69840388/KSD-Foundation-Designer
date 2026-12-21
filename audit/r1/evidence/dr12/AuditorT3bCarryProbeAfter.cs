// KSD-FD-AUDITOR, DR-12 preparation: T3b reference cases (re-import carry-over of G_k and "Allow thinner footing").
// Not product code. NOT FOR CONSTRUCTION. Copied into a local clone of tests/Ksd.Presentation.Tests to run.
// Each case imports a first snapshot, declares G_k (with source) and the switch (engineer, reason) on the footings,
// re-imports a second snapshot and records, per footing, what the project holds afterwards and what the import said.
using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Engineering.Pipeline;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Concrete;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Xunit;
using Xunit.Abstractions;

namespace Ksd.Presentation.Tests
{
    public sealed class AuditorT3bCarryProbeAfter
    {
        private readonly ITestOutputHelper _o;
        public AuditorT3bCarryProbeAfter(ITestOutputHelper o) { _o = o; }

        private sealed record Sup(string Name, double X, double Y, double NSls = 1500, double NUls = 2100);

        private static string Snap(params Sup[] sups)
        {
            var fx = new[] { true, true, true, true, true, true };
            var rows = sups.SelectMany(s => new[] { new SourceReactionRow(s.Name, "ULS1", "", 0, 0, 0, s.NUls, 0, 0, 0), new SourceReactionRow(s.Name, "SLS1", "", 0, 0, 0, s.NSls, 0, 0, 0) }).ToArray();
            var snap = new ReactionSnapshot(new SourceIdentity("ETABS", "22.7.0", 22.7, @"D:\KSD-DR12\disposable.EDB", true, "kN_m_C", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)), "test",
                sups.Select(s => new SourceSupport(s.Name, s.X, s.Y, 0, fx, false)).ToArray(),
                new[] { new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"), new SourceCombination("SLS1", SourceComboType.LinearAdditive, "0") },
                rows, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)) { Origin = "simulated" };
            return ReactionSnapshotJson.Serialize(snap);
        }

        private static ImportOutcome Import(ProjectWorkspace ws, string json, bool wall = false)
        {
            var s = new ImportSession(); s.Load(json);
            foreach (var p in s.Supports) p.Selected = true;
            if (wall) s.ProposeWallFootings(); else s.ProposeColumnFootings();
            foreach (var c in s.Combinations.Where(c => c.Concurrent)) { c.Include = true; c.ConfirmedBy = "eng"; }
            s.Combinations.Single(c => c.Name == "SLS1").SlsType = SlsCombinationType.QuasiPermanent;
            s.SupportToFoundingPlaneM = 1.5;
            foreach (var d in s.Definitions) { if (!wall) { d.SupportCxM = 0.4; d.SupportCyM = 0.4; } d.ConfirmedBy = "eng"; }
            return s.Apply(ws);
        }

        private static void Declare(ProjectWorkspace ws, string r, double gk) => ws.Edit(d =>
        {
            var f = d.Get(r); f.ColumnPermanentKN = gk; f.ColumnPermanentSource = "take-down rev A";
            f.ThinnerFooting = new ThinnerFootingDeclaration { Engineer = "E. D.", Reason = "trial", DeclaredUtc = new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc) };
        });

        private void Report(string id, ProjectWorkspace ws, ImportOutcome o)
        {
            foreach (var f in ws.Document.Foundations.OrderBy(f => f.Ref, StringComparer.Ordinal))
                _o.WriteLine($"{id};{f.Ref};X={f.X};Y={f.Y};Gk={(f.ColumnPermanentKN?.ToString() ?? "-")};src={f.ColumnPermanentSource ?? "-"};switch={(f.ThinnerFooting == null ? "off" : f.ThinnerFooting.Engineer + "/" + f.ThinnerFooting.Reason)};carried={(f.Carried == null ? "-" : f.Carried.Describe())}");
            foreach (var m in o.Imported.Where(m => m.Contains("carried", StringComparison.OrdinalIgnoreCase) || m.Contains("G_k", StringComparison.Ordinal) || m.Contains("thinner", StringComparison.OrdinalIgnoreCase))) _o.WriteLine($"{id};msg;{m}");
        }

        private (ProjectWorkspace ws, ImportOutcome o) Run(string id, Sup[] first, Sup[] second, bool wall = false, Action<ProjectWorkspace>? between = null)
        {
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            Import(ws, Snap(first), wall);
            foreach (var f in ws.Document.Foundations.Select(f => f.Ref).ToList()) Declare(ws, f, 1000);
            between?.Invoke(ws);
            var o = Import(ws, Snap(second), wall); Report(id, ws, o); return (ws, o);
        }

        [Fact]
        public void Record_carry_over_cases()
        {
            var a = new Sup("1", 10, 20); var b = new Sup("2", 16, 20);
            Run("B1 same name, same position, same reactions", new[] { a, b }, new[] { a, b });
            Run("B2 same name, same position, SLS/ULS +10%", new[] { a, b }, new[] { a with { NSls = 1650, NUls = 2310 }, b });
            Run("B2b same name, same position, reactions below G_k", new[] { a, b }, new[] { a with { NSls = 900, NUls = 1260 }, b });
            Run("B3 support 1 moved 0.5 m in x", new[] { a, b }, new[] { a with { X = 10.5 }, b });
            Run("B4a support 1 moved 0.001 m", new[] { a, b }, new[] { a with { X = 10.001 }, b });
            Run("B4b support 1 moved 0.010 m", new[] { a, b }, new[] { a with { X = 10.010 }, b });
            Run("B5 support 1 renamed 1A, same position", new[] { a, b }, new[] { a with { Name = "1A" }, b });
            Run("B6 supports 1 and 2 swap positions", new[] { a, b }, new[] { a with { X = 16 }, b with { X = 10 } });
            Run("B8 footing F-1 moved on plan by the user, support unchanged", new[] { a, b }, new[] { a, b }, between: ws => ws.Edit(d => d.Get("F-1").X += 0.3));
            Run("B9 G_k without source on F-1", new[] { a, b }, new[] { a, b }, between: ws => ws.Edit(d => d.Get("F-1").ColumnPermanentSource = ""));
            var w = new[] { new Sup("11", 0, 0), new Sup("12", 1, 0), new Sup("13", 2, 0) };
            Run("B7a wall W-11 same supports and positions", w, w, wall: true);
            Run("B7b wall W-11 one support moved 0.5 m along the wall", w, new[] { w[0], w[1], w[2] with { X = 2.5 } }, wall: true);
        }
        [Fact]
        public void Carried_values_are_not_used_until_confirmed_and_survive_save_and_reopen()
        {
            var a = new Sup("1", 10, 20); var b = new Sup("2", 16, 20);
            var (ws, o) = Run("C1 B1 then checks", new[] { a, b }, new[] { a, b });
            var f = ws.Document.Get("F-1");
            Assert.Null(f.ColumnPermanentKN); Assert.Null(f.ThinnerFooting);                       // not used before confirmation
            Assert.Equal(1000, f.Carried!.ColumnPermanentKN); Assert.Equal("take-down rev A", f.Carried.ColumnPermanentSource);
            Assert.Equal("E. D.", f.Carried.ThinnerFooting!.Engineer); Assert.Equal("trial", f.Carried.ThinnerFooting.Reason);
            Assert.Contains(o.Carried, x => x.StartsWith("F-1: carried; confirm", StringComparison.Ordinal));
            // RC09 / RC10 carry an open item and no final PASS before confirmation
            var r = ws.Evaluate("F-1", 2600, 2600, 600, new BarSpec(16, 150), new BarSpec(16, 150));
            var g = r.Summary.Rows.Where(x => x.CheckId == "RC09-INTERFACE-SHEAR" || x.CheckId == "RC10-LOCAL-BEARING").ToList();
            foreach (var x in g) _o.WriteLine($"C1 before confirm: {x.CheckId} {x.Status} U={x.Utilization} reason: {x.Reason}");
            Assert.Equal(2, g.Count);
            Assert.All(g, x => Assert.NotEqual(Ksd.Domain.Checks.CheckStatus.Pass, x.Status));
            Assert.All(g, x => Assert.Contains("carried", x.Reason));
            Assert.False(r.Summary.FinalPass);
            // save, reopen: the pending carry is kept
            var path = T.TempFile();
            using (var repo = ProjectRepository.Create(path, ws.Document)) repo.Save(ws);
            using (var repo = ProjectRepository.Open(path, out var doc))
            {
                var k = doc.Get("F-1").Carried!;
                Assert.Equal(1000, k.ColumnPermanentKN); Assert.Equal("take-down rev A", k.ColumnPermanentSource); Assert.Equal("E. D.", k.ThinnerFooting!.Engineer);
                _o.WriteLine("C1 save/reopen: carried values identical -> PASS");
            }
            System.IO.File.Delete(path);
            // confirm: the values become the footing's own, exactly
            var list = new FoundationListViewModel(ws);
            Assert.NotNull(list.ConfirmCarried("F-1", " "));
            Assert.Null(list.ConfirmCarried("F-1", "Eng B"));
            f = ws.Document.Get("F-1");
            Assert.Equal(1000, f.ColumnPermanentKN); Assert.StartsWith("take-down rev A", f.ColumnPermanentSource); Assert.Null(f.Carried); Assert.True(f.ThinnerFootingAllowed);
            _o.WriteLine($"C1 confirmed: G_k {f.ColumnPermanentKN}; source '{f.ColumnPermanentSource}'; switch {f.ThinnerFooting!.Engineer}: {f.ThinnerFooting.Reason}");
            // after confirmation the result equals a footing with the same values declared by hand
            var hand = new ProjectWorkspace(T.Doc(), new TestProfiles());
            Import(hand, Snap(a, b)); hand.Edit(d => { var h = d.Get("F-1"); h.ColumnPermanentKN = 1000; h.ColumnPermanentSource = "x"; h.ThinnerFooting = new ThinnerFootingDeclaration { Engineer = "x", Reason = "y" }; });
            var r1 = ws.Evaluate("F-1", 2600, 2600, 600, new BarSpec(16, 150), new BarSpec(16, 150)); var r2 = hand.Evaluate("F-1", 2600, 2600, 600, new BarSpec(16, 150), new BarSpec(16, 150));
            var u1 = r1.Summary.Rows.Where(x => x.CheckId == "RC09-INTERFACE-SHEAR" || x.CheckId == "RC10-LOCAL-BEARING").Select(x => x.CheckId + ":" + x.Status + ":" + x.Utilization).ToList();
            var u2 = r2.Summary.Rows.Where(x => x.CheckId == "RC09-INTERFACE-SHEAR" || x.CheckId == "RC10-LOCAL-BEARING").Select(x => x.CheckId + ":" + x.Status + ":" + x.Utilization).ToList();
            foreach (var x in u1) _o.WriteLine("C1 after confirm: " + x);
            Assert.Equal(u2, u1);
            _o.WriteLine("C1 after confirm: RC09/RC10 identical to hand-declared G_k -> PASS");
        }
    }
}
