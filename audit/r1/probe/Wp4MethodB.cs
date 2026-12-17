// WP4 (overnight): RC04 Method B (actual stress, shifted envelope a_l = d) — independent oracle vs engine.
using System;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using O = KsdAudit.Oracle;

static class Wp4
{
    public static void Run(StringBuilder md, Action<string, string, double, double, double, string> row, Action<string, string, string> obs)
    {
        md.AppendLine(); md.AppendLine("## WP4. RC04 Method B (EV-04C-I01): independent oracle vs engine, X+ section"); md.AppendLine();
        md.AppendLine("Oracle (auditor, from CES 149 §6.2.2(1) Figure 6.3, §6.2.2(5) shift a_l = d, §8.4.3–8.4.4): M_A, M_face = p·B·(edge − cut)²/2 (concentric full contact, net structural pressure outside the stem); z = min(stress-block z, cracked elastic z = d(1 − ξ/3), E_cm = 22((f_ck+8)/10)^0.3); σ = (M/z + T)/A_s, T = H·(edge − cut)/L; l_bd = max(φσ/(4f_bd), 0.3·that, 10φ, 100); B1: l_avail ≥ l_bd(σ_A) + d; B2: l_avail ≥ l_bd(σ_face); Method A: l_avail ≥ l_bd(f_yd) + d.");
        md.AppendLine(); md.AppendLine("| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        var cases = new System.Collections.Generic.List<(string, double, double, int, int, double, double)> {
            ("B-1", 4.0, 0.5, 25, 200, 3000.0, 0.0), ("B-2", 4.0, 0.5, 25, 200, 3000.0, 200.0), ("B-3", 4.4, 0.55, 25, 150, 4200.0, 0.0),
            ("B-4", 4.0, 0.5, 20, 200, 3000.0, 0.0), ("B-5", 3.0, 0.6, 16, 150, 2100.0, 0.0) };
        int sw = 0;
        foreach (var Lq in new[] { 3.0, 3.2, 3.4, 3.8 }) foreach (var hq in new[] { 0.5, 0.6, 0.7 }) foreach (var pq in new[] { 16, 20 }) foreach (var sq in new[] { 100, 125 }) foreach (var nq in new[] { 1200.0, 2000.0, 2800.0 }) foreach (var Hq in new[] { 0.0, 150.0 })
            cases.Add(("W" + (sw++).ToString("000"), Lq, hq, pq, sq, nq, Hq));
        int shown = 0, methodBPath = 0, nontrivial = 0, hiddenAgree = 0;
        foreach (var (id, Lm, h, phi, s, N, H) in cases)
        {
            var c = new Wp1.Case(id, Lm, Lm, h, 0.4, 0.4, h + 0.9, phi, s, 30, N, 1.35);
            var model = Wp1.Build(c, 0, H);
            var r = model.Design();
            var rec = r[OneWayShear.CheckId]!.Details.First(d => d.LoadCaseId == "ULS1" && d.Location.StartsWith("X+"));
            var rc12 = r[Detailing.AnchorageCheckId]!.Details.FirstOrDefault(d => d.LoadCaseId == "ULS1" && d.Location.Contains("spanning X, + side"));
            // ---- oracle
            double fck = 30, fctk = 0.7 * 0.3 * Math.Pow(fck, 2.0 / 3), fbd = O.Mat.Fbd(O.Mat.Fctd(fctk)), fyd = O.Mat.Fyd(), fcd = O.Mat.Fcd(fck);
            double dmm = h * 1000 - 60 - phi / 2.0, d = dmm / 1000, face = 0.2, xs = face + d, edge = Lm / 2;
            int nb = (int)Math.Floor((Lm * 1000 - 120 - phi) / s + 1e-9) + 1; double As = nb * Math.PI * phi * phi / 4, bmm = Lm * 1000;
            double A = Lm * Lm, stem = 0.16, Np = N + 1.35 * (25 * A * h + 18 * 0.9 * (A - stem));
            double p = Np / A - 1.35 * 25 * h - 1.35 * 18 * 0.9;
            double M(double cut) => p * Lm * (edge - cut) * (edge - cut) / 2;
            double MA = M(xs), MF = M(face);
            double ae = 200 / O.Mat.Ecm(fck), rs = As / (bmm * dmm), xi = -ae * rs + Math.Sqrt(ae * ae * rs * rs + 2 * ae * rs), zel = dmm * (1 - xi / 3);
            double Z(double m) { double lx = dmm - Math.Sqrt(dmm * dmm - 2 * m * 1e6 / (fcd * bmm)); return Math.Min(dmm - lx / 2, zel); }
            double T(double cut) => H * (edge - cut) / Lm;
            double sA = (MA * 1e6 / Z(MA) + T(xs) * 1000) / As, sF = (MF * 1e6 / Z(MF) + T(face) * 1000) / As;
            double Lb(double sig) { double lb = phi / 4.0 * sig / fbd; return Math.Max(lb, Math.Max(0.3 * lb, Math.Max(10 * phi, 100))); }
            double avail = (edge - xs) * 1000 - 60;
            bool methodA = avail >= Lb(fyd) + dmm, b1 = avail >= Lb(sA) + dmm, b2 = avail >= Lb(sF);
            bool rc12Pass = rc12 != null && rc12.Result.Status == CheckStatus.Pass;
            bool eligible = methodA || (rc12Pass && sA <= fyd && sF <= fyd && b1 && b2);
            double k = O.Mat.K(dmm), rho = eligible ? Math.Min(As / (bmm * dmm), 0.02) : 0;
            double vrd = Math.Max(O.Mat.VRdc(k, rho, fck), O.Mat.Vmin(k, fck)), VRd = vrd * bmm * dmm / 1000;
            string dec = methodA ? "Method A eligible" : !rc12Pass ? "RC12 not PASS → Method A fallback (not eligible)" : eligible ? "Method B: B1, B2 satisfied" : $"Method B: B1 {b1}, B2 {b2}";
            string geo = $"L {Lm}, h {h}, Ø{phi}@{s}, N {N}, H {H}";
            bool bPath = !methodA && rc12Pass;
            bool matters = bPath && O.Mat.VRdc(k, Math.Min(As / (bmm * dmm), 0.02), fck) > O.Mat.Vmin(k, fck);
            if (bPath) methodBPath++;
            if (bPath && eligible && matters) nontrivial++;
            bool sweep = id.StartsWith("W");
            // engine-vs-oracle comparison for every case (rows printed for fixed cases and Method-B-path sweep cases)
            double eV = rec.Value("V_Rd,c");
            bool agree = Math.Abs(eV - VRd) <= 1e-9 * Math.Max(1, VRd);
            if (sweep && !bPath && agree) { hiddenAgree++; continue; }   // agreement counted, not tabulated
            if (bPath)
            {
                row(id + "-sA", geo + ": σ_A (MPa)", sA, rec.Value("sigma_A"), 1e-9, "");
                row(id + "-sF", "σ_face (MPa)", sF, rec.Value("sigma_face"), 1e-9, "");
                row(id + "-l1", "l_bd,B1 (mm)", Lb(sA), rec.Value("l_bd,B1"), 1e-9, $"l_avail {avail:0.#} mm, need {Lb(sA) + dmm:0.#}");
            }
            shown++;
            row(id + "-VRd", geo + $": V_Rd,c (kN) [{dec}; RC12 {rc12?.Result.Status.ToString() ?? "n/a"}{(matters && eligible ? "; **eligibility changes V_Rd,c**" : "")}]", VRd, eV, 1e-9, $"engine U {rec.Result.Utilization?.Value:0.0000} {rec.Result.Status}");
        }
        obs("WP4-sum", "sweep summary", $"{cases.Count} cases (5 fixed + {cases.Count - 5} sweep): Method B path (Method A fails, RC12 PASS) in {methodBPath}; Method B eligibility actually raises V_Rd,c above v_min in {nontrivial}; {hiddenAgree} further sweep cases (not on the Method B path) agree on V_Rd,c to 1e-9 and are not tabulated.");
    }
}
