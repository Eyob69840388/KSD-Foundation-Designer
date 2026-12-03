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
    public enum LayerDirection { X, Y }

    /// <summary>Uniform bar layer: diameter and spacing (mm). As per metre = π φ²/4 × 1000/s (E06 §3).</summary>
    public sealed class BarLayer
    {
        public BarLayer(double diameterMm, double spacingMm)
        {
            if (!(diameterMm > 0) || double.IsInfinity(diameterMm)) throw new ArgumentOutOfRangeException(nameof(diameterMm), "Bar diameter must be finite and positive.");
            if (!(spacingMm > 0) || double.IsInfinity(spacingMm)) throw new ArgumentOutOfRangeException(nameof(spacingMm), "Bar spacing must be finite and positive.");
            DiameterMm = diameterMm; SpacingMm = spacingMm;
        }

        public double DiameterMm { get; }
        public double SpacingMm { get; }
        public double AreaPerMetre => Math.PI * DiameterMm * DiameterMm / 4 * 1000 / SpacingMm;
    }

    /// <summary>One face (bottom or top) with two orthogonal layers; <see cref="Outer"/> is the layer nearest the face.</summary>
    public sealed class FaceReinforcement
    {
        public FaceReinforcement(Length cover, BarLayer barsSpanningX, BarLayer barsSpanningY, LayerDirection outer)
        {
            Cover = cover; BarsX = barsSpanningX ?? throw new ArgumentNullException(nameof(barsSpanningX));
            BarsY = barsSpanningY ?? throw new ArgumentNullException(nameof(barsSpanningY)); Outer = outer;
        }

        /// <summary>Cover to the outer bar (input; minimum cover is RC02, PD-3).</summary>
        public Length Cover { get; }
        public BarLayer BarsX { get; }
        public BarLayer BarsY { get; }
        public LayerDirection Outer { get; }

        /// <summary>Effective depth for the bars spanning <paramref name="dir"/>: d1 = h − c − φ1/2; d2 = h − c − φ1 − φ2/2 (touching crossing bars, E06 §3).</summary>
        public double EffectiveDepthMm(LayerDirection dir, double thicknessMm)
        {
            var outer = Outer == LayerDirection.X ? BarsX : BarsY;
            var inner = Outer == LayerDirection.X ? BarsY : BarsX;
            double c = Cover.Millimetre;
            return dir == Outer ? thicknessMm - c - outer.DiameterMm / 2 : thicknessMm - c - outer.DiameterMm - inner.DiameterMm / 2;
        }

        public double AreaPerMetre(LayerDirection dir) => dir == LayerDirection.X ? BarsX.AreaPerMetre : BarsY.AreaPerMetre;
    }

    /// <summary>Slab reinforcement layout with actual layer order (FD-03 ETD-06; E06 §3).</summary>
    public sealed class ReinforcementLayout
    {
        public ReinforcementLayout(Length thickness, FaceReinforcement bottom, FaceReinforcement? top = null)
        {
            Thickness = thickness; Bottom = bottom ?? throw new ArgumentNullException(nameof(bottom)); Top = top;
        }

        public Length Thickness { get; }
        public FaceReinforcement Bottom { get; }
        /// <summary>Top reinforcement where required (hogging); null when none is provided.</summary>
        public FaceReinforcement? Top { get; }

        /// <summary>Bottom layer as used by RC04/RC06.</summary>
        public SlabReinforcement ToSlabReinforcement() => new SlabReinforcement(
            Length.Millimetres(Bottom.EffectiveDepthMm(LayerDirection.X, Thickness.Millimetre)),
            Length.Millimetres(Bottom.EffectiveDepthMm(LayerDirection.Y, Thickness.Millimetre)),
            Bottom.AreaPerMetre(LayerDirection.X), Bottom.AreaPerMetre(LayerDirection.Y));
    }

    /// <summary>
    /// Flexure screening RC03 (CES 149 §6.1, §9.2.1.1; FD-03 ETD-05/ETD-06; ADV-01 ALG-C20) with RC01 material values
    /// reported in the trace and the RC02 cover record. Moments at the four column faces from the exact integral of the
    /// structural net upward pressure beyond each face, over the full foundation width (uniform distribution per metre).
    /// Rectangular stress block λ = 0.8, η = 1.0 (fck ≤ 50 MPa, provisional), singly reinforced, steel yield verified
    /// (εcu3 = 0.0035, Es = 200 GPa); otherwise BLOCKED (strain compatibility ALG-C32 not in scope).
    /// Required steel is reported separately from provided-steel resistance: sizing/optimisation and detailing are NOT done here.
    /// </summary>
    public static class Flexure
    {
        public const string CheckId = "RC03-FLEXURE";
        public const string CoverCheckId = "RC02-COVER";
        public const double Lambda = 0.8, Eta = 1.0, EpsCu3 = 0.0035, EsMPa = 200000;

        public sealed class Result
        {
            public CalculationSet Flexure { get; internal set; } = null!;
            public CalculationRecord Cover { get; internal set; } = null!;
        }

        public static Result Evaluate(LoadAccountingResult loads, ColumnFootprint col, ReinforcementLayout layout, Stress fck, CodeProfile profile)
        {
            if (loads == null || col == null || layout == null || profile == null) throw new ArgumentNullException();
            var res = new Result { Cover = CoverRecord(loads, layout) };
            string lc = loads.LoadCaseId;
            CalculationRecord Blocked(string why) =>
                new CalculationRecord(CheckResult.Evaluate(CheckId, null, null, blockedReason: why), lc, "n/a", Array.Empty<TraceEntry>());

            string? geom = LayoutInvalid(loads, layout);
            if (geom != null) { res.Flexure = new CalculationSet(new[] { Blocked(geom) }); return res; }
            string? invalid = Params.ValidateInputs(loads, col, layout.ToSlabReinforcement(), fck);
            if (invalid != null) { res.Flexure = new CalculationSet(new[] { Blocked(invalid) }); return res; }
            if (layout.Top != null)
            {
                foreach (var dir in new[] { LayerDirection.X, LayerDirection.Y })
                    if (!(layout.Top.EffectiveDepthMm(dir, layout.Thickness.Millimetre) > 0))
                    { res.Flexure = new CalculationSet(new[] { Blocked("Top effective depths must be positive.") }); return res; }
            }
            double fckv = fck.Megapascal;
            if (fckv > 50) { res.Flexure = new CalculationSet(new[] { Blocked("fck > 50 MPa: provisional stress block (λ = 0.8, η = 1.0) not applicable.") }); return res; }
            if (!Params.TryGet(profile, Params.Def(CheckId).RequiredParameterIds, out var p, out var blocked))
            { res.Flexure = new CalculationSet(new[] { Blocked(blocked!) }); return res; }

            double fcd = p["P01"] * fckv / p["P03"], fyk = p["P05"], fyd = fyk / p["P04"];
            double fctm = 0.30 * Math.Pow(fckv, 2.0 / 3.0);
            double h = layout.Thickness.Millimetre, L = loads.L.Metre, B = loads.B.Metre;
            var list = new List<CalculationRecord>();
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
                    Mtot = side * raw;   // + sagging (bottom tension)
                }
                double m = Mtot / width;   // kN·m per metre
                bool hog = m < 0 && ToleranceRegistry.Compare("TOL-T01", Moment.KilonewtonMetres(m), Moment.KilonewtonMetres(0)).Outcome != ComparisonOutcome.Within;
                var faceR = hog ? layout.Top : layout.Bottom;
                var ldir = isX ? LayerDirection.X : LayerDirection.Y;
                string loc = $"{dir}{(side > 0 ? "+" : "−")} column face at {(isX ? "x" : "y")} = {face:R} m, {(hog ? "top" : "bottom")} steel";
                var t = new List<TraceEntry>
                {
                    new TraceEntry("f_cd", fcd, "MPa", $"α_cc·f_ck/γ_c = {p["P01"]:R}·{fckv:R}/{p["P03"]:R}", "RC01: CES 149 §3.1.6 (P01, P03)"),
                    new TraceEntry("f_yd", fyd, "MPa", $"f_yk/γ_s = {fyk:R}/{p["P04"]:R}", "RC01: CES 149 §3.2.7 (P04, P05)"),
                    new TraceEntry("f_ctm", fctm, "MPa", "0.30·f_ck^(2/3) (f_ck ≤ 50)", "RC01: CES 149 Table 3.1"),
                    new TraceEntry("x_face", face, "m", "column face", "FD-03 ETD-05"),
                    new TraceEntry("M_Ed,total", Mtot, "kN·m", beyond ? "face at/beyond the edge: no cantilever" : "∫ p_struct·lever dA beyond the face (+ sagging)", "FD-03 ETD-05"),
                    new TraceEntry("b", width * 1000, "mm", "full foundation width (uniform per-metre distribution)", "FD-03 ETD-05"),
                    new TraceEntry("m_Ed", m, "kN·m/m", "M_Ed,total / b", "FD-03 ETD-05"),
                };
                if (beyond)
                {
                    list.Add(new CalculationRecord(CheckResult.Evaluate(CheckId, null, null,
                        blockedReason: "Critical section (column face) lies at or outside the actual foundation geometry: no cantilever section exists."), lc, loc, t));
                    continue;
                }
                if (faceR == null)
                {
                    t.Add(new TraceEntry("top_required", 1, "-", "hogging moment: top reinforcement required", "E06-03"));
                    list.Add(new CalculationRecord(CheckResult.Evaluate(CheckId, null, null, missingInputs: new[] { "top reinforcement (hogging moment at " + loc + ")" }), lc, loc, t));
                    continue;
                }
                double d = faceR.EffectiveDepthMm(ldir, h), As = faceR.AreaPerMetre(ldir), b = 1000;
                double M = Math.Abs(m) * 1e6;   // N·mm per metre
                t.Add(new TraceEntry("d", d, "mm", hog ? "top layer effective depth" : "h − c − φ (layer order)", "E06 §3"));
                t.Add(new TraceEntry("A_s,prov", As, "mm²/m", "π φ²/4 × 1000/s", "E06 §3"));
                // required steel (singly reinforced)
                double disc = d * d - 2 * M / (Eta * fcd * b);
                double? AsReq = null;
                if (disc >= 0)
                {
                    double xr = (d - Math.Sqrt(disc)) / Lambda, zr = d - Lambda * xr / 2;
                    AsReq = M == 0 ? 0 : M / (fyd * zr);
                    t.Add(new TraceEntry("x_req", xr, "mm", "[d − √(d² − 2M/(η f_cd b))]/λ", "ALG-C20"));
                    t.Add(new TraceEntry("z_req", zr, "mm", "d − λx/2", "ALG-C20"));
                    t.Add(new TraceEntry("A_s,req", AsReq.Value, "mm²/m", "M/(f_yd·z)", "ALG-C20"));
                }
                else t.Add(new TraceEntry("A_s,req_feasible", 0, "-", "no real root: singly reinforced section cannot develop M (increase depth)", "ALG-C20"));
                double AsMin = Math.Max(0.26 * fctm / fyk, 0.0013) * b * d;
                t.Add(new TraceEntry("A_s,min", AsMin, "mm²/m", "max(0.26 f_ctm/f_yk, 0.0013)·b_t·d (footing applicability pending, RC13)", "CES 149 §9.2.1.1(1); ALG-C20"));
                t.Add(new TraceEntry("A_s,max_checked", 0, "-", "maximum steel not in the code profile (ALG-C20 'from the profile'): not checked", "ALG-C20"));
                // resistance of the provided steel
                double x = As * fyd / (Eta * fcd * b * Lambda);
                double epsS = EpsCu3 * (d - x) / x, epsYd = fyd / EsMPa;
                double MRd = As * fyd * (d - Lambda * x / 2) / 1e6;
                t.Add(new TraceEntry("x", x, "mm", "A_s f_yd/(η f_cd b λ)", "CES 149 §3.1.7"));
                t.Add(new TraceEntry("eps_s", epsS, "-", "ε_cu3·(d − x)/x", "CES 149 Table 3.1 (ε_cu3 = 0.0035)"));
                t.Add(new TraceEntry("eps_yd", epsYd, "-", "f_yd/E_s (E_s = 200 GPa)", "CES 149 §3.2.7(4)"));
                if (!(epsS >= epsYd))
                {
                    list.Add(new CalculationRecord(CheckResult.Evaluate(CheckId, null, null,
                        blockedReason: "Provided steel does not yield (ε_s < ε_yd): strain-compatibility analysis (ALG-C32) or a deeper section is required."), lc, loc, t));
                    continue;
                }
                t.Add(new TraceEntry("M_Rd", MRd, "kN·m/m", "A_s f_yd (d − λx/2)", "CES 149 §6.1"));
                double uM = Math.Abs(m) / MRd, uMin = AsMin / As;
                double U = Math.Max(uM, uMin);
                t.Add(new TraceEntry("U_M", uM, "-", "|m_Ed|/M_Rd", "D1"));
                t.Add(new TraceEntry("U_min", uMin, "-", "A_s,min/A_s,prov", "ALG-C20"));
                if (AsReq.HasValue) t.Add(new TraceEntry("U_As", AsReq.Value / As, "-", "A_s,req/A_s,prov (sizing indicator)", "ALG-C20"));
                t.Add(new TraceEntry("U", U, "-", "max(U_M, U_min)", "ALG-C20"));
                // Screening only: footing-specific minimum steel (RC13), maximum reinforcement (not in the profile) and the governing
                // cover (RC02, PD-3) are unverified, so a computed U ≤ 1 is NOT VERIFIED; U > 1 is a FAIL. M_Rd and A_s are diagnostics.
                t.Add(new TraceEntry("final_pass_prerequisites_open", 3, "-", "RC13 footing minimum steel; maximum reinforcement (profile); RC02 governing cover (PD-3)", "ALG-C20; FD-05 RC02/RC13"));
                var cr = CheckResult.Evaluate(CheckId, U, 1.0, CheckBasis.Screening);
                list.Add(new CalculationRecord(cr, lc, loc, t));
            }
            res.Flexure = new CalculationSet(list);
            return res;
        }

        private static string? LayoutInvalid(LoadAccountingResult loads, ReinforcementLayout layout)
        {
            if (!loads.IsValid) return null;   // reported by ValidateInputs
            double h = layout.Thickness.Millimetre;
            if (ToleranceRegistry.Compare("TOL-T01", layout.Thickness, loads.Thickness).Outcome != ComparisonOutcome.Within)
                return "Reinforcement layout thickness differs from the foundation thickness.";
            foreach (var f in new[] { layout.Bottom, layout.Top })
            {
                if (f == null) continue;
                if (!(f.Cover.Millimetre > 0)) return "Cover must be positive.";
            }
            if (layout.Top != null && layout.Bottom.Cover.Millimetre + layout.Top.Cover.Millimetre >= h) return "Covers exceed the thickness.";
            return null;
        }

        private static CalculationRecord CoverRecord(LoadAccountingResult loads, ReinforcementLayout layout)
        {
            var t = new List<TraceEntry> { new TraceEntry("c_bottom", layout.Bottom.Cover.Millimetre, "mm", "provided cover to outer bottom bar", "input") };
            if (layout.Top != null) t.Add(new TraceEntry("c_top", layout.Top.Cover.Millimetre, "mm", "provided cover to outer top bar", "input"));
            return new CalculationRecord(CheckResult.Evaluate(CoverCheckId, null, null,
                blockedReason: "Minimum cover c_min,dur / casting condition unresolved (P13, PD-3); nominal cover P17 requires engineer confirmation. Provided cover used for effective depths only."),
                loads.LoadCaseId, "bottom/top faces", t);
        }
    }
}
