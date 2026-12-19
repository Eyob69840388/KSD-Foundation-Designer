using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// Shared R1-audit fixtures: the audit probe's row 8.8 geometry (3 × 3 × 0.6 m, column 0.4 × 0.4 m, T16@150 both ways,
    /// C30/37, D_f 1.5 m, backfill 18 kN/m³) with TEST-ONLY candidate parameter values (numerical verification only).
    /// </summary>
    internal static class R1AuditFixture
    {
        /// <summary>Same construction as Ksd.Presentation.TestOnlyProfile (not referenced by this project).</summary>
        public static readonly CodeProfile TestProfile = BuildTestProfile(EthEc2015.Seed());

        private static CodeProfile BuildTestProfile(CodeProfile seed)
        {
            var fixedValues = new System.Collections.Generic.Dictionary<string, double>
            { ["P31"] = 0.40, ["P32"] = 0.7, ["P18"] = 2.0, ["P22"] = 0.3, ["P10"] = 0.5, ["P11"] = 1.5, ["P12"] = 1, ["P13"] = 40, ["P14"] = 1 };
            return new CodeProfile(EthEc2015.ProfileId + "-TEST-ONLY", "test-candidates-" + seed.Version, seed.Jurisdiction + " (TEST ONLY)",
                seed.Parameters.Select(p => p.Value.HasValue ? p
                    : new ParameterRecord(p.Id, p.Name, p.CandidateValues.Count > 0 ? p.CandidateValues[0] : fixedValues[p.Id], p.Unit, p.Standard, p.Clause,
                        SourceType.PublicObserved, "TEST ONLY")));
        }

        public static DetailingInput Det() => new DetailingInput
        {
            AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10,
            BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = 0.3, CrackWidthLimitProvenance = "test fixture",
            CrackLoadDuration = CrackLoadDuration.ShortTerm, CharacteristicTensileStrength5MPa = 2.0, TensileStrengthJustification = "C30/37 (test fixture)",
            TensileStrengthProvenance = "test", LapsPresent = false, ShearEligibility = ShearEligibilityMethod.ActualStress,
        };

        public static FoundationLoadInput Load(string lc, double gamma, PointAction act) => new FoundationLoadInput
        {
            LoadCaseId = lc, L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6), FoundingDepth = Length.Metres(1.5),
            ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "test", BackfillUnitWeight = 18, StructuralAction = act,
            PermanentFactor = gamma, SurchargeFactor = 1, UpliftFactor = 1,
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
        };

        /// <summary>Applied action on the footing at (0, 0, z): forces (Hx, Hy, −N) kN, moments (Mx, My, 0) kN·m.</summary>
        public static PointAction Act(double z, double hx, double n, double my, double hy = 0, double mx = 0) =>
            new PointAction(new Point3(0, 0, z), new ForceVector(hx, hy, -n), new MomentVector(mx, my, 0), "support");

        public static F01ColumnFootingModel Model(PointAction uls, PointAction? sls = null) => new F01ColumnFootingModel
        {
            FootingRef = "R1-AUDIT", L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6),
            ColumnCx = Length.Metres(0.4), ColumnCy = Length.Metres(0.4),
            Layout = new ReinforcementLayout(Length.Millimetres(600), new FaceReinforcement(Length.Millimetres(60), new BarLayer(16, 150), new BarLayer(16, 150), LayerDirection.X)),
            Fck = Stress.Megapascals(30), Profile = TestProfile,
            Combinations = new[]
            {
                new FootingCombination(Load("SLS1", 1.0, sls ?? Act(0, 0, 1500, 0)), DesignSituation.SLS, SlsCombinationType.QuasiPermanent),
                new FootingCombination(Load("ULS1", 1.35, uls), DesignSituation.ULS),
            },
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 },
            Detailing = Det(), Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" },
        };

        public static CalculationRecord Uls(FootingDesignResult r, string checkId) => r[checkId]!.Details.First(d => d.LoadCaseId == "ULS1");
    }

    /// <summary>
    /// R1 audit CI-1 / AUD-R1-001: the punching moment is decided by the action at the column–slab interface (slab top), not only by the base first moments.
    /// Until R1-T2 these cases were BLOCKED; PO decision P1 (2026-12-19) activates the eccentric method, so they are now evaluated. Oracle values are the
    /// auditor's (audit/r1/evidence/standards-opinions.md, "larger of M_int and M_int + H·t/2"). With no moment at the founding plane nothing is deducted.
    /// </summary>
    public sealed class R1Audit_PunchingScopeTests
    {
        private static CalculationRecord Rc06(PointAction uls) => R1AuditFixture.Uls(R1AuditFixture.Model(uls).Design(), ConcentricPunching.CheckId);

        [Theory]
        [InlineData(2100, 75, -45, 0.8501, CheckStatus.NotVerified)]   // base moment −45 + 0.6·75 = 0; PASS until R1-T8 (overhang/h 2.17 > 2.0: FEM required)
        [InlineData(2500, 150, -90, 1.0346, CheckStatus.Fail)]    // engine before CI-1: PASS 0.9796
        [InlineData(2550, 150, -90, 1.0542, CheckStatus.Fail)]    // engine before CI-1: PASS 0.9993
        public void Column_moment_cancelled_at_the_base_is_evaluated_as_eccentric(double n, double h, double mTop, double oracle, CheckStatus status)
        {
            var r = Rc06(R1AuditFixture.Act(0.6, h, n, mTop));
            Assert.Equal(status, r.Result.Status);
            Assert.True(Math.Abs(r.Result.Utilization!.Value.Value - oracle) < 6e-5, r.Result.Utilization.ToString());
            Assert.Equal(mTop, r.Value("M_Ed,y"), 9);
            Assert.True(r.Value("beta(a*)") > 1);
        }

        [Fact]
        public void Face_check_includes_beta_on_the_column_perimeter()
        {
            var face = R1AuditFixture.Uls(R1AuditFixture.Model(R1AuditFixture.Act(0.6, 150, 2550, -90)).Design(), ConcentricPunching.FaceCheckId);
            double beta = 1 + 0.6 * 90 * 1.6 / (2550 * (0.4 * 0.4 / 2 + 0.4 * 0.4));   // k(1) = 0.6, u0 = 1.6 m, W0 = c²/2 + c²; no base moment, so no deduction
            Assert.Equal(beta, face.Value("beta_0"), 9);
            Assert.Equal(beta * 2550 / (1.6 * 0.524) / 1000, face.Value("v_Ed,0"), 9);
        }

        [Fact]
        public void Moment_about_x_is_evaluated_like_moment_about_y()
        {
            // M_x = 45 at the slab top, cancelled at the base by H_y = 75: the mirror image of the −45 kN·m case above
            var r = Rc06(R1AuditFixture.Act(0.6, 0, 2100, 0, hy: 75, mx: 45));
            Assert.Equal(Rc06(R1AuditFixture.Act(0.6, 75, 2100, -45)).Result.Utilization!.Value.Value, r.Result.Utilization!.Value.Value, 9);
        }

        [Fact]
        public void Biaxial_moments_are_summed_linearly()
        {
            double U(double my, double mx) => Rc06(R1AuditFixture.Act(0.6, 0, 2100, my, mx: mx)).Result.Utilization!.Value.Value;
            Assert.Equal(U(40, 0), U(20, 20), 9);                                // square column and footing: |M_x| + |M_y| decides
            Assert.Equal(U(20, 20), U(-20, 20), 9);
            Assert.True(U(20, 20) > U(20, 0) && U(20, 0) > U(0, 0));
        }

        [Theory]
        [InlineData(0.6, 22.5, 0.8364)]   // H at the slab top with M_top = 0: M at mid-depth = H·t/2
        [InlineData(0.0, -45.0, 0.8501)]  // same force stated at the founding plane: −0.6·75 at the slab top, none at the base
        public void Horizontal_force_only_gives_a_moment(double z, double mEd, double auditorUndeducted)
        {
            var r = Rc06(R1AuditFixture.Act(z, 75, 2100, 0));
            Assert.Equal(mEd, r.Value("M_Ed,y"), 9);
            Assert.InRange(r.Result.Utilization!.Value.Value, 0.8226791529 + 1e-6, auditorUndeducted + 6e-5);
            if (z == 0) Assert.True(Math.Abs(r.Result.Utilization.Value.Value - auditorUndeducted) < 6e-5);   // no base moment, nothing to deduct
        }

        [Fact]
        public void Concentric_case_is_unchanged_and_traces_zero_interface_action()
        {
            // probe A4: oracle U 0.8226791529 (brute force, 400 000 perimeters); the engine value is reproduced exactly
            var r = Rc06(R1AuditFixture.Act(0.6, 0, 2100, 0));
            Assert.NotEqual(CheckStatus.Blocked, r.Result.Status);
            Assert.Equal(0.8226791529, r.Result.Utilization!.Value.Value, 9);
            Assert.Equal(0.0, r.Value("M_x,int"), 12);
            Assert.Equal(0.0, r.Value("M_y,int"), 12);
            Assert.Equal(0.0, r.Value("H_int"), 12);
        }

        [Fact]
        public void Interface_action_is_the_imported_action_transferred_to_the_slab_top()
        {
            var la = FoundationLoadAccounting.Evaluate(R1AuditFixture.Load("ULS1", 1.35, R1AuditFixture.Act(0, 75, 2100, 0)));
            var ia = ConcentricPunching.InterfaceAction(la, new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)));
            Assert.Equal(0.6, ia.At.M.Z, 12);
            Assert.Equal(-0.6 * 75, ia.M.KNm.Y, 9);                              // M_y + r_z·F_x with r_z = 0 − 0.6
        }
    }
}
