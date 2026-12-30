using System;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Integration.Import;
using Ksd.Presentation;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// R1-T3j ruling 1 (PM log 2026-12-30 19:20): a combination containing a nonlinear case is "Not importable: nonlinear results are outside
    /// R1", untickable, and refused if forced. The fixture is the T-009 run 9B snapshot (evidence/r1-009-native/9B): NLS1 = one nonlinear
    /// static (P-Delta) case, final state only, one row per support.
    /// </summary>
    public sealed class T3j_NonlinearImportTests
    {
        private static string Root()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "KSD.FoundationDesigner.sln"))) d = d.Parent;
            return d!.FullName;
        }

        private static string T009Json() => File.ReadAllText(Directory.GetFiles(Path.Combine(Root(), "evidence/r1-009-native/9B"), "isolated-reactions-*.json").Single());

        /// <summary>The 9B snapshot as a T3j extraction writes it: NLS1 and NLM1 contain nonlinear cases, the others are linear.</summary>
        private static string T009WithLinearity()
        {
            var s = SnapshotReader.Parse(T009Json());
            foreach (var c in s.Combinations)
            {
                bool nl = c.Name == "NLS1" || c.Name == "NLM1";
                c.LinearOnly = !nl;
                c.LinearityNote = nl ? $"nonlinear results are outside R1: {(c.Name == "NLS1" ? "NLSTAT" : "NLMULTI")} (NonlinearStatic)" : "linear cases: Dead, Live";
            }
            return ReactionSnapshotJson.Serialize(s);
        }

        private static ImportViewModel Load(string json)
        {
            var vm = new ImportViewModel(new ProjectWorkspace(T.Doc(), new TestProfiles()), new ScriptedUi());
            vm.LoadText(json);
            return vm;
        }

        [Fact]
        public void A_final_state_nonlinear_combination_is_listed_not_importable_and_cannot_be_ticked()
        {
            var vm = Load(T009WithLinearity());
            var c = vm.Session.Combinations.ToDictionary(x => x.Name);
            Assert.Equal(1, c["NLS1"].MaxRowsPerSupport);                          // one row: before T3j it was "Importable" (T-009 finding 1)
            Assert.Equal("Not importable: nonlinear results are outside R1", c["NLS1"].R1Status);
            Assert.False(c["NLS1"].CanInclude);
            c["NLS1"].Include = true; Assert.False(c["NLS1"].Include);
            Assert.Equal("NLS1 cannot be included: nonlinear results are outside R1 (nonlinear results are outside R1: NLSTAT (NonlinearStatic)).", c["NLS1"].IncludeMessage);
            Assert.Equal("Not importable: nonlinear results are outside R1", c["NLM1"].R1Status);   // nonlinear wins over the row count
            Assert.Equal("Importable (engineer confirmation required)", c["ULS1"].R1Status);
            Assert.True(c["ULS1"].CanInclude);
            Assert.StartsWith("Not importable: 2 rows per support", c["RSA1"].R1Status);
            Assert.Contains("Results of nonlinear analyses", vm.Session.RsaNotice);
        }

        [Fact]
        public void A_forced_nonlinear_mapping_is_refused_by_the_import()
        {
            var snap = SnapshotReader.Parse(T009WithLinearity());
            var nls1 = snap.Combinations.Single(x => x.Name == "NLS1");
            Assert.StartsWith("Not importable: nonlinear results are outside R1", ReactionImport.NonlinearRefusal(nls1, snap));
            Assert.Null(ReactionImport.NonlinearRefusal(snap.Combinations.Single(x => x.Name == "ULS1"), snap));
        }

        [Fact]
        public void An_isolated_copy_snapshot_without_linearity_is_not_importable_and_a_test_fixture_without_it_is_unchanged()
        {
            var vm = Load(T009Json());   // written before T3j: no linearOnly
            var c = vm.Session.Combinations.ToDictionary(x => x.Name);
            Assert.All(c.Values.Where(x => x.Concurrent), x => Assert.Equal("Not importable: nonlinear results are outside R1", x.R1Status));
            Assert.Contains("was not determined", c["ULS1"].IncludeMessage);
            var sim = Load(T.SnapshotJson());   // simulated fixture (no isolated run): unchanged
            Assert.Equal("Importable (engineer confirmation required)", sim.Session.Combinations.Single(x => x.Name == "ULS1").R1Status);
        }

        [Fact]
        public void The_linearity_survives_the_snapshot_json_round_trip()
        {
            var s = SnapshotReader.Parse(T009WithLinearity());
            Assert.False(s.Combinations.Single(x => x.Name == "NLS1").LinearOnly);
            Assert.True(s.Combinations.Single(x => x.Name == "ULS1").LinearOnly);
            Assert.Equal("linear cases: Dead, Live", s.Combinations.Single(x => x.Name == "ULS1").LinearityNote);
            Assert.Null(SnapshotReader.Parse(T009Json()).Combinations.First().LinearOnly);
        }
    }
}
