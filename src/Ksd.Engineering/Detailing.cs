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

    /// <summary>
    /// Engineer inputs for cover, spacing, anchorage and crack control. Every value is project- or exposure-specific
    /// and has no default in KSD: a missing value makes the dependent check NOT VERIFIED (never assumed).
    /// </summary>
    public sealed class DetailingInput
    {
        /// <summary>c_min,dur including Δc_dur,γ − Δc_dur,st − Δc_dur,add (mm), from the exposure class (DR-03; CES 149 §4.4.1.2).</summary>
        public double? MinCoverDurabilityMm { get; set; }
        /// <summary>Allowance for deviation Δc_dev (mm) (DR-03; CES 149 §4.4.1.3).</summary>
        public double? CoverDeviationMm { get; set; }
        /// <summary>Exposure class / reference for the cover and crack inputs (recorded in the trace).</summary>
        public string? ExposureClass { get; set; }
        /// <summary>Maximum aggregate size d_g (mm) for the clear-spacing rule (ALG-C30).</summary>
        public double? AggregateSizeMm { get; set; }
        /// <summary>Limiting crack width w_max (mm) for the exposure class (ALG-C29; no universal value).</summary>
        public double? CrackWidthLimitMm { get; set; }
        /// <summary>Effective concrete modulus for the SLS cracked section (GPa): E_cm short-term or E_c,eff = E_cm/(1+φ) long-term (engineer-confirmed load duration). Null: E_cm from CES 149 Table 3.1 (short-term, provisional).</summary>
        public double? EffectiveConcreteModulusGPa { get; set; }
        /// <summary>f_ctk,0.05 override (MPa); null uses 0.7·f_ctm (ALG-C26, CES 149 Table 3.1, provisional).</summary>
        public double? CharacteristicTensileStrength5MPa { get; set; }
        /// <summary>Column starter bar diameter (mm) and straight embedment available in the footing (mm).</summary>
        public double? StarterBarDiameterMm { get; set; }
        public double? StarterEmbedmentMm { get; set; }
    }

    /// <summary>
    /// Reinforcement limits, cover, spacing, anchorage, crack-control and local-bearing screening for F01/F02 footings
    /// (FD-05 RC02/RC10/RC11/RC12/RC13; ADV-01 ALG-C26, C27, C29, C30; Decision Addendum A1 DR-03).
    /// No code coefficient outside the profile or the algorithm register is introduced; NDPs that are not in the profile
    /// (A_s,max, s_max, k3/k4, cast-against-ground cover allowance) make the dependent result NOT VERIFIED.
    /// All results use the screening basis: a computed U ≤ 1 is NOT VERIFIED, U > 1 is FAIL.
    /// RC11/RC12/RC13 have no controlled definition yet (FD-05 status "Pending"), so the profile gate stores them BLOCKED
    /// with the computed status retained.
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
        /// <summary>FD-05 §8 project default bar diameters and spacing range (editable project defaults, ALG-C30).</summary>
        public static readonly IReadOnlyList<double> ProjectBarDiameters = new double[] { 12, 14, 16, 20, 24, 32 };
        public const double ProjectSpacingMinMm = 100, ProjectSpacingMaxMm = 250, ProjectSpacingStepMm = 50;

        private const string Na = "n/a";
        private static bool Fin(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        private static CalculationRecord Rec(string id, string lc, string loc, List<TraceEntry> t, double? demand, double? resistance, List<string> missing)
        {
            if (demand.HasValue && resistance.HasValue && Fin(demand.Value) && Fin(resistance.Value))
                return new CalculationRecord(CheckResult.ScreeningWithOpenItems(id, demand.Value, resistance.Value, missing), lc, loc, t);
            return new CalculationRecord(CheckResult.Evaluate(id, null, null, CheckBasis.Screening,
                missingInputs: missing.Count > 0 ? missing : new List<string> { "demand or resistance not computable" }), lc, loc, t);
        }

        private static CalculationRecord Blocked(string id, string lc, string loc, string why, IEnumerable<TraceEntry>? t = null) =>
            new CalculationRecord(CheckResult.Evaluate(id, null, null, blockedReason: why), lc, loc, t ?? Array.Empty<TraceEntry>());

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

        /// <summary>Layout with each layer's spacing replaced by the equivalent spacing W/n of its finite arrangement (actual A_s). Null if a layer does not fit.</summary>
        public static ReinforcementLayout? WithActualArrangement(ReinforcementLayout lay, Length L, Length B)
        {
            FaceReinforcement? Conv(FaceReinforcement? f)
            {
                if (f == null) return null;
                var ax = Arrange(f, LayerDirection.X, L, B); var ay = Arrange(f, LayerDirection.Y, L, B);
                if (ax == null || ay == null) return null;
                return new FaceReinforcement(f.Cover, new BarLayer(f.BarsX.DiameterMm, ax.EquivalentSpacingMm), new BarLayer(f.BarsY.DiameterMm, ay.EquivalentSpacingMm), f.Outer);
            }
            var bottom = Conv(lay.Bottom);
            if (bottom == null) return null;
            var top = Conv(lay.Top);
            if (lay.Top != null && top == null) return null;
            return new ReinforcementLayout(lay.Thickness, bottom, top);
        }

        // ---------------------------------------------------------------- RC13 limits
        /// <summary>
        /// Minimum/maximum reinforcement framework per layer with the actual arrangement. A_s,min = max(0.26 f_ctm/f_yk, 0.0013)·b·d
        /// (CES 149 §9.2.1.1(1) baseline, footing applicability RC13 pending). A_s,max is not a profile parameter: NOT VERIFIED.
        /// </summary>
        public static CalculationSet ReinforcementLimits(ReinforcementLayout lay, Length L, Length B, Stress fck, CodeProfile profile, string lc)
        {
            var list = new List<CalculationRecord>();
            if (!Params.TryGet(profile, new[] { "P05" }, out var p, out var blocked))
                return new CalculationSet(new[] { Blocked(LimitsCheckId, lc, Na, blocked!) });
            double fckv = fck.Megapascal, fyk = p["P05"], h = lay.Thickness.Millimetre;
            if (!(fckv > 0) || !Fin(fckv) || fckv > 50) return new CalculationSet(new[] { Blocked(LimitsCheckId, lc, Na, "f_ck must be finite, positive and ≤ 50 MPa (f_ctm expression).") });
            double fctm = 0.30 * Math.Pow(fckv, 2.0 / 3.0);
            foreach (var (name, face, dir, layer) in Layers(lay))
            {
                string loc = $"{name} bars spanning {dir}";
                var arr = Arrange(face, dir, L, B);
                double d = face.EffectiveDepthMm(dir, h);
                if (arr == null || !(d > 0)) { list.Add(Blocked(LimitsCheckId, lc, loc, arr == null ? "Fewer than two bars fit inside the side covers." : "Effective depth must be positive.")); continue; }
                double asMin = Math.Max(0.26 * fctm / fyk, 0.0013) * 1000 * d;
                var t = new List<TraceEntry>
                {
                    new TraceEntry("n_bars", arr.Count, "-", "floor((W − 2c − φ)/s) + 1", "ALG-C30"),
                    new TraceEntry("W", arr.WidthMm, "mm", "distribution width", "geometry"),
                    new TraceEntry("A_s,prov", arr.AreaPerMetre, "mm²/m", "n·πφ²/4 / W (actual arrangement)", "ALG-C30"),
                    new TraceEntry("d", d, "mm", "layer-order effective depth", "E06 §3"),
                    new TraceEntry("f_ctm", fctm, "MPa", "0.30·f_ck^(2/3)", "CES 149 Table 3.1 (provisional)"),
                    new TraceEntry("A_s,min", asMin, "mm²/m", "max(0.26 f_ctm/f_yk, 0.0013)·b·d (P05)", "CES 149 §9.2.1.1(1) baseline; RC13 footing applicability pending"),
                    new TraceEntry("A_s,max_checked", 0, "-", "A_s,max not in the code profile (owner decision)", "FD-05 RC13; ALG-C20"),
                };
                list.Add(Rec(LimitsCheckId, lc, loc, t, asMin, arr.AreaPerMetre,
                    new List<string> { "A_s,max code parameter (not in profile)", "RC13 footing minimum-reinforcement applicability (controlled verification)" }));
            }
            return new CalculationSet(list);
        }

        // ---------------------------------------------------------------- RC02 cover (DR-03)
        /// <summary>
        /// DR-03: c_nom,req = c_min + Δc_dev, c_min = max(c_min,b = φ, c_min,dur(+Δ), 10 mm). Provided cover below the required
        /// nominal cover is a FAIL. Values are provisional until CES 149 §4.4 is verified (screening); the profile gate keeps
        /// RC02 BLOCKED while P13 is unresolved. The cast-against-ground allowance (CES 149 §4.4.1.3(4)) is an owner decision.
        /// </summary>
        public static CalculationSet Cover(ReinforcementLayout lay, DetailingInput input, string lc)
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
                    new TraceEntry("c_min,b", cb, "mm", "bar diameter (single bars)", "DR-03; CES 149 Table 4.2"),
                };
                var missing = new List<string>();
                if (!(input.MinCoverDurabilityMm >= 0)) missing.Add("c_min,dur for the exposure class (DR-03)");
                if (!(input.CoverDeviationMm >= 0)) missing.Add("Δc_dev (DR-03)");
                missing.Add("cast-against-ground cover allowance decision (CES 149 §4.4.1.3(4))");
                double? req = null;
                if (input.MinCoverDurabilityMm >= 0 && input.CoverDeviationMm >= 0)
                {
                    double cmin = Math.Max(Math.Max(cb, input.MinCoverDurabilityMm!.Value), 10);
                    req = cmin + input.CoverDeviationMm!.Value;
                    t.Add(new TraceEntry("c_min,dur", input.MinCoverDurabilityMm.Value, "mm", "engineer input" + (input.ExposureClass != null ? " (" + input.ExposureClass + ")" : ""), "DR-03"));
                    t.Add(new TraceEntry("c_min", cmin, "mm", "max(c_min,b, c_min,dur, 10 mm)", "DR-03"));
                    t.Add(new TraceEntry("dc_dev", input.CoverDeviationMm.Value, "mm", "engineer input", "DR-03"));
                    t.Add(new TraceEntry("c_nom,req", req.Value, "mm", "c_min + Δc_dev", "DR-03"));
                }
                list.Add(Rec(CoverCheckId, lc, name + " face", t, req, c, missing));
            }
            return new CalculationSet(list);
        }

        // ---------------------------------------------------------------- RC12 spacing / ALG-C30 detailing
        /// <summary>
        /// Clear spacing s − φ ≥ max(φ, d_g + 5, 20 mm) (ALG-C30 approved default), uniform bars per direction, project
        /// default diameters and spacing range. s_max (CES 149 §9.3.1.1(3) NDP) is not in the profile: NOT VERIFIED.
        /// Non-default diameters or spacings need engineer confirmation (NOT VERIFIED, not FAIL).
        /// </summary>
        public static CalculationSet Spacing(ReinforcementLayout lay, Length L, Length B, DetailingInput input, string lc)
        {
            var list = new List<CalculationRecord>();
            foreach (var (name, face, dir, layer) in Layers(lay))
            {
                string loc = $"{name} bars spanning {dir}";
                var arr = Arrange(face, dir, L, B);
                if (arr == null) { list.Add(Blocked(SpacingCheckId, lc, loc, "Fewer than two bars fit inside the side covers.")); continue; }
                double phi = layer.DiameterMm, s = layer.SpacingMm, clear = s - phi;
                bool defaultBar = ProjectBarDiameters.Any(x => Math.Abs(x - phi) < 1e-9);
                double steps = (s - ProjectSpacingMinMm) / ProjectSpacingStepMm;
                bool defaultSpacing = s >= ProjectSpacingMinMm - 1e-9 && s <= ProjectSpacingMaxMm + 1e-9 && Math.Abs(steps - Math.Round(steps)) < 1e-9;
                var t = new List<TraceEntry>
                {
                    new TraceEntry("phi", phi, "mm", "bar diameter", "input"),
                    new TraceEntry("s", s, "mm", "centre spacing", "input"),
                    new TraceEntry("n_bars", arr.Count, "-", "floor((W − 2c − φ)/s) + 1", "ALG-C30"),
                    new TraceEntry("edge_distance", arr.EdgeDistanceMm, "mm", "edge to outermost bar centre", "ALG-C30"),
                    new TraceEntry("s_clear", clear, "mm", "s − φ", "ALG-C30"),
                    new TraceEntry("project_default_bar", defaultBar ? 1 : 0, "-", "φ ∈ {12,14,16,20,24,32}", "FD-05 §8"),
                    new TraceEntry("project_default_spacing", defaultSpacing ? 1 : 0, "-", "100–250 mm in 50 mm steps", "FD-05 §8"),
                    new TraceEntry("s_max_checked", 0, "-", "s_max NDP not in the code profile", "CES 149 §9.3.1.1(3)"),
                };
                var missing = new List<string> { "s_max code parameter (not in profile)" };
                if (!defaultBar || !defaultSpacing) missing.Add("engineer confirmation of non-default bar diameter/spacing (FD-05 §8)");
                double? req = null;
                if (input.AggregateSizeMm > 0)
                {
                    req = Math.Max(Math.Max(phi, input.AggregateSizeMm!.Value + 5), 20);
                    t.Add(new TraceEntry("d_g", input.AggregateSizeMm.Value, "mm", "engineer input", "ALG-C30"));
                    t.Add(new TraceEntry("s_clear,min", req.Value, "mm", "max(φ, d_g + 5, 20 mm)", "ALG-C30"));
                }
                else missing.Add("maximum aggregate size d_g");
                if (!(clear > 0)) { list.Add(Blocked(SpacingCheckId, lc, loc, "Bars overlap (s ≤ φ).", t)); continue; }
                list.Add(Rec(SpacingCheckId, lc, loc, t, req, clear, missing));
            }
            return new CalculationSet(list);
        }

        // ---------------------------------------------------------------- RC12 anchorage (ALG-C26)
        /// <summary>
        /// Straight bottom-bar anchorage beyond the column face and column starter embedment (ALG-C26):
        /// f_bd = 2.25 η1 η2 f_ctd, f_ctd = α_ct f_ctk,0.05/γ_c (P02, P03), l_b,rqd = (φ/4)(σ_sd/f_bd) with σ_sd = f_yd (full stress,
        /// conservative; the §9.8.2.2 footing bar force is an owner decision), l_bd = α·l_b,rqd with α1…α5 = 1 (conservative)
        /// and l_b,min = max(0.3 l_b,rqd, 10φ, 100 mm). Bottom bars are in good bond (η1 = 1), φ ≤ 32 (η2 = 1).
        /// </summary>
        public static CalculationSet Anchorage(ReinforcementLayout lay, ColumnFootprint col, Length L, Length B, Stress fck, DetailingInput input, CodeProfile profile, string lc)
        {
            var list = new List<CalculationRecord>();
            if (!Params.TryGet(profile, new[] { "P02", "P03", "P04", "P05" }, out var p, out var blocked))
                return new CalculationSet(new[] { Blocked(AnchorageCheckId, lc, Na, blocked!) });
            double fckv = fck.Megapascal;
            if (!(fckv > 0) || !Fin(fckv) || fckv > 50) return new CalculationSet(new[] { Blocked(AnchorageCheckId, lc, Na, "f_ck must be finite, positive and ≤ 50 MPa.") });
            double fctm = 0.30 * Math.Pow(fckv, 2.0 / 3.0);
            bool over = input.CharacteristicTensileStrength5MPa.HasValue;
            double fctk = over ? input.CharacteristicTensileStrength5MPa!.Value : 0.7 * fctm;
            if (!(fctk > 0) || !Fin(fctk)) return new CalculationSet(new[] { Blocked(AnchorageCheckId, lc, Na, "f_ctk,0.05 must be finite and positive.") });
            double fctd = p["P02"] * fctk / p["P03"], fbd = 2.25 * 1.0 * 1.0 * fctd, fyd = p["P05"] / p["P04"];
            List<TraceEntry> Base(double phi) => new List<TraceEntry>
            {
                new TraceEntry("f_ctk,0.05", fctk, "MPa", over ? "engineer input" : "0.7·f_ctm (provisional)", "ALG-C26; CES 149 Table 3.1"),
                new TraceEntry("f_ctd", fctd, "MPa", $"α_ct·f_ctk,0.05/γ_c = {p["P02"]:R}·{fctk:R}/{p["P03"]:R}", "CES 149 §3.1.6(2) (P02, P03)"),
                new TraceEntry("f_bd", fbd, "MPa", "2.25·η1·η2·f_ctd (η1 = 1 good bond, η2 = 1 for φ ≤ 32)", "ALG-C26; CES 149 §8.4.2"),
                new TraceEntry("sigma_sd", fyd, "MPa", "f_yd (full design stress, conservative; §9.8.2.2 bar force not used)", "ALG-C26"),
                new TraceEntry("phi", phi, "mm", "bar diameter", "input"),
            };
            double LbRqd(double phi) => phi / 4 * fyd / fbd;
            double Lbd(double phi, List<TraceEntry> t)
            {
                double lb = LbRqd(phi), lmin = Math.Max(Math.Max(0.3 * lb, 10 * phi), 100), lbd = Math.Max(lb, lmin);
                t.Add(new TraceEntry("l_b,rqd", lb, "mm", "(φ/4)(σ_sd/f_bd)", "ALG-C26; CES 149 §8.4.3"));
                t.Add(new TraceEntry("alpha", 1, "-", "α1·α2·α3·α4·α5 = 1 (conservative)", "ALG-C26; CES 149 §8.4.4"));
                t.Add(new TraceEntry("l_b,min", lmin, "mm", "max(0.3 l_b,rqd, 10φ, 100 mm)", "ALG-C26"));
                t.Add(new TraceEntry("l_bd", lbd, "mm", "max(α·l_b,rqd, l_b,min)", "ALG-C26"));
                return lbd;
            }
            foreach (var dir in new[] { LayerDirection.X, LayerDirection.Y })
            {
                var layer = dir == LayerDirection.X ? lay.Bottom.BarsX : lay.Bottom.BarsY;
                double phi = layer.DiameterMm, c = lay.Bottom.Cover.Millimetre;
                bool isX = dir == LayerDirection.X;
                double half = (isX ? L : B).Millimetre / 2, c0 = (isX ? col.X0 : col.Y0).Millimetre, cc = (isX ? col.Cx : col.Cy).Millimetre / 2;
                foreach (var side in new[] { +1, -1 })
                {
                    string loc = $"bottom bars spanning {dir}, {(side > 0 ? "+" : "−")} side";
                    double projection = half - side * c0 - cc;
                    var t = Base(phi);
                    if (phi > 32) { list.Add(Blocked(AnchorageCheckId, lc, loc, "φ > 32 mm: η2 and large-bar rules outside scope.", t)); continue; }
                    double avail = projection - c;
                    t.Add(new TraceEntry("projection", projection, "mm", "column face to foundation edge", "geometry"));
                    t.Add(new TraceEntry("l_avail", avail, "mm", "projection − end cover (straight bar)", "ALG-C26"));
                    if (!(avail > 0)) { list.Add(Blocked(AnchorageCheckId, lc, loc, "No anchorage length beyond the column face (face at/outside the edge or within the end cover).", t)); continue; }
                    double lbd = Lbd(phi, t);
                    list.Add(Rec(AnchorageCheckId, lc, loc, t, lbd, avail,
                        new List<string> { "footing bar-force method decision (CES 149 §9.8.2.2) and controlled verification of ALG-C26 constants" }));
                }
            }
            // column starters
            {
                string loc = "column starter bars";
                if (!(input.StarterBarDiameterMm > 0) || !(input.StarterEmbedmentMm > 0))
                    list.Add(new CalculationRecord(CheckResult.Evaluate(AnchorageCheckId, null, null, CheckBasis.Screening,
                        missingInputs: new[] { "column starter bar diameter and straight embedment (starter data)" }), lc, loc, Array.Empty<TraceEntry>()));
                else
                {
                    double phi = input.StarterBarDiameterMm!.Value, avail = input.StarterEmbedmentMm!.Value;
                    var t = Base(phi);
                    double maxEmbed = lay.Thickness.Millimetre - lay.Bottom.Cover.Millimetre - lay.Bottom.BarsX.DiameterMm - lay.Bottom.BarsY.DiameterMm;
                    t.Add(new TraceEntry("l_avail", avail, "mm", "engineer input (straight embedment)", "starter data"));
                    t.Add(new TraceEntry("l_avail,max", maxEmbed, "mm", "h − c − φx − φy (starters on the bottom mat)", "geometry"));
                    if (phi > 32) list.Add(Blocked(AnchorageCheckId, lc, loc, "φ > 32 mm: outside scope.", t));
                    else if (avail > maxEmbed + 1e-9) list.Add(Blocked(AnchorageCheckId, lc, loc, "Declared starter embedment exceeds the depth available above the bottom mat.", t));
                    else
                    {
                        double lbd = Lbd(phi, t);
                        list.Add(Rec(AnchorageCheckId, lc, loc, t, lbd, avail,
                            new List<string> { "starter detail (bends, laps, interface) verification (ALG-C26)" }));
                    }
                }
            }
            return new CalculationSet(list);
        }

        // ---------------------------------------------------------------- RC11 crack control (ALG-C29)
        /// <summary>
        /// SLS cracked-section steel stress at each column face (bx²/2 = α_e A_s (d − x), z = d − x/3, σ_s = m/(A_s z)) as the
        /// crack-control diagnostic. w_k = s_r,max(ε_sm − ε_cm) needs w_max (exposure), load duration (k_t, E_c,eff) and the
        /// k3/k4 NDPs, which are not in the profile: the result is NOT VERIFIED (never a PASS).
        /// </summary>
        public static CalculationSet Crack(LoadAccountingResult loads, ColumnFootprint col, ReinforcementLayout lay, Stress fck, DetailingInput input)
        {
            string lc = loads.LoadCaseId;
            if (!loads.IsValid || loads.Contact == null || !loads.Contact.IsMathematicallyValid)
                return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, "Load accounting / contact not valid: " + loads.Detail) });
            double fckv = fck.Megapascal;
            if (!(fckv > 0) || !Fin(fckv) || fckv > 50) return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, "f_ck must be finite, positive and ≤ 50 MPa.") });
            bool ecIn = input.EffectiveConcreteModulusGPa.HasValue;
            double ec = ecIn ? input.EffectiveConcreteModulusGPa!.Value : 22 * Math.Pow((fckv + 8) / 10, 0.3);
            if (!(ec > 0) || !Fin(ec)) return new CalculationSet(new[] { Blocked(CrackCheckId, lc, Na, "Effective concrete modulus must be finite and positive.") });
            double ae = EsMPa / (ec * 1000), h = lay.Thickness.Millimetre;
            var list = new List<CalculationRecord>();
            foreach (var fm in FaceMoments(loads, col))
            {
                bool hog = fm.M < 0 && ToleranceRegistry.Compare("TOL-T01", Moment.KilonewtonMetres(fm.M), Moment.KilonewtonMetres(0)).Outcome != ComparisonOutcome.Within;
                string loc = $"{fm.Label}, {(hog ? "top" : "bottom")} steel (SLS)";
                var t = new List<TraceEntry>
                {
                    new TraceEntry("m_Ed,SLS", fm.M, "kN·m/m", "SLS structural moment at the face per metre", "FD-03 ETD-05"),
                    new TraceEntry("E_c", ec, "GPa", ecIn ? "engineer input (load duration)" : "E_cm = 22[(f_ck + 8)/10]^0.3 short-term (provisional)", "CES 149 Table 3.1"),
                    new TraceEntry("alpha_e", ae, "-", "E_s/E_c", "ALG-C29"),
                };
                if (fm.Beyond) { list.Add(Blocked(CrackCheckId, lc, loc, "Critical section (column face) lies at or outside the actual foundation geometry.", t)); continue; }
                var face = hog ? lay.Top : lay.Bottom;
                var missing = new List<string>();
                if (!(input.CrackWidthLimitMm > 0)) missing.Add("w_max for the exposure class");
                if (!ecIn) missing.Add("load duration / effective modulus (k_t, E_c,eff)");
                missing.Add("k3/k4 crack-spacing NDPs (not in profile)");
                if (face == null) { missing.Insert(0, "top reinforcement (hogging SLS moment)"); list.Add(new CalculationRecord(CheckResult.Evaluate(CrackCheckId, null, null, CheckBasis.Screening, missingInputs: missing), lc, loc, t)); continue; }
                var dir = fm.IsX ? LayerDirection.X : LayerDirection.Y;
                double d = face.EffectiveDepthMm(dir, h), As = face.AreaPerMetre(dir), b = 1000, M = Math.Abs(fm.M) * 1e6;
                double A = ae * As;
                double x = (-A + Math.Sqrt(A * A + 2 * b * A * d)) / b, z = d - x / 3, sigma = M / (As * z);
                t.Add(new TraceEntry("d", d, "mm", "layer-order effective depth", "E06 §3"));
                t.Add(new TraceEntry("A_s", As, "mm²/m", "provided", "input"));
                t.Add(new TraceEntry("x_cr", x, "mm", "b x²/2 = α_e A_s (d − x)", "ALG-C29"));
                t.Add(new TraceEntry("z_cr", z, "mm", "d − x/3", "ALG-C29"));
                t.Add(new TraceEntry("sigma_s", sigma, "MPa", "m/(A_s z)", "ALG-C29"));
                if (input.CrackWidthLimitMm > 0) t.Add(new TraceEntry("w_max", input.CrackWidthLimitMm!.Value, "mm", "engineer input" + (input.ExposureClass != null ? " (" + input.ExposureClass + ")" : ""), "ALG-C29"));
                list.Add(new CalculationRecord(CheckResult.Evaluate(CrackCheckId, null, null, CheckBasis.Screening, missingInputs: missing), lc, loc, t));
            }
            return new CalculationSet(list);
        }

        // ---------------------------------------------------------------- RC10 local bearing (ALG-C27)
        /// <summary>F_Rdu = A_c0·f_cd (no dispersion enhancement, conservative), f_cd = α_cc f_ck/γ_c (P01, P03); N = imported column compression.</summary>
        public static CalculationRecord LocalBearing(LoadAccountingResult loads, ColumnFootprint col, Stress fck, CodeProfile profile)
        {
            string lc = loads.LoadCaseId, loc = "column/footing interface";
            if (!loads.IsValid) return Blocked(LocalBearingCheckId, lc, loc, "Load accounting not valid: " + loads.Detail);
            if (!Params.TryGet(profile, new[] { "P01", "P03" }, out var p, out var blocked)) return Blocked(LocalBearingCheckId, lc, loc, blocked!);
            double fckv = fck.Megapascal, ac0 = col.Cx.Metre * col.Cy.Metre, N = loads.ColumnLoadKN;
            if (!(fckv > 0) || !Fin(fckv) || !(ac0 > 0) || !Fin(ac0)) return Blocked(LocalBearingCheckId, lc, loc, "f_ck and the loaded area must be finite and positive.");
            double fcd = p["P01"] * fckv / p["P03"], frdu = ac0 * fcd * 1000;
            var t = new List<TraceEntry>
            {
                new TraceEntry("N_Ed", N, "kN", "imported column compression (structural vertical minus included design weights)", "FD-03 ETD-07"),
                new TraceEntry("A_c0", ac0, "m²", "loaded area (column footprint)", "geometry"),
                new TraceEntry("f_cd", fcd, "MPa", "α_cc·f_ck/γ_c (P01, P03)", "CES 149 §3.1.6"),
                new TraceEntry("F_Rdu", frdu, "kN", "A_c0·f_cd (no √(A_c1/A_c0) enhancement, conservative)", "ALG-C27; CES 149 §6.7"),
            };
            if (!(N > 0)) return new CalculationRecord(CheckResult.NotApplicable(LocalBearingCheckId, "No column compression in this combination (N ≤ 0)."), lc, loc, t);
            return new CalculationRecord(CheckResult.ScreeningWithOpenItems(LocalBearingCheckId, N, frdu,
                new[] { "RC10 controlled definition and verification of P01/P03 (provisional)" }), lc, loc, t);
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
