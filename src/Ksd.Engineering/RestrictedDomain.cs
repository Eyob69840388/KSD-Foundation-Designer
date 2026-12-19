using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Pipeline
{
    /// <summary>Basis of the foundation actions in seismic combinations (PD-4; R1 domain restriction).</summary>
    public enum SeismicActionBasis
    {
        /// <summary>Not declared: KSD does not derive capacity-design actions, so seismic RC checks are BLOCKED.</summary>
        NotDeclared,
        /// <summary>Imported actions already derived by capacity design (CES 160-5 / EN 1998-5 §5.3.1), with provenance.</summary>
        CapacityDesignDerived,
        /// <summary>Imported actions from an elastic (non-dissipative) analysis that the engineer declares governing, with provenance.</summary>
        ElasticNonDissipative,
    }

    /// <summary>Column/wall–footing construction-joint data for RC09 (CES 149 §6.2.5).</summary>
    public sealed class InterfaceShearInput
    {
        /// <summary>Roughness category (very smooth, smooth, rough, indented) with provenance; c and μ (P31/P32) are for this category.</summary>
        public string? RoughnessCategory { get; set; }
        public string? RoughnessProvenance { get; set; }
        /// <summary>Area of reinforcement crossing the interface (starters), mm². Null → 0 (no dowel contribution).</summary>
        public double? CrossingSteelAreaMm2 { get; set; }
    }

    /// <summary>Engineer declaration of localized loading along an F02 wall (Batch 07 PM finding: applicability is not decided by length alone).</summary>
    public enum WallLocalizedLoading { NotDeclared, NoneDeclared, Present }

    /// <summary>Basis of the settlement value used by GT03 (Batch 07 PM finding: declared and calculated values are distinguished).</summary>
    public enum SettlementBasis { NotDeclared, EngineerDeclared, CalculatedExternally }

    /// <summary>Geometry-dependent applicability (B11).</summary>
    public static class Applicability
    {
        public const string SeismicRestriction =
            "R1 domain restriction (PD-4): KSD does not derive seismic capacity-design foundation actions. Declare the seismic action basis " +
            "(capacity-design derived or elastic non-dissipative) with provenance; until then seismic structural checks are BLOCKED.";

        public sealed class PunchingDecision
        {
            internal PunchingDecision(bool evaluate, string? na, string? blocked, IReadOnlyList<TraceEntry> trace, string? notVerified = null)
            {
                Evaluate = evaluate; NotApplicableReason = na; BlockedReason = blocked; Trace = trace; NotVerifiedReason = notVerified;
            }

            /// <summary>Missing engineer declaration: the check is NOT VERIFIED (open item), never silently NOT APPLICABLE.</summary>
            public string? NotVerifiedReason { get; }

            public bool Evaluate { get; }
            public string? NotApplicableReason { get; }
            public string? BlockedReason { get; }
            public IReadOnlyList<TraceEntry> Trace { get; }
        }

        /// <summary>
        /// RC06/RC07 applicability. F01: evaluate. F02 (B11, no blanket exemption): wall along its longer plan dimension; end margin
        /// m = min distance from a wall end to the footing edge along the wall. m ≤ 0 (wall runs the full length): NOT APPLICABLE, transverse
        /// one-way shear (RC04) governs; m ≥ 2d: evaluated with the closed perimeter around the wall; 0 &lt; m &lt; 2d: BLOCKED (wall-end
        /// punching geometry unsupported in R1).
        /// </summary>
        public static PunchingDecision Punching(FoundationType type, ColumnFootprint wall, Length L, Length B, ReinforcementLayout actual,
            WallLocalizedLoading localized = WallLocalizedLoading.NotDeclared, string? localizedJustification = null)
        {
            if (type == FoundationType.F01) return new PunchingDecision(true, null, null, Array.Empty<TraceEntry>());
            bool alongX = wall.Cx.Metre >= wall.Cy.Metre;
            double half = (alongX ? L : B).Metre / 2, c0 = (alongX ? wall.X0 : wall.Y0).Metre, lw = (alongX ? wall.Cx : wall.Cy).Metre;
            double m = Math.Min(half - (c0 + lw / 2), (c0 - lw / 2) + half) * 1000;
            double h = actual.Thickness.Millimetre;
            double d = (actual.Bottom.EffectiveDepthMm(LayerDirection.X, h) + actual.Bottom.EffectiveDepthMm(LayerDirection.Y, h)) / 2;
            var t = new List<TraceEntry>
            {
                new TraceEntry("wall_direction", alongX ? 0 : 1, "-", alongX ? "wall along X (longer plan dimension)" : "wall along Y", "B11"),
                new TraceEntry("m_end", m, "mm", "minimum wall-end margin to the footing edge along the wall", "B11"),
                new TraceEntry("d_avg", d, "mm", "mean effective depth", "CES 149 §6.4.2"),
            };
            t.Add(new TraceEntry("localized_loading", (int)localized, "-", localized + (string.IsNullOrWhiteSpace(localizedJustification) ? "" : ": " + localizedJustification), "B11 / Batch 07 PM finding"));
            bool justified = localized == WallLocalizedLoading.NoneDeclared && !string.IsNullOrWhiteSpace(localizedJustification);
            if (localized == WallLocalizedLoading.Present)
                return new PunchingDecision(false, null,
                    "F02 with declared localized loading (concentrated loads, embedded columns, openings or wall-end load concentrations): local punching on a truncated or partial perimeter is not supported in R1 (B11).", t);
            if (m <= 0.5)
                return justified
                    ? new PunchingDecision(false, "F02: the wall runs the full footing length with no localized loading (engineer declaration: " + localizedJustification
                        + "), so no closed control perimeter exists; transverse one-way shear (RC04) governs (B11 geometry rule).", null, t)
                    : new PunchingDecision(false, null, null, t,
                        "F02 full-length wall: punching is not applicable only when the engineer declares, with justification, that there is no localized loading or wall-end load concentration (B11).");
            if (m >= 2 * d) return new PunchingDecision(true, null, null, t);
            return new PunchingDecision(false, null,
                $"F02 wall-end margin {m:0} mm is between 0 and 2d = {2 * d:0} mm: wall-end punching geometry is not supported in R1 (B11).", t);
        }
    }

    /// <summary>N split into its declared permanent part and the rest (AUD-R1-020), with the findings AUD-R1-025 asks for.</summary>
    public sealed class PermanentSplit
    {
        public const string NegativeVariablePart = "WARNING: N_var < 0. The combination holds variable uplift, or G_k or γ_G is wrong. An error in G_k has no safe direction (AUD-R1-025): check both against the model";
        public const string FactorNotChecked = "γ_G is the factor confirmed by the engineer; it is not checked against the load combination in the model. If the actual factor is below 1 and lower than entered, N_min is overstated (AUD-R1-025)";
        internal PermanentSplit(double n, double gk, double gammaG, double nMin, string source) { NCombKN = n; GkKN = gk; GammaG = gammaG; NMinKN = nMin; Source = source; }
        public double NCombKN { get; }
        public double GkKN { get; }
        public double GammaG { get; }
        public double NVarKN => NCombKN - GammaG * GkKN;
        public double NMinKN { get; }
        public string Source { get; }
        public IReadOnlyList<string> Findings => NVarKN < 0 ? new[] { NegativeVariablePart, FactorNotChecked } : new[] { FactorNotChecked };
    }

    /// <summary>GT03 and RC09 within the explicitly restricted R1 domain.</summary>
    public static class RestrictedDomain
    {
        public const string SettlementCheckId = "GT03-SETTLEMENT";
        public const string InterfaceShearCheckId = "RC09-INTERFACE-SHEAR";

        /// <summary>
        /// GT03 R1 domain: KSD does not compute settlement. The geotechnical engineer's settlement estimate and limit, each with provenance,
        /// are compared on the screening basis (U ≤ 1 is NOT VERIFIED, U &gt; 1 is FAIL). Missing data: NOT VERIFIED.
        /// </summary>
        public static CalculationRecord Settlement(GeotechnicalInput g, string slsCase)
        {
            string loc = g.SettlementBasis == SettlementBasis.CalculatedExternally ? "foundation (externally calculated settlement)" : "foundation (engineer-declared settlement)";
            var missing = new List<string>();
            if (g.SettlementBasis == SettlementBasis.NotDeclared) missing.Add("settlement basis (engineer-declared estimate or calculated externally)");
            if (!(g.DeclaredSettlementMm >= 0) || string.IsNullOrWhiteSpace(g.SettlementProvenance)) missing.Add("settlement estimate with provenance (geotechnical engineer; KSD does not compute settlement in R1)");
            if (!(g.AllowableSettlementMm > 0) || string.IsNullOrWhiteSpace(g.AllowableSettlementSource)) missing.Add("allowable settlement with source");
            if (missing.Count > 0)
                return new CalculationRecord(CheckResult.Evaluate(SettlementCheckId, null, null, CheckBasis.Screening, missingInputs: missing), slsCase, loc, Array.Empty<TraceEntry>());
            var t = new List<TraceEntry>
            {
                new TraceEntry("s", g.DeclaredSettlementMm!.Value, "mm", (g.SettlementBasis == SettlementBasis.CalculatedExternally
                    ? "settlement calculated externally (not by KSD): " : "engineer-declared settlement estimate: ") + g.SettlementProvenance, "R1 GT03 domain"),
                new TraceEntry("settlement_basis", (int)g.SettlementBasis, "-", g.SettlementBasis.ToString(), "Batch 07 PM finding"),
                new TraceEntry("s_allow", g.AllowableSettlementMm!.Value, "mm", g.AllowableSettlementSource!, "CES 158 §6.6 (limit from the project)"),
            };
            return new CalculationRecord(CheckResult.ScreeningWithOpenItems(SettlementCheckId, g.DeclaredSettlementMm.Value, g.AllowableSettlementMm.Value,
                new[] { "settlement computed outside KSD (R1 restricted domain)" }), slsCase, loc, t);
        }

        /// <summary>Compression-only stress state of the support–footing joint under N (kN) and the interface moments; shared by RC09 and RC10 (AUD-R1-002, AUD-R1-022).</summary>
        internal static Contact.ContactResult JointStress(PointAction interfaceAction, ColumnFootprint col, double n) =>
            Contact.RigidContactSolver.Solve(Contact.RectangularContactInput.FromResultantAtBaseCentroid(col.Cx, col.Cy,
                new PointAction(interfaceAction.At, new ForceVector(0, 0, -n), interfaceAction.M, "interface")));

        internal static bool HasMoment(PointAction a) => new[] { a.M.KNm.X, a.M.KNm.Y }.Any(m =>
            Ksd.Domain.Tolerances.ToleranceRegistry.Compare("TOL-T01", Moment.KilonewtonMetres(m), Moment.KilonewtonMetres(0)).Outcome != Ksd.Domain.Tolerances.ComparisonOutcome.Within);

        /// <summary>AUD-R1-020: the permanent part of the column force is declared with its source.</summary>
        internal static bool PermanentPartDeclared(LoadAccountingResult loads) => loads.ColumnPermanentCharacteristicKN.HasValue && !string.IsNullOrWhiteSpace(loads.ColumnPermanentProvenance);

        /// <summary>AUD-R1-020: min(1, γ_G)·G_k + min(0, N − γ_G·G_k), never above N. Call only when <see cref="PermanentPartDeclared"/>.</summary>
        internal static double MinimumNormalForce(LoadAccountingResult loads)
        {
            double gk = loads.ColumnPermanentCharacteristicKN!.Value, gG = loads.PermanentFactor, n = ForceWithoutAddedStem(loads);
            return Math.Min(n, Math.Min(1.0, gG) * gk + Math.Min(0, n - gG * gk));
        }

        /// <summary>CI-10: a stem weight added by KSD is permanent but not part of G_k, so it must not hide variable uplift in N_var. It is left out (conservative).</summary>
        internal static double ForceWithoutAddedStem(LoadAccountingResult loads) =>
            loads.ColumnLoadKN - loads.Contributions.Where(c => c.AddedToResultant && c.Name == FoundationLoadAccounting.StemWeightName).Sum(c => c.DesignKN);

        /// <summary>
        /// RC09 R1 domain: horizontal shear transfer across the support–footing construction joint, α = 90° crossing steel.
        /// v_Edi = H/A_i; v_Rdi = c·f_ctd + μ·σ_n + ρ·f_yd·μ with σ_n = N/A_i ≤ 0.6 f_cd; c, μ = P31, P32 for the declared roughness.
        /// The upper limit 0.5·ν·f_cd uses ν = P41·(1 − f_ck/P42) (Batch 07 PM finding); with all parameters resolved the final basis is used.
        /// Tension across the joint (N ≤ 0) is outside the R1 domain (BLOCKED).
        /// R1 audit CI-2 (AUD-R1-002): the joint stress is solved from N and the interface moments M_x, M_y (compression only, biaxial).
        /// Compressed throughout: unchanged (A_i, c, σ_n = N/A_i). Partly in tension (resultant inside the joint): c = 0 and the
        /// compressed area A_comp carries H and N (σ_n = N/A_comp, v_Edi = H/A_comp). Resultant on or outside the joint: BLOCKED
        /// (starter-bar tension and anchorage not verified in R1). Declared starter steel is not counted (anchorage not verified).
        /// AUD-R1-020: σ_n comes from the MINIMUM normal force acting with the shear, not the combination's factored N. Permanent part G_k known
        /// (with provenance): N_min = min(1, γ_G)·G_k + min(0, N − γ_G·G_k), i.e. no variable compression but any variable tension; N_min
        /// replaces N in the joint solution, with the combination's moments unreduced. Not known (AUD-R1-024): with an interface
        /// moment the joint state is not known and the check is BLOCKED; without a moment only c·f_ctd is counted and the result is NOT VERIFIED (PO decision P2), never PASS.
        /// </summary>
        /// <summary>AUD-R1-020/025: the split of the column force for one combination; null when G_k or its source is not declared.</summary>
        public static PermanentSplit? SplitOf(LoadAccountingResult loads)
        {
            if (!loads.IsValid || !PermanentPartDeclared(loads)) return null;
            return new PermanentSplit(ForceWithoutAddedStem(loads), loads.ColumnPermanentCharacteristicKN!.Value, loads.PermanentFactor, MinimumNormalForce(loads), loads.ColumnPermanentProvenance!);
        }

        public static CalculationRecord InterfaceShear(LoadAccountingResult loads, PointAction action, ColumnFootprint col, Stress fck,
            DetailingInput det, InterfaceShearInput ii, CodeProfile profile)
        {
            string lc = loads.LoadCaseId, loc = "support–footing interface";
            CalculationRecord Blocked(string why, IEnumerable<TraceEntry>? t = null) =>
                new CalculationRecord(CheckResult.Evaluate(InterfaceShearCheckId, null, null, blockedReason: why), lc, loc, t ?? Array.Empty<TraceEntry>());
            if (!loads.IsValid) return Blocked("Load accounting not valid: " + loads.Detail);
            double ai = col.Cx.Metre * col.Cy.Metre * 1e6, H = Math.Sqrt(action.F.KN.X * action.F.KN.X + action.F.KN.Y * action.F.KN.Y), N = ForceWithoutAddedStem(loads);
            double vEdi = H * 1000 / ai;
            var t = new List<TraceEntry>
            {
                new TraceEntry("H", H, "kN", "horizontal resultant of the support action", "imported combination"),
                new TraceEntry("A_i", ai, "mm²", "interface (support footprint) area", "geometry"),
                new TraceEntry("v_Edi", vEdi, "MPa", "H/A_i", "CES 149 §6.2.5(1)"),
            };
            if (!(N > 0)) return Blocked("Tension or no compression across the interface: outside the R1 RC09 domain.", t);
            // AUD-R1-020: minimum normal force that acts simultaneously with the shear (CES 149 §6.2.5(1))
            const string minN = "CES 149 §6.2.5(1); AUD-R1-020";
            bool nMinKnown = loads.ColumnPermanentCharacteristicKN.HasValue && !string.IsNullOrWhiteSpace(loads.ColumnPermanentProvenance);
            t.Add(new TraceEntry("N_comb", N, "kN", "column force of the combination (factored; not used for σ_n)", "imported combination"));
            if (nMinKnown)
            {
                double gk = loads.ColumnPermanentCharacteristicKN!.Value, gG = loads.PermanentFactor, varN = N - gG * gk;
                double nMin = Math.Min(N, Math.Min(1.0, gG) * gk + Math.Min(0, varN));
                t.Add(new TraceEntry("G_k", gk, "kN", "characteristic permanent part of the column force: " + loads.ColumnPermanentProvenance, "AUD-R1-020 input"));
                t.Add(new TraceEntry("N_var", varN, "kN", $"variable part = N_comb − γ_G·G_k (γ_G = {gG:R}); compression is ignored, tension is kept" + (varN < 0 ? ". " + PermanentSplit.NegativeVariablePart : ""), minN));
                t.Add(new TraceEntry("N_min", nMin, "kN", "min(1, γ_G)·G_k + min(0, N_var): minimum normal force acting with the shear", minN));
                if (!(nMin > 0)) return Blocked($"Minimum normal force acting with the shear is not compressive (N_min = {nMin:R} kN): tension across the interface is outside the R1 RC09 domain (AUD-R1-020).", t);
                N = nMin;
            }
            else
                t.Add(new TraceEntry("N_min", 0, "kN", (loads.ColumnPermanentCharacteristicKN.HasValue
                    ? "permanent part of the column force supplied without provenance, so not used"
                    : "permanent/variable split of the column force not known for this combination") + ": no compression is relied on, σ_n term taken as 0", minN));
            if (Detailing.BondOf(profile, fck, det, out var b) is string why) return Blocked(why, t);
            // CR-T1: where the profile holds c/μ as tables, the row is selected by the declared roughness category (no nearest-row fallback)
            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(ii.RoughnessCategory))
                foreach (var id in new[] { "P31", "P32" }) if (profile.HasTable(id)) keys[id] = ParameterTable.Normalize(ii.RoughnessCategory);
            if (!Params.TryGet(profile, new[] { "P01", "P31", "P32", "P41", "P42" }, keys, out var p, out var blocked)) return Blocked(blocked!, t);
            if (string.IsNullOrWhiteSpace(ii.RoughnessCategory) || string.IsNullOrWhiteSpace(ii.RoughnessProvenance))
                return new CalculationRecord(CheckResult.Evaluate(InterfaceShearCheckId, null, null, CheckBasis.Screening,
                    missingInputs: new[] { "interface roughness category with provenance (RC09)" }), lc, loc, t);
            double fcd = p["P01"] * fck.Megapascal / profile.ValueOf("P03")!.Value;

            // R1 audit CI-2 (AUD-R1-002): joint normal stress from N and the interface moments (both directions), compression only.
            var ia = ConcentricPunching.InterfaceAction(loads, col);
            double mxI = ia.M.KNm.X, myI = ia.M.KNm.Y;
            var joint = JointStress(ia, col, N);
            double ex = Math.Abs(myI) / N, ey = Math.Abs(mxI) / N, kern = ex / col.Cx.Metre + ey / col.Cy.Metre;
            t.Add(new TraceEntry("M_x,int", mxI, "kN·m", "moment at the support–footing joint (slab top), r × F from the imported action", "R1 audit CI-2"));
            t.Add(new TraceEntry("M_y,int", myI, "kN·m", "moment at the support–footing joint (slab top)", "R1 audit CI-2"));
            t.Add(new TraceEntry("e_x/c_x + e_y/c_y", kern, "-", $"e_x = |M_y|/N = {ex:R} m, e_y = |M_x|/N = {ey:R} m; ≤ 1/6: joint compressed throughout (biaxial kern)", "R1 audit CI-2"));
            if (joint.Status != Contact.ContactStatus.FullContact && joint.Status != Contact.ContactStatus.PartialContact)
                return Blocked($"Joint tension: the resultant of N and the interface moments lies on or outside the support–footing joint " +
                               $"(e_x = {ex:R} m, e_y = {ey:R} m; {joint.Status}). Equilibrium needs tension in the starter bars, whose tension and anchorage " +
                               "check is not available in R1 (open item: starter bars not verified). RC09 BLOCKED (R1 audit CI-2).", t);
            // AUD-R1-024: with the permanent part not declared, the state of a joint that carries a moment is not decided with the combination's N.
            // N_min ≤ N_comb, so the joint may be open although it is closed under N_comb. "No moment" is decided with TOL-T01.
            bool stateUnknown = !nMinKnown && HasMoment(ia);
            bool open = !stateUnknown && joint.Status == Contact.ContactStatus.PartialContact;
            double aComp = open ? joint.ContactArea.SquareMetre * 1e6 : ai;            // mm²: compressed part of the joint
            double cEff = open || stateUnknown ? 0 : p["P31"];                          // CES 149 §6.2.5(1): c f_ctd = 0 where the joint is in tension
            double hEff = vEdi * ai / aComp;                                            // shear transferred by the compressed zone only
            if (open)
                t.Add(new TraceEntry("A_comp", aComp, "mm²", $"compressed part of the joint (compression-only solution, {joint.ContactFraction:P1} of A_i); c = 0 because part of the joint is in tension", "CES 149 §6.2.5(1); R1 audit CI-2"));
            double sigmaN = nMinKnown ? Math.Min(N * 1000 / aComp, 0.6 * fcd) : 0, AsDecl = Math.Max(0, ii.CrossingSteelAreaMm2 ?? 0), rho = 0;
            if (AsDecl > 0)
                t.Add(new TraceEntry("A_s,declared", AsDecl, "mm²", "declared starter (crossing) steel NOT counted: starter-bar anchorage and tension are not verified in R1 (open item)", "R1 audit CI-2"));
            double vRdi0 = cEff * b.Fctd + p["P32"] * sigmaN + rho * b.Fyd * p["P32"];
            double nu = p["P41"] * (1 - fck.Megapascal / p["P42"]), vMax = 0.5 * nu * fcd, vRdi = Math.Min(vRdi0, vMax);
            vEdi = hEff;
            t.Add(new TraceEntry("v_Edi,joint", vEdi, "MPa", open ? "H/A_comp (compressed zone only)" : "H/A_i", "CES 149 §6.2.5(1); R1 audit CI-2"));
            t.Add(new TraceEntry("roughness", 0, "-", ii.RoughnessCategory + "; " + ii.RoughnessProvenance, "RC09 input"));
            string Src(string id) => profile.ProfileId + " " + (keys.TryGetValue(id, out var k) ? ParameterTable.Label(id, k) + " (table v" + profile.GetTable(id).Version + ")" : id);
            t.Add(new TraceEntry("c", cEff, "-", open ? "cohesion factor taken as 0 (joint partly in tension)" : stateUnknown ? "cohesion factor taken as 0 (joint state under the minimum normal force not known, AUD-R1-024)" : "cohesion factor (P31)", Src("P31")));
            t.Add(new TraceEntry("mu", p["P32"], "-", "friction factor (P32)", Src("P32")));
            t.Add(new TraceEntry("sigma_n", sigmaN, "MPa", !nMinKnown ? "0: minimum normal force not known (see N_min)"
                : open ? "min(N_min/A_comp, 0.6 f_cd)" : "min(N_min/A_i, 0.6 f_cd)", minN));
            t.Add(new TraceEntry("rho", rho, "-", "A_s/A_i (α = 90°); 0: starter steel not counted (R1 audit CI-2)", "CES 149 §6.2.5(1)"));
            t.Add(new TraceEntry("v_Rdi,0", vRdi0, "MPa", "c·f_ctd + μσ_n + ρ f_yd μ", "CES 149 Eq. 6.25"));
            t.Add(new TraceEntry("nu", nu, "-", "P41·(1 − f_ck/P42)", "CES 149 Eq. 6.6N"));
            t.Add(new TraceEntry("v_Rdi,max", vMax, "MPa", "0.5·ν·f_cd", "CES 149 Eq. 6.25 (limit)"));
            t.Add(new TraceEntry("v_Rdi", vRdi, "MPa", "min(v_Rdi,0, 0.5·ν·f_cd)", "CES 149 §6.2.5(1)"));
            if (stateUnknown)
                return Blocked("No verified interface resistance: the joint carries a moment and the minimum normal force acting with the shear is not known, so it is not shown that " +
                               "the joint stays closed (c = 0, σ_n = 0; AUD-R1-024). Supply the permanent part of the column force with its source for this combination (CES 149 §6.2.5(1); AUD-R1-020).", t);
            // PO decision P2 (2026-12-19): without G_k a variable uplift could open the joint, so cohesion alone never gives a PASS; a computed FAIL is kept
            if (!nMinKnown)
                return new CalculationRecord(CheckResult.ScreeningWithOpenItems(InterfaceShearCheckId, vEdi, vRdi,
                    new[] { "permanent part G_k of the column force with its source (minimum normal force not known, cohesion alone counted; AUD-R1-024)" }).WithParameterKeys(keys), lc, loc, t);
            return new CalculationRecord(CheckResult.Evaluate(InterfaceShearCheckId, vEdi, vRdi).WithParameterKeys(keys), lc, loc, t);   // final basis; gate applies parameter (row) status
        }
    }

    /// <summary>One row of the integrated design output.</summary>
    public sealed class CheckSummaryRow
    {
        public string CheckId { get; internal set; } = "";
        /// <summary>Status after the profile gate (formal status).</summary>
        public CheckStatus Status { get; internal set; }
        /// <summary>Status of the governing record before the gate.</summary>
        public CheckStatus ComputedStatus { get; internal set; }
        public double? Utilization { get; internal set; }
        public string GoverningLoadCase { get; internal set; } = "";
        public string GoverningLocation { get; internal set; } = "";
        public string Reason { get; internal set; } = "";
        /// <summary>True when any record computed U &gt; 1 (PM finding 1: shown even when the formal status is BLOCKED or NOT VERIFIED).</summary>
        public bool UnderlyingFailure { get; internal set; }
        public double? MaxComputedUtilization { get; internal set; }
    }

    /// <summary>Integrated F01/F02 design output (packaging). A final PASS needs every check PASS, an approved check set and a complete import.</summary>
    public sealed class FootingDesignSummary
    {
        public string FootingRef { get; internal set; } = "";
        public FoundationType Type { get; internal set; }
        public string ProfileHash { get; internal set; } = "";
        public string RegistryVersion { get; internal set; } = "";
        public string ApplicabilityVersion { get; internal set; } = "";
        public IReadOnlyList<CheckSummaryRow> Rows { get; internal set; } = Array.Empty<CheckSummaryRow>();
        public bool ImportComplete { get; internal set; }
        public bool AnyUnderlyingFailure => Rows.Any(r => r.UnderlyingFailure);
        public CheckStatus Verdict { get; internal set; }
        public bool FinalPass => Verdict == CheckStatus.Pass;
        public IReadOnlyList<string> Reasons { get; internal set; } = Array.Empty<string>();

        internal static FootingDesignSummary Build(string footingRef, FoundationType type, IReadOnlyList<CalculationSet> sets, CodeProfile profile,
            CompletenessReport completeness, bool importComplete)
        {
            var rows = sets.OrderBy(s => s.CheckId, StringComparer.Ordinal).Select(s =>
            {
                var g = s.Governing;
                var gated = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, g.Result, profile);
                var us = s.Details.Where(d => d.Result.Utilization.HasValue).Select(d => d.Result.Utilization!.Value.Value).ToArray();
                return new CheckSummaryRow
                {
                    CheckId = s.CheckId, Status = gated.Status, ComputedStatus = g.Result.Status,
                    Utilization = g.Result.Utilization?.Value, GoverningLoadCase = g.LoadCaseId, GoverningLocation = g.Location,
                    Reason = gated.Reason, UnderlyingFailure = s.Details.Any(d => d.Result.Status == CheckStatus.Fail),
                    MaxComputedUtilization = us.Length > 0 ? us.Max() : (double?)null,
                };
            }).ToArray();
            var reasons = new List<string>(completeness.Reasons);
            if (!importComplete) reasons.Add("Reaction import incomplete: final PASS prevented.");
            if (rows.Any(r => r.UnderlyingFailure)) reasons.Add("Underlying calculated failure(s): " + string.Join(", ", rows.Where(r => r.UnderlyingFailure).Select(r => r.CheckId)) + ".");
            var verdict = completeness.Verdict;
            if (!importComplete && verdict == CheckStatus.Pass) verdict = CheckStatus.NotVerified;
            if (rows.Any(r => r.UnderlyingFailure) && verdict == CheckStatus.Pass) verdict = CheckStatus.Fail;
            return new FootingDesignSummary
            {
                FootingRef = footingRef, Type = type, ProfileHash = profile.Hash, RegistryVersion = CheckDefinitionRegistry.Controlled.Version,
                ApplicabilityVersion = CheckApplicability.Version, Rows = rows, ImportComplete = importComplete, Verdict = verdict, Reasons = reasons,
            };
        }
    }
}
