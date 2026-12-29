using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Contact;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Geotechnical
{
    /// <summary>Design situation of an imported, already-combined load case (no combination generator; FD-05 AC01).</summary>
    public enum DesignSituation
    {
        /// <summary>Selected SLS combination (allowable-pressure screen, static full-contact policy).</summary>
        SLS,
        /// <summary>Persistent/transient ULS (STR/GEO): EC7 bearing (PD-2) and sliding.</summary>
        ULS,
        /// <summary>EQU / UPL combination: overturning and uplift equilibrium.</summary>
        EQU,
        /// <summary>Seismic combination: allowable screen if the report permits, contact limit, sliding, EQU.</summary>
        Seismic,
    }

    /// <summary>Basis of the engineer-supplied allowable bearing pressure (geotechnical report).</summary>
    public enum AllowableBasis { Net, Gross }

    /// <summary>
    /// Net-pressure convention under groundwater (owner decision B3: both supported, the engineer selects per geotechnical
    /// report, effective-stress recommended). With u = u0 both conventions coincide; they differ when the base water pressure is factored.
    /// </summary>
    public enum NetGroundwaterConvention
    {
        /// <summary>No convention selected: net comparison with groundwater above the founding plane is BLOCKED.</summary>
        NotSelected,
        /// <summary>q_net = p′ − σ′v0 (E04 §3, ALG-C11 working method).</summary>
        EffectiveStressIncrement,
        /// <summary>q_net = (p′ + u) − (σ′v0 + u0).</summary>
        TotalStressIncrement,
    }

    /// <summary>One imported load case with its accounted loads and design situation.</summary>
    public sealed class GeotechnicalCase
    {
        public GeotechnicalCase(LoadAccountingResult loads, DesignSituation situation)
        {
            Loads = loads ?? throw new ArgumentNullException(nameof(loads));
            Situation = situation;
        }

        public LoadAccountingResult Loads { get; }
        public DesignSituation Situation { get; }
    }

    /// <summary>Engineer-supplied geotechnical inputs. Nothing is defaulted: missing data → NOT VERIFIED / BLOCKED.</summary>
    public sealed class GeotechnicalInput
    {
        /// <summary>Allowable bearing pressure (kPa) from the geotechnical report; NOT an EC7 design resistance.</summary>
        public double? AllowablePressureKPa { get; set; }
        public AllowableBasis AllowableBasis { get; set; } = AllowableBasis.Net;
        public string? AllowableSource { get; set; }
        /// <summary>True only if the report permits the same allowable for seismic combinations (no automatic increase).</summary>
        public bool? ReportPermitsSameAllowableForSeismic { get; set; }
        /// <summary>Separate seismic allowable from the report (kPa), same basis; used when the same value is not permitted.</summary>
        public double? SeismicAllowablePressureKPa { get; set; }
        public NetGroundwaterConvention NetConvention { get; set; } = NetGroundwaterConvention.NotSelected;

        /// <summary>
        /// Optional engineer minimum contact fraction for static ULS partial contact (B1). Not mandatory: absence does not block.
        /// When given it must satisfy 0 &lt; f ≤ 1 and contact below it is a FAIL.
        /// </summary>
        public double? UlsMinimumContactFraction { get; set; }
        /// <summary>Geotechnical acceptance of static ULS partial contact (B1). Not true → the check cannot reach a final PASS (NOT VERIFIED).</summary>
        public bool? UlsPartialContactGeotechnicallyAccepted { get; set; }
        /// <summary>Provenance of the B1 acceptance (report reference, author, date). Required with the acceptance.</summary>
        public string? UlsPartialContactAcceptanceProvenance { get; set; }
        /// <summary>Engineer-defined seismic minimum contact fraction (B2), 0 &lt; f ≤ 1, no default; null → seismic partial contact BLOCKED.</summary>
        public double? SeismicMinimumContactFraction { get; set; }
        /// <summary>Justification of the seismic minimum contact fraction (B2). Required: without it the value is not used (BLOCKED).</summary>
        public string? SeismicMinimumContactJustification { get; set; }
        /// <summary>GT03 (R1 restricted domain): settlement estimated by the geotechnical engineer outside KSD, with provenance, and its limit.</summary>
        public double? DeclaredSettlementMm { get; set; }
        /// <summary>How the settlement value was obtained (engineer-declared estimate or an external calculation); KSD does not compute settlement in R1.</summary>
        public Ksd.Engineering.Pipeline.SettlementBasis SettlementBasis { get; set; } = Ksd.Engineering.Pipeline.SettlementBasis.NotDeclared;
        public string? SettlementProvenance { get; set; }
        public double? AllowableSettlementMm { get; set; }
        public string? AllowableSettlementSource { get; set; }
        /// <summary>Source of the selected net convention (geotechnical report reference) (B3); shown in the trace and report.</summary>
        public string? NetConventionSource { get; set; }

        /// <summary>EC7 design bearing resistance per unit effective area q_Rd (kPa), engineer-supplied (ALG-C12, PD-2).</summary>
        public double? UlsDesignBearingResistanceKPa { get; set; }

        /// <summary>Design interface friction tan δd (drained sliding, ALG-C13), engineer-supplied; never inferred.</summary>
        public double? DesignInterfaceFrictionTanDelta { get; set; }
        /// <summary>Design undrained interface adhesion/strength (kPa) on the effective area, engineer-supplied (undrained alternative).</summary>
        public double? DesignUndrainedAdhesionKPa { get; set; }
        /// <summary>
        /// EV-03 §10 / CES 158 §6.5.3 (EV-04 package E): true only when it is justified that water or air cannot reach the foundation–ground
        /// interface (suction maintained). Otherwise the undrained resistance is capped at 0.4·V_d. Requires a justification.
        /// </summary>
        public bool? UndrainedInterfaceGapExcluded { get; set; }
        public string? UndrainedInterfaceGapJustification { get; set; }
        /// <summary>Design passive resistance (kN), only with an explicit justification.</summary>
        public double? DesignPassiveResistanceKN { get; set; }
        public string? PassiveResistanceJustification { get; set; }
        /// <summary>Design-basis provenance of the declared passive resistance (report / calculation reference).</summary>
        public string? PassiveResistanceProvenance { get; set; }

        /// <summary>Additional design stabilising uplift resistance R_d (kN, e.g. anchors), only with justification.</summary>
        public double? UpliftAdditionalResistanceKN { get; set; }
        public string? UpliftAdditionalResistanceJustification { get; set; }
        /// <summary>Design-basis provenance of the declared uplift resistance (anchor design / test reference).</summary>
        public string? UpliftAdditionalResistanceProvenance { get; set; }

        /// <summary>
        /// R1-T3e (AUD-R1-005, PO decision 2026-12-29 19:35 (c)): γ_G,stb (profile P45) on the STABILISING permanent actions added by KSD
        /// (foundation, backfill, stem) in EQU overturning and UPL uplift. Null: those two checks are BLOCKED (see <see cref="StabilisingFactorsBlocked"/>).
        /// The footing pipeline fills it from the code profile.
        /// </summary>
        public double? StabilisingPermanentFactor { get; set; }
        /// <summary>R1-T3e: γ_Q,stb (profile P46) on the STABILISING variable actions added by KSD (surcharge) in EQU and UPL.</summary>
        public double? StabilisingVariableFactor { get; set; }
        /// <summary>Why the stabilising factors are missing (for example an unresolved P45/P46), shown in the BLOCKED EQU/UPL records.</summary>
        public string? StabilisingFactorsBlocked { get; set; }
    }

    /// <summary>Result of a geotechnical evaluation: one <see cref="CalculationSet"/> per check ID.</summary>
    public sealed class GeotechnicalResult
    {
        internal GeotechnicalResult(IReadOnlyList<CalculationSet> sets) { Sets = sets; }
        public IReadOnlyList<CalculationSet> Sets { get; }
        public CalculationSet? this[string checkId] => Sets.FirstOrDefault(s => s.CheckId == checkId);
    }

    /// <summary>
    /// Geotechnical screening on the accounted loads and the D5 contact solution (FD-03 ETD-03/ETD-04;
    /// ADV-01 ALG-C10–C14). Allowable pressure is never treated as EC7 design resistance; no EC7 design approach,
    /// friction coefficient, passive resistance, safety factor or universal contact limit is assumed.
    /// All screens use CheckBasis.Screening (a computed U ≤ 1 is NOT VERIFIED, never a final PASS).
    /// </summary>
    public static class GeotechnicalChecks
    {
        public const string BearingSls = "GT01-BEARING-SLS";
        public const string BearingUls = "GT01-BEARING-ULS";
        public const string BearingSeismic = "GT01-BEARING-SEISMIC";
        public const string Sliding = "GT02-SLIDING";
        public const string Overturning = "AC01-EQU-OVERTURNING";
        public const string Uplift = "AC01-UPL-UPLIFT";

        /// <param name="peakPressureFactor">Factor on the maximum contact pressure p'_max in the allowable-pressure checks (R1-T8: the footing pipeline passes 1.07).</param>
        public static GeotechnicalResult Evaluate(IEnumerable<GeotechnicalCase> cases, GeotechnicalInput input, double peakPressureFactor = 1.0)
        {
            if (!(peakPressureFactor >= 1) || double.IsInfinity(peakPressureFactor)) throw new ArgumentOutOfRangeException(nameof(peakPressureFactor));
            if (cases == null) throw new ArgumentNullException(nameof(cases));
            if (input == null) throw new ArgumentNullException(nameof(input));
            var list = cases.ToList();
            if (list.Count == 0) throw new ArgumentException("At least one load case required.", nameof(cases));
            if (list.Any(c => c == null)) throw new ArgumentNullException(nameof(cases), "Null case.");
            if (list.Select(c => c.Loads.LoadCaseId).Distinct().Count() != list.Count) throw new ArgumentException("Load case IDs must be unique.", nameof(cases));

            var sets = new List<CalculationSet>();
            void Add(string id, IEnumerable<CalculationRecord> recs)
            {
                var r = recs.ToList();
                if (r.Count > 0) sets.Add(new CalculationSet(r));
            }
            Add(BearingSls, list.Where(c => c.Situation == DesignSituation.SLS).SelectMany(c => Guard(BearingSls, c, () => new[] { Allowable(c, input, BearingSls, peakPressureFactor) })));
            Add(BearingSeismic, list.Where(c => c.Situation == DesignSituation.Seismic).SelectMany(c => Guard(BearingSeismic, c, () => new[] { Allowable(c, input, BearingSeismic, peakPressureFactor) })));
            Add(BearingUls, list.Where(c => c.Situation == DesignSituation.ULS).SelectMany(c => Guard(BearingUls, c, () => new[] { UlsBearing(c, input) })));
            Add(Sliding, list.Where(c => c.Situation == DesignSituation.ULS || c.Situation == DesignSituation.Seismic).SelectMany(c => Guard(Sliding, c, () => new[] { SlidingCheck(c, input) })));
            // R1-T3f: a combination whose situation is not one of KSD's classes is checked in EQU/UPL as fundamental (the safe direction)
            Add(Overturning, list.Where(c => c.Situation == DesignSituation.EQU || c.Situation == DesignSituation.Seismic || !Known(c.Situation)).SelectMany(c => Guard(Overturning, c, () => OverturningCheck(c, input).ToList())));
            Add(Uplift, list.Where(c => c.Situation == DesignSituation.EQU || c.Situation == DesignSituation.Seismic || !Known(c.Situation)).SelectMany(c => Guard(Uplift, c, () => new[] { UpliftCheck(c, input) })));
            return new GeotechnicalResult(sets);
        }

        private static bool Fin(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        private static bool AllFin(params double[] v) => v.All(Fin);
        private const string NonFinite = "Non-finite intermediate result (floating-point overflow or invalid arithmetic): ";

        /// <summary>
        /// Backstop: any non-finite intermediate value (TraceEntry and unit types reject them) or overflow becomes a
        /// BLOCKED record with the reason, never an exception or a passing-looking result.
        /// </summary>
        private static IEnumerable<CalculationRecord> Guard(string id, GeotechnicalCase c, Func<IReadOnlyList<CalculationRecord>> f)
        {
            try { return f(); }
            catch (Exception e) when (e is ArgumentOutOfRangeException || e is OverflowException || e is ArithmeticException)
            {
                return new[] { BlockedRec(id, c, "calculation", NonFinite + e.Message) };
            }
        }

        /// <summary>EQU/UPL precondition: validated, finite accounted actions (contact equilibrium NOT required).</summary>
        private static string? ActionsInvalid(LoadAccountingResult l)
        {
            if (!l.ActionsAccounted) return "Load accounting invalid or incomplete (actions not accounted): " + l.Detail;
            if (l.Contact != null && l.Contact.Status == ContactStatus.InvalidInput) return "Accounted actions are invalid for the base geometry: " + l.Contact.Detail;
            return null;
        }

        private static TraceEntry ContactStatusEntry(LoadAccountingResult l) => new TraceEntry("contact_valid", l.IsValid ? 1 : 0, "-",
            l.IsValid ? "compression-only contact solution exists" : $"no compression-only contact ({l.Contact?.Status}): physically legitimate uplift/overturning; EQU/UPL evaluated from the accounted actions",
            "ALG-C14");
        private static string Tag(GeotechnicalCase c) => $"{c.Situation} {c.Loads.LoadCaseId}";

        private static CalculationRecord Rec(string id, GeotechnicalCase c, string loc, CheckResult r, IEnumerable<TraceEntry> t) =>
            new CalculationRecord(r, c.Loads.LoadCaseId, $"{c.Situation}: {loc}", t);

        private static CalculationRecord BlockedRec(string id, GeotechnicalCase c, string loc, string why, IEnumerable<TraceEntry>? t = null) =>
            Rec(id, c, loc, CheckResult.Evaluate(id, null, null, CheckBasis.Screening, blockedReason: why), t ?? Array.Empty<TraceEntry>());

        private static CalculationRecord MissingRec(string id, GeotechnicalCase c, string loc, IEnumerable<TraceEntry> t, params string[] missing) =>
            Rec(id, c, loc, CheckResult.Evaluate(id, null, null, CheckBasis.Screening, missingInputs: missing), t);

        private static string? LoadsInvalid(GeotechnicalCase c) =>
            !c.Loads.IsValid || c.Loads.Contact == null || !c.Loads.Contact.IsMathematicallyValid
                ? "Load accounting / contact not valid (no compression-only equilibrium): " + c.Loads.Detail
                : null;

        private static List<TraceEntry> ContactTrace(LoadAccountingResult l)
        {
            var k = l.Contact!;
            return new List<TraceEntry>
            {
                new TraceEntry("N'", l.EffectiveVerticalKN, "kN", "effective vertical resultant (D5 input)", "FD-03 ETD-02/ETD-03"),
                new TraceEntry("Qx", l.ContactInput!.Qx.KilonewtonMetre, "kN·m", "signed first moment ∫x q dA", "FD-03 ETD-03"),
                new TraceEntry("Qy", l.ContactInput.Qy.KilonewtonMetre, "kN·m", "signed first moment ∫y q dA", "FD-03 ETD-03"),
                new TraceEntry("contact_fraction", k.ContactFraction, "-", k.Status == ContactStatus.FullContact ? "full contact" : "compression-only partial contact (re-equilibrated)", "D5 / ALG-C10"),
                new TraceEntry("A_contact", k.ContactArea.SquareMetre, "m²", "compressed contact polygon area", "D5"),
                new TraceEntry("p'_max", k.MaxPressure.Kilopascal, "kPa", "maximum effective contact pressure (representative maximum, rigid base)", "D5 / ALG-C10"),
                new TraceEntry("p'_min", k.MinPressure.Kilopascal, "kPa", "minimum effective contact pressure over the contact area", "D5"),
                new TraceEntry("u", l.BaseWaterPressure, "kPa", "design water pressure on the base", "FD-03 ETD-02 (E04 §3)"),
            };
        }

        // ---------------------------------------------------------------- ALG-C11 / ALG-C10 allowable screen + contact
        private static CalculationRecord Allowable(GeotechnicalCase c, GeotechnicalInput i, string id, double kp)
        {
            string loc = "maximum base pressure";
            var invalid = LoadsInvalid(c);
            if (invalid != null) return BlockedRec(id, c, loc, invalid);
            var l = c.Loads;
            var k = l.Contact!;
            var t = ContactTrace(l);
            bool seismic = c.Situation == DesignSituation.Seismic;

            // contact requirement: static SLS full contact (SRS-06); seismic partial only within engineer-confirmed minimum (OD-2)
            double fReq;
            if (!seismic) fReq = 1.0;
            else if (k.Status == ContactStatus.FullContact) fReq = 0;
            else if (i.SeismicMinimumContactFraction is double fs0 && !(Fin(fs0) && fs0 > 0 && fs0 <= 1))
                return BlockedRec(id, c, loc, "Seismic minimum contact fraction outside the valid range 0 < f ≤ 1 (B2).", t);
            else if (i.SeismicMinimumContactFraction is double fs && !string.IsNullOrWhiteSpace(i.SeismicMinimumContactJustification)) fReq = fs;
            else return BlockedRec(id, c, loc, i.SeismicMinimumContactFraction.HasValue
                ? "Seismic partial contact: engineer minimum contact fraction supplied without justification (B2)."
                : "Seismic partial contact: engineer-defined minimum contact fraction not supplied (B2); no default adopted.", t);
            // contact utilization applies only when the base is in partial contact (full contact satisfies every requirement)
            double uContact = k.Status == ContactStatus.PartialContact && fReq > 0 ? fReq / k.ContactFraction : 0;
            t.Add(new TraceEntry("f_req", fReq, "-", seismic ? "engineer-confirmed seismic minimum contact (0 when in full contact)" : "static SLS full-contact policy", seismic ? "B2 engineer input" + (i.SeismicMinimumContactJustification != null ? ": " + i.SeismicMinimumContactJustification : "") : "FD-05 §6; SRS-06; B1 (SLS full contact unchanged)"));
            t.Add(new TraceEntry("U_contact", uContact, "-", "f_req / contact_fraction when in partial contact; 0 in full contact", "ALG-C10"));

            // allowable
            double? qa = i.AllowablePressureKPa;
            string qaSrc = "report allowable";
            if (seismic)
            {
                if (i.ReportPermitsSameAllowableForSeismic == true) qaSrc = "report allowable (report permits same static/seismic value; no automatic increase)";
                else { qa = i.SeismicAllowablePressureKPa; qaSrc = "report seismic allowable"; }
            }
            if (qa is double q0 && !(Fin(q0) && q0 > 0)) return BlockedRec(id, c, loc, "Allowable bearing pressure must be finite and positive.", t);

            double pMax = kp * k.MaxPressure.Kilopascal, u = l.BaseWaterPressure;
            string pk = kp == 1 ? "" : "k_p·";
            if (kp != 1) t.Add(new TraceEntry("k_p", kp, "-", "factor on the peak contact pressure for the flexibility of the footing (bearing checks only)", "R1-T8; PO decision P5; W05"));
            double? demand = null;
            string? missing = null;
            if (i.AllowableBasis == AllowableBasis.Gross)
            {
                demand = pMax + u;
                t.Add(new TraceEntry("q_gross,max", pMax + u, "kPa", pk + "p'_max + u", "E04 §3"));
            }
            else
            {
                bool wet = l.CharacteristicBaseWaterPressure > 0;
                if (!l.NetReference.HasValue) missing = "net reference basis (σ'v0 or supplied) for net allowable comparison";
                else if (wet && i.NetConvention == NetGroundwaterConvention.NotSelected)
                    return BlockedRec(id, c, loc, "Groundwater above the founding plane: net-pressure convention not selected by the engineer (B3); comparison BLOCKED.", t);
                else
                {
                    double r = l.NetReference.Value;
                    string src = "B3 engineer selection" + (i.NetConventionSource != null ? "; " + i.NetConventionSource : "");
                    t.Add(new TraceEntry("sigma'_v0", r, "kPa", l.NetBasisNote, "E04 §3"));
                    if (i.NetConvention == NetGroundwaterConvention.TotalStressIncrement)
                    {
                        double u0 = l.CharacteristicBaseWaterPressure;
                        demand = pMax + u - (r + u0);
                        t.Add(new TraceEntry("u0", u0, "kPa", "characteristic water pressure at founding level", "E04 §3"));
                        t.Add(new TraceEntry("q_net,max", demand.Value, "kPa", "(" + pk + "p'_max + u) − (σ'v0 + u0)  [total-stress convention, owner-approved B3]", src));
                    }
                    else
                    {
                        demand = pMax - r;
                        t.Add(new TraceEntry("q_net,max", demand.Value, "kPa",
                            pk + "p'_max − σ'v0" + (wet ? "  [effective-stress convention, owner-approved B3]" : "  [dry: conventions coincide]"), "E04 §3; ALG-C11; " + src));
                    }
                }
            }
            var miss = new List<string>();
            if (qa == null) miss.Add(seismic ? "seismic allowable (or report permission to use the static value)" : "allowable bearing pressure");
            if (missing != null) miss.Add(missing);
            if (miss.Count > 0)
            {
                // contact requirement can still FAIL on its own (static SLS partial contact = FAIL, ALG-C10)
                if (uContact > 1 && !seismic)
                    return Rec(id, c, loc, CheckResult.Evaluate(id, uContact, 1.0, CheckBasis.Screening), t);
                return MissingRec(id, c, loc, t, miss.ToArray());
            }
            t.Add(new TraceEntry("q_allow", qa!.Value, "kPa", $"{qaSrc}; basis {i.AllowableBasis}" + (i.AllowableSource != null ? $"; {i.AllowableSource}" : ""), "engineer input (not EC7 design resistance)"));
            double uq = Math.Max(0, demand!.Value) / qa.Value;
            if (!AllFin(demand.Value, uq, uContact)) return BlockedRec(id, c, loc, NonFinite + "bearing demand or utilization.", t);
            t.Add(new TraceEntry("U_pressure", uq, "-", "max(q,0) / q_allow", "ALG-C11"));
            double uGov = Math.Max(uq, uContact);
            t.Add(new TraceEntry("U", uGov, "-", "max(U_pressure, U_contact)", "ALG-C10/C11"));
            return Rec(id, c, loc, CheckResult.Evaluate(id, uGov, 1.0, CheckBasis.Screening), t);
        }

        // ---------------------------------------------------------------- ALG-C12 EC7 ULS bearing (PD-2)
        private static CalculationRecord UlsBearing(GeotechnicalCase c, GeotechnicalInput i)
        {
            string loc = "effective area";
            var invalid = LoadsInvalid(c);
            if (invalid != null) return BlockedRec(BearingUls, c, loc, invalid);
            var l = c.Loads;
            var k = l.Contact!;
            var t = ContactTrace(l);
            // B1: static ULS partial contact permitted (compression-only equilibrium already solved). The optional engineer
            // minimum is applied when given; missing geotechnical acceptance prevents a final PASS (NOT VERIFIED, U retained).
            string? partialOpen = null;
            if (k.Status == ContactStatus.PartialContact)
            {
                if (i.UlsMinimumContactFraction is double fu)
                {
                    if (!(Fin(fu) && fu > 0 && fu <= 1))
                        return BlockedRec(BearingUls, c, loc, "Static ULS minimum contact fraction outside the valid range 0 < f ≤ 1 (B1).", t);
                    t.Add(new TraceEntry("f_req", fu, "-", "optional engineer static ULS minimum contact", "B1 engineer input"));
                    if (k.ContactFraction < fu)
                        return Rec(BearingUls, c, loc, CheckResult.Evaluate(BearingUls, fu / k.ContactFraction, 1.0), t);
                }
                bool accepted = i.UlsPartialContactGeotechnicallyAccepted == true && !string.IsNullOrWhiteSpace(i.UlsPartialContactAcceptanceProvenance);
                t.Add(new TraceEntry("partial_contact_accepted", accepted ? 1 : 0, "-",
                    accepted ? "geotechnical acceptance: " + i.UlsPartialContactAcceptanceProvenance : "geotechnical acceptance (with provenance) not recorded", "B1"));
                if (!accepted) partialOpen = "geotechnical acceptance of static ULS partial contact with provenance (B1)";
            }
            double N = l.EffectiveVerticalKN, ex = l.ContactInput!.Qx.KilonewtonMetre / N, ey = l.ContactInput.Qy.KilonewtonMetre / N;
            if (!AllFin(N, ex, ey)) return BlockedRec(BearingUls, c, loc, NonFinite + "eccentricity.", t);
            double Lp = l.L.Metre - 2 * Math.Abs(ex), Bp = l.B.Metre - 2 * Math.Abs(ey);
            t.Add(new TraceEntry("e_x", ex, "m", "Qx/N'", "ALG-C12"));
            t.Add(new TraceEntry("e_y", ey, "m", "Qy/N'", "ALG-C12"));
            if (!(Lp > 0 && Bp > 0)) return BlockedRec(BearingUls, c, loc, "Effective area is not positive (resultant outside the middle of the base).", t);
            double Ap = Lp * Bp;
            t.Add(new TraceEntry("L'", Lp, "m", "L − 2|e_x|", "CES 158 Annex D (ALG-C12)"));
            t.Add(new TraceEntry("B'", Bp, "m", "B − 2|e_y|", "CES 158 Annex D (ALG-C12)"));
            t.Add(new TraceEntry("A'", Ap, "m²", "L'·B' (not the structural pressure distribution)", "ALG-C12"));
            // EV-04 E: CES 158 §6.5.4 special precautions beyond one third of the dimension (warning, not an automatic code failure)
            if (Math.Abs(ex) > l.L.Metre / 3 || Math.Abs(ey) > l.B.Metre / 3)
                t.Add(new TraceEntry("large_eccentricity", Math.Max(Math.Abs(ex) / l.L.Metre, Math.Abs(ey) / l.B.Metre), "-",
                    "WARNING: eccentricity exceeds 1/3 of the footing dimension: special precautions required (review actions, construction tolerances up to 0.10 m); not an automatic failure", "CES 158 §6.5.4; EV-03 §10"));
            t.Add(new TraceEntry("V_d", N, "kN", "design effective vertical action", "imported ULS combination"));
            if (!(i.UlsDesignBearingResistanceKPa is double qrd))
                return partialOpen == null ? MissingRec(BearingUls, c, loc, t, "EC7 design bearing resistance q_Rd (PD-2 design approach)")
                                           : MissingRec(BearingUls, c, loc, t, "EC7 design bearing resistance q_Rd (PD-2 design approach)", partialOpen);
            if (!(Fin(qrd) && qrd > 0)) return BlockedRec(BearingUls, c, loc, "Design bearing resistance must be finite and positive.", t);
            double Rd = qrd * Ap;
            if (!AllFin(Ap, Rd)) return BlockedRec(BearingUls, c, loc, NonFinite + "design resistance R_d.", t);
            t.Add(new TraceEntry("q_Rd", qrd, "kPa", "engineer-supplied EC7 design bearing resistance per effective area (not the allowable pressure)", "engineer input"));
            t.Add(new TraceEntry("R_d", Rd, "kN", "q_Rd·A'", "CES 158 §6.5.2"));
            var r = partialOpen == null
                ? CheckResult.Evaluate(BearingUls, N, Rd)   // final basis: the profile gate blocks it while P12 (PD-2) is unresolved
                : CheckResult.ScreeningWithOpenItems(BearingUls, N, Rd, new[] { partialOpen });
            if (r.Utilization.HasValue) t.Add(new TraceEntry("U", r.Utilization.Value.Value, "-", "V_d/R_d", "D1"));
            return Rec(BearingUls, c, loc, r, t);
        }

        // ---------------------------------------------------------------- ALG-C13 sliding
        private static double Hypot(double a, double b)
        {
            double m = Math.Max(Math.Abs(a), Math.Abs(b));
            if (m == 0 || !Fin(m)) return m;
            double x = a / m, y = b / m;
            return m * Math.Sqrt(x * x + y * y);   // scaled: no overflow of the squares
        }

        private static CalculationRecord SlidingCheck(GeotechnicalCase c, GeotechnicalInput i)
        {
            string loc = "base interface";
            if (!c.Loads.IsValid || c.Loads.ContactInput == null)
                return BlockedRec(Sliding, c, loc, "Load accounting not valid: " + c.Loads.Detail);
            var l = c.Loads;
            var F = l.EffectiveResultant.F.KN;
            var M = l.EffectiveResultant.M.KNm;
            double Hx = F.X, Hy = F.Y, Hd = Hypot(Hx, Hy), V = l.EffectiveVerticalKN;
            if (!AllFin(Hx, Hy, Hd, V)) return BlockedRec(Sliding, c, loc, NonFinite + "H_d or V'_d.");
            var t = new List<TraceEntry>
            {
                new TraceEntry("H_x", Hx, "kN", "concurrent horizontal action at the base", "FD-03 ETD-04"),
                new TraceEntry("H_y", Hy, "kN", "concurrent horizontal action at the base", "FD-03 ETD-04"),
                new TraceEntry("H_d", Hd, "kN", "√(H_x² + H_y²)", "FD-03 ETD-04; ALG-C13"),
                new TraceEntry("V'_d", V, "kN", "concurrent effective compression (after uplift)", "ALG-C13"),
            };
            {
                // CI-6 option (a) (PO decision P7, R1-T10): stabilising permanent actions added by KSD use γ_G,inf = 1.0 on the resistance side,
                // unless the input gives another value. A combination with γ_G < 1 keeps its own lower factor.
                double gInf = l.FavourablePermanentFactor ?? Math.Min(1.0, l.PermanentFactor);
                double dV = l.Contributions.Where(x => x.AddedToResultant && (x.Name == "Foundation concrete self-weight" || x.Name == "Backfill weight" || x.Name == FoundationLoadAccounting.StemWeightName))
                    .Sum(x => x.CharacteristicKN * (x.Factor - gInf));
                V -= dV;
                if (!Fin(V)) return BlockedRec(Sliding, c, loc, NonFinite + "V'_d,fav.", t);
                t.Add(new TraceEntry("gamma_G,inf", gInf, "-", l.FavourablePermanentFactor.HasValue ? "favourable permanent factor (input) on the weights added by KSD (resistance side)" : "favourable permanent factor min(1.0, γ_G) on the weights added by KSD (resistance side)", "EN 1990 Table A1.2; CI-6 option (a), PO decision P7"));
                t.Add(new TraceEntry("dV'_fav", dV, "kN", "Σ W_k·(γ_G − γ_G,inf) over the foundation, backfill and stem weights added by KSD", "R1 audit CI-6"));
                t.Add(new TraceEntry("V'_d,fav", V, "kN", "V'_d − dV'_fav (used for the sliding resistance)", "R1 audit CI-6"));
            }
            if (ToleranceRegistry.Compare("TOL-T01", Moment.KilonewtonMetres(M.Z), Moment.KilonewtonMetres(0)).Outcome != ComparisonOutcome.Within)
                return BlockedRec(Sliding, c, loc, "Torsion about z requires an approved transfer model (FD-03 ETD-04): unsupported.", t);
            if (!(V > 0)) return BlockedRec(Sliding, c, loc, "No effective compression on the base: sliding resistance by friction not available.", t);
            if (!Fin(Hd / V)) return BlockedRec(Sliding, c, loc, NonFinite + "μ_req.", t);
            t.Add(new TraceEntry("mu_req", Hd / V, "-", "H_d / V'_d (required design friction)", "ALG-C13"));
            if (Hd == 0)
                t.Add(new TraceEntry("H_zero", 0, "-", "no horizontal action in this combination", "ALG-C13"));

            bool drained = i.DesignInterfaceFrictionTanDelta.HasValue, undrained = i.DesignUndrainedAdhesionKPa.HasValue;
            if (drained && undrained)
                return BlockedRec(Sliding, c, loc, "Drained friction and undrained adhesion are alternative resistance models; combining them double-counts resistance.", t);
            bool passive = i.DesignPassiveResistanceKN.HasValue;
            if (passive && (string.IsNullOrWhiteSpace(i.PassiveResistanceJustification) || string.IsNullOrWhiteSpace(i.PassiveResistanceProvenance)))
                return BlockedRec(Sliding, c, loc, "Declared passive resistance requires an explicit justification (embedment, strength, mobilisation, construction) and a documented design-basis provenance.", t);
            if (!drained && !undrained)
                return MissingRec(Sliding, c, loc, t, "design interface strength (tan δd or undrained adhesion); μ_req reported");

            double R;
            if (drained)
            {
                double td = i.DesignInterfaceFrictionTanDelta!.Value;
                if (!(Fin(td) && td > 0)) return BlockedRec(Sliding, c, loc, "Design interface friction must be finite and positive.", t);
                R = V * td;
                if (!Fin(R)) return BlockedRec(Sliding, c, loc, NonFinite + "R_friction.", t);
                t.Add(new TraceEntry("tan_delta_d", td, "-", "engineer-supplied design interface friction", "engineer input"));
                t.Add(new TraceEntry("R_friction", R, "kN", "V'_d·tan δd", "CES 158 §6.5.3 (drained)"));
            }
            else
            {
                double ca = i.DesignUndrainedAdhesionKPa!.Value;
                if (!(Fin(ca) && ca > 0)) return BlockedRec(Sliding, c, loc, "Design undrained adhesion must be finite and positive.", t);
                if (l.Contact == null || !l.Contact.IsMathematicallyValid) return BlockedRec(Sliding, c, loc, "No valid contact: effective area undefined.", t);
                // EV-04 E: undrained resistance on the actual compressed contact area A_c (not the bearing effective area A')
                double Ac = l.Contact.ContactArea.SquareMetre;
                double Rraw = Ac * ca;
                if (!AllFin(Ac, Rraw)) return BlockedRec(Sliding, c, loc, NonFinite + "contact area or R_adhesion.", t);
                t.Add(new TraceEntry("A_c", Ac, "m²", "actual base area in compression (rigid contact solution)", "CES 158 §6.5.3 (undrained); EV-03 §10"));
                t.Add(new TraceEntry("c_ad,d", ca, "kPa", "engineer-supplied design undrained adhesion / c_u,d", "engineer input"));
                t.Add(new TraceEntry("R_adhesion,raw", Rraw, "kN", "A_c·c_u,d", "CES 158 §6.5.3 (undrained)"));
                bool gapExcluded = i.UndrainedInterfaceGapExcluded == true && !string.IsNullOrWhiteSpace(i.UndrainedInterfaceGapJustification);
                R = gapExcluded ? Rraw : Math.Min(Rraw, 0.4 * V);
                t.Add(new TraceEntry("R_cap", 0.4 * V, "kN", gapExcluded
                    ? "0.4·V_d cap inactive: water/air access to the interface excluded — " + i.UndrainedInterfaceGapJustification
                    : "0.4·V_d cap active (water or air may reach the interface; no justified exclusion)", "CES 158 §6.5.3; EV-03 §10"));
                t.Add(new TraceEntry("R_adhesion", R, "kN", gapExcluded ? "A_c·c_u,d" : "min(A_c·c_u,d, 0.4·V_d)", "CES 158 §6.5.3 (undrained)"));
            }
            if (passive)
            {
                double rp = i.DesignPassiveResistanceKN!.Value;
                if (!(Fin(rp) && rp >= 0)) return BlockedRec(Sliding, c, loc, "Design passive resistance must be finite and non-negative.", t);
                R += rp;
                if (!Fin(R)) return BlockedRec(Sliding, c, loc, NonFinite + "R_d.", t);
                t.Add(new TraceEntry("R_p,d", rp, "kN", $"DECLARED passive resistance (engineer input, not verified by KSD): {i.PassiveResistanceJustification}; provenance: {i.PassiveResistanceProvenance}", "engineer declaration"));
            }
            t.Add(new TraceEntry("R_d", R, "kN", "total design sliding resistance (each contribution once)", "ALG-C13"));
            var r = CheckResult.Evaluate(Sliding, Hd, R);   // final basis: the profile gate blocks it while P12 (PD-2) is unresolved
            if (r.Utilization.HasValue) t.Add(new TraceEntry("U", r.Utilization.Value.Value, "-", "H_d/R_d", "D1"));
            return Rec(Sliding, c, loc, r, t);
        }

        // ---------------------------------------------------------------- ALG-C14 EQU overturning
        /// <summary>
        /// Overturning about each base edge: E_dst ≤ E_stb. The structural action is taken as the combination gives it (already factored).
        /// R1-T3e (AUD-R1-005): the actions KSD adds use their own stabilising factors where they stabilise, whatever the combination declares:
        /// permanent (foundation, backfill, stem) × min(γ_G, γ_G,stb), variable (surcharge) × min(γ_Q, γ_Q,stb). The destabilising side is unchanged.
        /// </summary>
        private static IEnumerable<CalculationRecord> OverturningCheck(GeotechnicalCase c, GeotechnicalInput input)
        {
            var l = c.Loads;
            var rule = Rule(c.Situation, input);
            var bad = ActionsInvalid(l) ?? rule.Blocked;
            if (bad != null)
            {
                yield return BlockedRec(Overturning, c, "all edges", bad);
                yield break;
            }
            double gStb = rule.G, qStb = rule.Q;
            double L2 = l.L.Metre / 2, B2 = l.B.Metre / 2;
            var structural = l.Contributions.First(x => x.Name == "Structural action (vertical)");
            // structural action moment about the base centroid (incl. horizontal-force lever arms, D4), without its vertical lever
            var sM = StructuralMomentAtCentroid(l, structural);
            foreach (var (name, axisSign, isX) in new[] { ("edge x = +L/2", +1, true), ("edge x = −L/2", -1, true), ("edge y = +B/2", +1, false), ("edge y = −B/2", -1, false) })
            {
                double lever(double px, double py) => isX ? (L2 - axisSign * px) : (B2 - axisSign * py);   // distance inside the edge
                double dst = 0, stb = 0;
                var t = new List<TraceEntry> { ContactStatusEntry(l) };
                t.AddRange(StabilisingFactorEntries(rule));
                // vertical contributions (down +) at their positions; uplift is upward (negative)
                foreach (var ct in l.Contributions.Where(x => x.AddedToResultant))
                {
                    double arm = lever(ct.X, ct.Y);
                    bool stabilising = ct.DesignKN * arm >= 0;
                    double f = stabilising ? StabilisingFactor(ct, gStb, qStb) : ct.Factor;
                    double V = ct.Name == StructuralName ? ct.DesignKN : ct.CharacteristicKN * f;
                    double m = V * arm;          // > 0 stabilising
                    if (m >= 0) stb += m; else dst += -m;
                    t.Add(new TraceEntry($"M[{ct.Name}]", m, "kN·m", $"{V:R} kN × {arm:R} m (+ stabilising, − destabilising){FactorNote(ct, f, stabilising, rule)}", Source(ct, stabilising)));
                }
                // structural moment component tending to overturn about this edge
                double mOver = isX ? axisSign * sM.My : -axisSign * sM.Mx;
                if (mOver >= 0) dst += mOver; else stb += -mOver;
                t.Add(new TraceEntry("M[structural moment]", -mOver, "kN·m", "structural moment about the centroid incl. H·lever (D4); + stabilising", "FD-03 ETD-02/ETD-04"));
                if (!AllFin(dst, stb, mOver))
                {
                    yield return BlockedRec(Overturning, c, name, NonFinite + "stabilising/destabilising moment sums.", t);
                    continue;
                }
                t.Add(new TraceEntry("E_dst", dst, "kN·m", "Σ destabilising moments about the edge", "CES 141 §6.4.2 (EQU)"));
                t.Add(new TraceEntry("E_stb", stb, "kN·m", "Σ stabilising moments about the edge", "CES 141 §6.4.2 (EQU)"));
                var r = CheckResult.Evaluate(Overturning, dst, stb, CheckBasis.Screening);
                if (r.Utilization.HasValue) t.Add(new TraceEntry("U", r.Utilization.Value.Value, "-", "E_dst/E_stb", "D1"));
                yield return Rec(Overturning, c, name, r, t);
            }
        }

        // ---------------------------------------------------------------- R1-T3e stabilising factors (AUD-R1-005, PO decision 2026-12-29 19:35 (c))
        private const string StructuralName = "Structural action (vertical)";
        private const string SurchargeName = "Surcharge on backfill";
        private const string StbSource = "EN 1990 Table A1.2(A) recommended values; profile P45/P46 (TEST-ONLY until the CES wording is confirmed); PO decision 2026-12-29 19:35 (c)";

        private static bool IsKsdPermanent(LoadContribution ct) =>
            ct.Name == "Foundation concrete self-weight" || ct.Name == "Backfill weight" || ct.Name == FoundationLoadAccounting.StemWeightName;

        /// <summary>The factor on a STABILISING contribution: KSD's own for the actions it adds (never above the combination's); the structural
        /// action and the water uplift keep the combination's factor.</summary>
        private static double StabilisingFactor(LoadContribution ct, double gStb, double qStb) =>
            IsKsdPermanent(ct) ? Math.Min(ct.Factor, gStb) : ct.Name == SurchargeName ? Math.Min(ct.Factor, qStb) : ct.Factor;

        private static string FactorNote(LoadContribution ct, double f, bool stabilising, StabilisingRule rule)
        {
            if (ct.Name == StructuralName) return "; structural action as the combination gives it (already factored)";
            if (!IsKsdPermanent(ct) && ct.Name != SurchargeName) return $"; {ct.CharacteristicKN:R} kN × {f:R} (combination factor, destabilising side unchanged)";
            string kind = rule.Fundamental ? (IsKsdPermanent(ct) ? "γ_G,stb" : "γ_Q,stb") : "the seismic/accidental cap 1.0";
            return stabilising
                ? $"; stabilising: {ct.CharacteristicKN:R} kN × {f:R} (min(combination factor {ct.Factor:R}, {kind}))"
                : $"; destabilising: {ct.CharacteristicKN:R} kN × {f:R} (combination factor, unchanged)";
        }

        private static string Source(LoadContribution ct, bool stabilising) =>
            stabilising && (IsKsdPermanent(ct) || ct.Name == SurchargeName) ? "ALG-C14; R1-T3e" : "ALG-C14; imported EQU combination / declared factors";

        // ---------------------------------------------------------------- R1-T3f situation rule (PO decision 2026-12-29 20:15)
        /// <summary>Cap on the stabilising factors of seismic and accidental combinations (EN 1990 Table A1.3; CES wording NOT CONFIRMED).</summary>
        public const double SeismicAccidentalStabilisingCap = 1.0;
        private const string CapSource = "EN 1990 Table A1.3 (CES wording NOT CONFIRMED); PO decision 2026-12-29 20:15 (R1-T3f)";

        private static bool Known(DesignSituation s) => Enum.IsDefined(typeof(DesignSituation), s);

        /// <summary>The stabilising factors of one combination and why (shown in the trace and the report).</summary>
        private sealed class StabilisingRule
        {
            public bool Fundamental; public double G; public double Q; public string Situation = ""; public string? Blocked; public double Code;
        }

        /// <summary>
        /// R1-T3f: 0.9 / 0 (P45, P46) only for fundamental (persistent/transient) combinations, i.e. KSD's EQU class; seismic combinations
        /// keep their declared factors, capped at 1.0 on the stabilising side. A situation outside KSD's classes is treated as fundamental.
        /// KSD's classification has no accidental class: an accidental combination mapped as EQU is checked as fundamental (stricter).
        /// </summary>
        private static StabilisingRule Rule(DesignSituation s, GeotechnicalInput i)
        {
            if (s == DesignSituation.Seismic)
                return new StabilisingRule { Fundamental = false, G = SeismicAccidentalStabilisingCap, Q = SeismicAccidentalStabilisingCap, Code = 2,
                    Situation = "seismic combination: declared factors, capped at 1.0 on the stabilising side (EN 1990 Table A1.3)" };
            var r = new StabilisingRule { Fundamental = true, Code = Known(s) ? 1 : 9,
                Situation = Known(s) ? "fundamental (persistent/transient) EQU combination: γ_G,stb = min(γ_G, P45), γ_Q,stb = min(γ_Q, P46)"
                    : $"situation not recognised (value {(int)s}): treated as fundamental (persistent/transient), the safe direction: γ_G,stb = min(γ_G, P45), γ_Q,stb = min(γ_Q, P46)" };
            if (i.StabilisingPermanentFactor is double g && i.StabilisingVariableFactor is double q)
            {
                if (Fin(g) && Fin(q) && g >= 0 && q >= 0) { r.G = g; r.Q = q; }
                else r.Blocked = "Stabilising factors γ_G,stb (P45) and γ_Q,stb (P46) must be finite and non-negative.";
            }
            else r.Blocked = i.StabilisingFactorsBlocked ?? "Stabilising factors γ_G,stb (P45) and γ_Q,stb (P46) were not supplied (R1-T3e, AUD-R1-005).";
            return r;
        }

        private static IEnumerable<TraceEntry> StabilisingFactorEntries(StabilisingRule r) => r.Fundamental
            ? new[]
            {
                new TraceEntry("situation", r.Code, "-", r.Situation + " [1 = fundamental EQU, 9 = not recognised, treated as fundamental]", "PO decision 2026-12-29 20:15 (R1-T3f)"),
                new TraceEntry("gamma_G,stb", r.G, "-", "factor on the stabilising permanent actions added by KSD (foundation, backfill, stem): min(γ_G of the combination, P45)", StbSource),
                new TraceEntry("gamma_Q,stb", r.Q, "-", "factor on the stabilising variable actions added by KSD (surcharge): min(γ_Q of the combination, P46)", StbSource),
            }
            : new[]
            {
                new TraceEntry("situation", r.Code, "-", r.Situation + " [2 = seismic]", "PO decision 2026-12-29 20:15 (R1-T3f)"),
                new TraceEntry("gamma_G,stb", r.G, "-", "cap on the stabilising permanent actions added by KSD: min(γ_G of the combination, 1.0)", CapSource),
                new TraceEntry("gamma_Q,stb", r.Q, "-", "cap on the stabilising variable actions added by KSD: min(γ_Q of the combination, 1.0)", CapSource),
            };

        /// <summary>Structural action moment about the base centroid minus the lever of its own vertical force.</summary>
        private static (double Mx, double My) StructuralMomentAtCentroid(LoadAccountingResult l, LoadContribution s)
        {
            // EffectiveResultant moment about the centroid = Σ r×F of all added actions + applied moments. Remove the
            // vertical levers of every added vertical contribution (they are taken explicitly about each edge):
            // r × F for F = (0, 0, −V) at (x, y): Mx = −y·V, My = x·V.
            double Mx = l.EffectiveResultant.M.KNm.X, My = l.EffectiveResultant.M.KNm.Y;
            foreach (var ct in l.Contributions.Where(x => x.AddedToResultant))
            {
                double V = ct.DesignKN;
                Mx -= -ct.Y * V; My -= ct.X * V;
            }
            return (Mx, My);
        }

        // ---------------------------------------------------------------- ALG-C14 UPL uplift
        private static CalculationRecord UpliftCheck(GeotechnicalCase c, GeotechnicalInput i)
        {
            string loc = "vertical equilibrium";
            var l = c.Loads;
            var rule = Rule(c.Situation, i);
            var bad = ActionsInvalid(l) ?? rule.Blocked;
            if (bad != null) return BlockedRec(Uplift, c, loc, bad);
            double gStb = rule.G, qStb = rule.Q;
            double dst = 0, stb = 0;
            var t = new List<TraceEntry> { ContactStatusEntry(l) };
            t.AddRange(StabilisingFactorEntries(rule));
            foreach (var ct in l.Contributions.Where(x => x.AddedToResultant))
            {
                bool stabilising = ct.DesignKN >= 0;
                double f = stabilising ? StabilisingFactor(ct, gStb, qStb) : ct.Factor;
                double V = ct.Name == StructuralName ? ct.DesignKN : ct.CharacteristicKN * f;
                if (V >= 0) stb += V; else dst += -V;
                t.Add(new TraceEntry($"V[{ct.Name}]", V, "kN", "design vertical (down +)" + FactorNote(ct, f, stabilising, rule), Source(ct, stabilising)));
            }
            if (i.UpliftAdditionalResistanceKN.HasValue)
            {
                double rd = i.UpliftAdditionalResistanceKN.Value;
                if (string.IsNullOrWhiteSpace(i.UpliftAdditionalResistanceJustification) || string.IsNullOrWhiteSpace(i.UpliftAdditionalResistanceProvenance))
                    return BlockedRec(Uplift, c, loc, "Declared additional uplift resistance requires an explicit justification and a documented design-basis provenance.", t);
                if (!(Fin(rd) && rd >= 0)) return BlockedRec(Uplift, c, loc, "Additional uplift resistance must be finite and non-negative.", t);
                stb += rd;
                t.Add(new TraceEntry("R_d", rd, "kN", $"DECLARED additional resistance (engineer input, not verified by KSD): {i.UpliftAdditionalResistanceJustification}; provenance: {i.UpliftAdditionalResistanceProvenance}", "engineer declaration"));
            }
            if (!AllFin(dst, stb)) return BlockedRec(Uplift, c, loc, NonFinite + "uplift balance.", t);
            t.Add(new TraceEntry("V_dst", dst, "kN", "Σ upward design actions (water uplift, structural tension)", "ALG-C14"));
            t.Add(new TraceEntry("G_stb+R_d", stb, "kN", "Σ downward design actions + justified resistance", "ALG-C14"));
            var r = CheckResult.Evaluate(Uplift, dst, stb, CheckBasis.Screening);
            if (r.Utilization.HasValue) t.Add(new TraceEntry("U", r.Utilization.Value.Value, "-", "V_dst/(G_stb + R_d)", "D1"));
            return Rec(Uplift, c, loc, r, t);
        }
    }
}
