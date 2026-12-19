using System;
using System.Collections.Generic;
using Ksd.Domain.Checks;

namespace Ksd.Engineering.Pipeline
{
    /// <summary>
    /// R1 audit W05 (gate 5): CANDIDATE applicability criteria for the rigid-footing (linear contact pressure) analytical method.
    /// The classifier itself holds no limits. Production use since R1-T8 (PO decision P5): <see cref="AnalyticalDomain"/>, AC-1 only, limit 2.0.
    /// CES 149/158 give no universal rigidity threshold (EV-03); the limits are PO decisions (AC-1…AC-4 in
    /// docs/eng/R1-corrections/W05-Analytical-Applicability.md), informed by evidence/r1-corrections/w05 (diagnostic only).
    /// </summary>
    public static class AnalyticalApplicabilityCandidate
    {
        public enum Verdict { WithinCandidateDomain, OutsideCandidateDomain, NotVerified }

        public sealed class Limits
        {
            /// <summary>AC-1: maximum (projection beyond the support face)/h.</summary>
            public double MaxOverhangToDepth { get; set; } = double.NaN;
            /// <summary>AC-2: minimum relative stiffness K_r = (E_c/E_s)·(h/L)³/12 (ACI 336.2R form, L = larger plan dimension).</summary>
            public double MinRelativeStiffness { get; set; } = double.NaN;
            /// <summary>False: AC-2 is not part of the decision (PO decision P5 leaves K_r out).</summary>
            public bool UseRelativeStiffness { get; set; } = true;
        }

        public sealed class Result
        {
            internal Result(Verdict v, double overhangRatio, double? kr, IReadOnlyList<string> reasons, IReadOnlyList<TraceEntry> trace)
            { Verdict = v; OverhangRatio = overhangRatio; RelativeStiffness = kr; Reasons = reasons; Trace = trace; }
            public Verdict Verdict { get; }
            public double OverhangRatio { get; }
            public double? RelativeStiffness { get; }
            public IReadOnlyList<string> Reasons { get; }
            public IReadOnlyList<TraceEntry> Trace { get; }
        }

        /// <summary>All lengths in m; E_c and E_s in MPa (E_s null → AC-2 NOT VERIFIED). Support offsets (x0, y0) from the plan centroid.</summary>
        public static Result Classify(double L, double B, double h, double cx, double cy, double x0, double y0, double ecMPa, double? esMPa, Limits limits)
        {
            if (limits == null) throw new ArgumentNullException(nameof(limits));
            foreach (var v in new[] { L, B, h, cx, cy, ecMPa })
                if (!(v > 0) || double.IsInfinity(v)) throw new ArgumentOutOfRangeException(nameof(L), "Geometry and E_c must be finite and positive.");
            var reasons = new List<string>();
            var trace = new List<TraceEntry>();
            double ovX = Math.Max(L / 2 - (x0 + cx / 2), (x0 - cx / 2) + L / 2), ovY = Math.Max(B / 2 - (y0 + cy / 2), (y0 - cy / 2) + B / 2);
            double ratio = Math.Max(ovX, ovY) / h;
            trace.Add(new TraceEntry("overhang/h", ratio, "-", $"max projection beyond the support face / h = max({ovX:R}, {ovY:R})/{h:R}", "W05 AC-1 (candidate)"));
            bool notVerified = false, outside = false;
            if (double.IsNaN(limits.MaxOverhangToDepth)) { notVerified = true; reasons.Add("AC-1 limit not approved (PO decision)."); }
            else if (ratio > limits.MaxOverhangToDepth * (1 + 1e-9)) {  /* rounding of lengths in m: the limit itself is inside */ outside = true; reasons.Add($"AC-1: overhang/h = {ratio:0.###} > {limits.MaxOverhangToDepth:R}."); }

            double? kr = null;
            if (!limits.UseRelativeStiffness) { }
            else if (esMPa is double es && es > 0)
            {
                double lMax = Math.Max(L, B);
                kr = ecMPa / es * Math.Pow(h / lMax, 3) / 12;
                trace.Add(new TraceEntry("K_r", kr.Value, "-", "(E_c/E_s)·(h/L_max)³/12", "W05 AC-2 (candidate; ACI 336.2R form)"));
                if (double.IsNaN(limits.MinRelativeStiffness)) { notVerified = true; reasons.Add("AC-2 limit not approved (PO decision)."); }
                else if (kr.Value < limits.MinRelativeStiffness) { outside = true; reasons.Add($"AC-2: K_r = {kr.Value:0.###} < {limits.MinRelativeStiffness:R}."); }
            }
            else { notVerified = true; reasons.Add("AC-2: soil modulus E_s not declared (geotechnical input)."); }

            var verdict = outside ? Verdict.OutsideCandidateDomain : notVerified ? Verdict.NotVerified : Verdict.WithinCandidateDomain;
            return new Result(verdict, ratio, kr, reasons, trace);
        }
    }

    /// <summary>
    /// R1-T8 (gate 5, PO decision P5 of 2026-12-19): the rigid-footing method is used for overhang/h ≤ 2.0. Inside, the peak contact pressure is
    /// multiplied by 1.07 in the bearing checks that use it (the W05 study found up to 6.3 % above the rigid peak at λ ≤ 2.0). Outside, every check
    /// that uses the linear contact pressure is NOT VERIFIED with the request for a FEM analysis; a computed FAIL stays visible.
    /// K_r is not evaluated. E_c basis: the study behind the 2.0 and the 1.07 used the gross (uncracked) E_c = 30 GPa, ν = 0.2; λ itself needs no E_c.
    /// </summary>
    public static class AnalyticalDomain
    {
        public const double MaxOverhangToDepth = 2.0, PeakPressureFactor = 1.07, StudyConcreteModulusMPa = 30000;
        public const string EcBasis = "E_c basis: gross (uncracked) 30 GPa, ν = 0.2, in the calibration study (W05); K_r not evaluated (PO decision P5)";

        /// <summary>Checks whose demand comes from the linear contact pressure.</summary>
        public static readonly IReadOnlyCollection<string> PressureChecks = new HashSet<string>(StringComparer.Ordinal)
        {
            Geotechnical.GeotechnicalChecks.BearingSls, Geotechnical.GeotechnicalChecks.BearingUls, Geotechnical.GeotechnicalChecks.BearingSeismic,
            Concrete.Flexure.CheckId, Concrete.OneWayShear.CheckId, Concrete.ConcentricPunching.CheckId, Concrete.Detailing.CrackCheckId, Concrete.Detailing.AnchorageCheckId,
        };

        public static AnalyticalApplicabilityCandidate.Result Classify(double L, double B, double h, Concrete.ColumnFootprint s) =>
            AnalyticalApplicabilityCandidate.Classify(L, B, h, s.Cx.Metre, s.Cy.Metre, s.X0.Metre, s.Y0.Metre, StudyConcreteModulusMPa, null,
                new AnalyticalApplicabilityCandidate.Limits { MaxOverhangToDepth = MaxOverhangToDepth, UseRelativeStiffness = false });

        public static string OpenItem(AnalyticalApplicabilityCandidate.Result r) =>
            $"FEM required: overhang/h = {r.OverhangRatio:0.###} > {MaxOverhangToDepth:0.0}, outside the domain of the rigid-footing method (gate 5, P5)";

        /// <summary>Adds the open item to a record of <see cref="PressureChecks"/>. U, trace and a computed FAIL are kept; BLOCKED and NOT APPLICABLE are unchanged.</summary>
        internal static CalculationRecord Apply(AnalyticalApplicabilityCandidate.Result r, CalculationRecord c, Domain.CodeProfiles.CodeProfile profile)
        {
            if (r.Verdict == AnalyticalApplicabilityCandidate.Verdict.WithinCandidateDomain || !((HashSet<string>)PressureChecks).Contains(c.Result.CheckId)) return c;
            return Pipeline.OpenItem.Add(c, OpenItem(r), profile, r.Trace[0]);
        }
    }

    /// <summary>Adds an open item to a computed record. U, trace and a computed FAIL are kept; BLOCKED and NOT APPLICABLE are unchanged.</summary>
    internal static class OpenItem
    {
        internal static CalculationRecord Add(CalculationRecord c, string item, Domain.CodeProfiles.CodeProfile profile, TraceEntry? trace = null)
        {
            if (c.Result.Status != CheckStatus.Pass && c.Result.Status != CheckStatus.NotVerified) return c;
            // a result that the profile gate blocks (unresolved parameter) stays as it is, so that BLOCKED is not softened to NOT VERIFIED
            if (Domain.CodeProfiles.ProfileGate.Apply(Domain.CodeProfiles.CheckDefinitionRegistry.Controlled, c.Result, profile).UnresolvedParameters.Count > 0) return c;
            var open = new List<string>(c.Result.MissingInputs) { item };
            var res = c.Result.Utilization is { } u ? CheckResult.ScreeningWithOpenItems(c.Result.CheckId, u.Value, 1, open) : CheckResult.Evaluate(c.Result.CheckId, null, null, CheckBasis.Screening, missingInputs: open);
            var t = new List<TraceEntry>(c.Trace); if (trace != null) t.Add(trace);
            return new CalculationRecord(res.WithParameterKeys(c.Result.ParameterKeys), c.LoadCaseId, c.Location, t);
        }
    }
}
