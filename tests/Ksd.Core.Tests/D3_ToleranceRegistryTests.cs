using System;
using System.Linq;
using Ksd.Domain.Tolerances;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>D3: FD-04 Rev 0.4 §2 tolerance registry TOL-T01 … TOL-T11.</summary>
    public sealed class D3_ToleranceRegistryTests
    {
        [Fact]
        public void Registry_contains_exactly_TOL_T01_to_T11_with_FD04_values()
        {
            var ids = ToleranceRegistry.All.Select(e => e.Id).ToArray();
            Assert.Equal(Enumerable.Range(1, 11).Select(i => $"TOL-T{i:00}"), ids);
            var expected = new (string Id, ToleranceKind Kind, double Value)[]
            {
                ("TOL-T01", ToleranceKind.Relative, 1e-6), ("TOL-T02", ToleranceKind.Relative, 0.001),
                ("TOL-T03", ToleranceKind.Relative, 0.001), ("TOL-T04", ToleranceKind.ScaledResidual, 1e-6),
                ("TOL-T05", ToleranceKind.ScaledResidual, 1e-4), ("TOL-T06", ToleranceKind.ScaledResidual, 1e-3),
                ("TOL-T07", ToleranceKind.RelativeChange, 0.02), ("TOL-T08", ToleranceKind.InvestigationTrigger, 0.05),
                ("TOL-T09", ToleranceKind.AbsoluteUtilization, 0.001), ("TOL-T10", ToleranceKind.AbsoluteLengthMm, 1.0),
                ("TOL-T11", ToleranceKind.Relative, 0.005),
            };
            foreach (var (id, kind, value) in expected)
            {
                var e = ToleranceRegistry.Get(id);
                Assert.Equal(kind, e.Kind);
                Assert.Equal(value, e.Value);
                Assert.False(e.IsEngineeringAcceptanceLimit);
                Assert.StartsWith("FD-04 Rev 0.4", e.Source);
            }
            Assert.True(ToleranceRegistry.Get("TOL-T11").Provisional);
            Assert.Contains("FD-04 Rev 0.4", ToleranceRegistry.Version);
        }

        [Fact]
        public void Only_T01_has_a_specified_floor_none_is_invented()
        {
            foreach (var e in ToleranceRegistry.All)
            {
                if (e.Id == "TOL-T01") { Assert.Equal(FloorPolicy.Specified, e.FloorPolicy); Assert.Equal(1e-6, e.SpecifiedFloor); }
                else Assert.Null(e.SpecifiedFloor);
            }
        }

        [Fact]
        public void Legacy_test_ids_are_not_tolerance_ids()
        {
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => ToleranceRegistry.Get("T01"));
        }

        [Fact]
        public void T01_relative_with_floor()
        {
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.Compare("TOL-T01", 2720.0027, 2720, floorUnit: FloorUnit.Kilonewton).Outcome);   // 1e-6 rel = 0.00272
            Assert.Equal(ComparisonOutcome.Exceeds, ToleranceRegistry.Compare("TOL-T01", 2720.003, 2720, floorUnit: FloorUnit.Kilonewton).Outcome);
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.Compare("TOL-T01", 9e-7, 0, floorUnit: FloorUnit.Kilonewton).Outcome);          // floor near zero
            Assert.Equal(ComparisonOutcome.Exceeds, ToleranceRegistry.Compare("TOL-T01", 2e-6, 0, floorUnit: FloorUnit.Kilonewton).Outcome);
        }

        [Fact]
        public void Fixture_declared_floor_is_mandatory_for_T02_T03_T11()
        {
            foreach (var id in new[] { "TOL-T02", "TOL-T03", "TOL-T11" })
            {
                Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.Compare(id, 100.05, 100).Outcome);
                Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.Compare(id, 100.05, 100, declaredFloor: 1e-3).Outcome);
            }
            Assert.Equal(ComparisonOutcome.Exceeds, ToleranceRegistry.Compare("TOL-T02", 100.11, 100, 1e-3).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.Compare("TOL-T02", 1, 1, -1).Outcome);
        }

        [Fact]
        public void T09_requires_absolute_agreement_and_same_verdict()
        {
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.CompareUtilization(0.8034, 0.803369).Outcome);
            Assert.Equal(ComparisonOutcome.Exceeds, ToleranceRegistry.CompareUtilization(0.8050, 0.803369).Outcome);
            var crossing = ToleranceRegistry.CompareUtilization(1.0004, 0.9999);   // |Δ| 0.0005 but verdicts differ
            Assert.Equal(ComparisonOutcome.Exceeds, crossing.Outcome);
            Assert.Contains("verdicts differ", crossing.Detail);
        }

        [Fact]
        public void T10_one_millimetre()
        {
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.Compare("TOL-T10", 3001.0, 3000.0).Outcome);
            Assert.Equal(ComparisonOutcome.Exceeds, ToleranceRegistry.Compare("TOL-T10", 3001.01, 3000.0).Outcome);
        }

        [Fact]
        public void Scaled_residual_is_per_component_without_cancellation()
        {
            // Force scale 1530 kN (E02-T01 applied forces), L = 3 m.
            var ok = ToleranceRegistry.CheckResidual("TOL-T05", new[] { 0.1, -0.1, 0.0 }, new[] { 0.3, 0.0, -0.3 }, 1530, 3);
            Assert.Equal(ComparisonOutcome.Within, ok.Outcome);
            var bad = ToleranceRegistry.CheckResidual("TOL-T05", new[] { 0.2, -0.2, 0.0 }, new[] { 0.0, 0.0, 0.0 }, 1530, 3);
            Assert.Equal(ComparisonOutcome.Exceeds, bad.Outcome);        // 0.2/1530 = 1.3e-4 > 1e-4 even though the sum is zero
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.CheckResidual("TOL-T06", new[] { 0.2 }, new double[0], 1530, 3).Outcome);
        }

        [Fact]
        public void Zero_scale_requires_declared_floor()
        {
            Assert.Equal(ComparisonOutcome.Undecidable,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 1e-9 }, new[] { 0.0 }, 0, 0).Outcome);
            Assert.Equal(ComparisonOutcome.Within,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 1e-9 }, new[] { 0.0 }, 0, 0, forceFloor: 1e-6, momentFloor: 1e-6).Outcome);
            Assert.Equal(ComparisonOutcome.Exceeds,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 2e-6 }, new[] { 0.0 }, 0, 0, forceFloor: 1e-6, momentFloor: 1e-6).Outcome);
        }

        [Fact]
        public void T07_needs_two_successive_refinements()
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckMeshConvergence(new[] { 100.0, 101.0 }).Outcome);
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.CheckMeshConvergence(new[] { 90.0, 100.0, 101.0, 101.5 }).Outcome);
            Assert.Equal(ComparisonOutcome.Exceeds, ToleranceRegistry.CheckMeshConvergence(new[] { 100.0, 101.0, 104.0 }).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckMeshConvergence(new[] { 1.0, 0.0, 0.0 }).Outcome);
        }

        [Fact]
        public void T08_is_only_an_investigation_trigger()
        {
            var r = ToleranceRegistry.CheckAnalyticalVsFem(106, 100);
            Assert.Equal(ComparisonOutcome.InvestigationRequired, r.Outcome);
            Assert.Equal(ComparisonOutcome.NoInvestigationRequired, ToleranceRegistry.CheckAnalyticalVsFem(104, 100).Outcome);
            Assert.NotEqual(ComparisonOutcome.Within, r.Outcome);
            Assert.Throws<InvalidOperationException>(() => ToleranceRegistry.Compare("TOL-T08", 1, 1));
        }

        [Fact]
        public void Non_finite_inputs_are_undecidable_never_within()
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.Compare("TOL-T01", double.NaN, 1, floorUnit: FloorUnit.Kilonewton).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckResidual("TOL-T05", new[] { double.NaN }, new double[0], 1, 1).Outcome);
        }
    }
}
