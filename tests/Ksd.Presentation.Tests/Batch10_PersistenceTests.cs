using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Ksd.Engineering.Concrete;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>Batch 10 PM findings: normal Save / Save As with immutable revisions; historical results reproducible without silent replacement.</summary>
    public sealed class B10_PersistenceTests
    {
        private static string Sha(string p) { using (var h = SHA256.Create()) using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))   /* F-1: the store may hold the file open (Windows) */ return Convert.ToHexString(h.ComputeHash(f)); }

        [Fact]
        public async Task Save_as_continues_in_the_copy_and_leaves_the_original_file_unchanged()
        {
            string a = T.TempFile(), b = T.TempFile(); var ui = new ScriptedUi();
            try
            {
                using var vm = new MainViewModel(new TestProfiles(), ui);
                vm.Workspace.Edit(d => { d.Info = T.Doc().Info; d.Settings = T.Doc().Settings; d.Foundations.Add(T.F01("F1", 1500)); });
                await vm.Sizing.RunAsync(new[] { "F1" }, CancellationToken.None);
                vm.Save(a);
                var revA = vm.Workspace.Document.Get("F1").Design!.RevisionId!;
                var shaA = Sha(a);
                vm.Workspace.Evaluate("F1", 2800, 2800, 550, new BarSpec(16, 150), new BarSpec(16, 150));
                var rep = vm.SaveAs(b)!;
                Assert.Single(rep.NewRevisions);
                Assert.Equal(b, vm.Repository!.Path);
                Assert.Equal(shaA, Sha(a));                                                       // original untouched
                Assert.Contains(vm.Repository.History(), h => h.RevisionId == revA);              // history carried into the copy
                Assert.Equal(2700, vm.Repository.GetRevisionRecord(revA)!.LMm);                   // old revision record immutable
                Assert.Null(vm.SaveAs(b));                                                        // existing file never overwritten
                Assert.Contains(ui.Messages, m => m.StartsWith("Save As failed", StringComparison.Ordinal));
            }
            finally { File.Delete(a); File.Delete(b); }
        }

        [Fact]
        public async Task Reopen_compares_recalculation_with_the_stored_record_and_keeps_the_record()
        {
            var path = T.TempFile(); var ui = new ScriptedUi();
            try
            {
                using (var vm = new MainViewModel(new TestProfiles(), ui))
                {
                    vm.Workspace.Edit(d => { d.Info = T.Doc().Info; d.Settings = T.Doc().Settings; d.Foundations.Add(T.F01("F1", 1500)); });
                    await vm.Sizing.RunAsync(new[] { "F1" }, CancellationToken.None);
                    vm.Save(path);
                }
                using (var vm2 = new MainViewModel(new TestProfiles(), ui))
                {
                    vm2.Open(path);
                    Assert.Empty(vm2.Workspace.HistoricalDifferences);                            // same engine: identical
                    var rev = vm2.Workspace.Document.Get("F1").Design!.RevisionId!;
                    var stored = vm2.Repository!.GetRevisionRecord(rev)!;
                    // simulated engine change: the stored record differs from recalculation → reported, not replaced
                    var tampered = ProjectJson.Deserialize<RevisionRecord>(ProjectJson.Serialize(stored));
                    tampered.Rows.First(r => r.Utilization.HasValue).Utilization += 0.01;
                    vm2.Workspace.RestoreResults(_ => tampered);
                    Assert.Single(vm2.Workspace.HistoricalDifferences["F1"]);
                    Assert.Equal(ProjectJson.Serialize(stored), ProjectJson.Serialize(vm2.Repository.GetRevisionRecord(rev)!));
                }
            }
            finally { File.Delete(path); }
        }
    }
}
