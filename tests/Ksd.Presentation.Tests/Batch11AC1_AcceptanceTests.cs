using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Optimization;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>Batch 11A-C1 PM acceptance items 4 and 5 at workspace level (no UI validation involved).</summary>
    public class B11AC1_AcceptanceTests
    {
        [Theory]
        [InlineData(-100.0)]
        [InlineData(0.0)]
        public async System.Threading.Tasks.Task Item4_workspace_with_invalid_allowable_pressure_is_blocked_by_the_engine(double qa)
        {
            var ws = T.Ws(T.F01("F1", 1500));
            ws.Edit(d => d.Settings.Geotechnical.AllowablePressureKPa = qa);   // bypasses the setup-page rule (e.g. an old or edited project file)
            var r = ws.Evaluate("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var gt = r.Summary.Rows.Single(x => x.CheckId == GeotechnicalChecks.BearingSls);
            Assert.Equal(CheckStatus.Blocked, gt.Status);
            Assert.NotEqual(DisplayStatus.VerifiedFeasible, ws.Badge(ws.Document.Get("F1")).Status);
            var s = (await ws.SizeAsync(new[] { "F1" }, null, System.Threading.CancellationToken.None)).Single();
            Assert.NotEqual(SizingOutcome.VerifiedOptimum, s.Outcome);
            Assert.NotEqual(SizingOutcome.PreliminaryOptimum, s.Outcome);
        }

        private static bool Overlap(PlanViewModel p, string a, string b) =>
            p.Issues.Any(i => i.Kind == "Overlap" && i.Footings.Contains(a) && i.Footings.Contains(b));

        [Fact]
        public void Item5_plan_coordination_follows_position_and_dimension_changes_without_manual_refresh()
        {
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1500, 4));
            ws.Evaluate("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            ws.Evaluate("F2", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var plan = new PlanViewModel(ws);
            Assert.False(Overlap(plan, "F1", "F2"));                                      // 4.0 m apart, 2.6 m wide

            ws.Edit(d => d.Get("F2").X = 2.0);                                             // move: overlap appears
            Assert.True(Overlap(plan, "F1", "F2"));
            Assert.True(plan.Shapes.Single(s => s.Ref == "F2" && s.Kind == "footing").HasIssue);

            ws.Edit(d => d.Get("F2").X = 4.0);                                             // move back: the stale issue is gone
            Assert.False(Overlap(plan, "F1", "F2"));
            Assert.False(plan.Shapes.Single(s => s.Ref == "F2" && s.Kind == "footing").HasIssue);

            ws.Evaluate("F1", 6000, 6000, 700, new BarSpec(16, 150), new BarSpec(16, 150));   // resize: overlap appears
            Assert.True(Overlap(plan, "F1", "F2"));
            ws.Evaluate("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            Assert.False(Overlap(plan, "F1", "F2"));

            ws.Edit(d => d.Get("F2").RotationDeg = 45);                                    // rotation alone at 4 m: no overlap (corner reach 1.84 m + 1.3 m < 4 m)
            Assert.False(Overlap(plan, "F1", "F2"));
        }
    }
}
