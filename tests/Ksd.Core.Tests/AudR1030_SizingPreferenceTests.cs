using System.Linq;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>AUD-R1-030 (PO decision of 2026-12-21): automatic sizing prefers overhang/h ≤ 2.0 and leaves it only when nothing inside is feasible.</summary>
    public sealed class AudR1030_SizingPreferenceTests
    {
        private static F01ColumnFootingModel M(string id = "F1", double n = 1500) => B8.F01(id, 0.5, n, ("ULS", 1.4 * n));
        private static SizingPreferences Pref(double maxH = 1500) => new SizingPreferences { Mode = PlanMode.Square, MaxThicknessMm = maxH };

        [Fact]
        public void An_inside_footing_is_preferred_to_a_lighter_one_outside()
        {
            var m = M(); var r = FootingSizer.Size(m, Pref());
            Assert.Equal(0, B8.Outside(m, r.Best!)); Assert.Equal(600, r.Best!.ThicknessMm);          // (2800 − 500)/2/2.0 = 575 → 600 mm
            var b = new BarLayer(16, 100); var light = B8.At(m, Pref(), 2800, 2800, 500, b, b);
            Assert.Equal(CandidateClass.PreliminaryScreening, light.Class); Assert.True(light.ConcreteM3 < r.Best.ConcreteM3);
            Assert.True(r.OptimalityEstablished);
            Assert.Contains(r.Messages, x => x.Contains("overhang/h ≤ 2.0 are preferred"));
            Assert.DoesNotContain(r.Best.Result!.Sets.SelectMany(s => s.Details).SelectMany(d => d.Result.MissingInputs), x => x.Contains("FEM required"));
        }

        [Fact]
        public void The_search_goes_outside_only_when_nothing_inside_is_feasible()
        {
            var m = M(); var r = FootingSizer.Size(m, Pref(500));                                       // h ≤ 500 mm: overhang/h = 2.3
            Assert.Equal(SizingOutcome.PreliminaryOptimum, r.Outcome);
            Assert.Equal("L2800-B2800-h500-X16@100-Y16@100", r.Best!.Id);                              // the result before the preference
            Assert.Equal(1, B8.Outside(m, r.Best)); Assert.True(r.OptimalityEstablished);
            Assert.Contains(r.Messages, x => x.Contains("No footing with overhang/h ≤ 2.0 is feasible") && x.Contains("FEM required"));
        }

        [Fact]
        public void Locked_dimensions_outside_the_limit_are_respected()
        {
            var p = Pref(); p.LockedLMm = p.LockedBMm = 2800; p.LockedThicknessMm = 500; var r = FootingSizer.Size(M(), p);
            Assert.Equal(500, r.Best!.ThicknessMm); Assert.Contains(r.Messages, x => x.Contains("FEM required"));
        }

        [Fact]
        public void A_group_prefers_a_common_footing_inside_for_every_member()
        {
            var ms = new[] { M("G1", 1500), M("G2", 1450) };
            var g = FootingGrouper.Group(ms.Select(x => new GroupingMember(x, Pref(), FootingSizer.Size(x, Pref()))).ToList(), new GroupingPreferences());
            var common = Assert.Single(g.Groups, x => x.MemberRefs.Count == 2);
            Assert.All(ms, m => Assert.Equal(0, B8.Outside(m, common.Common!)));
        }

        [Fact]
        public void A_member_floor_does_not_hide_a_common_footing_outside()
        {
            // the floor (a preferred, heavier inside optimum of a member) must not remove lighter candidates outside
            var m = M(); var pref = Pref(500); var inside = FootingSizer.Size(m, Pref()).Best!;
            var plans = FootingSizer.Plans(m, m.Support(), pref, new()); var hs = FootingSizer.Thicknesses(m, pref, new());
            var r = FootingSizer.Search(new FootingModuleModel[] { m }, pref, plans, hs, new(), Quantities.Key(pref, inside.ConcreteM3, inside.SteelKg));
            Assert.Equal("L2800-B2800-h500-X16@100-Y16@100", r.Best!.Id);
        }
    }
}
