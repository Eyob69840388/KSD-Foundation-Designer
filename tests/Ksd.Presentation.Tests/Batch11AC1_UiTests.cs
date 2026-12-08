using System.Linq;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>Batch 11A-C1 O-3 (preview states the export source) and U-2 (refused RSA-X tick explains itself; R1 gate unchanged).</summary>
    public class B11AC1_UiTests
    {
        [Fact]
        public void U2_envelope_combination_cannot_be_included_and_the_refusal_is_explained()
        {
            var ws = T.Ws();
            var vm = new ImportViewModel(ws, new ScriptedUi());
            vm.LoadText(T.SnapshotJson());
            var rsa = vm.Session.Combinations.Single(c => c.Name == "RSA-X");
            Assert.False(rsa.CanInclude);
            Assert.Contains("not concurrent", rsa.IncludeMessage);     // explained before any tick attempt (the check box is disabled)
            string? raised = null; rsa.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CombinationRow.Include)) raised = e.PropertyName; };
            rsa.Include = true;
            Assert.False(rsa.Include);                                 // gate preserved
            Assert.Equal(nameof(CombinationRow.Include), raised);      // UI is told the real value
            Assert.Contains("not concurrent", rsa.IncludeMessage);
            var uls = vm.Session.Combinations.Single(c => c.Name == "ULS1");
            Assert.True(uls.CanInclude);
            uls.Include = true; Assert.True(uls.Include); Assert.Equal("", uls.IncludeMessage);
        }

        [Fact]
        public void O3_preview_states_which_saved_revision_the_export_uses()
        {
            var ws = T.Ws(T.F01("F1", 1500));
            ws.Evaluate("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var results = new ResultsViewModel(ws) { Reference = "F1" };
            Assert.Contains("EXPORT: the project has not been saved", results.ReportPreview(null));
            var path = T.TempFile();
            using (var repo = ProjectRepository.Create(path, ws.Document))
            {
                repo.Save(ws);
                var saved = ws.Document.Get("F1").Design!.RevisionId!;
                Assert.Contains($"Export source: saved revision {saved} (matches this preview)", results.ReportPreview(repo));
                ws.Evaluate("F1", 2800, 2800, 500, new BarSpec(16, 150), new BarSpec(16, 150));   // newer, unsaved
                var p = results.ReportPreview(repo);
                Assert.Contains("L = 2800 mm", p);
                Assert.Contains($"WARNING: this preview shows the CURRENT design; the export uses saved revision {saved}", p);
            }
            System.IO.File.Delete(path);
        }
    }
}
