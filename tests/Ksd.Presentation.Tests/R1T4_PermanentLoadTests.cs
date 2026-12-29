using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>R1-T4: manual entry of G_k per support, with its source (W12; AUD-R1-020, AUD-R1-024, AUD-R1-025).</summary>
    public sealed class R1T4_PermanentLoadTests
    {
        private static (ProjectWorkspace Ws, FoundationListViewModel List) One(double n, double gammaG)
        {
            var f = T.F01("F1", 1500); var c = f.Combinations.First(x => x.Situation != Ksd.Engineering.Geotechnical.DesignSituation.SLS); c.Fz = -n; c.PermanentFactor = gammaG;
            f.Combinations.RemoveAll(x => x != c); var ws = T.Ws(f); return (ws, new FoundationListViewModel(ws));
        }

        [Theory]   // AUD-R1-025 acceptance: each wrong entry gives a finding, the right entry the right N_min
        [InlineData(600, 1.35, 1200, -1020, 180, true)]     // the true G_k
        [InlineData(600, 1.35, 600, -210, 390, true)]       // a permanent case missed: N_min rises, but N_var < 0 warns
        [InlineData(1500, 1.0, 1000, 500, 1000, false)]     // actual factor 0.9 entered as 1.0: the factor finding is shown
        [InlineData(1500, 0.9, 1000, 600, 900, false)]      // the true factor
        public void Split_and_findings(double n, double gammaG, double gk, double nVar, double nMin, bool warns)
        {
            var (ws, list) = One(n, gammaG);
            Assert.Null(list.DeclarePermanentLoad("F1", gk, "take-down rev A"));
            var row = Assert.Single(list.PermanentSplits("F1"));
            Assert.Equal(gk, row.GkKN); Assert.Equal(nVar, row.NVarKN!.Value, 9); Assert.Equal(nMin, row.NMinKN!.Value, 9);
            Assert.Equal(warns, row.Finding.Contains("WARNING: N_var < 0"));
            Assert.Contains("not checked against the load combination", row.Finding);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void A_value_without_a_source_is_refused_and_never_used(string? source)
        {
            var (ws, list) = One(1000, 1.35);
            Assert.Contains("source", list.DeclarePermanentLoad("F1", 700, source));
            Assert.Null(ws.Document.Get("F1").ColumnPermanentKN);
            ws.Edit(d => { d.Get("F1").ColumnPermanentKN = 700; d.Get("F1").ColumnPermanentSource = source; });   // e.g. an edited file
            var row = Assert.Single(list.PermanentSplits("F1"));
            Assert.Null(row.GkKN); Assert.Null(row.NMinKN); Assert.Contains("not declared", row.Finding);
            Assert.Null(list.Rows.Single().PermanentKN);
            Assert.NotNull(list.DeclarePermanentLoad("F1", double.NaN, "x"));
        }

        [Fact]
        public void The_value_reaches_RC09_and_marks_the_design_stale()
        {
            var (ws, list) = One(1000, 1.35);
            var bar = new BarSpec(16, 150); ws.Evaluate("F1", 2800, 2800, 600, bar, bar);
            CheckStatus Rc09() => ws.State("F1")!.Result!.Summary.Rows.Single(r => r.CheckId == RestrictedDomain.InterfaceShearCheckId).ComputedStatus;
            Assert.NotEqual(CheckStatus.Pass, Rc09());                                       // P2: no PASS without G_k
            Assert.Null(list.DeclarePermanentLoad("F1", 700, "take-down rev A"));
            Assert.True(ws.IsStale(ws.Document.Get("F1")));
            ws.Evaluate("F1", 2800, 2800, 600, bar, bar);
            Assert.Equal(CheckStatus.Pass, Rc09());
            list.ClearPermanentLoad("F1");
            Assert.True(ws.IsStale(ws.Document.Get("F1")));
        }

        [Fact]
        public void Project_file_round_trip_is_bit_identical()
        {
            var path = T.TempFile(); const double gk = 1234.5678901234567; const string src = "Take-down \"A\", γ ≤ 1 µ";
            try
            {
                using (var vm = new MainViewModel(new TestProfiles(), new ScriptedUi()))
                {
                    vm.Workspace.Edit(d => { d.Info = T.Doc().Info; d.Settings = T.Doc().Settings; d.Foundations.Add(T.F01("F1", 1500)); d.Foundations.Add(T.F01("F2", 1500)); });
                    Assert.Null(vm.Foundations.DeclarePermanentLoad("F1", gk, src));
                    vm.Save(path);
                }
                using (var vm = new MainViewModel(new TestProfiles(), new ScriptedUi()))
                {
                    vm.Open(path);
                    var f = vm.Workspace.Document.Get("F1");
                    Assert.Equal(BitConverter.DoubleToInt64Bits(gk), BitConverter.DoubleToInt64Bits(f.ColumnPermanentKN!.Value)); Assert.Equal(src, f.ColumnPermanentSource);
                    Assert.Null(vm.Workspace.Document.Get("F2").ColumnPermanentKN);
                }
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void A_version_1_file_opens_with_G_k_not_declared()
        {
            var doc = T.Doc(); doc.Foundations.Add(T.F01("F1", 1500));
            var v1 = JsonNode.Parse(ProjectJson.Serialize(doc))!; v1["Schema"] = "ksd.project/1";
            foreach (var f in v1["Foundations"]!.AsArray()) { f!.AsObject().Remove("ColumnPermanentKN"); f.AsObject().Remove("ColumnPermanentSource"); }
            var d = ProjectJson.Deserialize(v1.ToJsonString());
            Assert.Equal("ksd.project/4", d.Schema);   // T3d: current schema is 4
            Assert.Null(d.Get("F1").ColumnPermanentKN); Assert.Null(d.Get("F1").ColumnPermanentSource);
            Assert.Equal(ProjectJson.Serialize(doc), ProjectJson.Serialize(d));              // nothing else changes
            v1["Schema"] = "ksd.project/5";   // T3d: version 4 is now the current schema; a newer one is still refused
            Assert.Throws<FormatException>(() => ProjectJson.Deserialize(v1.ToJsonString()));
        }
    }
}
