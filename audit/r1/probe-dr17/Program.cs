// KSD-FD-AUDITOR DR-17 (T3f): probe-dr16 with every odd footing's EQU combination declared SEISMIC. Oracle (PO decision 20:15):
// fundamental EQU: stabilising KSD weights x min(gamma_G, 0.9), surcharge x min(gamma_Q, 0); seismic: x min(gamma_G, 1.0), x min(gamma_Q, 1.0).
// DR-16 text follows: stabilising
// foundation and backfill weight x min(gamma_G, 0.9), stabilising surcharge x min(gamma_Q, 0); structural action and water uplift as declared.
// Same seed (20261229), same 600 footings and 288 high-factor cases as at 045b7dd. Everything else unchanged.
// GT01 bearing (SLS, ULS), GT02 sliding, EQU overturning and UPL uplift with groundwater, surcharge, tension and horizontal force. Own statics; pressure plane from own polygon integration (as probe-bi).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Pipeline;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;

static class P
{
    static List<(double x, double y)> Clip(List<(double x, double y)> p, double a, double b, double c)   // keep a + bx + cy >= 0
    {
        var o = new List<(double, double)>(); for (int i = 0; i < p.Count; i++) { var u = p[i]; var v = p[(i + 1) % p.Count]; double fu = a + b * u.x + c * u.y, fv = a + b * v.x + c * v.y; if (fu >= 0) o.Add(u); if (fu >= 0 != fv >= 0) { double t = fu / (fu - fv); o.Add((u.x + t * (v.x - u.x), u.y + t * (v.y - u.y))); } } return o;
    }
    static double Int(List<(double x, double y)> p, Func<double, double, double> f)   // exact up to degree 2 (edge midpoints)
    {
        double s = 0; for (int i = 1; i + 1 < p.Count; i++) { var (a, b, c) = (p[0], p[i], p[i + 1]); double ar = Math.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) / 2; s += ar / 3 * (f((a.x + b.x) / 2, (a.y + b.y) / 2) + f((b.x + c.x) / 2, (b.y + c.y) / 2) + f((a.x + c.x) / 2, (a.y + c.y) / 2)); } return s;
    }
    static List<(double x, double y)> Rect(double L, double B) => new() { (-L / 2, -B / 2), (L / 2, -B / 2), (L / 2, B / 2), (-L / 2, B / 2) };
    static double[]? Plane(double L, double B, double R, double ex, double ey)
    {
        double[] q = { R / L / B, 12 * R * ex / (B * L * L * L), 12 * R * ey / (L * B * B * B) }; double Err(double[] z, out double[] r, out List<(double x, double y)> pg) { pg = Clip(Rect(L, B), z[0], z[1], z[2]); double pr(double x, double y) => z[0] + z[1] * x + z[2] * y; r = new[] { Int(pg, pr) / R - 1, Int(pg, (x, y) => pr(x, y) * x) / (R * L) - ex / L, Int(pg, (x, y) => pr(x, y) * y) / (R * B) - ey / B }; return r.Max(Math.Abs); }
        double e = Err(q, out var res, out var poly);
        for (int it = 0; it < 200 && e > 1e-13; it++)
        {
            double I(Func<double, double, double> f) => Int(poly, f); double i1 = I((x, y) => 1), ix = I((x, y) => x), iy = I((x, y) => y), xx = I((x, y) => x * x), xy = I((x, y) => x * y), yy = I((x, y) => y * y);
            double[,] m = { { i1, ix, iy }, { ix, xx, xy }, { iy, xy, yy } }; double[] b = { -res[0] * R, -res[1] * R * L, -res[2] * R * B }; double Det(double[,] k) => k[0, 0] * (k[1, 1] * k[2, 2] - k[1, 2] * k[2, 1]) - k[0, 1] * (k[1, 0] * k[2, 2] - k[1, 2] * k[2, 0]) + k[0, 2] * (k[1, 0] * k[2, 1] - k[1, 1] * k[2, 0]);
            double D = Det(m); var dz = new double[3]; for (int j = 0; j < 3; j++) { var k = (double[,])m.Clone(); for (int r = 0; r < 3; r++) k[r, j] = b[r]; dz[j] = Det(k) / D; }
            double t = 1; for (; t > 1e-6; t /= 2) { var z = new[] { q[0] + t * dz[0], q[1] + t * dz[1], q[2] + t * dz[2] }; double en = Err(z, out var r2, out var p2); if (en < e && p2.Count > 2) { q = z; e = en; res = r2; poly = p2; break; } } if (t <= 1e-6) break;
        }
        return e < 1e-11 ? q : null;
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var rnd = new Random(20261229); double R() => 2 * rnd.NextDouble() - 1; T Pick<T>(params T[] a) => a[rnd.Next(a.Length)];
        int nSeis = 0; var ok = new SortedDictionary<string, int>(); var tot = new SortedDictionary<string, int>(); var worst = new SortedDictionary<string, double>(); var bad = new List<string>(); var st = new SortedDictionary<string, int>(); int eqChanged = 0, uplChanged = 0, uplFlip = 0, traced = 0; double maxUpl = 1; int wet = 0, skipS = 0, skipU = 0, high = 0, highFlag = 0, flip = 0, sur = 0, passE = 0; double maxRel = 0;
        for (int i = 0; i < 600; i++)
        {
            double cx = Pick(.3, .5), cy = Pick(.4, .6), L = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), B = Math.Round(L * (.7 + .6 * rnd.NextDouble()), 2), h = Pick(.4, .5, .7), Df = h + Pick(.6, .9, 1.5), F = L * B, Ab = F - cx * cy, q = i % 2 == 0 ? 0 : Pick(5.0, 10, 20), g = Pick(1.0, 1.35), gs = Pick(1.0, 1.5), N = Math.Round(F * (80 + 200 * rnd.NextDouble()));
            double? dw = i % 3 == 0 ? null : Math.Round(Df * rnd.NextDouble(), 2); if (dw != null) wet++; double hw = dw == null ? 0 : Df - dw.Value, u = 9.81 * hw, hb = Df - h, below = Math.Max(0, hw - h), bf = 18 * (hb - below) + 20 * below; double? inf = i % 5 == 0 ? Pick(.9, 1.0) : null;
            FoundationLoadInput Ld(string lc, double n, double hx, double hy, double mx, double my, double gg, double gq, double gu, double? gi) => new FoundationLoadInput { LoadCaseId = lc, L = Length.Metres(L), B = Length.Metres(B), Thickness = Length.Metres(h), FoundingDepth = Length.Metres(Df), ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "audit", BackfillUnitWeight = 18, BackfillSaturatedUnitWeight = 20, WaterTableDepth = dw is double w ? Length.Metres(w) : null, WaterUnitWeight = 9.81, Surcharge = q, StructuralAction = new PointAction(new Point3(0, 0, h), new ForceVector(hx, hy, -n), new MomentVector(mx, my, 0), "S"), PermanentFactor = gg, SurchargeFactor = gq, UpliftFactor = gu, FavourablePermanentFactor = gi, StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, NetBasis = NetPressureBasis.ComputedOriginalEffectiveOverburden, OriginalSoilUnitWeight = 17, OriginalSoilSaturatedUnitWeight = 19.5 };
            double hx = N * .08 * R(), hy = N * .08 * R(), mx = N * B * .12 * R(), my = N * L * .12 * R(), ge = Pick(.9, 1.0, 1.35), gqe = Pick(0.0, 1.5), Ne = i % 4 == 0 ? -Math.Round(F * 60 * rnd.NextDouble()) : N * .3;
            bool seis = i % 2 == 1; if (seis) nSeis++; double cg = seis ? 1.0 : .9, cq = seis ? 1.0 : 0; var m = Wp1.Build(new Wp1.Case("G" + i, L, B, h, cx, cy, Df, 16, 150, 30, N, g)); m.Combinations = new[] { new FootingCombination(Ld("SLS1", N / g, hx / g, hy / g, mx / g, my / g, 1, 1, 1, null), DesignSituation.SLS), new FootingCombination(Ld("ULS1", N, hx, hy, mx, my, g, gs, 1, inf), DesignSituation.ULS), new FootingCombination(Ld("EQU1", Ne, hx, hy, mx, my, ge, gqe, 1.1, null), seis ? DesignSituation.Seismic : DesignSituation.EQU) };
            bool net = i % 4 < 2, tsi = i % 8 < 4, und = i % 3 == 1; var gt = m.Geotechnical!; gt.AllowablePressureKPa = 250; gt.AllowableBasis = net ? AllowableBasis.Net : AllowableBasis.Gross; gt.NetConvention = tsi ? NetGroundwaterConvention.TotalStressIncrement : NetGroundwaterConvention.EffectiveStressIncrement; gt.UlsDesignBearingResistanceKPa = 400; gt.DesignInterfaceFrictionTanDelta = und ? null : .45; gt.DesignUndrainedAdhesionKPa = und ? Pick(10.0, 20, 60) : null;
            var d = m.Design(); CalculationRecord? Get(string id, string loc) => d[id]?.Details.FirstOrDefault(r => r.Location.Contains(loc));
            void Cmp(string nm, double o, CalculationRecord? r) { double e = r?.Result.Utilization?.Value ?? double.NaN; tot[nm] = tot.GetValueOrDefault(nm) + 1; string k = $"{nm} {(r == null ? "no record" : r.Result.Status)}"; st[k] = st.GetValueOrDefault(k) + 1; double z = Math.Abs(e - o) / Math.Max(o, 1e-6); if (z <= 1e-8) { ok[nm] = ok.GetValueOrDefault(nm) + 1; worst[nm] = Math.Max(worst.GetValueOrDefault(nm), z); } else if (bad.Count < 12) bad.Add($"G{i} {nm}: oracle {o:0.######}, engine {e:0.######} ({r?.Result.Status}: {r?.Result.Reason})"); }
            double V(double n, double gg, double gq, double gu) => n + gg * (25 * h * F + bf * Ab) + gq * q * Ab - gu * u * F; double Mx(double sc) => (mx - h * hy) * sc; double My(double sc) => (my + h * hx) * sc;
            double Vs = V(N / g, 1, 1, 1), Vu = V(N, g, gs, 1); var ps = Vs > 0 ? Plane(L, B, Vs, My(1 / g) / Vs, -Mx(1 / g) / Vs) : null; var pu = Vu > 0 ? Plane(L, B, Vu, My(1) / Vu, -Mx(1) / Vu) : null;
            if (ps == null) skipS++; else { double pm = Rect(L, B).Max(c => ps[0] + ps[1] * c.x + ps[2] * c.y), fr = Int(Clip(Rect(L, B), ps[0], ps[1], ps[2]), (x, y) => 1) / F, s0 = 17 * (Df - hw) + 19.5 * hw - u, dem = !net ? pm + u : tsi ? pm + u - (s0 + u) : pm - s0; Cmp("GT01 SLS", Math.Max(Math.Max(0, dem) / 250, fr < 1 - 1e-12 ? 1 / fr : 0), Get(GeotechnicalChecks.BearingSls, "")); }
            if (pu == null) skipU++; else { Cmp("GT01 ULS", Vu / (400 * (L - 2 * Math.Abs(My(1) / Vu)) * (B - 2 * Math.Abs(Mx(1) / Vu))), Get(GeotechnicalChecks.BearingUls, "")); double Vr = inf == null ? Vu : V(N, inf.Value, gs, 1), Ac = Int(Clip(Rect(L, B), pu[0], pu[1], pu[2]), (x, y) => 1); Cmp(und ? "GT02 undrained" : "GT02 drained", Math.Sqrt(hx * hx + hy * hy) / (und ? Math.Min(Ac * gt.DesignUndrainedAdhesionKPa!.Value, .4 * Vr) : Vr * .45), Get(GeotechnicalChecks.Sliding, "")); }
            double Wst = 25 * h * F + bf * Ab, downOld = ge * Wst + gqe * q * Ab, down = Math.Min(ge, cg) * Wst + Math.Min(gqe, cq) * q * Ab, up = 1.1 * u * F; double worstU = 0, worstRef = 0;
            foreach (var (loc, half, mo) in new[] { ("edge x = +L/2", L / 2, My(1)), ("edge x = \u2212L/2", L / 2, -My(1)), ("edge y = +B/2", B / 2, -Mx(1)), ("edge y = \u2212B/2", B / 2, Mx(1)) })
            {
                double E(double dn, out double ds) { ds = up * half + Math.Max(0, -Ne) * half + Math.Max(0, mo); return dn * half + Math.Max(0, Ne) * half + Math.Max(0, -mo); } double sb = E(down, out var ds), so = E(downOld, out _); Cmp("EQU overturning", ds / sb, Get(GeotechnicalChecks.Overturning, loc)); worstU = Math.Max(worstU, ds / so); worstRef = Math.Max(worstRef, ds / sb);
            }
            Cmp("UPL uplift", (up + Math.Max(0, -Ne)) / (down + Math.Max(0, Ne)), Get(GeotechnicalChecks.Uplift, "")); { double uo = (up + Math.Max(0, -Ne)) / (downOld + Math.Max(0, Ne)), un = (up + Math.Max(0, -Ne)) / (down + Math.Max(0, Ne)); if (un > uo * (1 + 1e-12)) uplChanged++; if (uo <= 1 && un > 1) uplFlip++; if (uo > 0) maxUpl = Math.Max(maxUpl, un / uo); }
            { var tr = d[GeotechnicalChecks.Overturning]?.Details.SelectMany(r => r.Trace).ToArray() ?? new TraceEntry[0]; if (tr.Any(t => t.Symbol == "gamma_G,stb" && Math.Abs(t.Value - cg) < 1e-12) && tr.Any(t => t.Symbol == "gamma_Q,stb" && t.Value == cq) && tr.Any(t => t.Symbol == "situation" && t.Value == (seis ? 2 : 1))) traced++; }
            if (ge > 1 || (gqe > 0 && q > 0)) { high++; if (ge <= 1) sur++; maxRel = Math.Max(maxRel, worstRef / worstU); if (worstU <= 1 && worstRef > 1) flip++; eqChanged++; var rs = d[GeotechnicalChecks.Overturning]!.Details; if (rs.Any(r => r.Result.Reason.Contains("favourable", StringComparison.OrdinalIgnoreCase) || r.Trace.Any(t => (t.Symbol + t.Expression).Contains("favourable", StringComparison.OrdinalIgnoreCase)))) highFlag++; if (rs.Any(r => r.Result.Status == CheckStatus.Pass)) passE++; }
        }
        string o = $"# DR-17: EQU/UPL situation rule, {nSeis} of 600 EQU combinations seismic (engine 40918a6)\n\nTEST-ONLY parameters. 600 random footings, {wet} with the water table above the base, half with surcharge, one in four with column tension in the EQU combination. Left out for no compression-only equilibrium: {skipS} SLS, {skipU} ULS.\n\n| Check (U) | Agree | Worst relative difference |\n|---|---|---|\n" + string.Join("\n", tot.Select(k => $"| {k.Key} | {ok.GetValueOrDefault(k.Key)}/{k.Value} | {worst.GetValueOrDefault(k.Key):0.0E+0} |")) + "\n\nEngine status: " + string.Join("; ", st.Select(k => $"{k.Key} {k.Value}")) + $".\n\nFavourable factors in EQU: {high} footings had a permanent factor of 1.35 or a factored surcharge on the stabilising side ({sur} by surcharge only). Engine trace naming \"favourable\" in {highFlag}; PASS in {passE}. With the T3e factors, overturning U (engine = oracle above) is up to {maxRel:0.00} times the 045b7dd value, and U crosses 1.0 in {flip}. Uplift U rises in {uplChanged} footings (max {maxUpl:0.00} times), crossing 1.0 in {uplFlip}. Footings whose overturning trace shows the situation code and the factors of the oracle (0.9 / 0 fundamental, 1.0 / 1.0 cap seismic): {traced} of 600.\n" + (bad.Count > 0 ? "\nDisagreements (first 12):\n\n- " + string.Join("\n- ", bad) + "\n" : "");
        File.WriteAllText(args[0], o); Console.WriteLine(o); return 0;
    }
}
