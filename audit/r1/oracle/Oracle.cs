// KSD-FD-AUDITOR independent engineering oracle (R1 audit, baseline 9e8ecda / code 12f2c68).
// Written from CES 149:2015 / CES 158:2015 / EN 1990 first principles by the auditor. It does NOT reference, call or copy
// any KSD Foundation Designer code. Algorithms deliberately differ from the engine where a numerical method is needed:
//   - contact pressure: midpoint-grid quadrature + finite-difference Newton (engine: exact Green polygon integrals + analytic Jacobian);
//   - punching search: brute-force dense sampling (engine: grid + golden-section);
//   - pressure integrals for row 8.8: closed-form 1-D integrals (engine: clipped polygon integrals).
using System;
using System.Collections.Generic;

namespace KsdAudit.Oracle
{
    public static class Mat
    {
        // CES 149 §3.1.6, Table 3.1, §3.2.7, §8.4.2
        public static double Fcd(double fck, double acc = 0.85, double gc = 1.5) => acc * fck / gc;
        public static double Fyd(double fyk = 500, double gs = 1.15) => fyk / gs;
        public static double FctmFormula(double fck) => 0.30 * Math.Pow(fck, 2.0 / 3.0);
        public static double Fctd(double fctk005, double act = 0.85, double gc = 1.5) => act * fctk005 / gc;
        public static double Fbd(double fctd, bool good = true) => 2.25 * (good ? 1.0 : 0.7) * 1.0 * fctd;
        public static double Lbd(double phi, double sigma, double fbd)
        {
            double lb = phi / 4 * sigma / fbd;
            return Math.Max(lb, Math.Max(Math.Max(0.3 * lb, 10 * phi), 100));
        }
        public static double Ecm(double fck) => 22 * Math.Pow((fck + 8) / 10, 0.3);   // GPa
        public static double K(double dmm) => Math.Min(1 + Math.Sqrt(200 / dmm), 2.0);
        public static double Vmin(double k, double fck) => 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(fck);
        public static double VRdc(double k, double rho, double fck, double gc = 1.5) => 0.18 / gc * k * Math.Pow(100 * Math.Min(rho, 0.02) * fck, 1.0 / 3.0);
    }

    /// <summary>EV-01 row 3.3: action on the footing = −reaction, transferred M_O = M + (r − O) × F.</summary>
    public static class Transfer
    {
        public static (double[] F, double[] M) ToBase(double[] reactionF, double[] reactionM, double[] supportPos, double[] basePos)
        {
            var F = new[] { -reactionF[0], -reactionF[1], -reactionF[2] };
            var M = new[] { -reactionM[0], -reactionM[1], -reactionM[2] };
            double rx = supportPos[0] - basePos[0], ry = supportPos[1] - basePos[1], rz = supportPos[2] - basePos[2];
            return (F, new[] { M[0] + (ry * F[2] - rz * F[1]), M[1] + (rz * F[0] - rx * F[2]), M[2] + (rx * F[1] - ry * F[0]) });
        }
    }

    /// <summary>Rigid rectangular base, compression-only linear pressure. Grid quadrature + FD Newton (independent method).</summary>
    public static class Contact
    {
        public sealed class Sol { public double A, Bx, By, Qmax, Area, Fraction; public bool Full; public int Iter; }

        public static Sol Solve(double L, double B, double N, double Mx_first /* ∫x q */, double My_first /* ∫y q */, int n = 1200)
        {
            double a = N / (L * B), bx = Mx_first / (B * L * L * L / 12), by = My_first / (L * B * B * B / 12);
            double minCorner = a - Math.Abs(bx) * L / 2 - Math.Abs(by) * B / 2;
            if (minCorner >= 0)
                return new Sol { A = a, Bx = bx, By = by, Qmax = a + Math.Abs(bx) * L / 2 + Math.Abs(by) * B / 2, Area = L * B, Fraction = 1, Full = true };
            double dx = L / n, dy = B / n;
            double[] R(double[] p)
            {
                double s0 = 0, s1 = 0, s2 = 0;
                for (int i = 0; i < n; i++)
                {
                    double x = -L / 2 + (i + 0.5) * dx;
                    for (int j = 0; j < n; j++)
                    {
                        double y = -B / 2 + (j + 0.5) * dy, q = p[0] + p[1] * x + p[2] * y;
                        if (q > 0) { s0 += q; s1 += q * x; s2 += q * y; }
                    }
                }
                double c = dx * dy;
                return new[] { s0 * c - N, s1 * c - Mx_first, s2 * c - My_first };
            }
            var P = new[] { a, bx, by };
            int it = 0;
            for (; it < 60; it++)
            {
                var r = R(P);
                double nrm = Math.Max(Math.Abs(r[0]) / N, Math.Max(Math.Abs(r[1]), Math.Abs(r[2])) / (N * Math.Max(L, B)));
                if (nrm < 1e-9) break;
                var J = new double[3, 3];
                for (int k = 0; k < 3; k++)
                {
                    var Pk = (double[])P.Clone(); double h = 1e-6 * Math.Max(1, Math.Abs(P[k])); Pk[k] += h;
                    var rk = R(Pk);
                    for (int m = 0; m < 3; m++) J[m, k] = (rk[m] - r[m]) / h;
                }
                var step = Solve3(J, r);
                double t = 1;
                for (int ls = 0; ls < 30; ls++)
                {
                    var Pn = new[] { P[0] - t * step[0], P[1] - t * step[1], P[2] - t * step[2] };
                    var rn = R(Pn);
                    double nn = Math.Max(Math.Abs(rn[0]) / N, Math.Max(Math.Abs(rn[1]), Math.Abs(rn[2])) / (N * Math.Max(L, B)));
                    if (nn < nrm) { P = Pn; break; }
                    t /= 2;
                }
            }
            double area = 0, qmax = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    double x = -L / 2 + (i + 0.5) * dx, y = -B / 2 + (j + 0.5) * dy, q = P[0] + P[1] * x + P[2] * y;
                    if (q > 0) area += dx * dy;
                }
            foreach (var cx in new[] { -L / 2, L / 2 }) foreach (var cy in new[] { -B / 2, B / 2 }) qmax = Math.Max(qmax, P[0] + P[1] * cx + P[2] * cy);
            return new Sol { A = P[0], Bx = P[1], By = P[2], Qmax = qmax, Area = area, Fraction = area / (L * B), Full = false, Iter = it };
        }

        /// <summary>Closed-form uniaxial partial contact: contact length 3(L/2 − e), q_max = 2N/(3B(L/2 − e)).</summary>
        public static (double Lc, double Qmax) Uniaxial(double L, double B, double N, double e) => (3 * (L / 2 - e), 2 * N / (3 * B * (L / 2 - e)));

        private static double[] Solve3(double[,] A, double[] b)
        {
            double D(double[,] m) => m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
            double d = D(A); var x = new double[3];
            for (int k = 0; k < 3; k++) { var M = (double[,])A.Clone(); for (int i = 0; i < 3; i++) M[i, k] = b[i]; x[k] = D(M) / d; }
            return x;
        }
    }

    /// <summary>
    /// Row 8.8 fixture (EV-02 §3, EV-02B corrected): L = B = 3 m, h = 0.6 m, column 0.4 × 0.4 m centred, D_f = 1.5 m, γc 25, γs 18,
    /// C30/37, S500, cover 60, Ø16@150 both ways (X outer), gross allowable 250 kPa, q_Rd 400 kPa. Full contact, uniaxial (My only),
    /// so every pressure integral is a closed-form 1-D polynomial integral.
    /// </summary>
    public sealed class Row88
    {
        public const double L = 3, B = 3, h = 0.6, c = 0.4, Df = 1.5, gC = 25, gS = 18, fck = 30, cover = 60, phi = 16, s = 150;
        public double Gamma, Nstr, Fx, My;
        public Row88(double nStr, double fx, double my, double gamma) { Nstr = nStr; Fx = fx; My = my; Gamma = gamma; }

        public double Wc => gC * L * B * h;                                // 135
        public double Wb => (L * B - c * c) * (Df - h) * gS;               // 143.208 (EV-02B)
        public double Nprime => Nstr + Gamma * (Wc + Wb);
        public double Qx => My;                                            // first moment ∫x q (support at base centroid; stem centred)
        public double A0 => Nprime / (L * B);
        public double Bx => Qx / (B * L * L * L / 12);
        public double Qmax => A0 + Bx * L / 2;
        public double Slab => Gamma * gC * h;
        public double WOut => Gamma * gS * (Df - h);
        // structural net upward pressure along x outside the stem (uniform in y): p_s(x) = A0 − Slab − WOut + Bx x
        double C0 => A0 - Slab - WOut;

        /// <summary>∫_{x0}^{x1} p_s dx × B (kN) for a strip clear of the stem.</summary>
        public double ForceX(double x0, double x1) => B * (C0 * (x1 - x0) + Bx * (x1 * x1 - x0 * x0) / 2);
        /// <summary>∫ p_s (x − about) dx × B (kN·m).</summary>
        public double MomentX(double x0, double x1, double about) =>
            B * (C0 * ((x1 * x1 - x0 * x0) / 2 - about * (x1 - x0)) + Bx * ((x1 * x1 * x1 - x0 * x0 * x0) / 3 - about * (x1 * x1 - x0 * x0) / 2));
        /// <summary>Y direction: Bx·x integrates to zero over the full length L (symmetric), so ∫ over x of p_s = L·C0 (outside stem band).</summary>
        public double ForceY(double y0, double y1) => L * C0 * (y1 - y0);
        public double MomentY(double y0, double y1, double about) => L * C0 * ((y1 * y1 - y0 * y0) / 2 - about * (y1 - y0));

        public static int Bars => (int)Math.Floor((3000 - 2 * cover - phi) / s + 1e-9) + 1;           // 20
        public static double AsTotal => Bars * Math.PI * phi * phi / 4;
        public static double AsPerM => AsTotal / 3.0;
        public static double DX => 600 - cover - phi / 2;                                                // 532 (X outer)
        public static double DY => 600 - cover - phi - phi / 2;                                          // 516
    }

    public static class Punching
    {
        /// <summary>Concentric CES 149 §6.4.4(2): max over 0 &lt; a ≤ 2d of v_Ed(a)/v_Rd(a). Brute force, n samples.</summary>
        public static (double A, double U, double VEdRed, double vEd, double vRd) Concentric(double cx, double cy, double d, double vBase, double N,
            double uniformUp, double wOut, double stemA, int n = 400000)
        {
            double bestA = 0, bestU = double.NegativeInfinity;
            for (int i = 1; i <= n; i++)
            {
                double a = 2 * d * i / n, u = U(a, cx, cy, d, vBase, N, uniformUp, wOut, stemA, 0, out _, out _, out _);
                if (u > bestU) { bestU = u; bestA = a; }
            }
            U(bestA, cx, cy, d, vBase, N, uniformUp, wOut, stemA, 0, out var vr, out var ve, out var vrd);
            return (bestA, bestU, vr, ve, vrd);
        }

        /// <summary>
        /// With an unbalanced moment M transferred at the column (CES 149 Eq. 6.51): v_Ed = V_red/(u d)·(1 + k·M·u/(V_red·W)),
        /// k from Table 6.1 (c1/c2 = 1 → 0.6), W(a) = c1²/2 + c1c2 + 2c2a + 4a² + πac1 (generalised from Eq. 6.41 with 2d → a).
        /// </summary>
        public static double U(double a, double cx, double cy, double d, double vBase, double N, double uniformUp, double wOut, double stemA, double M,
            out double vred, out double vEd, out double vRd, double k = 0.6)
        {
            double A = cx * cy + 2 * (cx + cy) * a + Math.PI * a * a, u = 2 * (cx + cy) + 2 * Math.PI * a;
            vred = N - (uniformUp * A - wOut * (A - stemA));
            double W = cx * cx / 2 + cx * cy + 2 * cy * a + 4 * a * a + Math.PI * a * cx;
            double beta = M == 0 ? 1 : 1 + k * M * u / (vred * W);
            vEd = beta * vred / (u * d) / 1000;
            vRd = vBase * 2 * d / a;
            return vEd / vRd;
        }

        public static (double A, double U) Eccentric(double cx, double cy, double d, double vBase, double N, double uniformUp, double wOut, double stemA, double M, int n = 400000)
        {
            double bestA = 0, bestU = double.NegativeInfinity;
            for (int i = 1; i <= n; i++)
            {
                double a = 2 * d * i / n, u = U(a, cx, cy, d, vBase, N, uniformUp, wOut, stemA, M, out _, out _, out _);
                if (u > bestU) { bestU = u; bestA = a; }
            }
            return (bestA, bestU);
        }
    }

    /// <summary>Simple record for the comparison table.</summary>
    public sealed record OracleValue(string Id, string Quantity, double Value, string Unit, string Basis);
}
