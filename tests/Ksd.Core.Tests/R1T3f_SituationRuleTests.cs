using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Domain.CodeProfiles;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1-T3f (PO decision 2026-12-29 20:15): the T3e factors 0.9 / 0 apply only to fundamental (persistent/transient) combinations, KSD's
    /// EQU class. Seismic combinations keep their declared factors, capped at 1.0 on the stabilising side (EN 1990 Table A1.3). A combination
    /// whose situation is not one of KSD's classes is treated as fundamental, and the trace says so. TEST-ONLY; CES wording NOT CONFIRMED.
    /// </summary>
    public sealed class R1T3f_SituationRuleTests
    {
        // 3 × 3 × 0.5 slab 112.5 kN, backfill 18 · 1.0 · 9 = 162 kN, surcharge 10 · 9 = 90 kN; column 300 kN and My 400 kN·m
        private static LoadAccountingResult Loads(double gG, double gQ) => FoundationLoadAccounting.Evaluate(new FoundationLoadInput
        {
            LoadCaseId = "C", L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.5), FoundingDepth = Length.Metres(1.5),
            ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "test", BackfillUnitWeight = 18, Surcharge = 10,
            StructuralAction = new PointAction(Point3.Origin, new ForceVector(0, 0, -300), new MomentVector(0, 400, 0), "column"),
            PermanentFactor = gG, SurchargeFactor = gQ, UpliftFactor = 1.0,
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false,
        });

        private static GeotechnicalResult Run(DesignSituation s, double gG, double gQ, GeotechnicalInput? gi = null) =>
            GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(Loads(gG, gQ), s) }, gi ?? B4.Stb());

        private static double Gstb(GeotechnicalResult r) => r[GeotechnicalChecks.Uplift]!.Governing.Value("G_stb+R_d");
        private static string Situation(CalculationRecord r) => r.Trace.Single(t => t.Symbol == "situation").Expression;

        [Theory]
        [InlineData(1.35, 1.5, 0.9, 0.0)]
        [InlineData(1.0, 0.0, 0.9, 0.0)]
        [InlineData(0.8, 0.0, 0.8, 0.0)]     // never raised above the declared factor (PM ruling 20:10, item 2)
        public void Fundamental_EQU_takes_min_of_declared_and_0_9_or_0(double gG, double gQ, double fG, double fQ)
        {
            var r = Run(DesignSituation.EQU, gG, gQ);
            Assert.Equal(300 + fG * (112.5 + 162) + fQ * 90, Gstb(r), 9);
            var up = r[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(1, up.Value("situation"), 12);
            Assert.StartsWith("fundamental (persistent/transient) EQU combination", Situation(up));
            Assert.Equal(0.9, up.Value("gamma_G,stb"), 12); Assert.Equal(0.0, up.Value("gamma_Q,stb"), 12);
            Assert.All(r[GeotechnicalChecks.Overturning]!.Details, d => Assert.Equal(1, d.Value("situation"), 12));
        }

        [Theory]
        [InlineData(1.35, 1.5, 1.0, 1.0)]    // capped at 1.0
        [InlineData(1.0, 0.3, 1.0, 0.3)]     // declared factors kept
        [InlineData(0.8, 0.0, 0.8, 0.0)]
        public void Seismic_keeps_its_declared_factors_capped_at_1_0_on_the_stabilising_side(double gG, double gQ, double fG, double fQ)
        {
            var r = Run(DesignSituation.Seismic, gG, gQ);
            Assert.Equal(300 + fG * (112.5 + 162) + fQ * 90, Gstb(r), 9);
            var up = r[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(2, up.Value("situation"), 12);
            Assert.StartsWith("seismic combination: declared factors, capped at 1.0", Situation(up));
            Assert.Equal(1.0, up.Value("gamma_G,stb"), 12); Assert.Equal(1.0, up.Value("gamma_Q,stb"), 12);
            Assert.Contains(up.Trace, t => t.Symbol == "V[Foundation concrete self-weight]" && t.Expression.Contains($"min(combination factor {gG:R}, the seismic/accidental cap 1.0)"));
            var px = r[GeotechnicalChecks.Overturning]!.Details.Single(d => d.Location.Contains("edge x = +L/2"));
            Assert.Equal((300 + fG * (112.5 + 162) + fQ * 90) * 1.5, px.Value("E_stb"), 9);
            Assert.Equal(400, px.Value("E_dst"), 9);   // destabilising side unchanged
        }

        [Fact]
        public void Seismic_does_not_need_P45_or_P46_while_EQU_does()
        {
            Assert.Equal(CheckStatus.NotVerified, Run(DesignSituation.Seismic, 1.35, 1.5, new GeotechnicalInput())[GeotechnicalChecks.Uplift]!.Governing.Result.Status);
            var e = Run(DesignSituation.EQU, 1.35, 1.5, new GeotechnicalInput())[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(CheckStatus.Blocked, e.Result.Status);
            Assert.Contains("P45", e.Result.Reason);
        }

        [Fact]
        public void An_unrecognised_situation_is_checked_as_fundamental_and_the_trace_says_so()
        {
            var unknown = (DesignSituation)42;
            var r = Run(unknown, 1.35, 1.5);
            Assert.Equal(300 + 0.9 * (112.5 + 162), Gstb(r), 9);
            var up = r[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(9, up.Value("situation"), 12);
            Assert.Contains("situation not recognised (value 42): treated as fundamental (persistent/transient), the safe direction", Situation(up));
            Assert.Equal(4, r[GeotechnicalChecks.Overturning]!.Details.Count);
            Assert.Equal(CheckStatus.Blocked, Run(unknown, 1.35, 1.5, new GeotechnicalInput())[GeotechnicalChecks.Uplift]!.Governing.Result.Status);   // needs P45/P46 like EQU
        }

        [Theory]
        [InlineData(DesignSituation.SLS)]
        [InlineData(DesignSituation.ULS)]
        public void SLS_and_ULS_combinations_are_not_EQU_UPL_cases(DesignSituation s)
        {
            var r = Run(s, 1.35, 1.5);
            Assert.Null(r[GeotechnicalChecks.Overturning]);
            Assert.Null(r[GeotechnicalChecks.Uplift]);
        }

        [Fact]
        public void The_pipeline_shows_the_situation_and_the_factors_for_each_combination()
        {
            var gi = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, DesignInterfaceFrictionTanDelta = 0.3 };
            var r = FootingPipeline.Evaluate(new FootingDesignInput
            {
                FootingRef = "F01-T3f", Type = FoundationType.F01, Support = B3.Col(0.6), Layout = B5.Lay(), Fck = B5.C30, Profile = B7.Profile, Geotechnical = gi,
                Detailing = B7.Fctk(new DetailingInput { AggregateSizeMm = 20, EffectiveConcreteModulusGPa = 33 }),
                SeismicActionBasis = SeismicActionBasis.CapacityDesignDerived, SeismicActionProvenance = "test",
                Combinations = new[]
                {
                    new FootingCombination(B5.C04("ULS-1", 2700, 1.35, hx: 150, my: 300), DesignSituation.ULS),
                    new FootingCombination(B5.C04("EQU-1", 1500, 1.35, hx: 150, my: 300), DesignSituation.EQU),
                    new FootingCombination(B5.C04("SEIS-1", 1500, 1.35, hx: 150, my: 300), DesignSituation.Seismic),
                },
            });
            var up = r[GeotechnicalChecks.Uplift]!.Details;
            var equ = up.Single(d => d.LoadCaseId == "EQU-1"); var seis = up.Single(d => d.LoadCaseId == "SEIS-1");
            Assert.Equal(1, equ.Value("situation"), 12); Assert.Equal(0.9, equ.Value("gamma_G,stb"), 12);
            Assert.Equal(2, seis.Value("situation"), 12); Assert.Equal(1.0, seis.Value("gamma_G,stb"), 12);
            Assert.True(seis.Value("G_stb+R_d") > equ.Value("G_stb+R_d"));   // 1.0 cap against 0.9 on the same declared 1.35
        }
    }
}
