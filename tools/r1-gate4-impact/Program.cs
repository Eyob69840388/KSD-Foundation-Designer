// Gate 4 impact study (analysis only). Case generator and fixture values copied from the auditor's WP1 sweep
// (audit/r1/probe/Wp1Punching.cs on branch audit/r1-independent-acceptance); the auditor's files are not modified.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Contact;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation;
using O = KsdAudit.Oracle;

static class P
{
    sealed record Case(string Id, double L, double B, double H, double Cx, double Cy, double Df, int Phi, int S, double Fck, double N, double Gamma);
    /// <summary>U is NaN when there is no verdict; Why then gives the reason.</summary>
    sealed record V(double U, string Why, double A = double.NaN)
    {
        public bool Ok => !double.IsNaN(U);
        public override string ToString() => Ok ? $"{(U <= 1 ? "PASS" : "FAIL")} {U:0.0000}" : "none: " + Why;
    }
    sealed record Out(V Today, V Clipped, V Cand, V CandClipped, double AMax, double TwoD, double Rc04, Func<double, double, double, V> At);

    static readonly CodeProfile Prof = TestOnlyProfile.Build(EthEc2015.Seed());
    static double maxEngine, maxCandidate, maxOracle; static int nEngine, nCandidate, nOracle;

    static IEnumerable<Case> Cases()
    {
        var rnd = new Random(20261217);
        double[] Ls = { 1.8, 2.2, 2.6, 3.0, 3.4, 4.0 }; double[] hs = { 0.45, 0.5, 0.6, 0.7, 0.8, 0.9 };
        double[] cs = { 0.3, 0.4, 0.5, 0.6 }; int[] phis = { 12, 14, 16, 20, 25 }; int[] ss = { 100, 125, 150, 200, 250 }; double[] fcks = { 20, 25, 30, 37, 40 };
        for (int i = 0; i < 36; i++)
        {
            double L = Ls[rnd.Next(Ls.Length)], B = Math.Round(L * (0.75 + 0.5 * rnd.NextDouble()), 2), h = hs[rnd.Next(hs.Length)];
            double cx = cs[rnd.Next(cs.Length)], cy = cs[rnd.Next(cs.Length)];
            double nmax = 0.9 * 250 * L * B;
            yield return new Case($"S{i:00}", L, B, h, cx, cy, h + 0.6 + 0.3 * rnd.Next(3), phis[rnd.Next(phis.Length)], ss[rnd.Next(ss.Length)], fcks[rnd.Next(fcks.Length)],
                                  Math.Round(nmax * (0.4 + 0.8 * rnd.NextDouble())), rnd.Next(2) == 0 ? 1.35 : 1.0);
        }
        double dB = (600 - 60 - 8 + 600 - 60 - 24) / 2.0 / 1000;
        double Lin = 2 * (0.2 + 2 * dB) + 0.002, Lout = 2 * (0.2 + 2 * dB) - 0.002;
        yield return new Case("EDGE-IN", Lin, Lin, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        yield return new Case("EDGE-OUT", Lout, Lout, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        yield return new Case("RHO-CAP", 3.0, 3.0, 0.45, 0.4, 0.4, 1.2, 25, 75, 30, 2000, 1.35);
        yield return new Case("VMIN", 3.4, 3.4, 0.9, 0.5, 0.5, 1.8, 12, 250, 20, 2500, 1.35);
    }

    static FootingDesignResult Design(Case c, double z, double hx, double my, double mx, out ColumnFootprint col)
    {
        FoundationLoadInput Ld(string lc, double g, double n, double zz, double h, double m1, double m2) => new FoundationLoadInput
        {
            LoadCaseId = lc, L = Length.Metres(c.L), B = Length.Metres(c.B), Thickness = Length.Metres(c.H), FoundingDepth = Length.Metres(c.Df),
            ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "study", BackfillUnitWeight = 18,
            StructuralAction = new PointAction(new Point3(0, 0, zz), new ForceVector(h, 0, -n), new MomentVector(m2, m1, 0), "S"),
            PermanentFactor = g, SurchargeFactor = 1, UpliftFactor = 1,
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
        };
        col = new ColumnFootprint(Length.Metres(c.Cx), Length.Metres(c.Cy), Length.Metres(0), Length.Metres(0));
        return new F01ColumnFootingModel
        {
            FootingRef = c.Id, L = Length.Metres(c.L), B = Length.Metres(c.B), Thickness = Length.Metres(c.H), ColumnCx = Length.Metres(c.Cx), ColumnCy = Length.Metres(c.Cy),
            Layout = new ReinforcementLayout(Length.Millimetres(c.H * 1000), new FaceReinforcement(Length.Millimetres(60), new BarLayer(c.Phi, c.S), new BarLayer(c.Phi, c.S), LayerDirection.X)),
            Fck = Stress.Megapascals(c.Fck), Profile = Prof,
            Combinations = new[] { new FootingCombination(Ld("SLS1", 1, c.N / c.Gamma, 0, 0, 0, 0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(Ld("ULS1", c.Gamma, c.N, z, hx, my, mx), DesignSituation.ULS) },
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 900, DesignInterfaceFrictionTanDelta = 0.4 },
            Detailing = new DetailingInput
            {
                AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10,
                BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = 0.3, CrackWidthLimitProvenance = "study", CrackLoadDuration = CrackLoadDuration.ShortTerm,
                CharacteristicTensileStrength5MPa = 0.7 * 0.3 * Math.Pow(c.Fck, 2.0 / 3), TensileStrengthJustification = "study", TensileStrengthProvenance = "study",
                LapsPresent = false, ShearEligibility = ShearEligibilityMethod.ActualStress,
            },
            Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "study" },
        }.Design();
    }

    static Out Evaluate(Case c, double z, double hx, double my, double mx)
    {
        var r = Design(c, z, hx, my, mx, out var col);
        var l = r.Loads.Single(x => x.LoadCaseId == "ULS1"); var reo = r.ActualLayout!.ToSlabReinforcement(); var fck = Stress.Megapascals(c.Fck);
        var rec = r[ConcentricPunching.CheckId]!.Details.First(x => x.LoadCaseId == "ULS1");
        bool edge = rec.Result.Status == CheckStatus.Blocked && rec.Result.Reason.StartsWith("Control perimeters within 2d", StringComparison.Ordinal);
        string why = edge ? "edge" : rec.Result.Reason.StartsWith("Eccentric", StringComparison.Ordinal) ? "moment" : rec.Result.Reason.StartsWith("Horizontal", StringComparison.Ordinal) ? "shear" : rec.Result.Reason;
        var today = rec.Result.Utilization is { } u0 ? new V(u0.Value, "", rec.Value("a*")) : new V(double.NaN, why);

        // Same resistance, relief and search as RC06 / the candidate; only the upper limit of a differs.
        double d = (reo.DX.Metre + reo.DY.Metre) / 2, dmm = d * 1000, N = l.ColumnLoadKN;
        double rho = Math.Min(Math.Sqrt(reo.AsX / (1000 * reo.DX.Millimetre) * (reo.AsY / (1000 * reo.DY.Millimetre))), 0.02), k = Math.Min(1 + Math.Sqrt(200 / dmm), 2);
        double vBase = Math.Max(Prof.ValueOf("P09a")!.Value / Prof.ValueOf("P03")!.Value * k * Math.Pow(100 * rho * c.Fck, 1.0 / 3), 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck));
        double up = l.Contact!.CoefA + l.BaseWaterPressure - l.SlabDownwardPressure, wo = l.BackfillDownwardPressure + l.SurchargeDownwardPressure;
        double stem = l.Stem!.Cx.Metre * l.Stem.Cy.Metre, clear = Math.Min(c.L / 2 - c.Cx / 2, c.B / 2 - c.Cy / 2), aMax = Math.Min(2 * d, clear);
        V Search(double lim, double m1, double m2)
        {
            if (l.Contact.Status != ContactStatus.FullContact) return new V(double.NaN, "partial contact (EP-5)");
            double vr = 0;
            double Ua(double a) => EccentricPunchingCandidate.UtilizationAt(a, c.Cx, c.Cy, d, vBase, N, up, wo, stem, m1, m2, out _, out vr, out _, out _);
            const int G = 4000; double best = lim / G, bu = double.NegativeInfinity;
            for (int i = 1; i <= G; i++) { double a = lim * i / G, ui = Ua(a); if (ui > bu) { bu = ui; best = a; } }
            double lo = Math.Max(lim / G * 1e-6, best - lim / G), hi = Math.Min(lim, best + lim / G), g = (Math.Sqrt(5) - 1) / 2;
            for (int it = 0; it < 200; it++) { double x1 = hi - g * (hi - lo), x2 = lo + g * (hi - lo); if (Ua(x1) > Ua(x2)) hi = x2; else lo = x1; }
            double s = (lo + hi) / 2; if (Ua(best) > Ua(s)) s = best;
            double U = Ua(s);
            if (!(vr > 0)) return new V(double.NaN, "V_Ed,red <= 0 at a* (EP-5)");
            if (m1 == 0 || m2 == 0)   // independent brute force with the auditor's oracle (uniaxial: rotate so c1 is parallel to the eccentricity)
            {
                bool swap = m1 != 0; double c1 = swap ? c.Cy : c.Cx, c2 = swap ? c.Cx : c.Cy, ob = double.NegativeInfinity;
                for (int i = 1; i <= 40000; i++) ob = Math.Max(ob, O.Punching.U(lim * i / 40000, c1, c2, d, vBase, N, up, wo, stem, Math.Abs(swap ? m1 : m2), out _, out _, out _, EccentricPunchingCandidate.K(c1, c2)));
                maxOracle = Math.Max(maxOracle, Math.Abs(U - ob) / ob); nOracle++;
            }
            return new V(U, "", s);
        }
        var ia = ConcentricPunching.InterfaceAction(l, col); double mxI = ia.M.KNm.X, myI = ia.M.KNm.Y;
        /* R1-T11: production now evaluates every case, so the moment decides, not a missing verdict */
        bool ecc = Math.Abs(mxI) > 1e-9 || Math.Abs(myI) > 1e-9 || Math.Abs(l.StructuralAction.F.KN.X) > 1e-9 || Math.Abs(l.StructuralAction.F.KN.Y) > 1e-9;
        if (today.Ok && !ecc && 2 * d <= clear) { maxEngine = Math.Max(maxEngine, Math.Abs(Search(2 * d, 0, 0).U - today.U) / today.U); nEngine++; }
        var clipped = ecc ? new V(double.NaN, "moment") : Search(aMax, 0, 0);
        var cr = EccentricPunchingCandidate.Evaluate(l, col, reo, fck, Prof);
        var cand = !ecc ? (2 * d <= clear ? today : new V(double.NaN, "edge")) : cr.InScope ? new V(cr.U, "", cr.AStar) : new V(double.NaN, cr.OutOfScopeReason!.Contains("free edge") ? "edge" : cr.OutOfScopeReason);
        if (ecc && cr.InScope) { maxCandidate = Math.Max(maxCandidate, Math.Abs(Search(2 * d, mxI, myI).U - cr.U) / cr.U); nCandidate++; }
        var both = ecc ? Search(aMax, mxI, myI) : clipped;
        double rc04 = r[OneWayShear.CheckId]!.Details.Where(x => x.LoadCaseId == "ULS1" && x.Result.Utilization.HasValue).Select(x => x.Result.Utilization!.Value.Value).DefaultIfEmpty(double.NaN).Max();
        return new Out(today, clipped, cand, both, aMax, 2 * d, rc04, (lim, m1, m2) => Search(lim, m1, m2));
    }

    static string Count(IEnumerable<V> v) { var a = v.ToArray(); return $"{a.Count(x => x.Ok)} of {a.Length} ({a.Count(x => x.Ok && x.U <= 1)} PASS, {a.Count(x => x.Ok && x.U > 1)} FAIL)"; }

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var md = new StringBuilder();
        var cases = Cases().ToArray();
        var main = cases.Select(c => (c, o: Evaluate(c, 0, 0, 0, 0))).ToList();
        var geo = new Case("ROW-3.3", 3, 3, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 2100, 1.35);
        main.Add((geo, Evaluate(geo, 0.6, 75, 225, 0)));                          // support reaction stated at the support (slab top)
        main.Add((geo with { Id = "ROW-8.8" }, Evaluate(geo, 0, 75, 270, 0)));    // same action stated at the founding plane
        void Counts(string name, IReadOnlyList<Out> o) => md.AppendLine($"| {name} | {Count(o.Select(x => x.Today))} | {Count(o.Select(x => x.Clipped))} | {Count(o.Select(x => x.Cand))} | {Count(o.Select(x => x.CandClipped))} |");

        md.AppendLine("# Gate 4 impact study, re-run with the activated method (R1-T11)\n");
        md.AppendLine("Generated by `dotnet run --project tools/r1-gate4-impact`. TEST-ONLY parameter values; computed check results, not approved verdicts. Columns (b), (c1) and (c2) are the closed-perimeter options of W11 and must not change. Column (a) is production after R1-T2.\n");
        md.AppendLine("## Counts of cases with a punching verdict\n");
        md.AppendLine("| Set | (a) Production now (v2) | (b) Perimeters inside the footing | (c1) Candidate, today's edge rule | (c2) Candidate + perimeters inside the footing |\n|---|---|---|---|---|");
        Counts("40-case sweep (concentric)", main.Take(40).Select(x => x.o).ToArray());
        Counts("Row 3.3 and row 8.8", main.Skip(40).Select(x => x.o).ToArray());
        Counts("**All 42**", main.Select(x => x.o).ToArray());
        var sup = new List<(Case c, string set, Out o)>();
        foreach (var (name, fx, fy) in new[] { ("M_y only", 0.0, 1.0), ("M_x only", 1.0, 0.0), ("biaxial 0.7/0.7", 0.7, 0.7), ("biaxial 0.3/-1.0", 0.3, -1.0) })
        {
            var s = cases.Select(c => { double m = c.N * Math.Min(c.L, c.B) / 30; return (c, name, Evaluate(c, c.H, 0, fy * m, fx * m)); }).ToArray();
            sup.AddRange(s); Counts("Supplement: 40 cases, " + name, s.Select(x => x.Item3).ToArray());
        }
        Counts("**Supplement, all 160**", sup.Select(x => x.o).ToArray());

        md.AppendLine("\n## Case table (42 cases)\n");
        md.AppendLine("| Case | L × B × h (m) | Column (m) | N (kN) | 2d (m) | a_max inside (m) | (a) Production now (v2) | (b) Inside | a* (b) (m) | (c1) Candidate | (c2) Candidate + inside | RC04 max U |\n|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var (c, o) in main)
            md.AppendLine($"| {c.Id} | {c.L:0.###} × {c.B:0.###} × {c.H} | {c.Cx} × {c.Cy} | {c.N} | {o.TwoD:0.000} | {o.AMax:0.000} | {o.Today} | {o.Clipped} | {(o.Clipped.Ok ? o.Clipped.A.ToString("0.000") + (o.AMax < o.TwoD && o.Clipped.A >= o.AMax * (1 - 1e-6) ? " (at limit)" : "") : "-")} | {o.Cand} | {o.CandClipped} | {o.Rc04:0.0000} |");

        var nw = main.Where(x => !x.o.Cand.Ok && x.o.Clipped.Ok).ToArray();
        md.AppendLine($"\nEvaluated under (b) and not under (c1): {nw.Length}. Governing perimeter at the inside limit: {nw.Count(x => x.o.Clipped.A >= x.o.AMax * (1 - 1e-6))}. RC04 utilisation higher than punching: {nw.Count(x => x.o.Rc04 > x.o.Clipped.U)}. Highest punching U: {nw.Max(x => x.o.Clipped.U):0.0000}. Smallest a_max/2d: {nw.Min(x => x.o.AMax / x.o.TwoD):0.000}.");
        var sn = sup.Where(x => !x.o.Cand.Ok && x.o.CandClipped.Ok).ToArray();
        md.AppendLine($"\nSupplement, newly evaluated under (c2) relative to (c1): {sn.Length}. Governing perimeter at the inside limit: {sn.Count(x => x.o.CandClipped.A >= x.o.AMax * (1 - 1e-6))}. Highest U: {sn.Max(x => x.o.CandClipped.U):0.0000}. No verdict under (c2): {string.Join("; ", sup.Where(x => !x.o.CandClipped.Ok).GroupBy(x => x.o.CandClipped.Why).Select(g => g.Count() + " " + g.Key).DefaultIfEmpty("none"))}.");

        foreach (var (name, set) in new[] { ("42 cases", main.Select(x => (x.c.Id, x.o)).ToArray()), ("Supplement", sup.Select(x => (x.c.Id + " " + x.set, x.o)).ToArray()) })
        {
            var d = set.Where(x => x.o.Today.Ok && x.o.CandClipped.Ok).Select(x => (x.Item1, r: x.o.Today.U / x.o.CandClipped.U - 1)).OrderBy(x => x.r).ToArray();
            md.AppendLine($"\n{name}, production against (c2): higher in {d.Count(x => x.r > 1e-6)}, equal in {d.Count(x => Math.Abs(x.r) <= 1e-6)}, lower in {d.Count(x => x.r < -1e-6)}. Largest decrease {d[0].r:P2} ({d[0].Item1}), largest increase {d[d.Length - 1].r:P2} ({d[d.Length - 1].Item1}). No production verdict: {set.Count(x => !x.o.Today.Ok)}.");
        }

        md.AppendLine("\n## AUD-R1-021: effect of the two H options (3 × 3 × 0.6 m, column 0.4 m, t/2 = 0.3 m)\n");
        md.AppendLine("| Action at the slab top | Option 1: M_int only (candidate as it is) | Option 2a: signed M_int + H·t/2 | Option 2b: \\|M_int\\| + \\|H\\|·t/2 |\n|---|---|---|---|");
        foreach (var (n, h, m) in new[] { (2100.0, 75.0, 225.0), (2100, 75, -45), (2500, 150, -90), (2550, 150, -90), (2100, 75, 0) })
        {
            var o = Evaluate(geo with { N = n }, 0.6, h, m, 0);
            string S(double mm) => $"M {mm:0.#}: {o.At(o.AMax, 0, mm)}";
            md.AppendLine($"| N {n}, H {h}, M {m} | {S(m)} | {S(m + 0.3 * h)} | {S(Math.Abs(m) + 0.3 * h)} |");
        }
        md.AppendLine($"\n## Cross-checks\n\n- Tool vs production RC06, concentric cases whose perimeters all stay inside the footing: {nEngine} cases, largest relative difference {maxEngine:0.0E+0}.\n- Tool vs `EccentricPunchingCandidate.Evaluate` where in scope: {nCandidate} cases, largest {maxCandidate:0.0E+0}.\n- Tool vs the auditor's oracle (40 000-point brute force, uniaxial and concentric): {nOracle} searches, largest {maxOracle:0.0E+0}.");
        File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n")); Console.WriteLine("written " + args[0]); return 0;
    }
}
