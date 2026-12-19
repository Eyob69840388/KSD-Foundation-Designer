using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Contact;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// EV-04 Rev00 engineering corrections. Every expected value below is the unrounded output of the independent closed-form script
    /// evidence/ev-04/ev04_benchmarks.py (no engine call), quoted with its key; tolerances are FD-04 style absolute/relative 1e-9 unless stated.
    /// </summary>
    public sealed class EV04_EngineeringCorrectionTests
    {
        private static void Rel(double expected, double actual, double rel = 1e-9) =>
            Assert.True(Math.Abs(actual - expected) <= rel * Math.Max(1, Math.Abs(expected)), $"expected {expected:R}, actual {actual:R}");

        private static FoundationLoadInput Load(string lc, double fx, double n, double my, double gammaG, StemFootprint? stem = null)
        {
            var i = B8.P(lc, n, gammaG);
            i.StructuralAction = new PointAction(Point3.Origin, new ForceVector(fx, 0, -n), new MomentVector(0, my, 0), "support");
            i.Stem = stem;
            return i;
        }

        /// <summary>Row 8.8 historical TEST-ONLY fixture (EV-02 §3): 3000×3000×600, column 400, D_f 1.5, T16@150, cover 60, C30/37, q_a 250 gross, q_Rd 400.</summary>
        private static F01ColumnFootingModel Row88()
        {
            var m = B8.F01("R88", 0.4, 30, 250, 1500, ("ULS1", 2100));
            m.Geotechnical.UlsDesignBearingResistanceKPa = 400;
            m.Combinations = new[]
            {
                new FootingCombination(Load("SLS1", 50, 1500, 180, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent),
                new FootingCombination(Load("ULS1", 75, 2100, 270, 1.35), DesignSituation.ULS),
            };
            return m;
        }

        private static double Backfill(LoadAccountingResult l) => l.Contributions.Single(c => c.Name == "Backfill weight").CharacteristicKN;

        // ------------------------------------------------------------------ package B (EV-02)

        [Fact]
        public void EV02_T01_historical_reproduction_without_support_footprint()
        {
            var sls = FoundationLoadAccounting.Evaluate(Load("SLS1", 50, 1500, 180, 1.0));
            var uls = FoundationLoadAccounting.Evaluate(Load("ULS1", 75, 2100, 270, 1.35));
            Rel(145.8, Backfill(sls));                    // EV02.historical backfill W
            Rel(1780.8, sls.EffectiveVerticalKN);         // 8.8 historical N'_SLS
            Rel(2479.08, uls.EffectiveVerticalKN);        // 8.8 historical N'_ULS
            Assert.Contains(sls.Assumptions, a => a.Contains("historical basis"));
        }

        [Fact]
        public void EV02_T02_corrected_dry_backfill_deducts_the_support_footprint_in_the_pipeline()
        {
            var r = Row88().Design();
            var sls = r.Loads.Single(l => l.LoadCaseId == "SLS1"); var uls = r.Loads.Single(l => l.LoadCaseId == "ULS1");
            Rel(143.208, Backfill(sls));                  // EV02.corrected backfill W = (9 − 0.16)·0.9·18
            Rel(2.592, 145.8 - Backfill(sls), 1e-9);      // EV02.difference
            Rel(3.4992, 1.35 * (145.8 - Backfill(uls)));  // EV02.difference ×1.35 (ULS factor applied once)
            Rel(1778.208, sls.EffectiveVerticalKN);       // 8.8 corrected N'_SLS
            Rel(2475.5808, uls.EffectiveVerticalKN);      // 8.8 corrected N'_ULS
            Assert.Contains(sls.Assumptions, a => a.StartsWith("EV-02B: backfill and surcharge act on A − A_stem"));
        }

        [Fact]
        public void Row_8_8_regenerated_after_backfill_correction_preserves_the_computed_RC04_failure()
        {
            var r = Row88().Design();
            Rel(0.9503146666666666 * 1.07, r[GeotechnicalChecks.BearingSls]!.Governing.Result.Utilization!.Value.Value);   // 8.8 corrected GT01-SLS U × 1.07 = 1.0168 (R1-T8, P5; 0.9503 before)
            Rel(0.7415819097730736, r[GeotechnicalChecks.BearingUls]!.Governing.Result.Utilization!.Value.Value);   // 8.8 corrected GT01-ULS U
            var rc04 = r[OneWayShear.CheckId]!.Governing;
            Rel(1.0202541182879972, rc04.Result.Utilization!.Value.Value);                                           // 8.8 corrected RC04 U
            Assert.Equal(CheckStatus.Fail, rc04.Result.Status);                                                      // computed failure visible
            Rel(639.5547648000002, rc04.Value("V_Ed"));
            Rel(626.8583025895385, rc04.Value("V_Rd,c"));
            Assert.Equal(532, rc04.Value("d"), 9);                                                                     // outer layer, not 516
            Assert.Equal(708, rc04.Value("l_avail"), 6);                                                               // 1500 − 732 − 60
            Assert.Equal(0, rc04.Value("A_sl,eligible"));                                                              // < l_bd + d: v_min branch
            Rel(682.0119352088662, rc04.Value("l_bd"));
        }

        [Fact]
        public void EV02_T03_support_footprint_is_clipped_to_the_plan_and_explicit_footprints_are_kept()
        {
            var i = Load("L", 0, 1000, 0, 1.0);
            var clipped = FootingPipeline.WithSupportStem(i, new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(1.4), Length.Metres(0)));
            Assert.Null(i.Stem);                                                       // caller input not modified
            Assert.Equal(0.3, clipped.Stem!.Cx.Metre, 12); Assert.Equal(1.35, clipped.Stem.X0.Metre, 12);
            var outside = FootingPipeline.WithSupportStem(i, new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(2.0), Length.Metres(0)));
            Assert.Same(i, outside);                                                   // no overlap: nothing displaced
            var own = Load("L", 0, 1000, 0, 1.0, new StemFootprint(Length.Metres(0.5), Length.Metres(0.5), Length.Metres(0), Length.Metres(0)));
            Assert.Same(own, FootingPipeline.WithSupportStem(own, new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0))));
            // F02 wall running the full footing length: (A − L·t)·H
            var wall = FootingPipeline.WithSupportStem(i, new ColumnFootprint(Length.Metres(3.0), Length.Metres(0.25), Length.Metres(0), Length.Metres(0)));
            Rel((9 - 0.75) * 0.9 * 18, Backfill(FoundationLoadAccounting.Evaluate(wall)));
        }

        [Theory]
        [InlineData(1.2, 278.20799999999997, 251.721)]                 // EV02.T04 water within pad
        [InlineData(0.6, 283.512, 204.05100000000002)]                 // EV02.T04 water within backfill
        [InlineData(2.0, 278.20799999999997, 278.20799999999997)]      // EV02.T04 below base
        public void EV02_T04_groundwater_total_and_effective_formulations_agree(double zw, double wTotal, double wEffective)
        {
            var i = Load("W", 0, 1000, 0, 1.0, new StemFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)));
            i.WaterTableDepth = Length.Metres(zw); i.BackfillSaturatedUnitWeight = 20; i.WaterUnitWeight = 9.81;
            var l = FoundationLoadAccounting.Evaluate(i);
            Assert.True(l.IsValid, l.Detail);
            Rel(1000 + wTotal, l.TotalVerticalKN);                     // total weights, water pressure separate
            Rel(1000 + wEffective, l.EffectiveVerticalKN);             // = total − U (submerged-weight formulation, independent script)
        }

        [Fact]
        public void EV02_T05_nonuniform_backfill_centroid_moment_for_an_eccentric_support()
        {
            var i = Load("E", 0, 1000, 0, 1.0, new StemFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0.5), Length.Metres(0)));
            var l = FoundationLoadAccounting.Evaluate(i);
            double wb = 143.208, bx = -0.16 * 0.5 / 8.84;               // backfill resultant acts at the centroid of A − A_stem
            Rel(wb, Backfill(l));
            var b = l.Contributions.Single(c => c.Name == "Backfill weight");
            Rel(bx, b.X);
            Rel(Math.Abs(wb * bx), Math.Abs(l.ContactInput!.Qx.KilonewtonMetre));   // only the backfill is off-centre in this fixture
        }

        [Fact]
        public void EV02_T07_negative_soil_volumes_and_invalid_dimensions_are_rejected()
        {
            var tooBig = Load("X", 0, 1000, 0, 1.0, new StemFootprint(Length.Metres(3.2), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)));
            var r = FoundationLoadAccounting.Evaluate(tooBig);
            Assert.False(r.IsValid); Assert.Contains("within the foundation plan", r.Detail);
            var shallow = Load("Y", 0, 1000, 0, 1.0); shallow.FoundingDepth = Length.Metres(0.5);
            Assert.False(FoundationLoadAccounting.Evaluate(shallow).IsValid);
        }

        [Fact]
        public void EV02_T06_T08_weights_declared_in_the_imported_action_are_not_added_and_factors_apply_once()
        {
            var i = Load("U", 0, 2100, 0, 1.35, new StemFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)));
            var l = FoundationLoadAccounting.Evaluate(i);
            Rel(2100 + 1.35 * (135 + 143.208), l.EffectiveVerticalKN);
            i.StructuralActionIncludesBackfill = true;                 // duplicate self-weight declared: reported, not added again
            var dup = FoundationLoadAccounting.Evaluate(i);
            Rel(2100 + 1.35 * 135, dup.EffectiveVerticalKN);
            Assert.False(dup.Contributions.Single(c => c.Name == "Backfill weight").AddedToResultant);
            i.StructuralActionIncludesBackfill = null;                 // unknown duplication status: no result
            Assert.False(FoundationLoadAccounting.Evaluate(i).IsValid);
        }

        // ------------------------------------------------------------------ package C

        private static OneWayShear.Result Shear(double asl, ShearSteelAnchorage? a) =>
            OneWayShear.Evaluate(FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35)), B3.Col(0.4),
                B3.Reo(500, 500, asl, asl), Stress.Megapascals(30), B3.Seed, a);

        [Theory]
        [InlineData(1000, 199.92205901776313)]     // C.V_Rd,c Asl1000 (v_min governs)
        [InlineData(3000, 256.6946272203577)]      // C.V_Rd,c Asl3000 v1 branch
        [InlineData(12000, 383.4508402803443)]     // C.V_Rd,c Asl12000, ρ capped at 0.02
        public void Shear_resistance_both_branches_and_rho_cap_with_eligible_steel(double asl, double vrdPerM)
        {
            var x = Shear(asl, B3.Anchored).Sections.First(s => s.Location.StartsWith("X+"));
            Rel(vrdPerM, x.Value("V_Rd,c") / 3);
            Rel(1 + Math.Sqrt(0.4), x.Value("k"));
        }

        [Fact]
        public void Shear_steel_not_extending_lbd_plus_d_is_not_counted_and_unknown_anchorage_is_not_verified()
        {
            // section at x = 0.2 + 0.5 = 0.7 m: available straight length (1.5 − 0.7)·1000 − end cover
            var exact = Shear(3000, new ShearSteelAnchorage(300, 300, 0, "boundary fixture")).Sections.First(s => s.Location.StartsWith("X+"));
            Rel(3000, exact.Value("A_sl,eligible"));                                   // 800 ≥ 300 + 500: counted (boundary inclusive)
            var shortBy = Shear(3000, new ShearSteelAnchorage(300.001, 300.001, 0, "boundary fixture")).Sections.First(s => s.Location.StartsWith("X+"));
            Assert.Equal(0, shortBy.Value("A_sl,eligible"));
            Rel(199.92205901776313, shortBy.Value("V_Rd,c") / 3);                      // C.V_Rd,c Asl0 minimum branch
            var unknown = Shear(3000, null);
            Assert.All(unknown.Sections, s => Assert.Equal(CheckBasis.Screening, s.Result.Basis));
            Assert.All(unknown.Sections, s => Assert.NotEqual(CheckStatus.Pass, s.Result.Status));
            Assert.Contains("eligible tension steel", unknown.Governing!.Result.Reason);
        }

        [Fact]
        public void Shear_anchorage_length_from_bond_data_and_blocked_without_tensile_strength()
        {
            var lay = B8.Lay(600, new BarLayer(16, 150), new BarLayer(16, 150));
            var a = Detailing.ShearAnchorage(lay, Stress.Megapascals(30), B8.Det(), B8.Profile);
            Rel(682.0119352088662, a.LbdXMm!.Value);                                   // C.l_bd T16 C30/37 full yield
            Assert.Equal(60, a.EndCoverMm);
            var noFct = B8.Det(); noFct.CharacteristicTensileStrength5MPa = null;
            var none = Detailing.ShearAnchorage(lay, Stress.Megapascals(30), noFct, B8.Profile);
            Assert.Null(none.LbdXMm); Assert.Contains("f_ctk,0.05", none.Basis);
        }

        [Fact]
        public void Punching_face_uses_the_0_5_candidate_and_perimeter_utilisation_matches_the_independent_script()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2000, gG: 1.35));
            var r = ConcentricPunching.Evaluate(loads, B3.Col(0.4), B3.Reo(532, 516, 1340, 1340), Stress.Megapascals(30), B8.Profile);
            Rel(4.488, r.Face.Value("v_Rd,max"));                                      // D.face limit 0.5 ν f_cd (0.4 → 3.5904 diagnostic only)
            Rel(0.8266641496156445, ConcentricPunching.UtilizationAt(0.524, 0.4, 0.4, 0.524, 0.0025, 30, 2100, 230, 1.5, 0.18));   // D.U at a = d
            Rel(0.522476924312516, ConcentricPunching.UtilizationAt(1.048, 0.4, 0.4, 0.524, 0.0025, 30, 2100, 230, 1.5, 0.18));    // D.U at a = 2d
            Assert.True(r.Punching.Result.Utilization!.Value.Value + 1e-12 >= r.Samples.Max(s => s.U));   // refinement ≥ every sample
        }

        // ------------------------------------------------------------------ package D (existing algorithms, EV-03 fixtures)

        [Theory]
        [InlineData(CastingCondition.PreparedGround, 60, CheckStatus.NotVerified, 40)]   // G.required blinding 40: preferred 60 acceptable (provisional profile)
        [InlineData(CastingCondition.AgainstSoil, 60, CheckStatus.Fail, 75)]             // G.required against soil 75: 60 fails, no waiver
        public void Cover_casting_minima_govern_and_the_60_mm_preference_is_not_a_minimum(CastingCondition casting, double cover, CheckStatus status, double required)
        {
            var det = B8.Det(); det.BottomCasting = casting;
            var lay = new ReinforcementLayout(Length.Millimetres(600), new FaceReinforcement(Length.Millimetres(cover), new BarLayer(16, 150), new BarLayer(16, 150), LayerDirection.X));
            var rec = Detailing.Cover(lay, det, "(layout)", B8.Profile).Details.Single(d => d.Location == "bottom face");
            Assert.Equal(required, rec.Value("c_nom,req"));
            if (status == CheckStatus.Fail) Assert.Equal(CheckStatus.Fail, rec.Result.Status);       // shortfall is a FAIL, never waived by P17
            else
            {
                Assert.Equal(CheckStatus.Pass, rec.Result.Status);                                     // computed: 60 ≥ 40
                Assert.NotEqual(CheckStatus.Pass, ProfileGate.Apply(CheckDefinitionRegistry.Controlled, rec.Result, B3.Seed).Status);   // production seed: no verified PASS
            }
            var unknown = B8.Det(); unknown.BottomCasting = CastingCondition.NotDeclared;
            Assert.NotEqual(CheckStatus.Pass, Detailing.Cover(lay, unknown, "(layout)", B8.Profile).Details.Single(d => d.Location == "bottom face").Result.Status);
        }

        // ------------------------------------------------------------------ package E

        [Fact]
        public void Undrained_sliding_uses_the_contact_area_and_the_conditional_0_4_Vd_cap()
        {
            var l = B4.Total(1000, hx: 300);                                            // 3 × 3, full contact: A_c = 9 m²
            var capped = B4.Run(new GeotechnicalInput { DesignUndrainedAdhesionKPa = 100 }, (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            Rel(9, capped.Value("A_c")); Rel(900, capped.Value("R_adhesion,raw"));
            Rel(400, capped.Value("R_adhesion"));                                       // I.undrained capped 0.4 V_d
            var noJust = B4.Run(new GeotechnicalInput { DesignUndrainedAdhesionKPa = 100, UndrainedInterfaceGapExcluded = true }, (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            Rel(400, noJust.Value("R_adhesion"));                                       // exclusion without justification is not used
            var just = B4.Run(new GeotechnicalInput { DesignUndrainedAdhesionKPa = 100, UndrainedInterfaceGapExcluded = true, UndrainedInterfaceGapJustification = "test: suction maintained" },
                (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            Rel(900, just.Value("R_adhesion"));
            // partial contact (I.My1200): A_c = 7.5 m², not A' = 5 m²
            var pc = B4.Total(1800, my: 1200, hx: 100);
            var part = B4.Run(new GeotechnicalInput { DesignUndrainedAdhesionKPa = 100, UndrainedInterfaceGapExcluded = true, UndrainedInterfaceGapJustification = "test" },
                (pc, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            Rel(7.5, part.Value("A_c"), 1e-6);
        }

        [Fact]
        public void Contact_fixtures_and_large_eccentricity_warning()
        {
            Length m3 = Length.Metres(3);
            var full = RigidContactSolver.Solve(new RectangularContactInput(m3, m3, Force.Kilonewtons(1800), Moment.KilonewtonMetres(300), Moment.KilonewtonMetres(0)));
            Rel(266.6666666666667, full.MaxPressure.Kilopascal); Rel(133.33333333333334, full.MinPressure.Kilopascal);
            var part = RigidContactSolver.Solve(new RectangularContactInput(m3, m3, Force.Kilonewtons(1800), Moment.KilonewtonMetres(1200), Moment.KilonewtonMetres(0)));
            Rel(480, part.MaxPressure.Kilopascal, 1e-6); Rel(7.5, part.ContactArea.SquareMetre, 1e-6);   // I.My1200
            var biax = RigidContactSolver.Solve(new RectangularContactInput(m3, m3, Force.Kilonewtons(1800), Moment.KilonewtonMetres(540), Moment.KilonewtonMetres(540)));
            Assert.Equal(ContactStatus.PartialContact, biax.Status);                    // 6e/L + 6e/B = 1.2 > 1
            GeotechnicalInput Gi() => new GeotechnicalInput { UlsDesignBearingResistanceKPa = 400, UlsPartialContactGeotechnicallyAccepted = true, UlsPartialContactAcceptanceProvenance = "test" };
            var below = B4.Run(Gi(), (B4.Total(1800, my: 1200), DesignSituation.ULS))[GeotechnicalChecks.BearingUls]!.Governing;
            Assert.DoesNotContain(below.Trace, t => t.Symbol == "large_eccentricity");  // e = 0.667 m ≤ L/3 = 1.0 m
            var above = B4.Run(Gi(), (B4.Total(1800, my: 2000), DesignSituation.ULS))[GeotechnicalChecks.BearingUls]!.Governing;
            var w = above.Trace.Single(t => t.Symbol == "large_eccentricity");           // e = 1.111 m > L/3: precaution warning
            Rel(2000.0 / 1800 / 3, w.Value);
            Assert.NotEqual(CheckStatus.Blocked, above.Result.Status);                  // warning, not an automatic code failure
        }
    }
}
