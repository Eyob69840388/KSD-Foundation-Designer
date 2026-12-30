using System;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// R1-T3j (PM log 2026-12-30 19:20). Ruling 1: R1 imports results of linear analyses only; every combination containing a nonlinear case
    /// (nested combinations expanded) is marked not importable. Ruling 2: after File > Save the live session reports &lt;name&gt;.$et; KSD uses
    /// the saved &lt;name&gt;.EDB beside it if it is at least as new, and never opens the .$et.
    /// </summary>
    public sealed partial class CI4_IsolatedCopyTests
    {
        private static SourceCombination Combo(IsolatedCopyResult r, string n) => r.Snapshot!.Combinations.Single(c => c.Name == n);

        // ------------------------------------------------------------------ ruling 1
        [Fact]
        public void T3j_all_linear_combinations_are_marked_linear_and_the_log_says_so()
        {
            var (r, l) = Run(Live());
            Assert.Equal(Verdict.Pass, r.Verdict);
            Assert.All(r.Snapshot!.Combinations, c => Assert.True(c.LinearOnly));
            Assert.Equal("linear cases: Dead, Live", Combo(r, "ULS1").LinearityNote);
            Assert.Equal("linear cases: Dead, Live", Combo(r, "ENV1").LinearityNote);   // nested ULS1 + SLS1 expanded
            Assert.Contains(r.Log, x => x == "Load case types: all 4 linear.");
            Assert.Equal(new[] { "ENV1", "SLS1", "ULS1" }, l.Session.ItemCalls.OrderBy(x => x));   // each combination read once (memo)
        }

        [Theory]
        [InlineData("NonlinearStatic")]          // NLS1 of T-009: P-Delta static, final state only
        [InlineData("NonlinearHistory")]
        [InlineData("NonlinearDynamic")]
        [InlineData("StagedConstruction")]
        [InlineData("NonlinearStagedConstruction")]
        public void T3j_a_combination_containing_a_nonlinear_case_directly_or_nested_is_not_linear(string type)
        {
            var (r, _) = Run(Live(), x =>
            {
                x.Session.CaseTypes["NLSTAT"] = type;
                x.Session.ComboItems["ULS1"] = new[] { new SourceComboItem("Dead", false), new SourceComboItem("NLSTAT", false) };
            });
            Assert.Equal(Verdict.Pass, r.Verdict);   // the run reads everything; the import refuses (ruling 1: listed, not importable)
            Assert.False(Combo(r, "ULS1").LinearOnly);
            Assert.Equal($"nonlinear results are outside R1: NLSTAT ({type})", Combo(r, "ULS1").LinearityNote);
            Assert.False(Combo(r, "ENV1").LinearOnly);                            // ENV1 contains ULS1
            Assert.True(Combo(r, "SLS1").LinearOnly);
            Assert.Contains(r.Log, x => x.StartsWith($"Load case types: not linear (outside R1): NLSTAT ({type}). Combinations containing them: ENV1, ULS1"));
            Assert.Contains("\"linearOnly\": false", r.SnapshotJson);
        }

        [Fact]
        public void T3j_unknown_or_unreadable_types_unreadable_items_cycles_and_unknown_nested_combinations_are_not_importable()
        {
            var (r, _) = Run(Live(), x =>
            {
                x.Session.CaseTypes["Live"] = "rc=1";                                       // GetTypeOAPI failed
                x.Session.CaseTypes["Dead"] = "SteadyState";                                // not known to be linear
            });
            Assert.Equal("nonlinear results are outside R1: Dead (type SteadyState not known to be linear); Live (type rc=1 not known to be linear)", Combo(r, "SLS1").LinearityNote);
            var (r2, _) = Run(Live(), x => x.Session.FailItems.Add("SLS1"));
            Assert.False(Combo(r2, "SLS1").LinearOnly); Assert.Contains("the cases of SLS1 could not be read", Combo(r2, "SLS1").LinearityNote);
            Assert.False(Combo(r2, "ENV1").LinearOnly); Assert.True(Combo(r2, "ULS1").LinearOnly);
            var (r3, _) = Run(Live(), x => x.Session.ComboItems["ULS1"] = new[] { new SourceComboItem("Dead", false), new SourceComboItem("ENV1", true) });
            Assert.False(Combo(r3, "ULS1").LinearOnly); Assert.False(Combo(r3, "ENV1").LinearOnly);
            Assert.Contains("contains itself", Combo(r3, "ENV1").LinearityNote + Combo(r3, "ULS1").LinearityNote);
            var (r4, _) = Run(Live(), x => x.Session.ComboItems["SLS1"] = new[] { new SourceComboItem("GONE", true) });
            Assert.Contains("nested combination GONE is unknown", Combo(r4, "SLS1").LinearityNote);
            var (r5, _) = Run(Live(), x => x.Session.ComboItems["SLS1"] = new SourceComboItem[0]);
            Assert.Contains("SLS1 has no cases", Combo(r5, "SLS1").LinearityNote);
            var (r6, _) = Run(Live(), x => x.Session.ComboItems["SLS1"] = new[] { new SourceComboItem("Wind", false) });   // case not in the type list
            Assert.Contains("Wind (type not read)", Combo(r6, "SLS1").LinearityNote);
        }

        [Theory]
        [InlineData("LinearStatic", SourceCaseKind.Linear)]
        [InlineData("LinearStaticMultiStep", SourceCaseKind.Linear)]
        [InlineData("LinearHistory", SourceCaseKind.Linear)]
        [InlineData("Modal", SourceCaseKind.Linear)]
        [InlineData("ModalEigen", SourceCaseKind.Linear)]
        [InlineData("ResponseSpectrum", SourceCaseKind.Linear)]
        [InlineData("NonlinearStatic", SourceCaseKind.Nonlinear)]
        [InlineData("nonlinearhistory", SourceCaseKind.Nonlinear)]
        [InlineData("StagedConstruction", SourceCaseKind.Nonlinear)]
        [InlineData("MovingLoad", SourceCaseKind.Unknown)]
        [InlineData("", SourceCaseKind.Unknown)]
        [InlineData("rc=1", SourceCaseKind.Unknown)]
        public void T3j_case_type_classification(string raw, SourceCaseKind kind) => Assert.Equal(kind, SourceLoadCase.Classify(raw));

        // ------------------------------------------------------------------ ruling 2
        private LiveSelection LiveEt() { var l = Live(); l.ModelPath = Path.ChangeExtension(_model, ".$et"); return l; }

        [Fact]
        public void T3j_after_file_save_the_et_path_resolves_to_the_saved_edb_and_the_et_is_never_opened()
        {
            var (r, l) = Run(LiveEt());   // the fixture's .$et and .EDB have the same timestamp ("at or after")
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.Equal(_model, r.Run.OriginalModelPath);
            Assert.Equal(_model, r.Snapshot!.Identity.ModelPath);
            Assert.EndsWith("B06-F01-EV04.EDB", l.Session.Opened);
            Assert.StartsWith(_runs, l.Session.Opened);
            Assert.Contains(r.Log, x => x.StartsWith("The live session reports the temporary file B06-F01-EV04.$et (after File > Save); KSD uses the saved model " + _model));
            AssertOriginalUntouched(); AssertNoRunFolderLeft();
        }

        [Fact]
        public void T3j_an_et_newer_than_the_edb_is_blocked_before_anything_is_copied()
        {
            File.SetLastWriteTimeUtc(Path.ChangeExtension(_model, ".$et"), new DateTime(2026, 12, 30, 15, 0, 0, DateTimeKind.Utc));
            _originalState = Snapshot();
            var (r, l) = Run(LiveEt());
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("which is newer than the saved model B06-F01-EV04.EDB", r.Reason);
            Assert.EndsWith(IsolatedCopyExtraction.SaveAsEdb, r.Reason);
            Assert.Equal("Save the model as .EDB (File > Save) and run the analysis, then import.", IsolatedCopyExtraction.SaveAsEdb);
            Assert.Equal(0, l.Starts);
            AssertOriginalUntouched(); AssertNoRunFolderLeft();
        }

        [Fact]
        public void T3j_an_et_without_a_saved_edb_is_blocked()
        {
            var live = Live(); live.ModelPath = Path.Combine(_dir, "model", "Unsaved.$et");
            File.WriteAllText(live.ModelPath, "temp");
            _originalState = Snapshot();
            var (r, l) = Run(live);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("no saved model Unsaved.EDB is beside it", r.Reason);
            Assert.EndsWith(IsolatedCopyExtraction.SaveAsEdb, r.Reason);
            Assert.Equal(0, l.Starts);
            AssertOriginalUntouched(); AssertNoRunFolderLeft();
        }

        [Fact]
        public void T3j_an_et_path_still_needs_a_locked_live_model()
        {
            var live = LiveEt(); live.Locked = false;
            var (r, l) = Run(live);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.StartsWith("The live model is not locked", r.Reason);
            Assert.Equal(0, l.Starts);
        }
    }
}
