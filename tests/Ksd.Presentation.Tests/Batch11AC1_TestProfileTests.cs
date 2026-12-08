using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Optimization;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// Batch 11A-C1 item 6: controlled TEST-ONLY profile access. The production catalogue never offers it unless explicitly allowed; it never
    /// alters the production seed; designs made with it stay PRELIMINARY (never VERIFIED OPTIMUM). Covers acceptance rows 7 (sizing) and 11 (grouping).
    /// </summary>
    public class B11AC1_TestProfileTests
    {
        private static ProjectWorkspace Ws(params FoundationRecord[] recs)
        {
            var d = T.Doc(); d.Foundations.AddRange(recs);
            d.Settings.CodeProfileId = TestOnlyProfile.ProfileId;
            return new ProjectWorkspace(d, new ProductionProfileProvider(allowTestOnly: true));
        }

        [Fact]
        public void Default_catalogue_offers_only_the_production_profile_and_refuses_the_test_profile()
        {
            var p = new ProductionProfileProvider();
            Assert.Equal(new[] { EthEc2015.ProfileId }, p.Available);
            Assert.Throws<KeyNotFoundException>(() => p.Get(TestOnlyProfile.ProfileId));
            var ws = T.Ws(T.F01("F1", 1500));
            var vm = new ProjectSetupViewModel(new ProjectWorkspace(ws.Document, p));
            var row = vm.Fields.Single(x => x.Label == "Code profile");
            row.Value = TestOnlyProfile.ProfileId;
            Assert.Contains("Unknown code profile", row.Error);
            Assert.Equal(EthEc2015.ProfileId, row.Value);
        }

        [Fact]
        public void Allowed_catalogue_adds_a_distinct_test_profile_without_changing_the_production_seed()
        {
            var seedHash = EthEc2015.Seed().Hash;
            var p = new ProductionProfileProvider(allowTestOnly: true);
            Assert.Equal(new[] { EthEc2015.ProfileId, TestOnlyProfile.ProfileId }, p.Available);
            Assert.Equal(seedHash, p.Get(EthEc2015.ProfileId).Hash);
            var test = p.Get(TestOnlyProfile.ProfileId);
            Assert.NotEqual(EthEc2015.ProfileId, test.ProfileId);
            Assert.Contains("test", test.Version, StringComparison.OrdinalIgnoreCase);
            Assert.NotEqual(seedHash, test.Hash);
            var seed = EthEc2015.Seed();
            foreach (var sp in seed.Parameters)
            {
                var tp = test.Parameters.Single(x => x.Id == sp.Id);
                if (sp.Value.HasValue) { Assert.Equal(sp.Value, tp.Value); Assert.Equal(sp.SourceType, tp.SourceType); }
                else
                {
                    Assert.True(tp.Value.HasValue);
                    Assert.Equal(SourceType.PublicObserved, tp.SourceType);   // provisional: never treated as verified
                    Assert.StartsWith("TEST ONLY", tp.Provenance);
                }
            }
        }

        [Fact]
        public void Selecting_the_test_profile_marks_existing_designs_stale_and_shows_the_status()
        {
            var d = T.Doc(); d.Foundations.Add(T.F01("F1", 1500));
            var ws = new ProjectWorkspace(d, new ProductionProfileProvider(allowTestOnly: true));
            ws.Evaluate("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var rec = ws.Document.Get("F1");
            Assert.False(ws.IsStale(rec));
            var row = new ProjectSetupViewModel(ws).Fields.Single(x => x.Label == "Code profile");
            row.Value = TestOnlyProfile.ProfileId;
            Assert.Null(row.Error);
            Assert.Equal(TestOnlyProfile.ProfileId, ws.Profile.ProfileId);
            Assert.True(ws.IsStale(rec));
        }

        [Fact]
        public async Task Row7_sizing_with_the_test_profile_returns_a_preliminary_optimum_never_a_verified_one()
        {
            var ws = Ws(T.F01("F1", 1500));
            var r = (await ws.SizeAsync(new[] { "F1" }, null, CancellationToken.None)).Single();
            Assert.Equal(SizingOutcome.PreliminaryOptimum, r.Outcome);
            Assert.NotNull(r.Best);
            Assert.NotEqual(CandidateClass.VerifiedFeasible, r.Best!.Class);
            Assert.DoesNotContain(r.Counts, kv => kv.Key == CandidateClass.VerifiedFeasible && kv.Value > 0);
        }

        [Fact]
        public async Task Row11_grouping_with_the_test_profile_recommends_a_group()
        {
            var ws = Ws(T.F01("F1", 1500), T.F01("F2", 1450, 6), T.F01("F3", 1550, 12));
            var g = await ws.GroupAsync(null, CancellationToken.None);
            Assert.Contains(g.Groups, x => x.MemberRefs.Count > 1 && x.Status == Ksd.Engineering.Optimization.GroupStatus.Accepted);
            Assert.All(g.Groups.Where(x => x.Common != null), x => Assert.NotEqual(CandidateClass.VerifiedFeasible, x.Common!.Class));
        }
    }
}

namespace Ksd.Presentation.Tests
{
    /// <summary>EV-04 A/C: TEST-ONLY candidate values follow EV-03-PR (D04 face 0.5; H01 rough c 0.40); production seed stays pending.</summary>
    public sealed class EV04_TestOnlyCandidateTests
    {
        [Xunit.Fact]
        public void Test_only_profile_uses_EV03_candidates_and_production_seed_stays_unresolved()
        {
            var seed = Ksd.Domain.CodeProfiles.EthEc2015.Seed();
            var t = TestOnlyProfile.Build(seed);
            Xunit.Assert.Equal(0.5, t.ValueOf("P10"));
            Xunit.Assert.Equal(0.40, t.ValueOf("P31"));
            Xunit.Assert.Null(seed.ValueOf("P10"));
            Xunit.Assert.Null(seed.ValueOf("P31"));
            Xunit.Assert.NotEqual(seed.ProfileId, t.ProfileId);
        }
    }
}
