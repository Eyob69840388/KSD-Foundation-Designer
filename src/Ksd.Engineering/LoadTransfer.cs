using System;
using System.Collections.Generic;
using System.Globalization;
using Ksd.Domain.Units;

namespace Ksd.Engineering.Actions
{
    /// <summary>
    /// Cartesian 3-vector of doubles. Units are carried by the wrapping types
    /// (<see cref="Point3"/> in m, <see cref="ForceVector"/> in kN, <see cref="MomentVector"/> in kN·m).
    /// </summary>
    public readonly struct Vec3 : IEquatable<Vec3>
    {
        public double X { get; }
        public double Y { get; }
        public double Z { get; }

        public Vec3(double x, double y, double z)
        {
            if (!Fin(x) || !Fin(y) || !Fin(z)) throw new ArgumentOutOfRangeException(nameof(x), "Vector components must be finite.");
            X = x; Y = y; Z = z;
        }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.X, -a.Y, -a.Z);
        public static Vec3 operator *(Vec3 a, double k) => new Vec3(a.X * k, a.Y * k, a.Z * k);
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static double Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public double MaxAbs => Math.Max(Math.Abs(X), Math.Max(Math.Abs(Y), Math.Abs(Z)));
        public bool Equals(Vec3 o) => X == o.X && Y == o.Y && Z == o.Z;
        public override bool Equals(object? o) => o is Vec3 v && Equals(v);
        public override int GetHashCode() => (X, Y, Z).GetHashCode();
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0:R}, {1:R}, {2:R})", X, Y, Z);
        private static bool Fin(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }

    /// <summary>Point in a right-handed Cartesian frame, metres.</summary>
    public readonly struct Point3
    {
        public Vec3 M { get; }
        public Point3(double xm, double ym, double zm) { M = new Vec3(xm, ym, zm); }
        public Point3(Vec3 metres) { M = metres; }
        public static Point3 From(Length x, Length y, Length z) => new Point3(x.Metre, y.Metre, z.Metre);
        public static readonly Point3 Origin = new Point3(0, 0, 0);
        public static Vec3 operator -(Point3 a, Point3 b) => a.M - b.M;
        public override string ToString() => M + " m";
    }

    /// <summary>Force vector, kN (canonical global unit, FD-02 §3).</summary>
    public readonly struct ForceVector
    {
        public Vec3 KN { get; }
        public ForceVector(double xkN, double ykN, double zkN) { KN = new Vec3(xkN, ykN, zkN); }
        public ForceVector(Vec3 kN) { KN = kN; }
        public static ForceVector From(Force x, Force y, Force z) => new ForceVector(x.Kilonewton, y.Kilonewton, z.Kilonewton);
        public Force X => Force.Kilonewtons(KN.X);
        public Force Y => Force.Kilonewtons(KN.Y);
        public Force Z => Force.Kilonewtons(KN.Z);
        public override string ToString() => KN + " kN";
    }

    /// <summary>Moment vector (right-hand rule), kN·m.</summary>
    public readonly struct MomentVector
    {
        public Vec3 KNm { get; }
        public MomentVector(double xkNm, double ykNm, double zkNm) { KNm = new Vec3(xkNm, ykNm, zkNm); }
        public MomentVector(Vec3 kNm) { KNm = kNm; }
        public static MomentVector From(Moment x, Moment y, Moment z) => new MomentVector(x.KilonewtonMetre, y.KilonewtonMetre, z.KilonewtonMetre);
        public Moment X => Moment.KilonewtonMetres(KNm.X);
        public Moment Y => Moment.KilonewtonMetres(KNm.Y);
        public Moment Z => Moment.KilonewtonMetres(KNm.Z);
        public override string ToString() => KNm + " kN·m";
    }

    /// <summary>
    /// A concurrent signed action: force F and couple M, both acting at <see cref="At"/>. Six signed
    /// components are kept; nothing is enveloped or made absolute (FD-02 §3, §5). The sign meaning
    /// (action on the foundation vs reaction on the structure) is the caller's responsibility;
    /// <see cref="Negated"/> is provided but never applied implicitly (no ETABS convention assumed).
    /// </summary>
    public readonly struct PointAction
    {
        public Point3 At { get; }
        public ForceVector F { get; }
        public MomentVector M { get; }
        public string? SourceId { get; }

        public PointAction(Point3 at, ForceVector f, MomentVector m, string? sourceId = null)
        {
            At = at; F = f; M = m; SourceId = sourceId;
        }

        public PointAction Negated() => new PointAction(At, new ForceVector(-F.KN), new MomentVector(-M.KNm), SourceId);
    }

    /// <summary>Orthonormal right-handed rotation (rows are the target axes expressed in the source frame).</summary>
    public sealed class Rotation3
    {
        public const double OrthonormalityTolerance = 1e-12;
        private readonly double[,] _r;

        private Rotation3(double[,] r) { _r = r; }

        /// <summary>
        /// Build from the three target axes expressed in source coordinates. Rejects non-unit,
        /// non-orthogonal or left-handed sets (|RRᵀ − I| and |det − 1| within 1e-12).
        /// </summary>
        public static Rotation3 FromAxes(Vec3 xAxis, Vec3 yAxis, Vec3 zAxis)
        {
            var r = new double[3, 3]
            {
                { xAxis.X, xAxis.Y, xAxis.Z },
                { yAxis.X, yAxis.Y, yAxis.Z },
                { zAxis.X, zAxis.Y, zAxis.Z },
            };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    double dot = r[i, 0] * r[j, 0] + r[i, 1] * r[j, 1] + r[i, 2] * r[j, 2];
                    double expected = i == j ? 1.0 : 0.0;
                    if (Math.Abs(dot - expected) > OrthonormalityTolerance)
                        throw new ArgumentException($"Axes are not orthonormal (row {i}·row {j} = {dot:R}).");
                }
            double det = r[0, 0] * (r[1, 1] * r[2, 2] - r[1, 2] * r[2, 1])
                       - r[0, 1] * (r[1, 0] * r[2, 2] - r[1, 2] * r[2, 0])
                       + r[0, 2] * (r[1, 0] * r[2, 1] - r[1, 1] * r[2, 0]);
            if (Math.Abs(det - 1.0) > OrthonormalityTolerance)
                throw new ArgumentException($"Axes are not right-handed (det = {det:R}).");
            return new Rotation3(r);
        }

        /// <summary>Rotation by an angle (radians) about the source z axis (plan rotation).</summary>
        public static Rotation3 AboutZ(double angleRad)
        {
            double c = Math.Cos(angleRad), s = Math.Sin(angleRad);
            // Target x axis at +angle from source x: rows are target axes in source coordinates.
            return FromAxes(new Vec3(c, s, 0), new Vec3(-s, c, 0), new Vec3(0, 0, 1));
        }

        public static Rotation3 Identity => FromAxes(new Vec3(1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, 1));

        /// <summary>Components of a source-frame vector in the target frame: v' = R v.</summary>
        public Vec3 Apply(Vec3 v) => new Vec3(
            _r[0, 0] * v.X + _r[0, 1] * v.Y + _r[0, 2] * v.Z,
            _r[1, 0] * v.X + _r[1, 1] * v.Y + _r[1, 2] * v.Z,
            _r[2, 0] * v.X + _r[2, 1] * v.Y + _r[2, 2] * v.Z);

        /// <summary>Inverse map: v = Rᵀ v'.</summary>
        public Vec3 ApplyInverse(Vec3 v) => new Vec3(
            _r[0, 0] * v.X + _r[1, 0] * v.Y + _r[2, 0] * v.Z,
            _r[0, 1] * v.X + _r[1, 1] * v.Y + _r[2, 1] * v.Z,
            _r[0, 2] * v.X + _r[1, 2] * v.Y + _r[2, 2] * v.Z);
    }

    /// <summary>
    /// A target frame: origin (in source coordinates, m) and orientation. Points map as
    /// p' = R (p − origin); force and moment vectors as v' = R v (moments are axial vectors and,
    /// under a proper rotation, transform like forces).
    /// </summary>
    public sealed class Frame
    {
        public Frame(Point3 origin, Rotation3 rotation)
        {
            Origin = origin;
            Rotation = rotation ?? throw new ArgumentNullException(nameof(rotation));
        }

        public Point3 Origin { get; }
        public Rotation3 Rotation { get; }

        public Point3 ToLocal(Point3 p) => new Point3(Rotation.Apply(p - Origin));
        public PointAction ToLocal(PointAction a) => new PointAction(ToLocal(a.At),
            new ForceVector(Rotation.Apply(a.F.KN)), new MomentVector(Rotation.Apply(a.M.KNm)), a.SourceId);
        public Point3 ToSource(Point3 p) => new Point3(Rotation.ApplyInverse(p.M) + Origin.M);
        public PointAction ToSource(PointAction a) => new PointAction(ToSource(a.At),
            new ForceVector(Rotation.ApplyInverse(a.F.KN)), new MomentVector(Rotation.ApplyInverse(a.M.KNm)), a.SourceId);
    }

    /// <summary>
    /// Load-transfer mathematics (FD-01 SRS-03; FD-02 §5; FD-03 §3.3, ETD-02/ETD-18):
    ///   F = Σ Fᵢ ;  M_O = Σ [ Mᵢ + (rᵢ − O) × Fᵢ ].
    /// Pure functions on in-memory records; no ETABS table, field or sign convention is assumed.
    /// </summary>
    public static class LoadTransfer
    {
        /// <summary>
        /// Resultant of concurrent actions about reference point O. Accumulates in raw doubles and
        /// rejects a non-finite result arising from sum or cross-product overflow with an
        /// <see cref="OverflowException"/> (PM review #5 item 6); inputs are already finite by construction.
        /// </summary>
        public static PointAction Resultant(IEnumerable<PointAction> actions, Point3 reference)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));
            double fx = 0, fy = 0, fz = 0, mx = 0, my = 0, mz = 0;
            int n = 0;
            foreach (var a in actions)
            {
                var f = a.F.KN;
                var m = a.M.KNm;
                var rx = a.At.M.X - reference.M.X;
                var ry = a.At.M.Y - reference.M.Y;
                var rz = a.At.M.Z - reference.M.Z;
                fx += f.X; fy += f.Y; fz += f.Z;
                mx += m.X + (ry * f.Z - rz * f.Y);
                my += m.Y + (rz * f.X - rx * f.Z);
                mz += m.Z + (rx * f.Y - ry * f.X);
                n++;
            }
            if (n == 0) throw new ArgumentException("At least one action is required.", nameof(actions));
            RequireFinite(fx, fy, fz, mx, my, mz, "resultant");
            return new PointAction(reference, new ForceVector(fx, fy, fz), new MomentVector(mx, my, mz), "resultant");
        }

        /// <summary>Move an action to a new reference point: M' = M + (r − O') × F; F unchanged. Overflow → OverflowException.</summary>
        public static PointAction TransferTo(PointAction a, Point3 newReference)
        {
            var f = a.F.KN;
            double rx = a.At.M.X - newReference.M.X, ry = a.At.M.Y - newReference.M.Y, rz = a.At.M.Z - newReference.M.Z;
            double mx = a.M.KNm.X + (ry * f.Z - rz * f.Y);
            double my = a.M.KNm.Y + (rz * f.X - rx * f.Z);
            double mz = a.M.KNm.Z + (rx * f.Y - ry * f.X);
            RequireFinite(mx, my, mz, 0, 0, 0, "transferred moment");
            return new PointAction(newReference, a.F, new MomentVector(mx, my, mz), a.SourceId);
        }

        private static void RequireFinite(double a, double b, double c, double d, double e, double f, string what)
        {
            foreach (var v in new[] { a, b, c, d, e, f })
                if (double.IsNaN(v) || double.IsInfinity(v))
                    throw new OverflowException($"Non-finite {what} component (floating-point overflow); the input actions are outside the representable range.");
        }

        /// <summary>
        /// Equilibrium residual of a set of actions about O (forces and moments that should sum to
        /// zero, e.g. applied actions plus reactions). Returned per component for TOL-T04/T05/T06.
        /// </summary>
        public static (Vec3 ForceResidual, Vec3 MomentResidual) Residual(IEnumerable<PointAction> actions, Point3 reference)
        {
            var r = Resultant(actions, reference);
            return (r.F.KN, r.M.KNm);
        }

        /// <summary>Force scale for scaled residuals: sum of absolute applied force components (FD-04 §2 / C02 §4).</summary>
        public static double ForceScale(IEnumerable<PointAction> applied)
        {
            if (applied == null) throw new ArgumentNullException(nameof(applied));
            double s = 0;
            foreach (var a in applied)
            {
                s += Math.Abs(a.F.KN.X) + Math.Abs(a.F.KN.Y) + Math.Abs(a.F.KN.Z);
                if (double.IsNaN(s) || double.IsInfinity(s))
                    throw new OverflowException("Force scale accumulation overflows (non-finite); the applied actions are outside the representable range.");
            }
            return s;
        }

        /// <summary>
        /// Location of the vertical resultant on the plane z = z0 for a net downward force (Fz &lt; 0),
        /// from moment equilibrium of the actions about a point on that plane. Valid for the plane
        /// containing the reference; horizontal forces are assumed balanced in that plane. Returns
        /// null when Fz ≥ 0 (no compressive resultant) or the location is not finite (near-zero Fz). Derivation: an upward reaction n = −Fz at
        /// (x, y, z0) has moment (y−Oy)·n, −(x−Ox)·n about O; equilibrium with M_O gives
        /// x = Ox + M_Oy / n and y = Oy − M_Ox / n.
        /// </summary>
        public static (double Xm, double Ym)? VerticalResultantLocation(PointAction resultantAboutPlanePoint)
        {
            double fz = resultantAboutPlanePoint.F.KN.Z;
            if (!(fz < 0)) return null;
            double n = -fz;
            var o = resultantAboutPlanePoint.At.M;
            double x = o.X + resultantAboutPlanePoint.M.KNm.Y / n;
            double y = o.Y - resultantAboutPlanePoint.M.KNm.X / n;
            // A near-zero vertical force can push the location beyond the double range: no finite
            // location exists, so report none. Whether a finite location lies within the base is
            // the contact solver's decision (no threshold is invented here).
            if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y)) return null;
            return (x, y);
        }
    }
}
