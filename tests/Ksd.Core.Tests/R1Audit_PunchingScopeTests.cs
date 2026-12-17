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
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false,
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
                new FootingCombination(Load("SLS1", 1.0, sls ?? Act(0, 0, 1500, 0)), DesignSituation.SLS),
                new FootingCombination(Load("ULS1", 1.35, uls), DesignSituation.ULS),
            },
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 },
            Detailing = Det(), Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" },
        };

        public static CalculationRecord Uls(FootingDesignResult r, string checkId) => r[checkId]!.Details.First(d => d.LoadCaseId == "ULS1");
    }

    /// <summary>
    /// R1 audit CI-1 / AUD-R1-001: the concentric-punching scope is decided by the action at the column–slab interface (slab top),
    /// not only by the base first moments. Moment transfer or horizontal force at the interface routes to the eccentric path,
    /// which stays BLOCKED until gate 4. Oracle values are those of the independent audit oracle (audit/r1/evidence/probe-results.md).
    /// </summary>
    public sealed class R1Audit_PunchingScopeTests
    {
        private static CalculationRecord Rc06(PointAction uls) => R1AuditFixture.Uls(R1AuditFixture.Model(uls).Design(), ConcentricPunching.CheckId);

        [Theory]
        [InlineData(2100, 75, -45)]     // probe D1: base moment −45 + 0.6·75 = 0
        [InlineData(2500, 150, -90)]    // probe D1-N2500: oracle Eq. 6.51 U = 1.0346 (engine previously PASS 0.9796)
        [InlineData(2550, 150, -90)]    // probe D1-N2550: oracle U = 1.0542 (engine previously PASS 0.9993)
        public void Column_moment_cancelled_at_the_base_is_blocked_as_eccentric(double n, double h, double mTop)
        {
            var r = Rc06(R1AuditFixture.Act(0.6, h, n, mTop));
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("column–slab interface", r.Result.Reason);
            Assert.Contains("Eq. 6.51", r.Result.Reason);
            Assert.Null(r.Result.Utilization);                                   // no concentric U is reported for an eccentric case
        }

        [Fact]
        public void Face_check_is_blocked_with_the_same_scope_reason()
        {
            var face = R1AuditFixture.Uls(R1AuditFixture.Model(R1AuditFixture.Act(0.6, 150, 2550, -90)).Design(), ConcentricPunching.FaceCheckId);
            Assert.Equal(CheckStatus.Blocked, face.Result.Status);
            Assert.Contains("column–slab interface", face.Result.Reason);
        }

        [Fact]
        public void Moment_about_x_at_the_interface_is_blocked()
        {
            // M_x = 45 at the slab top, cancelled at the base by H_y = 75: base M_x = M_x − r_z·F_y = 45 − 0.6·75 = 0
            var r = Rc06(R1AuditFixture.Act(0.6, 0, 2100, 0, hy: 75, mx: 45));
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("column–slab interface", r.Result.Reason);
        }

        [Fact]
        public void Biaxial_interface_moments_are_blocked()
        {
            var r = Rc06(R1AuditFixture.Act(0.6, 0, 2100, 20, mx: 20));
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
        }

        [Theory]
        [InlineData(0.6)]   // H at the slab top with M_top = 0
        [InlineData(0.0)]   // same action stated at the founding plane: transferred to the slab top it carries a moment
        public void Horizontal_force_only_is_not_concentric(double z)
        {
            var r = Rc06(R1AuditFixture.Act(z, 75, 2100, 0));
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Null(r.Result.Utilization);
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
