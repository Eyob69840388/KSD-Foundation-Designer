// WP1 (overnight): parametric sweep of concentric punching RC06 against the independent brute-force oracle.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation;
using O = KsdAudit.Oracle;

static class Wp1
{
    public sealed record Case(string Id, double L, double B, double H, double Cx, double Cy, double Df, int Phi, int S, double Fck, double N, double Gamma);

    static readonly CodeProfile Prof = TestOnlyProfile.Build(EthEc2015.Seed());

    public static F01ColumnFootingModel Build(Case c, double z = 0, double fx = 0, double my = 0, double fy = 0, double mx = 0)
    {
        FoundationLoadInput Ld(string lc, double g, double n, double zz, double hx, double mmy, double hy, double mmx) => new FoundationLoadInput
        {
            LoadCaseId = lc, L = Length.Metres(c.L), B = Length.Metres(c.B), Thickness = Length.Metres(c.H), FoundingDepth = Length.Metres(c.Df),
            ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "audit", BackfillUnitWeight = 18,
            StructuralAction = new PointAction(new Point3(0, 0, zz), new ForceVector(hx, hy, -n), new MomentVector(mmx, mmy, 0), "S"),
            PermanentFactor = g, SurchargeFactor = 1, UpliftFactor = 1,
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
        };
        return new F01ColumnFootingModel
        {
            FootingRef = c.Id, L = Length.Metres(c.L), B = Length.Metres(c.B), Thickness = Length.Metres(c.H),
            ColumnCx = Length.Metres(c.Cx), ColumnCy = Length.Metres(c.Cy),
            Layout = new ReinforcementLayout(Length.Millimetres(c.H * 1000), new FaceReinforcement(Length.Millimetres(60), new BarLayer(c.Phi, c.S), new BarLayer(c.Phi, c.S), LayerDirection.X)),
            Fck = Stress.Megapascals(c.Fck), Profile = Prof,
            Combinations = new[] { new FootingCombination(Ld("SLS1", 1.0, c.N / c.Gamma, 0, 0, 0, 0, 0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent),
                                   new FootingCombination(Ld("ULS1", c.Gamma, c.N, z, fx, my, fy, mx), DesignSituation.ULS) },
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 900, DesignInterfaceFrictionTanDelta = 0.4 },
            Detailing = new DetailingInput
            {
                AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10,
                BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = 0.3, CrackWidthLimitProvenance = "audit",
                CrackLoadDuration = CrackLoadDuration.ShortTerm, CharacteristicTensileStrength5MPa = 0.7 * 0.3 * Math.Pow(c.Fck, 2.0 / 3), TensileStrengthJustification = "audit",
                TensileStrengthProvenance = "audit", LapsPresent = false, ShearEligibility = ShearEligibilityMethod.ActualStress,
            },
            Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" },
        };
    }

    /// <summary>Oracle-side concentric RC06 utilisation for case c (independent of the engine).</summary>
    public static (double U, double A, string Expect, double vBase, double d, double up, double wo, double stem) Oracle(Case c)
    {
        double dX = c.H * 1000 - 60 - c.Phi / 2.0, dY = dX - c.Phi, d = (dX + dY) / 2 / 1000;
        if (c.Cx / 2 + 2 * d > c.L / 2 || c.Cy / 2 + 2 * d > c.B / 2) return (double.NaN, double.NaN, "BLOCKED (2d perimeter reaches edge)", 0, d, 0, 0, 0);
        double Abar = Math.PI * c.Phi * c.Phi / 4;
        int nX = (int)Math.Floor((c.B * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1;   // bars spanning X, spread over B
        int nY = (int)Math.Floor((c.L * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1;
        double asX = nX * Abar / c.B, asY = nY * Abar / c.L;                      // mm²/m
        double rho = Math.Min(Math.Sqrt(asX / (1000 * dX) * (asY / (1000 * dY))), 0.02);
        double k = Math.Min(1 + Math.Sqrt(200 / (d * 1000)), 2);
        double vBase = Math.Max(0.18 / 1.5 * k * Math.Pow(100 * rho * c.Fck, 1.0 / 3), 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck));
        double A = c.L * c.B, stem = c.Cx * c.Cy;
        double Np = c.N + c.Gamma * (25 * A * c.H + 18 * (c.Df - c.H) * (A - stem));
        double up = Np / A - c.Gamma * 25 * c.H, wo = c.Gamma * 18 * (c.Df - c.H);
        var r = O.Punching.Concentric(c.Cx, c.Cy, d, vBase, c.N, up, wo, stem, 200000);
        return (r.U, r.A, r.U <= 1 ? "PASS" : "FAIL", vBase, d, up, wo, stem);
    }

    public static IEnumerable<Case> Cases()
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
        // boundary: 2d perimeter just inside / just outside the edge (L/2 − c/2 − 2d = ±1 mm)
        double dB = (600 - 60 - 8 + 600 - 60 - 24) / 2.0 / 1000;   // φ16, h 0.6: d = 0.524
        double Lin = 2 * (0.2 + 2 * dB) + 0.002, Lout = 2 * (0.2 + 2 * dB) - 0.002;
        yield return new Case("EDGE-IN", Lin, Lin, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        yield return new Case("EDGE-OUT", Lout, Lout, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        yield return new Case("RHO-CAP", 3.0, 3.0, 0.45, 0.4, 0.4, 1.2, 25, 75, 30, 2000, 1.35);   // ρ near cap
        yield return new Case("VMIN", 3.4, 3.4, 0.9, 0.5, 0.5, 1.8, 12, 250, 20, 2500, 1.35);     // v_min governs
    }

    public static void Run(StringBuilder md, Action<string, string, double, double, double, string> row, Action<string, string, string> obs)
    {
        md.AppendLine(); md.AppendLine("## WP1. Concentric punching parametric sweep (RC06), engine vs brute-force oracle (200 000 perimeters)"); md.AppendLine();
        md.AppendLine("| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var c in Cases())
        {
            var o = Oracle(c);
            var r = Build(c).Design();
            var g = r[ConcentricPunching.CheckId]?.Governing;
            string geo = $"L {c.L}×{c.B}, h {c.H}, c {c.Cx}×{c.Cy}, Ø{c.Phi}@{c.S}, C{c.Fck}, N {c.N}, γ {c.Gamma}";
            if (g == null) { obs(c.Id, geo, "engine RC06 record missing"); continue; }
            if (double.IsNaN(o.U))
            {
                bool ok = g.Result.Status == CheckStatus.Blocked;
                row(c.Id, geo + ": oracle BLOCKED (edge)", 1, ok ? 1 : 0, 0, $"engine {g.Result.Status}: {g.Result.Reason}");
                continue;
            }
            double eu = g.Result.Utilization?.Value ?? double.NaN;
            row(c.Id, geo, o.U, eu, 1e-4, $"engine {g.Result.Status}, a* {g.Value("a*"):0.0000} vs {o.A:0.0000}; v_base {o.vBase:0.0000}");
        }
    }
}
