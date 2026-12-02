using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>D1: typed units, validated conversions, unrounded utilization and status semantics.</summary>
    public sealed class D1_UnitsTests
    {
        [Fact]
        public void Force_kN_to_N_and_back()
        {
            var f = Force.Kilonewtons(1996.381);
            Assert.Equal(1996381.0, f.Newton, 9);
            Assert.Equal(1996.381, f.Kilonewton);                 // own unit: bit-identical
            Assert.Equal(1996.381, Force.Newtons(f.Newton).Kilonewton, 12);
        }

        [Fact]
        public void Length_moment_stress_area_conversions()
        {
            Assert.Equal(530.0, Length.Metres(0.53).Millimetre, 12);
            Assert.Equal(216e6, Moment.KilonewtonMetres(216).NewtonMillimetre);
            Assert.Equal(0.3, Stress.Kilopascals(300).Megapascal, 15);
            Assert.Equal(17000.0, Stress.Megapascals(17).Kilopascal);
            Assert.Equal(9e6, Area.SquareMetres(9).SquareMillimetre);
            Assert.Equal(267.857143, LineLoad.KilonewtonsPerMetre(267.857143).NewtonPerMillimetre);
        }

        [Fact]
        public void Value_is_preserved_in_original_unit_without_rounding()
        {
            const double v = 0.1 + 0.2;                          // 0.30000000000000004
            var s = Stress.Megapascals(v);
            Assert.Equal(v, s.Megapascal);                        // no rounding to display precision
            Assert.Equal(StressUnit.Megapascal, s.Unit);
        }

        [Fact]
        public void Round_trip_error_is_at_most_two_ulp_over_many_values()
        {
            var rng = new Random(20261202);
            for (int i = 0; i < 100000; i++)
            {
                double v = (rng.NextDouble() - 0.5) * Math.Pow(10, rng.Next(-6, 9));
                double back = Force.Newtons(Force.Kilonewtons(v).Newton).Kilonewton;
                double ulp = Math.Abs(BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(Math.Abs(v)) + 1) - Math.Abs(v));
                Assert.True(Math.Abs(back - v) <= 2 * ulp, $"v={v:R} back={back:R}");
            }
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Non_finite_values_are_rejected(double bad)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Force.Kilonewtons(bad));
            Assert.Throws<ArgumentOutOfRangeException>(() => Length.Metres(bad));
            Assert.Throws<ArgumentOutOfRangeException>(() => Moment.KilonewtonMetres(bad));
            Assert.Throws<ArgumentOutOfRangeException>(() => Stress.Megapascals(bad));
            Assert.Throws<ArgumentOutOfRangeException>(() => Area.SquareMetres(bad));
            Assert.Throws<ArgumentOutOfRangeException>(() => Force.Kilonewtons(1) * bad);
        }

        [Fact]
        public void Mixed_unit_arithmetic_keeps_left_unit_and_is_exact_for_representable_values()
        {
            var sum = Force.Kilonewtons(1.5) + Force.Newtons(500);
            Assert.Equal(ForceUnit.Kilonewton, sum.Unit);
            Assert.Equal(2.0, sum.Kilonewton);
            Assert.Equal(Force.Newtons(2000), sum);
        }

        [Fact]
        public void Derived_quantities_match_fixture_values()
        {
            // F01 fixture: 300 kPa over 1.2 m cantilever, 1 m strip: V = 360 kN; M = 216 kN·m
            var q = Stress.Kilopascals(300);
            var v = q * (Length.Metres(1.2) * Length.Metres(1.0));
            Assert.Equal(360.0, v.Kilonewton, 12);
            var m = v * Length.Metres(0.6);
            Assert.Equal(216.0, m.KilonewtonMetre, 12);
            Assert.Equal(216e6, m.NewtonMillimetre, 3);
            Assert.Equal(300.0, (Force.Kilonewtons(2700) / Area.SquareMetres(9)).Kilopascal, 12);
            Assert.Equal(1800.0, (Moment.KilonewtonMetres(2700) / Length.Millimetres(1500)).Kilonewton, 12);
        }

        [Fact]
        public void Division_by_zero_quantity_is_rejected()
        {
            Assert.Throws<DivideByZeroException>(() => Force.Kilonewtons(1) / Area.SquareMetres(0));
            Assert.Throws<DivideByZeroException>(() => Moment.KilonewtonMetres(1) / Length.Metres(0));
        }

        [Fact]
        public void Equality_and_hash_contract_hold_across_units()
        {
            var a = Force.Kilonewtons(0.1);
            var b = Force.Newtons(100);
            Assert.Equal(a, b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
            Assert.True(Length.Millimetres(999) < Length.Metres(1));
        }
    }

    public sealed class D1_UtilizationAndStatusTests
    {
        [Fact]
        public void C02_03_boundary_just_below_one_passes()
        {
            var r = CheckResult.Evaluate("X", demand: 0.999999, resistance: 1.0);
            Assert.Equal(CheckStatus.Pass, r.Status);
            Assert.Equal(0.999999, r.Utilization!.Value.Value);
        }

        [Fact]
        public void C02_03_boundary_just_above_one_fails_without_rounding_waiver()
        {
            var r = CheckResult.Evaluate("X", demand: 1.000001, resistance: 1.0);
            Assert.Equal(CheckStatus.Fail, r.Status);
            Assert.Equal("1.000001", r.Utilization!.Value.ToString());   // full precision, not "1.00"
        }

        [Fact]
        public void Exactly_one_passes_and_next_representable_value_fails()
        {
            Assert.Equal(CheckStatus.Pass, CheckResult.Evaluate("X", 1.0, 1.0).Status);
            double next = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1.0) + 1);
            Assert.Equal(CheckStatus.Fail, CheckResult.Evaluate("X", next, 1.0).Status);
        }

        [Fact]
        public void Utilization_is_computed_from_unrounded_quantities()
        {
            // FD-05 §4 fixture: demand 4 MPa vs 0.4·ν·fcd = 3.5904 MPa -> U = 1.11408...
            double nu = 0.6 * (1 - 30.0 / 250), fcd = 0.85 * 30 / 1.5;
            var r = CheckResult.Evaluate("PUNCH-FACE-SCREEN", 4.0, 0.4 * nu * fcd, CheckBasis.Screening);
            Assert.Equal(CheckStatus.Fail, r.Status);                                // screening failure is a failure
            Assert.Equal(4.0 / (0.4 * 0.528 * 17), r.Utilization!.Value.Value, 12);
            var r2 = CheckResult.Evaluate("PUNCH-FACE-0.5", 4.0, 0.5 * nu * fcd, CheckBasis.Screening);
            Assert.Equal(CheckStatus.NotVerified, r2.Status);                        // screening pass is not final pass
            Assert.Equal(0.8912655971479501, r2.Utilization!.Value.Value, 12);
        }

        [Fact]
        public void Missing_inputs_give_not_verified_and_blocked_reason_gives_blocked()
        {
            Assert.Equal(CheckStatus.NotVerified, CheckResult.Evaluate("S", 1, 2, missingInputs: new[] { "interface friction" }).Status);
            Assert.Equal(CheckStatus.NotVerified, CheckResult.Evaluate("S", null, 2).Status);
            Assert.Equal(CheckStatus.Blocked, CheckResult.Evaluate("S", 0.5, 1, blockedReason: "profile unresolved").Status);
        }

        [Theory]
        [InlineData(1.0, 0.0)]
        [InlineData(1.0, -5.0)]
        [InlineData(-1.0, 5.0)]
        [InlineData(double.NaN, 1.0)]
        [InlineData(1.0, double.PositiveInfinity)]
        public void Invalid_demand_or_resistance_never_passes(double d, double r)
        {
            var res = CheckResult.Evaluate("Z", d, r);
            Assert.NotEqual(CheckStatus.Pass, res.Status);
            Assert.Null(res.Utilization);
        }

        [Fact]
        public void Not_applicable_requires_documented_reason()
        {
            Assert.Throws<ArgumentException>(() => CheckResult.NotApplicable("T", " "));
            Assert.Equal(CheckStatus.NotApplicable, CheckResult.NotApplicable("T", "No horizontal action in this design situation").Status);
        }

        [Fact]
        public void Check_status_and_test_status_are_distinct_vocabularies()
        {
            Assert.NotEqual(typeof(CheckStatus), typeof(TestStatus));
            Assert.Contains("NotVerified", Enum.GetNames(typeof(CheckStatus)));
            Assert.DoesNotContain("NotRun", Enum.GetNames(typeof(CheckStatus)));
            Assert.Contains("NotRun", Enum.GetNames(typeof(TestStatus)));
            Assert.DoesNotContain("NotVerified", Enum.GetNames(typeof(TestStatus)));
            Assert.Equal("NOT VERIFIED", StatusText.Of(CheckStatus.NotVerified));
            Assert.Equal("NOT RUN", StatusText.Of(TestStatus.NotRun));
        }
    }
}
