using System.Linq;
using Ksd.Abstractions;
using Ksd.Engineering.Geotechnical;
using Ksd.Integration.Import;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>R1-T3h item 3: the import refuses a linear additive combination with Max/Min rows per support; the UI label now says the same.</summary>
    public sealed class R1T3h_MultiRowImportTests
    {
        [Fact]
        public void A_linear_additive_combination_with_max_and_min_rows_per_support_is_not_imported()
        {
            var s = B6.Snap("kN_m_C", new[] { new SourceSupport("1", 10, 20, 0, B6.Fixed, false) }, new[] { B6.Lin("ULS1"), B6.Lin("ULS-EQ") }, new[]
            {
                new SourceReactionRow("1", "ULS1", "", 0, 0, 0, 2000, 0, 0, 0),
                new SourceReactionRow("1", "ULS-EQ", "Max", 0, 0, 0, 2400, 0, 0, 0),
                new SourceReactionRow("1", "ULS-EQ", "Min", 0, 0, 0, 1600, 0, 0, 0),
            });
            var imp = ReactionImport.Map(s, B6.Ack(B6.F01(), "ULS1"), new[] { B6.Map("ULS-EQ", DesignSituation.ULS) });
            Assert.False(imp.Complete);
            Assert.Contains(imp.Findings, f => f.Severity == ImportSeverity.Blocked && f.Combination == "ULS-EQ" && f.Message.Contains("2 result rows (step types Max/Min)"));
            Assert.False(imp.ActionsAtBase.ContainsKey("ULS-EQ"));
        }
    }
}
