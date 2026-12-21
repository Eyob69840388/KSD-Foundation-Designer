using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Xunit;
using Xunit.Abstractions;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// Batch 08 helpers. <see cref="Profile"/> is TEST ONLY: every unresolved parameter (pending decision or pending verification) takes its
    /// informational candidate value or a textbook value, so that sizing and grouping can be benchmarked numerically. It is never a
    /// verified profile; the production seed is not changed (see <see cref="B8_SizingTests.Seed_profile_gives_blocked_outcome_not_an_optimum"/>).
    /// </summary>
    internal static class B8
    {
        private static readonly Dictionary<string, double> Extra = new Dictionary<string, double>
        {
            ["P31"] = 0.45, ["P32"] = 0.7, ["P18"] = 2.0, ["P22"] = 0.3, ["P10"] = 0.5, ["P11"] = 1.5, ["P12"] = 1, ["P13"] = 40, ["P14"] = 1,
        };

        public static readonly CodeProfile Profile = new CodeProfile(B3.Seed.ProfileId, "test-b08-candidates", B3.Seed.Jurisdiction,
            B3.Seed.Parameters.Select(p => p.Value.HasValue ? p
                : new ParameterRecord(p.Id, p.Name, p.CandidateValues.Count > 0 ? p.CandidateValues[0] : Extra[p.Id], p.Unit, p.Standard, p.Clause,
                    SourceType.PublicObserved, "TEST ONLY: candidate value for benchmarking (not verified)")));

        public const double Depth = 1.5, GammaC = 25, GammaS = 18;

        public static FoundationLoadInput P(string lc, double n, double gammaG) => new FoundationLoadInput
        {
            LoadCaseId = lc, L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6), FoundingDepth = Length.Metres(Depth),
            ConcreteUnitWeight = GammaC, ConcreteUnitWeightSource = "test", BackfillUnitWeight = GammaS,
            StructuralAction = new PointAction(Point3.Origin, new ForceVector(0, 0, -n), new MomentVector(0, 0, 0), "support"),
            PermanentFactor = gammaG, SurchargeFactor = 1, UpliftFactor = 1,
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
        };

        public static DetailingInput Det(double crack = 0.3) => new DetailingInput
        {
            AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10,
            BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = crack, CrackWidthLimitProvenance = "spec",
            CrackLoadDuration = CrackLoadDuration.ShortTerm, CharacteristicTensileStrength5MPa = 2.0, TensileStrengthJustification = "C30/37 table (test)",
            TensileStrengthProvenance = "test", LapsPresent = false,
        };

        public static ReinforcementLayout Lay(double h, BarLayer x, BarLayer y) =>
            new ReinforcementLayout(Length.Millimetres(h), new FaceReinforcement(Length.Millimetres(60), x, y, LayerDirection.X));

        /// <summary>EV-04C-I01: pins RC04 eligibility to Method A (full yield), the EV-04 conservative reference.</summary>
        public static F01ColumnFootingModel FullYield(F01ColumnFootingModel m) { m.Detailing!.ShearEligibility = ShearEligibilityMethod.FullYield; return m; }

        /// <summary>F01 template: SLS N_s, ULS combinations (id, N), γ_G = 1.35 on ULS; gross allowable q_a; test profile.</summary>

        public static F01ColumnFootingModel F01(string id, double c, double nSls, params (string Id, double N)[] uls) => F01(id, c, 30, 250, nSls, uls);

        public static F01ColumnFootingModel F01(string id, double c, double fck, double qa, double nSls, params (string Id, double N)[] uls) => new F01ColumnFootingModel
        {
            FootingRef = id, L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6), ColumnCx = Length.Metres(c), ColumnCy = Length.Metres(c),
            Layout = Lay(600, new BarLayer(16, 150), new BarLayer(16, 150)), Fck = Stress.Megapascals(fck), Profile = Profile,
            Combinations = new[] { new FootingCombination(P("SLS", nSls, 1), DesignSituation.SLS, SlsCombinationType.QuasiPermanent) }
                .Concat((uls.Length == 0 ? new[] { ("ULS", nSls * 1.4) } : uls).Select(u => new FootingCombination(P(u.Item1, u.Item2, 1.35), DesignSituation.ULS))).ToArray(),
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = qa, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = qa * 1.6, DesignInterfaceFrictionTanDelta = 0.4 },
            Detailing = Det(), Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" },
        };

        /// <summary>Hand calculation (gross allowable, GT01-SLS): A ≥ N/(q_a − γ_c·h − γ_s·(D − h)).</summary>
        public static double RequiredArea(double n, double qa, double hM) => n / (qa - GammaC * hM - GammaS * (Depth - hM));
        /// <summary>EV-02B corrected: backfill excludes the support footprint, A ≥ (N − γs·(D − h)·A_s)/(q_a − γc·h − γs·(D − h)).</summary>
        public static double RequiredArea(double n, double qa, double hM, double supportAreaM2) => (n - GammaS * (Depth - hM) * supportAreaM2) / (qa - GammaC * hM - GammaS * (Depth - hM));

        public static double Up100(double mm) => Math.Ceiling(mm / 100 - 1e-9) * 100;

        public static SizingCandidate At(FootingModuleModel m, SizingPreferences p, double l, double b, double h, BarLayer x, BarLayer y)
        {
            var lay = Lay(h, x, y);
            return FootingSizer.Evaluate(m.WithGeometry(Length.Millimetres(l), Length.Millimetres(b), Length.Millimetres(h), lay), p, l, b, h, lay,
                Quantities.ConcreteM3(l, b, h), Quantities.SteelKg(lay, Length.Millimetres(l), Length.Millimetres(b)));
        }

        /// <summary>1 when overhang/h > 2.0 (by hand from the geometry; centred supports), otherwise 0: the first ranking criterion (AUD-R1-030).</summary>
        public static int Outside(FootingModuleModel m, SizingCandidate c)
        {
            var s = m.Support();
            return Math.Max(c.LMm - s.Cx.Millimetre, c.BMm - s.Cy.Millimetre) / 2 > 2.0 * c.ThicknessMm + 1e-6 ? 1 : 0;
        }

        public static string[] FailedChecks(SizingCandidate c) => c.Class == CandidateClass.Failed ? c.Reasons.ToArray() : Array.Empty<string>();
    }

    public sealed class B8_SizingTests
    {
        private readonly ITestOutputHelper _out;
        public B8_SizingTests(ITestOutputHelper o) { _out = o; }

        private static readonly BarLayer T16_100 = new BarLayer(16, 100);

        [Fact]
        public void F01_square_sizing_plan_agrees_with_bearing_hand_calculation()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100));
            var p = new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 3600, MaxBMm = 3600, MaxThicknessMm = 1200 };
            var sw = Stopwatch.StartNew();
            var r = FootingSizer.Size(m, p);
            _out.WriteLine($"F01 square: {sw.ElapsedMilliseconds} ms, {r.PipelineEvaluations} evaluations, {r.Best?.Id}");
            Assert.Equal(SizingOutcome.PreliminaryOptimum, r.Outcome);   // test profile is provisional: never a verified optimum
            Assert.True(r.OptimalityEstablished);
            var b = r.Best!;
            Assert.Equal(CandidateClass.PreliminaryScreening, b.Class);
            // EV-02B: A ≥ (1500 − 18·(1.5 − h)·0.25)/(250 − 25h − 18(1.5 − h)) (column 0.5×0.5 deducted from backfill)
            // R1-T8 (P5): the peak pressure is multiplied by 1.07, so 250 becomes 250/1.07 = 233.64 kPa → 2713 → 2800 mm (2700 before)
            double side = B8.Up100(Math.Sqrt(B8.RequiredArea(1500, 250 / 1.07, b.ThicknessMm / 1000, 0.25)) * 1000);
            Assert.Equal(2800, side);
            Assert.Equal(side, b.LMm); Assert.Equal(side, b.BMm);
            Assert.Equal((2800.0, 2800.0), r.InitialPlanFromBearing);   // h = 300: A ≥ 7.312 m² → 2704 → 2800
            var smaller = B8.At(m, p, 2700, 2700, b.ThicknessMm, b.Layout.Bottom.BarsX, b.Layout.Bottom.BarsY);
            Assert.Contains(GeotechnicalChecks.BearingSls, B8.FailedChecks(smaller));
            Assert.Contains(r.Messages, x => x.Contains("preliminary", StringComparison.OrdinalIgnoreCase));
            Assert.True(b.MaxUtilization > 0.9 && b.MaxUtilization <= 1.0);        // unrounded utilization retained
        }

        [Fact]
        public void F02_sizing_width_agrees_with_bearing_hand_calculation()
        {
            var w = new F02WallFootingModel
            {
                FootingRef = "W1", L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6),
                WallLength = Length.Metres(3.0), WallThickness = Length.Metres(0.25),
                Layout = B8.Lay(600, new BarLayer(16, 150), new BarLayer(16, 150)), Fck = Stress.Megapascals(30), Profile = B8.Profile,
                Combinations = new[] { new FootingCombination(B8.P("SLS", 600, 1), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(B8.P("ULS", 840, 1.35), DesignSituation.ULS) },
                Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 },
                Detailing = B8.Det(), Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" },
                WallLocalizedLoading = WallLocalizedLoading.NoneDeclared, WallLocalizedLoadingJustification = "uniform wall load, no openings (test)",
            };
            var p = new SizingPreferences { LockedLMm = 3000, MaxBMm = 3000, MaxThicknessMm = 900 };
            var r = FootingSizer.Size(w, p);
            Assert.Equal(SizingOutcome.PreliminaryOptimum, r.Outcome);
            var b = r.Best!;
            Assert.Equal(3000, b.LMm);
            // EV-02B: B ≥ (600 − 18(1.5 − h)·0.75)/(3.0·(250 − 25h − 18(1.5 − h))) (wall 3.0×0.25 deducted from backfill)
            double req = B8.RequiredArea(600, 250 / 1.07, b.ThicknessMm / 1000, 3.0 * 0.25) / 3.0 * 1000;
            Assert.Equal(B8.Up100(req), b.BMm);
            Assert.Contains(GeotechnicalChecks.BearingSls, B8.FailedChecks(B8.At(w, p, 3000, b.BMm - 100, b.ThicknessMm, b.Layout.Bottom.BarsX, b.Layout.Bottom.BarsY)));
            Assert.Equal(CheckStatus.NotApplicable, b.Result!.Summary.Rows.Single(x => x.CheckId == ConcentricPunching.CheckId).Status);
        }

        [Fact]
        public void Thickness_governed_by_punching()
        {
            var p = new SizingPreferences { Mode = PlanMode.Square, LockedLMm = 3400, LockedBMm = 3400, LockedBarsX = T16_100, LockedBarsY = T16_100, MaxThicknessMm = 1200 };
            foreach (var m in new[] { B8.F01("P1", 0.4, 40, 400, 1500, ("ULS", 2100)), B8.FullYield(B8.F01("P1", 0.4, 40, 400, 1500, ("ULS", 2100))) })
            {
                var r = FootingSizer.Size(m, p);
                // AUD-R1-030 (PO 2026-12-21): the overhang is 1500 mm, so sizing prefers h = 1500/2.0 = 750 mm. The lightest passing thickness is still 500 mm, governed by punching.
                Assert.Equal(750, r.Best!.ThicknessMm);
                var light = B8.At(m, p, 3400, 3400, 500, T16_100, T16_100);
                Assert.Equal(CandidateClass.PreliminaryScreening, light.Class);
                Assert.Equal(ConcentricPunching.CheckId, light.GoverningCheck);
            }
            // Method A (EV-04 C): at h = 450 one-way shear (eligible steel rule) also fails; punching still governs the selected 500 mm.
            var a = B8.FullYield(B8.F01("P1", 0.4, 40, 400, 1500, ("ULS", 2100)));
            Assert.Equal(new[] { OneWayShear.CheckId, ConcentricPunching.CheckId }, B8.FailedChecks(B8.At(a, p, 3400, 3400, 450, T16_100, T16_100)));
            // EV-04C-I01 Method B (default): the bars qualify at their actual stress (B1, B2, RC12 PASS), so only punching fails at 450.
            var b = B8.F01("P1", 0.4, 40, 400, 1500, ("ULS", 2100));
            Assert.Equal(new[] { ConcentricPunching.CheckId }, B8.FailedChecks(B8.At(b, p, 3400, 3400, 450, T16_100, T16_100)));
        }

        [Fact]
        public void Thickness_governed_by_one_way_shear()
        {
            var p = new SizingPreferences { Mode = PlanMode.Square, LockedLMm = 3000, LockedBMm = 3000, LockedBarsX = T16_100, LockedBarsY = T16_100, MaxThicknessMm = 1200 };
            // Method A (EV-04 C): bars extending less than l_bd(f_yd) + d beyond the d-section are not counted (CES 149 Figure 6.3), so the
            // v_min branch governs and h rises from 500 (historical, all provided steel counted) to 550 mm.
            var a = B8.FullYield(B8.F01("S1", 0.6, 1500, ("ULS", 2100)));
            var ra = FootingSizer.Size(a, p);
            Assert.Equal(600, ra.Best!.ThicknessMm);              // AUD-R1-030: overhang 1200 mm / 2.0; the lightest passing thickness stays 550 mm
            var la = B8.At(a, p, 3000, 3000, 550, T16_100, T16_100);
            Assert.Equal(CandidateClass.PreliminaryScreening, la.Class);
            Assert.Equal(OneWayShear.CheckId, la.GoverningCheck);
            Assert.Equal(new[] { OneWayShear.CheckId }, B8.FailedChecks(B8.At(a, p, 3000, 3000, 500, T16_100, T16_100)));
            // EV-04C-I01 Method B (default): at h = 500 the bars meet B1/B2 at their actual stress and RC12 passes, so 500 mm is adequate
            // (EV-04C-R01 fixture F01-S550: h_req A 550 / B 500); one-way shear still governs and h = 450 fails it.
            var b = B8.F01("S1", 0.6, 1500, ("ULS", 2100));
            var rb = FootingSizer.Size(b, p);
            Assert.Equal(600, rb.Best!.ThicknessMm);
            var lb = B8.At(b, p, 3000, 3000, 500, T16_100, T16_100);
            Assert.Equal(CandidateClass.PreliminaryScreening, lb.Class);
            Assert.Equal(OneWayShear.CheckId, lb.GoverningCheck);
            Assert.Contains(OneWayShear.CheckId, B8.FailedChecks(B8.At(b, p, 3000, 3000, 450, T16_100, T16_100)));
        }

        [Fact]
        public void Reinforcement_governed_by_flexure_hand_calculation()
        {
            var m = B8.F01("R1", 0.6, 1000, ("ULS", 2100));
            m.Detailing.CrackWidthLimitMm = 0.4;
            var p = new SizingPreferences
            {
                Mode = PlanMode.Square, LockedLMm = 3400, LockedBMm = 3400, LockedThicknessMm = 700,
                BarDiameters = new double[] { 12, 16 }, SpacingsMm = new double[] { 100, 125, 150, 175, 200, 225, 250 },
            };
            var r = FootingSizer.Size(m, p);
            var b = r.Best!;
            Assert.Equal("L3400-B3400-h700-X16@200-Y16@200", b.Id);
            Assert.Equal(Flexure.CheckId, b.GoverningCheck);
            // EV-02B: m_Ed = ((2100 − 1.35·18·(1.5 − 0.7)·0.6²)/3.4²)·1.4²/2 = 177.434 kN·m/m (historical full-plan backfill basis: 178.03);
            // A_s,min = 0.26·f_ctm/f_yk·b·d = 0.26·2.9/500·1000·632 = 953.1 mm²/m (R1-T10: tabulated f_ctm)
            var face = b.Result![Flexure.CheckId]!.Details.First(d => d.LoadCaseId == "ULS" && d.Location.StartsWith("X+"));
            B5.Near((2100 - 1.35 * 18 * (1.5 - 0.7) * 0.36) / (3.4 * 3.4) * 1.4 * 1.4 / 2, face.Value("m_Ed"), 1e-3);
            B5.Near(0.26 * 2.9 / 500 * 1000 * 632, face.Value("A_s,min"), 0.5);
            Assert.True(face.Value("A_s,prov") >= face.Value("A_s,min"));
            var lighter = B8.At(m, p, 3400, 3400, 700, new BarLayer(16, 225), new BarLayer(16, 200));
            Assert.Contains(Flexure.CheckId, B8.FailedChecks(lighter));
        }

        [Fact]
        public void Exhaustive_oracle_agrees_on_a_small_domain()
        {
            var m = B8.F01("O1", 0.5, 1500, ("ULS", 2100));
            var p = new SizingPreferences
            {
                Mode = PlanMode.Square, MinLMm = 2500, MinBMm = 2500, MaxLMm = 3000, MaxBMm = 3000, MinThicknessMm = 450, MaxThicknessMm = 600,
                BarDiameters = new double[] { 12, 16 }, SpacingsMm = new double[] { 100, 150, 200 },
            };
            var r = FootingSizer.Size(m, p);
            SizingCandidate? oracle = null; int n = 0;
            foreach (var L in new[] { 2500.0, 2600, 2700, 2800, 2900, 3000 })
                foreach (var h in new[] { 450.0, 500, 550, 600 })
                    foreach (var dx in p.BarDiameters) foreach (var sx in p.SpacingsMm)
                        foreach (var dy in p.BarDiameters) foreach (var sy in p.SpacingsMm)
                        {
                            var c = B8.At(m, p, L, L, h, new BarLayer(dx, sx), new BarLayer(dy, sy)); n++;
                            if (c.Class != CandidateClass.PreliminaryScreening && c.Class != CandidateClass.VerifiedFeasible) continue;
                            if (oracle == null || (B8.Outside(m, c), Quantities.Key(p, c.ConcreteM3, c.SteelKg)).CompareTo((B8.Outside(m, oracle), Quantities.Key(p, oracle.ConcreteM3, oracle.SteelKg))) < 0) oracle = c;
                        }
            Assert.NotNull(oracle);
            B5.Near(oracle!.ConcreteM3, r.Best!.ConcreteM3, 1e-9);
            B5.Near(oracle.SteelKg, r.Best.SteelKg, 1e-9);
            Assert.True(r.PipelineEvaluations < n);   // proven pruning, same optimum
            _out.WriteLine($"oracle {oracle.Id} ({n} evaluations); search {r.Best.Id} ({r.PipelineEvaluations} evaluations)");
        }

        [Fact]
        public void Larger_thickness_does_not_always_improve_every_check()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100));
            var p = new SizingPreferences();
            Assert.Equal(CandidateClass.PreliminaryScreening, B8.At(m, p, 2800, 2800, 600, T16_100, T16_100).Class);   // EV-04 C: 500 now fails RC04; 2800 since R1-T8 (2700 fails GT01 with p × 1.07)
            var thick = B8.At(m, p, 2800, 2800, 700, T16_100, T16_100);
            Assert.Equal(CandidateClass.PreliminaryScreening, thick.Class);   // R1-T2 (P1): the 2d perimeter reaches the free edge; was BLOCKED, now evaluated
            // a thicker slab needs more minimum reinforcement: the same T12@150 bars pass RC13 at 500 mm and fail at 800 mm
            CheckStatus Min(double h) => B8.At(m, p, 2700, 2700, h, new BarLayer(12, 150), new BarLayer(12, 150)).Summary!.Rows.Single(x => x.CheckId == Detailing.LimitsCheckId).ComputedStatus;
            Assert.NotEqual(CheckStatus.Fail, Min(500));
            Assert.Equal(CheckStatus.Fail, Min(800));
        }

        [Fact]
        public void Locked_geometry_is_respected_and_conflicts_reported()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100));
            // EV-04 C: 3200 × 2400 has no R1-feasible thickness any more (RC04 fails up to 600, the 2d perimeter reaches the edge from 650)
            var r = FootingSizer.Size(m, new SizingPreferences { LockedLMm = 3200, LockedBMm = 2800, MaxThicknessMm = 900 });
            Assert.Equal(3200, r.Best!.LMm); Assert.Equal(2800, r.Best.BMm);
            var bad = FootingSizer.Size(m, new SizingPreferences { LockedLMm = 600, MaxThicknessMm = 900 });
            Assert.Equal(SizingOutcome.InvalidPreferences, bad.Outcome);
            Assert.Contains(bad.Messages, x => x.Contains("Locked L"));
        }

        [Fact]
        public void No_feasible_candidate_within_the_domain()
        {
            var r = FootingSizer.Size(B8.F01("F1", 0.5, 1500, ("ULS", 2100)), new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 2500, MaxBMm = 2500, MaxThicknessMm = 900 });
            Assert.Equal(SizingOutcome.NoFeasibleSolution, r.Outcome);
            Assert.Null(r.Best);
            Assert.Null(r.InitialPlanFromBearing);
        }

        [Fact]
        public void Budget_expiry_is_reported_honestly()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100));
            var none = FootingSizer.Size(m, new SizingPreferences { Mode = PlanMode.Square, MaxEvaluations = 2 });
            Assert.Equal(SizingOutcome.SearchIncomplete, none.Outcome);          // not "no feasible solution"
            Assert.Null(none.Best);
            // independent mode, full 6 m domain, small budget: square warm start gives a feasible incumbent; optimality not established
            // AUD-R1-030: the inside domain (overhang/h ≤ 2.0) is small, so 500 evaluations now finish the search; one evaluation less does not
            var full = FootingSizer.Size(m, new SizingPreferences { MaxEvaluations = 500 });
            Assert.True(full.OptimalityEstablished);
            var warm = FootingSizer.Size(m, new SizingPreferences { MaxEvaluations = full.PipelineEvaluations - 1 });
            Assert.Equal(SizingOutcome.PreliminaryOptimum, warm.Outcome);
            Assert.False(warm.OptimalityEstablished);
            // AUD-R1-030: h 600 (overhang 1200 mm / 2.0); before, the lighter 2800 x 2800 x 500 (Method A 550) outside the limit
            Assert.Equal(0, B8.Outside(m, warm.Best!));
            Assert.Equal("L2600-B2900-h600-X16@150-Y16@100", warm.Best!.Id);
            var fy = B8.FullYield(B8.F01("F1", 0.5, 1500, ("ULS", 2100)));
            var warmA = FootingSizer.Size(fy, new SizingPreferences { MaxEvaluations = 500 });
            Assert.Equal(0, B8.Outside(fy, warmA.Best!)); Assert.Equal(600, warmA.Best!.ThicknessMm);
            Assert.Contains(warm.Messages, x => x.Contains("optimality not established"));
        }

        [Fact]
        public void Balanced_objective_needs_an_explicit_coefficient()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100));
            Assert.Equal(SizingOutcome.InvalidPreferences, FootingSizer.Size(m, new SizingPreferences { Objective = SizingObjective.Balanced }).Outcome);
            Assert.Equal(SizingOutcome.InvalidPreferences, FootingSizer.Size(m, new SizingPreferences { Objective = SizingObjective.MinimumSteel }).Outcome);
            var bal = FootingSizer.Size(m, new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 3200, MaxBMm = 3200, MaxThicknessMm = 800, Objective = SizingObjective.Balanced, BalanceKgPerM3 = 60 });
            B5.Near(bal.Best!.SteelKg + 60 * bal.Best.ConcreteM3, bal.Best.ObjectiveValue, 1e-9);
        }

        [Fact]
        public void Seed_profile_gives_blocked_outcome_not_an_optimum()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100)); m.Profile = B3.Seed;
            var r = FootingSizer.Size(m, new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 3000, MaxBMm = 3000, MaxThicknessMm = 700 });
            Assert.Equal(SizingOutcome.Blocked, r.Outcome);
            Assert.Null(r.Best);
        }

        [Fact]
        public void Incomplete_import_is_never_a_verified_optimum()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100)); m.ImportComplete = false; m.ImportFindings = new[] { "Blocked [ENV]: not concurrent" };
            var r = FootingSizer.Size(m, new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 3000, MaxBMm = 3000, MaxThicknessMm = 700 });
            Assert.NotEqual(SizingOutcome.VerifiedOptimum, r.Outcome);
            Assert.True(r.Best == null || r.Best.Class != CandidateClass.VerifiedFeasible);
        }

        [Fact]
        public void Sizing_is_deterministic()
        {
            var p = new SizingPreferences { MaxLMm = 3000, MaxBMm = 3000, MaxThicknessMm = 700 };
            var a = FootingSizer.Size(B8.F01("F1", 0.5, 1500, ("ULS", 2100)), p);
            var b = FootingSizer.Size(B8.F01("F1", 0.5, 1500, ("ULS", 2100)), p);
            Assert.Equal(a.Best!.Id, b.Best!.Id);
            Assert.Equal(a.PipelineEvaluations, b.PipelineEvaluations);
            Assert.Equal(a.Counts.OrderBy(k => k.Key), b.Counts.OrderBy(k => k.Key));
            Assert.Equal(a.Best.MaxUtilization, b.Best.MaxUtilization);
            _out.WriteLine($"independent mode: {a.PipelineEvaluations} evaluations, {a.Best.Id}");
        }
    }

    public sealed class B8_GroupingTests
    {
        private readonly ITestOutputHelper _out;
        public B8_GroupingTests(ITestOutputHelper o) { _out = o; }

        private static SizingPreferences Pref(double maxL = 3200) => new SizingPreferences { Mode = PlanMode.Square, MaxLMm = maxL, MaxBMm = maxL, MaxThicknessMm = 800 };

        private static GroupingMember Member(F01ColumnFootingModel m, SizingPreferences? p = null)
        {
            p ??= Pref();
            return new GroupingMember(m, p, FootingSizer.Size(m, p));
        }

        [Fact]
        public void Group_with_different_governing_combinations_is_reverified_per_member()
        {
            var a = Member(B8.F01("A", 0.5, 1500, ("ULS1", 2000), ("ULS2", 1900)));
            var b = Member(B8.F01("B", 0.5, 1400, ("ULS1", 1900), ("ULS2", 2150)));
            var sw = Stopwatch.StartNew();
            var g = FootingGrouper.Group(new[] { a, b }, new GroupingPreferences());
            _out.WriteLine($"grouping 2 members: {sw.ElapsedMilliseconds} ms");
            var grp = Assert.Single(g.Groups);
            Assert.Equal(GroupStatus.Accepted, grp.Status);
            Assert.Equal(new[] { "A", "B" }, grp.MemberRefs);
            Assert.All(grp.Quantities, q => Assert.NotEqual(CandidateClass.Failed, q.GroupedClass));
            Assert.All(grp.Quantities, q => Assert.NotEqual(CandidateClass.Blocked, q.GroupedClass));
            var sls = grp.Governing.Single(x => x.CheckId == GeotechnicalChecks.BearingSls);
            var shear = grp.Governing.Single(x => x.CheckId == OneWayShear.CheckId);
            Assert.Equal(("A", "SLS"), (sls.MemberRef, sls.LoadCase));
            Assert.Equal(("B", "ULS2"), (shear.MemberRef, shear.LoadCase));
            // common candidate is at least as large as each individual optimum, and the increases are reported separately
            Assert.True(grp.Common!.ConcreteM3 >= Math.Max(a.Individual.Best!.ConcreteM3, b.Individual.Best!.ConcreteM3) - 1e-12);
            Assert.True(grp.ObjectiveIncrease <= 0.10);
            Assert.Contains(grp.Messages, x => x.Contains("Concrete") && x.Contains("steel"));
        }

        [Fact]
        public void Group_rejected_by_material_increase()
        {
            var a = Member(B8.F01("A", 0.5, 1500, ("ULS", 2100)));
            var c = Member(B8.F01("C", 0.5, 900, ("ULS", 1260)));
            var g = FootingGrouper.Group(new[] { a, c }, new GroupingPreferences { ToleranceLMm = 2000, ToleranceBMm = 2000, ToleranceThicknessMm = 500 });
            var grp = Assert.Single(g.Groups);
            Assert.Equal(GroupStatus.RejectedMaterialIncrease, grp.Status);
            Assert.True(grp.ObjectiveIncrease > 0.10);
            Assert.True(grp.ConcreteIncrease > 0.10);
            Assert.Contains(grp.Messages, x => x.Contains("exceeds the preference"));
            // configurable preference: a 50 % allowance accepts the same group
            var g2 = FootingGrouper.Group(new[] { a, c }, new GroupingPreferences { ToleranceLMm = 2000, ToleranceBMm = 2000, ToleranceThicknessMm = 500, MaxMaterialIncrease = 0.5 });
            Assert.Equal(GroupStatus.Accepted, g2.Groups.Single().Status);
        }

        [Fact]
        public void Group_rejected_by_engineering_failure_largest_footing_not_assumed()
        {
            var a = Member(B8.F01("A", 0.5, 1500, ("ULS", 2100)), Pref(3600));
            var d = Member(B8.F01("D", 0.5, 900, ("ULS", 1260)), Pref(2300));   // D's own bounds cap the plan at 2300 mm
            Assert.NotNull(d.Individual.Best);
            var g = FootingGrouper.Group(new[] { a, d }, new GroupingPreferences { ToleranceLMm = 2000, ToleranceBMm = 2000, ToleranceThicknessMm = 500 });
            var grp = Assert.Single(g.Groups);
            Assert.Equal(GroupStatus.RejectedEngineeringFailure, grp.Status);
            Assert.Null(grp.Common);
        }

        [Fact]
        public void Unsupported_and_incomplete_members_are_excluded_with_reasons()
        {
            var a = Member(B8.F01("A", 0.5, 1500, ("ULS", 2100)));
            var seed = B8.F01("S", 0.5, 1500, ("ULS", 2100)); seed.Profile = B3.Seed;
            var s = Member(seed, new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 2800, MaxBMm = 2800, MaxThicknessMm = 600 });
            var inc = B8.F01("I", 0.5, 1500, ("ULS", 2100));
            var i = Member(inc);
            inc.ImportComplete = false;
            var g = FootingGrouper.Group(new[] { a, s, i }, new GroupingPreferences());
            Assert.Contains("Blocked", g.Excluded["S"]);
            Assert.Contains("Incomplete", g.Excluded["I"]);
            Assert.Equal(new[] { "A" }, g.Groups.Single().MemberRefs);
            Assert.Equal(GroupStatus.Single, g.Groups.Single().Status);
        }

        [Fact]
        public void Manual_merge_and_split_reoptimize()
        {
            var a = Member(B8.F01("A", 0.5, 1500, ("ULS", 2100)));
            var b = Member(B8.F01("B", 0.5, 1450, ("ULS", 2030)));
            var c = Member(B8.F01("C", 0.5, 900, ("ULS", 1260)));
            var g = FootingGrouper.Group(new[] { a, b, c }, new GroupingPreferences());
            Assert.Equal(2, g.Groups.Count);
            var ab = g.Groups.Single(x => x.MemberRefs.Contains("A"));
            var cg = g.Groups.Single(x => x.MemberRefs.Contains("C"));
            Assert.Equal(new[] { "A", "B" }, ab.MemberRefs);
            var merged = FootingGrouper.Merge(g, ab.Id, cg.Id);
            var m = Assert.Single(merged.Groups);
            Assert.Equal(GroupStatus.RejectedMaterialIncrease, m.Status);
            var split = FootingGrouper.Split(merged, m.Id, new[] { "C" });
            Assert.Equal(2, split.Groups.Count);
            Assert.Equal(GroupStatus.Accepted, split.Groups.Single(x => x.MemberRefs.Contains("A")).Status);
            Assert.Equal(GroupStatus.Single, split.Groups.Single(x => x.MemberRefs.Contains("C")).Status);
            Assert.Throws<ArgumentException>(() => FootingGrouper.Split(split, split.Groups[0].Id, split.Groups[0].MemberRefs));
        }

        [Fact]
        public void Grouping_is_deterministic()
        {
            var ms = new[] { Member(B8.F01("A", 0.5, 1500, ("ULS", 2100))), Member(B8.F01("B", 0.5, 1450, ("ULS", 2030))) };
            var x = FootingGrouper.Group(ms, new GroupingPreferences());
            var y = FootingGrouper.Group(Enumerable.Reverse(ms).ToArray(), new GroupingPreferences());   // CI-3: explicit LINQ Reverse (C# 14 binds ms.Reverse() to the in-place span overload)
            Assert.Equal(x.Groups.Select(g => g.Id + ":" + string.Join(",", g.MemberRefs) + ":" + g.Common?.Id), y.Groups.Select(g => g.Id + ":" + string.Join(",", g.MemberRefs) + ":" + g.Common?.Id));
        }
    }

    public sealed class B8_CoordinationTests
    {
        private static F01ColumnFootingModel At(string id, double l, double b, double x0 = 0)
        {
            var m = B8.F01(id, 0.5, 1500, ("ULS", 2100));
            var r = (F01ColumnFootingModel)m.WithGeometry(Length.Millimetres(l), Length.Millimetres(b), Length.Millimetres(600), B8.Lay(600, new BarLayer(16, 150), new BarLayer(16, 150)));
            r.ColumnX0 = Length.Millimetres(x0);
            return r;
        }

        [Fact]
        public void Overlapping_foundations_are_reported_not_converted()
        {
            var issues = PlanCoordinator.Check(new[]
            {
                new CoordinationItem(At("F1", 2700, 2700), new PlanPlacement(0, 0)),
                new CoordinationItem(At("F2", 2700, 2700), new PlanPlacement(2.5, 0)),
                new CoordinationItem(At("F3", 2700, 2700), new PlanPlacement(0, 3.0)),
                new CoordinationItem(At("F4", 2700, 2700), new PlanPlacement(2.5 + 2.7 + 0.3, 2.7 + 0.4)),   // corner-to-corner √(0.3² + 0.4²) = 500 mm
            }, minClearanceMm: 500);
            var ov = Assert.Single(issues, i => i.Kind == CoordinationIssueKind.Overlap);
            Assert.Equal(new[] { "F1", "F2" }, ov.FootingRefs);
            Assert.Contains("200 mm", ov.Message);                      // 2.7 − 2.5 = 0.2 m
            Assert.Contains("Not converted automatically", ov.Message);
            var cl = issues.Where(i => i.Kind == CoordinationIssueKind.ClearanceBelowMinimum).Select(i => string.Join("-", i.FootingRefs)).ToArray();
            Assert.Equal(new[] { "F1-F3", "F2-F3" }, cl);                // 300 mm < 500 mm; F2–F4 at exactly 500 mm (Euclidean corner distance) passes
            Assert.DoesNotContain(issues, i => i.FootingRefs.Contains("F4"));
        }

        [Fact]
        public void Rotated_footings_use_oriented_rectangles()
        {
            // 2 × 2 m squares; F2 rotated 45°, centre 2.3 m away: half-diagonal 1.414 + half-side 1.0 = 2.414 > 2.3 → overlap 114 mm
            var a = new CoordinationItem(At("F1", 2000, 2000), new PlanPlacement(0, 0));
            var b = new CoordinationItem(At("F2", 2000, 2000), new PlanPlacement(2.3, 0, Math.PI / 4));
            var ov = Assert.Single(PlanCoordinator.Check(new[] { a, b }), i => i.Kind == CoordinationIssueKind.Overlap);
            Assert.Contains("114 mm", ov.Message);
            var c = new CoordinationItem(At("F2", 2000, 2000), new PlanPlacement(2.5, 0, Math.PI / 4));
            Assert.DoesNotContain(PlanCoordinator.Check(new[] { a, c }), i => i.Kind == CoordinationIssueKind.Overlap);
        }

        [Fact]
        public void Support_position_projection_lock_and_constructibility_conflicts()
        {
            var pref = new SizingPreferences { MinProjectionMm = 300, LockedLMm = 2700 };
            var issues = PlanCoordinator.Check(new[]
            {
                new CoordinationItem(At("E1", 2000, 2000, x0: 600), new PlanPlacement(0, 0), pref),   // projection X: 1000 − 850 = 150 mm
                new CoordinationItem(At("E2", 2000, 2000, x0: 900), new PlanPlacement(10, 0)),        // column edge 1150 > 1000
                new CoordinationItem(At("E3", 2000, 2000), null),
            });
            Assert.Contains(issues, i => i.Kind == CoordinationIssueKind.ProjectionBelowMinimum && i.FootingRefs[0] == "E1" && i.Message.Contains("150 mm"));
            Assert.Contains(issues, i => i.Kind == CoordinationIssueKind.LockedDimensionConflict && i.FootingRefs[0] == "E1");
            Assert.Contains(issues, i => i.Kind == CoordinationIssueKind.SupportOutsideFooting && i.FootingRefs[0] == "E2");
            Assert.Contains(issues, i => i.Kind == CoordinationIssueKind.MissingPlacement && i.FootingRefs[0] == "E3");
            var tiny = At("T1", 2000, 2000); tiny.Layout = B8.Lay(600, new BarLayer(16, 2500), new BarLayer(16, 2500));
            Assert.Contains(PlanCoordinator.Check(new[] { new CoordinationItem(tiny, new PlanPlacement(0, 0)) }), i => i.Kind == CoordinationIssueKind.NotConstructible);
        }
    }
}
