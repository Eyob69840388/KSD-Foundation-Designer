using System;
using System.IO;
using System.Linq;
using Ksd.Domain.CodeProfiles;
using Ksd.Presentation;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// EV-04C-I02 Task 2 (F-EV04-1): opening an incompatible project (TEST-ONLY project in the production app) is rejected before any
    /// application state changes; the current project stays fully usable without restarting. TEST-ONLY restrictions are unchanged.
    /// </summary>
    public sealed class EV04C_I02_ProjectOpenRecoveryTests
    {
        private static string SaveTestOnlyProject()
        {
            var path = T.TempFile();
            using var vm = new MainViewModel(new ProductionProfileProvider(allowTestOnly: true), new ScriptedUi());
            vm.Workspace.Edit(d => { d.Info = T.Doc().Info; d.Info.Name = "TEST-ONLY project"; d.Settings = T.Doc().Settings; d.Settings.CodeProfileId = TestOnlyProfile.ProfileId; d.Foundations.Add(T.F01("F-1", 1500)); });
            Assert.NotNull(vm.Save(path));
            return path;
        }

        private static string SaveProductionProject(string name, params string[] refs)
        {
            var path = T.TempFile();
            using var vm = new MainViewModel(new ProductionProfileProvider(), new ScriptedUi());
            vm.Workspace.Edit(d => { d.Info = T.Doc().Info; d.Info.Name = name; d.Settings = T.Doc().Settings; foreach (var r in refs) d.Foundations.Add(T.F01(r, 1500)); });
            Assert.NotNull(vm.Save(path));
            return path;
        }

        [Fact]
        public void Rejected_test_only_project_preserves_the_unsaved_current_project_and_its_state()
        {
            var testOnly = SaveTestOnlyProject();
            try
            {
                var ui = new ScriptedUi();
                using var vm = new MainViewModel(new ProductionProfileProvider(), ui);
                vm.Workspace.Edit(d => { d.Info.Name = "Current"; d.Foundations.Add(T.F01("A", 1500)); });
                var ws = vm.Workspace; var doc = ws.Document; var setup = vm.Setup; var status = vm.StatusLine; var page = vm.CurrentPage;
                Assert.True(ws.HasUnsavedChanges);

                vm.Open(testOnly);

                Assert.Contains(ui.Messages, m => m.StartsWith("Could not open the project: Code profile 'ETH-EC-2015-TEST-ONLY' is not available.", StringComparison.Ordinal));
                Assert.Same(ws, vm.Workspace); Assert.Same(doc, vm.Workspace.Document); Assert.Same(setup, vm.Setup);
                Assert.True(vm.Workspace.HasUnsavedChanges);                                     // dirty state preserved
                Assert.Equal(status, vm.StatusLine); Assert.Equal(page, vm.CurrentPage);
                Assert.Null(vm.ProjectPath); Assert.Empty(vm.RevisionHistory);
                Assert.Equal(EthEc2015.ProfileId, vm.Workspace.Profile.ProfileId);
                Assert.False(B11AC1_FileLockTests.HeldOpen(testOnly));                          // rejected file not left open

                // immediate editing works and the status line follows (previously: "unexpected error" on every edit)
                vm.Workspace.Edit(d => d.Foundations.Add(T.F01("B", 1500)));
                Assert.Contains("Current | 2 foundation(s)", vm.StatusLine);
                Assert.Contains("profile ETH-EC-2015", vm.StatusLine);
            }
            finally { File.Delete(testOnly); }
        }

        [Fact]
        public void Rejection_keeps_the_saved_project_repository_and_revisions_usable()
        {
            var testOnly = SaveTestOnlyProject(); var good = SaveProductionProject("Saved current", "A");
            try
            {
                var ui = new ScriptedUi();
                using var vm = new MainViewModel(new ProductionProfileProvider(), ui);
                vm.Open(good);
                var repo = vm.Repository; var history = vm.RevisionHistory.Count; var status = vm.StatusLine;
                Assert.False(vm.Workspace.HasUnsavedChanges);

                vm.Open(testOnly);

                Assert.Same(repo, vm.Repository); Assert.Equal(good, vm.ProjectPath);
                Assert.Equal(history, vm.RevisionHistory.Count); Assert.Equal(status, vm.StatusLine);
                Assert.False(vm.Workspace.HasUnsavedChanges);
                vm.Workspace.Edit(d => d.Info.Name = "Saved current (edited)");
                Assert.NotNull(vm.Save());                                                      // repository still open and writable
                Assert.Contains("saved", vm.StatusLine);
            }
            finally { File.Delete(testOnly); File.Delete(good); }
        }

        [Fact]
        public void After_rejection_new_and_open_of_a_compatible_project_work_without_restart()
        {
            var testOnly = SaveTestOnlyProject(); var other = SaveProductionProject("Other", "X", "Y");
            try
            {
                var ui = new ScriptedUi();
                using var vm = new MainViewModel(new ProductionProfileProvider(), ui);
                vm.Open(testOnly);
                vm.Open(other);
                Assert.Equal(other, vm.ProjectPath);
                Assert.Equal(new[] { "X", "Y" }, vm.Workspace.Document.Foundations.Select(f => f.Ref).ToArray());
                Assert.Contains("Other | 2 foundation(s)", vm.StatusLine);
                vm.Open(testOnly);
                vm.New();
                Assert.Null(vm.ProjectPath);
                Assert.Empty(vm.Workspace.Document.Foundations);
                vm.Workspace.Edit(d => d.Foundations.Add(T.F01("N", 1500)));
                Assert.Contains("1 foundation(s)", vm.StatusLine);
                Assert.False(B11AC1_FileLockTests.HeldOpen(other));                             // previous repository released by New
            }
            finally { File.Delete(testOnly); File.Delete(other); }
        }

        [Fact]
        public void Test_only_restrictions_are_unchanged()
        {
            var testOnly = SaveTestOnlyProject();
            try
            {
                Assert.DoesNotContain(TestOnlyProfile.ProfileId, new ProductionProfileProvider().Available);
                Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => new ProductionProfileProvider().Get(TestOnlyProfile.ProfileId));
                var ui = new ScriptedUi();
                using var vm = new MainViewModel(new ProductionProfileProvider(allowTestOnly: true), ui);   // explicitly allowed: opens, still TEST-ONLY
                vm.Open(testOnly);
                Assert.Equal(TestOnlyProfile.ProfileId, vm.Workspace.Profile.ProfileId);
                Assert.Contains("TEST ONLY, NOT FOR PRODUCTION", vm.StatusLine);
            }
            finally { File.Delete(testOnly); }
        }
    }
}
