using System;
using System.Linq;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Contact;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>D5: rigid rectangular contact (FD-03 §4; FD-04 V01/T01–T05/V07; E04-03).</summary>
    public sealed class D5_RigidContactTests
    {
        private static ContactResult S(double L, double B, double N, double Qx, double Qy) =>
            RigidContactSolver.Solve(new RectangularContactInput(Length.Metres(L), Length.Metres(B),
                Force.Kilonewtons(N), Moment.KilonewtonMetres(Qx), Moment.KilonewtonMetres(Qy)));

        private static void Kpa(double actual, double reference)
        {
            var c = ToleranceRegistry.Compare("TOL-T01", Stress.Kilopascals(actual), Stress.Kilopascals(reference));
            Assert.True(c.Outcome == ComparisonOutcome.Within, c.ToString());
        }

        private static void Valid(ContactResult r)
        {
            Assert.True(r.IsMathematicallyValid, r.Detail);
            Assert.Equal(ComparisonOutcome.Within, r.Equilibrium!.Outcome);
            Assert.False(r.IsEngineeringAcceptance);
        }

        // ------------------------------------------------------------------ documented benchmarks
        [Fact]
        public void V01_T03_uniaxial_partial_contact()
        {
            var r = S(3, 3, 1800, 1200, 0);
            Valid(r);
            Assert.Equal(ContactStatus.PartialContact, r.Status);
            Kpa(r.MaxPressure.Kilopascal, 480);
            Assert.Equal(7.5, r.ContactArea.SquareMetre, 9);
            Assert.Equal(5.0 / 6.0, r.ContactFraction, 9);
            Assert.Equal(0.0, r.MinPressure.Kilopascal);
            Assert.True(r.LinearMinCornerPressure.Kilopascal < 0);
            Assert.Equal(1200.0 / 1800.0, r.ResultantLocation.X, 12);
            Assert.Equal(-1.0, r.ContactPolygon.Min(p => p.X), 9);     // compressed length 2.5 m from the +x edge
            Assert.Equal(1.5, r.MaxPressureAt.X, 12);
        }

        [Fact]
        public void T02_full_contact_at_the_boundary()
        {
            var r = S(3, 3, 1800, 900, 0);
            Valid(r);
            Assert.Equal(ContactStatus.FullContact, r.Status);
            Kpa(r.MaxPressure.Kilopascal, 400);
            Assert.Equal(0.0, r.MinPressure.Kilopascal, 9);
            Assert.Equal(1.0, r.ContactFraction, 12);
        }

        [Fact]
        public void T01_concentric()
        {
            var r = S(3, 3, 1800, 0, 0);
            Valid(r);
            Assert.Equal(ContactStatus.FullContact, r.Status);
            Kpa(r.MaxPressure.Kilopascal, 200);
            Kpa(r.MinPressure.Kilopascal, 200);
        }

        [Fact]
        public void V07_T05_biaxial_full_contact_corners()
        {
            var r = S(3, 3, 1800, 450, 450);
            Valid(r);
            Assert.Equal(ContactStatus.FullContact, r.Status);
            Kpa(r.MaxPressure.Kilopascal, 400);
            Assert.Equal(0.0, r.MinPressure.Kilopascal, 9);
            double Corner(double x, double y) => r.CoefA + r.CoefBx * x + r.CoefBy * y;
            Kpa(Corner(-1.5, 1.5), 200);
            Kpa(Corner(1.5, -1.5), 200);
            Assert.Equal(0.0, Corner(-1.5, -1.5), 9);
        }

        [Fact]
        public void V07_extension_biaxial_partial_contact_benchmark()
        {
            // Inputs: FD-03 §9 V07 / FD-04 T05 (3 × 3 m, N = 1800 kN, Qx = Qy = 600 kN·m; linear min −66.6667 kPa).
            // Reference values: advisor independent oracle (exact polygon integration, cross-checked by quadrature);
            // NOT stated in a controlled document.
            var r = S(3, 3, 1800, 600, 600);
            Valid(r);
            Assert.Equal(ContactStatus.PartialContact, r.Status);
            Assert.Equal(-200.0 / 3.0, r.LinearMinCornerPressure.Kilopascal, 9);
            Kpa(r.MaxPressure.Kilopascal, 470.211243);
            Assert.Equal(8.683389, r.ContactArea.SquareMetre, 6);       // reference given to 6 decimals
            Assert.Equal(r.CoefBx, r.CoefBy, 9);                          // symmetric load -> symmetric plane
        }

        [Fact]
        public void E04_03_manufactured_triangle_is_recovered()
        {
            var r = S(3, 3, 900, 675, 675);
            Valid(r);
            Assert.Equal(ContactStatus.PartialContact, r.Status);
            Kpa(r.MaxPressure.Kilopascal, 600);
            Assert.Equal(4.5, r.ContactArea.SquareMetre, 9);
            Assert.Equal(0.0, r.CoefA, 6);
            Assert.Equal(200.0, r.CoefBx, 6);
            Assert.Equal(200.0, r.CoefBy, 6);
            Assert.Equal(3, r.ContactPolygon.Count);
        }

        [Fact]
        public void T04_resultant_on_the_edge_has_no_solution()
        {
            Assert.Equal(ContactStatus.ResultantNotAdmissible, S(3, 3, 1800, 2700, 0).Status);
            Assert.Equal(ContactStatus.ResultantNotAdmissible, S(3, 3, 1800, 0, -2700).Status);
            Assert.Equal(ContactStatus.ResultantNotAdmissible, S(3, 3, 1800, 3000, 100).Status);
        }

        // ------------------------------------------------------------------ independent analytical fixtures
        [Fact]
        public void Uniaxial_closed_form_on_a_rectangle_in_both_directions()
        {
            var rng = new Random(5);
            for (int k = 0; k < 200; k++)
            {
                double L = 2 + rng.NextDouble() * 4, B = 1.5 + rng.NextDouble() * 3, N = 500 + rng.NextDouble() * 3000;
                double e = L / 6 + (L / 2 - L / 6) * (0.02 + 0.96 * rng.NextDouble());
                double sgn = rng.Next(2) == 0 ? -1 : 1;
                var r = S(L, B, N, sgn * N * e, 0);
                Valid(r);
                double t = 3 * (L / 2 - e);
                Kpa(r.MaxPressure.Kilopascal, 2 * N / (B * t));
                Assert.Equal(B * t, r.ContactArea.SquareMetre, 6);
                // same in y on the swapped rectangle
                var ry = S(B, L, N, 0, sgn * N * e);
                Valid(ry);
                Kpa(ry.MaxPressure.Kilopascal, 2 * N / (B * t));
            }
        }

        [Fact]
        public void Full_contact_linear_formula_and_corner_criterion()
        {
            var rng = new Random(6);
            for (int k = 0; k < 200; k++)
            {
                double L = 2 + rng.NextDouble() * 4, B = 1.5 + rng.NextDouble() * 3, N = 1000;
                double s = rng.NextDouble() * 0.999;      // 6|ex|/L + 6|ey|/B = s ≤ 1
                double share = rng.NextDouble();
                double ex = (rng.Next(2) == 0 ? -1 : 1) * share * s * L / 6, ey = (rng.Next(2) == 0 ? -1 : 1) * (1 - share) * s * B / 6;
                var r = S(L, B, N, N * ex, N * ey);
                Valid(r);
                Assert.Equal(ContactStatus.FullContact, r.Status);
                Kpa(r.MaxPressure.Kilopascal, N / (L * B) * (1 + 6 * Math.Abs(ex) / L + 6 * Math.Abs(ey) / B));
                Kpa(r.MinPressure.Kilopascal, N / (L * B) * (1 - 6 * Math.Abs(ex) / L - 6 * Math.Abs(ey) / B));
            }
        }

        [Fact]
        public void Partial_contact_equilibrium_checked_by_independent_quadrature()
        {
            var r = S(4, 2.5, 2000, 900, 350);   // biaxial, partial
            Valid(r);
            Assert.Equal(ContactStatus.PartialContact, r.Status);
            int n = 1600; double L = 4, B = 2.5, dA = L / n * (B / n), sN = 0, sQx = 0, sQy = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    double x = -L / 2 + (i + 0.5) * L / n, y = -B / 2 + (j + 0.5) * B / n;
                    double q = Math.Max(0, r.CoefA + r.CoefBx * x + r.CoefBy * y);
                    sN += q * dA; sQx += x * q * dA; sQy += y * q * dA;
                }
            Assert.Equal(2000, sN, 0);      // quadrature resolution ~1e-4 relative
            Assert.Equal(900, sQx, 0);
            Assert.Equal(350, sQy, 0);
        }

        // ------------------------------------------------------------------ symmetry, rotation, transitions
        [Fact]
        public void Symmetry_mirror_and_swap()
        {
            var a = S(3, 3, 1800, 700, 300);
            var b = S(3, 3, 1800, -700, 300);   // mirror in x
            var c = S(3, 3, 1800, 300, 700);    // swap axes on a square
            Valid(a); Valid(b); Valid(c);
            Assert.Equal(a.MaxPressure.Kilopascal, b.MaxPressure.Kilopascal, 9);
            Assert.Equal(a.ContactArea.SquareMetre, b.ContactArea.SquareMetre, 9);
            Assert.Equal(-a.MaxPressureAt.X, b.MaxPressureAt.X, 9);
            Assert.Equal(a.MaxPressure.Kilopascal, c.MaxPressure.Kilopascal, 9);
            Assert.Equal(a.CoefBx, c.CoefBy, 9);
        }

        [Fact]
        public void Plan_rotation_by_90_degrees_is_invariant()
        {
            // Rotating the base 90°: L' = B, B' = L, x' = y, y' = −x  =>  Qx' = Qy, Qy' = −Qx.
            var a = S(4, 2, 1500, 800, 250);
            var b = S(2, 4, 1500, 250, -800);
            Valid(a); Valid(b);
            Assert.Equal(a.Status, b.Status);
            Assert.Equal(a.MaxPressure.Kilopascal, b.MaxPressure.Kilopascal, 8);
            Assert.Equal(a.ContactArea.SquareMetre, b.ContactArea.SquareMetre, 8);
        }

        [Fact]
        public void Boundary_transition_is_continuous()
        {
            double L = 3, B = 3, N = 1800;
            // exactly on 6ex/L + 6ey/B = 1
            var on = S(L, B, N, N * 0.25, N * 0.25);
            Valid(on);
            Assert.Equal(ContactStatus.FullContact, on.Status);
            var just = S(L, B, N, N * 0.25 * (1 + 1e-7), N * 0.25 * (1 + 1e-7));
            Valid(just);
            Assert.Equal(ContactStatus.PartialContact, just.Status);
            Assert.Equal(on.MaxPressure.Kilopascal, just.MaxPressure.Kilopascal, 3);
            Assert.Equal(1.0, just.ContactFraction, 5);
        }

        [Fact]
        public void Robust_convergence_over_random_admissible_resultants_including_near_edges()
        {
            var rng = new Random(7);
            for (int k = 0; k < 400; k++)
            {
                double L = 1 + rng.NextDouble() * 6, B = 1 + rng.NextDouble() * 6, N = 10 + rng.NextDouble() * 5000;
                double fx = (rng.NextDouble() * 2 - 1) * 0.995, fy = (rng.NextDouble() * 2 - 1) * 0.995;
                var r = S(L, B, N, N * fx * L / 2, N * fy * B / 2);
                Valid(r);
                Assert.All(r.ContactPolygon, p => Assert.True(r.CoefA + r.CoefBx * p.X + r.CoefBy * p.Y >= -1e-6 * r.MaxPressure.Kilopascal));
                Assert.InRange(r.ContactFraction, 0, 1 + 1e-12);
            }
        }

        // ------------------------------------------------------------------ invalid inputs and separation
        [Fact]
        public void Invalid_and_uplift_inputs()
        {
            Assert.Equal(ContactStatus.NoCompression, S(3, 3, 0, 0, 0).Status);
            Assert.Equal(ContactStatus.NoCompression, S(3, 3, -100, 0, 0).Status);
            Assert.Equal(ContactStatus.InvalidInput, S(0, 3, 100, 0, 0).Status);
            Assert.Equal(ContactStatus.InvalidInput, S(3, -1, 100, 0, 0).Status);
            Assert.Throws<ArgumentOutOfRangeException>(() => S(3, 3, double.NaN, 0, 0));
            Assert.Throws<ArgumentNullException>(() => RigidContactSolver.Solve(null!));
            Assert.False(S(3, 3, 0, 0, 0).IsMathematicallyValid);
        }

        [Fact]
        public void Valid_solution_is_never_engineering_acceptance()
        {
            var r = S(3, 3, 1800, 1200, 0);
            Assert.True(r.IsMathematicallyValid);
            Assert.False(r.IsEngineeringAcceptance);
        }

        [Fact]
        public void Input_from_D4_resultant_at_base_centroid()
        {
            // E02-T01 actions transferred to the base centroid O on the founding plane: N = 1500, Qx = My = 2720.
            var acts = new[]
            {
                new PointAction(new Point3(0, 0, 0.5), new ForceVector(30, 0, -600), new MomentVector(0, 20, 0)),
                new PointAction(new Point3(3, 0, 0.5), new ForceVector(-10, 0, -900), new MomentVector(0, -10, 0)),
            };
            var atO = LoadTransfer.Resultant(acts, Point3.Origin);
            var input = RectangularContactInput.FromResultantAtBaseCentroid(Length.Metres(6), Length.Metres(3), atO);
            Assert.Equal(1500.0, input.N.Kilonewton, 9);
            Assert.Equal(2720.0, input.Qx.KilonewtonMetre, 9);
            Assert.Equal(0.0, input.Qy.KilonewtonMetre, 9);
            var r = RigidContactSolver.Solve(input);
            Valid(r);
            Assert.Equal(2720.0 / 1500.0, r.ResultantLocation.X, 12);
        }
    }
}
