using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;

namespace Ksd.Engineering.Contact
{
    /// <summary>Outcome of the rigid contact solution. A valid solution is NOT engineering acceptance.</summary>
    public enum ContactStatus
    {
        /// <summary>Linear pressure non-negative everywhere (6|ex|/L + 6|ey|/B ≤ 1).</summary>
        FullContact,
        /// <summary>Compression-only solution with part of the base separated; equilibrium restored.</summary>
        PartialContact,
        /// <summary>N ≤ 0: no compressive resultant (uplift / tension); no compression-only equilibrium.</summary>
        NoCompression,
        /// <summary>Resultant on or outside the base boundary: no finite-area compression-only solution (FD-03 ETD-03).</summary>
        ResultantNotAdmissible,
        /// <summary>Iterative solver failed to meet TOL-T04 within the iteration limit.</summary>
        NonConvergence,
        /// <summary>Invalid geometry or non-finite input.</summary>
        InvalidInput,
    }

    /// <summary>Plan point of the contact polygon, metres, base-centroid coordinates.</summary>
    public readonly struct PlanPoint
    {
        public PlanPoint(double x, double y) { X = x; Y = y; }
        public double X { get; }
        public double Y { get; }
        public override string ToString() => FormattableString.Invariant($"({X:R}, {Y:R})");
    }

    /// <summary>
    /// Input for a rigid rectangular base (FD-03 §1 notation): L along x, B along y, origin at the plan
    /// centroid. N &gt; 0 is the downward vertical resultant; Qx = ∫x·q dA and Qy = ∫y·q dA are the signed
    /// first moments of the contact pressure about the centroid (for a resultant at (ex, ey): Qx = N·ex,
    /// Qy = N·ey). Gross/net, weights and water are the caller's responsibility (FD-03 §4 / E04 §3).
    /// </summary>
    public sealed class RectangularContactInput
    {
        public RectangularContactInput(Length l, Length b, Force n, Moment qx, Moment qy)
        {
            L = l; B = b; N = n; Qx = qx; Qy = qy;
        }

        public Length L { get; }
        public Length B { get; }
        public Force N { get; }
        public Moment Qx { get; }
        public Moment Qy { get; }

        /// <summary>
        /// Builds the input from a D4 resultant that has ALREADY been transferred to the base centroid on
        /// the founding plane (horizontal-force lever arms included by the caller via
        /// <see cref="LoadTransfer.TransferTo"/>). With z upward: N = −Fz; from moment equilibrium of an
        /// upward reaction, Qx = M_y and Qy = −M_x about the centroid.
        /// </summary>
        public static RectangularContactInput FromResultantAtBaseCentroid(Length l, Length b, PointAction resultantAtCentroid) =>
            new RectangularContactInput(l, b,
                Force.Kilonewtons(-resultantAtCentroid.F.KN.Z),
                Moment.KilonewtonMetres(resultantAtCentroid.M.KNm.Y),
                Moment.KilonewtonMetres(-resultantAtCentroid.M.KNm.X));
    }

    public sealed class ContactResult
    {
        internal ContactResult(ContactStatus status, string detail)
        {
            Status = status;
            Detail = detail;
            ContactPolygon = Array.Empty<PlanPoint>();
        }

        public ContactStatus Status { get; internal set; }
        public string Detail { get; internal set; }
        /// <summary>Pressure field q = max(0, A + Bx·x + By·y), kPa (coefficients A kPa, Bx/By kPa/m).</summary>
        public double CoefA { get; internal set; }
        public double CoefBx { get; internal set; }
        public double CoefBy { get; internal set; }
        public IReadOnlyList<PlanPoint> ContactPolygon { get; internal set; }
        public Area ContactArea { get; internal set; }
        /// <summary>Contact area / plan area (0–1). Not an acceptance criterion (FD-01 SRS-06; PD contact policy).</summary>
        public double ContactFraction { get; internal set; }
        public Stress MaxPressure { get; internal set; }
        public PlanPoint MaxPressureAt { get; internal set; }
        /// <summary>Minimum pressure over the base: the linear value for full contact, 0 for partial contact.</summary>
        public Stress MinPressure { get; internal set; }
        /// <summary>Linear (uncorrected) minimum corner pressure, reported for transparency; may be negative.</summary>
        public Stress LinearMinCornerPressure { get; internal set; }
        public PlanPoint ResultantLocation { get; internal set; }
        /// <summary>
        /// Final equilibrium recomputation of the returned pressure field (same exact polygon-integral routine
        /// as the solver, re-evaluated on the final polygon), checked with TOL-T04: force residual {∫q−N};
        /// moment residuals {∫xq−Qx, ∫yq−Qy}. It is NOT an independently implemented integration; the
        /// independent quadrature cross-checks live in the test suite.
        /// </summary>
        public ComparisonResult? Equilibrium { get; internal set; }
        public int Iterations { get; internal set; }
        public bool IsMathematicallyValid => Status == ContactStatus.FullContact || Status == ContactStatus.PartialContact;
        /// <summary>Always false: bearing resistance, permissible contact percentage and rigid-method
        /// applicability are separate checks (FD-03 §1, §4; FD-01 SRS-06/07).</summary>
        public bool IsEngineeringAcceptance => false;
    }

    /// <summary>
    /// Rigid rectangular base on uniform compression-only linear (Winkler-type) support: FD-03 §4
    /// (E04 §4–5, ETD-03). Full contact by the linear formula; otherwise the plane q = A + Bx·x + By·y is
    /// clipped to its positive half-plane and (A, Bx, By) are solved by safeguarded Newton iteration so
    /// that ∫q dA = N, ∫x q dA = Qx and ∫y q dA = Qy over the active polygon, using exact polygon moment
    /// integrals. Negative pressures are never clipped without re-solving equilibrium.
    /// </summary>
    public static class RigidContactSolver
    {
        public const int MaxIterations = 200;

        public static ContactResult Solve(RectangularContactInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            try
            {
                return SolveCore(input);
            }
            catch (Exception ex) when (ex is ArithmeticException || ex is ArgumentOutOfRangeException)
            {
                // Typed-unit guards (overflow / non-finite) raised inside the computation: controlled outcome.
                return new ContactResult(ContactStatus.InvalidInput, $"Input outside the representable numerical range ({ex.GetType().Name}: {ex.Message}).");
            }
        }

        private static bool Fin(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        private static ContactResult SolveCore(RectangularContactInput input)
        {
            double L = input.L.Metre, B = input.B.Metre, N = input.N.Kilonewton;
            double Qx = input.Qx.KilonewtonMetre, Qy = input.Qy.KilonewtonMetre;

            if (!(L > 0) || !(B > 0))
                return new ContactResult(ContactStatus.InvalidInput, "L and B must be positive.");
            if (!(N > 0))
                return new ContactResult(ContactStatus.NoCompression, $"N = {N:R} kN ≤ 0: no compressive resultant; compression-only equilibrium impossible (uplift).");

            double ex = Qx / N, ey = Qy / N;
            if (double.IsNaN(ex) || double.IsInfinity(ex) || double.IsNaN(ey) || double.IsInfinity(ey))
                return new ContactResult(ContactStatus.InvalidInput, "Eccentricity not finite.");
            if (Math.Abs(ex) >= L / 2 || Math.Abs(ey) >= B / 2)
                return new ContactResult(ContactStatus.ResultantNotAdmissible,
                    $"Resultant at ({ex:R}, {ey:R}) m is on or outside the base (|ex| < {L / 2:R}, |ey| < {B / 2:R} required): no finite compression-only solution.")
                { ResultantLocation = new PlanPoint(ex, ey) };

            var rect = new[] { new PlanPoint(-L / 2, -B / 2), new PlanPoint(L / 2, -B / 2), new PlanPoint(L / 2, B / 2), new PlanPoint(-L / 2, B / 2) };
            double A0 = L * B, Iy = B * L * L * L / 12, Ix = L * B * B * B / 12;
            double a = N / A0, bx = Qx / Iy, by = Qy / Ix;
            double linMin = rect.Min(p => a + bx * p.X + by * p.Y);
            double scaleF0 = N, scaleM0 = N * Math.Max(L, B);
            if (!Fin(A0) || !Fin(Iy) || !Fin(Ix) || !(A0 > 0) || !(Iy > 0) || !(Ix > 0) || !Fin(a) || !Fin(bx) || !Fin(by)
                || !Fin(linMin) || !Fin(scaleM0) || !(scaleM0 > 0))
                return new ContactResult(ContactStatus.InvalidInput,
                    "Geometry, pressure coefficients or equilibrium scales are not finite and positive for these inputs (extreme magnitudes).")
                { ResultantLocation = new PlanPoint(ex, ey) };

            var result = new ContactResult(ContactStatus.FullContact, "");
            result.ResultantLocation = new PlanPoint(ex, ey);
            result.LinearMinCornerPressure = Stress.Kilopascals(linMin);

            int iterations = 0;
            if (linMin < 0)
            {
                // Partial contact: safeguarded Newton on (a, bx, by) with exact polygon integrals.
                double scaleF = N, scaleM = N * Math.Max(L, B);
                double Res(double aa, double bbx, double bby, out double[] r, out double[,] J)
                {
                    var poly = Clip(rect, aa, bbx, bby);
                    var m = Moments(poly);
                    r = new[]
                    {
                        aa * m[0] + bbx * m[1] + bby * m[2] - N,
                        aa * m[1] + bbx * m[3] + bby * m[4] - Qx,
                        aa * m[2] + bbx * m[4] + bby * m[5] - Qy,
                    };
                    J = new[,] { { m[0], m[1], m[2] }, { m[1], m[3], m[4] }, { m[2], m[4], m[5] } };
                    if (!m.All(Fin) || !r.All(Fin)) return double.PositiveInfinity;   // non-finite intermediate: rejected step
                    double nrm = Math.Max(Math.Abs(r[0]) / scaleF, Math.Max(Math.Abs(r[1]), Math.Abs(r[2])) / scaleM);
                    return Fin(nrm) ? nrm : double.PositiveInfinity;
                }

                double tolT04 = ToleranceRegistry.Get("TOL-T04").Value;
                double norm = Res(a, bx, by, out var res, out var jac);
                bool converged = false;
                for (iterations = 1; iterations <= MaxIterations; iterations++)
                {
                    var step = Solve3(jac, res);
                    if (step == null) break;
                    double t = 1.0, newNorm = double.PositiveInfinity;
                    double na = a, nbx = bx, nby = by;
                    double[] nres = res; double[,] njac = jac;
                    for (int ls = 0; ls < 40; ls++)
                    {
                        na = a - t * step[0]; nbx = bx - t * step[1]; nby = by - t * step[2];
                        newNorm = Res(na, nbx, nby, out nres, out njac);
                        if (newNorm < norm || newNorm <= tolT04 * 1e-6) break;
                        t *= 0.5;
                    }
                    if (!(newNorm < norm) && !(newNorm <= tolT04 * 1e-6)) break;   // no descent: stalled
                    a = na; bx = nbx; by = nby; res = nres; jac = njac; norm = newNorm;
                    if (norm <= tolT04 * 1e-6) { converged = true; break; }      // converge well inside TOL-T04 (internal target 1e-12)
                }
                // Stopping above the internal target is acceptable when the residual already meets TOL-T04:
                // the final equilibrium recomputation below decides.
                if (!converged && norm <= tolT04) converged = true;
                if (!converged)
                {
                    result.Status = ContactStatus.NonConvergence;
                    result.Detail = $"Newton iteration did not converge within {MaxIterations} iterations (scaled residual {norm:G6}).";
                    result.Iterations = iterations;
                    return result;
                }
                result.Status = ContactStatus.PartialContact;
            }

            // Final field, polygon and equilibrium recomputation (re-evaluated on the final polygon; not an independent integrator).
            var finalPoly = linMin < 0 ? Clip(rect, a, bx, by) : rect.ToList();
            var mm = Moments(finalPoly);
            double fRes = a * mm[0] + bx * mm[1] + by * mm[2] - N;
            double mxRes = a * mm[1] + bx * mm[3] + by * mm[4] - Qx;
            double myRes = a * mm[2] + bx * mm[4] + by * mm[5] - Qy;
            if (!Fin(a) || !Fin(bx) || !Fin(by) || !mm.All(Fin) || !Fin(fRes) || !Fin(mxRes) || !Fin(myRes))
            {
                result.Status = ContactStatus.NonConvergence;
                result.Detail = "Final pressure field or equilibrium recomputation is not finite.";
                return result;
            }
            result.Equilibrium = ToleranceRegistry.CheckResidual("TOL-T04", new[] { fRes }, new[] { mxRes, myRes }, N, Math.Max(L, B));
            if (result.Equilibrium.Outcome != ComparisonOutcome.Within)
            {
                result.Status = ContactStatus.NonConvergence;
                result.Detail = "Final pressure field fails TOL-T04 equilibrium: " + result.Equilibrium.Detail;
                return result;
            }

            // Tensile pressure check on the active polygon (compression-only): vertices must be ≥ 0 within round-off.
            double pScale = Math.Abs(a) + (Math.Abs(bx) * L + Math.Abs(by) * B) / 2;
            if (finalPoly.Any(p => a + bx * p.X + by * p.Y < -1e-9 * pScale))
            {
                result.Status = ContactStatus.NonConvergence;
                result.Detail = "Tensile pressure on the contact polygon.";
                return result;
            }

            // Output validity (PM review #6): positive area, 0 < fraction ≤ 1 (round-off allowance 1e-12),
            // finite non-negative maximum pressure; otherwise no mathematically valid result is returned.
            double fraction = mm[0] / A0;
            var pmaxAt = finalPoly.OrderByDescending(p => a + bx * p.X + by * p.Y).First();
            double pmax = a + bx * pmaxAt.X + by * pmaxAt.Y;
            if (!(mm[0] > 0) || !Fin(fraction) || !(fraction > 0) || fraction > 1 + 1e-12 || !Fin(pmax) || pmax < 0)
            {
                result.Status = ContactStatus.NonConvergence;
                result.Detail = $"Invalid solution geometry (area {mm[0]:G6} m², fraction {fraction:G6}, pmax {pmax:G6} kPa).";
                return result;
            }
            result.CoefA = a; result.CoefBx = bx; result.CoefBy = by;
            result.ContactPolygon = Dedupe(finalPoly, 1e-9 * Math.Max(L, B));
            result.ContactArea = Area.SquareMetres(mm[0]);
            result.ContactFraction = Math.Min(fraction, 1.0);
            result.MaxPressureAt = pmaxAt;
            result.MaxPressure = Stress.Kilopascals(pmax);
            result.MinPressure = Stress.Kilopascals(linMin < 0 ? 0 : linMin);
            result.Iterations = iterations;
            result.Detail = result.Status == ContactStatus.FullContact
                ? "Full contact (linear pressure non-negative at all corners)."
                : $"Partial contact solved by Newton in {iterations} iteration(s); equilibrium restored (not clipped).";
            return result;
        }

        /// <summary>
        /// Removes consecutive vertices closer than <paramref name="eps"/> (reported polygon only; the
        /// equilibrium integrals use the unreduced polygon). Arises when the zero-pressure line passes
        /// through a corner within round-off (e.g. E04-03).
        /// </summary>
        internal static IReadOnlyList<PlanPoint> Dedupe(IReadOnlyList<PlanPoint> poly, double eps)
        {
            var outp = new List<PlanPoint>();
            foreach (var p in poly)
                if (outp.Count == 0 || Math.Abs(p.X - outp[outp.Count - 1].X) > eps || Math.Abs(p.Y - outp[outp.Count - 1].Y) > eps)
                    outp.Add(p);
            while (outp.Count > 1 && Math.Abs(outp[0].X - outp[outp.Count - 1].X) <= eps && Math.Abs(outp[0].Y - outp[outp.Count - 1].Y) <= eps)
                outp.RemoveAt(outp.Count - 1);
            return outp;
        }

        /// <summary>Sutherland–Hodgman clip of a convex polygon to a + bx·x + by·y ≥ 0.</summary>
        internal static List<PlanPoint> Clip(IReadOnlyList<PlanPoint> poly, double a, double bx, double by)
        {
            var output = new List<PlanPoint>();
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                var p = poly[i]; var q = poly[(i + 1) % n];
                double fp = a + bx * p.X + by * p.Y, fq = a + bx * q.X + by * q.Y;
                if (fp >= 0) output.Add(p);
                if ((fp >= 0) != (fq >= 0))
                {
                    double t = fp / (fp - fq);
                    output.Add(new PlanPoint(p.X + t * (q.X - p.X), p.Y + t * (q.Y - p.Y)));
                }
            }
            return output;
        }

        /// <summary>Exact polygon integrals [A, ∫x, ∫y, ∫x², ∫xy, ∫y²] by Green's theorem (counter-clockwise polygon).</summary>
        internal static double[] Moments(IReadOnlyList<PlanPoint> poly)
        {
            var m = new double[6];
            int n = poly.Count;
            if (n < 3) return m;
            for (int i = 0; i < n; i++)
            {
                double x0 = poly[i].X, y0 = poly[i].Y, x1 = poly[(i + 1) % n].X, y1 = poly[(i + 1) % n].Y;
                double c = x0 * y1 - x1 * y0;
                m[0] += c / 2;
                m[1] += c * (x0 + x1) / 6;
                m[2] += c * (y0 + y1) / 6;
                m[3] += c * (x0 * x0 + x0 * x1 + x1 * x1) / 12;
                m[4] += c * (x0 * y1 + 2 * x0 * y0 + 2 * x1 * y1 + x1 * y0) / 24;
                m[5] += c * (y0 * y0 + y0 * y1 + y1 * y1) / 12;
            }
            return m;
        }

        private static double[]? Solve3(double[,] J, double[] r)
        {
            // Cramer's rule with a conditioning guard.
            double det = J[0, 0] * (J[1, 1] * J[2, 2] - J[1, 2] * J[2, 1])
                       - J[0, 1] * (J[1, 0] * J[2, 2] - J[1, 2] * J[2, 0])
                       + J[0, 2] * (J[1, 0] * J[2, 1] - J[1, 1] * J[2, 0]);
            if (det == 0 || double.IsNaN(det) || double.IsInfinity(det)) return null;
            var x = new double[3];
            for (int k = 0; k < 3; k++)
            {
                var M = (double[,])J.Clone();
                for (int i = 0; i < 3; i++) M[i, k] = r[i];
                x[k] = (M[0, 0] * (M[1, 1] * M[2, 2] - M[1, 2] * M[2, 1])
                      - M[0, 1] * (M[1, 0] * M[2, 2] - M[1, 2] * M[2, 0])
                      + M[0, 2] * (M[1, 0] * M[2, 1] - M[1, 1] * M[2, 0])) / det;
            }
            return x.Any(v => double.IsNaN(v) || double.IsInfinity(v)) ? null : x;
        }
    }
}
