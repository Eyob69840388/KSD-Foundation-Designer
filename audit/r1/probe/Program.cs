// KSD-FD-AUDITOR probe. Runs the unmodified production engine (baseline 9e8ecda) and compares with the independent oracle
// (audit/r1/oracle, no KSD references). Writes audit/r1/evidence/probe-results.md. Exit code 0 always: results are evidence.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ksd.Abstractions;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Contact;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Integration.Import;
using Ksd.Presentation;
using O = KsdAudit.Oracle;

static class P
{
    static readonly StringBuilder Md = new();
    static int pass, fail, info;
    static string F(double v) => v.ToString("G10", CultureInfo.InvariantCulture);

    static void Row(string id, string what, double oracle, double engine, double relTol, string note = "")
    {
        double rel = Math.Abs(engine - oracle) / Math.Max(Math.Abs(oracle), 1e-12);
        bool ok = rel <= relTol || Math.Abs(engine - oracle) <= 1e-9;
        if (ok) pass++; else fail++;
        Md.AppendLine($"| {id} | {what} | {F(oracle)} | {F(engine)} | {rel:E2} | {relTol:E0} | **{(ok ? "PASS" : "FAIL")}** | {note} |");
    }
    static void Obs(string id, string what, string text) { info++; Md.AppendLine($"| {id} | {what} | — | {text} | — | — | OBSERVED | |"); }
    static void H(string t) { Md.AppendLine(); Md.AppendLine("## " + t); Md.AppendLine(); Md.AppendLine("| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |"); Md.AppendLine("|---|---|---|---|---|---|---|---|"); }

    static readonly CodeProfile TestProfile = TestOnlyProfile.Build(EthEc2015.Seed());

    static DetailingInput Det() => new DetailingInput
    {
        AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10,
        BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = 0.3, CrackWidthLimitProvenance = "audit fixture",
        CrackLoadDuration = CrackLoadDuration.ShortTerm, CharacteristicTensileStrength5MPa = 2.0, TensileStrengthJustification = "C30/37 (audit fixture)",
        TensileStrengthProvenance = "audit", LapsPresent = false, ShearEligibility = ShearEligibilityMethod.ActualStress,
    };

    static FoundationLoadInput Load(string lc, double gamma, PointAction act) => new FoundationLoadInput
    {
        LoadCaseId = lc, L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6), FoundingDepth = Length.Metres(1.5),
        ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "audit", BackfillUnitWeight = 18, StructuralAction = act,
        PermanentFactor = gamma, SurchargeFactor = 1, UpliftFactor = 1,
        StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false,
    };

    static PointAction Act(double z, double fx, double n, double my) =>
        new PointAction(new Point3(0, 0, z), new ForceVector(fx, 0, -n), new MomentVector(0, my, 0), "support");

    static F01ColumnFootingModel Model(double fck, params FootingCombination[] combos) => new F01ColumnFootingModel
    {
        FootingRef = "AUDIT", L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6),
        ColumnCx = Length.Metres(0.4), ColumnCy = Length.Metres(0.4),
        Layout = new ReinforcementLayout(Length.Millimetres(600), new FaceReinforcement(Length.Millimetres(60), new BarLayer(16, 150), new BarLayer(16, 150), LayerDirection.X)),
        Fck = Stress.Megapascals(fck), Profile = TestProfile, Combinations = combos,
        Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 },
        Detailing = Det(), Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" },
    };

    static CalculationRecord Rec(FootingDesignResult r, string id, string lc, string locPrefix) =>
        r[id]!.Details.First(d => d.LoadCaseId == lc && d.Location.StartsWith(locPrefix, StringComparison.Ordinal));

    static int Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "probe-results.md";
        if (args.Length > 1)
        {
            Md.AppendLine($"# KSD-FD R1 overnight audit: {args[1]} (engine baseline 9e8ecda / code 12f2c68)");
            Md.AppendLine();
            Md.AppendLine($"Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm}Z by `audit/r1/probe {args[1]}`; TEST-ONLY profile `{TestProfile.ProfileId}` (numerical verification only).");
            switch (args[1])
            {
                case "wp1": Wp1.Run(Md, Row, Obs); break;
                case "wp2": Wp2.Run(Md, Row, Obs); break;
                case "wp3": Wp3.Run(Md, Row, Obs); break;
                case "wp9": Wp9.Run(Md, Row, Obs); Wp9W02.Run(Md); break;
                case "wp8": Wp8.Run(Md, Row, Obs); break;
                case "wp4": Wp4.Run(Md, Row, Obs); break;
                default: throw new ArgumentException("unknown work package " + args[1]);
            }
            Md.AppendLine(); Md.AppendLine($"**Totals:** {pass} PASS, {fail} FAIL (oracle disagreement), {info} OBSERVED.");
            File.WriteAllText(outPath, Md.ToString()); Console.WriteLine(Md.ToString());
            return 0;
        }
        Md.AppendLine("# KSD-FD R1 audit: engine vs independent oracle (probe results)");
        Md.AppendLine();
        Md.AppendLine($"Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm}Z by `audit/r1/probe` against the unmodified production engine. Profile: `{TestProfile.ProfileId}` {TestProfile.Version} (TEST-ONLY candidate values; numerical verification only). Oracle: `audit/r1/oracle` (no KSD references).");
        Md.AppendLine();
        Md.AppendLine("Tolerances: closed-form quantities 1e-9 relative (FD-04 TOL-T01 class); grid-quadrature oracle quantities 2e-3 relative; brute-force punching TOL-T09 (|ΔU| ≤ 0.001) applied as 1e-3 relative.");

        // ------------------------------------------------------------ A1/A2 reaction transfer (EV-01 row 3.3)
        H("A1. Reaction sign and moment transfer (EV-01 row 3.3)");
        foreach (var (id, fxR, fzR, myR) in new[] { ("A1-F01", -75.0, 2100.0, -225.0), ("A1-F02", -90.0, 1215.0, -270.0) })
        {
            var o = O.Transfer.ToBase(new[] { fxR, 0, fzR }, new[] { 0, myR, 0 }, new[] { 0, 0, 0.6 }, new[] { 0.0, 0, 0 });
            var reaction = new PointAction(new Point3(0, 0, 0.6), new ForceVector(fxR, 0, fzR), new MomentVector(0, myR, 0), "S1");
            var e = LoadTransfer.Resultant(new[] { reaction.Negated() }, Point3.Origin);
            Row(id + "-Fx", "applied F_x (kN)", o.F[0], e.F.KN.X, 1e-9);
            Row(id + "-Fz", "applied F_z (kN)", o.F[2], e.F.KN.Z, 1e-9);
            Row(id + "-My", "founding M_y (kN·m)", o.M[1], e.M.KNm.Y, 1e-9, "EV-01 target " + (id == "A1-F01" ? "270" : "324"));
        }
        // end-to-end through ReactionImport.Map (rotated plan, support 0.6 m above founding plane)
        {
            var ident = new SourceIdentity("ETABS", "22.7.0", 22.7, "audit.EDB", true, "kN_m_C", DateTime.UtcNow);
            var sup = new SourceSupport("S1", 10, 20, 0.6, new[] { true, true, true, true, true, true }, false);
            var combos = new[] { new SourceCombination("ULS1", SourceComboType.LinearAdditive, "Linear Additive"),
                                 new SourceCombination("ULS2", SourceComboType.LinearAdditive, "Linear Additive"),
                                 new SourceCombination("SLS1", SourceComboType.LinearAdditive, "Linear Additive") };
            var rows = new[] { new SourceReactionRow("S1", "ULS1", "", null, -75, 0, 2100, 0, -225, 0),
                               new SourceReactionRow("S1", "ULS2", "", null, 300, 0, 1200, 0, 900, 0),
                               new SourceReactionRow("S1", "SLS1", "", null, -50, 0, 1500, 0, -150, 0) };
            var snap = new ReactionSnapshot(ident, "audit", new[] { sup }, combos, rows, DateTime.UtcNow) { Origin = "simulated" };
            double rot = Math.PI / 6;
            var def = new FootingSourceDefinition { FootingRef = "F1", Type = FoundationType.F01, SupportNames = new[] { "S1" }, CentreX = 10, CentreY = 20, FoundingLevelZ = 0, PlanRotationRad = rot, Template = Load("t", 1.35, Act(0, 0, 1, 0)) };
            var imp = ReactionImport.Map(snap, def, new[] { new CombinationMapping("ULS1", DesignSituation.ULS, 1.35, 1, 1, "auditor") });
            var a = imp.ActionsAtBase["ULS1"];
            // oracle: global transfer then rotate into footing axes (x' = cosθ x + sinθ y; y' = −sinθ x + cosθ y)
            var g = O.Transfer.ToBase(new[] { -75.0, 0, 2100 }, new[] { 0, -225.0, 0 }, new[] { 10, 20, 0.6 }, new[] { 10.0, 20, 0 });
            double c = Math.Cos(rot), s = Math.Sin(rot);
            Row("A1-IMP-Fx'", "imported F_x' rotated 30° (kN)", c * g.F[0] + s * g.F[1], a.F.KN.X, 1e-9);
            Row("A1-IMP-Fy'", "imported F_y' rotated 30° (kN)", -s * g.F[0] + c * g.F[1], a.F.KN.Y, 1e-9);
            Row("A1-IMP-Mx'", "imported M_x' rotated 30° (kN·m)", c * g.M[0] + s * g.M[1], a.M.KNm.X, 1e-9);
            Row("A1-IMP-My'", "imported M_y' rotated 30° (kN·m)", -s * g.M[0] + c * g.M[1], a.M.KNm.Y, 1e-9);
            Obs("D4", "Import completeness with 2 of 3 combinations unmapped",
                $"Complete = {imp.Complete}; Blocked = {imp.Blocked}; findings: {string.Join(" / ", imp.Findings.Select(f => f.ToString()))}");
        }

        // ------------------------------------------------------------ A3 contact (EV-04 §4 contact fixtures)
        H("A2. Rigid contact (EV-04 §4 contact fixtures; biaxial by independent grid oracle)");
        foreach (var (id, N, qx, qy) in new[] { ("A2-1", 1800.0, 300.0, 0.0), ("A2-2", 1800.0, 900.0, 0.0), ("A2-3", 1800.0, 1200.0, 0.0), ("A2-4", 1800.0, 540.0, 540.0), ("A2-5", 1800.0, 810.0, 360.0) })
        {
            var e = RigidContactSolver.Solve(new RectangularContactInput(Length.Metres(3), Length.Metres(3), Force.Kilonewtons(N), Moment.KilonewtonMetres(qx), Moment.KilonewtonMetres(qy)));
            bool uni = qy == 0;
            if (uni && qx / N > 0.5)
            {
                var (lc, qm) = O.Contact.Uniaxial(3, 3, N, qx / N);
                Row(id + "-qmax", $"q_max (kPa), e = {qx / N:0.####} m (closed form)", qm, e.MaxPressure.Kilopascal, 1e-9);
                Row(id + "-A", "contact area (m²) (closed form 3(L/2−e)·B)", lc * 3, e.ContactArea.SquareMetre, 1e-9);
            }
            else
            {
                var o = O.Contact.Solve(3, 3, N, qx, qy);
                double tol = o.Full ? 1e-9 : 2e-3;
                Row(id + "-qmax", $"q_max (kPa), ex = {qx / N:0.###}, ey = {qy / N:0.###} m{(o.Full ? " (closed form)" : " (grid oracle)")}", o.Qmax, e.MaxPressure.Kilopascal, tol);
                Row(id + "-A", "contact area (m²)", o.Area, e.ContactArea.SquareMetre, o.Full ? 1e-9 : 2e-3);
                Obs(id + "-st", "engine status", $"{e.Status} (linear corner min {e.LinearMinCornerPressure.Kilopascal:0.###} kPa)");
            }
        }

        // ------------------------------------------------------------ A4 row 8.8 (EV-02B corrected)
        H("A3. Row 8.8 corrected fixture (EV-02 §3; EV-02B backfill) — full pipeline");
        var sls = new O.Row88(1500, 50, 180, 1.0);
        var uls = new O.Row88(2100, 75, 270, 1.35);
        var m88 = Model(30, new FootingCombination(Load("SLS1", 1.0, Act(0, 50, 1500, 180)), DesignSituation.SLS),
                            new FootingCombination(Load("ULS1", 1.35, Act(0, 75, 2100, 270)), DesignSituation.ULS));
        var r88 = m88.Design();
        var lS = r88.Loads.Single(l => l.LoadCaseId == "SLS1"); var lU = r88.Loads.Single(l => l.LoadCaseId == "ULS1");
        Row("A3-N'S", "N'_SLS (kN)", sls.Nprime, lS.EffectiveVerticalKN, 1e-9, "EV-02 1778.208");
        Row("A3-N'U", "N'_ULS (kN)", uls.Nprime, lU.EffectiveVerticalKN, 1e-9, "EV-02 2475.5808");
        Row("A3-GT01S", "GT01-SLS U = q_max/250 (gross)", sls.Qmax / 250, r88[GeotechnicalChecks.BearingSls]!.Governing.Result.Utilization!.Value.Value, 1e-9);
        double ex = uls.Qx / uls.Nprime, Ap = (3 - 2 * ex) * 3;
        Row("A3-GT01U", "GT01-ULS U = V/(q_Rd·L'B')", uls.Nprime / (400 * Ap), r88[GeotechnicalChecks.BearingUls]!.Governing.Result.Utilization!.Value.Value, 1e-9);
        Row("A3-GT02", "GT02 sliding U = H/(V'·tanδ), tanδ 0.4", 75 / (uls.Nprime * 0.4), r88[GeotechnicalChecks.Sliding]!.Governing.Result.Utilization!.Value.Value, 1e-9);

        // RC04 X+ (Method A eligibility; v_min branch expected)
        var rc04 = Rec(r88, OneWayShear.CheckId, "ULS1", "X+");
        double xs = 0.2 + O.Row88.DX / 1000, Ved = uls.ForceX(xs, 1.5);
        double fyd = O.Mat.Fyd(), fbd = O.Mat.Fbd(O.Mat.Fctd(2.0)), lbd = O.Mat.Lbd(16, fyd, fbd), avail = (1.5 - xs) * 1000 - 60;
        bool eligible = avail >= lbd + O.Row88.DX;
        double k532 = O.Mat.K(O.Row88.DX);
        double vrd = eligible ? Math.Max(O.Mat.VRdc(k532, O.Row88.AsPerM / (1000 * O.Row88.DX), 30), O.Mat.Vmin(k532, 30)) : Math.Max(O.Mat.VRdc(k532, 0, 30), O.Mat.Vmin(k532, 30));
        double VRd = vrd * 3000 * O.Row88.DX / 1000;
        Row("A3-RC04-V", "RC04 X+ V_Ed at d from face (kN)", Ved, rc04.Value("V_Ed"), 1e-9);
        Row("A3-RC04-VR", $"RC04 X+ V_Rd,c (kN) [oracle: l_bd+d = {lbd + O.Row88.DX:0.#} mm vs l_avail {avail:0.#} → {(eligible ? "A_sl counted" : "A_sl = 0, v_min")}]", VRd, rc04.Value("V_Rd,c"), 1e-9);
        Row("A3-RC04-U", "RC04 X+ U (computed FAIL preserved)", Ved / VRd, rc04.Result.Utilization!.Value.Value, 1e-9, $"engine status {rc04.Result.Status}; EV-04 1.0202541");
        Obs("A3-RC04-MB", "RC04 Method B decision (engine trace)", string.Join("; ", rc04.Trace.Where(t => t.Symbol.StartsWith("method_B") || t.Symbol == "A_sl,eligible").Select(t => t.Symbol + ": " + t.Expression)));

        // RC03 X+ face moment and M_Rd
        var rc03 = Rec(r88, Flexure.CheckId, "ULS1", "X+");
        double mEd = uls.MomentX(0.2, 1.5, 0.2) / 3;
        double As = O.Row88.AsPerM, fcd = O.Mat.Fcd(30), x = As * fyd / (fcd * 1000 * 0.8), MRd = As * fyd * (O.Row88.DX - 0.4 * x) / 1e6;
        Row("A3-RC03-m", "RC03 X+ m_Ed at column face (kN·m/m)", mEd, rc03.Value("m_Ed"), 1e-9);
        Row("A3-RC03-MRd", "RC03 X+ M_Rd (kN·m/m), λ 0.8, η 1", MRd, rc03.Value("M_Rd"), 1e-9);
        // RC03 Y+ (inner layer d = 516)
        var rc03y = Rec(r88, Flexure.CheckId, "ULS1", "Y+");
        Row("A3-RC03-mY", "RC03 Y+ m_Ed (kN·m/m)", uls.MomentY(0.2, 1.5, 0.2) / 3, rc03y.Value("m_Ed"), 1e-9);

        // RC12 §9.8.2.2 X+
        var an = Rec(r88, Detailing.AnchorageCheckId, "ULS1", "bottom bars spanning X, + side");
        double nLine = 0.2 - 0.15 * 0.4, R = uls.ForceX(1.2, 1.5), ze = uls.MomentX(1.2, 1.5, nLine) / R, zi = 0.9 * O.Row88.DX / 1000;
        double Fs = R * ze / zi, sig = Fs * 1000 / O.Row88.AsTotal, lbdS = O.Mat.Lbd(16, sig, fbd);
        Row("A3-RC12-R", "§9.8.2.2 R over x = h/2 (kN)", R, an.Value("R"), 1e-9);
        Row("A3-RC12-Fs", "§9.8.2.2 F_s = R z_e/z_i (kN)", Fs, an.Value("F_s"), 1e-9);
        Row("A3-RC12-lbd", "§9.8.2.2 l_bd at σ_sd (mm)", lbdS, an.Value("l_bd"), 1e-9, $"l_avail 240 mm → U = {lbdS / 240:0.####}");

        // RC11 X+ SLS
        var cr = Rec(r88, Detailing.CrackCheckId, "SLS1", "X+");
        {
            double M = sls.MomentX(0.2, 1.5, 0.2) / 3 * 1e6, d = O.Row88.DX, h = 600, ae = 200 / O.Mat.Ecm(30), A = ae * As;
            double xc = (-A + Math.Sqrt(A * A + 2 * 1000 * A * d)) / 1000, sigma = M / (As * (d - xc / 3));
            double hcef = Math.Min(Math.Min(2.5 * (h - d), (h - xc) / 3), h / 2), rho = As / (1000 * hcef), fctm = O.Mat.FctmFormula(30);
            double eps = Math.Max((sigma - 0.6 * fctm / rho * (1 + ae * rho)) / 200000, 0.6 * sigma / 200000);
            double sr = 3.4 * 60 + 0.8 * 0.5 * 0.425 * 16 / rho, wk = sr * eps;
            Row("A3-RC11-s", "RC11 X+ σ_s (MPa) SLS1", sigma, cr.Value("sigma_s"), 1e-9);
            Row("A3-RC11-wk", "RC11 X+ w_k (mm) SLS1", wk, cr.Value("w_k"), 1e-9);
        }
        // RC10, RC09
        Row("A3-RC10", "RC10 F_Rdu = A_c0 f_cd (kN)", 0.16 * fcd * 1000, Rec(r88, Detailing.LocalBearingCheckId, "ULS1", "").Value("F_Rdu"), 1e-9, "EV-04 2720");
        {
            // Overnight correction (DR-03): joint stress at the slab top. M_y,int = 270 − 0.6·75 = 225 kN·m (action at the founding plane);
            // e = 225/2100 = 0.1071 m > c/6: partly in tension → c = 0, compressed length 3(c/2 − e), σ_n = N/A_comp ≤ 0.6 f_cd (CES 149 §6.2.5(1)).
            // The baseline row used the full area A_i (the AUD-R1-002 defect basis); that value is kept in the A3-RC09-old observation.
            double eJ = (270 - 0.6 * 75) / 2100; bool full = eJ <= 0.4 / 6; double aC = full ? 0.16e6 : 3 * (0.2 - eJ) * 0.4 * 1e6;
            double vEdi = 75e3 / aC, sn = Math.Min(2100e3 / aC, 0.6 * fcd), v0 = (full ? 0.40 * O.Mat.Fctd(2.0) : 0) + 0.7 * sn, vmax = 0.5 * 0.6 * (1 - 30.0 / 250) * fcd;
            Obs("A3-RC09-old", "baseline full-area basis (defect)", $"v_Edi = H/A_i = {75e3 / 0.16e6:0.####} MPa, U = {(75e3 / 0.16e6) / vmax:0.#####} (9e8ecda engine 0.10445)");
            var rc09 = Rec(r88, RestrictedDomain.InterfaceShearCheckId, "ULS1", "");
            Row("A3-RC09", "RC09 v_Rdi = min(c f_ctd + μσ_n, 0.5νf_cd) (MPa)", Math.Min(v0, vmax), rc09.Value("v_Rdi"), 1e-9);
            Row("A3-RC09-U", "RC09 U = v_Edi/v_Rdi", vEdi / Math.Min(v0, vmax), rc09.Result.Utilization?.Value ?? double.NaN, 1e-9, $"engine {rc09.Result.Status}");   // DR-05: RC09 may be BLOCKED (AUD-R1-020)
        }
        Obs("A3-verdict", "row 8.8 summary verdict (engine)", $"{r88.Summary.Verdict}; underlying failures: {string.Join(", ", r88.Summary.Rows.Where(x => x.UnderlyingFailure).Select(x => x.CheckId))}; RC06: {r88[ConcentricPunching.CheckId]!.Governing.Result.Status} ({r88[ConcentricPunching.CheckId]!.Governing.Result.Reason})");

        // ------------------------------------------------------------ A4 concentric punching
        H("A4. Concentric punching (row 8.8 geometry, concentric ULS N = 2100 kN, γG 1.35)");
        var conc = new O.Row88(2100, 0, 0, 1.35);
        var mC = Model(30, new FootingCombination(Load("SLS1", 1.0, Act(0, 0, 1500, 0)), DesignSituation.SLS), new FootingCombination(Load("ULS1", 1.35, Act(0, 0, 2100, 0)), DesignSituation.ULS));
        var rC = mC.Design();
        double d524 = (O.Row88.DX + O.Row88.DY) / 2, rhoP = Math.Sqrt(As / (1000 * O.Row88.DX) * (As / (1000 * O.Row88.DY))), kP = O.Mat.K(d524);
        double vBase = Math.Max(O.Mat.VRdc(kP, rhoP, 30), O.Mat.Vmin(kP, 30));
        double upU = conc.A0 - conc.Slab, wO = conc.WOut;
        var oc = O.Punching.Concentric(0.4, 0.4, d524 / 1000, vBase, 2100, upU, wO, 0.16);
        var p6 = rC[ConcentricPunching.CheckId]!.Governing;
        Row("A4-RC06-U", "RC06 governing U", oc.U, p6.Result.Utilization!.Value.Value, 1e-3, $"oracle a* = {oc.A:0.0000} m; engine a* = {p6.Value("a*"):0.0000} m");
        Row("A4-RC06-vRd", "RC06 v_Rd at oracle a* (MPa) vs engine v_Rd(a*)", oc.vRd, p6.Value("v_Rd(a*)"), 2e-3);
        var p7 = rC[ConcentricPunching.FaceCheckId]!.Governing;
        Row("A4-RC07-vEd", "RC07 v_Ed,0 = N/(u0 d) (MPa)", 2100 / (1.6 * d524 / 1000) / 1000, p7.Value("v_Ed,0"), 1e-9);
        Row("A4-RC07-vmax", "RC07 v_Rd,max = 0.5 ν f_cd (P10 TEST 0.5)", 0.5 * 0.6 * (1 - 30.0 / 250) * fcd, p7.Value("v_Rd,max"), 1e-9, "EV-04 4.488");

        // ------------------------------------------------------------ D1 moment cancelled at the base
        H("D1. Punching scope gate: column moment cancelled at the base by H·h (defect probe)");
        var mD1 = Model(30, new FootingCombination(Load("SLS1", 1.0, Act(0, 0, 1500, 0)), DesignSituation.SLS), new FootingCombination(Load("ULS1", 1.35, Act(0.6, 75, 2100, -45)), DesignSituation.ULS));
        var rD1 = mD1.Design();
        var lD1 = rD1.Loads.Single(l => l.LoadCaseId == "ULS1");
        var g6 = rD1[ConcentricPunching.CheckId]!.Governing;
        Obs("D1-base", "base first moments Q_x, Q_y (kN·m)", $"{lD1.ContactInput!.Qx.KilonewtonMetre:R}, {lD1.ContactInput.Qy.KilonewtonMetre:R} (column moment at slab top = 45 kN·m)");
        Obs("D1-eng", "engine RC06 status / U", $"{g6.Result.Status}, U = {g6.Result.Utilization?.Value.ToString("R") ?? "—"} (concentric screening applied; final basis before profile gate)");
        var oe = O.Punching.Eccentric(0.4, 0.4, d524 / 1000, vBase, 2100, upU, wO, 0.16, 45);
        Row("D1-U", "RC06 U with M_Ed = 45 kN·m (Eq. 6.51, k = 0.6) vs engine concentric U", oe.U, g6.Result.Utilization?.Value ?? double.NaN, 1e-3, $"oracle a* = {oe.A:0.0000} m; engine under-estimates U by {(oe.U - (g6.Result.Utilization?.Value ?? 0)) / oe.U:P2}");

        foreach (var (n, h, mTop) in new[] { (2500.0, 150.0, -90.0), (2550.0, 150.0, -90.0) })
        {
            var mm = Model(30, new FootingCombination(Load("SLS1", 1.0, Act(0, 0, 1500, 0)), DesignSituation.SLS), new FootingCombination(Load("ULS1", 1.35, Act(0.6, h, n, mTop)), DesignSituation.ULS));
            var rr = mm.Design();
            var gg = rr[ConcentricPunching.CheckId]!.Governing;
            var cc = new O.Row88(n, 0, 0, 1.35);
            var oo = O.Punching.Eccentric(0.4, 0.4, d524 / 1000, vBase, n, cc.A0 - cc.Slab, cc.WOut, 0.16, -mTop);
            Row($"D1-N{n}", $"N = {n} kN, H = {h} kN at 0.6 m, M_top = {-mTop} kN·m: oracle Eq. 6.51 U vs engine (status {gg.Result.Status})", oo.U, gg.Result.Utilization?.Value ?? double.NaN, 1e-3, oo.U > 1 && gg.Result.Status == CheckStatus.Pass ? "**engine PASS where oracle U > 1 (false PASS)**" : "");
        }

        // ------------------------------------------------------------ D2 RC09 with large column moment
        H("D2. RC09 interface shear with a large column moment (defect probe)");
        var mD2 = Model(30, new FootingCombination(Load("SLS1", 1.0, Act(0, 0, 500, 0)), DesignSituation.SLS), new FootingCombination(Load("ULS1", 1.35, Act(0.6, 60, 600, 150)), DesignSituation.ULS));
        var rD2 = mD2.Design();
        var g9 = Rec(rD2, RestrictedDomain.InterfaceShearCheckId, "ULS1", "");
        string TV(string s) => g9.Trace.Any(t => t.Symbol == s) ? g9.Value(s).ToString("R") : "— (not evaluated)";
        Obs("D2-eng", "engine RC09", $"status {g9.Result.Status}, U = {g9.Result.Utilization?.Value:R}, σ_n = {TV("sigma_n")} MPa, v_Rdi = {TV("v_Rdi")} MPa; reason: {g9.Result.Reason}");
        Obs("D2-oracle", "oracle", "e = M/N = 150/600 = 0.25 m > c/2 = 0.20 m: the resultant lies outside the interface; no compression-only stress field exists on the joint, so c·f_ctd over A_i and μ·N/A_i over A_i are not available. A_s,crossing is undeclared (0). RC09 must be BLOCKED or evaluated on the compression zone with the tension in the starters.");

        // ------------------------------------------------------------ D3 A_s,min: formula vs table f_ctm
        H("D3. RC13 A_s,min: engine f_ctm formula vs EV-04 tabulated f_ctm (C25/30)");
        {
            var set = Detailing.ReinforcementLimits(m88.Layout, Length.Metres(3), Length.Metres(3), Stress.Megapascals(25), TestProfile, "(layout)");
            var rec = set.Details.First(d => d.Location.StartsWith("bottom bars spanning X (A_s,min)"));
            double formula = Math.Max(0.26 * O.Mat.FctmFormula(25) / 500, 0.0013) * 3000 * O.Row88.DX;
            double table = Math.Max(0.26 * 2.6 / 500, 0.0013) * 3000 * O.Row88.DX;
            Row("D3-formula", "A_s,min with f_ctm = 0.30 f_ck^(2/3) (mm²)", formula, rec.Value("A_s,min"), 1e-9);
            Row("D3-table", "A_s,min with tabulated f_ctm 2.6 MPa as in EV-04 benchmark (mm²)", table, rec.Value("A_s,min"), 1e-9, "EV-04 B.As,min target basis");
        }

        // ------------------------------------------------------------ A5 F02 wall footing (concentric strip)
        H("A5. F02 wall footing: L 6 m along wall, B 2.4 m, h 0.5 m, wall 0.3 m, D_f 1.2 m, N = 1200/900 kN (ULS γG 1.35 / SLS)");
        {
            FoundationLoadInput L2(string lc, double g, double n) => new FoundationLoadInput
            {
                LoadCaseId = lc, L = Length.Metres(6), B = Length.Metres(2.4), Thickness = Length.Metres(0.5), FoundingDepth = Length.Metres(1.2),
                ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "audit", BackfillUnitWeight = 18, StructuralAction = Act(0, 0, n, 0),
                PermanentFactor = g, SurchargeFactor = 1, UpliftFactor = 1,
                StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false,
            };
            var w = new F02WallFootingModel
            {
                FootingRef = "AUDIT-F02", L = Length.Metres(6), B = Length.Metres(2.4), Thickness = Length.Metres(0.5),
                WallLength = Length.Metres(6), WallThickness = Length.Metres(0.3),
                Layout = new ReinforcementLayout(Length.Millimetres(500), new FaceReinforcement(Length.Millimetres(60), new BarLayer(16, 200), new BarLayer(16, 150), LayerDirection.Y)),
                Fck = Stress.Megapascals(30), Profile = TestProfile,
                Combinations = new[] { new FootingCombination(L2("SLS1", 1.0, 900), DesignSituation.SLS), new FootingCombination(L2("ULS1", 1.35, 1200), DesignSituation.ULS) },
                Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 },
                Detailing = Det(), Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" },
            };
            var rw = w.Design();
            double A = 6 * 2.4, stem = 6 * 0.3;
            double Np(double n, double g) => n + g * (25 * 0.5 * A + 18 * 0.7 * (A - stem));
            Row("A5-N'S", "N'_SLS (kN)", Np(900, 1), rw.Loads.Single(l => l.LoadCaseId == "SLS1").EffectiveVerticalKN, 1e-9);
            Row("A5-GT01S", "GT01-SLS U = (N'/A)/250", Np(900, 1) / A / 250, rw[GeotechnicalChecks.BearingSls]!.Governing.Result.Utilization!.Value.Value, 1e-9);
            double p = Np(1200, 1.35) / A - 1.35 * 25 * 0.5 - 1.35 * 18 * 0.7, a = 1.05, dY = 500 - 60 - 8;
            var f = Rec(rw, Flexure.CheckId, "ULS1", "Y+");
            Row("A5-RC03", "RC03 Y+ m_Ed at wall face (kN·m/m) = p a²/2", p * a * a / 2, f.Value("m_Ed"), 1e-9);
            var v = Rec(rw, OneWayShear.CheckId, "ULS1", "Y+");
            Row("A5-RC04", "RC04 Y+ V_Ed at d from face (kN) = p (a − d) L", p * (a - dY / 1000) * 6, v.Value("V_Ed"), 1e-9);
            Obs("A5-X", "X± (wall reaches footing ends) RC03/RC11 status", string.Join("; ", rw[Flexure.CheckId]!.Details.Where(d => d.Location.StartsWith("X")).Select(d => d.Location + ": " + d.Result.Status)));
            Obs("A5-P", "RC06 for F02", rw[ConcentricPunching.CheckId] is { } pc ? pc.Governing.Result.Status + " — " + pc.Governing.Result.Reason : "not evaluated");
        }

        Md.AppendLine();
        Md.AppendLine($"**Totals:** {pass} PASS, {fail} FAIL (oracle disagreement), {info} OBSERVED.");
        File.WriteAllText(outPath, Md.ToString());
        Console.WriteLine(Md.ToString());
        return 0;
    }
}
