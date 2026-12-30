using System.Linq;
using Ksd.Abstractions;
using Ksd.Engineering.Geotechnical;
using Ksd.Integration.Import;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>R1-T3j ruling 1: ReactionImport.Map refuses a nonlinear combination even when the engineer maps it.</summary>
    public sealed class R1T3j_NonlinearImportTests
    {
        private static ReactionSnapshot Snap(bool? linear, bool isolated)
        {
            var s = B6.Snap("kN_m_C", new[] { new SourceSupport("1", 10, 20, 0, B6.Fixed, false) }, new[] { B6.Lin("NLS1") },
                new[] { new SourceReactionRow("1", "NLS1", "", 0, -50, 0, 1500, 0, -160, 0) });
            s.Combinations[0].LinearOnly = linear;
            s.Combinations[0].LinearityNote = linear == false ? "nonlinear results are outside R1: NLSTAT (NonlinearStatic)" : "";
            if (isolated) s.IsolatedRun = new IsolatedRunRecord { RunId = "r" };
            return s;
        }

        [Theory]
        [InlineData(false, true, true)]
        [InlineData(false, false, true)]
        [InlineData(null, true, true)]     // isolated copy, linearity not determined: refused
        [InlineData(null, false, false)]   // fixture source without the information: unchanged
        [InlineData(true, true, false)]
        public void A_mapped_nonlinear_combination_is_refused(bool? linear, bool isolated, bool refused)
        {
            var imp = ReactionImport.Map(Snap(linear, isolated), B6.F01(), new[] { B6.Map("NLS1", DesignSituation.ULS) });
            var blocked = imp.Findings.Any(f => f.Severity == ImportSeverity.Blocked && f.Combination == "NLS1" && f.Message.StartsWith("Not importable:"));
            Assert.Equal(refused, blocked);
            Assert.Equal(!refused, imp.ActionsAtBase.ContainsKey("NLS1"));
        }
    }
}
