using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>R1-T2c (PM instruction of 2026-12-21): the engineer allows overhang/h > 2.0 for one footing.</summary>
    public sealed class R1T2c_ThinnerFootingTests
    {
        private static F01ColumnFootingModel M(string id = "F1", double n = 1500) => B8.F01(id, 0.5, n, ("ULS", 1.4 * n));
        private static SizingPreferences Pref(bool allow, PlanMode mode = PlanMode.Square) => new SizingPreferences { Mode = mode, AllowOutsideAnalyticalDomain = allow };

        [Fact]
        public void On_gives_the_thinner_optimum_and_flags_it()
        {
            Assert.False(new SizingPreferences().AllowOutsideAnalyticalDomain);                      // off by default
            var m = M(); var off = FootingSizer.Size(m, Pref(false)); var on = FootingSizer.Size(m, Pref(true));
            Assert.Equal(600, off.Best!.ThicknessMm); Assert.DoesNotContain(off.Messages, x => x.Contains("allowed by the engineer"));
            Assert.Equal("L2800-B2800-h500-X16@100-Y16@100", on.Best!.Id);                           // the optimum before the preference of AUD-R1-030
            Assert.True(on.OptimalityEstablished); Assert.True(on.Best.ConcreteM3 < off.Best.ConcreteM3);
            Assert.Contains(on.Messages, x => x.Contains("allowed by the engineer for F1") && x.Contains("FEM required") && x.Contains("NOT VERIFIED"));
            Assert.DoesNotContain(on.Messages, x => x.Contains("are preferred") || x.Contains("No footing with overhang"));
        }

        [Fact]
        public void On_never_gives_a_final_PASS_outside_the_limit()
        {
            var r = FootingSizer.Size(M(), Pref(true)); var res = r.Best!.Result!; int n = 0;
            Assert.Equal(CandidateClass.PreliminaryScreening, r.Best.Class); Assert.Equal(SizingOutcome.PreliminaryOptimum, r.Outcome);
            foreach (var s in res.Sets.Where(s => AnalyticalDomain.PressureChecks.Contains(s.CheckId)))
            {
                Assert.All(s.Details, d => Assert.NotEqual(CheckStatus.Pass, d.Result.Status));
                foreach (var d in s.Details.Where(d => d.Result.Utilization.HasValue)) { n++; Assert.Equal(CheckStatus.NotVerified, d.Result.Status); Assert.Contains("FEM required", d.Result.Reason); }
            }
            Assert.True(n > 5);
            Assert.NotEqual(CheckStatus.Pass, res.Summary.Verdict);
        }

        [Fact]
        public void On_agrees_with_brute_force_by_quantity_only()
        {
            var m = M("O1");
            var p = new SizingPreferences
            {
                Mode = PlanMode.Square, MinLMm = 2700, MinBMm = 2700, MaxLMm = 3000, MaxBMm = 3000, MinThicknessMm = 450, MaxThicknessMm = 600,
                BarDiameters = new double[] { 12, 16 }, SpacingsMm = new double[] { 100, 150 }, AllowOutsideAnalyticalDomain = true,
            };
            SizingCandidate? best = null;
            foreach (var L in new[] { 2700.0, 2800, 2900, 3000 }) foreach (var h in new[] { 450.0, 500, 550, 600 })
                foreach (var (x, y) in FootingSizer.BarPairs(p))
                {
                    var c = B8.At(m, p, L, L, h, x, y);
                    if (c.Class == CandidateClass.PreliminaryScreening && (best == null || Quantities.Key(p, c.ConcreteM3, c.SteelKg).CompareTo(Quantities.Key(p, best.ConcreteM3, best.SteelKg)) < 0)) best = c;
                }
            Assert.Equal(best!.Id, FootingSizer.Size(m, p).Best!.Id);
        }

        [Fact]
        public void On_without_a_lighter_footing_outside_changes_nothing()
        {
            // the thickness is locked so that every plan in the domain is inside the limit
            var a = Pref(false); var b = Pref(true); a.LockedThicknessMm = b.LockedThicknessMm = 900; a.MaxLMm = a.MaxBMm = b.MaxLMm = b.MaxBMm = 3200;
            var x = FootingSizer.Size(M(), a); var y = FootingSizer.Size(M(), b);
            Assert.Equal(x.Best!.Id, y.Best!.Id); Assert.Equal(x.Messages, y.Messages); Assert.Equal(x.PipelineEvaluations, y.PipelineEvaluations);
        }

        [Theory]   // a common footing outside needs the declaration of every member that it is outside for
        [InlineData(false, false, false)]
        [InlineData(true, false, false)]
        [InlineData(true, true, true)]
        public void A_group_goes_outside_only_when_every_member_allows_it(bool first, bool second, bool outside)
        {
            var ms = new[] { (M("G1", 1500), first), (M("G2", 1450), second) };
            var g = FootingGrouper.Group(ms.Select(x => new GroupingMember(x.Item1, Pref(x.Item2), FootingSizer.Size(x.Item1, Pref(x.Item2)))).ToList(), new GroupingPreferences { MaxMaterialIncrease = 1 });
            var common = Assert.Single(g.Groups, x => x.MemberRefs.Count == 2).Common!;
            Assert.Equal(outside ? 1 : 0, B8.Outside(ms[0].Item1, common));
        }
    }
}
