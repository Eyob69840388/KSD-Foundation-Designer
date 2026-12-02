using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>D4: pure load-transfer mathematics on synthetic in-memory records.</summary>
    public sealed class D4_LoadTransferTests
    {
        private static PointAction A(double x, double y, double z, double fx, double fy, double fz, double mx = 0, double my = 0, double mz = 0, string? id = null) =>
            new PointAction(new Point3(x, y, z), new ForceVector(fx, fy, fz), new MomentVector(mx, my, mz), id);

        private static void Within(string tol, double actual, double reference, FloorUnit unit)
        {
            var c = ToleranceRegistry.Compare(tol, actual, reference, floorUnit: unit);
            Assert.True(c.Outcome == ComparisonOutcome.Within, c.ToString());
        }

        // ------------------------------------------------------------------ E02-T01 documented fixture
        [Fact]
        public void E02_T01_signed_transfer_fixture()
        {
            // FD-03 §3.4: A=(0,0,0.5), B=(3,0,0.5) relative to O; FA=(30,0,−600), FB=(−10,0,−900) kN;
            // MA=(0,20,0), MB=(0,−10,0) kN·m. Expected F=(20,0,−1500); My=35+2685=2720; x=1.81333 m.
            var actions = new[]
            {
                A(0, 0, 0.5, 30, 0, -600, my: 20, id: "A"),
                A(3, 0, 0.5, -10, 0, -900, my: -10, id: "B"),
            };
            var r = LoadTransfer.Resultant(actions, Point3.Origin);
            Within("TOL-T01", r.F.KN.X, 20, FloorUnit.Kilonewton);
            Within("TOL-T01", r.F.KN.Y, 0, FloorUnit.Kilonewton);
            Within("TOL-T01", r.F.KN.Z, -1500, FloorUnit.Kilonewton);
            Within("TOL-T01", r.M.KNm.X, 0, FloorUnit.KilonewtonMetre);
            Within("TOL-T01", r.M.KNm.Y, 2720, FloorUnit.KilonewtonMetre);
            Within("TOL-T01", r.M.KNm.Z, 0, FloorUnit.KilonewtonMetre);

            // individual contributions as documented
            Within("TOL-T01", LoadTransfer.Resultant(new[] { actions[0] }, Point3.Origin).M.KNm.Y, 35, FloorUnit.KilonewtonMetre);
            Within("TOL-T01", LoadTransfer.Resultant(new[] { actions[1] }, Point3.Origin).M.KNm.Y, 2685, FloorUnit.KilonewtonMetre);

            var loc = LoadTransfer.VerticalResultantLocation(r);
            Assert.NotNull(loc);
            Within("TOL-T01", loc!.Value.Xm * 1000, 2720.0 / 1500.0 * 1000, FloorUnit.Millimetre);    // 1813.333… mm
            Within("TOL-T01", loc.Value.Ym * 1000, 0, FloorUnit.Millimetre);
        }

        [Fact]
        public void Typed_unit_inputs_give_identical_results()
        {
            var a = new PointAction(Point3.From(Length.Millimetres(3000), Length.Millimetres(0), Length.Millimetres(500)),
                ForceVector.From(Force.Newtons(-10000), Force.Newtons(0), Force.Newtons(-900000)),
                MomentVector.From(Moment.NewtonMillimetres(0), Moment.NewtonMillimetres(-10e6), Moment.NewtonMillimetres(0)));
            var r = LoadTransfer.Resultant(new[] { a }, Point3.Origin);
            Within("TOL-T01", r.M.KNm.Y, 2685, FloorUnit.KilonewtonMetre);
            Assert.Equal(-900000.0, r.F.Z.Newton, 6);
        }

        // ------------------------------------------------------------------ invariance and equilibrium
        private static List<PointAction> RandomActions(Random rng, int n)
        {
            double R(double s) => (rng.NextDouble() - 0.5) * 2 * s;
            return Enumerable.Range(0, n).Select(i => A(R(10), R(10), R(3), R(500), R(500), R(2000), R(300), R(300), R(100))).ToList();
        }

        [Fact]
        public void Reference_change_matches_direct_resultant()
        {
            var rng = new Random(1);
            for (int k = 0; k < 200; k++)
            {
                var acts = RandomActions(rng, 1 + rng.Next(6));
                var o1 = new Point3(rng.NextDouble(), rng.NextDouble(), rng.NextDouble());
                var o2 = new Point3(-rng.NextDouble() * 5, rng.NextDouble() * 5, -1);
                var viaTransfer = LoadTransfer.TransferTo(LoadTransfer.Resultant(acts, o1), o2);
                var direct = LoadTransfer.Resultant(acts, o2);
                AssertVec(direct.F.KN, viaTransfer.F.KN);
                AssertVec(direct.M.KNm, viaTransfer.M.KNm);
            }
        }

        [Fact]
        public void Adding_the_negated_resultant_gives_zero_residual_within_TOL_T04()
        {
            var rng = new Random(2);
            for (int k = 0; k < 200; k++)
            {
                var acts = RandomActions(rng, 2 + rng.Next(5));
                var o = new Point3(rng.NextDouble() * 3, rng.NextDouble() * 3, 0);
                var balancing = LoadTransfer.Resultant(acts, o).Negated();
                var all = acts.Concat(new[] { balancing }).ToList();
                var (fr, mr) = LoadTransfer.Residual(all, new Point3(7, -2, 1));   // any point: equilibrium is point-independent
                var check = ToleranceRegistry.CheckResidual("TOL-T04", new[] { fr.X, fr.Y, fr.Z }, new[] { mr.X, mr.Y, mr.Z },
                    LoadTransfer.ForceScale(acts), characteristicLength: 20, requireCompleteVector: true);
                Assert.True(check.Outcome == ComparisonOutcome.Within, check.ToString());
            }
        }

        [Fact]
        public void Rigid_translation_of_points_and_reference_leaves_moment_unchanged()
        {
            var rng = new Random(3);
            var acts = RandomActions(rng, 5);
            var o = new Point3(1, 2, 0);
            var shift = new Vec3(12.5, -7.25, 3);
            var moved = acts.Select(a => new PointAction(new Point3(a.At.M + shift), a.F, a.M)).ToList();
            var r1 = LoadTransfer.Resultant(acts, o);
            var r2 = LoadTransfer.Resultant(moved, new Point3(o.M + shift));
            AssertVec(r1.M.KNm, r2.M.KNm);
            AssertVec(r1.F.KN, r2.F.KN);
        }

        [Fact]
        public void Coordinate_transformation_commutes_with_resultant()
        {
            var rng = new Random(4);
            for (int k = 0; k < 100; k++)
            {
                var acts = RandomActions(rng, 4);
                var o = new Point3(rng.NextDouble(), rng.NextDouble(), 0);
                var frame = new Frame(new Point3(3, -1, 0.5), Rotation3.AboutZ(rng.NextDouble() * 2 * Math.PI));
                var localOfResultant = frame.ToLocal(LoadTransfer.Resultant(acts, o));
                var resultantOfLocal = LoadTransfer.Resultant(acts.Select(frame.ToLocal), frame.ToLocal(o));
                AssertVec(localOfResultant.F.KN, resultantOfLocal.F.KN);
                AssertVec(localOfResultant.M.KNm, resultantOfLocal.M.KNm);
                AssertVec(localOfResultant.At.M, resultantOfLocal.At.M);
                // round trip back to the source frame
                var back = frame.ToSource(localOfResultant);
                var original = LoadTransfer.Resultant(acts, o);
                AssertVec(original.M.KNm, back.M.KNm);
            }
        }

        [Fact]
        public void Plan_rotation_of_90_degrees_maps_axes_with_correct_signs()
        {
            var frame = new Frame(Point3.Origin, Rotation3.AboutZ(Math.PI / 2));   // local x = global y
            var a = frame.ToLocal(A(1, 0, 0, 10, 0, 0, mx: 5));
            AssertVec(new Vec3(0, -1, 0), a.At.M);
            AssertVec(new Vec3(0, -10, 0), a.F.KN);
            AssertVec(new Vec3(0, -5, 0), a.M.KNm);
        }

        [Fact]
        public void Invalid_rotations_are_rejected()
        {
            Assert.Throws<ArgumentException>(() => Rotation3.FromAxes(new Vec3(1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, -1))); // left-handed
            Assert.Throws<ArgumentException>(() => Rotation3.FromAxes(new Vec3(1, 0, 0), new Vec3(1, 1, 0), new Vec3(0, 0, 1)));  // not orthogonal
            Assert.Throws<ArgumentException>(() => Rotation3.FromAxes(new Vec3(2, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, 1)));  // not unit
        }

        [Fact]
        public void Signs_are_preserved_and_negation_is_explicit_only()
        {
            var a = A(0, 0, 0, 1, -2, 3, -4, 5, -6, "S1");
            var r = LoadTransfer.Resultant(new[] { a }, Point3.Origin);
            AssertVec(new Vec3(1, -2, 3), r.F.KN);
            AssertVec(new Vec3(-4, 5, -6), r.M.KNm);
            var n = a.Negated();
            AssertVec(new Vec3(-1, 2, -3), n.F.KN);
            Assert.Equal("S1", n.SourceId);
        }

        [Fact]
        public void Horizontal_force_lever_arm_is_included()
        {
            // 10 kN in +x applied 0.5 m above the reference: My = z·Fx = +5 kN·m (right-hand rule)
            var r = LoadTransfer.Resultant(new[] { A(0, 0, 0.5, 10, 0, 0) }, Point3.Origin);
            Within("TOL-T01", r.M.KNm.Y, 5, FloorUnit.KilonewtonMetre);
        }

        [Fact]
        public void Empty_input_and_non_finite_values_are_rejected()
        {
            Assert.Throws<ArgumentException>(() => LoadTransfer.Resultant(Array.Empty<PointAction>(), Point3.Origin));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Vec3(double.NaN, 0, 0));
            Assert.Null(LoadTransfer.VerticalResultantLocation(LoadTransfer.Resultant(new[] { A(0, 0, 0, 0, 0, 100) }, Point3.Origin)));
        }

        private static void AssertVec(Vec3 expected, Vec3 actual)
        {
            double scale = Math.Max(1.0, Math.Max(expected.MaxAbs, actual.MaxAbs));
            Assert.True((expected - actual).MaxAbs <= 1e-9 * scale, $"expected {expected}, actual {actual}");
        }
    }
}
