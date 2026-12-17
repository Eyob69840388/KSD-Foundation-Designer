using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Actions;

namespace Ksd.Engineering.Concrete
{
    /// <summary>Column (loaded area) footprint at the top of the foundation, base-centroid coordinates.</summary>
    public sealed class ColumnFootprint
    {
        public ColumnFootprint(Length cx, Length cy, Length x0, Length y0) { Cx = cx; Cy = cy; X0 = x0; Y0 = y0; }
        public Length Cx { get; }
        public Length Cy { get; }
        public Length X0 { get; }
        public Length Y0 { get; }
    }

    /// <summary>Bottom reinforcement and effective depths (actual bar layout; FD-03 E06 §3).</summary>
    public sealed class SlabReinforcement
    {
        public SlabReinforcement(Length dX, Length dY, double asXmm2PerM, double asYmm2PerM)
        {
            DX = dX; DY = dY; AsX = asXmm2PerM; AsY = asYmm2PerM;
        }

        /// <summary>Effective depth of the bars spanning x (resisting x-direction cantilever bending).</summary>
        public Length DX { get; }
        public Length DY { get; }
        /// <summary>Area of bars spanning x, per metre width (mm²/m).</summary>
        public double AsX { get; }
        public double AsY { get; }
    }

    /// <summary>
    /// EV-03 §4 / EV-03-PR C07 (EV-04 package C): data to decide which tension bars may be counted in ρl for one-way shear. Only bars
    /// extending at least l_bd + d beyond the critical section (CES 149 §6.2.2(1), Figure 6.3) are counted. Null l_bd means the anchorage
    /// length is not available (bond parameters or f_ctk,0.05 unresolved): eligibility is then not verified and the result is screening only.
    /// </summary>
    public sealed class ShearSteelAnchorage
    {
        public ShearSteelAnchorage(double? lbdXMm, double? lbdYMm, double endCoverMm, string basis)
        {
            LbdXMm = lbdXMm; LbdYMm = lbdYMm; EndCoverMm = endCoverMm; Basis = basis ?? "";
        }
        /// <summary>Design anchorage length of the bars spanning x (mm), straight, σ_sd = f_yd (conservative), or null if unavailable.</summary>
        public double? LbdXMm { get; }
        public double? LbdYMm { get; }
        /// <summary>Cover at the bar ends (mm): the available straight length is (edge distance − end cover).</summary>
        public double EndCoverMm { get; }
        /// <summary>How l_bd was obtained, or why it is unavailable.</summary>
        public string Basis { get; }

        // ---------------- EV-04C-I01: Method B (actual stress) candidate data. Null/false members make Method B unavailable (fallback A).
        /// <summary>Requested eligibility method. Method B falls back to Method A wherever it is not validated.</summary>
        public ShearEligibilityMethod Method { get; set; } = ShearEligibilityMethod.FullYield;
        public double? FbdGoodMPa { get; set; }
        public double? FydMPa { get; set; }
        public double? FcdMPa { get; set; }
        public double PhiXMm { get; set; }
        public double PhiYMm { get; set; }
        /// <summary>Concrete modulus for the cracked elastic lever arm (GPa): engineer value, else E_cm = 22((f_ck+8)/10)^0.3.</summary>
        public double? ConcreteModulusGPa { get; set; }
        public string ConcreteModulusSource { get; set; } = "";
        /// <summary>
        /// RC12 §9.8.2.2 footing anchorage result for the same reinforcement and combination, keyed "X+", "X−", "Y+", "Y−": true only for a
        /// computed PASS. Computed independently before RC04 (RC12 never reads RC04), so there is no circular dependency.
        /// </summary>
        public IReadOnlyDictionary<string, bool>? Rc12Pass { get; set; }
        /// <summary>Configuration-level reason why Method B is not validated (e.g. seismic combination); null when not restricted.</summary>
        public string? MethodBRestriction { get; set; }
    }

    /// <summary>EV-04C-I01: RC04 tension-steel eligibility method (CES 149 §6.2.2(1), Figure 6.3).</summary>
    public enum ShearEligibilityMethod
    {
        /// <summary>Method A: σ_sd = f_yd (conservative reference and fallback).</summary>
        FullYield,
        /// <summary>Method B (controlled candidate): actual design stress from the shifted moment envelope (a_l = d) plus in-plane tension; B1 and B2 mandatory.</summary>
        ActualStress,
    }

    internal static class Params
    {
        /// <summary>Profile values for a definition, or a blocking reason naming the unresolved parameters.</summary>
        public static bool TryGet(CodeProfile p, IEnumerable<string> ids, out Dictionary<string, double> v, out string? blocked) =>
            TryGet(p, ids, null, out v, out blocked);

        /// <summary>
        /// CR-T1: as <see cref="TryGet(CodeProfile, IEnumerable{string}, out Dictionary{string, double}, out string?)"/>, but a parameter the
        /// profile holds as a table is read from the row selected by <paramref name="keys"/> (exact key only; a missing key, missing row or
        /// pending row is unresolved and named as "P31[key]"). Scalar parameters are unchanged.
        /// </summary>
        public static bool TryGet(CodeProfile p, IEnumerable<string> ids, IReadOnlyDictionary<string, string>? keys, out Dictionary<string, double> v, out string? blocked)
        {
            v = new Dictionary<string, double>();
            var missing = new List<string>();
            foreach (var id in ids)
            {
                if (p.HasTable(id))
                {
                    string? key = keys != null && keys.TryGetValue(id, out var k) ? k : null;
                    var r = p.Resolve(id, key);
                    if (r.Value.HasValue) v[id] = r.Value.Value; else missing.Add(r.Label);
                    continue;
                }
                var val = p.Contains(id) ? p.ValueOf(id) : null;
                if (val.HasValue) v[id] = val.Value; else missing.Add(id);
            }
            blocked = missing.Count > 0 ? $"Code-profile parameter(s) unresolved: {string.Join(", ", missing)} ({p.ProfileId} {p.Version})." : null;
            return missing.Count == 0;
        }

        /// <summary>
        /// Controlled input/geometry validation shared by RC04 and RC06. A non-null message means the
        /// configuration is invalid or unsupported and the check is returned BLOCKED (never an engineering PASS).
        /// </summary>
        public static string? ValidateInputs(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck)
        {
            bool Fin(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
            bool Pos(double v) => Fin(v) && v > 0;
            if (!loads.IsValid || loads.Contact == null || !loads.Contact.IsMathematicallyValid)
                return "Load accounting / contact not valid: " + loads.Detail;
            if (!Pos(col.Cx.Metre) || !Pos(col.Cy.Metre)) return "Column dimensions must be finite and positive.";
            if (!Fin(col.X0.Metre) || !Fin(col.Y0.Metre)) return "Column position must be finite.";
            double L2 = loads.L.Metre / 2, B2 = loads.B.Metre / 2;
            if (Exceeds(Math.Abs(col.X0.Metre) + col.Cx.Metre / 2, L2) || Exceeds(Math.Abs(col.Y0.Metre) + col.Cy.Metre / 2, B2))
                return "Column footprint must lie within the foundation plan.";
            if (!Pos(reo.DX.Millimetre) || !Pos(reo.DY.Millimetre)) return "Effective depths dX and dY must be finite and positive.";
            if (Exceeds(reo.DX.Metre, loads.Thickness.Metre) || Exceeds(reo.DY.Metre, loads.Thickness.Metre))
                return "Effective depth cannot exceed the foundation thickness.";
            if (!Pos(reo.AsX) || !Pos(reo.AsY)) return "Reinforcement areas AsX and AsY must be finite and positive (mm²/m).";
            if (!Pos(fck.Megapascal)) return "Concrete strength fck must be finite and positive.";
            return null;
        }

        /// <summary>a > b beyond the TOL-T01 length floor.</summary>
        private static bool Exceeds(double aM, double bM) =>
            aM > bM && ToleranceRegistry.Compare("TOL-T01", Length.Metres(aM), Length.Metres(bM)).Outcome != ComparisonOutcome.Within;

        public static CheckDefinition Def(string id) =>
            CheckDefinitionRegistry.Controlled.TryGet(id, out var d) ? d : throw new InvalidOperationException($"{id} missing from the controlled registry.");
    }

    /// <summary>
    /// One-way shear without shear reinforcement, screening (CES 149 §6.2.2 Eq. 6.2a/6.2b/6.3N; FD-03 ETD-07/E06 §4).
    /// Critical sections at d from each column face (ETD-05 "generally d from the loaded face"), in both directions,
    /// on full foundation width. Demand: integral of the structural net upward pressure beyond the section
    /// (gross reaction − distributed downward loads; never the geotechnical net pressure). σcp = 0 (no axial force).
    /// EV-04 C: only tension bars extending l_bd + d beyond the section are counted in ρl (Figure 6.3); unknown l_bd → screening only.
    /// </summary>
    public static class OneWayShear
    {
        public const string CheckId = "RC04-ONE-WAY-SHEAR";

        public sealed class Result
        {
            public IReadOnlyList<CalculationRecord> Sections { get; internal set; } = Array.Empty<CalculationRecord>();
            public CalculationRecord? Governing { get; internal set; }
        }

        public static Result Evaluate(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck, CodeProfile profile,
            ShearSteelAnchorage? anchorage = null)
        {
            if (loads == null || col == null || reo == null || profile == null) throw new ArgumentNullException();
            var def = Params.Def(CheckId);
            var res = new Result();
            string? invalid = Params.ValidateInputs(loads, col, reo, fck);
            if (invalid != null)
            {
                var blocked = CheckResult.Evaluate(CheckId, null, null, blockedReason: invalid);
                res.Governing = new CalculationRecord(blocked, loads.LoadCaseId, "n/a", Array.Empty<TraceEntry>());
                res.Sections = new[] { res.Governing };
                return res;
            }
            Params.TryGet(profile, def.RequiredParameterIds, out var p, out var blockedReason);
            double L = loads.L.Metre, B = loads.B.Metre;
            var list = new List<CalculationRecord>();
            foreach (var (dir, side) in new[] { ("X", +1), ("X", -1), ("Y", +1), ("Y", -1) })
            {
                double d = (dir == "X" ? reo.DX : reo.DY).Metre;
                double As = dir == "X" ? reo.AsX : reo.AsY;
                double face = dir == "X" ? col.X0.Metre + side * col.Cx.Metre / 2 : col.Y0.Metre + side * col.Cy.Metre / 2;
                double xs = face + side * d;
                double bw = dir == "X" ? B : L;
                double edge = dir == "X" ? side * L / 2 : side * B / 2;
                double V = 0;
                bool beyond = side > 0 ? xs >= edge : xs <= edge;
                if (!beyond)
                {
                    V = dir == "X"
                        ? (side > 0 ? loads.StructuralUpwardForce(xs, L / 2, -B / 2, B / 2) : loads.StructuralUpwardForce(-L / 2, xs, -B / 2, B / 2))
                        : (side > 0 ? loads.StructuralUpwardForce(-L / 2, L / 2, xs, B / 2) : loads.StructuralUpwardForce(-L / 2, L / 2, -B / 2, xs));
                }
                string loc = $"{dir}{(side > 0 ? "+" : "−")} section at {(dir == "X" ? "x" : "y")} = {xs:R} m (d from column face)";
                var trace = new List<TraceEntry>
                {
                    new TraceEntry("d", d * 1000, "mm", $"effective depth, bars spanning {dir}", "input (actual bar layout)"),
                    new TraceEntry("x_cr", xs, "m", $"face {face:R} {(side > 0 ? "+" : "−")} d", "FD-03 ETD-05"),
                    new TraceEntry("b_w", bw * 1000, "mm", "full foundation width", "FD-03 ETD-07"),
                    new TraceEntry("V_Ed", V, "kN", beyond ? "section beyond the foundation edge: no demand" : "∫ (p_eff + u − w_down) dA beyond section", "FD-03 ETD-05/E06 §2"),
                };
                if (beyond) trace.Add(new TraceEntry("section_inside", 0, "-", "critical section lies at or beyond the foundation edge: no shear plane, result not a PASS", "validation"));
                // EV-04 C / EV-04C-I01: eligible tension steel (Figure 6.3). Method A: bars extend l_bd(f_yd) + d. Method B (candidate):
                // B1 l_avail ≥ l_bd(σ_A) + d and B2 l_avail ≥ l_bd(σ_face), σ from the shifted moment envelope; otherwise A_sl = 0 (v_min branch).
                double? lbd = anchorage == null ? null : (dir == "X" ? anchorage.LbdXMm : anchorage.LbdYMm);
                var openItems = new List<string>();
                string? eligibilityOpen = null;
                double AsEligible = As;
                if (!beyond)
                {
                    double availMm = Math.Abs(edge - xs) * 1000 - (anchorage?.EndCoverMm ?? 0);
                    string key = dir + (side > 0 ? "+" : "−");
                    var mb = anchorage != null && anchorage.Method == ShearEligibilityMethod.ActualStress
                        ? MethodB(loads, dir, side, face, xs, edge, bw, d * 1000, As * bw, availMm, anchorage, key, trace) : null;
                    if (mb != null && mb.Applicable)
                    {
                        if (mb.ExcessiveStress != null) { AsEligible = 0; openItems.Add(mb.ExcessiveStress); }
                        else if (!mb.Eligible) AsEligible = 0;
                        trace.Add(new TraceEntry("A_sl,eligible", AsEligible, "mm²/m", "Method B: " + mb.Decision, "CES 149 §6.2.2(1) Figure 6.3; §8.4.3"));
                    }
                    else if (lbd.HasValue)
                    {
                        if (mb != null) trace.Add(new TraceEntry("method_B", 0, "-", "Method B not applicable: " + mb.Reason + "; Method A (full yield) used as the conservative fallback", "EV-04C-I01"));
                        double need = lbd.Value + d * 1000;
                        bool eligible = availMm >= need - 1e-9;
                        if (mb != null && mb.Reversal) eligible = false;
                        if (!eligible) AsEligible = 0;
                        trace.Add(new TraceEntry("l_bd", lbd.Value, "mm", anchorage!.Basis, "CES 149 §8.4.4"));
                        trace.Add(new TraceEntry("l_avail", availMm, "mm", $"|edge − x_cr| − end cover ({anchorage.EndCoverMm:R} mm)", "EV-03 §4"));
                        trace.Add(new TraceEntry("A_sl,eligible", AsEligible, "mm²/m", mb != null && mb.Reversal
                            ? "moment reversal: the bottom bars are not the tension steel at this section, A_sl = 0"
                            : eligible
                            ? $"Method A: bars extend ≥ l_bd + d = {need:R} mm beyond the section: counted"
                            : $"Method A: bars extend {availMm:R} mm < l_bd + d = {need:R} mm: not counted, A_sl = 0 (v_min branch)", "CES 149 §6.2.2(1) Figure 6.3"));
                    }
                    else
                    {
                        if (mb != null) trace.Add(new TraceEntry("method_B", 0, "-", "Method B not applicable: " + mb.Reason, "EV-04C-I01"));
                        eligibilityOpen = "eligible tension steel beyond the section (l_bd + d, CES 149 Figure 6.3): " + (anchorage?.Basis is string b && b.Length > 0 ? b : "anchorage length not supplied");
                        trace.Add(new TraceEntry("A_sl,eligible", As, "mm²/m", "NOT VERIFIED: " + eligibilityOpen + "; provided A_s used for the computed value only", "EV-03 §4"));
                    }
                    if (eligibilityOpen != null) openItems.Add(eligibilityOpen);
                }
                CheckResult cr;
                if (blockedReason != null)
                    cr = CheckResult.Evaluate(CheckId, Math.Abs(V), null, blockedReason: blockedReason);
                else
                {
                    double gc = p["P03"], crdc = p["P07"] / gc, k1 = p["P08"];
                    double dmm = d * 1000, bmm = bw * 1000;
                    double k = Math.Min(1 + Math.Sqrt(200 / dmm), 2.0);
                    double rho = Math.Min(AsEligible / (1000 * dmm), 0.02);
                    double fckv = fck.Megapascal;
                    double v1 = crdc * k * Math.Pow(100 * rho * fckv, 1.0 / 3.0);
                    double vmin = 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(fckv);
                    double vrd = Math.Max(v1, vmin);
                    double VRd = vrd * bmm * dmm / 1000;
                    trace.AddRange(new[]
                    {
                        new TraceEntry("gamma_c", gc, "-", "code profile P03", "CES 149 Table 2.1N"),
                        new TraceEntry("C_Rd,c", crdc, "-", $"{p["P07"]:R}/γc (P07)", "CES 149 §6.2.2(1) Note"),
                        new TraceEntry("k1", k1, "-", "P08; σcp = 0 so k1·σcp = 0", "CES 149 §6.2.2(1) Note"),
                        new TraceEntry("k", k, "-", $"min(1 + √(200/{dmm:R}), 2)", "CES 149 Eq. 6.2"),
                        new TraceEntry("rho_l", rho, "-", $"min({AsEligible:R}/(1000·{dmm:R}), 0.02) with eligible A_sl", "CES 149 §6.2.2(1)"),
                        new TraceEntry("v_Rd,c,1", v1, "MPa", "C_Rd,c·k·(100·ρl·fck)^(1/3)", "CES 149 Eq. 6.2a"),
                        new TraceEntry("v_min", vmin, "MPa", "0.035·k^1.5·√fck", "CES 149 Eq. 6.3N"),
                        new TraceEntry("V_Rd,c", VRd, "kN", "max(v_Rd,c,1, v_min)·b_w·d", "CES 149 Eq. 6.2a/b"),
                    });
                    // A section beyond the edge has no shear plane inside the foundation: zero demand is reported but the
                    // result is screening-only (NOT VERIFIED) so a non-existent section can never yield PASS.
                    if (!beyond && AsEligible != As)
                    {
                        // Method C (diagnostic only, never used for a result): all provided steel counted
                        double rhoC = Math.Min(As / (1000 * dmm), 0.02);
                        double vC = Math.Max(crdc * k * Math.Pow(100 * rhoC * fckv, 1.0 / 3.0), vmin) * bmm * dmm / 1000;
                        trace.Add(new TraceEntry("V_Rd,c,C(diag)", vC, "kN", "DIAGNOSTIC ONLY (Method C, all provided steel counted); not used", "EV-04C-R01"));
                    }
                    cr = openItems.Count > 0
                        ? CheckResult.ScreeningWithOpenItems(CheckId, Math.Abs(V), VRd, openItems)   // computed FAIL preserved
                        : CheckResult.Evaluate(CheckId, Math.Abs(V), VRd, basis: beyond ? CheckBasis.Screening : CheckBasis.Final);
                    if (cr.Utilization.HasValue) trace.Add(new TraceEntry("U", cr.Utilization.Value.Value, "-", "|V_Ed|/V_Rd,c (unrounded)", "D1"));
                }
                list.Add(new CalculationRecord(cr, loads.LoadCaseId, loc, trace));
            }
            res.Sections = list;
            res.Governing = Govern(list);
            return res;
        }

        private sealed class MethodBResult
        {
            public bool Applicable, Eligible, Reversal;
            public string Reason = "", Decision = "";
            public string? ExcessiveStress;
        }

        /// <summary>
        /// EV-04C-I01 Method B for one RC04 section (CES 149 §6.2.1(7), §6.2.2(1)/(5), §8.4.3–4, §9.2.1.3(2), all verified by the PM).
        /// Shifted moment envelope with a_l = d (no shear reinforcement): at A + d the tension is M(A)/z (B1), at A it is M(face)/z (B2).
        /// In-plane tension from the horizontal base action is added conservatively (friction beyond the cut, uniform over the plan, always
        /// taken as tension). Lever arm z = min(z from the rectangular stress block at M, cracked elastic z) — section equilibrium, not 0.9d.
        /// σ is never capped: σ &gt; f_yd withholds eligibility with an open item. RC12 §9.8.2.2 must PASS for the same bars and combination.
        /// </summary>
        private static MethodBResult MethodB(LoadAccountingResult loads, string dir, int side, double face, double xs, double edge, double bw,
            double dmm, double AsTotal, double availMm, ShearSteelAnchorage a, string key, List<TraceEntry> t)
        {
            var r = new MethodBResult();
            string? why = a.MethodBRestriction;
            if (why == null && (a.FbdGoodMPa == null || a.FydMPa == null || a.FcdMPa == null || a.ConcreteModulusGPa == null)) why = "bond, f_yd, f_cd or concrete modulus unavailable";
            double phi = dir == "X" ? a.PhiXMm : a.PhiYMm;
            if (why == null && !(phi > 0 && phi <= 32)) why = "bar diameter outside 0 < φ ≤ 32 mm";
            if (why == null && loads.Contact?.Status != global::Ksd.Engineering.Contact.ContactStatus.FullContact) why = "partial contact: Method B validated for full contact only";
            if (why == null && !(AsTotal > 0)) why = "no bottom steel";
            double L = loads.L.Metre, B = loads.B.Metre;
            double Mabout(double cut)
            {
                double x0 = Math.Min(cut, edge), x1 = Math.Max(cut, edge);
                return dir == "X" ? side * loads.StructuralUpwardMoment(x0, x1, -B / 2, B / 2, true, cut)
                                  : side * loads.StructuralUpwardMoment(-L / 2, L / 2, x0, x1, false, cut);
            }
            double MA = Mabout(xs), MF = Mabout(face);
            if (MA <= 0 || MF <= 0)
            {
                r.Reversal = true; r.Reason = $"moment reversal (M_A = {MA:R}, M_face = {MF:R} kN·m): the bottom bars are not in tension";
                t.Add(new TraceEntry("M_A", MA, "kN·m", "moment beyond the section about the section (+ sagging)", "EV-04C-I01"));
                return r;
            }
            if (why != null) { r.Reason = why; return r; }
            bool rc12 = a.Rc12Pass != null && a.Rc12Pass.TryGetValue(key, out var ok) && ok;
            if (!rc12) { r.Reason = $"RC12 §9.8.2.2 anchorage for the same bars and combination ({key}) is not a computed PASS"; return r; }
            double fcd = a.FcdMPa!.Value, fyd = a.FydMPa!.Value, fbd = a.FbdGoodMPa!.Value, bmm = bw * 1000;
            double H = Math.Abs(dir == "X" ? loads.EffectiveResultant.F.KN.X : loads.EffectiveResultant.F.KN.Y), span = dir == "X" ? L : B;
            double T(double cut) => H * Math.Abs(edge - cut) / span;   // friction beyond the cut, uniform over the plan, taken as tension
            double alphaE = 200.0 / a.ConcreteModulusGPa!.Value, rhoS = AsTotal / (bmm * dmm);
            double xi = -alphaE * rhoS + Math.Sqrt(Math.Pow(alphaE * rhoS, 2) + 2 * alphaE * rhoS), zEl = dmm * (1 - xi / 3);
            double? Z(double M)
            {
                double disc = dmm * dmm - 2 * M * 1e6 / (fcd * bmm);
                if (!(disc > 0)) return null;
                double lx = dmm - Math.Sqrt(disc);
                return Math.Min(dmm - lx / 2, zEl);
            }
            double? zA = Z(MA), zF = Z(MF);
            t.Add(new TraceEntry("M_A", MA, "kN·m", "moment of the net upward pressure beyond the section, about the section (full width)", "CES 149 §6.2.2(5)"));
            t.Add(new TraceEntry("M_face", MF, "kN·m", "shifted envelope at the section: M(A − a_l), a_l = d (support face)", "CES 149 §6.2.2(5); §9.2.1.3(2)"));
            t.Add(new TraceEntry("z_el", zEl, "mm", $"cracked elastic lever arm d(1 − ξ/3), α_e = 200/{a.ConcreteModulusGPa:R} ({a.ConcreteModulusSource})", "section equilibrium"));
            t.Add(new TraceEntry("z_0.9d", 0.9 * dmm, "mm", "0.9d (comparison only; not assumed conservative)", "EV-04C-I01"));
            if (zA == null || zF == null)
            {
                r.Applicable = true; r.ExcessiveStress = "flexural compression capacity exceeded at the section (no stress-block equilibrium): eligibility withheld";
                r.Decision = r.ExcessiveStress; return r;
            }
            double sA = (MA * 1e6 / zA.Value + T(xs) * 1000) / AsTotal, sF = (MF * 1e6 / zF.Value + T(face) * 1000) / AsTotal;
            t.Add(new TraceEntry("z_A", zA.Value, "mm", "min(stress-block z at M_A, z_el)", "section equilibrium"));
            t.Add(new TraceEntry("z_face", zF.Value, "mm", "min(stress-block z at M_face, z_el)", "section equilibrium"));
            t.Add(new TraceEntry("N_t,A", T(xs), "kN", "in-plane tension from base friction beyond the section (conservative)", "CES 149 §6.2.1(7)"));
            t.Add(new TraceEntry("sigma_A", sA, "MPa", "(M_A/z_A + N_t,A)/A_s (not capped)", "CES 149 §8.4.3"));
            t.Add(new TraceEntry("sigma_face", sF, "MPa", "(M_face/z_face + N_t,face)/A_s (not capped)", "CES 149 §8.4.3"));
            r.Applicable = true;
            if (sA > fyd + 1e-9 || sF > fyd + 1e-9)
            {
                r.ExcessiveStress = $"steel stress exceeds f_yd (σ_face = {sF:R} MPa > {fyd:R} MPa): flexural resistance inadequate, eligibility withheld (no cap)";
                r.Decision = r.ExcessiveStress; return r;
            }
            double Lb(double sig) { double lb = phi / 4 * sig / fbd; return Math.Max(lb, Math.Max(Math.Max(0.3 * lb, 10 * phi), 100)); }
            double l1 = Lb(sA), l2 = Lb(sF);
            bool b1 = availMm >= l1 + dmm - 1e-9, b2 = availMm >= l2 - 1e-9;
            t.Add(new TraceEntry("l_avail", availMm, "mm", "straight length beyond the section − end cover", "EV-03 §4"));
            t.Add(new TraceEntry("l_bd,B1", l1, "mm", "max(l_b,rqd(σ_A), 0.3 l_b,rqd, 10φ, 100); good bond, α = 1", "CES 149 §8.4.3–4"));
            t.Add(new TraceEntry("l_bd,B2", l2, "mm", "max(l_b,rqd(σ_face), 0.3 l_b,rqd, 10φ, 100); good bond, α = 1", "CES 149 §8.4.3–4"));
            t.Add(new TraceEntry("B1", b1 ? 1 : 0, "-", $"l_avail ≥ l_bd,B1 + d = {l1 + dmm:R} mm", "CES 149 Figure 6.3"));
            t.Add(new TraceEntry("B2", b2 ? 1 : 0, "-", $"l_avail ≥ l_bd,B2 = {l2:R} mm", "CES 149 §6.2.2(5)"));
            t.Add(new TraceEntry("RC12", 1, "-", $"§9.8.2.2 anchorage {key}: computed PASS for the same bars and combination", "CES 149 §9.8.2.2"));
            r.Eligible = b1 && b2;
            r.Decision = r.Eligible ? "B1 and B2 satisfied: counted" : $"{(b1 ? "" : "B1 ")}{(b2 ? "" : "B2 ")}not satisfied: A_sl = 0 (v_min branch)";
            return r;
        }

        internal static CalculationRecord Govern(IReadOnlyList<CalculationRecord> list) =>
            list.OrderBy(r => Rank(r.Result.Status)).ThenByDescending(r => r.Result.Utilization?.Value ?? -1).First();

        private static int Rank(CheckStatus s) => s == CheckStatus.Blocked ? 0 : s == CheckStatus.Fail ? 1 : s == CheckStatus.NotVerified ? 2 : 3;
    }

    /// <summary>
    /// Concentric footing punching without shear reinforcement, screening (CES 149 §6.4.4(2) Eq. 6.48–6.50;
    /// FD-03 E05 §2–3, ETD-08). Interior rectangular loaded area at the base centroid; rounded control perimeters
    /// u(a) = 2(cx+cy) + 2πa for 0 &lt; a ≤ 2d; relief ΔV(a) = ∫ structural net upward pressure over A(a);
    /// v_Ed = (V_Ed − ΔV)/(u·d); v_Rd = max(C_Rd,c·k·(100ρ fck)^1/3, v_min)·2d/a with ρ = √(ρx·ρy) ≤ 0.02 and
    /// d = (dx+dy)/2. The governing perimeter is found by a dense grid plus golden-section refinement (TOL-T09 target).
    /// OUT OF SCOPE (returned BLOCKED): eccentric loading (non-zero moments), loaded area off the centroid,
    /// perimeters reaching a free edge, overlapping perimeters, punching reinforcement.
    /// The loaded-face check (Eq. 6.53) is reported separately: v_Rd,max = P10·ν·f_cd (DR-01), BLOCKED while P10/P41/P42 are unresolved.
    /// </summary>
    public static class ConcentricPunching
    {
        public const string CheckId = "RC06-PUNCHING-FOOTING";
        public const string FaceCheckId = "RC07-PUNCHING-FACE";
        public const int GridPoints = 4000;

        public sealed class Result
        {
            public CalculationRecord Punching { get; internal set; } = null!;
            public CalculationRecord Face { get; internal set; } = null!;
            /// <summary>Utilization at sampled perimeters (a in m): a = d/4, d/2, d, 3d/2, 2d and the governing a.</summary>
            public IReadOnlyList<(double A, double U)> Samples { get; internal set; } = Array.Empty<(double, double)>();
        }

        public static Result Evaluate(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck, CodeProfile profile)
        {
            if (loads == null || col == null || reo == null || profile == null) throw new ArgumentNullException();
            var res = new Result();
            string lc = loads.LoadCaseId;
            CalculationRecord Blocked(string id, string why) =>
                new CalculationRecord(CheckResult.Evaluate(id, null, null, blockedReason: why), lc, "n/a", Array.Empty<TraceEntry>());

            string? scope = ScopeBlock(loads, col, reo, fck);
            if (scope != null)
            {
                res.Punching = Blocked(CheckId, scope);
                res.Face = Blocked(FaceCheckId, scope);
                return res;
            }

            double cx = col.Cx.Metre, cy = col.Cy.Metre, d = (reo.DX.Metre + reo.DY.Metre) / 2, dmm = d * 1000;
            // Punching load basis: column force at the top of the slab, net of any weights the imported action already
            // includes (LoadAccountingResult.ColumnLoadKN). Relief below uses the same distributed loads, so each
            // distributed load enters exactly once (whole-plan relief = ColumnLoadKN).
            double N = loads.ColumnLoadKN;
            double Nimp = loads.Contributions.First(c => c.Name == "Structural action (vertical)").DesignKN;
            double pEff = loads.Contact!.CoefA;
            double stemA = loads.Stem == null ? 0 : loads.Stem.Cx.Metre * loads.Stem.Cy.Metre;
            double uniformUp = pEff + loads.BaseWaterPressure - loads.SlabDownwardPressure;
            double wOut = loads.BackfillDownwardPressure + loads.SurchargeDownwardPressure;
            double Ar(double a) => cx * cy + 2 * (cx + cy) * a + Math.PI * a * a;
            double Up(double a) => 2 * (cx + cy) + 2 * Math.PI * a;
            double Relief(double a) => uniformUp * Ar(a) - wOut * (Ar(a) - stemA);

            if (!(N > 0))
            {
                string why = $"Column force at the top of the foundation is not compressive (N = {N:R} kN): concentric punching screening not applicable; uplift/tension punching is out of scope.";
                res.Punching = Blocked(CheckId, why);
                res.Face = Blocked(FaceCheckId, why);
                return res;
            }

            // ---------- face (Eq. 6.53): demand reported; resistance BLOCKED (PD-1)
            double u0 = 2 * (cx + cy);
            double vEd0 = N / (u0 * d) / 1000;
            var faceTrace = new List<TraceEntry>
            {
                new TraceEntry("u0", u0, "m", "2(cx + cy) (interior loaded area)", "CES 149 §6.4.5(3)"),
                new TraceEntry("v_Ed,0", vEd0, "MPa", "V_Ed/(u0·d), β = 1 (concentric), no relief", "CES 149 Eq. 6.53"),
            };
            // DR-01 (owner approved): v_Rd,max = P10·ν·f_cd, ν = P41·(1 − f_ck/P42), f_cd = α_cc f_ck/γ_c. BLOCKED while any is unresolved.
            if (Params.TryGet(profile, Params.Def(FaceCheckId).RequiredParameterIds, out var fp, out var faceBlocked))
            {
                double fckF = fck.Megapascal, nu = fp["P41"] * (1 - fckF / fp["P42"]), fcd = fp["P01"] * fckF / fp["P03"], vmax = fp["P10"] * nu * fcd;
                faceTrace.Add(new TraceEntry("nu", nu, "-", "P41·(1 − f_ck/P42)", "CES 149 Eq. 6.6N (P41, P42)"));
                faceTrace.Add(new TraceEntry("f_cd", fcd, "MPa", "α_cc·f_ck/γ_c (P01, P03)", "CES 149 §3.1.6"));
                faceTrace.Add(new TraceEntry("v_Rd,max", vmax, "MPa", "P10·ν·f_cd (DR-01)", "CES 149 §6.4.5(3)"));
                res.Face = new CalculationRecord(CheckResult.Evaluate(FaceCheckId, vEd0, vmax), lc, "loaded face (u0)", faceTrace);
            }
            else
                res.Face = new CalculationRecord(CheckResult.Evaluate(FaceCheckId, vEd0, null,
                    blockedReason: faceBlocked + " Face-crushing acceptance BLOCKED (DR-01 coefficient P10 and ν parameters P41/P42 pending)."),
                    lc, "loaded face (u0)", faceTrace);

            // ---------- control perimeters 0 < a ≤ 2d
            var def = Params.Def(CheckId);
            if (!Params.TryGet(profile, def.RequiredParameterIds, out var p, out var blocked))
            {
                res.Punching = Blocked(CheckId, blocked!);
                return res;
            }
            double gc = p["P03"], crdc = p["P09a"] / gc;
            double rhoX = reo.AsX / (1000 * reo.DX.Millimetre), rhoY = reo.AsY / (1000 * reo.DY.Millimetre);
            double rho = Math.Min(Math.Sqrt(rhoX * rhoY), 0.02);
            double k = Math.Min(1 + Math.Sqrt(200 / dmm), 2.0);
            double fckv = fck.Megapascal;
            double base1 = crdc * k * Math.Pow(100 * rho * fckv, 1.0 / 3.0);
            double vmin = 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(fckv);
            double vBase = Math.Max(base1, vmin);

            double VEdRed(double a) => N - Relief(a);
            double vEd(double a) => VEdRed(a) / (Up(a) * d) / 1000;
            double vRd(double a) => vBase * 2 * d / a;
            double U(double a) => vEd(a) / vRd(a);

            double aMax = 2 * d, best = aMax / GridPoints, bestU = double.NegativeInfinity;
            for (int i = 1; i <= GridPoints; i++)
            {
                double a = aMax * i / GridPoints, ui = U(a);
                if (ui > bestU) { bestU = ui; best = a; }
            }
            double lo = Math.Max(aMax / GridPoints * 1e-6, best - aMax / GridPoints), hi = Math.Min(aMax, best + aMax / GridPoints);
            double g = (Math.Sqrt(5) - 1) / 2;
            for (int it = 0; it < 200; it++)
            {
                double x1 = hi - g * (hi - lo), x2 = lo + g * (hi - lo);
                if (U(x1) > U(x2)) hi = x2; else lo = x1;
            }
            double aStar = (lo + hi) / 2;
            if (U(best) > U(aStar)) aStar = best;   // grid endpoint maximum (e.g. at a = 2d)

            res.Samples = new[] { d / 4, d / 2, d, 1.5 * d, 2 * d, aStar }.Select(a => (a, U(a))).ToArray();
            var trace = new List<TraceEntry>
            {
                new TraceEntry("N_imported", Nimp, "kN", "imported vertical structural action", "imported combination"),
                new TraceEntry("V_Ed", N, "kN", "column force = N_imported − included design weights (foundation, backfill, surcharge)", "FD-03 ETD-02 (no double counting)"),
                new TraceEntry("M_x,int", InterfaceAction(loads, col).M.KNm.X, "kN·m", "column moment at the column–slab interface (slab top), r × F from the imported action; within TOL-T01 of 0 for concentric scope", "CES 149 §6.4.3(3); R1 audit CI-1"),
                new TraceEntry("M_y,int", InterfaceAction(loads, col).M.KNm.Y, "kN·m", "column moment at the column–slab interface (slab top)", "CES 149 §6.4.3(3); R1 audit CI-1"),
                new TraceEntry("H_int", Math.Sqrt(Math.Pow(InterfaceAction(loads, col).F.KN.X, 2) + Math.Pow(InterfaceAction(loads, col).F.KN.Y, 2)), "kN", "horizontal force at the interface; within TOL-T01 of 0 for concentric scope", "R1 audit CI-1"),
                new TraceEntry("d", dmm, "mm", $"(dx + dy)/2 = ({reo.DX.Millimetre:R} + {reo.DY.Millimetre:R})/2", "CES 149 §6.4.2 / Eq. 6.38"),
                new TraceEntry("rho_x", rhoX, "-", $"{reo.AsX:R}/(1000·{reo.DX.Millimetre:R})", "uniform bottom bars (width averaging c + 3d each side is uniform)"),
                new TraceEntry("rho_y", rhoY, "-", $"{reo.AsY:R}/(1000·{reo.DY.Millimetre:R})", "CES 149 §6.4.4(1)"),
                new TraceEntry("rho_l", rho, "-", "min(√(ρx·ρy), 0.02)", "CES 149 §6.4.4(1)"),
                new TraceEntry("k", k, "-", $"min(1 + √(200/{dmm:R}), 2)", "CES 149 §6.4.4(1)"),
                new TraceEntry("C_Rd,c", crdc, "-", $"{p["P09a"]:R}/γc (P09a, P03)", "CES 149 §6.4.4(1) Note"),
                new TraceEntry("v_Rd,c,base", base1, "MPa", "C_Rd,c·k·(100·ρl·fck)^(1/3)", "CES 149 Eq. 6.50"),
                new TraceEntry("v_min", vmin, "MPa", "0.035·k^1.5·√fck", "CES 149 Eq. 6.3N"),
                new TraceEntry("q_struct", uniformUp - wOut, "kPa", "structural net upward pressure outside the stem (p_eff + u − w_down)", "FD-03 E05 §2"),
                new TraceEntry("a*", aStar, "m", $"governing offset, grid {GridPoints} + golden refinement over (0, 2d]", "FD-03 E05 §7"),
                new TraceEntry("u(a*)", Up(aStar), "m", "2(cx + cy) + 2πa", "CES 149 §6.4.2"),
                new TraceEntry("A(a*)", Ar(aStar), "m²", "cx·cy + 2(cx + cy)a + πa²", "FD-03 E05 §2"),
                new TraceEntry("dV_Ed(a*)", Relief(aStar), "kN", "∫ structural net upward pressure over A(a*)", "CES 149 Eq. 6.48"),
                new TraceEntry("V_Ed,red(a*)", VEdRed(aStar), "kN", "V_Ed − ΔV_Ed", "CES 149 Eq. 6.48"),
                new TraceEntry("v_Ed(a*)", vEd(aStar), "MPa", "V_Ed,red/(u·d)", "CES 149 Eq. 6.49"),
                new TraceEntry("v_Rd(a*)", vRd(aStar), "MPa", "max(v_Rd,c,base, v_min)·2d/a", "CES 149 Eq. 6.50"),
            };
            var cr = CheckResult.Evaluate(CheckId, Math.Max(0, vEd(aStar)), vRd(aStar));
            if (cr.Utilization.HasValue) trace.Add(new TraceEntry("U", cr.Utilization.Value.Value, "-", "v_Ed/v_Rd at a* (unrounded)", "D1"));
            res.Punching = new CalculationRecord(cr, lc, $"control perimeter a = {aStar:R} m from loaded face", trace);
            return res;
        }

        /// <summary>Utilization at one perimeter offset a (m), for fixture checks such as V08.</summary>
        public static double UtilizationAt(double aM, double cx, double cy, double dM, double rho, double fckMPa, double nKN, double qStruct, double gammaC, double cRdcNumerator)
        {
            foreach (var (v, n) in new[] { (cx, nameof(cx)), (cy, nameof(cy)), (dM, nameof(dM)), (rho, nameof(rho)), (fckMPa, nameof(fckMPa)),
                                           (nKN, nameof(nKN)), (gammaC, nameof(gammaC)), (cRdcNumerator, nameof(cRdcNumerator)) })
                if (double.IsNaN(v) || double.IsInfinity(v) || v <= 0)
                    throw new ArgumentOutOfRangeException(n, v, "Must be finite and positive (a non-compressive column force is out of scope).");
            if (double.IsNaN(qStruct) || double.IsInfinity(qStruct)) throw new ArgumentOutOfRangeException(nameof(qStruct), qStruct, "Must be finite.");
            if (double.IsNaN(aM) || !(aM > 0) || aM > 2 * dM) throw new ArgumentOutOfRangeException(nameof(aM), aM, "Control perimeter offset must satisfy 0 < a ≤ 2d.");
            double dmm = dM * 1000, k = Math.Min(1 + Math.Sqrt(200 / dmm), 2.0);
            double vBase = Math.Max(cRdcNumerator / gammaC * k * Math.Pow(100 * Math.Min(rho, 0.02) * fckMPa, 1.0 / 3.0), 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(fckMPa));
            double A = cx * cy + 2 * (cx + cy) * aM + Math.PI * aM * aM, u = 2 * (cx + cy) + 2 * Math.PI * aM;
            double vEd = (nKN - qStruct * A) / (u * dM) / 1000;
            return vEd / (vBase * 2 * dM / aM);
        }

        /// <summary>R1 audit CI-1: the imported structural action transferred (r × F) to the column centroid at the slab top.</summary>
        public static PointAction InterfaceAction(LoadAccountingResult loads, ColumnFootprint col) =>
            LoadTransfer.TransferTo(loads.StructuralAction, new Point3(col.X0.Metre, col.Y0.Metre, loads.Thickness.Metre));

        private static string? ScopeBlock(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck)
        {
            string? invalid = Params.ValidateInputs(loads, col, reo, fck);
            if (invalid != null) return invalid;
            bool Zero(Moment m) => ToleranceRegistry.Compare("TOL-T01", m, Moment.KilonewtonMetres(0)).Outcome == ComparisonOutcome.Within;
            bool ZeroLen(Length l) => ToleranceRegistry.Compare("TOL-T01", l, Length.Metres(0)).Outcome == ComparisonOutcome.Within;
            if (!Zero(loads.ContactInput!.Qx) || !Zero(loads.ContactInput.Qy))
                return "Eccentric loading (non-zero first moments at the base): eccentric punching (Eq. 6.51) is outside this concentric screening.";
            // R1 audit CI-1 (AUD-R1-001): decide "concentric" from the action at the column–slab interface (column centroid, slab top).
            // A column moment can be cancelled at the base by H·h (zero base first moments) while the slab still receives it.
            var ia = InterfaceAction(loads, col);
            bool ZeroF(double kn) => ToleranceRegistry.Compare("TOL-T01", Force.Kilonewtons(kn), Force.Kilonewtons(0)).Outcome == ComparisonOutcome.Within;
            double mx = ia.M.KNm.X, my = ia.M.KNm.Y, hx = ia.F.KN.X, hy = ia.F.KN.Y;
            if (!Zero(Moment.KilonewtonMetres(mx)) || !Zero(Moment.KilonewtonMetres(my)))
                return $"Eccentric loading at the column–slab interface (M_x = {mx:R} kN·m, M_y = {my:R} kN·m at the slab top): moment transfer to the slab " +
                       "requires eccentric punching (CES 149 Eq. 6.51), which is BLOCKED pending gate 4; outside this concentric screening (R1 audit CI-1).";
            if (!ZeroF(hx) || !ZeroF(hy))
                return $"Horizontal force at the column–slab interface (H_x = {hx:R} kN, H_y = {hy:R} kN) produces a moment H·(t/2) = " +
                       $"{Math.Sqrt(hx * hx + hy * hy) * loads.Thickness.Metre / 2:R} kN·m about the slab mid-depth: eccentric punching (CES 149 Eq. 6.51) is " +
                       "BLOCKED pending gate 4; outside this concentric screening (R1 audit CI-1).";
            if (!ZeroLen(col.X0) || !ZeroLen(col.Y0))
                return "Loaded area is not at the base centroid: outside concentric screening.";
            double d = (reo.DX.Metre + reo.DY.Metre) / 2;
            if (col.Cx.Metre / 2 + 2 * d > loads.L.Metre / 2 || col.Cy.Metre / 2 + 2 * d > loads.B.Metre / 2)
                return "Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope).";
            if (loads.Stem != null && (loads.Stem.Cx.Metre > col.Cx.Metre || loads.Stem.Cy.Metre > col.Cy.Metre
                || !ZeroLen(loads.Stem.X0) || !ZeroLen(loads.Stem.Y0)))
                return "Stem footprint must be centred and within the loaded area for this screening.";
            return null;
        }
    }
}
