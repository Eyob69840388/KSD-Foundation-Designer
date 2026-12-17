using System;
using Ksd.Engineering.Pipeline;
using Xunit;
using V = Ksd.Engineering.Pipeline.AnalyticalApplicabilityCandidate.Verdict;

namespace Ksd.Core.Tests
{
    /// <summary>R1 audit W05 (gate 5): inactive candidate applicability classifier; limits are test inputs, not production values.</summary>
    public class R1Audit_AnalyticalApplicabilityTests
    {
        private static readonly AnalyticalApplicabilityCandidate.Limits Candidate = new AnalyticalApplicabilityCandidate.Limits { MaxOverhangToDepth = 2.0, MinRelativeStiffness = 0.5 };

        [Fact]
        public void Row88_geometry_overhang_ratio_and_relative_stiffness_closed_form()
        {
            // 3 × 3 × 0.6 m, column 0.4 m centred: projection 1.3 m → 1.3/0.6 = 2.1667; E_c 30 000 MPa, E_s 150 MPa → K_r = 200·(0.2)³/12 = 0.13333
            var r = AnalyticalApplicabilityCandidate.Classify(3, 3, 0.6, 0.4, 0.4, 0, 0, 30000, 150, Candidate);
            Assert.Equal(1.3 / 0.6, r.OverhangRatio, 12);
            Assert.Equal(200 * Math.Pow(0.2, 3) / 12, r.RelativeStiffness!.Value, 12);
            Assert.Equal(V.OutsideCandidateDomain, r.Verdict);
            Assert.Equal(2, r.Reasons.Count);
        }

        [Fact]
        public void Eccentric_support_uses_the_larger_projection()
        {
            var r = AnalyticalApplicabilityCandidate.Classify(3, 2, 0.8, 0.4, 0.4, 0.3, 0, 30000, 50, Candidate);   // K_r = 600·(0.8/3)³/12 = 0.948
            Assert.Equal((1.5 + 0.3 - 0.2) / 0.8, r.OverhangRatio, 12);   // 2.0 → on the limit, within
            Assert.Equal(V.WithinCandidateDomain, r.Verdict);
        }

        [Fact]
        public void Missing_soil_modulus_or_unapproved_limit_is_not_verified_never_within()
        {
            Assert.Equal(V.NotVerified, AnalyticalApplicabilityCandidate.Classify(2, 2, 0.8, 0.4, 0.4, 0, 0, 30000, null, Candidate).Verdict);
            Assert.Equal(V.NotVerified, AnalyticalApplicabilityCandidate.Classify(2, 2, 0.8, 0.4, 0.4, 0, 0, 30000, 50, new AnalyticalApplicabilityCandidate.Limits()).Verdict);
            // an exceeded approved limit still reports OUTSIDE even if another item is not verified
            Assert.Equal(V.OutsideCandidateDomain, AnalyticalApplicabilityCandidate.Classify(5, 5, 0.4, 0.4, 0.4, 0, 0, 30000, null, Candidate).Verdict);
        }

        [Fact]
        public void Invalid_geometry_throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AnalyticalApplicabilityCandidate.Classify(0, 2, 0.8, 0.4, 0.4, 0, 0, 30000, 50, Candidate));
            Assert.Throws<ArgumentOutOfRangeException>(() => AnalyticalApplicabilityCandidate.Classify(2, 2, double.NaN, 0.4, 0.4, 0, 0, 30000, 50, Candidate));
        }
    }
}
