using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>R1-T9 (PO decision P6): Method B (P33/P34) works with the TEST-ONLY profile only; the production profile keeps both values unresolved (CES 149 §9.8.2.2(3) wording not confirmed).</summary>
    public sealed class R1T9_MethodBProfileTests
    {
        private static (FootingDesignResult Result, CodeProfile Profile) Design(string profileId)
        {
            var d = T.Doc(); d.Foundations.Add(T.F01("F1", 1500)); d.Settings.CodeProfileId = profileId;
            var ws = new ProjectWorkspace(d, new ProductionProfileProvider(allowTestOnly: true));
            ws.Evaluate("F1", 2800, 2800, 500, new BarSpec(16, 100), new BarSpec(16, 100));
            return (ws.State("F1")!.Result!, ws.Profile);
        }

        private static CalculationRecord[] Uls(FootingDesignResult r, string id) => r[id]!.Details.Where(x => x.LoadCaseId == "ULS").ToArray();

        [Fact]
        public void Production_profile_keeps_P33_P34_unresolved_and_never_uses_method_B()
        {
            var (r, p) = Design(EthEc2015.ProfileId);
            foreach (var id in new[] { "P33", "P34" })
            {
                Assert.Null(p.Get(id).Value); Assert.Equal(ParameterResolution.Unresolved, p.Get(id).Resolution); Assert.Equal(SourceType.PendingVerification, p.Get(id).SourceType);
            }
            Assert.Equal(CheckStatus.Blocked, r.Summary.Rows.Single(x => x.CheckId == Detailing.AnchorageCheckId).Status);
            Assert.All(Uls(r, Detailing.AnchorageCheckId), x => Assert.Equal(CheckStatus.Blocked, x.Result.Status));
            Assert.DoesNotContain(Uls(r, OneWayShear.CheckId), x => x.Trace.Any(t => t.Symbol == "sigma_A"));
        }

        [Fact]
        public void Test_only_profile_uses_method_B_and_stays_provisional()
        {
            var (r, p) = Design(TestOnlyProfile.ProfileId);
            Assert.Equal(0.15, p.Get("P33").Value); Assert.Equal(0.9, p.Get("P34").Value);
            Assert.All(new[] { "P33", "P34" }, id => { Assert.Equal(ParameterResolution.Provisional, p.Get(id).Resolution); Assert.StartsWith("TEST ONLY", p.Get(id).Provenance); });
            Assert.Contains(Uls(r, OneWayShear.CheckId), x => x.Trace.Any(t => t.Symbol == "sigma_A"));
            Assert.Contains(Uls(r, Detailing.AnchorageCheckId), x => x.Trace.Any(t => t.Symbol == "z_e"));
            Assert.NotEqual(CheckStatus.Pass, r.Summary.Rows.Single(x => x.CheckId == Detailing.AnchorageCheckId).Status);
            Assert.False(r.Summary.FinalPass);
        }
    }
}
