using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Integration.Import;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// Batch 07 helpers. <see cref="Profile"/> is a TEST-ONLY profile: every pending-verification parameter takes its informational
    /// candidate value (or a textbook value for P31/P32) so that the methods can be benchmarked. It is never a verified profile.
    /// </summary>
    internal static class B7
    {
        private static readonly Dictionary<string, double> Extra = new Dictionary<string, double> { ["P31"] = 0.45, ["P32"] = 0.7, ["P18"] = 2.0, ["P22"] = 0.3 };

        public static readonly CodeProfile Profile = new CodeProfile(B3.Seed.ProfileId, "test-b07-candidates", B3.Seed.Jurisdiction,
            B3.Seed.Parameters.Select(p => p.SourceType != SourceType.PendingVerification ? p
                : new ParameterRecord(p.Id, p.Name, p.CandidateValues.Count > 0 ? p.CandidateValues[0] : Extra[p.Id], p.Unit, p.Standard, p.Clause,
                    SourceType.PublicObserved, "TEST ONLY: candidate value for benchmarking (not verified)")));

        public static DetailingInput Fctk(DetailingInput d)
        {
            d.CharacteristicTensileStrength5MPa = 2.0;
            d.TensileStrengthJustification = "C30/37 tabulated value (test)";
            d.TensileStrengthProvenance = "test fixture";
            return d;
        }
    }

    /// <summary>B1/B2/B3 geotechnical policies.</summary>
    public sealed class B7_GeotechnicalPolicyTests
    {
        private static CalculationRecord Uls(GeotechnicalInput gi) =>
            B4.Run(gi, (B4.Total(1800, my: 1200), DesignSituation.ULS))[GeotechnicalChecks.BearingUls]!.Governing;

        [Fact]
        public void B1_static_uls_partial_contact_is_not_blocked_by_a_missing_fraction_but_needs_geotechnical_acceptance()
        {
            var noAcc = Uls(new GeotechnicalInput { UlsDesignBearingResistanceKPa = 900 });
            Assert.Equal(CheckStatus.NotVerified, noAcc.Result.Status);            // was BLOCKED (OD-1) before B1
            Assert.True(noAcc.Result.Utilization.HasValue);                        // U retained
            Assert.Contains(noAcc.Result.MissingInputs, m => m.Contains("B1"));
            var acc = Uls(new GeotechnicalInput { UlsDesignBearingResistanceKPa = 900, UlsPartialContactGeotechnicallyAccepted = true, UlsPartialContactAcceptanceProvenance = "GI report §7" });
            Assert.Equal(CheckStatus.Pass, acc.Result.Status);                     // final basis; the gate keeps it BLOCKED while P12 (PD-2) is null
            Assert.Equal(CheckStatus.Blocked, ProfileGate.Apply(CheckDefinitionRegistry.Controlled, acc.Result, B3.Seed).Status);
            var noProv = Uls(new GeotechnicalInput { UlsDesignBearingResistanceKPa = 900, UlsPartialContactGeotechnicallyAccepted = true });
            Assert.Equal(CheckStatus.NotVerified, noProv.Result.Status);           // acceptance needs provenance
            var fr = Uls(new GeotechnicalInput { UlsDesignBearingResistanceKPa = 900, UlsMinimumContactFraction = 0.9 });
            Assert.Equal(CheckStatus.Fail, fr.Result.Status);                       // 0.833 < 0.9 optional engineer minimum
            Assert.Equal(CheckStatus.Blocked, Uls(new GeotechnicalInput { UlsDesignBearingResistanceKPa = 900, UlsMinimumContactFraction = 1.2 }).Result.Status);
        }

        [Fact]
        public void B2_seismic_minimum_contact_needs_range_and_justification()
        {
            var l = B4.Total(1800, my: 1200);
            CalculationRecord S(GeotechnicalInput g) => B4.Run(g, (l, DesignSituation.Seismic))[GeotechnicalChecks.BearingSeismic]!.Governing;
            var noJ = S(new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross, ReportPermitsSameAllowableForSeismic = true, SeismicMinimumContactFraction = 0.75 });
            Assert.Equal(CheckStatus.Blocked, noJ.Result.Status);
            Assert.Contains("justification", noJ.Result.Reason);
            var bad = S(new GeotechnicalInput { AllowablePressureKPa = 600, SeismicMinimumContactFraction = 0, SeismicMinimumContactJustification = "x" });
            Assert.Contains("0 < f ≤ 1", bad.Result.Reason);
            var ok = S(new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross, ReportPermitsSameAllowableForSeismic = true, SeismicMinimumContactFraction = 0.75, SeismicMinimumContactJustification = "CES 160-5 review" });
            Assert.Contains("CES 160-5 review", ok.Trace.First(t => t.Symbol == "f_req").Source);
        }

        [Fact]
        public void B3_convention_source_is_traced()
        {
            var lf = FoundationLoadAccounting.Evaluate(B4.Wet(0.9));
            var r = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250, NetConvention = NetGroundwaterConvention.EffectiveStressIncrement, NetConventionSource = "GI report R-12 §4" },
                (lf, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            var q = r.Trace.First(t => t.Symbol == "q_net,max");
            Assert.Contains("owner-approved B3", q.Expression);
            Assert.Contains("GI report R-12 §4", q.Source);
        }

        [Fact]
        public void GT03_engineer_declared_settlement_is_screening_only()
        {
            var none = RestrictedDomain.Settlement(new GeotechnicalInput(), "SLS");
            Assert.Equal(CheckStatus.NotVerified, none.Result.Status);
            var ok = RestrictedDomain.Settlement(new GeotechnicalInput { SettlementBasis = SettlementBasis.EngineerDeclared, DeclaredSettlementMm = 20, SettlementProvenance = "GI", AllowableSettlementMm = 25, AllowableSettlementSource = "spec" }, "SLS");
            Assert.Equal(CheckStatus.NotVerified, ok.Result.Status);
            B3.U(ok.Result.Utilization!.Value.Value, 0.8);
            var bad = RestrictedDomain.Settlement(new GeotechnicalInput { SettlementBasis = SettlementBasis.CalculatedExternally, DeclaredSettlementMm = 30, SettlementProvenance = "GI", AllowableSettlementMm = 25, AllowableSettlementSource = "spec" }, "SLS");
            Assert.Equal(CheckStatus.Fail, bad.Result.Status);
            Assert.Contains("calculated externally", bad.Trace.Single(t => t.Symbol == "s").Expression);
            Assert.Contains("declared", ok.Trace.Single(t => t.Symbol == "s").Expression);
            var noBasis = RestrictedDomain.Settlement(new GeotechnicalInput { DeclaredSettlementMm = 20, SettlementProvenance = "GI", AllowableSettlementMm = 25, AllowableSettlementSource = "spec" }, "SLS");
            Assert.Equal(CheckStatus.NotVerified, noBasis.Result.Status);
            Assert.Null(noBasis.Result.Utilization);
        }
    }

    /// <summary>B4–B10 detailing methods: seed BLOCKED, independent hand-calculation benchmarks with the test profile.</summary>
    public sealed class B7_DetailingBenchmarkTests
    {
        [Fact]
        public void B5_maximum_steel_per_direction_from_profile_parameter()
        {
            var set = Detailing.ReinforcementLimits(B5.Lay(), B5.L3, B5.L3, B5.C30, B7.Profile, "L");
            var mx = set.Details.Single(d => d.Location == "bars spanning X (A_s,max)");
            Assert.Equal(72000, mx.Value("A_s,max"), 6);                 // 0.04 · 3000 · 600
            B5.Near(20 * Math.PI * 100, mx.Value("A_s,tot"), 1e-6);       // 20 Ø20 bars
            Assert.Equal(CheckStatus.Pass, mx.Result.Status);
            var top = new FaceReinforcement(Length.Millimetres(50), new BarLayer(12, 200), new BarLayer(12, 200), LayerDirection.X);
            var na = Detailing.ReinforcementLimits(B5.Lay(top: top), B5.L3, B5.L3, B5.C30, B7.Profile, "L").Details.First(d => d.Location.StartsWith("top bars spanning X"));
            Assert.Equal(CheckStatus.NotApplicable, na.Result.Status);    // top layer not required tension steel
            Assert.Contains("not required", na.Result.Reason);
            var req = Detailing.ReinforcementLimits(B5.Lay(top: top), B5.L3, B5.L3, B5.C30, B7.Profile, "L", topRequired: true).Details.First(d => d.Location.StartsWith("top bars spanning X"));
            Assert.Equal(CheckStatus.Fail, req.Result.Status);            // Ø12@200 < A_s,min with actual d
        }

        [Fact]
        public void B10_cover_casting_minima_are_not_waivable()
        {
            var lay = B5.Lay();
            DetailingInput D(CastingCondition c) => new DetailingInput { ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10, BottomCasting = c };
            var soil = Detailing.Cover(lay, D(CastingCondition.AgainstSoil), "L", B7.Profile).Details.Single(d => d.Location == "bottom face");
            Assert.Equal(75, soil.Value("c_nom,req"), 12);                // max(max(20, 25, 10) + 10, 75)
            Assert.Equal(CheckStatus.Fail, soil.Result.Status);           // 60 < 75 although the project preference is 60
            var prep = Detailing.Cover(lay, D(CastingCondition.PreparedGround), "L", B7.Profile).Details.Single(d => d.Location == "bottom face");
            Assert.Equal(40, prep.Value("c_nom,req"), 12);
            Assert.Equal(CheckStatus.Pass, prep.Result.Status);           // computed; gate → NOT VERIFIED (provisional)
            Assert.Equal(CheckStatus.NotVerified, ProfileGate.Apply(CheckDefinitionRegistry.Controlled, prep.Result, B7.Profile).Status);
            var seed = Detailing.Cover(lay, D(CastingCondition.AgainstSoil), "L", B3.Seed).Details.Single(d => d.Location == "bottom face");
            Assert.Equal(CheckStatus.Blocked, seed.Result.Status);        // P30 pending verification
            var nd = Detailing.Cover(lay, D(CastingCondition.NotDeclared), "L", B7.Profile).Details.Single(d => d.Location == "bottom face");
            Assert.Contains(nd.Result.MissingInputs, m => m.Contains("casting"));
        }

        [Fact]
        public void B9_maximum_spacing_and_minimum_diameter()
        {
            var wide = Detailing.Spacing(B5.Lay(600, 60, 20, 450), B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B7.Profile).Governing;
            Assert.Equal(CheckStatus.Fail, wide.Result.Status);           // 450 > min(3·600, 400)
            B3.U(wide.Result.Utilization!.Value.Value, 450.0 / 400);
            var thin = Detailing.Spacing(B5.Lay(100, 30, 10, 350), B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B7.Profile).Governing;
            Assert.Equal(300, thin.Value("s_max"), 12);                   // 3·100 governs the cap
            var small = Detailing.Spacing(B5.Lay(600, 60, 6, 150), B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B7.Profile).Governing;
            Assert.Equal(CheckStatus.Fail, small.Result.Status);          // φ6 < φ_min 8
            var noFit = Detailing.Spacing(B5.Lay(100, 60, 20, 150, new FaceReinforcement(Length.Millimetres(50), new BarLayer(20, 150), new BarLayer(20, 150), LayerDirection.X)),
                B5.L3, B5.L3, new DetailingInput(), "L", B7.Profile).Governing;
            Assert.Equal(CheckStatus.Blocked, noFit.Result.Status);       // mats do not fit in the thickness
            Assert.Null(Detailing.WithActualArrangement(B5.Lay(100, 60, 20, 150, new FaceReinforcement(Length.Millimetres(50), new BarLayer(20, 150), new BarLayer(20, 150), LayerDirection.X)), B5.L3, B5.L3));
        }

        [Fact]
        public void B8_full_crack_width_hand_calculation_C04()
        {
            var sls = FoundationLoadAccounting.Evaluate(B5.C04("SLS-1", 1960, 1.0));
            var input = new DetailingInput { ExposureClass = "XC2", CrackWidthLimitMm = 0.3, CrackWidthLimitProvenance = "project spec", CrackLoadDuration = CrackLoadDuration.ShortTerm, EffectiveConcreteModulusGPa = 33 };
            var x = Detailing.Crack(sls, B3.Col(0.6), B5.Lay(), B5.C30, input, B7.Profile).Details.First(d => d.Location.StartsWith("X+"));
            // hand calculation: x = 104.0, σ_s = 151.14, h_c,ef = min(175, 165.34, 300), ρ = 2094.4/165335 = 0.012668,
            // ε = max(3.4/2e5, 0.6·151.14/2e5) = 4.534e-4, s_r,max = 3.4·60 + 0.8·0.5·0.425·20/0.012668 = 472.40, w_k = 0.2142 mm
            B5.Near(165.335, x.Value("h_c,ef"), 0.01);
            B5.Near(0.0126676, x.Value("rho_p,eff"), 1e-6);
            B5.Near(4.5343e-4, x.Value("eps_sm-eps_cm"), 1e-7);
            B5.Near(472.40, x.Value("s_r,max"), 0.01);
            B5.Near(0.21420, x.Value("w_k"), 1e-4);
            Assert.Equal(CheckStatus.Pass, x.Result.Status);
            B3.U(x.Result.Utilization!.Value.Value, x.Value("w_k") / 0.3);
            var na = Detailing.Crack(sls, B3.Col(0.6), B5.Lay(), B5.C30, new DetailingInput { CrackControlRequired = false, CrackNotRequiredJustification = "XC0 buried, no appearance requirement" }, B7.Profile).Governing;
            Assert.Equal(CheckStatus.NotApplicable, na.Result.Status);
            var naNoJ = Detailing.Crack(sls, B3.Col(0.6), B5.Lay(), B5.C30, new DetailingInput { CrackControlRequired = false }, B7.Profile).Governing;
            Assert.Equal(CheckStatus.NotVerified, naNoJ.Result.Status);
        }

        [Fact]
        public void B6_footing_anchorage_force_9822_hand_calculation_C04()
        {
            var uls = FoundationLoadAccounting.Evaluate(B5.C04("ULS-1", 2700, 1.35));
            var r = Detailing.FootingAnchorage(uls, B3.Col(0.6), B5.Lay(), B5.C30, B7.Fctk(new DetailingInput()), B7.Profile, FoundationType.F01)
                .Details.First(d => d.Location.StartsWith("bottom bars spanning X, + side"));
            // R = 300 kPa · 0.3 · 3 = 270 kN at 1.35 m; N_Ed line at 0.3 − 0.15·0.6 = 0.21 m → z_e = 1.14 m; z_i = 0.9·530 = 477 mm
            // F_s = 270·1.14/0.477 = 645.28 kN; σ_sd = 645 283/6283.2 = 102.70 MPa; l_b,rqd = 5·102.70/2.55 = 201.37 mm; l_avail = 300 − 60
            B5.Near(270, r.Value("R"), 1e-6);
            B5.Near(1140, r.Value("z_e"), 1e-6);
            B5.Near(645.283, r.Value("F_s"), 1e-3);
            B5.Near(102.700, r.Value("sigma_sd"), 1e-3);
            B5.Near(201.373, r.Value("l_b,rqd"), 1e-3);
            Assert.Equal(240, r.Value("l_avail"), 9);
            B3.U(r.Result.Utilization!.Value.Value, r.Value("l_bd") / 240);
            Assert.Equal(CheckStatus.Pass, r.Result.Status);
            var noProv = Detailing.FootingAnchorage(uls, B3.Col(0.6), B5.Lay(), B5.C30, new DetailingInput { CharacteristicTensileStrength5MPa = 2.0 }, B7.Profile, FoundationType.F01);
            Assert.Equal(CheckStatus.Blocked, noProv.Governing.Result.Status);   // B7: override needs justification and provenance
            var none = Detailing.FootingAnchorage(uls, B3.Col(0.6), B5.Lay(), B5.C30, new DetailingInput(), B7.Profile, FoundationType.F01);
            Assert.Contains("No formula fallback", none.Governing.Result.Reason);
        }

        [Fact]
        public void B6_top_bars_starters_and_laps()
        {
            var top = new FaceReinforcement(Length.Millimetres(50), new BarLayer(16, 200), new BarLayer(16, 200), LayerDirection.X);
            var lay = B5.Lay(top: top);
            var d = B7.Fctk(new DetailingInput { LapsPresent = true, LapLengthProvidedMm = 900, LapPercentageLapped = 50, BarEndsHooked = true });
            var set = Detailing.Anchorage(lay, B3.Col(0.6), B5.L3, B5.L3, B5.C30, d, B7.Profile, "L", topRequired: true);
            var t = set.Details.First(x => x.Location.StartsWith("top bars spanning X"));
            Assert.Equal(0.7 * 2.55, t.Value("f_bd"), 12);                 // poor bond (h = 600 > 250)
            B5.Near(16 / 4.0 * 434.7826 / (0.7 * 2.55), t.Value("l_b,rqd"), 0.01);
            Assert.Contains("hooked", t.Trace.First(x => x.Symbol == "alpha").Expression);
            var lap = set.Details.Single(x => x.Location == "laps in footing bars");
            B5.Near(Math.Sqrt(2), lap.Value("alpha6"), 1e-12);             // (50/25)^0.5
            // R1-T6 (P4, AUD-R1-028): the top bars are in poor bond (h = 600 > 250), so Ø16 top governs with 1377.9 mm; 1205.6 mm (Ø20 bottom) before
            B5.Near(Math.Sqrt(2) * 16 / 4.0 * 434.7826 / (0.7 * 2.55), lap.Value("l_0"), 0.01);
            B5.Near(1377.9, lap.Value("l_0,top X"), 0.05); B5.Near(1205.6, lap.Value("l_0,bottom X"), 0.05); B5.Near(1205.6, lap.Value("l_0,bottom Y"), 0.05);
            Assert.Contains("top X", lap.Trace.First(x => x.Symbol == "l_0").Expression);
            d.BottomBarsPoorBond = true;
            var poor = Detailing.Anchorage(lay, B3.Col(0.6), B5.L3, B5.L3, B5.C30, d, B7.Profile, "L").Details.Single(x => x.Location == "laps in footing bars");
            B5.Near(1722.3, poor.Value("l_0"), 0.05); B5.Near(1722.3, poor.Value("l_0,bottom Y"), 0.05); B5.Near(1377.9, poor.Value("l_0,top Y"), 0.05);
            Assert.Contains("bottom X", poor.Trace.First(x => x.Symbol == "l_0").Expression);
            d.BottomBarsPoorBond = false;
            var thin = Detailing.Anchorage(B5.Lay(250, 50, 16, 200, top), B3.Col(0.6), B5.L3, B5.L3, B5.C30, d, B7.Profile, "L").Details.Single(x => x.Location == "laps in footing bars");
            B5.Near(Math.Sqrt(2) * 16 / 4.0 * 434.7826 / 2.55, thin.Value("l_0,top X"), 0.01);      // h = 250 mm: good bond
            Assert.Equal(CheckStatus.Fail, lap.Result.Status);
            var noLap = Detailing.Anchorage(lay, B3.Col(0.6), B5.L3, B5.L3, B5.C30, B7.Fctk(new DetailingInput { LapsPresent = false }), B7.Profile, "L");
            Assert.Equal(CheckStatus.NotApplicable, noLap.Details.Single(x => x.Location == "laps in footing bars").Result.Status);
            Assert.Equal(CheckStatus.NotApplicable, noLap.Details.Single(x => x.Location == "top bars").Result.Status);
            var wall = Detailing.Anchorage(lay, B3.Col(0.6), B5.L3, B5.L3, B5.C30, B7.Fctk(new DetailingInput()), B7.Profile, "L", type: FoundationType.F02);
            Assert.Contains(wall.Details, x => x.Location == "wall starter bars");
        }
    }

    /// <summary>B11 applicability, seismic restriction, RC09, import completeness and packaging.</summary>
    public sealed class B7_PipelinePackagingTests
    {
        private static FoundationLoadInput W(string lc, double N, double gG, double L = 1.6, double B = 3.4) { var x = B3.Pad(L, B, 0.5, 0.5, N, gG: gG); x.LoadCaseId = lc; return x; }

        private static F02WallFootingModel Wall(double wallLen) => new F02WallFootingModel
        {
            FootingRef = "W1", L = Length.Metres(3.4), B = Length.Metres(1.6), Thickness = Length.Metres(0.5),
            WallLength = Length.Metres(wallLen), WallThickness = Length.Metres(0.25),
            Layout = B5.Lay(500, 60, 16, 150), Fck = B5.C30, Profile = B3.Seed,
            Combinations = new[] { new FootingCombination(W("SLS", 800, 1.0, 3.4, 1.6), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(W("ULS", 1100, 1.35, 3.4, 1.6), DesignSituation.ULS) },
        };

        [Fact]
        public void F02_punching_applicability_depends_on_wall_end_geometry()
        {
            Assert.Equal(CheckStatus.NotVerified, Wall(3.4).Design()[ConcentricPunching.CheckId]!.Governing.Result.Status);   // no localized-loading declaration
            var fm = Wall(3.4); fm.WallLocalizedLoading = WallLocalizedLoading.NoneDeclared; fm.WallLocalizedLoadingJustification = "uniform wall, no openings or embedded columns";
            var full = fm.Design();
            Assert.Equal(CheckStatus.NotApplicable, full[ConcentricPunching.CheckId]!.Governing.Result.Status);
            Assert.Contains("full footing length", full[ConcentricPunching.CheckId]!.Governing.Result.Reason);
            var loc = Wall(3.4); loc.WallLocalizedLoading = WallLocalizedLoading.Present;
            Assert.Equal(CheckStatus.Blocked, loc.Design()[ConcentricPunching.CheckId]!.Governing.Result.Status);
            var locShort = Wall(1.0); locShort.WallLocalizedLoading = WallLocalizedLoading.Present;
            Assert.Contains("localized", locShort.Design()[ConcentricPunching.CheckId]!.Governing.Result.Reason);
            var near = Wall(3.0).Design();                                // end margin 200 mm < 2d ≈ 848 mm
            Assert.Equal(CheckStatus.Blocked, near[ConcentricPunching.CheckId]!.Governing.Result.Status);
            var shortW = Wall(1.0).Design();                              // margin 1200 mm ≥ 2d
            Assert.NotEqual(CheckStatus.NotApplicable, shortW[ConcentricPunching.CheckId]!.Governing.Result.Status);
            Assert.DoesNotContain("wall-end", shortW[ConcentricPunching.CheckId]!.Governing.Result.Reason);   // evaluated (seed gates P09 separately)
            var fullP = Wall(3.4); fullP.Profile = B7.Profile; fullP.Detailing = B7.Fctk(new DetailingInput());
            var anch = fullP.Design()[Detailing.AnchorageCheckId]!.Details.First(d => d.Location.StartsWith("bottom bars spanning X, +") && d.LoadCaseId == "ULS");
            Assert.Equal(CheckStatus.NotApplicable, anch.Result.Status);  // bars along a full-length wall are distribution bars
            Assert.All(CandidateCheckSets.F02.CheckIds, id => Assert.NotNull(CheckApplicability.For(id)));
        }

        [Fact]
        public void Seismic_rc_checks_are_blocked_until_the_action_basis_is_declared()
        {
            var m = Wall(1.0);
            m.Combinations = m.Combinations.Append(new FootingCombination(W("E1", 1000, 1.0, 3.4, 1.6), DesignSituation.Seismic)).ToArray();
            var r = m.Design();
            var e = r[Flexure.CheckId]!.Details.Single(d => d.LoadCaseId == "E1");
            Assert.Equal(CheckStatus.Blocked, e.Result.Status);
            Assert.Contains("PD-4", e.Result.Reason);
            m.SeismicActionBasis = SeismicActionBasis.CapacityDesignDerived; m.SeismicActionProvenance = "superstructure capacity design, calc C-12";
            Assert.Contains(m.Design()[Flexure.CheckId]!.Details, d => d.LoadCaseId == "E1" && d.Result.Status != CheckStatus.Blocked);
            m.SeismicActionProvenance = null;
            Assert.Contains(m.Validate(), x => x.Contains("provenance"));
        }

        [Fact]
        public void RC09_interface_shear_hand_calculation()
        {
            // AUD-R1-020: N is stated as a permanent force in a γ_G = 1.0 combination, so N_min = N = 2000 and the hand calculation is unchanged.
            static FoundationLoadInput Permanent(FoundationLoadInput x) { x.ColumnPermanentCharacteristicKN = 2000; x.ColumnPermanentProvenance = "test: N wholly permanent"; return x; }
            var uls = FoundationLoadAccounting.Evaluate(Permanent(B5.C04("ULS-2", 2000, 1.0, hx: 150, my: 300)));
            var ci = B5.C04("ULS-2", 2000, 1.35, hx: 150, my: 300);
            var ii = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "spec 03 30 00" };
            var r = RestrictedDomain.InterfaceShear(uls, ci.StructuralAction, B3.Col(0.6), B5.C30, B7.Fctk(new DetailingInput()), ii, B7.Profile);
            // R1 audit CI-2 (AUD-R1-002): this action (H 150 at the founding plane, M_y 300) gives M_y = 300 − 0.6·150 = 210 kN·m at the joint
            // (slab top), e = 210/2000 = 0.105 m > c/6 = 0.100 m: the joint is partly in tension. The Batch 07 full-area values
            // (σ_n = N/A_i, c·f_ctd over A_i: v_Rdi 4.39889) assumed a compression field that does not exist (the audit's defect).
            // Corrected: compressed length 3(0.3 − 0.105) = 0.585 m, A_comp = 0.585·0.6 = 351 000 mm²; c = 0;
            // σ_n = 2 000 000/351 000 = 5.69801 MPa (< 0.6 f_cd = 10.2); v_Rdi,0 = 0.7·5.69801 = 3.98860; v_Edi = 150 000/351 000 = 0.42735.
            B5.Near(0.416667, r.Value("v_Edi"), 1e-6);                      // H/A_i is still reported
            B5.Near(210, r.Value("M_y,int"), 1e-9);
            B5.Near(351000, r.Value("A_comp"), 1e-6);
            B5.Near(0, r.Value("c"), 0);
            B5.Near(0.7 * 2000000.0 / 351000, r.Value("v_Rdi,0"), 1e-6);
            // ν = 0.6(1 − 30/250) = 0.528; v_Rdi,max = 0.5·0.528·17 = 4.488 > 3.98860, so v_Rdi = v_Rdi,0 (test-profile candidates)
            B5.Near(4.488, r.Value("v_Rdi,max"), 1e-6);
            B5.Near(0.7 * 2000000.0 / 351000, r.Value("v_Rdi"), 1e-6);
            B5.Near(150000.0 / 351000, r.Value("v_Edi,joint"), 1e-9);
            B5.Near((150000.0 / 351000) / (0.7 * 2000000.0 / 351000), r.Result.Utilization!.Value.Value, 1e-9);
            Assert.Equal(CheckStatus.Pass, r.Result.Status);              // RC09 maximum resistance limit completed (Batch 08)

            // The Batch 07 full-area hand calculation still holds where the joint is compressed throughout:
            // M_y = 240 − 0.6·150 = 150 kN·m at the joint, e = 0.075 m ≤ c/6 → v_Rdi = 0.45·1.13333 + 0.7·2 000 000/360 000 = 4.39889, v_Edi 0.41667
            var full = FoundationLoadAccounting.Evaluate(Permanent(B5.C04("ULS-2", 2000, 1.0, hx: 150, my: 240)));
            var rf = RestrictedDomain.InterfaceShear(full, B5.C04("ULS-2", 2000, 1.35, hx: 150, my: 240).StructuralAction, B3.Col(0.6), B5.C30, B7.Fctk(new DetailingInput()), ii, B7.Profile);
            B5.Near(0.51 + 0.7 * 2000000.0 / 360000, rf.Value("v_Rdi"), 1e-6);
            B5.Near(0.416667, rf.Value("v_Edi,joint"), 1e-6);
            Assert.Equal(CheckStatus.Pass, rf.Result.Status);
            Assert.Equal(CheckStatus.Blocked, RestrictedDomain.InterfaceShear(uls, ci.StructuralAction, B3.Col(0.6), B5.C30, B7.Fctk(new DetailingInput()), ii, B3.Seed).Result.Status);
        }

        [Fact]
        public void Incomplete_import_prevents_final_pass_and_underlying_failures_are_flagged()
        {
            var m = Wall(1.0);
            m.ImportComplete = false; m.ImportFindings = new[] { "Blocked [ENV]: not concurrent" };
            var r = m.Design();
            Assert.All(r.Sets, s => Assert.Contains(s.Details, d => d.LoadCaseId == "(import)"));
            Assert.False(r.Summary.ImportComplete);
            Assert.False(r.Summary.FinalPass);
            Assert.Contains(r.Summary.Reasons, x => x.Contains("import incomplete"));
            var thin = Wall(1.0); thin.Layout = B5.Lay(500, 60, 8, 300);
            var t = thin.Design().Summary;
            var flex = t.Rows.Single(x => x.CheckId == Flexure.CheckId);
            Assert.True(flex.UnderlyingFailure);                          // computed FAIL shown even though the gated status is not FAIL
            Assert.True(t.AnyUnderlyingFailure);
            Assert.Equal(CheckDefinitionRegistry.Controlled.Version, t.RegistryVersion);
            Assert.Equal(CheckApplicability.Version, t.ApplicabilityVersion);
        }

        [Fact]
        public void Module_models_validate_before_design()
        {
            var bad = Wall(0.4);                                          // shorter than 2 × thickness
            Assert.Contains(bad.Validate(), x => x.Contains("twice the wall thickness"));
            Assert.Throws<InvalidOperationException>(() => bad.ToDesignInput());
            var outside = Wall(4.0);
            Assert.Contains(outside.Validate(), x => x.Contains("within the footing plan"));
            var geo = Wall(1.0); geo.Thickness = Length.Metres(0.6);
            Assert.Contains(geo.Validate(), x => x.Contains("model geometry") || x.Contains("Layout thickness"));
            var f01 = new F01ColumnFootingModel
            {
                FootingRef = "F01-A1", L = B5.L3, B = B5.L3, Thickness = Length.Metres(0.6), ColumnCx = Length.Metres(0.6), ColumnCy = Length.Metres(0.6),
                Layout = B5.Lay(), Fck = B5.C30, Profile = B3.Seed,
                Combinations = new[] { new FootingCombination(B5.C04("SLS-1", 1960, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(B5.C04("ULS-1", 2700, 1.35), DesignSituation.ULS) },
            };
            Assert.Empty(f01.Validate());
            var res = f01.Design();
            Assert.Empty(res.Completeness.Missing);
            Assert.Equal(CandidateCheckSets.F01.CheckIds.OrderBy(x => x, StringComparer.Ordinal), res.Summary.Rows.Select(x => x.CheckId).Where(CandidateCheckSets.F01.CheckIds.Contains));
            Assert.False(res.Summary.FinalPass);
        }

        [Fact]
        public void B12_registrations_carry_controlled_metadata_and_stay_unverified()
        {
            var reg = CheckDefinitionRegistry.Controlled;
            foreach (var id in new[] { "RC09-INTERFACE-SHEAR", "RC10-LOCAL-BEARING", "RC11-CRACK-WIDTH", "RC12-ANCHORAGE", "RC12-SPACING", "RC13-REINF-LIMITS", "GT03-SETTLEMENT" })
            {
                Assert.True(reg.TryGet(id, out var d));
                Assert.NotNull(d.Metadata);
                Assert.False(d.Metadata!.Verified);
                Assert.False(string.IsNullOrWhiteSpace(d.Metadata.Benchmarks));
                Assert.All(d.RequiredParameterIds, p => Assert.True(B3.Seed.Contains(p), p));
            }
            foreach (var p in B3.Seed.Parameters.Where(x => x.SourceType == SourceType.PendingVerification))
                Assert.Null(p.Value);                                     // no unverified parameter is active
            Assert.Throws<ArgumentException>(() => new ParameterRecord("PX", "x", 1, "-", "s", "c", SourceType.PendingVerification, "p"));
        }
    }

    /// <summary>Batch 06 follow-ups 1, 2, 4, 5.</summary>
    public sealed class B7_ImportFollowUpTests
    {
        private static readonly CombinationMapping[] Maps = { B6.Map("ULS1", DesignSituation.ULS), B6.Map("SLS1", DesignSituation.SLS, 1.0), B6.Map("ENV", DesignSituation.ULS) };

        [Fact]
        public void Rsa_and_nonconcurrent_rejections_state_the_r1_restriction()
        {
            var imp = ReactionImport.Map(B6.C04(), B6.F01(), Maps);
            var env = imp.Findings.Single(f => f.Combination == "ENV");
            Assert.Contains("Response-spectrum (RSA)", env.Message);
            Assert.False(imp.Complete);
        }

        [Fact]
        public void Result_availability_is_checked_from_rows_not_lock_state()
        {
            var s = B6.C04();
            var empty = B6.Snap("kN_m_C", s.Supports, s.Combinations, Array.Empty<SourceReactionRow>());
            var imp = ReactionImport.Map(empty, B6.F01(), Maps);
            Assert.True(imp.Blocked);
            Assert.Contains(imp.Findings, f => f.Message.Contains("not evidence of results"));
        }

        [Fact]
        public void Applying_an_incomplete_import_to_a_module_prevents_final_pass()
        {
            var imp = ReactionImport.Map(B6.C04(), B6.F01(), Maps);       // ENV blocked → incomplete
            var m = new F01ColumnFootingModel
            {
                FootingRef = "F01-A", L = B5.L3, B = B5.L3, Thickness = Length.Metres(0.6), ColumnCx = Length.Metres(0.6), ColumnCy = Length.Metres(0.6),
                Layout = B5.Lay(), Fck = B5.C30, Profile = B3.Seed,
            };
            ReactionImport.ApplyTo(imp, m);
            Assert.False(m.ImportComplete);
            Assert.Contains(m.ImportFindings, f => f.Contains("ENV"));
            var r = m.Design();
            Assert.False(r.Summary.FinalPass);
            Assert.All(r.Sets, x => Assert.Contains(x.Details, d => d.LoadCaseId == "(import)"));
        }

        [Fact]
        public void Wall_support_groups_are_proposed_and_need_confirmation()
        {
            var sup = new[]
            {
                new SourceSupport("W3", 3, 0, 0, B6.Fixed, false), new SourceSupport("W1", 0, 0, 0, B6.Fixed, false), new SourceSupport("W2", 1.5, 0, 0, B6.Fixed, false),
                new SourceSupport("C1", 10, 10, 0, B6.Fixed, false), new SourceSupport("UP", 0, 0, 3, B6.Fixed, false), new SourceSupport("ROT", 0.5, 0, 0, B6.Fixed, true),
            };
            var p = WallSupportGrouping.Propose(sup, 1.0, 1.6);
            var g = Assert.Single(p);
            Assert.Equal(new[] { "W1", "W2", "W3" }, g.SupportNames);
            Assert.True(g.Collinear);
            Assert.False(g.Confirmed);
            Assert.Equal(3, g.LengthM, 12);
            Assert.Equal(new[] { "W1", "W2", "W3" }, g.Confirm("engineer"));
            var bent = WallSupportGrouping.Propose(new[] { new SourceSupport("A", 0, 0, 0, B6.Fixed, false), new SourceSupport("B", 1, 0, 0, B6.Fixed, false), new SourceSupport("C", 1, 1, 0, B6.Fixed, false) }, 1.0, 1.5);
            Assert.False(bent.Single().Collinear);
            Assert.Throws<InvalidOperationException>(() => bent.Single().Confirm("engineer"));
            Assert.Throws<ArgumentException>(() => g.Confirm(""));
        }
    }
}
