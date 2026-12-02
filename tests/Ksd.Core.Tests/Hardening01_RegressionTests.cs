using System;
using Ksd.Domain.Tolerances;
using Ksd.Engineering.Actions;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>Batch 01 final numerical hardening (PM review of 6c60324): H1–H3.</summary>
    public sealed class Hardening01_RegressionTests
    {
        // ---------------- H1: mesh convergence non-finite relative change from finite inputs
        [Fact]
        public void H1_difference_overflow_from_finite_inputs_is_undecidable()
        {
            var r = ToleranceRegistry.CheckMeshConvergence(new[] { 1.0, double.MaxValue, -double.MaxValue });
            Assert.Equal(ComparisonOutcome.Undecidable, r.Outcome);
            Assert.Contains("overflows", r.Detail);
        }

        [Fact]
        public void H1_division_overflow_by_tiny_previous_value_is_undecidable()
        {
            var r = ToleranceRegistry.CheckMeshConvergence(new[] { 1.0, double.Epsilon, 1e300 });
            Assert.Equal(ComparisonOutcome.Undecidable, r.Outcome);
            Assert.Contains("division", r.Detail);
        }

        [Fact]
        public void H1_zero_previous_with_floor_still_decides_explicitly()
        {
            Assert.Equal(ComparisonOutcome.Exceeds, ToleranceRegistry.CheckMeshConvergence(new[] { 0.0, 0.0, 1.0 }, declaredFloor: 0.5).Outcome);
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.CheckMeshConvergence(new[] { 0.0, 0.0, 0.1 }, declaredFloor: 0.5).Outcome);
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.CheckMeshConvergence(new[] { 100.0, 101.0, 101.5 }).Outcome); // normal case unchanged
        }

        // ---------------- H2: residual collections
        [Fact]
        public void H2_empty_residual_collections_are_undecidable()
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckResidual("TOL-T05", new double[0], new double[0], 10, 1).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckResidual("TOL-T05", new double[0], new[] { 0.0 }, 10, 1).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckResidual("TOL-T05", new[] { 0.0 }, new double[0], 10, 1).Outcome);
        }

        [Theory]
        [InlineData(2, 3)]
        [InlineData(3, 2)]
        [InlineData(4, 3)]
        [InlineData(1, 1)]
        public void H2_complete_vector_requires_exactly_three_plus_three(int nf, int nm)
        {
            var r = ToleranceRegistry.CheckResidual("TOL-T04", new double[nf], new double[nm], 10, 1, requireCompleteVector: true);
            Assert.Equal(ComparisonOutcome.Undecidable, r.Outcome);
            Assert.Contains("six-component", r.Detail);
        }

        [Fact]
        public void H2_complete_vector_with_three_plus_three_is_decided()
        {
            Assert.Equal(ComparisonOutcome.Within,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 0.0, 0.0, 0.0 }, new[] { 0.0, 0.0, 0.0 }, 10, 1, requireCompleteVector: true).Outcome);
            Assert.Equal(ComparisonOutcome.Exceeds,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 1.0, 0.0, 0.0 }, new[] { 0.0, 0.0, 0.0 }, 10, 1, requireCompleteVector: true).Outcome);
        }

        // ---------------- H3: force scale accumulation
        private static PointAction F(double fx, double fy, double fz) =>
            new PointAction(Point3.Origin, new ForceVector(fx, fy, fz), new MomentVector(0, 0, 0));

        [Fact]
        public void H3_force_scale_overflow_within_one_action_is_rejected()
        {
            Assert.Throws<OverflowException>(() => LoadTransfer.ForceScale(new[] { F(double.MaxValue, double.MaxValue, 0) }));
        }

        [Fact]
        public void H3_force_scale_overflow_across_actions_is_rejected()
        {
            Assert.Throws<OverflowException>(() => LoadTransfer.ForceScale(new[] { F(double.MaxValue, 0, 0), F(0, 0, -double.MaxValue) }));
        }

        [Fact]
        public void H3_force_scale_normal_values_and_null()
        {
            Assert.Equal(1540.0, LoadTransfer.ForceScale(new[] { F(30, 0, -600), F(-10, 0, -900) }));   // E02-T01: 30+600+10+900
            Assert.Throws<ArgumentNullException>(() => LoadTransfer.ForceScale(null!));
        }
    }
}
