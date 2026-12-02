using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>Regressions for PM review on issue #5 (Batch 01 @ 023a817), items R1–R6.</summary>
    public sealed class Review05_R1_UnitFixtures
    {
        [Fact]
        public void Positive_unit_fixtures()
        {
            Assert.Equal(1000.0, Force.Kilonewtons(1).Newton);                 // 1 kN = 1000 N
            Assert.Equal(1.0, Force.Newtons(1000).Kilonewton);
            Assert.Equal(1e6, Moment.KilonewtonMetres(1).NewtonMillimetre);    // 1 kN·m = 10^6 N·mm
            Assert.Equal(1.0, Moment.NewtonMillimetres(1e6).KilonewtonMetre);
            Assert.Equal(1000.0, Stress.Megapascals(1).Kilopascal);            // 1 MPa = 1000 kPa
            Assert.Equal(1.0, Stress.Kilopascals(1000).Megapascal);
            Assert.Equal(1000.0, Length.Metres(1).Millimetre);                 // 1 m = 1000 mm
            Assert.Equal(1.0, Length.Millimetres(1000).Metre);
            Assert.Equal(1e6, Area.SquareMetres(1).SquareMillimetre);          // 1 m² = 10^6 mm²
            Assert.Equal(1.0, Area.SquareMillimetres(1e6).SquareMetre);
            Assert.Equal(1.0, LineLoad.KilonewtonsPerMetre(1).NewtonPerMillimetre); // 1 kN/m = 1 N/mm
        }

        [Fact]
        public void Derived_operation_fixtures_in_both_unit_systems()
        {
            // 1 kN × 1 m = 1 kN·m = 10^6 N·mm, whichever units the operands carry
            Assert.Equal(1e6, (Force.Newtons(1000) * Length.Millimetres(1000)).NewtonMillimetre);
            // 1 kN / 1 m² = 1 kPa; 1 N / 1 mm² = 1 MPa
            Assert.Equal(1.0, (Force.Kilonewtons(1) / Area.SquareMetres(1)).Kilopascal);
            Assert.Equal(1.0, (Force.Newtons(1) / Area.SquareMillimetres(1)).Megapascal, 15);
            // 1 MPa × 1 mm² = 1 N
            Assert.Equal(1.0, (Stress.Megapascals(1) * Area.SquareMillimetres(1)).Newton, 15);
            // 1 kN·m / 1 m = 1 kN; 1 N·mm / 1 mm = 1 N
            Assert.Equal(1.0, (Moment.KilonewtonMetres(1) / Length.Metres(1)).Kilonewton);
            Assert.Equal(1.0, (Moment.NewtonMillimetres(1) / Length.Millimetres(1)).Newton, 15);
        }

        [Fact]
        public void Conversion_is_correctly_rounded_not_exact_in_general_and_equality_is_bit_exact()
        {
            // 0.1 kN → N: the product 0.1 × 1000 is rounded; it happens to land on 100.0,
            // but 0.1 is not exactly one tenth, so "exact" must not be claimed (documented limitation).
            Assert.Equal(100.0, Force.Kilonewtons(0.1).Newton);
            // An example where decimal construction and conversion round differently:
            double viaConversion = Length.Millimetres(0.3).Metre;    // 0.3 / 1000
            double direct = 0.0003;
            Assert.True(Math.Abs(viaConversion - direct) <= 2 * Ulp(direct));
            // Equality is bit-exact after conversion: engineering comparisons must use the registry.
            Assert.Equal(Length.Metres(viaConversion), Length.Millimetres(0.3));
        }

        private static double Ulp(double v) =>
            Math.Abs(BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(Math.Abs(v)) + 1) - Math.Abs(v));
    }

    public sealed class Review05_R2_Overflow
    {
        [Fact]
        public void Utilization_overflow_from_finite_inputs_is_rejected()
        {
            Assert.Null(Utilization.Of(double.MaxValue, double.Epsilon));
            var r = CheckResult.Evaluate("X", double.MaxValue, double.Epsilon);
            Assert.Equal(CheckStatus.NotVerified, r.Status);     // never PASS, never FAIL with U = ∞
            Assert.Null(r.Utilization);
            Assert.Throws<ArgumentOutOfRangeException>(() => Utilization.FromRaw(double.PositiveInfinity));
        }

        [Fact]
        public void Unit_conversion_and_arithmetic_overflow_throw_instead_of_returning_infinity()
        {
            Assert.Throws<OverflowException>(() => Length.Metres(1e306).Millimetre);
            Assert.Throws<OverflowException>(() => Moment.KilonewtonMetres(1e305).NewtonMillimetre);
            Assert.Throws<OverflowException>(() => Force.Kilonewtons(double.MaxValue) + Force.Kilonewtons(double.MaxValue));
            Assert.Throws<OverflowException>(() => Force.Kilonewtons(1e200) * 1e200);
            Assert.Throws<OverflowException>(() => Force.Kilonewtons(1e200) * Length.Metres(1e200));
            Assert.Throws<OverflowException>(() => Force.Kilonewtons(1e300) / Area.SquareMetres(1e-300));
            Assert.Throws<OverflowException>(() => Length.Metres(1e200) * Length.Metres(1e200));
        }
    }

    public sealed class Review05_R3_T01FloorUnits
    {
        [Fact]
        public void T01_requires_explicit_unit_metadata()
        {
            var r = ToleranceRegistry.Compare("TOL-T01", 1.0, 1.0);
            Assert.Equal(ComparisonOutcome.Undecidable, r.Outcome);
            Assert.Contains("unit metadata", r.Detail);
        }

        [Fact]
        public void T01_floor_unit_and_provenance_are_recorded()
        {
            var e = ToleranceRegistry.Get("TOL-T01");
            Assert.Contains("E11 §5", e.FloorProvenance);
            Assert.Contains("CONDITIONALLY", e.FloorProvenance);
            var r = ToleranceRegistry.Compare("TOL-T01", 5e-7, 0, floorUnit: FloorUnit.KilonewtonMetre);
            Assert.Equal(ComparisonOutcome.Within, r.Outcome);
            Assert.Equal("kN·m", r.Unit);
            Assert.Equal(1e-6, r.FloorUsed);
        }

        [Fact]
        public void Typed_overloads_prevent_mixing_kN_and_N_floors()
        {
            // 0.5 N difference near zero: 0.0005 kN > 1e-6 kN floor -> Exceeds (a raw N comparison
            // with a 1e-6 "N" floor would be 1000x stricter; a raw kN one 1000x looser - both avoided).
            var r = ToleranceRegistry.Compare("TOL-T01", Force.Newtons(0.5), Force.Newtons(0));
            Assert.Equal(ComparisonOutcome.Exceeds, r.Outcome);
            Assert.Equal("kN", r.Unit);
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.Compare("TOL-T01", Force.Newtons(0.0009), Force.Newtons(0)).Outcome);
            Assert.Equal(ComparisonOutcome.Within, ToleranceRegistry.Compare("TOL-T01", Length.Metres(1.0000000005), Length.Metres(1.0)).Outcome);
            Assert.Equal("mm", ToleranceRegistry.Compare("TOL-T01", Length.Metres(1), Length.Metres(1)).Unit);
            Assert.Equal("kPa", ToleranceRegistry.Compare("TOL-T01", Stress.Megapascals(1), Stress.Kilopascals(1000)).Unit);
        }

        [Fact]
        public void Specified_T01_floor_cannot_be_loosened_but_may_be_tightened()
        {
            var looser = ToleranceRegistry.Compare("TOL-T01", 1e-3, 0, declaredFloor: 1e-2, floorUnit: FloorUnit.Kilonewton);
            Assert.Equal(ComparisonOutcome.Undecidable, looser.Outcome);
            Assert.Contains("not permitted", looser.Detail);
            var tighter = ToleranceRegistry.Compare("TOL-T01", 5e-7, 0, declaredFloor: 1e-7, floorUnit: FloorUnit.Kilonewton);
            Assert.Equal(ComparisonOutcome.Exceeds, tighter.Outcome);
            Assert.Equal(1e-7, tighter.FloorUsed);
        }
    }

    public sealed class Review05_R4_T08
    {
        [Fact]
        public void T08_is_provisional_and_reports_scale_and_floor()
        {
            Assert.True(ToleranceRegistry.Get("TOL-T08").Provisional);
            var r = ToleranceRegistry.CheckAnalyticalVsFem(-106, -100, declaredFloor: 0.5);
            Assert.Equal(ComparisonOutcome.InvestigationRequired, r.Outcome);
            Assert.Equal(100.0, r.Scale);
            Assert.Equal(0.5, r.FloorUsed);
            Assert.Equal(5.0, r.Limit!.Value, 12);
        }

        [Fact]
        public void T08_zero_and_near_zero_FEM_reference()
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckAnalyticalVsFem(0.001, 0).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckAnalyticalVsFem(0.001, 0, declaredFloor: 0).Outcome);
            Assert.Equal(ComparisonOutcome.NoInvestigationRequired, ToleranceRegistry.CheckAnalyticalVsFem(0.001, 0, declaredFloor: 0.01).Outcome);
            // near-zero FEM: the floor governs, not 5 % of a tiny value
            var near = ToleranceRegistry.CheckAnalyticalVsFem(0.004, 1e-9, declaredFloor: 0.01);
            Assert.Equal(ComparisonOutcome.NoInvestigationRequired, near.Outcome);
            Assert.Equal(0.01, near.Limit);
            Assert.Equal(ComparisonOutcome.InvestigationRequired, ToleranceRegistry.CheckAnalyticalVsFem(0.004, 1e-9).Outcome);
        }

        [Theory]
        [InlineData(-1.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void T08_invalid_declared_floor_is_undecidable(double floor)
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckAnalyticalVsFem(100, 100, floor).Outcome);
        }
    }

    public sealed class Review05_R5_FloorAndScaleValidity
    {
        [Theory]
        [InlineData(-1.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void Mesh_convergence_rejects_invalid_floor(double floor)
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckMeshConvergence(new[] { 1.0, 0.0, 0.0 }, floor).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckMeshConvergence(new[] { 90.0, 100.0, 101.0 }, floor).Outcome);
        }

        [Fact]
        public void Mesh_convergence_null_input_is_undecidable()
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckMeshConvergence(null).Outcome);
        }

        [Fact]
        public void Residual_null_collections_are_undecidable()
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckResidual("TOL-T05", null, new double[0], 1, 1).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.CheckResidual("TOL-T05", new double[0], null, 1, 1).Outcome);
        }

        [Theory]
        [InlineData(-1.0)]
        [InlineData(double.NaN)]
        [InlineData(double.NegativeInfinity)]
        public void Residual_invalid_floors_are_undecidable_even_with_positive_scales(double floor)
        {
            Assert.Equal(ComparisonOutcome.Undecidable,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 0.0 }, new[] { 0.0 }, 10, 1, forceFloor: floor).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 0.0 }, new[] { 0.0 }, 10, 1, momentFloor: floor).Outcome);
        }

        [Fact]
        public void Residual_moment_scale_overflow_is_undecidable()
        {
            var r = ToleranceRegistry.CheckResidual("TOL-T05", new[] { 0.0 }, new[] { 0.0 }, 1e200, 1e200);
            Assert.Equal(ComparisonOutcome.Undecidable, r.Outcome);
            Assert.Contains("overflows", r.Detail);
        }

        [Fact]
        public void Residual_zero_floor_with_zero_scale_is_undecidable()
        {
            Assert.Equal(ComparisonOutcome.Undecidable,
                ToleranceRegistry.CheckResidual("TOL-T04", new[] { 0.0 }, new[] { 0.0 }, 0, 0, forceFloor: 0, momentFloor: 0).Outcome);
        }

        [Fact]
        public void Relative_comparison_difference_overflow_is_undecidable()
        {
            Assert.Equal(ComparisonOutcome.Undecidable,
                ToleranceRegistry.Compare("TOL-T02", double.MaxValue, -double.MaxValue, declaredFloor: 1).Outcome);
        }

        [Fact]
        public void Declared_floor_validation_for_fixture_floors()
        {
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.Compare("TOL-T03", 1, 1, declaredFloor: double.NaN).Outcome);
            Assert.Equal(ComparisonOutcome.Undecidable, ToleranceRegistry.Compare("TOL-T11", 1, 1, declaredFloor: -0.1).Outcome);
        }
    }

    public sealed class Review05_R6_LoadTransfer
    {
        private static PointAction A(double x, double y, double z, double fx, double fy, double fz, double mx = 0, double my = 0, double mz = 0) =>
            new PointAction(new Point3(x, y, z), new ForceVector(fx, fy, fz), new MomentVector(mx, my, mz));

        [Fact]
        public void Sum_overflow_is_rejected_explicitly()
        {
            var big = A(0, 0, 0, double.MaxValue, 0, 0);
            var ex = Assert.Throws<OverflowException>(() => LoadTransfer.Resultant(new[] { big, big }, Point3.Origin));
            Assert.Contains("Non-finite resultant", ex.Message);
        }

        [Fact]
        public void Cross_product_overflow_is_rejected_explicitly()
        {
            var farAndHeavy = A(1e200, 0, 0, 0, 0, -1e200);
            Assert.Throws<OverflowException>(() => LoadTransfer.Resultant(new[] { farAndHeavy }, Point3.Origin));
            Assert.Throws<OverflowException>(() => LoadTransfer.TransferTo(A(0, 0, 0, 0, 0, -1e200), new Point3(1e200, 0, 0)));
        }

        [Fact]
        public void Zero_vertical_force_has_no_resultant_location()
        {
            var r = LoadTransfer.Resultant(new[] { A(0, 0, 0, 0, 0, 0, my: 100) }, Point3.Origin);
            Assert.Null(LoadTransfer.VerticalResultantLocation(r));
        }

        [Fact]
        public void Near_zero_vertical_force_with_moment_beyond_double_range_has_no_location()
        {
            var r = LoadTransfer.Resultant(new[] { A(0, 0, 0, 0, 0, -1e-300, my: 1e10) }, Point3.Origin);
            Assert.Null(LoadTransfer.VerticalResultantLocation(r));
        }

        [Fact]
        public void Small_but_representable_vertical_force_gives_a_large_finite_location()
        {
            // No threshold is invented: the location is reported; the contact solver decides whether it is inside the base.
            var r = LoadTransfer.Resultant(new[] { A(0, 0, 0, 0, 0, -1e-3, my: 10) }, Point3.Origin);
            var loc = LoadTransfer.VerticalResultantLocation(r);
            Assert.NotNull(loc);
            Assert.Equal(10000.0, loc!.Value.Xm, 6);
        }

        [Fact]
        public void Horizontal_force_moment_arm_fixtures_with_signs()
        {
            // Fx = 10 kN at z = +0.5 m: My = z·Fx = +5; Fy = 10 kN at z = −0.4 m: Mx = −z·Fy = +4 (right-hand rule)
            var r1 = LoadTransfer.Resultant(new[] { A(0, 0, 0.5, 10, 0, 0) }, Point3.Origin);
            Assert.Equal(5.0, r1.M.KNm.Y, 12);
            var r2 = LoadTransfer.Resultant(new[] { A(0, 0, -0.4, 0, 10, 0) }, Point3.Origin);
            Assert.Equal(4.0, r2.M.KNm.X, 12);
            Assert.Equal(0.0, r2.M.KNm.Y, 12);
            // reversing the force reverses the moment (signs preserved, no absolute values)
            var r3 = LoadTransfer.Resultant(new[] { A(0, 0, 0.5, -10, 0, 0) }, Point3.Origin);
            Assert.Equal(-5.0, r3.M.KNm.Y, 12);
            // combined with vertical load: the lever arm shifts the vertical resultant location
            var r4 = LoadTransfer.Resultant(new[] { A(0, 0, 0.5, 20, 0, -1000) }, Point3.Origin);
            Assert.Equal(0.01, LoadTransfer.VerticalResultantLocation(r4)!.Value.Xm, 12);   // My = 0.5·20 = 10; x = 10/1000
        }
    }
}
