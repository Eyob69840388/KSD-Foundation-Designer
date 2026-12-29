using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>R1-T2c: the declaration "Allow thinner footing (outside analytical domain)" on the Foundations page and in the project file.</summary>
    public sealed class R1T2c_ThinnerFootingTests
    {
        private const string By = "Engineer \"Ä\"", Why = "FEM model rev B, γ ≤ 1";

        [Theory]
        [InlineData(null, "reason", "name")]
        [InlineData("  ", "reason", "name")]
        [InlineData("engineer", null, "reason")]
        [InlineData("engineer", " ", "reason")]
        public void Name_and_reason_are_required(string? by, string? why, string missing)
        {
            var ws = T.Ws(T.F01("F1", 1500)); var list = new FoundationListViewModel(ws); var rec = ws.Document.Get("F1");
            Assert.Null(rec.ThinnerFooting); Assert.Equal("", list.Rows.Single().ThinnerFooting);                                     // off by default
            Assert.Contains(missing, list.AllowThinnerFooting("F1", by, why)); Assert.Null(rec.ThinnerFooting);
            ws.Edit(_ => rec.ThinnerFooting = new ThinnerFootingDeclaration { Engineer = by ?? "", Reason = why ?? "" });             // e.g. an edited file
            Assert.False(rec.ThinnerFootingAllowed); Assert.False(ModelFactory.Preferences(ws.Document, rec).AllowOutsideAnalyticalDomain);
        }

        [Fact]
        public async Task The_declaration_reaches_sizing_and_makes_only_this_design_stale()
        {
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1500)); ws.Edit(d => d.Sizing.Mode = Ksd.Engineering.Optimization.PlanMode.Square); var list = new FoundationListViewModel(ws);
            await ws.SizeAsync(new[] { "F1", "F2" }, null, CancellationToken.None);
            var f1 = ws.Document.Get("F1"); var f2 = ws.Document.Get("F2"); double before = f1.Design!.ThicknessMm, ratio = ws.State("F1")!.Result!.Domain.OverhangRatio; var hash = ws.InputHash(f1);
            Assert.True(ratio <= 2.0 + 1e-9);
            Assert.Null(list.AllowThinnerFooting("F1", " " + By + " ", Why));
            Assert.Equal(By, f1.ThinnerFooting!.Engineer); Assert.Equal("allowed", list.Rows.Single(r => r.Ref == "F1").ThinnerFooting);
            Assert.True(ws.IsStale(f1)); Assert.False(ws.IsStale(f2));
            await ws.SizeAsync(new[] { "F1" }, null, CancellationToken.None);
            Assert.True(f1.Design!.ThicknessMm < before); Assert.True(ws.State("F1")!.Result!.Domain.OverhangRatio > 2.0);
            Assert.False(ws.Badge(f1).PresentableAsCompliant); Assert.Contains(f1.Design.Messages, m => m.Contains("allowed by the engineer"));
            list.WithdrawThinnerFooting("F1");
            Assert.Null(f1.ThinnerFooting); Assert.True(ws.IsStale(f1)); Assert.Equal(hash, ws.InputHash(f1));
        }

        [Fact]
        public void Save_and_reload_are_identical()
        {
            var path = T.TempFile();
            try
            {
                string saved;
                using (var vm = new MainViewModel(new TestProfiles(), new ScriptedUi()))
                {
                    vm.Workspace.Edit(d => { d.Info = T.Doc().Info; d.Settings = T.Doc().Settings; d.Foundations.Add(T.F01("F1", 1500)); d.Foundations.Add(T.F01("F2", 1500)); });
                    Assert.Null(vm.Foundations.AllowThinnerFooting("F1", By, Why));
                    vm.Save(path); saved = ProjectJson.Serialize(vm.Workspace.Document);
                }
                using (var vm = new MainViewModel(new TestProfiles(), new ScriptedUi()))
                {
                    vm.Open(path);
                    Assert.Equal(saved, ProjectJson.Serialize(vm.Workspace.Document));
                    var t = vm.Workspace.Document.Get("F1").ThinnerFooting!; Assert.Equal(By, t.Engineer); Assert.Equal(Why, t.Reason); Assert.NotEqual(default, t.DeclaredUtc);
                    Assert.Null(vm.Workspace.Document.Get("F2").ThinnerFooting);
                }
            }
            finally { File.Delete(path); }
        }

        [Theory]
        [InlineData("ksd.project/1")]
        [InlineData("ksd.project/2")]
        public void An_older_file_opens_with_the_declaration_off_and_its_designs_stay_current(string schema)
        {
            var ws = T.Ws(T.F01("F1", 1500)); ws.Evaluate("F1", 2800, 2800, 600, new BarSpec(16, 150), new BarSpec(16, 150));
            var json = ProjectJson.Serialize(ws.Document); Assert.DoesNotContain("ThinnerFooting", json);                             // off: nothing is written, so the input hash is unchanged
            var old = JsonNode.Parse(json)!; old["Schema"] = schema;
            var d = ProjectJson.Deserialize(old.ToJsonString());
            Assert.Equal("ksd.project/4", d.Schema); Assert.Null(d.Get("F1").ThinnerFooting); Assert.Equal(json, ProjectJson.Serialize(d));   // T3d: current schema is 4
            Assert.False(new ProjectWorkspace(d, new TestProfiles()).IsStale(d.Get("F1")));
            // an older version had no such declaration: one that is written there is not trusted
            old["Foundations"]![0]!["ThinnerFooting"] = JsonNode.Parse("{\"Engineer\":\"x\",\"Reason\":\"y\"}");
            Assert.Null(ProjectJson.Deserialize(old.ToJsonString()).Get("F1").ThinnerFooting);
        }
    }
}
