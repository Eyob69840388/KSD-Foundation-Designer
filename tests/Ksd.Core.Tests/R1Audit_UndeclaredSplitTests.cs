using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// AUD-R1-024: without a declared permanent split, RC09 does not use the combination's N to decide that the joint is closed.
    /// Any interface moment → BLOCKED with the request for G_k. No interface moment → only c·f_ctd counts (σ_n = 0) and the result is NOT VERIFIED (R1-T3, PO decision P2; PASS before).
    /// Cases and expected values: the auditor's DR-05 part B (audit/r1/evidence/delta/dr05-minimum-n-e54f422.md on the audit branch);
    /// column 0.4 × 0.4 m, C30/37, γ_G 1.35, rough joint (TEST-ONLY c 0.40, μ 0.7), action at the slab top.
    /// </summary>
    public sealed class R1Audit_UndeclaredSplitTests
    {
        private static readonly double Fctk = 0.7 * 0.3 * Math.Pow(30, 2.0 / 3), Cohesion = 0.4 * 0.85 * Fctk / 1.5;

        private static CalculationRecord Rc09(double n, double h, double my, double? gk, double mx = 0, double hy = 0, double z = 0.6, string? source = "audit")
        {
            var act = R1AuditFixture.Act(z, h, n, my, hy, mx);
            var i = R1AuditFixture.Load("ULS1", 1.35, act);
            i.ColumnPermanentCharacteristicKN = gk; i.ColumnPermanentProvenance = source;
            var det = R1AuditFixture.Det(); det.CharacteristicTensileStrength5MPa = Fctk;
            return RestrictedDomain.InterfaceShear(FoundationLoadAccounting.Evaluate(i), act,
                new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)), Stress.Megapascals(30), det,
                new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" }, R1AuditFixture.TestProfile);
        }

        private static double U(CalculationRecord r) => r.Result.Utilization!.Value.Value;

        /// <summary>The 45 actions of DR-05 part B: N, H, e/c with N.</summary>
        public static IEnumerable<object[]> PartB() =>
            from n in new[] { 600.0, 1000, 1600 } from h in new[] { 20.0, 40, 60 } from f in new[] { 0.0, .05, .10, .15, .166 } select new object[] { n, h, f };

        [Theory]
        [MemberData(nameof(PartB))]
        public void DR05_part_B_undeclared_split_never_passes_where_a_declared_split_is_blocked(double n, double h, double f)
        {
            var un = Rc09(n, h, f * 0.4 * n, null);
            if (f > 0)
            {
                Assert.Equal(CheckStatus.Blocked, un.Result.Status);                       // all 36 of these were PASS at e54f422
                Assert.Contains("AUD-R1-024", un.Result.Reason);
                Assert.Contains("Supply the permanent part of the column force", un.Result.Reason);
                Assert.Equal(0.0, un.Value("v_Rdi"), 12);
                return;
            }
            Assert.Equal(CheckStatus.NotVerified, un.Result.Status);                        // P2: no PASS from cohesion alone; U is kept. Audit: 0.271992 / 0.543983 / 0.815975
            Assert.Equal(h * 1000 / 160000 / Cohesion, U(un), 9);
            foreach (var share in new[] { 0.6, 0.4, 0.2 })
            {
                var declared = Rc09(n, h, 0, share * n / 1.35);
                Assert.NotEqual(CheckStatus.Blocked, declared.Result.Status);
                Assert.True(U(un) >= U(declared));
            }
        }

        [Theory]   // the auditor's two headline rows: declared values must not move (NaN = BLOCKED)
        [InlineData(20, 60, 0.064286, double.NaN, double.NaN)]
        [InlineData(60, 40, 0.192857, 0.289286, double.NaN)]
        public void DR05_part_B_declared_splits_are_unchanged(double h, double m, double u06, double u04, double u02)
        {
            foreach (var (share, expected) in new[] { (0.6, u06), (0.4, u04), (0.2, u02) })
            {
                var r = Rc09(1000, h, m, share * 1000 / 1.35);
                if (double.IsNaN(expected)) Assert.Equal(CheckStatus.Blocked, r.Result.Status);
                else Assert.Equal(expected, U(r), 6);
            }
        }

        [Theory]
        [InlineData(30, 0, 0.6, 0)]        // moment about x only
        [InlineData(-5, -5, 0.6, 0)]       // small biaxial, negative
        [InlineData(0, 0, 0, 75)]          // no stated moment, but H at the founding plane gives M = −0.6·H at the joint
        [InlineData(0, 0.001, 0.6, 0)]     // far inside the kern, above the registered zero tolerance
        public void Any_interface_moment_blocks_the_undeclared_split(double mx, double my, double z, double h)
        {
            foreach (var r in new[] { Rc09(1000, h, my, null, mx, z: z), Rc09(1000, h, my, 700, mx, z: z, source: " ") })
            {
                Assert.Equal(CheckStatus.Blocked, r.Result.Status);
                Assert.Contains("AUD-R1-024", r.Result.Reason);
            }
        }

        [Theory]   // DR-06: at γ_G 1.35 a declared G_k = 3N makes N_min negative; the undeclared case must not PASS. Columns and walls.
        [InlineData(0.4, 0.4)]
        [InlineData(3.0, 0.25)]
        public void No_moment_and_no_G_k_is_never_a_pass(double cx, double cy)
        {
            CalculationRecord At(double h, double? gk, string? src)
            {
                var act = R1AuditFixture.Act(0.6, h, 600, 0); var i = R1AuditFixture.Load("ULS1", 1.35, act);
                i.ColumnPermanentCharacteristicKN = gk; i.ColumnPermanentProvenance = src;
                return RestrictedDomain.InterfaceShear(FoundationLoadAccounting.Evaluate(i), act, new ColumnFootprint(Length.Metres(cx), Length.Metres(cy), Length.Metres(0), Length.Metres(0)),
                    Stress.Megapascals(30), R1AuditFixture.Det(), new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" }, R1AuditFixture.TestProfile);
            }
            foreach (var r in new[] { At(20, null, null), At(0, null, null), At(20, 300, ""), At(20, 300, "  ") })
            {
                Assert.Equal(CheckStatus.NotVerified, r.Result.Status);
                Assert.Contains("G_k", r.Result.Reason);
            }
            Assert.Equal(CheckStatus.Blocked, At(20, 1800, "audit").Result.Status);
            Assert.Equal(CheckStatus.Pass, At(20, 300, "audit").Result.Status);
            Assert.Equal(CheckStatus.Fail, At(500 * cx * cy, null, null).Result.Status);   // 0.5 MPa > c·f_ctd = 0.453 MPa: a computed failure is kept
        }

        [Fact]
        public void Moment_that_cancels_at_the_joint_counts_as_zero()
        {
            // M 45 at the founding plane with H 75: M_int = 45 − 0.6·75 = 0 up to rounding
            var r = Rc09(1000, 75, 45, null, z: 0);
            Assert.Equal(0.0, r.Value("sigma_n"), 12);
            Assert.Equal(75e3 / 160000 / Cohesion, U(r), 9);
        }

        [Fact]
        public void Row_88_reason_states_why_and_the_pipeline_reports_blocked()
        {
            var r = R1AuditFixture.Uls(R1AuditFixture.Model(R1AuditFixture.Act(0.6, 20, 1000, 60)).Design(), RestrictedDomain.InterfaceShearCheckId);
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);          // register acceptance test: N 1000, H 20, M 60 without G_k is not PASS
            Assert.Contains("AUD-R1-024", r.Result.Reason);
        }
    }
}
