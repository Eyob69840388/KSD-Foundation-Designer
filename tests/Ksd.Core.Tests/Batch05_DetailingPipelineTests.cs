using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    internal static class B5
    {
        public static readonly Stress C30 = Stress.Megapascals(30);
        public static ReinforcementLayout Lay(double h = 600, double cover = 60, double phi = 20, double s = 150, FaceReinforcement? top = null) =>
            B4_FlexureTests.Layout(h, cover, phi, s, top);
        public static readonly Length L3 = Length.Metres(3);

        public static FoundationLoadInput C04(string lc, double N, double gG, double hx = 0, double my = 0, double L = 3, double B = 3)
        {
            var i = B3.Pad(L, B, 0.6, 0.6, N, gG: gG, action: B4.Act(N, hx: hx, my: my));
            i.LoadCaseId = lc;
            return i;
        }

        public static void Near(double expected, double actual, double tol) => Assert.InRange(actual, expected - tol, expected + tol);
    }

    /// <summary>Finite bar arrangements, actual areas and effective depths (ALG-C30; E06 §3).</summary>
    public sealed class B5_ArrangementTests
    {
        [Fact]
        public void Arrangement_counts_bars_inside_side_covers_and_gives_actual_area()
        {
            var a = BarArrangement.For(new BarLayer(20, 150), 3000, 60)!;
            Assert.Equal(20, a.Count);                                    // floor(2860/150) + 1
            Assert.Equal(B3.Ø20at150, a.AreaPerMetre, 9);
            B5.Near(75, a.EdgeDistanceMm, 1e-9);                          // (3000 − 19·150)/2
            var b = BarArrangement.For(new BarLayer(20, 200), 2900, 60)!;
            Assert.Equal(14, b.Count);                                    // floor(2760/200) + 1
            B5.Near(14 * Math.PI * 100 / 2.9, b.AreaPerMetre, 1e-9);      // 1516.6 < nominal 1570.8
            B5.Near(2900.0 / 14, b.EquivalentSpacingMm, 1e-9);
            Assert.Null(BarArrangement.For(new BarLayer(20, 150), 140, 60));   // fewer than two bars
        }

        [Fact]
        public void Actual_layout_keeps_effective_depths_and_uses_actual_area()
        {
            var lay = B5.Lay(600, 60, 20, 200);
            var act = Detailing.WithActualArrangement(lay, Length.Metres(3), Length.Metres(2.9))!;
            Assert.Equal(530, act.Bottom.EffectiveDepthMm(LayerDirection.X, 600), 12);
            Assert.Equal(510, act.Bottom.EffectiveDepthMm(LayerDirection.Y, 600), 12);
            B5.Near(14 * Math.PI * 100 / 2.9, act.Bottom.AreaPerMetre(LayerDirection.X), 1e-9);   // X bars across B = 2.9 m
            B5.Near(15 * Math.PI * 100 / 3.0, act.Bottom.AreaPerMetre(LayerDirection.Y), 1e-9);   // Y bars across L = 3.0 m
            Assert.Null(Detailing.WithActualArrangement(lay, Length.Metres(0.2), Length.Metres(3)));
        }
    }

    /// <summary>Minimum/maximum reinforcement, cover (DR-03) and spacing (ALG-C30).</summary>
    public sealed class B5_LimitsCoverSpacingTests
    {
        [Fact]
        public void Minimum_steel_uses_actual_arrangement_and_profile_parameters()
        {
            // Batch 07 (B4/B5): coefficients are profile parameters P39/P40/P19, pending verification in the seed → BLOCKED.
            Assert.Equal(CheckStatus.Blocked, Detailing.ReinforcementLimits(B5.Lay(), B5.L3, B5.L3, B5.C30, B3.Seed, "L").Governing.Result.Status);
            var set = Detailing.ReinforcementLimits(B5.Lay(), B5.L3, B5.L3, B5.C30, B7.Profile, "L");
            var x = set.Details.First(d => d.Location == "bottom bars spanning X (A_s,min)");
            B5.Near(0.26 * 2.9 / 500 * 530 * 1000 * 3, x.Value("A_s,min"), 0.3);   // R1-T10: tabulated f_ctm 2.9 MPa for C30 (799.24 mm²/m; formula gave 798.3)
            Assert.Equal(CheckStatus.Pass, x.Result.Status);              // computed (final basis); gate → NOT VERIFIED (provisional)
            B3.U(x.Result.Utilization!.Value.Value, Math.Round(x.Value("A_s,min") / x.Value("A_s,prov"), 15));
            var thin = Detailing.ReinforcementLimits(B5.Lay(600, 60, 12, 250), B5.L3, B5.L3, B5.C30, B7.Profile, "L");
            Assert.All(thin.Details.Where(d => d.Location.Contains("A_s,min")), d => Assert.Equal(CheckStatus.Fail, d.Result.Status));   // 452 < ~800 mm²/m
        }

        [Fact]
        public void Cover_enforces_dr03_required_nominal_cover()
        {
            var lay = B5.Lay();
            var none = Detailing.Cover(lay, new DetailingInput(), "L").Governing;
            Assert.Equal(CheckStatus.NotVerified, none.Result.Status);
            Assert.Contains(none.Result.MissingInputs, m => m.Contains("c_min,dur"));
            var ok = Detailing.Cover(lay, new DetailingInput { MinCoverDurabilityMm = 40, CoverDeviationMm = 10 }, "L").Governing;
            Assert.Equal(50, ok.Value("c_nom,req"), 12);                 // max(20, 40, 10) + 10
            Assert.Equal(CheckStatus.NotVerified, ok.Result.Status);      // Batch 07 (B10): exposure/structural class and casting condition open
            var thin = Detailing.Cover(B5.Lay(600, 45), new DetailingInput { MinCoverDurabilityMm = 40, CoverDeviationMm = 10 }, "L").Governing;
            Assert.Equal(CheckStatus.Fail, thin.Result.Status);           // DR-03: below required cover is FAIL
            var bar = Detailing.Cover(B5.Lay(600, 40, 32, 200), new DetailingInput { MinCoverDurabilityMm = 15, CoverDeviationMm = 10 }, "L").Governing;
            Assert.Equal(42, bar.Value("c_nom,req"), 12);                 // c_min,b = φ governs
            Assert.Equal(CheckStatus.Fail, bar.Result.Status);
        }

        [Fact]
        public void Spacing_checks_code_limits_and_treats_catalogue_as_preference()
        {
            var lay = B5.Lay();
            // Batch 07 (B9): s_max, φ_min and k1/k2 are profile parameters (seed: pending verification → BLOCKED).
            Assert.Equal(CheckStatus.Blocked, Detailing.Spacing(lay, B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B3.Seed).Governing.Result.Status);
            var c04 = Detailing.Spacing(lay, B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B7.Profile).Governing;
            Assert.Equal(130, c04.Value("s_clear"), 12);                  // C04: nominal clear spacing 130 mm
            Assert.Equal(25, c04.Value("s_clear,min"), 12);               // d_g 20 → 25 mm
            Assert.Equal(400, c04.Value("s_max"), 12);                    // min(3·600, 400)
            Assert.Equal(CheckStatus.Pass, c04.Result.Status);            // computed; gate → NOT VERIFIED (provisional parameters)
            var noDg = Detailing.Spacing(lay, B5.L3, B5.L3, new DetailingInput(), "L", B7.Profile).Governing;
            Assert.Contains(noDg.Result.MissingInputs, m => m.Contains("aggregate"));
            var tight = Detailing.Spacing(B5.Lay(600, 60, 32, 60), B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B7.Profile).Governing;
            Assert.Equal(CheckStatus.Fail, tight.Result.Status);          // 28 < max(32, 25, 20)
            var odd = Detailing.Spacing(B5.Lay(600, 60, 18, 175), B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B7.Profile).Governing;
            Assert.Equal(CheckStatus.Pass, odd.Result.Status);            // B9: catalogue is a preference only (no open item)
            Assert.Equal(0, odd.Value("catalogue_preference"), 12);
        }
    }

    /// <summary>Anchorage ALG-C26 (E06, C04), crack control ALG-C29 (C04) and local bearing ALG-C27 (C04).</summary>
    public sealed class B5_AnchorageCrackBearingTests
    {
        // Batch 07 (B7): f_ctk,0.05 only as an engineer value with justification and provenance (no 0.7·f_ctm fallback).
        private static readonly DetailingInput Fctk2 = B7.Fctk(new DetailingInput());

        [Fact]
        public void E06_phi16_basic_anchorage_length()
        {
            var lay = B5.Lay(500, 60, 16, 150);
            var set = Detailing.Anchorage(lay, B3.Col(0.6), B5.L3, B5.L3, B5.C30, B7.Fctk(new DetailingInput { StarterBarDiameterMm = 16, StarterEmbedmentMm = 400 }), B3.Seed, "L");
            var r = set.Details.Single(d => d.Location == "column starter bars");
            Assert.Equal(2.55, r.Value("f_bd"), 12);                      // 2.25·0.85·2.0/1.5
            B5.Near(682.0, r.Value("l_b,rqd"), 0.05);                     // E06 benchmark (full design stress)
        }

        [Fact]
        public void C04_phi20_anchorage_against_available_length_and_short_projection_fails()
        {
            // Batch 07 (B6): bottom bars use §9.8.2.2 per ULS combination; the full-yield value is retained as a screen in the trace.
            var uls = FoundationLoadAccounting.Evaluate(B5.C04("ULS-1", 2700, 1.35));
            var set = Detailing.FootingAnchorage(uls, B3.Col(0.6), B5.Lay(), B5.C30, Fctk2, B7.Profile, FoundationType.F01);
            var r = set.Details.First(d => d.Location.StartsWith("bottom bars spanning X, +"));
            B5.Near(852.5 / 1140, r.Value("U_screen,full-yield"), 1e-4);   // C04 l_b,rqd 852.5 mm over 1200 − 60
            Assert.Equal(CheckStatus.Blocked, Detailing.FootingAnchorage(uls, B3.Col(0.6), B5.Lay(), B5.C30, Fctk2, B3.Seed, FoundationType.F01).Governing.Result.Status);   // P33/P34 pending
            var starters = Detailing.Anchorage(B5.Lay(), B3.Col(0.6), B5.L3, B5.L3, B5.C30, Fctk2, B3.Seed, "L").Details.Single(d => d.Location == "column starter bars");
            Assert.Contains(starters.Result.MissingInputs, m => m.Contains("starter"));
            var ecc = Detailing.FootingAnchorage(uls, B3.Col(0.6, x0: 1.2), B5.Lay(), B5.C30, Fctk2, B7.Profile, FoundationType.F01);
            Assert.Equal(CheckStatus.Blocked, ecc.Details.First(d => d.Location.StartsWith("bottom bars spanning X, + side")).Result.Status);   // edge column: no projection
        }

        [Fact]
        public void Starter_embedment_is_checked_when_data_supplied()
        {
            var st = B7.Fctk(new DetailingInput { StarterBarDiameterMm = 20, StarterEmbedmentMm = 480 });
            var r = Detailing.Anchorage(B5.Lay(), B3.Col(0.6), B5.L3, B5.L3, B5.C30, st, B3.Seed, "L").Details.Single(d => d.Location == "column starter bars");
            Assert.Equal(CheckStatus.Fail, r.Result.Status);              // straight 852.5 > 480: bent starters needed
            st.StarterEmbedmentMm = 520;                                  // > h − c − φx − φy = 500
            r = Detailing.Anchorage(B5.Lay(), B3.Col(0.6), B5.L3, B5.L3, B5.C30, st, B3.Seed, "L").Details.Single(d => d.Location == "column starter bars");
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
        }

        [Fact]
        public void C04_sls_cracked_section_steel_stress_and_crack_width_not_verified()
        {
            var sls = FoundationLoadAccounting.Evaluate(B5.C04("SLS-1", 1960, 1.0));
            var set = Detailing.Crack(sls, B3.Col(0.6), B5.Lay(), B5.C30, new DetailingInput { EffectiveConcreteModulusGPa = 33, CrackWidthLimitMm = 0.3 }, B7.Profile);
            var x = set.Details.First(d => d.Location.StartsWith("X+"));
            var y = set.Details.First(d => d.Location.StartsWith("Y+"));
            B5.Near(156.8, x.Value("m_Ed,SLS"), 1e-6);                    // 1960/9 × 1.2²/2
            B5.Near(104.0, x.Value("x_cr"), 0.05);
            B5.Near(151.1, x.Value("sigma_s"), 0.05);                     // C04 benchmark
            B5.Near(101.8, y.Value("x_cr"), 0.05);
            B5.Near(157.3, y.Value("sigma_s"), 0.05);
            Assert.All(set.Details, d => Assert.Equal(CheckStatus.NotVerified, d.Result.Status));   // exposure, w_max provenance, duration open (B8)
            Assert.Equal(CheckStatus.Blocked, Detailing.Crack(sls, B3.Col(0.6), B5.Lay(), B5.C30, new DetailingInput(), B3.Seed).Governing.Result.Status);   // k1–k4, k_t pending
            var noExp = Detailing.Crack(sls, B3.Col(0.6), B5.Lay(), B5.C30, new DetailingInput(), B7.Profile).Governing;
            Assert.Contains(noExp.Result.MissingInputs, m => m.Contains("w_max"));
            Assert.Contains(noExp.Result.MissingInputs, m => m.Contains("load duration"));
        }

        [Fact]
        public void C04_local_bearing_with_the_Fig_6_29_enhancement()
        {
            var uls = FoundationLoadAccounting.Evaluate(B5.C04("ULS-1", 2700, 1.35));
            var r = Detailing.LocalBearing(uls, B3.Col(0.6), B5.C30, B3.Seed);
            Assert.Equal(6120 * 2, r.Value("F_Rdu"), 9);                  // 0.36 m² × 17 MPa × k, k = 1 + 0.6/0.6 (R1-T5, P3; 6120 before)
            Assert.Equal(CheckStatus.NotVerified, r.Result.Status);
            B3.U(r.Result.Utilization!.Value.Value, Math.Round(2700.0 / 12240, 15));
            var up = FoundationLoadAccounting.Evaluate(B5.C04("ULS-T", -100, 1.0));
            Assert.Equal(CheckStatus.NotApplicable, Detailing.LocalBearing(up, B3.Col(0.6), B5.C30, B3.Seed).Result.Status);
        }
    }

    /// <summary>Integrated F01/F02 pipeline and the completeness framework.</summary>
    public sealed class B5_PipelineTests
    {
        private static FootingDesignInput F01(params FootingCombination[] combos) => new FootingDesignInput
        {
            FootingRef = "F01-A1", Type = FoundationType.F01, Combinations = combos, Support = B3.Col(0.6), Layout = B5.Lay(),
            Fck = B5.C30, Profile = B3.Seed,
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, DesignInterfaceFrictionTanDelta = 0.3 },
            Detailing = B7.Fctk(new DetailingInput { AggregateSizeMm = 20, EffectiveConcreteModulusGPa = 33 }),
        };

        private static FootingCombination[] C04Set() => new[]
        {
            new FootingCombination(B5.C04("SLS-1", 1960, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent),
            new FootingCombination(B5.C04("ULS-1", 2700, 1.35), DesignSituation.ULS),
            new FootingCombination(B5.C04("ULS-2", 2000, 1.35, hx: 150, my: 300), DesignSituation.ULS),
            new FootingCombination(B5.C04("EQU-1", 1500, 0.9, hx: 150, my: 300), DesignSituation.EQU),
        };

        [Fact]
        public void F01_pipeline_evaluates_all_combinations_and_every_candidate_check()
        {
            var r = FootingPipeline.Evaluate(F01(C04Set()));
            Assert.Equal(r.Sets.Count, r.Sets.Select(s => s.CheckId).Distinct().Count());
            Assert.Empty(r.Completeness.Missing);                         // every candidate check reported explicitly
            Assert.False(r.Completeness.CandidateSetApproved);
            Assert.NotEqual(CheckStatus.Pass, r.Completeness.Verdict);
            Assert.Contains(r.Completeness.Reasons, x => x.Contains("not approved"));
            var flex = r[Flexure.CheckId]!;
            Assert.Equal(8, flex.Details.Count);                          // 4 faces × 2 ULS combinations
            Assert.Equal(new[] { "ULS-1", "ULS-2" }, flex.Details.Select(d => d.LoadCaseId).Distinct().ToArray());
            double mp = flex.Details.Single(d => d.LoadCaseId == "ULS-2" && d.Location.StartsWith("X+")).Value("m_Ed");
            double mn = flex.Details.Single(d => d.LoadCaseId == "ULS-2" && d.Location.StartsWith("X−")).Value("m_Ed");
            Assert.True(Math.Abs(mp - mn) > 20, $"concurrent moment lost: {mp} vs {mn}");   // asymmetric faces under ULS-2
            double y1 = flex.Details.Single(d => d.LoadCaseId == "ULS-1" && d.Location.StartsWith("Y+")).Value("m_Ed");
            B5.Near(2700.0 / 9 * 1.44 / 2, y1, 1e-6);                     // ULS-1 symmetric: 216 kN·m/m (C04)
            Assert.Equal(2, r[OneWayShear.CheckId]!.Details.Select(d => d.LoadCaseId).Distinct().Count());
            Assert.Equal("SLS-1", r[Detailing.CrackCheckId]!.Governing.LoadCaseId);
            Assert.Equal(CheckStatus.NotVerified, r["GT03-SETTLEMENT"]!.Governing.Result.Status);
            Assert.Equal(CheckStatus.Blocked, r["RC09-INTERFACE-SHEAR"]!.Governing.Result.Status);   // Batch 07: implemented; P31/P32 pending → BLOCKED
            Assert.Equal("EQU-1", r[GeotechnicalChecks.Overturning]!.Governing.LoadCaseId);
            // the concurrent vector of ULS-2 is preserved through accounting
            var l2 = r.Loads.Single(l => l.LoadCaseId == "ULS-2");
            Assert.Equal(150, l2.EffectiveResultant.F.KN.X, 9);
        }

        [Fact]
        public void Pipeline_reports_missing_situations_and_rejects_inconsistent_input()
        {
            var r = FootingPipeline.Evaluate(F01(new FootingCombination(B5.C04("SLS-1", 1960, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent)));
            Assert.Contains(r[Flexure.CheckId]!.Governing.Result.MissingInputs, m => m.Contains("ULS"));
            Assert.Empty(r.Completeness.Missing);
            Assert.Throws<ArgumentException>(() => FootingPipeline.Evaluate(F01(
                new FootingCombination(B5.C04("A", 1960, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(B5.C04("A", 2700, 1.35), DesignSituation.ULS))));
            Assert.Throws<ArgumentException>(() => FootingPipeline.Evaluate(F01(
                new FootingCombination(B5.C04("A", 1960, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(B5.C04("B", 2700, 1.35, L: 3.2), DesignSituation.ULS))));
            Assert.Throws<ArgumentException>(() => FootingPipeline.Evaluate(F01()));
        }

        [Fact]
        public void Bars_that_do_not_fit_block_the_rc_checks()
        {
            var i = F01(C04Set());
            i.Layout = B5.Lay(600, 60, 20, 3000);                        // only one bar fits
            var r = FootingPipeline.Evaluate(i);
            Assert.Equal(CheckStatus.Blocked, r[Flexure.CheckId]!.Governing.Result.Status);
            Assert.Equal(CheckStatus.Blocked, r[Detailing.LimitsCheckId]!.Governing.Result.Status);
            Assert.Null(r.ActualLayout);
        }

        [Fact]
        public void F02_wall_footing_runs_with_its_own_candidate_set()
        {
            FoundationLoadInput W(string lc, double N, double gG) { var x = B3.Pad(1.6, 3.4, 0.5, 0.5, N, gG: gG); x.LoadCaseId = lc; return x; }
            var i = new FootingDesignInput
            {
                FootingRef = "W1", Type = FoundationType.F02, Support = new ColumnFootprint(Length.Metres(0.25), Length.Metres(3.0), Length.Metres(0), Length.Metres(0)),
                Layout = B5.Lay(500, 60, 16, 150), Fck = B5.C30, Profile = B3.Seed,
                Combinations = new[] { new FootingCombination(W("SLS", 800, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(W("ULS", 1100, 1.35), DesignSituation.ULS) },
            };
            var r = FootingPipeline.Evaluate(i);
            Assert.Equal(FoundationType.F02, r.Completeness.FoundationType);
            Assert.Equal("F02-CANDIDATE", r.Completeness.CandidateSetId);
            Assert.Empty(r.Completeness.Missing);
            Assert.NotEqual(CheckStatus.Pass, r.Completeness.Verdict);
        }

        [Fact]
        public void Completeness_never_passes_with_unapproved_candidate_set()
        {
            var all = CandidateCheckSets.F01.CheckIds.Select(c => new System.Collections.Generic.KeyValuePair<string, CheckStatus>(c, CheckStatus.Pass)).ToArray();
            var rep = CheckCompleteness.Evaluate("R", FoundationType.F01, "F", all, CandidateCheckSets.F01);
            Assert.Equal(CheckStatus.NotVerified, rep.Verdict);
            Assert.Empty(rep.Missing);
            var partial = CheckCompleteness.Evaluate("R", FoundationType.F01, "F", all.Skip(1).Append(new System.Collections.Generic.KeyValuePair<string, CheckStatus>("RC03-FLEXURE", CheckStatus.Fail)), CandidateCheckSets.F01);
            Assert.Equal(CheckStatus.Fail, partial.Verdict);
            Assert.Contains(CandidateCheckSets.F01.CheckIds[0], partial.Missing);
            Assert.Throws<ArgumentException>(() => CheckCompleteness.Evaluate("R", FoundationType.F02, "F", all, CandidateCheckSets.F01));
            Assert.False(CandidateCheckSets.F01.Approved || CandidateCheckSets.F02.Approved);
        }
    }
}
