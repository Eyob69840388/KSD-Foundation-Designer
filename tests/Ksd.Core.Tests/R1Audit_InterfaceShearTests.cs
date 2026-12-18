using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1 audit CI-2 / AUD-R1-002: RC09 interface shear uses the joint stress state from N and the interface moments (biaxial,
    /// compression only). Compressed throughout: unchanged. Partly in tension: c = 0 and the compressed area carries H and N.
    /// Resultant on or outside the joint: BLOCKED (starter bars not verified). Fixture: audit probe geometry, column 0.4 × 0.4 m,
    /// C30/37 (f_cd = 17, 0.6 f_cd = 10.2, ν = 0.528, 0.5 ν f_cd = 4.488), rough joint (TEST-ONLY c 0.40, μ 0.7).
    /// AUD-R1-020: σ_n now uses the minimum normal force, so these joint-mechanics cases state N as a permanent force in a γ_G = 1.0
    /// combination (N_min = N). Every expected value is unchanged. The N_min rule itself is in R1Audit_MinimumNormalForceTests.
    /// </summary>
    public sealed class R1Audit_InterfaceShearTests
    {
        private static CalculationRecord Rc09(PointAction uls, double? starters = null)
        {
            var m = R1AuditFixture.Model(uls);
            var i = m.Combinations[1].Input;
            i.PermanentFactor = 1.0; i.ColumnPermanentCharacteristicKN = -uls.F.KN.Z; i.ColumnPermanentProvenance = "test: N wholly permanent";
            if (starters != null) m.Interface!.CrossingSteelAreaMm2 = starters;
            return R1AuditFixture.Uls(m.Design(), RestrictedDomain.InterfaceShearCheckId);
        }

        [Fact]
        public void Probe_D2_resultant_outside_the_joint_is_blocked_naming_joint_tension()
        {
            // N 600, M 150, H 60 at the slab top: e = 0.25 m > c/2 = 0.20 m (engine previously PASS, U 0.122)
            var r = Rc09(R1AuditFixture.Act(0.6, 60, 600, 150));
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("Joint tension", r.Result.Reason);
            Assert.Contains("starter bars not verified", r.Result.Reason);
        }

        [Fact]
        public void Row_88_geometry_with_zero_interface_moment_reproduces_the_audited_values()
        {
            // audit A3: v_Rdi 4.488 (cap), U = (75 000/160 000)/4.488 = 0.1044451872
            var r = Rc09(R1AuditFixture.Act(0.6, 75, 2100, 0));
            Assert.Equal(4.488, r.Value("v_Rdi"), 9);
            Assert.Equal(0.1044451872, r.Result.Utilization!.Value.Value, 9);
            Assert.Equal(0.40, r.Value("c"), 12);
        }

        [Fact]
        public void Small_biaxial_moments_inside_the_kern_leave_the_full_area_evaluation_unchanged()
        {
            // e_x = e_y = 20/2100 = 0.00952 m; e_x/c + e_y/c = 0.0476 ≤ 1/6
            var r = Rc09(R1AuditFixture.Act(0.6, 75, 2100, 20, mx: 20));
            Assert.Equal(0.40, r.Value("c"), 12);
            Assert.Equal(0.1044451872, r.Result.Utilization!.Value.Value, 9);
            Assert.True(r.Value("e_x/c_x + e_y/c_y") <= 1.0 / 6);
        }

        [Fact]
        public void Biaxial_moments_outside_the_kern_use_the_compressed_area_and_zero_cohesion()
        {
            // e_x = e_y = 100/2100 = 0.0476 m: kern sum 0.238 > 1/6, resultant inside the joint
            var r = Rc09(R1AuditFixture.Act(0.6, 75, 2100, 100, mx: 100));
            Assert.NotEqual(CheckStatus.Blocked, r.Result.Status);
            Assert.Equal(0.0, r.Value("c"), 12);
            double aComp = r.Value("A_comp");
            Assert.InRange(aComp, 1, 160000 - 1);
            Assert.Equal(Math.Min(2100e3 / aComp, 10.2), r.Value("sigma_n"), 9);
            Assert.Equal(75e3 / aComp, r.Value("v_Edi,joint"), 9);
            Assert.Equal(Math.Min(0.7 * Math.Min(2100e3 / aComp, 10.2), 4.488), r.Value("v_Rdi"), 9);
        }

        [Fact]
        public void Biaxial_resultant_outside_the_joint_is_blocked()
        {
            var r = Rc09(R1AuditFixture.Act(0.6, 75, 2100, 600, mx: 600));   // e = 0.286 m each way
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("Joint tension", r.Result.Reason);
        }

        [Fact]
        public void Row_88_probe_action_with_its_real_interface_moment_is_evaluated_on_the_compressed_zone()
        {
            // probe A3 fixture: (H 75, M_y 270) stated at the founding plane → M_y = 270 − 0.6·75 = 225 kN·m at the joint.
            // e = 225/2100 = 0.107143 m > c/6: compressed length 3(0.2 − 0.107143) = 0.278571 m; A_comp = 111 428.57 mm²;
            // σ_n = min(18.846, 10.2) = 10.2; v_Rdi = min(0.7·10.2, 4.488) = 4.488 (unchanged); v_Edi = 75 000/111 428.57 = 0.673077;
            // U = 0.149973 (was 0.1044452 on the full-area assumption). Reported for the engineering decision on the audit expectation.
            var r = Rc09(R1AuditFixture.Act(0, 75, 2100, 270));
            Assert.Equal(225, r.Value("M_y,int"), 9);
            Assert.Equal(3 * (0.2 - 225.0 / 2100) * 0.4 * 1e6, r.Value("A_comp"), 6);
            Assert.Equal(4.488, r.Value("v_Rdi"), 9);
            Assert.Equal(75e3 / (3 * (0.2 - 225.0 / 2100) * 0.4 * 1e6) / 4.488, r.Result.Utilization!.Value.Value, 9);
        }

        [Fact]
        public void Declared_starter_steel_is_not_counted_and_is_reported()
        {
            var without = Rc09(R1AuditFixture.Act(0.6, 75, 2100, 0));
            var with = Rc09(R1AuditFixture.Act(0.6, 75, 2100, 0), starters: 2000);
            Assert.Equal(without.Value("v_Rdi,0"), with.Value("v_Rdi,0"), 12);
            Assert.Equal(0.0, with.Value("rho"), 12);
            Assert.Equal(2000, with.Value("A_s,declared"), 12);
        }
    }
}
