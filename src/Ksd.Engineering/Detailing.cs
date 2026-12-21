using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Concrete
{
    /// <summary>
    /// Finite bar arrangement of a uniform layer across a width (FD-03 ETD-06; ADV-01 ALG-C30):
    /// n = floor((W − 2c − φ)/s) + 1 bars at the nominal spacing, actual A_s = n·πφ²/4.
    /// </summary>
    public sealed class BarArrangement
    {
        private BarArrangement(BarLayer layer, double widthMm, double sideCoverMm, int count)
        {
            Layer = layer; WidthMm = widthMm; SideCoverMm = sideCoverMm; Count = count;
        }

        public BarLayer Layer { get; }
        public double WidthMm { get; }
        public double SideCoverMm { get; }
        public int Count { get; }
        public double BarAreaMm2 => Math.PI * Layer.DiameterMm * Layer.DiameterMm / 4;
        public double TotalAreaMm2 => Count * BarAreaMm2;
        /// <summary>Actual area per metre of width = n·A_bar/W.</summary>
        public double AreaPerMetre => TotalAreaMm2 / WidthMm * 1000;
        /// <summary>Equivalent spacing W/n giving the actual area per metre (used for RC03/RC04/RC06).</summary>
        public double EquivalentSpacingMm => WidthMm / Count;
        /// <summary>Distance from the concrete edge to the centre of the outermost bars on each side.</summary>
        public double EdgeDistanceMm => (WidthMm - (Count - 1) * Layer.SpacingMm) / 2;

        /// <summary>Null when fewer than two bars fit inside the side covers.</summary>
        public static BarArrangement? For(BarLayer layer, double widthMm, double sideCoverMm)
        {
            if (layer == null) throw new ArgumentNullException(nameof(layer));
            double net = widthMm - 2 * sideCoverMm - layer.DiameterMm;
            if (double.IsNaN(net) || double.IsInfinity(net) || net < 0) return null;
            int n = (int)Math.Floor(net / layer.SpacingMm + 1e-9) + 1;
            return n < 2 ? null : new BarArrangement(layer, widthMm, sideCoverMm, n);
        }
    }

    /// <summary>Casting condition of a face for the cover rules (B10; CES 149 §4.4.1.3(4)).</summary>
    public enum CastingCondition { NotDeclared, Formwork, PreparedGround, AgainstSoil }

    /// <summary>Load duration for crack control (k_t) (B8; CES 149 §7.3.4(2)).</summary>
    public enum CrackLoadDuration { NotDeclared, ShortTerm, LongTerm }

    /// <summary>
    /// Engineer inputs for cover, spacing, anchorage, laps and crack control. Every value is project- or exposure-specific and has
    /// no default in KSD: a missing value makes the dependent check NOT VERIFIED or BLOCKED (never assumed).
    /// </summary>
    public sealed class DetailingInput
    {
        /// <summary>c_min,dur (mm) for the exposure and structural class, including Δc_dur,γ − Δc_dur,st − Δc_dur,add (B10; CES 149 §4.4.1.2).</summary>
        public double? MinCoverDurabilityMm { get; set; }
        /// <summary>Allowance for deviation Δc_dev (mm) (B10; CES 149 §4.4.1.3).</summary>
        public double? CoverDeviationMm { get; set; }
        /// <summary>Exposure class (B8/B10). Required for the cover and crack checks.</summary>
        public string? ExposureClass { get; set; }
        /// <summary>Structural class (B10; CES 149 Table 4.3N). Required for the cover check.</summary>
        public string? StructuralClass { get; set; }
        /// <summary>Casting condition of the bottom face (B10). Top face: formwork / free surface.</summary>
        public CastingCondition BottomCasting { get; set; } = CastingCondition.NotDeclared;
        /// <summary>Special minimum cover (mm) with its reason (fire, abrasion, uneven surface) (B10). Optional.</summary>
        public double? SpecialMinimumCoverMm { get; set; }
        public string? SpecialMinimumCoverReason { get; set; }
        /// <summary>Maximum aggregate size d_g (mm) for the clear-spacing rule (B9).</summary>
        public double? AggregateSizeMm { get; set; }
        /// <summary>Limiting crack width w_max (mm) for the exposure class, with provenance (B8). P22 table is pending verification.</summary>
        public double? CrackWidthLimitMm { get; set; }
        public string? CrackWidthLimitProvenance { get; set; }
        /// <summary>False only with a documented justification (B8 explicit not-required rule): RC11 NOT APPLICABLE.</summary>
        public bool? CrackControlRequired { get; set; }
        public string? CrackNotRequiredJustification { get; set; }
        public CrackLoadDuration CrackLoadDuration { get; set; } = CrackLoadDuration.NotDeclared;
        /// <summary>Effective concrete modulus for the SLS cracked section (GPa); null → E_cm (CES 149 Table 3.1, short-term).</summary>
        public double? EffectiveConcreteModulusGPa { get; set; }
        /// <summary>
        /// f_ctk,0.05 (MPa) (B7). The tabulated profile value P18 is pending controlled verification, so R1 uses only an engineer value
        /// with justification and provenance; there is no formula fallback.
        /// </summary>
        public double? CharacteristicTensileStrength5MPa { get; set; }
        public string? TensileStrengthJustification { get; set; }
        public string? TensileStrengthProvenance { get; set; }
        /// <summary>Column or wall starter bar diameter (mm) and straight embedment available in the footing (mm).</summary>
        public double? StarterBarDiameterMm { get; set; }
        public double? StarterEmbedmentMm { get; set; }
        /// <summary>Top bars required as tension reinforcement (B6). Null: derived from hogging in the ULS combinations by the pipeline.</summary>
        public bool? TopBarsRequired { get; set; }
        /// <summary>Laps in the footing bars (B6). Null → lap declaration missing (NOT VERIFIED); false → NOT APPLICABLE.</summary>
        public bool? LapsPresent { get; set; }
        public double? LapLengthProvidedMm { get; set; }
        /// <summary>Percentage of bars lapped within 0.65 l0 (ρ1, %). Null → α6 = 1.5 (conservative).</summary>
        public double? LapPercentageLapped { get; set; }
        /// <summary>Hooked or bent bar ends: treated as straight (α1 = 1), conservative (B6).</summary>
        public bool BarEndsHooked { get; set; }
        /// <summary>
        /// EV-04C-I01: RC04 tension-steel eligibility method. ActualStress = Method B (controlled candidate, falls back to Method A
        /// wherever it is not validated); FullYield = Method A only (conservative reference).
        /// </summary>
        public Concrete.ShearEligibilityMethod ShearEligibility { get; set; } = Concrete.ShearEligibilityMethod.ActualStress;
        /// <summary>EV-04C-I01: engineer declaration that the bottom bars are in poor bond (η1 = 0.7) for RC04 eligibility and RC12. Default good bond.</summary>
        public bool BottomBarsPoorBond { get; set; }
    }

    /// <summary>
    /// Reinforcement limits, cover, spacing, anchorage, laps, crack control and local bearing for F01/F02 footings
    /// (FD-05 RC02/RC10/RC11/RC12/RC13; ADV-01 ALG-C26, C27, C29, C30; owner decisions B4–B10).
    /// Every code coefficient is a profile parameter (P17–P40). In the seed profile they are PENDING VERIFICATION (null), so each
    /// method returns BLOCKED naming them; benchmarks use test profiles. Engineer inputs that are missing give NOT VERIFIED.
    /// Where all inputs and parameters are present the final basis is used, and the profile gate then reports NOT VERIFIED while
    /// any parameter is provisional (never a final PASS before controlled verification).
    /// </summary>
    public static class Detailing
    {
        public const string CoverCheckId = "RC02-COVER";
        public const string LimitsCheckId = "RC13-REINF-LIMITS";
        public const string SpacingCheckId = "RC12-SPACING";
        public const string AnchorageCheckId = "RC12-ANCHORAGE";
        public const string CrackCheckId = "RC11-CRACK-WIDTH";
        public const string LocalBearingCheckId = "RC10-LOCAL-BEARING";
        public const double EsMPa = 200000;
        /// <summary>FD-05 §8 bar catalogue and spacing range: an editable preference only (B9), never a code limit.</summary>
        public static readonly IReadOnlyList<double> ProjectBarDiameters = new double[] { 12, 14, 16, 20, 24, 32 };
        public const double ProjectSpacingMinMm = 100, ProjectSpacingMaxMm = 250, ProjectSpacingStepMm = 50;

        private const string Na = "n/a";
        private static bool Fin(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        private static CalculationRecord Rec(string id, string lc, string loc, List<TraceEntry> t, double? demand, double? resistance, List<string> missing)
        {
            if (demand.HasValue && resistance.HasValue && Fin(demand.Value) && Fin(resistance.Value))
                return new CalculationRecord(missing.Count == 0
                    ? CheckResult.Evaluate(id, demand.Value, resistance.Value)            // final basis; the profile gate applies parameter status
                    : CheckResult.ScreeningWithOpenItems(id, demand.Value, resistance.Value, missing), lc, loc, t);
            return new CalculationRecord(CheckResult.Evaluate(id, null, null, CheckBasis.Screening,
                missingInputs: missing.Count > 0 ? missing : new List<string> { "demand or resistance not computable" }), lc, loc, t);
        }

        private static CalculationRecord Blocked(string id, string lc, string loc, string why, IEnumerable<TraceEntry>? t = null) =>
            new CalculationRecord(CheckResult.Evaluate(id, null, null, blockedReason: why), lc, loc, t ?? Array.Empty<TraceEntry>());

        private static CalculationRecord NotApp(string id, string lc, string loc, string why, IEnumerable<TraceEntry>? t = null) =>
            new CalculationRecord(CheckResult.NotApplicable(id, why), lc, loc, t ?? Array.Empty<TraceEntry>());

        private static TraceEntry P(CodeProfile profile, string id, string symbol, string unit, string what) =>
            new TraceEntry(symbol, profile.ValueOf(id)!.Value, unit, $"{what} ({id})", $"{profile.ProfileId} {profile.Version} {id}");

        private static IEnumerable<(string Name, FaceReinforcement Face, LayerDirection Dir, BarLayer Layer)> Layers(ReinforcementLayout lay)
        {
            foreach (var (name, f) in new[] { ("bottom", lay.Bottom), ("top", lay.Top) })
            {
                if (f == null) continue;
                yield return (name, f, LayerDirection.X, f.BarsX);
                yield return (name, f, LayerDirection.Y, f.BarsY);
            }
        }

        /// <summary>Bars spanning X are distributed across B; bars spanning Y across L. Side cover = face cover (assumption, traced).</summary>
        public static BarArrangement? Arrange(FaceReinforcement face, LayerDirection dir, Length L, Length B) =>
            BarArrangement.For(dir == LayerDirection.X ? face.BarsX : face.BarsY, (dir == LayerDirection.X ? B : L).Millimetre, face.Cover.Millimetre);

        /// <summary>
        /// The single constructible arrangement used by every calculation (PM finding 6): each layer's spacing is replaced by the equivalent
        /// spacing W/n of its finite arrangement (actual A_s). Null if a layer does not fit or the two mats do not fit in the thickness.
        /// </summary>
        public static ReinforcementLayout? WithActualArrangement(ReinforcementLayout lay, Length L, Length B)
        {
            FaceReinforcement? Conv(FaceReinforcement? f)
            {
                if (f == null) return null;
                var ax = Arrange(f, LayerDirection.X, L, B); var ay = Arrange(f, LayerDirection.Y, L, B);
                if (ax == null || ay == null) return null;
                return new FaceReinforcement(f.Cover, new BarLayer(f.BarsX.DiameterMm, ax.EquivalentSpacingMm), new BarLayer(f.BarsY.DiameterMm, ay.EquivalentSpacingMm), f.Outer);
            }
            if (!(VerticalClearMm(lay) > 0)) return null;
            var bottom = Conv(lay.Bottom);
            if (bottom == null) return null;
            var top = Conv(lay.Top);
            if (lay.Top != null && top == null) return null;
            return new ReinforcementLayout(lay.Thickness, bottom, top);
        }

        /// <summary>Clear vertical space between the bottom and top mats: h − (c_b + φ_bx + φ_by) − (c_t + φ_tx + φ_ty) (top omitted when absent).</summary>
        public static double VerticalClearMm(ReinforcementLayout lay)
        {
            double used = lay.Bottom.Cover.Millimetre + lay.Bottom.BarsX.DiameterMm + lay.Bottom.BarsY.DiameterMm;
            if (lay.Top != null) used += lay.Top.Cover.Millimetre + lay.Top.BarsX.DiameterMm + lay.Top.BarsY.DiameterMm;
            return lay.Thickness.Millimetre - used;
        }

        private static string? Fck(double fckv) =>
            !(fckv > 0) || !Fin(fckv) || fckv > 50 ? "f_ck must be finite, positive and ≤ 50 MPa (f_ctm and E_cm expressions)." : null;

        // ---------------------------------------------------------------- RC13 limits (B4/B5)
        /// <summary>
        /// B4: A_s,min = max(P39·f_ctm/f_yk, P40)·b·d per layer and direction with the actual arrangement and actual d (no universal 0.2 %).
        /// B5: A_s,max = P19·A_c per direction (bottom + top), applied only through the profile parameter. The top layer is checked only
        /// when it is required tension reinforcement; otherwise it is NOT APPLICABLE with the reason stated.
        /// </summary>
        public static CalculationSet ReinforcementLimits(ReinforcementLayout lay, Length L, Length B, Stress fck, CodeProfile profile, string lc, bool topRequired = false)
        {
            var list = new List<CalculationRecord>();
            if (!Params.TryGet(profile, new[] { "P05", "P19", "P39", "P40" }, out var p, out var blocked))
                return new CalculationSet(new[] { Blocked(LimitsCheckId, lc, Na, blocked!) });
            double fckv = fck.Megapascal, fyk = p["P05"], h = lay.Thickness.Millimetre;
            if (Fck(fckv) is string bad) return new CalculationSet(new[] { Blocked(LimitsCheckId, lc, Na, bad) });
            double fctm = ConcreteStrength.Fctm(fckv);
            var asTotal = new Dictionary<LayerDirection, double> { [LayerDirection.X] = 0, [LayerDirection.Y] = 0 };
            foreach (var (name, face, dir, layer) in Layers(lay))
            {
                string loc = $"{name} bars spanning {dir} (A_s,min)";
                var arr = Arrange(face, dir, L, B);
                double d = face.EffectiveDepthMm(dir, h);
                if (arr == null || !(d > 0)) { list.Add(Blocked(LimitsCheckId, lc, loc, arr == null ? "Fewer than two bars fit inside the side covers." : "Effective depth must be positive.")); continue; }
                asTotal[dir] += arr.TotalAreaMm2;
                var t = new List<TraceEntry>
                {
                    new TraceEntry("n_bars", arr.Count, "-", "floor((W − 2c − φ)/s) + 1", "ALG-C30"),
                    new TraceEntry("b_t", arr.WidthMm, "mm", "distribution width", "geometry"),
                    new TraceEntry("A_s,prov", arr.TotalAreaMm2, "mm²", "n·πφ²/4 (actual arrangement)", "ALG-C30"),
                    new TraceEntry("d", d, "mm", "actual layer-order effective depth", "E06 §3"),
                    new TraceEntry("f_ctm", fctm, "MPa", ConcreteStrength.Basis(fckv), "CES 149 Table 3.1"),
                    P(profile, "P39", "k_min", "-", "A_s,min coefficient"),
                    P(profile, "P40", "rho_min,floor", "-", "A_s,min floor"),
                };
                if (name == "top" && !topRequired)
                {
                    list.Add(NotApp(LimitsCheckId, lc, loc, "Top layer is not required tension reinforcement (no hogging in the ULS combinations and not declared required); RC03 governs any hogging capacity.", t));
                    continue;
                }
                double asMin = Math.Max(p["P39"] * fctm / fyk, p["P40"]) * arr.WidthMm * d;
                t.Add(new TraceEntry("A_s,min", asMin, "mm²", "max(k_min·f_ctm/f_yk, ρ_floor)·b_t·d", "CES 149 §9.2.1.1(1); B4"));
                list.Add(Rec(LimitsCheckId, lc, loc, t, asMin, arr.TotalAreaMm2, new List<string>()));
            }
            foreach (var dir in new[] { LayerDirection.X, LayerDirection.Y })
            {
                double width = (dir == LayerDirection.X ? B : L).Millimetre, ac = width * h, asMax = p["P19"] * ac;
                var t = new List<TraceEntry>
                {
                    new TraceEntry("A_c", ac, "mm²", "W·h (section across the bars spanning " + dir + ")", "geometry"),
                    P(profile, "P19", "k_max", "-", "A_s,max ratio"),
                    new TraceEntry("A_s,max", asMax, "mm²", "k_max·A_c", "CES 149 §9.2.1.1(3); B5"),
                    new TraceEntry("A_s,tot", asTotal[dir], "mm²", "bottom + top bars spanning " + dir, "actual arrangement"),
                };
                list.Add(Rec(LimitsCheckId, lc, $"bars spanning {dir} (A_s,max)", t, asTotal[dir], asMax, new List<string>()));
            }
            return new CalculationSet(list);
        }

        // ---------------------------------------------------------------- RC02 cover (B10)
        /// <summary>
        /// B10: c_min = max(c_min,b = φ, c_min,dur, special minimum, 10 mm); c_nom,req = c_min + Δc_dev; the bottom face cast on prepared
        /// ground or against soil also needs c_nom ≥ P29 / P30. Provided cover below the requirement is a FAIL and cannot be waived by a
        /// smaller project cover (P17 is a preference). Exposure class, structural class, Δc_dev and the casting condition are required inputs.
        /// </summary>
        public static CalculationSet Cover(ReinforcementLayout lay, DetailingInput input, string lc, CodeProfile? profile = null)
        {
            var list = new List<CalculationRecord>();
            foreach (var (name, face) in new[] { ("bottom", lay.Bottom), ("top", lay.Top) })
            {
                if (face == null) continue;
                var outer = face.Outer == LayerDirection.X ? face.BarsX : face.BarsY;
                double c = face.Cover.Millimetre, cb = outer.DiameterMm;
                var t = new List<TraceEntry>
                {
                    new TraceEntry("c_prov", c, "mm", "provided cover to the outer bar", "input"),
                    new TraceEntry("c_min,b", cb, "mm", "bar diameter (single bars, bond)", "CES 149 Table 4.2; B10"),
                };
                if (profile != null && profile.ValueOf("P17") is double pref) t.Add(new TraceEntry("c_pref", pref, "mm", "project cover preference (P17); not a code minimum, cannot waive c_nom,req", "FD-05 §8; B10"));
                var missing = new List<string>();
                if (string.IsNullOrWhiteSpace(input.ExposureClass)) missing.Add("exposure class (B10)");
                if (string.IsNullOrWhiteSpace(input.StructuralClass)) missing.Add("structural class (B10)");
                if (!(input.MinCoverDurabilityMm >= 0)) missing.Add("c_min,dur for the exposure and structural class (B10)");
                if (!(input.CoverDeviationMm >= 0)) missing.Add("Δc_dev (B10)");
                if (input.SpecialMinimumCoverMm.HasValue && (!(input.SpecialMinimumCoverMm >= 0) || string.IsNullOrWhiteSpace(input.SpecialMinimumCoverReason)))
                    missing.Add("special minimum cover reason / valid value (B10)");
                var casting = name == "bottom" ? input.BottomCasting : CastingCondition.Formwork;
                if (casting == CastingCondition.NotDeclared) missing.Add("bottom-face casting condition (formwork, prepared ground, against soil) (B10)");
                double? castMin = null;
                if (casting == CastingCondition.PreparedGround || casting == CastingCondition.AgainstSoil)
                {
                    string pid = casting == CastingCondition.PreparedGround ? "P29" : "P30";
                    var v = profile == null ? null : (profile.Contains(pid) ? profile.ValueOf(pid) : null);
                    if (v == null) { list.Add(Blocked(CoverCheckId, lc, name + " face", $"Cast-against-ground minimum {pid} ({casting}) is unresolved in the code profile (B10; pending CES 149 §4.4.1.3(4) verification).", t)); continue; }
                    castMin = v.Value;
                    t.Add(P(profile!, pid, "c_nom,cast", "mm", casting == CastingCondition.PreparedGround ? "minimum cover cast on prepared ground" : "minimum cover cast against soil"));
                }
                double? req = null;
                if (input.MinCoverDurabilityMm >= 0 && input.CoverDeviationMm >= 0)
                {
                    double special = input.SpecialMinimumCoverMm >= 0 ? input.SpecialMinimumCoverMm!.Value : 0;
                    double cmin = Math.Max(Math.Max(Math.Max(cb, input.MinCoverDurabilityMm!.Value), special), 10);
                    req = Math.Max(cmin + input.CoverDeviationMm!.Value, castMin ?? 0);
                    t.Add(new TraceEntry("c_min,dur", input.MinCoverDurabilityMm.Value, "mm", $"engineer input ({input.ExposureClass ?? "exposure ?"}, {input.StructuralClass ?? "class ?"})", "CES 149 §4.4.1.2; B10"));
                    if (special > 0) t.Add(new TraceEntry("c_min,special", special, "mm", input.SpecialMinimumCoverReason ?? "", "B10"));
                    t.Add(new TraceEntry("c_min", cmin, "mm", "max(c_min,b, c_min,dur, c_special, 10 mm)", "CES 149 §4.4.1.2(2)"));
                    t.Add(new TraceEntry("dc_dev", input.CoverDeviationMm.Value, "mm", "engineer input", "CES 149 §4.4.1.3"));
                    t.Add(new TraceEntry("c_nom,req", req.Value, "mm", "max(c_min + Δc_dev, c_nom,cast)", "B10"));
                }
                // A cover shortfall is a FAIL even while other inputs are open (not waivable).
                if (req.HasValue && c < req.Value - 1e-9)
                    list.Add(new CalculationRecord(CheckResult.Evaluate(CoverCheckId, req.Value, c), lc, name + " face", t));
                else list.Add(Rec(CoverCheckId, lc, name + " face", t, req, c, missing));
            }
            return new CalculationSet(list);
        }

        // ---------------------------------------------------------------- RC12 spacing (B9)
        /// <summary>
        /// B9: clear spacing s − φ ≥ max(P26·φ, d_g + P27, 20 mm); s ≤ s_max = min(P23·h, P24); φ ≥ φ_min = P25; vertical fit of the mats.
        /// The bar catalogue and spacing range (FD-05 §8) are preferences only and are traced, never a FAIL or open item.
        /// R1-T3a (AUD-R1-018, PM conservative default, PO to confirm): with an F01 <paramref name="column"/>, one more record per bottom layer,
        /// "column zone": the bars crossing the column zone (column face + d on each side) need s ≤ s_max,col = min(P43·h, P44), CES 149
        /// §9.3.1.1(3) (concentrated load). A layer is uniform, so the bars crossing the zone have the layer spacing s. The records above are
        /// computed exactly as before; top bars and F02 (no column) get no zone record.
        /// </summary>
        public static CalculationSet Spacing(ReinforcementLayout lay, Length L, Length B, DetailingInput input, string lc, CodeProfile? profile = null, ColumnFootprint? column = null)
        {
            var list = new List<CalculationRecord>();
            if (profile == null) return new CalculationSet(new[] { Blocked(SpacingCheckId, lc, Na, "Code profile required (B9).") });
            if (column != null && !Params.TryGet(profile, new[] { "P43", "P44" }, out _, out var zoneBlocked))
                return new CalculationSet(new[] { Blocked(SpacingCheckId, lc, Na, zoneBlocked!) });
            if (!Params.TryGet(profile, new[] { "P23", "P24", "P25", "P26", "P27" }, out var p, out var blocked))
                return new CalculationSet(new[] { Blocked(SpacingCheckId, lc, Na, blocked!) });
            double h = lay.Thickness.Millimetre, vClear = VerticalClearMm(lay);
            if (!(vClear > 0))
                return new CalculationSet(new[] { Blocked(SpacingCheckId, lc, "mats in thickness", $"Bottom and top mats do not fit in the thickness (clear {vClear:0.#} mm).") });
            double smax = Math.Min(p["P23"] * h, p["P24"]);
            foreach (var (name, face, dir, layer) in Layers(lay))
            {
                string loc = $"{name} bars spanning {dir}";
                var arr = Arrange(face, dir, L, B);
                if (arr == null) { list.Add(Blocked(SpacingCheckId, lc, loc, "Fewer than two bars fit inside the side covers.")); continue; }
                double phi = layer.DiameterMm, s = layer.SpacingMm, clear = s - phi;
                bool catBar = ProjectBarDiameters.Any(x => Math.Abs(x - phi) < 1e-9);
                double steps = (s - ProjectSpacingMinMm) / ProjectSpacingStepMm;
                bool catSpacing = s >= ProjectSpacingMinMm - 1e-9 && s <= ProjectSpacingMaxMm + 1e-9 && Math.Abs(steps - Math.Round(steps)) < 1e-9;
                var t = new List<TraceEntry>
                {
                    new TraceEntry("phi", phi, "mm", "bar diameter", "input"),
                    new TraceEntry("s", s, "mm", "centre spacing", "input"),
                    new TraceEntry("n_bars", arr.Count, "-", "floor((W − 2c − φ)/s) + 1", "ALG-C30"),
                    new TraceEntry("edge_distance", arr.EdgeDistanceMm, "mm", "edge to outermost bar centre", "ALG-C30"),
                    new TraceEntry("s_clear", clear, "mm", "s − φ", "ALG-C30"),
                    new TraceEntry("h_clear,mats", vClear, "mm", "vertical clear space between mats", "constructibility"),
                    new TraceEntry("catalogue_preference", catBar && catSpacing ? 1 : 0, "-", "FD-05 §8 preference only (B9)", "FD-05 §8"),
                    P(profile, "P23", "k_smax", "-", "s_max factor × h"),
                    P(profile, "P24", "s_max,cap", "mm", "s_max cap"),
                    new TraceEntry("s_max", smax, "mm", "min(k_smax·h, s_max,cap)", "CES 149 §9.3.1.1(3); B9"),
                    P(profile, "P25", "phi_min", "mm", "minimum bar diameter"),
                };
                if (!(clear > 0)) { list.Add(Blocked(SpacingCheckId, lc, loc, "Bars overlap (s ≤ φ).", t)); continue; }
                var us = new List<(double U, double D, double R)> { (s / smax, s, smax), (p["P25"] / phi, p["P25"], phi) };
                var missing = new List<string>();
                if (input.AggregateSizeMm > 0)
                {
                    double req = Math.Max(Math.Max(p["P26"] * phi, input.AggregateSizeMm!.Value + p["P27"]), 20);
                    t.Add(new TraceEntry("d_g", input.AggregateSizeMm.Value, "mm", "engineer input", "B9"));
                    t.Add(P(profile, "P26", "k1", "-", "clear spacing factor × φ"));
                    t.Add(P(profile, "P27", "k2", "mm", "clear spacing aggregate allowance"));
                    t.Add(new TraceEntry("s_clear,min", req, "mm", "max(k1·φ, d_g + k2, 20 mm)", "CES 149 §8.2(2); B9"));
                    us.Add((req / clear, req, clear));
                }
                else missing.Add("maximum aggregate size d_g (B9)");
                var gov = us.OrderByDescending(x => x.U).First();
                t.Add(new TraceEntry("U", gov.U, "-", "max(s/s_max, φ_min/φ, s_clear,min/s_clear)", "B9"));
                if (gov.U > 1 + 1e-12) list.Add(new CalculationRecord(CheckResult.Evaluate(SpacingCheckId, gov.D, gov.R), lc, loc, t));
                else list.Add(Rec(SpacingCheckId, lc, loc, t, gov.D, gov.R, missing));
            }
            if (column != null) list.AddRange(ColumnZoneSpacing(lay, L, B, column, lc, profile));
            return new CalculationSet(list);
        }

        /// <summary>R1-T3a (AUD-R1-018): s ≤ min(P43·h, P44) for the bottom bars crossing the column zone, one record per bottom layer.</summary>
        private static IEnumerable<CalculationRecord> ColumnZoneSpacing(ReinforcementLayout lay, Length L, Length B, ColumnFootprint column, string lc, CodeProfile profile)
        {
            double h = lay.Thickness.Millimetre, k = profile.ValueOf("P43")!.Value, cap = profile.ValueOf("P44")!.Value, smaxCol = Math.Min(k * h, cap);
            foreach (var dir in new[] { LayerDirection.X, LayerDirection.Y })
            {
                var face = lay.Bottom; var layer = dir == LayerDirection.X ? face.BarsX : face.BarsY;
                string loc = $"bottom bars spanning {dir}, column zone (CES 149 §9.3.1.1(3): s ≤ min({k:0.##}h, {cap:0.#} mm) under concentrated load)";
                var arr = Arrange(face, dir, L, B);
                if (arr == null) { yield return Blocked(SpacingCheckId, lc, loc, "Fewer than two bars fit inside the side covers."); continue; }
                double s = layer.SpacingMm, d = face.EffectiveDepthMm(dir, h);
                // bars spanning X lie across B (y): zone Cy + 2d about Y0; bars spanning Y lie across L (x): zone Cx + 2d about X0
                double half = (dir == LayerDirection.X ? column.Cy.Millimetre : column.Cx.Millimetre) / 2 + d;
                double c0 = dir == LayerDirection.X ? column.Y0.Millimetre : column.X0.Millimetre;
                double w = arr.WidthMm, lo = Math.Max(-w / 2, c0 - half), hi = Math.Min(w / 2, c0 + half);
                int inZone = Enumerable.Range(0, arr.Count).Select(i => -w / 2 + arr.EdgeDistanceMm + i * s).Count(x => x >= lo - 1e-9 && x <= hi + 1e-9);
                var t = new List<TraceEntry>
                {
                    new TraceEntry("phi", layer.DiameterMm, "mm", "bar diameter", "input"),
                    new TraceEntry("s", s, "mm", "centre spacing (uniform layer: also the spacing of the bars crossing the column zone)", "input"),
                    new TraceEntry("d", d, "mm", $"effective depth of the bottom bars spanning {dir}", "E06 §3"),
                    new TraceEntry("w_col,zone", Math.Max(0, hi - lo), "mm", "column zone across the bars: column face + d on each side, inside the footing", "AUD-R1-018; R1-T3a"),
                    new TraceEntry("n_col,zone", inZone, "-", "bars crossing the column zone", "AUD-R1-018; R1-T3a"),
                    P(profile, "P43", "k_smax,col", "-", "s_max factor × h, concentrated load"),
                    P(profile, "P44", "s_max,col,cap", "mm", "s_max cap, concentrated load"),
                    new TraceEntry("s_max,col", smaxCol, "mm", "min(k_smax,col·h, s_max,col,cap)", "CES 149 §9.3.1.1(3) (EN 1992-1-1 §9.3.1.1(3)): areas with concentrated loads; AUD-R1-018 (PM conservative default, PO to confirm)"),
                    new TraceEntry("U", s / smaxCol, "-", "s/s_max,col", "CES 149 §9.3.1.1(3)"),
                };
                yield return new CalculationRecord(CheckResult.Evaluate(SpacingCheckId, s, smaxCol), lc, loc, t);
            }
        }

        // ---------------------------------------------------------------- RC12 anchorage (B6, B7)
        internal sealed class Bond
        {
            public double Fctk, Fctd, FbdGood, Fyd;
            public string Source = "";
            public double Fbd(bool good) => good ? FbdGood : 0.7 * FbdGood;
        }

        internal static string? BondOf(CodeProfile profile, Stress fck, DetailingInput input, out Bond bond)
        {
            bond = new Bond();
            if (!Params.TryGet(profile, new[] { "P02", "P03", "P04", "P05" }, out var p, out var blocked)) return blocked;
            if (Fck(fck.Megapascal) is string bad) return bad;
            if (!input.CharacteristicTensileStrength5MPa.HasValue)
                return "f_ctk,0.05: tabulated profile value P18 pending controlled verification and no engineer value with justification and provenance (B7). No formula fallback.";
            if (string.IsNullOrWhiteSpace(input.TensileStrengthJustification) || string.IsNullOrWhiteSpace(input.TensileStrengthProvenance))
                return "f_ctk,0.05 engineer value supplied without justification and provenance (B7).";
            double fctk = input.CharacteristicTensileStrength5MPa.Value;
            if (!(fctk > 0) || !Fin(fctk)) return "f_ctk,0.05 must be finite and positive.";
            bond.Fctk = fctk; bond.Fctd = p["P02"] * fctk / p["P03"]; bond.FbdGood = 2.25 * bond.Fctd; bond.Fyd = p["P05"] / p["P04"];
            bond.Source = $"engineer value: {input.TensileStrengthJustification}; {input.TensileStrengthProvenance}";
            return null;
        }

        /// <summary>
        /// EV-04 C: straight design anchorage length of the bottom bars in each direction for the one-way shear eligibility rule
        /// (CES 149 §6.2.2(1) Figure 6.3): good bond, η2 = 1 (φ ≤ 32 mm), α1…α5 = 1, σ_sd = f_yd (conservative, actual stress not used),
        /// l_bd = max(l_b,rqd, max(0.3 l_b,rqd, 10φ, 100 mm)). When bond data are unresolved l_bd is null with the reason.
        /// </summary>
        public static Concrete.ShearSteelAnchorage ShearAnchorage(ReinforcementLayout lay, Stress fck, DetailingInput input, CodeProfile profile)
        {
            input ??= new DetailingInput();
            double cEnd = lay.Bottom.Cover.Millimetre;
            string? why = BondOf(profile, fck, input, out var b);
            bool good = !input.BottomBarsPoorBond;
            double fbd = b.Fbd(good);
            double? L(double phi)
            {
                if (why != null || !(phi > 0) || phi > 32) return null;
                double lb = phi / 4 * b.Fyd / fbd;
                return Math.Max(lb, Math.Max(Math.Max(0.3 * lb, 10 * phi), 100));
            }
            double px = lay.Bottom.BarsX.DiameterMm, py = lay.Bottom.BarsY.DiameterMm;
            string bond = good ? "good bond" : "poor bond declared (η1 = 0.7)";
            string basis = why ?? ((px > 32 || py > 32) ? "bar diameter above 32 mm (η2 < 1) outside the R1 eligibility rule"
                : $"straight, {bond}, α = 1, σ_sd = f_yd = {b.Fyd:R} MPa, f_bd = {fbd:R} MPa; l_b,min = max(0.3 l_b,rqd, 10φ, 100)");
            var r = new Concrete.ShearSteelAnchorage(L(px), L(py), cEnd, basis) { Method = input.ShearEligibility, PhiXMm = px, PhiYMm = py };
            if (why == null)
            {
                r.FbdGoodMPa = fbd; r.FydMPa = b.Fyd;
                if (Params.TryGet(profile, new[] { "P01", "P03" }, out var p, out _)) r.FcdMPa = p["P01"] * fck.Megapascal / p["P03"];
                bool ecIn = input.EffectiveConcreteModulusGPa > 0;
                r.ConcreteModulusGPa = ecIn ? input.EffectiveConcreteModulusGPa : 22 * Math.Pow((fck.Megapascal + 8) / 10, 0.3);
                r.ConcreteModulusSource = ecIn ? "engineer E_c,eff" : "E_cm = 22((f_ck+8)/10)^0.3, CES 149 Table 3.1";
            }
            return r;
        }

        internal static List<TraceEntry> BondTrace(Bond b, double phi, bool good) => new List<TraceEntry>
        {
            new TraceEntry("f_ctk,0.05", b.Fctk, "MPa", b.Source, "B7"),
            new TraceEntry("f_ctd", b.Fctd, "MPa", "α_ct·f_ctk,0.05/γ_c (P02, P03)", "CES 149 §3.1.6(2)"),
            new TraceEntry("eta1", good ? 1.0 : 0.7, "-", good ? "good bond" : "poor bond (top bars with h > 250 mm, or declared for the bottom bars)", "CES 149 §8.4.2(2); ALG-C26"),
            new TraceEntry("f_bd", b.Fbd(good), "MPa", "2.25·η1·η2·f_ctd (η2 = 1 for φ ≤ 32)", "CES 149 §8.4.2; ALG-C26"),
            new TraceEntry("phi", phi, "mm", "bar diameter", "input"),
        };

        /// <summary>l_bd = max(α·l_b,rqd, l_b,min), l_b,rqd = (φ/4)(σ_sd/f_bd), α = 1 (straight; hooks treated as straight), l_b,min = max(0.3 l_b,rqd, 10φ, 100).</summary>
        private static double Lbd(double phi, double sigma, double fbd, List<TraceEntry> t, string sigmaNote, bool hooked)
        {
            double lb = phi / 4 * sigma / fbd, lmin = Math.Max(Math.Max(0.3 * lb, 10 * phi), 100), lbd = Math.Max(lb, lmin);
            t.Add(new TraceEntry("sigma_sd", sigma, "MPa", sigmaNote, "B6"));
            t.Add(new TraceEntry("l_b,rqd", lb, "mm", "(φ/4)(σ_sd/f_bd)", "CES 149 §8.4.3"));
            t.Add(new TraceEntry("alpha", 1, "-", hooked ? "α1…α5 = 1: hooked ends treated as straight (conservative, B6)" : "α1…α5 = 1 (conservative)", "CES 149 §8.4.4"));
            t.Add(new TraceEntry("l_b,min", lmin, "mm", "max(0.3 l_b,rqd, 10φ, 100 mm)", "CES 149 §8.4.4(1)"));
            t.Add(new TraceEntry("l_bd", lbd, "mm", "max(α·l_b,rqd, l_b,min)", "CES 149 §8.4.4"));
            return lbd;
        }

        /// <summary>
        /// B6 §9.8.2.2 bottom-bar anchorage for one ULS/seismic combination: at x = min(h/2, projection) from the edge,
        /// F_s = R·z_e/z_i, R = structural ground-pressure resultant over x, z_e from R to N_Ed placed e = P33·b inside the support face,
        /// z_i = P34·d; σ_sd = F_s/A_s (actual bars) ≤ f_yd; available length x − end cover. The full-yield screen (σ_sd = f_yd over the
        /// whole projection) is retained in the trace. A support reaching the edge in a direction (F02 wall running the full length) is
        /// NOT APPLICABLE (distribution bars, no cantilever); for F01 it is BLOCKED (unsupported geometry).
        /// </summary>
        public static CalculationSet FootingAnchorage(LoadAccountingResult loads, ColumnFootprint col, ReinforcementLayout lay, Stress fck,
            DetailingInput input, CodeProfile profile, FoundationType type)
        {
            string lc = loads.LoadCaseId;
            if (!loads.IsValid || loads.Contact == null || !loads.Contact.IsMathematicallyValid)
                return new CalculationSet(new[] { Blocked(AnchorageCheckId, lc, Na, "Load accounting / contact not valid: " + loads.Detail) });
            if (BondOf(profile, fck, input, out var b) is string why) return new CalculationSet(new[] { Blocked(AnchorageCheckId, lc, Na, why) });
            if (!Params.TryGet(profile, new[] { "P33", "P34" }, out var p, out var blocked)) return new CalculationSet(new[] { Blocked(AnchorageCheckId, lc, Na, blocked!) });
            double L = loads.L.Metre, B = loads.B.Metre, h = lay.Thickness.Millimetre;
            var list = new List<CalculationRecord>();
            foreach (var dir in new[] { LayerDirection.X, LayerDirection.Y })
            {
                bool isX = dir == LayerDirection.X;
                var layer = isX ? lay.Bottom.BarsX : lay.Bottom.BarsY;
                var arr = Arrange(lay.Bottom, dir, loads.L, loads.B);
                double phi = layer.DiameterMm, cEnd = lay.Bottom.Cover.Millimetre, d = lay.Bottom.EffectiveDepthMm(dir, h);
                double half = (isX ? L : B) / 2, c0 = (isX ? col.X0 : col.Y0).Metre, cw = (isX ? col.Cx : col.Cy).Metre;
                foreach (var side in new[] { +1, -1 })
                {
                    string loc = $"bottom bars spanning {dir}, {(side > 0 ? "+" : "−")} side (§9.8.2.2)";
                    double faceC = c0 + side * cw / 2, projM = side > 0 ? half - faceC : faceC + half, proj = projM * 1000;
                    bool goodB = !input.BottomBarsPoorBond;
                    double fbdB = b.Fbd(goodB);
                    var t = BondTrace(b, phi, goodB);
                    t.Add(new TraceEntry("projection", proj, "mm", "support face to foundation edge", "geometry"));
                    if (!(proj > cEnd))
                    {
                        if (type == FoundationType.F02 && !(proj > 0))
                            list.Add(NotApp(AnchorageCheckId, lc, loc, "F02: the wall reaches the footing edge in this direction; these are distribution bars with no cantilever anchorage demand.", t));
                        else list.Add(Blocked(AnchorageCheckId, lc, loc, "No anchorage length beyond the support face (face at/outside the edge or within the end cover): unsupported configuration.", t));
                        continue;
                    }
                    if (phi > 32) { list.Add(Blocked(AnchorageCheckId, lc, loc, "φ > 32 mm: η2 and large-bar rules outside scope.", t)); continue; }
                    if (arr == null || !(d > 0)) { list.Add(Blocked(AnchorageCheckId, lc, loc, "Bars do not fit or effective depth not positive.", t)); continue; }
                    double xM = Math.Min(h / 2000, projM), e = p["P33"] * cw, zi = p["P34"] * d / 1000;
                    double edge = side * half, inner = edge - side * xM, nLine = faceC - side * e;
                    double x0 = Math.Min(edge, inner), x1 = Math.Max(edge, inner);
                    double R, M;
                    if (isX) { R = loads.StructuralUpwardForce(x0, x1, -B / 2, B / 2); M = side * loads.StructuralUpwardMoment(x0, x1, -B / 2, B / 2, true, nLine); }
                    else { R = loads.StructuralUpwardForce(-L / 2, L / 2, x0, x1); M = side * loads.StructuralUpwardMoment(-L / 2, L / 2, x0, x1, false, nLine); }
                    double ze = R > 0 ? M / R : 0, Fs = R > 0 ? R * ze / zi : 0, As = arr.TotalAreaMm2, sigma = Math.Max(0, Fs) * 1000 / As;
                    double avail = xM * 1000 - cEnd;
                    t.Add(new TraceEntry("x", xM * 1000, "mm", "min(h/2, projection) from the edge", "CES 149 §9.8.2.2(5); B6"));
                    t.Add(P(profile, "P33", "e/b", "-", "N_Ed position inside the support face"));
                    t.Add(P(profile, "P34", "z_i/d", "-", "internal lever arm ratio"));
                    t.Add(new TraceEntry("R", R, "kN", "structural ground pressure resultant over x (full width)", "FD-03 ETD-05"));
                    t.Add(new TraceEntry("z_e", ze * 1000, "mm", "R to N_Ed (e = (e/b)·b inside the face)", "CES 149 §9.8.2.2(3)"));
                    t.Add(new TraceEntry("z_i", zi * 1000, "mm", "(z_i/d)·d", "CES 149 §9.8.2.2(3)"));
                    t.Add(new TraceEntry("F_s", Fs, "kN", "R·z_e/z_i", "CES 149 §9.8.2.2(2)"));
                    t.Add(new TraceEntry("A_s", As, "mm²", "actual bars across the width", "ALG-C30"));
                    t.Add(new TraceEntry("l_avail", avail, "mm", "x − end cover (straight bar)", "B6"));
                    // full-yield screen retained (B6), informational
                    double lbFy = phi / 4 * b.Fyd / fbdB, lbdFy = Math.Max(lbFy, Math.Max(Math.Max(0.3 * lbFy, 10 * phi), 100));
                    t.Add(new TraceEntry("U_screen,full-yield", lbdFy / (proj - cEnd), "-", "l_bd(f_yd)/(projection − c): screen only, not the design basis", "ALG-C26; B6"));
                    if (sigma > b.Fyd) { list.Add(new CalculationRecord(CheckResult.Evaluate(AnchorageCheckId, sigma, b.Fyd), lc, loc, t)); continue; }
                    if (!(avail > 0)) { list.Add(Blocked(AnchorageCheckId, lc, loc, "Section x lies within the end cover.", t)); continue; }
                    double lbd = Lbd(phi, sigma, fbdB, t, "F_s/A_s ≤ f_yd", input.BarEndsHooked);
                    list.Add(Rec(AnchorageCheckId, lc, loc, t, lbd, avail, new List<string>()));
                }
            }
            return new CalculationSet(list);
        }

        /// <summary>
        /// B6 layout anchorage: required top bars (poor bond, full design stress at the support face, conservative), column/wall starters
        /// (good bond, full design stress) and laps, per layer with the bond condition of that layer (AUD-R1-028; l0 = α6·l_b,rqd, α6 = clamp((ρ1/25)^0.5, 1, 1.5), l0,min = max(0.3 α6 l_b,rqd, 15φ, 200)).
        /// Unsupported configurations are BLOCKED; missing declarations are NOT VERIFIED.
        /// </summary>
        public static CalculationSet Anchorage(ReinforcementLayout lay, ColumnFootprint col, Length L, Length B, Stress fck, DetailingInput input,
            CodeProfile profile, string lc, bool topRequired = false, FoundationType type = FoundationType.F01)
        {
            var list = new List<CalculationRecord>();
            if (BondOf(profile, fck, input, out var b) is string why) return new CalculationSet(new[] { Blocked(AnchorageCheckId, lc, Na, why) });
            double h = lay.Thickness.Millimetre;
            string support = type == FoundationType.F02 ? "wall" : "column";
            // top bars
            if (lay.Top != null && topRequired)
            {
                foreach (var dir in new[] { LayerDirection.X, LayerDirection.Y })
                {
                    bool isX = dir == LayerDirection.X;
                    double phi = (isX ? lay.Top.BarsX : lay.Top.BarsY).DiameterMm, c = lay.Top.Cover.Millimetre;
                    double half = (isX ? L : B).Millimetre / 2, c0 = (isX ? col.X0 : col.Y0).Millimetre, cc = (isX ? col.Cx : col.Cy).Millimetre / 2;
                    bool good = !(h > 250);
                    foreach (var side in new[] { +1, -1 })
                    {
                        string loc = $"top bars spanning {dir}, {(side > 0 ? "+" : "−")} side";
                        double proj = half - side * c0 - cc, avail = proj - c;
                        var t = BondTrace(b, phi, good);
                        t.Add(new TraceEntry("l_avail", avail, "mm", "projection − end cover", "B6"));
                        if (phi > 32) { list.Add(Blocked(AnchorageCheckId, lc, loc, "φ > 32 mm: outside scope.", t)); continue; }
                        if (!(avail > 0))
                        {
                            if (type == FoundationType.F02 && !(proj > 0)) list.Add(NotApp(AnchorageCheckId, lc, loc, "F02: wall reaches the edge in this direction (distribution bars).", t));
                            else list.Add(Blocked(AnchorageCheckId, lc, loc, "No anchorage length beyond the support face.", t));
                            continue;
                        }
                        double lbd = Lbd(phi, b.Fyd, b.Fbd(good), t, "f_yd at the support face (conservative)", input.BarEndsHooked);
                        list.Add(Rec(AnchorageCheckId, lc, loc, t, lbd, avail, new List<string>()));
                    }
                }
            }
            else if (lay.Top != null)
                list.Add(NotApp(AnchorageCheckId, lc, "top bars", "Top bars are not required tension reinforcement (no hogging in the ULS combinations and not declared required)."));
            // starters
            {
                string loc = support + " starter bars";
                if (!(input.StarterBarDiameterMm > 0) || !(input.StarterEmbedmentMm > 0))
                    list.Add(new CalculationRecord(CheckResult.Evaluate(AnchorageCheckId, null, null, CheckBasis.Screening,
                        missingInputs: new[] { support + " starter bar diameter and straight embedment (B6)" }), lc, loc, Array.Empty<TraceEntry>()));
                else
                {
                    double phi = input.StarterBarDiameterMm!.Value, avail = input.StarterEmbedmentMm!.Value;
                    var t = BondTrace(b, phi, true);
                    double maxEmbed = h - lay.Bottom.Cover.Millimetre - lay.Bottom.BarsX.DiameterMm - lay.Bottom.BarsY.DiameterMm;
                    t.Add(new TraceEntry("l_avail", avail, "mm", "engineer input (straight embedment)", "starter data"));
                    t.Add(new TraceEntry("l_avail,max", maxEmbed, "mm", "h − c − φx − φy (starters on the bottom mat)", "geometry"));
                    if (phi > 32) list.Add(Blocked(AnchorageCheckId, lc, loc, "φ > 32 mm: outside scope.", t));
                    else if (avail > maxEmbed + 1e-9) list.Add(Blocked(AnchorageCheckId, lc, loc, "Declared starter embedment exceeds the depth available above the bottom mat.", t));
                    else list.Add(Rec(AnchorageCheckId, lc, loc, t, Lbd(phi, b.Fyd, b.FbdGood, t, "f_yd (starter full design stress)", input.BarEndsHooked), avail, new List<string>()));
                }
            }
            // laps
            {
                string loc = "laps in footing bars";
                if (input.LapsPresent == false) list.Add(NotApp(AnchorageCheckId, lc, loc, "No laps in the footing bars (engineer declaration)."));
                else if (input.LapsPresent == null)
                    list.Add(new CalculationRecord(CheckResult.Evaluate(AnchorageCheckId, null, null, CheckBasis.Screening,
                        missingInputs: new[] { "lap declaration (laps present or not) (B6)" }), lc, loc, Array.Empty<TraceEntry>()));
                else if (!(input.LapLengthProvidedMm > 0))
                    list.Add(new CalculationRecord(CheckResult.Evaluate(AnchorageCheckId, null, null, CheckBasis.Screening,
                        missingInputs: new[] { "provided lap length (B6)" }), lc, loc, Array.Empty<TraceEntry>()));
                else
                {
                    double rho = input.LapPercentageLapped ?? double.NaN;
                    double a6 = Fin(rho) && rho > 0 ? Math.Min(Math.Max(Math.Sqrt(rho / 25), 1.0), 1.5) : 1.5;
                    // AUD-R1-028: bottom bars good bond unless declared poor; top bars poor for h > 250 mm. The longest l_0 governs.
                    var laps = Layers(lay).Select(x =>
                    {
                        bool good = x.Name == "top" ? !(h > 250) : !input.BottomBarsPoorBond; double f = x.Layer.DiameterMm, l = f / 4 * b.Fyd / b.Fbd(good);
                        return (Layer: $"{x.Name} {x.Dir}", Phi: f, Good: good, Lb: l, L0: Math.Max(a6 * l, Math.Max(Math.Max(0.3 * a6 * l, 15 * f), 200)));
                    }).ToList();
                    var gov = laps.OrderByDescending(x => x.L0).First();      // stable: the first layer in the order bottom X, bottom Y, top X, top Y
                    double lb = gov.Lb, l0 = gov.L0; var t = BondTrace(b, gov.Phi, gov.Good);
                    t.Add(new TraceEntry("rho1", Fin(rho) ? rho : 0, "%", Fin(rho) ? "percentage lapped (input)" : "not given: α6 = 1.5 (conservative)", "CES 149 Table 8.3"));
                    t.Add(new TraceEntry("alpha6", a6, "-", "clamp((ρ1/25)^0.5, 1, 1.5)", "CES 149 §8.7.3"));
                    t.Add(new TraceEntry("l_b,rqd", lb, "mm", $"(φ/4)(f_yd/f_bd), governing layer: {gov.Layer}", "CES 149 §8.4.3"));
                    t.Add(new TraceEntry("l_0", l0, "mm", $"max(α6·l_b,rqd, 0.3α6·l_b,rqd, 15φ, 200 mm); governing layer: {gov.Layer}", "CES 149 §8.7.3"));
                    foreach (var x in laps)
                        t.Add(new TraceEntry("l_0," + x.Layer, x.L0, "mm", $"Ø{x.Phi:0.##}, {(x.Good ? "good bond, η1 = 1.0" : "poor bond, η1 = 0.7")}", "CES 149 §8.4.2(2), §8.7.3; AUD-R1-028"));
                    t.Add(new TraceEntry("l_0,prov", input.LapLengthProvidedMm!.Value, "mm", "engineer input", "B6"));
                    list.Add(Rec(AnchorageCheckId, lc, loc, t, l0, input.LapLengthProvidedMm.Value, new List<string>()));
                }
            }
            return new CalculationSet(list);
        }

        /// <summary>True when any face moment of a valid combination is hogging beyond the T01 tolerance (top bars required in tension).</summary>
        public static bool HasHogging(LoadAccountingResult loads, ColumnFootprint col)
        {
            if (!loads.IsValid || loads.Contact == null || !loads.Contact.IsMathematicallyValid) return false;
            return FaceMoments(loads, col).Any(fm => !fm.Beyond && fm.M < 0 &&
                ToleranceRegistry.Compare("TOL-T01", Moment.KilonewtonMetres(fm.M), Moment.KilonewtonMetres(0)).Outcome != ComparisonOutcome.Within);
        }

        // ---------------------------------------------------------------- RC11 crack control (B8)
        /// <summary>
        /// B8 full §7.3.4 method at each support face for one SLS combination: σ_s (cracked section), h_c,ef = min(2.5(h − d), (h − x)/3, h/2),
        /// ρ_p,eff = A_s/(b·h_c,ef), ε_sm − ε_cm = max[(σ_s − k_t f_ct,eff (1 + α_e ρ_p,eff)/ρ_p,eff)/E_s, 0.6σ_s/E_s],
        /// s_r,max = k3·c + k1·k2·k4·φ/ρ_p,eff (or 1.3(h − x) when s &gt; 5(c + φ/2)), w_k = s_r,max(ε_sm − ε_cm), U = w_k/w_max.
        /// f_ct,eff = f_ctm. k1, k2, k3, k4, k_t are profile parameters (P35, P36, P20, P21, P37/P38). Not required only with justification.
        /// </summary>
        public static CalculationSet Crack(LoadAccountingResult loads, ColumnFootprint col, ReinforcementLayout lay, Stress fck, DetailingInput input, CodeProfile? profile = null)
        {
            string lc = loads.LoadCaseId;
            if (input.CrackControlRequired == false)
            {
                if (string.IsNullOrWhiteSpace(input.CrackNotRequiredJustification))
                    return new CalculationSet(new[] { new CalculationRecord(CheckResult.Evaluate(CrackCheckId, null, null, CheckBasis.Screening,
                        missingInputs: new[] { "justification for 'crack control not required' (B8)" }), lc, Na, Array.Empty<TraceEntry>()) });
                return new CalculationSet(new[] { NotApp(CrackCheckId, lc, Na, "Crack control not required: " + input.CrackNotRequiredJustification + " (B8 engineer rule)") });
            }
            if (!loads.IsValid || loads.Contact == null || !loads.Contact.IsMathematicallyValid)
                return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, "Load accounting / contact not valid: " + loads.Detail) });
            double fckv = fck.Megapascal;
            if (Fck(fckv) is string bad) return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, bad) });
            if (profile == null) return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, "Code profile required (B8).") });
            if (!Params.TryGet(profile, new[] { "P20", "P21", "P35", "P36", "P37", "P38" }, out var p, out var blocked))
                return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, blocked!) });
            bool ecIn = input.EffectiveConcreteModulusGPa.HasValue;
            double ec = ecIn ? input.EffectiveConcreteModulusGPa!.Value : 22 * Math.Pow((fckv + 8) / 10, 0.3);
            if (!(ec > 0) || !Fin(ec)) return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, "Effective concrete modulus must be finite and positive.") });
            double ae = EsMPa / (ec * 1000), h = lay.Thickness.Millimetre, fctm = ConcreteStrength.Fctm(fckv);
            var list = new List<CalculationRecord>();
            foreach (var fm in FaceMoments(loads, col))
            {
                bool hog = fm.M < 0 && ToleranceRegistry.Compare("TOL-T01", Moment.KilonewtonMetres(fm.M), Moment.KilonewtonMetres(0)).Outcome != ComparisonOutcome.Within;
                string loc = $"{fm.Label}, {(hog ? "top" : "bottom")} steel (SLS)";
                var t = new List<TraceEntry>
                {
                    new TraceEntry("m_Ed,SLS", fm.M, "kN·m/m", "SLS structural moment at the face per metre", "FD-03 ETD-05"),
                    new TraceEntry("E_c", ec, "GPa", ecIn ? "engineer input (load duration)" : "E_cm = 22[(f_ck + 8)/10]^0.3 short-term", "CES 149 Table 3.1"),
                    new TraceEntry("alpha_e", ae, "-", "E_s/E_c", "CES 149 §7.3.4(2)"),
                };
                if (fm.Beyond) { list.Add(Blocked(CrackCheckId, lc, loc, "Critical section (support face) lies at or outside the actual foundation geometry.", t)); continue; }
                var face = hog ? lay.Top : lay.Bottom;
                var missing = new List<string>();
                if (string.IsNullOrWhiteSpace(input.ExposureClass)) missing.Add("exposure class (B8)");
                if (!(input.CrackWidthLimitMm > 0) || string.IsNullOrWhiteSpace(input.CrackWidthLimitProvenance)) missing.Add("w_max for the exposure class with provenance (B8; P22 table pending verification)");
                if (input.CrackLoadDuration == CrackLoadDuration.NotDeclared) missing.Add("load duration for k_t (B8)");
                if (input.CrackLoadDuration == CrackLoadDuration.LongTerm && !ecIn) missing.Add("long-term effective modulus E_c,eff (B8)");
                if (face == null) { missing.Insert(0, "top reinforcement (hogging SLS moment)"); list.Add(new CalculationRecord(CheckResult.Evaluate(CrackCheckId, null, null, CheckBasis.Screening, missingInputs: missing), lc, loc, t)); continue; }
                var dir = fm.IsX ? LayerDirection.X : LayerDirection.Y;
                var bars = dir == LayerDirection.X ? face.BarsX : face.BarsY;
                double d = face.EffectiveDepthMm(dir, h), As = face.AreaPerMetre(dir), bw = 1000, M = Math.Abs(fm.M) * 1e6, phi = bars.DiameterMm;
                double cLong = face.Cover.Millimetre + (face.Outer == dir ? 0 : (face.Outer == LayerDirection.X ? face.BarsX : face.BarsY).DiameterMm);
                double A = ae * As, x = (-A + Math.Sqrt(A * A + 2 * bw * A * d)) / bw, z = d - x / 3, sigma = M / (As * z);
                double hcef = Math.Min(Math.Min(2.5 * (h - d), (h - x) / 3), h / 2), rho = As / (bw * hcef);
                double kt = input.CrackLoadDuration == CrackLoadDuration.LongTerm ? p["P38"] : p["P37"];
                double epsA = (sigma - kt * fctm / rho * (1 + ae * rho)) / EsMPa, epsMin = 0.6 * sigma / EsMPa, eps = Math.Max(epsA, epsMin);
                bool wide = bars.SpacingMm > 5 * (cLong + phi / 2);
                double sr = wide ? 1.3 * (h - x) : p["P20"] * cLong + p["P35"] * p["P36"] * p["P21"] * phi / rho;
                double wk = sr * eps;
                t.Add(new TraceEntry("d", d, "mm", "layer-order effective depth", "E06 §3"));
                t.Add(new TraceEntry("A_s", As, "mm²/m", "actual arrangement", "ALG-C30"));
                t.Add(new TraceEntry("x_cr", x, "mm", "b x²/2 = α_e A_s (d − x)", "ALG-C29"));
                t.Add(new TraceEntry("sigma_s", sigma, "MPa", "m/(A_s (d − x/3))", "ALG-C29"));
                t.Add(new TraceEntry("h_c,ef", hcef, "mm", "min(2.5(h − d), (h − x)/3, h/2)", "CES 149 §7.3.2(3)"));
                t.Add(new TraceEntry("rho_p,eff", rho, "-", "A_s/(b·h_c,ef)", "CES 149 §7.3.4(2)"));
                t.Add(new TraceEntry("f_ct,eff", fctm, "MPa", "f_ctm: " + ConcreteStrength.Basis(fckv), "CES 149 §7.3.4(2)"));
                t.Add(P(profile, input.CrackLoadDuration == CrackLoadDuration.LongTerm ? "P38" : "P37", "k_t", "-", input.CrackLoadDuration == CrackLoadDuration.LongTerm ? "long-term" : "short-term"));
                t.Add(new TraceEntry("eps_sm-eps_cm", eps, "-", "max[(σ_s − k_t f_ct,eff(1 + α_e ρ)/ρ)/E_s, 0.6σ_s/E_s]", "CES 149 §7.3.4(2)"));
                t.Add(new TraceEntry("c", cLong, "mm", "cover to the longitudinal bars", "CES 149 §7.3.4(3)"));
                t.Add(P(profile, "P20", "k3", "-", "crack spacing")); t.Add(P(profile, "P21", "k4", "-", "crack spacing"));
                t.Add(P(profile, "P35", "k1", "-", "bond")); t.Add(P(profile, "P36", "k2", "-", "strain distribution (bending)"));
                t.Add(new TraceEntry("s_r,max", sr, "mm", wide ? "1.3(h − x) (spacing > 5(c + φ/2))" : "k3·c + k1·k2·k4·φ/ρ_p,eff", "CES 149 §7.3.4(3)"));
                t.Add(new TraceEntry("w_k", wk, "mm", "s_r,max(ε_sm − ε_cm)", "CES 149 §7.3.4(1)"));
                if (input.CrackWidthLimitMm > 0) t.Add(new TraceEntry("w_max", input.CrackWidthLimitMm!.Value, "mm", $"engineer input ({input.ExposureClass}; {input.CrackWidthLimitProvenance})", "B8"));
                if (!AllFinite(sigma, hcef, rho, eps, sr, wk) || !(hcef > 0)) { list.Add(Blocked(CrackCheckId, lc, loc, "Non-finite crack-width intermediate.", t)); continue; }
                list.Add(Rec(CrackCheckId, lc, loc, t, wk, input.CrackWidthLimitMm > 0 ? input.CrackWidthLimitMm : null, missing));
            }
            return new CalculationSet(list);
        }

        private static bool AllFinite(params double[] v) => v.All(Fin);

        // ---------------------------------------------------------------- RC10 local bearing (ALG-C27)
        /// <summary>
        /// F_Rdu = A·f_cd·√(A_c1/A_c0) ≤ 3·A·f_cd (Eq. 6.63; R1-T5, PO decision P3), f_cd = α_cc f_ck/γ_c (P01, P03); N = imported column compression.
        /// AUD-R1-022: A is the loaded area that is effective under N and the interface moments, from the same compression-only joint
        /// solution as RC09. A = min(A_comp, A_eff), A_eff = (c_x − 2e_x)(c_y − 2e_y) (method approved by the PO, P3).
        /// A_c1 (Fig. 6.29): similar to the loaded rectangle and concentric with the line of action, one scale k = √(A_c1/A_c0) for both
        /// directions, k ≤ 3, k·b_1 − b_1 ≤ h, k·d_1 − d_1 ≤ h, and inside the footing plan. b_1 × d_1 is the effective rectangle.
        /// No moment: A = A_c0. Resultant on or outside the joint: BLOCKED. Where the permanent part is declared (AUD-R1-020),
        /// the state under N_min with the same moments is also evaluated and the higher utilization is reported.
        /// </summary>
        public static CalculationRecord LocalBearing(LoadAccountingResult loads, ColumnFootprint col, Stress fck, CodeProfile profile)
        {
            string lc = loads.LoadCaseId, loc = "column/footing interface";
            if (!loads.IsValid) return Blocked(LocalBearingCheckId, lc, loc, "Load accounting not valid: " + loads.Detail);
            if (!Params.TryGet(profile, new[] { "P01", "P03" }, out var p, out var blocked)) return Blocked(LocalBearingCheckId, lc, loc, blocked!);
            double fckv = fck.Megapascal, cx = col.Cx.Metre, cy = col.Cy.Metre, ac0 = cx * cy, N = loads.ColumnLoadKN;
            if (!(fckv > 0) || !Fin(fckv) || !(ac0 > 0) || !Fin(ac0)) return Blocked(LocalBearingCheckId, lc, loc, "f_ck and the loaded area must be finite and positive.");
            double fcd = p["P01"] * fckv / p["P03"];
            const string src = "CES 149 §6.7; AUD-R1-022 (PO decision P3)";
            var t = new List<TraceEntry>
            {
                new TraceEntry("N_comb", N, "kN", "imported column compression (structural vertical minus included design weights)", "FD-03 ETD-07"),
                new TraceEntry("A_c0", ac0, "m²", "loaded area (column footprint)", "geometry"),
                new TraceEntry("f_cd", fcd, "MPa", "α_cc·f_ck/γ_c (P01, P03)", "CES 149 §3.1.6"),
            };
            if (!(N > 0))
                return new CalculationRecord(CheckResult.NotApplicable(LocalBearingCheckId, "No column compression in this combination (N ≤ 0)."), lc, loc, t);

            var ia = ConcentricPunching.InterfaceAction(loads, col);
            bool moment = Pipeline.RestrictedDomain.HasMoment(ia), declared = Pipeline.RestrictedDomain.PermanentPartDeclared(loads);
            t.Add(new TraceEntry("M_x,int", ia.M.KNm.X, "kN·m", "moment at the support–footing joint (slab top), r × F from the imported action", src));
            t.Add(new TraceEntry("M_y,int", ia.M.KNm.Y, "kN·m", "moment at the support–footing joint (slab top)", src));
            var open = new List<string> { "RC10 controlled definition and verification of P01/P03 (provisional)",
                "RC10 reinforcement for the transverse tension of the dispersed load (§6.7(4)): not verified in R1" };
            // Fig. 6.29 for the loaded rectangle b1 × d1 centred at (x, y); L, B and h in m
            double Scale(double b1, double d1, double x, double y) => Math.Max(1, new[] { 3, 1 + loads.Thickness.Metre / b1, 1 + loads.Thickness.Metre / d1,
                (loads.L.Metre - 2 * Math.Abs(x)) / b1, (loads.B.Metre - 2 * Math.Abs(y)) / d1 }.Min());
            double gN = N, gComp = ac0, gEff = ac0, gA = ac0, gB = cx, gD = cy, gK = Scale(cx, cy, col.X0.Metre, col.Y0.Metre); string state = "combination N";
            if (moment)
            {
                if (!declared) open.Add("permanent part of the column force with its source: the state under the minimum normal force is not evaluated (AUD-R1-020)");
                double worst = -1;
                foreach (var (n, name) in declared ? new[] { (N, "combination N"), (Pipeline.RestrictedDomain.MinimumNormalForce(loads), "minimum normal force N_min") } : new[] { (N, "combination N") })
                {
                    if (!(n > 0)) return Blocked(LocalBearingCheckId, lc, loc, $"Joint tension: {name} = {n:R} kN is not compressive while the joint carries a moment (AUD-R1-020, AUD-R1-022).", t);
                    var joint = Pipeline.RestrictedDomain.JointStress(ia, col, n);
                    double ex = Math.Abs(ia.M.KNm.Y) / n, ey = Math.Abs(ia.M.KNm.X) / n, aEff = (cx - 2 * ex) * (cy - 2 * ey);
                    bool full = joint.Status == Contact.ContactStatus.FullContact;
                    if ((!full && joint.Status != Contact.ContactStatus.PartialContact) || !(ex < cx / 2) || !(ey < cy / 2))
                        return Blocked(LocalBearingCheckId, lc, loc, $"Joint tension: under the {name} ({n:R} kN) the resultant lies on or outside the support–footing joint " +
                            $"(e_x = {ex:R} m, e_y = {ey:R} m; {joint.Status}). Concrete compression alone cannot balance the moment; starter bars are not verified in R1 (AUD-R1-022).", t);
                    double aComp = full ? ac0 : Math.Min(ac0, joint.ContactArea.SquareMetre), a = Math.Min(aComp, aEff);
                    // line of action from the column centre: x = +M_y/N, y = −M_x/N for compression N
                    double b1 = cx - 2 * ex, d1 = cy - 2 * ey, k = Scale(b1, d1, col.X0.Metre + ia.M.KNm.Y / n, col.Y0.Metre - ia.M.KNm.X / n);
                    if (n / (a * k) > worst) { worst = n / (a * k); gN = n; gComp = aComp; gEff = aEff; gA = a; gB = b1; gD = d1; gK = k; state = name; }
                }
                t.Add(new TraceEntry("A_comp", gComp, "m²", "compressed part of the joint (same compression-only solution as RC09)", src));
                t.Add(new TraceEntry("A_eff", gEff, "m²", "(c_x − 2e_x)(c_y − 2e_y), e from the interface moments", src));
            }
            double frdu = gA * fcd * 1000 * gK;
            t.Add(new TraceEntry("b_1", gB, "m", "loaded rectangle in x: c_x − 2e_x", src));
            t.Add(new TraceEntry("d_1", gD, "m", "loaded rectangle in y: c_y − 2e_y", src));
            t.Add(new TraceEntry("k_c", gK, "-", "√(A_c1/A_c0) = min(3, 1 + h/b_1, 1 + h/d_1, plan limit in x, plan limit in y)", "CES 149 §6.7(2), Fig. 6.29"));
            t.Add(new TraceEntry("A_c1", gK * gK * gA, "m²", "k_c²·A_c0,eff: design distribution area, similar and concentric", "CES 149 §6.7(2), Fig. 6.29"));
            t.Add(new TraceEntry("N_Ed", gN, "kN", "governing state: " + state, "FD-03 ETD-07"));
            t.Add(new TraceEntry("F_Rdu", frdu, "kN", moment ? "min(A_comp, A_eff)·f_cd·k_c ≤ 3·min(A_comp, A_eff)·f_cd" : "A_c0·f_cd·k_c ≤ 3·A_c0·f_cd",
                moment ? "ALG-C27; Eq. 6.63; " + src : "ALG-C27; CES 149 §6.7 Eq. 6.63"));
            return new CalculationRecord(CheckResult.ScreeningWithOpenItems(LocalBearingCheckId, gN, frdu, open), lc, loc, t);
        }

        internal readonly struct FaceMoment
        {
            public FaceMoment(string label, bool isX, double m, bool beyond) { Label = label; IsX = isX; M = m; Beyond = beyond; }
            public string Label { get; }
            public bool IsX { get; }
            /// <summary>kN·m per metre, + sagging.</summary>
            public double M { get; }
            public bool Beyond { get; }
        }

        /// <summary>Face moments per metre over the full width, as in RC03 (exact integral of the structural pressure beyond each face).</summary>
        internal static IEnumerable<FaceMoment> FaceMoments(LoadAccountingResult loads, ColumnFootprint col)
        {
            double L = loads.L.Metre, B = loads.B.Metre;
            foreach (var (dir, side) in new[] { ("X", +1), ("X", -1), ("Y", +1), ("Y", -1) })
            {
                bool isX = dir == "X";
                double face = isX ? col.X0.Metre + side * col.Cx.Metre / 2 : col.Y0.Metre + side * col.Cy.Metre / 2;
                double edge = isX ? side * L / 2 : side * B / 2;
                double width = isX ? B : L;
                bool beyond = side > 0 ? face >= edge : face <= edge;
                double Mtot = 0;
                if (!beyond)
                {
                    double raw = isX
                        ? (side > 0 ? loads.StructuralUpwardMoment(face, L / 2, -B / 2, B / 2, true, face) : loads.StructuralUpwardMoment(-L / 2, face, -B / 2, B / 2, true, face))
                        : (side > 0 ? loads.StructuralUpwardMoment(-L / 2, L / 2, face, B / 2, false, face) : loads.StructuralUpwardMoment(-L / 2, L / 2, -B / 2, face, false, face));
                    Mtot = side * raw;
                }
                yield return new FaceMoment($"{dir}{(side > 0 ? "+" : "−")} column face at {(isX ? "x" : "y")} = {face:R} m", isX, Mtot / width, beyond);
            }
        }
    }
}
