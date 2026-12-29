using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Engineering.Concrete;
using Xunit;
using Xunit.Abstractions;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1-T3e (AUD-R1-005 remainder, PO decision 2026-12-29 19:35 (c)): KSD's own stabilising factors in EQU overturning and UPL uplift,
    /// γ_G,stb = 0.9 (P45) on the stabilising permanent actions it adds and γ_Q,stb = 0 (P46) on the stabilising surcharge, whatever the
    /// combination declares (a lower declared factor is kept). The structural action is taken as the combination gives it; the destabilising
    /// side is unchanged. TEST-ONLY values until the CES wording is confirmed.
    /// </summary>
    public sealed class R1T3e_StabilisingFactorTests
    {
        private readonly ITestOutputHelper _out;
        public R1T3e_StabilisingFactorTests(ITestOutputHelper output) { _out = output; }

        private static GeotechnicalInput Stb() => B4.Stb();

        // ------------------------------------------------------------------ the auditor's 288-footing set
        /// <summary>
        /// The EQU part of the auditor's probe-gt (audit/r1/probe-gt/Program.cs, seed 20261229, 600 random footings), generated with the
        /// same random sequence. Before T3e the engine took the combination's factors on the stabilising weight and surcharge; the probe
        /// measured that 288 footings had γ_G = 1.35 or a factored surcharge there, and that with 0.9 / 0 overturning U rises up to 1.86 times,
        /// crossing 1.0 in 5. After T3e the engine must equal the probe's 0.9 / 0 oracle in every edge and every uplift case.
        /// </summary>
        [Fact]
        public void The_auditors_288_footing_set_now_uses_0_9_and_0_on_the_stabilising_side()
        {
            var rnd = new Random(20261229);
            double R() => 2 * rnd.NextDouble() - 1;
            T Pick<T>(params T[] a) => a[rnd.Next(a.Length)];
            int high = 0, sur = 0, flip = 0, edges = 0, upl = 0; double maxRel = 0, worstDiff = 0;
            for (int i = 0; i < 600; i++)
            {
                double cx = Pick(.3, .5), cy = Pick(.4, .6), L = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), B = Math.Round(L * (.7 + .6 * rnd.NextDouble()), 2), h = Pick(.4, .5, .7),
                    Df = h + Pick(.6, .9, 1.5), F = L * B, Ab = F - cx * cy, q = i % 2 == 0 ? 0 : Pick(5.0, 10, 20), g = Pick(1.0, 1.35), gs = Pick(1.0, 1.5), N = Math.Round(F * (80 + 200 * rnd.NextDouble()));
                double? dw = i % 3 == 0 ? null : Math.Round(Df * rnd.NextDouble(), 2);
                double hw = dw == null ? 0 : Df - dw.Value, u = 9.81 * hw, hb = Df - h, below = Math.Max(0, hw - h), bf = 18 * (hb - below) + 20 * below;
                double? inf = i % 5 == 0 ? Pick(.9, 1.0) : null;
                double hx = N * .08 * R(), hy = N * .08 * R(), mx = N * B * .12 * R(), my = N * L * .12 * R(), ge = Pick(.9, 1.0, 1.35), gqe = Pick(0.0, 1.5),
                    Ne = i % 4 == 0 ? -Math.Round(F * 60 * rnd.NextDouble()) : N * .3;
                if (i % 3 == 1) Pick(10.0, 20, 60);   // the probe draws the undrained adhesion here; keep the sequence
                _ = g; _ = gs; _ = inf;

                var input = new FoundationLoadInput
                {
                    LoadCaseId = "EQU1", L = Length.Metres(L), B = Length.Metres(B), Thickness = Length.Metres(h), FoundingDepth = Length.Metres(Df), ConcreteUnitWeight = 25,
                    ConcreteUnitWeightSource = "audit", BackfillUnitWeight = 18, BackfillSaturatedUnitWeight = 20, WaterTableDepth = dw is double w ? Length.Metres(w) : null, WaterUnitWeight = 9.81,
                    Surcharge = q, StructuralAction = new PointAction(new Point3(0, 0, h), new ForceVector(hx, hy, -Ne), new MomentVector(mx, my, 0), "S"),
                    PermanentFactor = ge, SurchargeFactor = gqe, UpliftFactor = 1.1, StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false,
                    StructuralActionIncludesSurcharge = false, NetBasis = NetPressureBasis.ComputedOriginalEffectiveOverburden, OriginalSoilUnitWeight = 17, OriginalSoilSaturatedUnitWeight = 19.5,
                    Stem = new StemFootprint(Length.Metres(cx), Length.Metres(cy), Length.Metres(0), Length.Metres(0)),   // the pipeline's support footprint (column at the centroid)
                };
                var l = FoundationLoadAccounting.Evaluate(input);
                var geo = GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(l, DesignSituation.EQU) }, Stb());

                double W = 25 * h * F + bf * Ab, down = ge * W + gqe * q * Ab, stbNew = Math.Min(ge, .9) * W, up = 1.1 * u * F, Mx = mx - h * hy, My = my + h * hx;
                double worstOld = 0, worstNew = 0;
                foreach (var (loc, half, mo) in new[] { ("edge x = +L/2", L / 2, My), ("edge x = \u2212L/2", L / 2, -My), ("edge y = +B/2", B / 2, -Mx), ("edge y = \u2212B/2", B / 2, Mx) })
                {
                    double ds = up * half + Math.Max(0, -Ne) * half + Math.Max(0, mo);
                    double E(double dn) => dn * half + Math.Max(0, Ne) * half + Math.Max(0, -mo);
                    double oldU = ds / E(down), newU = ds / E(stbNew);
                    var rec = geo[GeotechnicalChecks.Overturning]!.Details.Single(d => d.Location.Contains(loc));
                    double eng = rec.Result.Utilization!.Value.Value;
                    double z = Math.Abs(eng - newU) / Math.Max(newU, 1e-6);
                    worstDiff = Math.Max(worstDiff, z);
                    if (z <= 1e-8) edges++;
                    worstOld = Math.Max(worstOld, oldU); worstNew = Math.Max(worstNew, newU);
                }
                double uplNew = (up + Math.Max(0, -Ne)) / (stbNew + Math.Max(0, Ne));
                double uplEng = geo[GeotechnicalChecks.Uplift]!.Governing.Result.Utilization!.Value.Value;
                if (Math.Abs(uplEng - uplNew) / Math.Max(uplNew, 1e-6) <= 1e-8) upl++;
                if (ge > 1 || (gqe > 0 && q > 0))
                {
                    high++; if (ge <= 1) sur++;
                    maxRel = Math.Max(maxRel, worstNew / worstOld);
                    if (worstOld <= 1 && worstNew > 1) flip++;
                }
            }
            _out.WriteLine($"edges {edges}/2400, UPL {upl}/600, worst relative difference {worstDiff:0.0E+0}; set {high} ({sur} by surcharge only); max ratio {maxRel:0.0000}; crossing 1.0: {flip}");
            Assert.Equal(2400, edges);
            Assert.Equal(600, upl);
            Assert.Equal(288, high);                        // the auditor's set
            Assert.Equal(93, sur);
            Assert.Equal(1.86, Math.Round(maxRel, 2));      // "U up to about 1.86× the old value"
            Assert.Equal(5, flip);                          // "with 5 cases crossing 1.0"
        }

        // ------------------------------------------------------------------ the rule, part by part
        private static FoundationLoadInput Pad(double gG, double gQ, double N, bool weightInAction = false, double? dw = null) =>
            new FoundationLoadInput
            {
                LoadCaseId = "EQU-T3e", L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.5), FoundingDepth = Length.Metres(1.5),
                ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "test", BackfillUnitWeight = 18, BackfillSaturatedUnitWeight = 20, Surcharge = 10,
                WaterTableDepth = dw is double w ? Length.Metres(w) : null, WaterUnitWeight = 9.81,
                StructuralAction = new PointAction(Point3.Origin, new ForceVector(0, 0, -N), new MomentVector(0, 400, 0), "column"),
                PermanentFactor = gG, SurchargeFactor = gQ, UpliftFactor = 1.1,
                StructuralActionIncludesFoundationWeight = weightInAction, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false,
            };

        [Fact]
        public void Stabilising_weight_takes_0_9_surcharge_0_and_the_structural_action_and_water_are_unchanged()
        {
            // 3 × 3 × 0.5 slab 112.5 kN, backfill 18·1.0·9 = 162 kN, surcharge 10·9 = 90 kN, water 9.81·0.5·9 = 44.145 kN (× 1.1)
            var l = FoundationLoadAccounting.Evaluate(Pad(1.35, 1.5, 300, dw: 1.0));
            var up = GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(l, DesignSituation.EQU) }, Stb())[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(300 + 0.9 * 112.5 + 0.9 * 162 + 0 * 90, up.Value("G_stb+R_d"), 9);   // backfill 18·1.0·9 (water table at the slab top)
            Assert.Equal(1.1 * 9.81 * 0.5 * 9, up.Value("V_dst"), 9);                          // destabilising side unchanged
            Assert.Equal(0.9, up.Value("gamma_G,stb"), 12);
            Assert.Equal(0.0, up.Value("gamma_Q,stb"), 12);
            Assert.Contains(up.Trace, t => t.Symbol == "V[Structural action (vertical)]" && t.Expression.Contains("as the combination gives it"));
            Assert.Contains(up.Trace, t => t.Symbol == "V[Foundation concrete self-weight]" && t.Expression.Contains("× 0.9 (min(combination factor 1.35, γ_G,stb))"));
            Assert.Contains(up.Trace, t => t.Symbol == "V[Surcharge on backfill]" && t.Expression.Contains("× 0 (min(combination factor 1.5, γ_Q,stb))"));
            Assert.Contains(up.Trace, t => t.Symbol == "V[Water uplift on base]" && t.Expression.Contains("destabilising side unchanged"));

            var eq = GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(l, DesignSituation.EQU) }, Stb())[GeotechnicalChecks.Overturning]!;
            var px = eq.Details.Single(d => d.Location.Contains("edge x = +L/2"));
            double stb = (300 + 0.9 * 112.5 + 0.9 * 162) * 1.5, dst = 1.1 * 9.81 * 0.5 * 9 * 1.5 + 400;
            Assert.Equal(stb, px.Value("E_stb"), 9);
            Assert.Equal(dst, px.Value("E_dst"), 9);
            Assert.Equal(dst / stb, px.Result.Utilization!.Value.Value, 12);
        }

        [Fact]
        public void Weight_already_in_the_structural_action_is_taken_as_the_combination_gives_it()
        {
            var l = FoundationLoadAccounting.Evaluate(Pad(1.35, 0, 1000, weightInAction: true));
            var up = GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(l, DesignSituation.EQU) }, Stb())[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(1000 + 0.9 * 162, up.Value("G_stb+R_d"), 9);   // slab inside the action (not added again); backfill × 0.9
        }

        [Fact]
        public void A_lower_declared_factor_is_kept_and_without_factors_EQU_and_UPL_are_blocked()
        {
            var l = FoundationLoadAccounting.Evaluate(Pad(0.8, 0, 300));
            var up = GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(l, DesignSituation.EQU) }, Stb())[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(300 + 0.8 * (112.5 + 162), up.Value("G_stb+R_d"), 9);
            foreach (var gi in new[] { new GeotechnicalInput(), new GeotechnicalInput { StabilisingPermanentFactor = 0.9 },
                                       new GeotechnicalInput { StabilisingPermanentFactor = double.NaN, StabilisingVariableFactor = 0 },
                                       new GeotechnicalInput { StabilisingPermanentFactor = -0.1, StabilisingVariableFactor = 0 } })
            {
                var r = GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(l, DesignSituation.EQU) }, gi);
                Assert.All(r[GeotechnicalChecks.Overturning]!.Details.Concat(r[GeotechnicalChecks.Uplift]!.Details), d =>
                {
                    Assert.Equal(CheckStatus.Blocked, d.Result.Status);
                    Assert.Contains("P45", d.Result.Reason);
                });
            }
        }

        // ------------------------------------------------------------------ GT02 sliding unchanged (decision P7)
        [Fact]
        public void Sliding_is_unchanged_by_the_stabilising_factors()
        {
            foreach (var inf in new double?[] { null, 0.9, 1.0 })
            {
                var i = Pad(1.35, 1.5, 1500); i.LoadCaseId = "ULS"; i.FavourablePermanentFactor = inf;
                i.StructuralAction = new PointAction(Point3.Origin, new ForceVector(250, 100, -1500), new MomentVector(0, 0, 0), "column");
                var l = FoundationLoadAccounting.Evaluate(i);
                CalculationRecord Slide(GeotechnicalInput g) => GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(l, DesignSituation.ULS) }, g)[GeotechnicalChecks.Sliding]!.Governing;
                var a = Slide(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.45 });
                var b = Slide(Stb(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.45 }));
                var c = Slide(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.45, StabilisingPermanentFactor = 0.5, StabilisingVariableFactor = 0.7 });
                foreach (var x in new[] { b, c })
                {
                    Assert.Equal(a.Result.Status, x.Result.Status);
                    Assert.Equal(a.Result.Utilization!.Value.Value, x.Result.Utilization!.Value.Value);
                    Assert.Equal(a.Trace.Select(t => (t.Symbol, t.Value)), x.Trace.Select(t => (t.Symbol, t.Value)));
                }
            }
        }

        private static GeotechnicalInput Stb(GeotechnicalInput g) => B4.Stb(g);

        // ------------------------------------------------------------------ profile parameters P45, P46 and the pipeline
        [Fact]
        public void P45_and_P46_are_pending_with_candidates_and_the_pipeline_takes_them_from_the_profile()
        {
            var seed = EthEc2015.Seed();
            Assert.Equal("0.2.3-draft", seed.Version);
            var p45 = seed.Get("P45"); var p46 = seed.Get("P46");
            Assert.Equal(SourceType.PendingVerification, p45.SourceType); Assert.Null(p45.Value); Assert.Equal(new[] { 0.9 }, p45.CandidateValues);
            Assert.Equal(SourceType.PendingVerification, p46.SourceType); Assert.Null(p46.Value); Assert.Equal(new[] { 0.0 }, p46.CandidateValues);
            Assert.True(CheckDefinitionRegistry.Controlled.TryGet(GeotechnicalChecks.Overturning, out var d1));
            Assert.Equal(new[] { "P45", "P46" }, d1.RequiredParameterIds);
            Assert.True(CheckDefinitionRegistry.Controlled.TryGet(GeotechnicalChecks.Uplift, out var d2));
            Assert.Equal(new[] { "P45", "P46" }, d2.RequiredParameterIds);

            var gi = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, DesignInterfaceFrictionTanDelta = 0.3 };
            FootingDesignInput Input(CodeProfile p) => new FootingDesignInput
            {
                FootingRef = "F01-T3e", Type = FoundationType.F01, Support = B3.Col(0.6), Layout = B5.Lay(), Fck = B5.C30, Profile = p, Geotechnical = gi,
                Detailing = B7.Fctk(new DetailingInput { AggregateSizeMm = 20, EffectiveConcreteModulusGPa = 33 }),
                Combinations = new[]
                {
                    new FootingCombination(B5.C04("ULS-1", 2700, 1.35, hx: 150, my: 300), DesignSituation.ULS),
                    new FootingCombination(B5.C04("EQU-1", 1500, 1.35, hx: 150, my: 300), DesignSituation.EQU),
                },
            };
            // TEST-ONLY candidates: the factors are used and shown in the trace
            var t = FootingPipeline.Evaluate(Input(B7.Profile));
            var ov = t[GeotechnicalChecks.Overturning]!.Governing;
            Assert.Equal(0.9, ov.Value("gamma_G,stb"), 12);
            Assert.Equal(0.0, ov.Value("gamma_Q,stb"), 12);
            Assert.Null(gi.StabilisingPermanentFactor);                         // the engineer's input is not changed
            // the seed (production) profile: P45/P46 unresolved, EQU and UPL BLOCKED with the profile's reason
            var s = FootingPipeline.Evaluate(Input(seed));
            foreach (var id in new[] { GeotechnicalChecks.Overturning, GeotechnicalChecks.Uplift })
                Assert.All(s[id]!.Details, d => { Assert.Equal(CheckStatus.Blocked, d.Result.Status); Assert.Contains("P45, P46", d.Result.Reason); });
            // sliding (P7) is identical under both profiles
            var a = t[GeotechnicalChecks.Sliding]!.Governing; var b = s[GeotechnicalChecks.Sliding]!.Governing;
            Assert.Equal(a.Result.Utilization!.Value.Value, b.Result.Utilization!.Value.Value);
        }
    }
}
