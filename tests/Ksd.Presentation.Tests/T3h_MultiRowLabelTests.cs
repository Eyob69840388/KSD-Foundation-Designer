using System;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Presentation;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// R1-T3h (PM log 2026-12-30 00:10, item 3): a combination with more than one result row per support (Max/Min, steps) is shown as
    /// "Not importable: n rows per support (R1 allows one)", not "Importable". Fixture like row L of the native test: 5 real supports,
    /// linear additive combinations, some with Max and Min rows.
    /// </summary>
    public sealed class T3h_MultiRowLabelTests
    {
        private static string RowLLike()
        {
            var fx = new[] { true, true, true, true, true, true };
            var sup = Enumerable.Range(1, 5).Select(i => new SourceSupport("S" + i, 6.0 * i, 0, 0, fx, false)).ToArray();
            var combos = new[]
            {
                new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"),     // one row per support: importable
                new SourceCombination("ULS-EQ", SourceComboType.LinearAdditive, "0"),   // Max and Min per support (seismic case inside)
                new SourceCombination("ULS-MIX", SourceComboType.LinearAdditive, "0"),  // one row at S1..S4, Max/Min/Step at S5
                new SourceCombination("SLS-NONE", SourceComboType.LinearAdditive, "0"), // not selected for output
            };
            var rows = sup.Select(s => new SourceReactionRow(s.Name, "ULS1", "", 0, 0, 0, 1000, 0, 0, 0))
                .Concat(sup.SelectMany(s => new[] { new SourceReactionRow(s.Name, "ULS-EQ", "Max", 0, 0, 0, 1200, 0, 0, 0), new SourceReactionRow(s.Name, "ULS-EQ", "Min", 0, 0, 0, 800, 0, 0, 0) }))
                .Concat(sup.Take(4).Select(s => new SourceReactionRow(s.Name, "ULS-MIX", "", 0, 0, 0, 900, 0, 0, 0)))
                .Concat(new[] { "Max", "Min", "Step" }.Select(t => new SourceReactionRow("S5", "ULS-MIX", t, 0, 0, 0, 900, 0, 0, 0)))
                .ToArray();
            var s0 = new ReactionSnapshot(new SourceIdentity("ETABS", "22.7.0", 22.7, @"D:\KSD-T3h\disposable.EDB", true, "kN_m_C", new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc)),
                "test", sup, combos, rows, new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc)) { Origin = "simulated" };
            return ReactionSnapshotJson.Serialize(s0);
        }

        [Fact]
        public void Combinations_with_more_than_one_row_per_support_are_labelled_not_importable()
        {
            var vm = new ImportViewModel(new ProjectWorkspace(T.Doc(), new TestProfiles()), new ScriptedUi());
            vm.LoadText(RowLLike());
            var c = vm.Session.Combinations.ToDictionary(x => x.Name);
            Assert.Equal("Importable (engineer confirmation required)", c["ULS1"].R1Status);
            Assert.Equal("Not importable: 2 rows per support (R1 allows one)", c["ULS-EQ"].R1Status);
            Assert.Equal("Not importable: 3 rows per support (R1 allows one)", c["ULS-MIX"].R1Status);   // the worst support counts
            Assert.Equal("No result rows: not selected for output or not analysed", c["SLS-NONE"].R1Status);
            Assert.Equal(1, c["ULS1"].MaxRowsPerSupport); Assert.Equal(2, c["ULS-EQ"].MaxRowsPerSupport);
            Assert.DoesNotContain(vm.Session.Combinations, x => x.MaxRowsPerSupport > 1 && x.R1Status.StartsWith("Importable"));
        }
    }
}
