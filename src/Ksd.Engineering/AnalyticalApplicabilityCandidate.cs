using System;
using System.Collections.Generic;
using Ksd.Domain.Checks;

namespace Ksd.Engineering.Pipeline
{
    /// <summary>
    /// R1 audit W05 (gate 5): CANDIDATE applicability criteria for the rigid-footing (linear contact pressure) analytical method.
    /// INACTIVE: not called by the pipeline; produces no CheckResult; limits are caller-supplied (no production values).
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
            else if (ratio > limits.MaxOverhangToDepth) { outside = true; reasons.Add($"AC-1: overhang/h = {ratio:0.###} > {limits.MaxOverhangToDepth:R}."); }

            double? kr = null;
            if (esMPa is double es && es > 0)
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
}
