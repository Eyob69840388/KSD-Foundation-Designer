using System;
using System.Linq;
using Ksd.Domain.Units;
using Ksd.Domain.Tolerances;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Concrete
{
    /// <summary>
    /// R1 audit W04 (gate 4): CANDIDATE eccentric punching method for column footings, CES 149 §6.4.3(3) Eq. 6.51 combined with
    /// the footing control-perimeter search of §6.4.4(2). INACTIVE: no check id, no CheckResult, and it is not called by
    /// <see cref="ConcentricPunching"/>, RestrictedDomain or the pipeline. RC06 stays BLOCKED for eccentric loading until the
    /// PM/PO approves the method decisions recorded in docs/eng/R1-corrections/W04-Eccentric-Punching-Methodology.md (EP-1…EP-6).
    /// Candidate basis (each a pending decision, conservative where a choice exists):
    /// <list type="bullet">
    /// <item>EP-1: M_Ed = column moment at the column–slab interface (slab top), not reduced by the soil-pressure moment inside the perimeter.</item>
    /// <item>EP-2: k from Table 6.1 (c1/c2 = 0.5 → 0.45, 1 → 0.60, 2 → 0.70, 3 → 0.80), linear interpolation, clamped; c1 parallel to the eccentricity.</item>
    /// <item>EP-3: W1(a) = c1²/2 + c1c2 + 2c2a + 4a² + πac1 (Eq. 6.41 with 2d → a).</item>
    /// <item>EP-4: biaxial: β = 1 + k_x·|M_y|·u/(V_red·W_x) + k_y·|M_x|·u/(V_red·W_y) (linear sum; Eq. 6.43 not used).</item>
    /// <item>EP-5: scope: full contact, column at the base centroid, perimeters clear of edges, compressive V_Ed,red; otherwise out of scope.</item>
    /// <item>EP-6: interface horizontal force H is included only through the moment the caller supplies (no H·t/2 increment).</item>
    /// </list>
    /// </summary>
    public static class EccentricPunchingCandidate
    {
        public sealed class Result
        {
            public Result(bool inScope, string? why, double aStar, double u, double beta, double vEdRed, double vEd, double vRd, double mx, double my)
            { InScope = inScope; OutOfScopeReason = why; AStar = aStar; U = u; Beta = beta; VEdRed = vEdRed; VEd = vEd; VRd = vRd; Mx = mx; My = my; }
            public bool InScope { get; }
            public string? OutOfScopeReason { get; }
            public double AStar { get; }
            public double U { get; }
            public double Beta { get; }
            public double VEdRed { get; }
            public double VEd { get; }
            public double VRd { get; }
            public double Mx { get; }
            public double My { get; }
        }

        /// <summary>Table 6.1 k for c1/c2, linear interpolation, clamped to [0.45, 0.80].</summary>
        public static double K(double c1, double c2)
        {
            double r = c1 / c2;
            double[] xs = { 0.5, 1.0, 2.0, 3.0 }, ks = { 0.45, 0.60, 0.70, 0.80 };
            if (r <= xs[0]) return ks[0];
            if (r >= xs[xs.Length - 1]) return ks[ks.Length - 1];
            int i = 0; while (r > xs[i + 1]) i++;
            return ks[i] + (ks[i + 1] - ks[i]) * (r - xs[i]) / (xs[i + 1] - xs[i]);
        }

        /// <summary>W1 at offset a (m²) for moment transfer with c1 parallel to the eccentricity.</summary>
        public static double W(double c1, double c2, double a) => c1 * c1 / 2 + c1 * c2 + 2 * c2 * a + 4 * a * a + Math.PI * a * c1;

        /// <summary>Pure closed form: utilisation at offset a. M_x, M_y in kN·m (about the x and y axes), forces kN, lengths m, stresses MPa/kPa.</summary>
        public static double UtilizationAt(double a, double cx, double cy, double d, double vBase, double N, double uniformUp, double wOut, double stemA,
            double mx, double my, out double beta, out double vred, out double vEd, out double vRd)
        {
            double A = cx * cy + 2 * (cx + cy) * a + Math.PI * a * a, u = 2 * (cx + cy) + 2 * Math.PI * a;
            vred = N - (uniformUp * A - wOut * (A - stemA));
            // M_y (about y) → eccentricity along x → c1 = cx; M_x (about x) → c1 = cy.
            beta = 1 + (my == 0 ? 0 : K(cx, cy) * Math.Abs(my) * u / (vred * W(cx, cy, a)))
                     + (mx == 0 ? 0 : K(cy, cx) * Math.Abs(mx) * u / (vred * W(cy, cx, a)));
            vEd = beta * vred / (u * d) / 1000;
            vRd = vBase * 2 * d / a;
            return vEd / vRd;
        }

        /// <summary>Candidate evaluation for one combination. Same resistance and relief basis as RC06 (concentric).</summary>
        public static Result Evaluate(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck, Ksd.Domain.CodeProfiles.CodeProfile profile, int gridPoints = 4000)
        {
            if (loads == null || col == null || reo == null || profile == null) throw new ArgumentNullException();
            Result Out(string why) => new Result(false, why, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
            string? invalid = Params.ValidateInputs(loads, col, reo, fck);
            if (invalid != null) return Out(invalid);
            if (loads.Contact == null || loads.Contact.Status != Contact.ContactStatus.FullContact) return Out("EP-5: full base contact required.");
            bool ZeroLen(Length l) => ToleranceRegistry.Compare("TOL-T01", l, Length.Metres(0)).Outcome == ComparisonOutcome.Within;
            if (!ZeroLen(col.X0) || !ZeroLen(col.Y0)) return Out("EP-5: column must be at the base centroid.");
            double cx = col.Cx.Metre, cy = col.Cy.Metre, d = (reo.DX.Metre + reo.DY.Metre) / 2, dmm = d * 1000;
            if (cx / 2 + 2 * d > loads.L.Metre / 2 || cy / 2 + 2 * d > loads.B.Metre / 2) return Out("EP-5: control perimeters within 2d reach a free edge.");
            if (loads.Stem != null && (loads.Stem.Cx.Metre > cx || loads.Stem.Cy.Metre > cy || !ZeroLen(loads.Stem.X0) || !ZeroLen(loads.Stem.Y0)))
                return Out("EP-5: stem footprint must be centred and within the loaded area.");
            if (!Params.TryGet(profile, Params.Def(ConcentricPunching.CheckId).RequiredParameterIds, out var p, out var blocked)) return Out(blocked!);

            double N = loads.ColumnLoadKN;
            if (!(N > 0)) return Out("EP-5: column force is not compressive.");
            var ia = ConcentricPunching.InterfaceAction(loads, col);
            double mx = ia.M.KNm.X, my = ia.M.KNm.Y;
            // Full contact with the column at the base centroid: the linear pressure terms integrate to zero over the symmetric A(a),
            // so the relief equals the uniform-pressure relief (CoefA) — the same basis as RC06.
            double stemA = loads.Stem == null ? 0 : loads.Stem.Cx.Metre * loads.Stem.Cy.Metre;
            double uniformUp = loads.Contact.CoefA + loads.BaseWaterPressure - loads.SlabDownwardPressure;
            double wOut = loads.BackfillDownwardPressure + loads.SurchargeDownwardPressure;

            double crdc = p["P09a"] / p["P03"];
            double rho = Math.Min(Math.Sqrt(reo.AsX / (1000 * reo.DX.Millimetre) * (reo.AsY / (1000 * reo.DY.Millimetre))), 0.02);
            double k = Math.Min(1 + Math.Sqrt(200 / dmm), 2.0), fckv = fck.Megapascal;
            double vBase = Math.Max(crdc * k * Math.Pow(100 * rho * fckv, 1.0 / 3.0), 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(fckv));

            double Ua(double a) => UtilizationAt(a, cx, cy, d, vBase, N, uniformUp, wOut, stemA, mx, my, out _, out _, out _, out _);
            double aMax = 2 * d, best = aMax / gridPoints, bestU = double.NegativeInfinity;
            for (int i = 1; i <= gridPoints; i++) { double a = aMax * i / gridPoints, ui = Ua(a); if (ui > bestU) { bestU = ui; best = a; } }
            double lo = Math.Max(aMax / gridPoints * 1e-6, best - aMax / gridPoints), hi = Math.Min(aMax, best + aMax / gridPoints), g = (Math.Sqrt(5) - 1) / 2;
            for (int it = 0; it < 200; it++) { double x1 = hi - g * (hi - lo), x2 = lo + g * (hi - lo); if (Ua(x1) > Ua(x2)) hi = x2; else lo = x1; }
            double aStar = (lo + hi) / 2; if (Ua(best) > Ua(aStar)) aStar = best;
            double U = UtilizationAt(aStar, cx, cy, d, vBase, N, uniformUp, wOut, stemA, mx, my, out var beta, out var vred, out var vEd, out var vRd);
            if (!(vred > 0)) return Out("EP-5: V_Ed,red at the governing perimeter is not compressive.");
            return new Result(true, null, aStar, U, beta, vred, vEd, vRd, mx, my);
        }
    }
}
