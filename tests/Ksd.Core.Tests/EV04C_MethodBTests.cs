using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Engineering.Optimization;
using Ksd.Domain.CodeProfiles;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// EV-04C-I01 RC04 Method B (actual-stress eligibility, controlled candidate). Expected values are the unrounded output of the
    /// independent oracle evidence/ev-04c-i01/rc04_method_b_regression.py (no engine call); relative tolerance 1e-9 (FD-04 style).
    /// </summary>
    public sealed class EV04C_MethodBTests
    {
        private static void Rel(double expected, double actual, double rel = 1e-9) =>
            Assert.True(Math.Abs(actual - expected) <= rel * Math.Max(1, Math.Abs(expected)), $"expected {expected:R}, actual {actual:R}");

        private static readonly Dictionary<int, double> Fctk = new Dictionary<int, double> { [20] = 1.5, [25] = 1.8, [30] = 2.0, [40] = 2.5 };

        private sealed record Fx(string Id, double L, double B, double H, double Cx, double Cy, int Fck, int PhX, int Sx, int PhY, int Sy, double N,
            double My = 0, double Mx = 0, bool Wall = false);

        private static readonly Fx[] Fixtures =
        {
            new("F01-R88", 3.0, 3.0, 0.6, 0.4, 0.4, 30, 16, 150, 16, 150, 2100, My: 270),
            new("F01-S550", 3.0, 3.0, 0.5, 0.6, 0.6, 30, 16, 100, 16, 100, 2100),
            new("F01-LOCK", 3.2, 2.4, 0.6, 0.5, 0.5, 30, 16, 100, 16, 100, 2100),
            new("F01-P40", 3.4, 3.4, 0.5, 0.4, 0.4, 40, 16, 100, 16, 100, 2100),
            new("F01-FLX", 3.4, 3.4, 0.7, 0.6, 0.6, 30, 16, 200, 16, 200, 2100),
            new("F01-SML", 2.0, 2.0, 0.4, 0.3, 0.3, 25, 12, 150, 12, 150, 800),
            new("F01-LRG", 4.0, 4.0, 0.8, 0.6, 0.6, 30, 20, 150, 20, 150, 4000),
            new("F01-HVY", 3.0, 3.0, 0.55, 0.5, 0.5, 30, 25, 100, 25, 100, 2500),
            new("F01-LGT", 2.8, 2.8, 0.55, 0.4, 0.4, 20, 12, 200, 12, 200, 1800),
            new("F01-ECC", 3.0, 3.0, 0.6, 0.5, 0.5, 30, 16, 125, 16, 125, 2200, My: 400),
            new("F01-RCT", 3.6, 2.6, 0.65, 0.5, 0.5, 30, 16, 150, 16, 150, 2600),
            new("F01-BIX", 3.0, 3.0, 0.6, 0.45, 0.45, 25, 20, 200, 20, 200, 2400, My: 250, Mx: 150),
            new("F02-NAR", 3.0, 1.8, 0.4, 3.0, 0.25, 30, 12, 150, 12, 150, 840, Wall: true),
            new("F02-WID", 3.0, 2.6, 0.5, 3.0, 0.30, 30, 16, 150, 16, 150, 1500, Wall: true),
            new("F02-ECC", 3.0, 2.4, 0.5, 3.0, 0.30, 30, 16, 125, 16, 125, 1200, Mx: 120, Wall: true),
        };

        private static FoundationLoadInput Act(string lc, double n, double gG, double mx, double my, double fx = 0, Fx? g = null)
        {
            var i = B8.P(lc, n, gG);
            if (g != null) { i.L = Length.Metres(g.L); i.B = Length.Metres(g.B); i.Thickness = Length.Metres(g.H); }
            i.StructuralAction = new PointAction(Point3.Origin, new ForceVector(fx, 0, -n), new MomentVector(mx, my, 0), "support");
            return i;
        }

        private static FootingModuleModel Model(Fx f, ShearEligibilityMethod method = ShearEligibilityMethod.ActualStress, bool poorBond = false)
        {
            var det = B8.Det();
            det.CharacteristicTensileStrength5MPa = Fctk[f.Fck];
            det.ShearEligibility = method; det.BottomBarsPoorBond = poorBond;
            var combos = new[]
            {
                new FootingCombination(Act("SLS", f.N / 1.4, 1.0, f.Mx / 1.4, f.My / 1.4, g: f), DesignSituation.SLS, SlsCombinationType.QuasiPermanent),
                new FootingCombination(Act("ULS", f.N, 1.35, f.Mx, f.My, g: f), DesignSituation.ULS),
            };
            var geo = new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 900, DesignInterfaceFrictionTanDelta = 0.4 };
            var lay = B8.Lay(f.H * 1000, new BarLayer(f.PhX, f.Sx), new BarLayer(f.PhY, f.Sy));
            var itf = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" };
            if (f.Wall)
                return new F02WallFootingModel
                {
                    FootingRef = f.Id, L = Length.Metres(f.L), B = Length.Metres(f.B), Thickness = Length.Metres(f.H),
                    WallLength = Length.Metres(f.Cx), WallThickness = Length.Metres(f.Cy), Layout = lay, Fck = Stress.Megapascals(f.Fck), Profile = B8.Profile,
                    Combinations = combos, Geotechnical = geo, Detailing = det, Interface = itf,
                    WallLocalizedLoading = WallLocalizedLoading.NoneDeclared, WallLocalizedLoadingJustification = "uniform wall load (test)",
                };
            return new F01ColumnFootingModel
            {
                FootingRef = f.Id, L = Length.Metres(f.L), B = Length.Metres(f.B), Thickness = Length.Metres(f.H),
                ColumnCx = Length.Metres(f.Cx), ColumnCy = Length.Metres(f.Cy), Layout = lay, Fck = Stress.Megapascals(f.Fck), Profile = B8.Profile,
                Combinations = combos, Geotechnical = geo, Detailing = det, Interface = itf,
            };
        }

        private static IReadOnlyList<CalculationRecord> Rc04(FootingDesignResult r) =>
            r.Sets.Single(s => s.CheckId == OneWayShear.CheckId).Details.Where(d => d.LoadCaseId == "ULS").ToList();

        private static double GovU(IEnumerable<CalculationRecord> recs) => recs.Max(x => x.Result.Utilization!.Value.Value);

        private static double Asl(CalculationRecord r) => r.Trace.Any(t => t.Symbol == "A_sl,eligible") ? r.Value("A_sl,eligible") : 0;   // no entry: section beyond the plan

        private static Fx Get(string id) => Fixtures.Single(f => f.Id == id);

        // ------------------------------------------------------------------ item 9: the 15 EV-04C-R01 fixtures

        [Theory]
        [InlineData("F01-R88", 1.0202541182879972, 1.0202541182879972, 3, 0, 0)]
        [InlineData("F01-S550", 0.8938005848809842, 1.0366403521773264, 4, 0, 0)]
        [InlineData("F01-LOCK", 0.9780530353951188, 1.0676552980568184, 2, 0, 0)]
        [InlineData("F01-P40", 0.8750125975186742, 0.8750125975186742, 4, 4, 0)]
        [InlineData("F01-FLX", 0.6111540890395162, 0.6111540890395162, 0, 0, 0)]
        [InlineData("F01-SML", 0.7813948714629096, 0.7813948714629096, 0, 0, 0)]
        [InlineData("F01-LRG", 0.9238299552697464, 0.9586687779674488, 2, 0, 0)]
        [InlineData("F01-HVY", 1.1861109210407557, 1.1861109210407557, 0, 0, 0)]
        [InlineData("F01-LGT", 1.0643193567139795, 1.0643193567139795, 0, 0, 0)]
        [InlineData("F01-ECC", 1.0702053186072618, 1.0702053186072618, 0, 0, 0)]
        [InlineData("F01-RCT", 1.2039726644443804, 1.2039726644443804, 0, 0, 0)]
        [InlineData("F01-BIX", 1.2059391322329034, 1.2059391322329034, 0, 0, 0)]
        [InlineData("F02-NAR", 0.4660334579992817, 0.4660334579992817, 0, 0, 0)]
        [InlineData("F02-WID", 0.7724388965006825, 0.7915206985393795, 2, 0, 0)]
        [InlineData("F02-ECC", 0.7009473691881115, 0.7009473691881115, 0, 0, 0)]
        public void Research_fixture_matches_the_independent_oracle(string id, double uB, double uA, int eligB, int eligA, int openB)
        {
            var b = Rc04(Model(Get(id)).Design());
            var a = Rc04(Model(Get(id), ShearEligibilityMethod.FullYield).Design());
            Rel(uB, GovU(b));
            Rel(uA, GovU(a));
            Assert.Equal(eligB, b.Count(x => Asl(x) > 0));
            Assert.Equal(eligA, a.Count(x => Asl(x) > 0));
            Assert.Equal(openB, b.Count(x => x.Result.MissingInputs.Any(m => m.Contains("exceeds f_yd"))));
            Assert.True(GovU(b) <= GovU(a) + 1e-12);                                         // B never less favourable than A (σ ≤ f_yd)
            Assert.All(b.Where(x => x.Trace.Any(t => t.Symbol == "method_B")), x => Assert.Contains("RC12", x.Trace.First(t => t.Symbol == "method_B").Expression));
        }

        // ------------------------------------------------------------------ item 3: lever arm from section equilibrium

        [Fact]
        public void Lever_arm_is_the_section_equilibrium_minimum_and_is_traced_against_0_9d()
        {
            var x = Rc04(Model(Get("F01-S550")).Design()).Single(r => r.Location.StartsWith("X+"));
            Rel(402.0045808886635, x.Value("z_A"));                                             // oracle F01-S550 X+ z_A (= z_el)
            Rel(402.0045808886635, x.Value("z_el"));
            Rel(0.9 * 432, x.Value("z_0.9d"));
            Assert.True(x.Value("z_A") <= x.Value("z_el") + 1e-12);
            Rel(87.70386093369783, x.Value("sigma_A"));
            Rel(214.1207542326607, x.Value("sigma_face"));
            Rel(205.57843660800006, x.Value("M_A"));
            Rel(501.90048000000013, x.Value("M_face"));
        }

        // ------------------------------------------------------------------ item 10: boundaries

        [Fact]
        public void Minimum_anchorage_floor_governs_B1_and_unequal_effective_depths_are_used_per_direction()
        {
            var recs = Rc04(Model(Get("F01-S550")).Design());
            var x = recs.Single(r => r.Location.StartsWith("X+")); var y = recs.Single(r => r.Location.StartsWith("Y+"));
            Assert.Equal(160, x.Value("l_bd,B1"));                                              // 10φ floor (l_b,rqd(σ_A) < 10φ)
            Rel(335.87569291397756, x.Value("l_bd,B2"));
            Assert.Equal(432, x.Value("d")); Assert.Equal(416, y.Value("d"));
            Assert.Equal(1, x.Value("B1")); Assert.Equal(1, x.Value("B2")); Assert.Equal(1, x.Value("RC12"));
        }

        [Fact]
        public void Poor_bond_declaration_reduces_eligibility_for_both_methods()
        {
            var b = Rc04(Model(Get("F01-S550"), poorBond: true).Design());
            Rel(1.0366403521773264, GovU(b));                                                   // oracle: poor bond U_B = U_A, 0 eligible
            Assert.All(b, r => Assert.Equal(0, r.Value("A_sl,eligible")));
        }

        [Fact]
        public void Insufficient_anchorage_B1_withholds_the_steel()
        {
            var y = Rc04(Model(Get("F01-FLX")).Design()).Single(r => r.Location.StartsWith("Y+"));
            Assert.Equal(0, y.Value("B1")); Assert.Equal(1, y.Value("B2"));
            Assert.Equal(0, y.Value("A_sl,eligible"));
        }

        [Fact]
        public void RC12_failure_makes_method_B_unavailable_and_A_is_the_fallback()
        {
            var r = Model(Get("F01-HVY")).Design();
            var rc12 = r.Sets.Single(s => s.CheckId == Detailing.AnchorageCheckId).Details.Where(d => d.LoadCaseId == "ULS").ToList();
            Assert.Contains(rc12, d => d.Result.Status != CheckStatus.Pass);
            var x = Rc04(r).First(d => d.Trace.Any(t => t.Symbol == "method_B"));
            Assert.Contains("RC12", x.Trace.First(t => t.Symbol == "method_B").Expression);
            Assert.Contains(x.Trace, t => t.Symbol == "l_bd");                                   // Method A trace
            Assert.Equal(4, rc12.Count);                                                          // reported once per bar direction/side
        }

        private static ShearSteelAnchorage Anch(double phi = 16, IReadOnlyDictionary<string, bool>? rc12 = null) =>
            new ShearSteelAnchorage(682.0119352088662, 682.0119352088662, 60, "fixture")
            {
                Method = ShearEligibilityMethod.ActualStress, FbdGoodMPa = 2.25 * 0.85 * 2.0 / 1.5, FydMPa = 500 / 1.15, FcdMPa = 0.85 * 30 / 1.5,
                PhiXMm = phi, PhiYMm = phi, ConcreteModulusGPa = 22 * Math.Pow(3.8, 0.3), ConcreteModulusSource = "fixture",
                Rc12Pass = rc12 ?? new Dictionary<string, bool> { ["X+"] = true, ["X−"] = true, ["Y+"] = true, ["Y−"] = true },
            };

        private static LoadAccountingResult Loads(double n, double my, double df = 1.5, double fx = 0)
        {
            var i = Act("ULS", n, 1.35, 0, my, fx); i.FoundingDepth = Length.Metres(df);
            return FoundationLoadAccounting.Evaluate(i);
        }

        [Fact]
        public void Excessive_steel_stress_is_not_capped_and_never_passes()
        {
            var r = OneWayShear.Evaluate(Loads(2700, 0), B3.Col(0.4), B3.Reo(532, 516, 150, 150), Stress.Megapascals(30), B8.Profile, Anch());
            var x = r.Sections.Single(s => s.Location.StartsWith("X+"));
            Assert.True(x.Value("sigma_face") > 500 / 1.15);                                   // reported uncapped
            Assert.Equal(0, x.Value("A_sl,eligible"));
            Assert.NotEqual(CheckStatus.Pass, x.Result.Status);
            Assert.Contains(x.Result.MissingInputs, m => m.Contains("exceeds f_yd"));
            Assert.DoesNotContain(x.Trace, t => t.Symbol == "method_B");                       // no silent fallback to A
        }

        [Fact]
        public void Moment_reversal_means_the_bottom_bars_are_not_tension_steel()
        {
            // N 300, M_y 300, D_f 3.0: net upward pressure beyond the X− section is negative (full contact retained)
            var loads = Loads(300, 300, 3.0);
            Assert.Equal(Ksd.Engineering.Contact.ContactStatus.FullContact, loads.Contact!.Status);
            var x = OneWayShear.Evaluate(loads, B3.Col(0.4), B3.Reo(532, 516, 1340, 1340), Stress.Megapascals(30), B8.Profile, Anch())
                .Sections.Single(s => s.Location.StartsWith("X−"));
            Assert.True(x.Value("M_A") <= 0);
            Assert.Equal(0, x.Value("A_sl,eligible"));
            Assert.Contains(x.Trace, t => t.Symbol == "A_sl,eligible" && t.Expression.Contains("moment reversal"));
        }

        [Fact]
        public void In_plane_tension_from_the_horizontal_action_raises_the_steel_stress()
        {
            var col = B3.Col(0.4); var reo = B3.Reo(532, 516, 1340, 1340);
            var x0 = OneWayShear.Evaluate(Loads(2700, 0), col, reo, Stress.Megapascals(30), B8.Profile, Anch()).Sections.Single(s => s.Location.StartsWith("X+"));
            var x1 = OneWayShear.Evaluate(Loads(2700, 0, fx: 300), col, reo, Stress.Megapascals(30), B8.Profile, Anch()).Sections.Single(s => s.Location.StartsWith("X+"));
            double frac = (1.5 - (0.2 + 0.532)) / 3.0;                                             // plan fraction beyond the section
            Rel(300 * frac, x1.Value("N_t,A"));
            Rel(x0.Value("sigma_A") + 300 * frac * 1000 / (1340 * 3), x1.Value("sigma_A"));
        }

        [Fact]
        public void Missing_inputs_and_unvalidated_configurations_fall_back_or_stay_open()
        {
            var loads = Loads(2700, 0); var col = B3.Col(0.4); var reo = B3.Reo(532, 516, 1340, 1340);
            // no RC12 result → Method A
            var noRc12 = OneWayShear.Evaluate(loads, col, reo, Stress.Megapascals(30), B8.Profile, Anch(rc12: new Dictionary<string, bool>()));
            Assert.All(noRc12.Sections, s => Assert.Contains("RC12", s.Trace.First(t => t.Symbol == "method_B").Expression));
            // seismic / non-ULS restriction → Method A
            var a = Anch(); a.MethodBRestriction = "Seismic combination: Method B validated for persistent/transient ULS only";
            var seis = OneWayShear.Evaluate(loads, col, reo, Stress.Megapascals(30), B8.Profile, a);
            Assert.All(seis.Sections, s => Assert.Contains("Seismic", s.Trace.First(t => t.Symbol == "method_B").Expression));
            // φ > 32 → Method A data absent too → open item, not a PASS
            var big = new ShearSteelAnchorage(null, null, 60, "bar diameter above 32 mm") { Method = ShearEligibilityMethod.ActualStress, PhiXMm = 40, PhiYMm = 40 };
            var r = OneWayShear.Evaluate(loads, col, reo, Stress.Megapascals(30), B8.Profile, big);
            Assert.All(r.Sections, s => Assert.NotEqual(CheckStatus.Pass, s.Result.Status));
            // no tensile strength → anchorage unresolved → screening with the open item
            var det = B8.Det(); det.CharacteristicTensileStrength5MPa = null;
            var none = Detailing.ShearAnchorage(B8.Lay(600, new BarLayer(16, 150), new BarLayer(16, 150)), Stress.Megapascals(30), det, B8.Profile);
            Assert.Null(none.FbdGoodMPa); Assert.Null(none.LbdXMm);
            var u = OneWayShear.Evaluate(loads, col, reo, Stress.Megapascals(30), B8.Profile, none);
            Assert.All(u.Sections, s => Assert.Equal(CheckBasis.Screening, s.Result.Basis));
        }

        [Fact]
        public void Method_C_is_traced_as_diagnostic_only()
        {
            var y = Rc04(Model(Get("F01-FLX")).Design()).Single(r => r.Location.StartsWith("Y+"));
            Assert.Contains(y.Trace, t => t.Symbol == "V_Rd,c,C(diag)" && t.Expression.StartsWith("DIAGNOSTIC ONLY"));
            Assert.True(y.Value("V_Rd,c,C(diag)") >= y.Value("V_Rd,c"));                      // not used for the result
            Rel(0.6111540890395162, Rc04(Model(Get("F01-FLX")).Design()).Max(r => r.Result.Utilization!.Value.Value));   // result is Method B/A, not C
        }

        // ------------------------------------------------------------------ item 11: sizing / manual design consistency

        [Fact]
        public void Sizing_candidate_and_manual_design_give_the_same_RC04_result()
        {
            var f = Get("F01-S550");
            var m = (F01ColumnFootingModel)Model(f);
            var p = new SizingPreferences { Mode = PlanMode.Square, LockedLMm = 3000, LockedBMm = 3000 };
            var c = B8.At(m, p, 3000, 3000, 500, new BarLayer(16, 100), new BarLayer(16, 100));
            var manual = Rc04(m.Design());
            var sized = Rc04(c.Result!);
            Rel(0.8938005848809842, GovU(manual));
            Assert.Equal(manual.Select(x => x.Result.Utilization!.Value.Value), sized.Select(x => x.Result.Utilization!.Value.Value));
            Assert.Equal(manual.Select(x => x.Value("A_sl,eligible")), sized.Select(x => x.Value("A_sl,eligible")));
        }

        // ------------------------------------------------------------------ R1 audit W08 (gate 7): production-status guard

        [Fact]
        public void R1Audit_W08_pending_P33_P34_make_RC12_blocked_and_method_B_never_applies()
        {
            // Same profile as the research fixtures, except P33/P34 back at their production status (PendingVerification, no value).
            var src = B8.Profile;
            var pend = new CodeProfile(src.ProfileId + "-P33P34-PENDING", src.Version, src.Jurisdiction,
                src.Parameters.Select(x => x.Id == "P33" || x.Id == "P34"
                    ? new ParameterRecord(x.Id, x.Name, null, x.Unit, x.Standard, x.Clause, SourceType.PendingVerification, "production status (test)", candidateValues: x.CandidateValues)
                    : x), src.Tables);
            var f = Get("F01-S550");
            var m = (F01ColumnFootingModel)Model(f);
            m.Profile = pend;
            var r = m.Design();
            var rc12 = r.Sets.Single(s => s.CheckId == Detailing.AnchorageCheckId).Details.Where(d => d.LoadCaseId == "ULS").ToList();
            Assert.All(rc12, d => Assert.Equal(CheckStatus.Blocked, d.Result.Status));
            var rc04 = Rc04(r);
            Rel(1.0366403521773264, GovU(rc04));                                                  // = Method A result for S550
            Assert.All(rc04.Where(x => x.Trace.Any(t => t.Symbol == "method_B")), x => Assert.Contains("RC12", x.Trace.First(t => t.Symbol == "method_B").Expression));
            Assert.DoesNotContain(rc04, x => x.Trace.Any(t => t.Symbol == "sigma_A"));            // no actual-stress evaluation
        }
    }
}
