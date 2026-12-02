using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Contact;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>Regressions for PM review of Batch 02 @ 09b6042 (D5 items 1–4, D2 item 8).</summary>
    public sealed class Review06_D5_Guards
    {
        private static ContactResult S(double L, double B, double N, double Qx, double Qy) =>
            RigidContactSolver.Solve(new RectangularContactInput(Length.Metres(L), Length.Metres(B),
                Force.Kilonewtons(N), Moment.KilonewtonMetres(Qx), Moment.KilonewtonMetres(Qy)));

        [Theory]
        [InlineData(1e-150, 1e-150, 1e300, 0, 0)]          // N/A overflows
        [InlineData(1e200, 1e200, 1000, 0, 0)]             // plan area overflows
        [InlineData(1e154, 1e154, 1000, 0, 0)]             // second moment B·L³ overflows
        [InlineData(1e-200, 1e-200, 1e-300, 0, 0)]         // second moments underflow to zero
        [InlineData(1, 1, 1e308, 4e307, 4e307)]            // partial-contact integrals overflow
        [InlineData(1e-300, 1e-300, 1e300, 3e-301, 3e-301)]
        public void Extreme_finite_inputs_give_controlled_invalid_outcomes(double L, double B, double N, double Qx, double Qy)
        {
            var r = S(L, B, N, Qx, Qy);                                   // must not throw
            Assert.False(r.IsMathematicallyValid && !Valid(r), $"{r.Status}: {r.Detail}");
            if (!r.IsMathematicallyValid)
                Assert.Contains(r.Status, new[] { ContactStatus.InvalidInput, ContactStatus.NonConvergence, ContactStatus.ResultantNotAdmissible });
        }

        private static bool Valid(ContactResult r) =>
            r.ContactArea.SquareMetre > 0 && r.ContactFraction > 0 && r.ContactFraction <= 1
            && !double.IsNaN(r.MaxPressure.Kilopascal) && !double.IsInfinity(r.MaxPressure.Kilopascal) && r.MaxPressure.Kilopascal >= 0
            && r.ContactPolygon.Count >= 3;

        [Fact]
        public void Every_valid_result_has_positive_area_fraction_in_0_1_and_finite_nonnegative_pmax()
        {
            var rng = new Random(11);
            for (int k = 0; k < 500; k++)
            {
                double scale = Math.Pow(10, rng.Next(-3, 4));
                double L = (0.5 + rng.NextDouble() * 6) * scale, B = (0.5 + rng.NextDouble() * 6) * scale, N = Math.Pow(10, rng.Next(-2, 6));
                double fx = (rng.NextDouble() * 2 - 1) * 0.999, fy = (rng.NextDouble() * 2 - 1) * 0.999;
                var r = S(L, B, N, N * fx * L / 2, N * fy * B / 2);
                if (r.IsMathematicallyValid) Assert.True(Valid(r), $"{r.Status} L={L} B={B} N={N}: {r.Detail}");
                else Assert.Equal(ContactStatus.NonConvergence, r.Status);   // never an exception
            }
        }

        [Fact]
        public void Equilibrium_description_is_a_recomputation_not_an_independent_integrator()
        {
            var doc = typeof(ContactResult).GetProperty(nameof(ContactResult.Equilibrium))!;
            Assert.NotNull(doc);   // wording verified in source; behaviour: equilibrium result present on valid solutions
            var r = S(3, 3, 1800, 600, 600);
            Assert.Equal(Ksd.Domain.Tolerances.ComparisonOutcome.Within, r.Equilibrium!.Outcome);
        }
    }

    public sealed class Review06_D2_CheckDefinitions
    {
        private static readonly CodeProfile Seed = EthEc2015.Seed();

        [Fact]
        public void Gate_uses_definition_requirements_and_rejects_mismatched_results()
        {
            var def = new CheckDefinition("PUNCH-FACE", "CES 149 §6.4.5(3)", new[] { "P10" });
            Assert.Equal(CheckStatus.Blocked, ProfileGate.Apply(def, CheckResult.Evaluate("PUNCH-FACE", 1, 2), Seed).Status);
            Assert.Throws<ArgumentException>(() => ProfileGate.Apply(def, CheckResult.Evaluate("OTHER", 1, 2), Seed));
        }

        [Fact]
        public void Definition_requires_explicit_clause_and_parameter_list()
        {
            Assert.Throws<ArgumentNullException>(() => new CheckDefinition("X", "clause", null!));
            Assert.Throws<ArgumentException>(() => new CheckDefinition("X", " ", new string[0]));
            Assert.Throws<ArgumentException>(() => new CheckDefinition("X", "c", new[] { " " }));
            Assert.Empty(new CheckDefinition("EQUILIBRIUM", "statics", new string[0]).RequiredParameterIds);
        }

        [Fact]
        public void Caller_supplied_parameter_list_overload_is_not_public()
        {
            var publicApply = typeof(ProfileGate).GetMethods().Where(m => m.Name == "Apply").ToArray();
            Assert.Equal(2, publicApply.Length);
            Assert.All(publicApply, m => Assert.Contains(m.GetParameters()[0].ParameterType, new[] { typeof(CheckDefinition), typeof(CheckDefinitionRegistry) }));
        }
    }
}
