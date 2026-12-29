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
using Xunit;

namespace Ksd.Core.Tests
{
    internal static class B4
    {
        public static PointAction Act(double N, double hx = 0, double hy = 0, double mx = 0, double my = 0, double mz = 0, double z = 0) =>
            new PointAction(new Point3(0, 0, z), new ForceVector(hx, hy, -N), new MomentVector(mx, my, mz), "column");

        /// <summary>Total resultant exactly N (structural action declared to include the slab weight).</summary>
        public static LoadAccountingResult Total(double N, double my = 0, double hx = 0, double hy = 0, double mz = 0, string lc = "LC")
        {
            var i = B3.Pad(3, 3, 0.5, 0.5, N, inclWeight: true, action: Act(N, hx, hy, my: my, mz: mz));
            i.LoadCaseId = lc;
            return FoundationLoadAccounting.Evaluate(i);
        }

        /// <summary>E04 dry fixture with computed net reference (γ0 = 18 kN/m³).</summary>
        public static FoundationLoadInput E04(double N = 1800, string lc = "SLS-1")
        {
            var i = B3.Pad(3, 3, 0.5, 1.5, N, gSoil: 18);
            i.LoadCaseId = lc;
            i.NetBasis = NetPressureBasis.ComputedOriginalEffectiveOverburden;
            i.OriginalSoilUnitWeight = 18;
            return i;
        }

        public static FoundationLoadInput Wet(double upliftFactor = 1.0)
        {
            var i = E04();
            i.WaterTableDepth = Length.Metres(1.0); i.BackfillSaturatedUnitWeight = 20; i.OriginalSoilSaturatedUnitWeight = 20; i.WaterUnitWeight = 9.81;
            i.UpliftFactor = upliftFactor;
            return i;
        }

        /// <summary>R1-T3e: the EQU/UPL stabilising factors of the PO decision 2026-12-29 19:35 (c), γ_G,stb = 0.9 and γ_Q,stb = 0 (P45, P46 candidates).</summary>
        public static GeotechnicalInput Stb(GeotechnicalInput? g = null)
        {
            g ??= new GeotechnicalInput();
            g.StabilisingPermanentFactor = 0.9; g.StabilisingVariableFactor = 0.0;
            return g;
        }

        public static GeotechnicalResult Run(GeotechnicalInput gi, params (LoadAccountingResult L, DesignSituation S)[] cases) =>
            GeotechnicalChecks.Evaluate(cases.Select(c => new GeotechnicalCase(c.L, c.S)), gi);

        public static CheckStatus Gated(CalculationRecord r) =>
            ProfileGate.Apply(CheckDefinitionRegistry.Controlled, r.Result, B3.Seed).Status;
    }

    /// <summary>Bearing pressure screens (ALG-C10/C11/C12; E04, ETD-17, C04).</summary>
    public sealed class B4_BearingTests
    {
        [Fact]
        public void E04_dry_net_pressure_against_net_allowable()
        {
            var l = FoundationLoadAccounting.Evaluate(B4.E04());
            var r = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250 }, (l, DesignSituation.SLS));
            var g = r[GeotechnicalChecks.BearingSls]!.Governing;
            B3.KPa(g.Value("q_net,max"), 203.5);
            B3.KPa(g.Value("sigma'_v0"), 27);
            B3.U(g.Result.Utilization!.Value.Value, 203.5 / 250);
            Assert.Equal(CheckStatus.NotVerified, g.Result.Status);       // screening basis: never a final PASS
            Assert.Equal(CheckStatus.NotVerified, B4.Gated(g));
            var fail = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 200 }, (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(CheckStatus.Fail, fail.Result.Status);
            B3.U(fail.Result.Utilization!.Value.Value, 1.0175);
            Assert.Equal(CheckStatus.Fail, B4.Gated(fail));
        }

        [Fact]
        public void C04_F01_SLS_gross_pressure()
        {
            var l = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 1960));
            var g = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross }, (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            B3.KPa(g.Value("q_gross,max"), 232.778);   // C04 §2 (stated to 0.001 kPa)
            Assert.Equal(2095.0 / 9, g.Value("q_gross,max"), 9);
        }

        [Fact]
        public void E04_01_full_contact_corner_pressure_and_governing_combination()
        {
            var a = B4.Total(1800, my: 900, lc: "SLS-A");
            var b = B4.Total(1800, my: 300, lc: "SLS-B");
            var r = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 450, AllowableBasis = AllowableBasis.Gross }, (b, DesignSituation.SLS), (a, DesignSituation.SLS));
            var set = r[GeotechnicalChecks.BearingSls]!;
            Assert.Equal(2, set.Details.Count);
            Assert.Equal("SLS-A", set.Governing.LoadCaseId);
            B3.KPa(set.Governing.Value("p'_max"), 400);
            B3.KPa(set.Governing.Value("p'_min"), 0);
            Assert.Equal(1.0, set.Governing.Value("contact_fraction"), 12);
            B3.U(set.Governing.Result.Utilization!.Value.Value, 400.0 / 450);
        }

        [Fact]
        public void ETD17_partial_contact_fails_static_SLS_and_blocks_seismic_until_limits_are_supplied()
        {
            var l = B4.Total(1800, my: 1200);
            Assert.Equal(ContactStatus.PartialContact, l.Contact!.Status);
            var gi = new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross };
            var sls = B4.Run(gi, (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(0.833333333333, sls.Value("contact_fraction"), 9);
            B3.KPa(sls.Value("p'_max"), 480);
            Assert.Equal(CheckStatus.Fail, sls.Result.Status);              // static SLS full-contact policy
            B3.U(sls.Value("U_contact"), 1.2);
            // no allowable at all: contact requirement still fails on its own
            var slsNoQa = B4.Run(new GeotechnicalInput(), (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(CheckStatus.Fail, slsNoQa.Result.Status);
            // seismic: no contact limit → BLOCKED
            var s1 = B4.Run(gi, (l, DesignSituation.Seismic))[GeotechnicalChecks.BearingSeismic]!.Governing;
            Assert.Equal(CheckStatus.Blocked, s1.Result.Status);
            Assert.Contains("B2", s1.Result.Reason);                        // Batch 07: owner decision B2 replaces OD-2
            // seismic with limit, net basis but no net reference → NOT VERIFIED (ETD-17)
            var s2 = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 600, SeismicMinimumContactFraction = 0.75, SeismicMinimumContactJustification = "test", ReportPermitsSameAllowableForSeismic = true },
                (l, DesignSituation.Seismic))[GeotechnicalChecks.BearingSeismic]!.Governing;
            Assert.Equal(CheckStatus.NotVerified, s2.Result.Status);
            Assert.Contains("net reference", s2.Result.Reason);
            // seismic: report does not permit the static value and no seismic allowable → NOT VERIFIED (no automatic increase)
            var s3 = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross, SeismicMinimumContactFraction = 0.75, SeismicMinimumContactJustification = "test" },
                (l, DesignSituation.Seismic))[GeotechnicalChecks.BearingSeismic]!.Governing;
            Assert.Equal(CheckStatus.NotVerified, s3.Result.Status);
            // seismic fully specified
            var s4 = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 600, AllowableBasis = AllowableBasis.Gross, SeismicMinimumContactFraction = 0.75, SeismicMinimumContactJustification = "test", ReportPermitsSameAllowableForSeismic = true },
                (l, DesignSituation.Seismic))[GeotechnicalChecks.BearingSeismic]!.Governing;
            B3.U(s4.Result.Utilization!.Value.Value, 0.9);                 // max(480/600, 0.75/0.83333)
            Assert.Equal(CheckStatus.NotVerified, s4.Result.Status);
        }

        [Fact]
        public void Groundwater_net_convention_is_explicit_and_provisional()
        {
            var l = FoundationLoadAccounting.Evaluate(B4.Wet());
            var blocked = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250 }, (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(CheckStatus.Blocked, blocked.Result.Status);
            Assert.Contains("convention", blocked.Result.Reason);
            double Net(LoadAccountingResult x, NetGroundwaterConvention c) =>
                B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250, NetConvention = c }, (x, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing.Value("q_net,max");
            // u = u0: conventions coincide; hand calc: p' = (1800 + 112.5 + 18·1.0·9 − 9.81·0.5·9)/9, σ'v0 = 18·1.0 + 20·0.5 − 9.81·0.5
            double pEff = (1800 + 112.5 + 162 - 4.905 * 9) / 9, sv0 = 18 + 10 - 4.905;   // backfill (1.0 m) wholly above the water table
            B3.KPa(Net(l, NetGroundwaterConvention.EffectiveStressIncrement), pEff - sv0);
            B3.KPa(Net(l, NetGroundwaterConvention.TotalStressIncrement), pEff - sv0);
            // factored base water pressure (γ = 0.9): conventions differ by (u − u0)
            var lf = FoundationLoadAccounting.Evaluate(B4.Wet(0.9));
            double eff = Net(lf, NetGroundwaterConvention.EffectiveStressIncrement), tot = Net(lf, NetGroundwaterConvention.TotalStressIncrement);
            B3.KPa(tot - eff, 0.9 * 4.905 - 4.905);
            Assert.Contains("owner-approved B3", B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250, NetConvention = NetGroundwaterConvention.TotalStressIncrement },
                (lf, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing.Trace.First(t => t.Symbol == "q_net,max").Expression);
        }

        [Fact]
        public void Missing_geotechnical_inputs_never_pass()
        {
            var l = FoundationLoadAccounting.Evaluate(B4.E04());
            var noQa = B4.Run(new GeotechnicalInput(), (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(CheckStatus.NotVerified, noQa.Result.Status);
            Assert.Contains("allowable bearing pressure", noQa.Result.Reason);
            var noRef = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18));
            var nr = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250 }, (noRef, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(CheckStatus.NotVerified, nr.Result.Status);
            var bad = B4.Run(new GeotechnicalInput { AllowablePressureKPa = -5 }, (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(CheckStatus.Blocked, bad.Result.Status);
            var uplift = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -200));
            Assert.Equal(CheckStatus.Blocked, B4.Run(new GeotechnicalInput { AllowablePressureKPa = 250 }, (uplift, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing.Result.Status);
            Assert.Throws<ArgumentException>(() => B4.Run(new GeotechnicalInput(), (l, DesignSituation.SLS), (l, DesignSituation.ULS)));   // duplicate load case IDs
        }

        [Fact]
        public void ULS_bearing_uses_effective_area_and_supplied_resistance_and_stays_blocked_by_PD2()
        {
            var i = B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35, action: B4.Act(2700, my: 288.225));
            i.LoadCaseId = "ULS-1";
            var l = FoundationLoadAccounting.Evaluate(i);
            var missing = B4.Run(new GeotechnicalInput { AllowablePressureKPa = 300 }, (l, DesignSituation.ULS))[GeotechnicalChecks.BearingUls]!.Governing;
            Assert.Equal(CheckStatus.NotVerified, missing.Result.Status);       // allowable is NOT EC7 resistance
            Assert.Contains("q_Rd", missing.Result.Reason);
            var g = B4.Run(new GeotechnicalInput { UlsDesignBearingResistanceKPa = 500 }, (l, DesignSituation.ULS))[GeotechnicalChecks.BearingUls]!.Governing;
            Assert.Equal(0.1, g.Value("e_x"), 12);
            Assert.Equal(2.8, g.Value("L'"), 12);
            Assert.Equal(8.4, g.Value("A'"), 12);
            B3.KN(g.Value("R_d"), 4200);
            B3.U(g.Result.Utilization!.Value.Value, 2882.25 / 4200);
            Assert.Equal(CheckStatus.Blocked, B4.Gated(g));                    // P12 (PD-2) unresolved
        }
    }

    /// <summary>Sliding, overturning and uplift (ALG-C13/C14; C06 example).</summary>
    public sealed class B4_StabilityTests
    {
        [Fact]
        public void C06_required_friction_is_reported_and_sliding_not_verified_without_strength()
        {
            var l = B4.Total(2000, hx: 250, hy: 150);
            var g = B4.Run(new GeotechnicalInput(), (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            Assert.Equal(291.55, g.Value("H_d"), 2);                   // C06 (stated to 0.01 kN)
            Assert.Equal(0.1458, g.Value("mu_req"), 4);
            Assert.Equal(Math.Sqrt(250 * 250 + 150 * 150) / 2000, g.Value("mu_req"), 12);
            Assert.Equal(CheckStatus.NotVerified, g.Result.Status);
        }

        [Fact]
        public void Drained_friction_resistance_and_gate()
        {
            var l = B4.Total(2000, hx: 250, hy: 150);
            var g = B4.Run(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.3 }, (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            B3.KN(g.Value("R_d"), 600);
            B3.U(g.Result.Utilization!.Value.Value, Math.Sqrt(85000) / 600);
            Assert.Equal(CheckStatus.Blocked, B4.Gated(g));       // P12 factors unresolved
            var withP = B4.Run(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.1, DesignPassiveResistanceKN = 150, PassiveResistanceJustification = "test: embedment and mobilisation justified", PassiveResistanceProvenance = "test report GR-01 §5" },
                (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            B3.KN(withP.Value("R_d"), 350);
            Assert.Equal(CheckStatus.Pass, withP.Result.Status);          // computed; gated BLOCKED (P12)
            Assert.Equal(CheckStatus.Blocked, B4.Gated(withP));
        }

        [Fact]
        public void Resistance_cannot_be_double_counted_or_assumed()
        {
            var l = B4.Total(2000, hx: 250);
            Assert.Equal(CheckStatus.Blocked, B4.Run(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.3, DesignUndrainedAdhesionKPa = 20 }, (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing.Result.Status);
            Assert.Equal(CheckStatus.Blocked, B4.Run(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.3, DesignPassiveResistanceKN = 100 }, (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing.Result.Status);
            var und = B4.Run(new GeotechnicalInput { DesignUndrainedAdhesionKPa = 20 }, (l, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing;
            B3.KN(und.Value("R_adhesion"), 9 * 20);
            var torsion = B4.Total(2000, hx: 250, mz: 50);
            Assert.Contains("Torsion", B4.Run(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.3 }, (torsion, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing.Result.Reason);
        }

        [Fact]
        public void Horizontal_force_at_height_creates_overturning_through_D4_and_EQU_is_per_edge()
        {
            // 1800 kN total at the centroid, H = 300 kN applied 3 m above the base → My = 900 kN·m
            var l = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 1800, inclWeight: true, action: B4.Act(1800, hx: 300, z: 3)));
            var set = B4.Run(B4.Stb(), (l, DesignSituation.EQU))[GeotechnicalChecks.Overturning]!;   // weight inside the action: taken as given (T3e)
            Assert.Equal(4, set.Details.Count);
            var g = set.Governing;
            Assert.Contains("x = +L/2", g.Location);
            Assert.Equal(900, g.Value("E_dst"), 9);
            Assert.Equal(1800 * 1.5, g.Value("E_stb"), 9);
            B3.U(g.Result.Utilization!.Value.Value, 1.0 / 3);
            var opposite = set.Details.First(d => d.Location.Contains("x = −L/2"));
            Assert.Equal(0, opposite.Value("E_dst"), 12);
            Assert.Equal(CheckStatus.NotVerified, B4.Gated(g));   // screening
        }

        [Fact]
        public void Separate_weights_stabilise_about_each_edge()
        {
            var l = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 1000, action: B4.Act(1000, my: 1800)));   // self-weight 112.5 added
            var g = B4.Run(B4.Stb(), (l, DesignSituation.EQU))[GeotechnicalChecks.Overturning]!.Governing;
            Assert.Equal(1800, g.Value("E_dst"), 9);
            Assert.Equal((1000 + 0.9 * 112.5) * 1.5, g.Value("E_stb"), 9);   // R1-T3e: KSD's self-weight × γ_G,stb 0.9 (was × γ_G 1.0)
            Assert.Equal(CheckStatus.Fail, g.Result.Status);
        }

        [Fact]
        public void Uplift_equilibrium_with_tension_and_groundwater()
        {
            var t = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -200));   // no compression: contact invalid, UPL still evaluated
            Assert.False(t.IsValid);
            var g = B4.Run(B4.Stb(), (t, DesignSituation.EQU))[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(200, g.Value("V_dst"), 9);
            Assert.Equal(0.9 * 112.5, g.Value("G_stb+R_d"), 9);   // R1-T3e: × γ_G,stb 0.9 (was 112.5 × γ_G 1.0)
            Assert.Equal(CheckStatus.Fail, g.Result.Status);
            var anchored = B4.Run(B4.Stb(new GeotechnicalInput { UpliftAdditionalResistanceKN = 100, UpliftAdditionalResistanceJustification = "test anchors", UpliftAdditionalResistanceProvenance = "anchor design calc AD-01" }), (t, DesignSituation.EQU))[GeotechnicalChecks.Uplift]!.Governing;
            B3.U(anchored.Result.Utilization!.Value.Value, 200 / (0.9 * 112.5 + 100));   // R1-T3e (was 200 / 212.5)
            Assert.Equal(CheckStatus.Blocked, B4.Run(B4.Stb(new GeotechnicalInput { UpliftAdditionalResistanceKN = 100 }), (t, DesignSituation.EQU))[GeotechnicalChecks.Uplift]!.Governing.Result.Status);
            var w = FoundationLoadAccounting.Evaluate(B4.Wet());
            var gw = B4.Run(B4.Stb(), (w, DesignSituation.EQU))[GeotechnicalChecks.Uplift]!.Governing;
            Assert.Equal(9.81 * 0.5 * 9, gw.Value("V_dst"), 9);
            Assert.Equal(CheckStatus.NotVerified, gw.Result.Status);
            // sliding on a no-compression case is blocked
            Assert.Equal(CheckStatus.Blocked, B4.Run(new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.5 }, (t, DesignSituation.ULS))[GeotechnicalChecks.Sliding]!.Governing.Result.Status);
        }
    }

    /// <summary>Flexure RC03 with RC01 values and RC02 cover record (ALG-C20; C04 F01, E06).</summary>
    public sealed class B4_FlexureTests
    {
        public static ReinforcementLayout Layout(double h, double cover, double phi, double s, FaceReinforcement? top = null) =>
            new ReinforcementLayout(Length.Millimetres(h), new FaceReinforcement(Length.Millimetres(cover), new BarLayer(phi, s), new BarLayer(phi, s), LayerDirection.X), top);

        private static CalculationRecord Sec(Flexure.Result r, string prefix) => r.Flexure.Details.First(d => d.Location.StartsWith(prefix));

        [Fact]
        public void C04_F01_flexure_both_directions()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            var lay = Layout(600, 60, 20, 150);
            Assert.Equal(530, lay.Bottom.EffectiveDepthMm(LayerDirection.X, 600), 12);
            Assert.Equal(510, lay.Bottom.EffectiveDepthMm(LayerDirection.Y, 600), 12);
            var r = Flexure.Evaluate(loads, B3.Col(0.6), lay, Stress.Megapascals(30), B3.Seed);
            var x = Sec(r, "X+"); var y = Sec(r, "Y+");
            Assert.Equal(216, x.Value("m_Ed"), 9);                 // 300 × 1.2²/2
            Assert.Equal(216, y.Value("m_Ed"), 9);
            Assert.Equal(959.6, x.Value("A_s,req"), 1);            // C04 table (0.1 mm²/m)
            Assert.Equal(799.2, x.Value("A_s,min"), 1);            // R1-T10: 0.26·2.9/500·1000·530 (tabulated f_ctm; formula 798.3)
            Assert.Equal(999.1, y.Value("A_s,req"), 1);
            Assert.Equal(769.1, y.Value("A_s,min"), 1);            // d = 510 (formula 768.1)
            Assert.Equal(17, x.Value("f_cd"), 12);
            Assert.Equal(500 / 1.15, x.Value("f_yd"), 12);
            Assert.Equal(CheckStatus.NotVerified, x.Result.Status);   // screening: RC13 / max steel / RC02 cover unverified
            Assert.Equal(CheckStatus.NotVerified, B4.Gated(x));
            Assert.Equal(4, r.Flexure.Details.Count);
            Assert.StartsWith("Y", r.Flexure.Governing.Location); // smaller d governs
            Assert.Equal(CheckStatus.Blocked, r.Cover.Result.Status);
            Assert.Contains("PD-3", r.Cover.Result.Reason);
        }

        [Fact]
        public void E06_layer_fixture()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 2700));
            var r = Flexure.Evaluate(loads, B3.Col(0.6), Layout(500, 60, 16, 150), Stress.Megapascals(30), B3.Seed);
            var x = Sec(r, "X−"); var y = Sec(r, "Y−");
            Assert.Equal(432, x.Value("d"), 12);
            Assert.Equal(416, y.Value("d"), 12);
            Assert.Equal(38.109, x.Value("x_req"), 3);
            Assert.Equal(416.756, x.Value("z_req"), 3);
            Assert.Equal(1192.064, x.Value("A_s,req"), 3);
            Assert.Equal(39.694, y.Value("x_req"), 3);
            Assert.Equal(400.123, y.Value("z_req"), 3);
            Assert.Equal(1241.620, y.Value("A_s,req"), 3);
            Assert.Equal(1340.413, x.Value("A_s,prov"), 3);
            Assert.True(x.Value("eps_s") >= x.Value("eps_yd"));
            // provided resistance independently: x = As fyd/(fcd b λ); MRd = As fyd (d − λx/2)
            double As = Math.PI * 64 * 1000 / 150, fyd = 500 / 1.15, xx = As * fyd / (17 * 1000 * 0.8);
            Assert.Equal(As * fyd * (432 - 0.4 * xx) / 1e6, x.Value("M_Rd"), 9);
        }

        [Fact]
        public void Exact_moment_integral_on_a_partial_contact_field()
        {
            // e = 1.0 m uniaxial: contact over x ∈ [0, 1.5], triangular pressure, qmax = 2N'/(B t)
            double N = 1800 + 112.5 + 162;
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18, action: B4.Act(1800, my: N)));
            Assert.Equal(ContactStatus.PartialContact, loads.Contact!.Status);
            double qmax = 2 * N / (3 * 1.5), w = 12.5 + 18;
            double integral = qmax / 1.5 * 3 * ((1.125 - 0.3375) - (0.009 - 0.0135));   // ∫_{0.3}^{1.5} q(x)(x − 0.3) dx · B
            B3.KN(loads.StructuralUpwardMoment(0.3, 1.5, -1.5, 1.5, true, 0.3), integral - w * 3 * 1.2 * 1.2 / 2);
            var r = Flexure.Evaluate(loads, B3.Col(0.6), Layout(500, 60, 16, 150), Stress.Megapascals(30), B3.Seed);
            Assert.Equal((integral - w * 3 * 0.72) / 3, Sec(r, "X+").Value("m_Ed"), 9);
            // separated X− cantilever: only downward slab + backfill → hogging, top steel required (E06-03)
            var neg = Sec(r, "X−");
            Assert.Equal(-w * 0.72, neg.Value("m_Ed"), 9);
            Assert.Contains("top", neg.Location);
            Assert.Equal(CheckStatus.NotVerified, neg.Result.Status);
            Assert.Contains("top reinforcement", neg.Result.Reason);
            Assert.StartsWith("X+", r.Flexure.Governing.Location);     // FAIL ranks above NOT VERIFIED
            Assert.Equal(CheckStatus.Fail, r.Flexure.Governing.Result.Status);
            // with top reinforcement the hogging section is designed with the top layer
            var top = new FaceReinforcement(Length.Millimetres(50), new BarLayer(12, 200), new BarLayer(12, 200), LayerDirection.X);
            var r2 = Flexure.Evaluate(loads, B3.Col(0.6), Layout(500, 60, 16, 150, top), Stress.Megapascals(30), B3.Seed);
            var neg2 = Sec(r2, "X−");
            Assert.Equal(444, neg2.Value("d"), 12);
            Assert.Equal(Math.PI * 36 * 1000 / 200, neg2.Value("A_s,prov"), 9);
            Assert.True(neg2.Value("U_min") > neg2.Value("U_M"));      // minimum steel governs the small hogging moment
        }

        [Fact]
        public void Moment_integral_is_consistent_with_force_integral_and_equilibrium()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18, action: B4.Act(1800, my: 500, mx: -300)));
            // whole plan about the centroid: ∫ p_struct·x dA = structural moment My (weights centred)
            Assert.Equal(500, loads.StructuralUpwardMoment(-1.5, 1.5, -1.5, 1.5, true, 0), 6);
            Assert.Equal(300, loads.StructuralUpwardMoment(-1.5, 1.5, -1.5, 1.5, false, 0), 6);   // Qy = −Mx
            double F = loads.StructuralUpwardForce(0.3, 1.5, -1.5, 1.5);
            Assert.Equal(loads.StructuralUpwardMoment(0.3, 1.5, -1.5, 1.5, true, 0) - 0.3 * F, loads.StructuralUpwardMoment(0.3, 1.5, -1.5, 1.5, true, 0.3), 9);
        }

        [Fact]
        public void Invalid_or_unsupported_inputs_block_flexure()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            Flexure.Result F(ReinforcementLayout lay, double fck = 30, double col = 0.6, double x0 = 0) =>
                Flexure.Evaluate(loads, B3.Col(col, x0), lay, Stress.Megapascals(fck), B3.Seed);
            Assert.Contains("thickness", F(Layout(500, 60, 20, 150)).Flexure.Governing.Result.Reason);
            Assert.Contains("fck > 50", F(Layout(600, 60, 20, 150), 55).Flexure.Governing.Result.Reason);
            Assert.Contains("within the foundation plan", F(Layout(600, 60, 20, 150), 30, 0.6, 1.4).Flexure.Governing.Result.Reason);
            Assert.Contains("does not yield", F(Layout(600, 60, 32, 50)).Flexure.Details.First().Result.Reason);
            Assert.Contains("Cover", F(new ReinforcementLayout(Length.Millimetres(600), new FaceReinforcement(Length.Millimetres(0), new BarLayer(20, 150), new BarLayer(20, 150), LayerDirection.X))).Flexure.Governing.Result.Reason);
            Assert.Throws<ArgumentOutOfRangeException>(() => new BarLayer(0, 150));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BarLayer(16, double.NaN));
            Assert.All(new[] { F(Layout(500, 60, 20, 150)), F(Layout(600, 60, 20, 150), 55) }, r => Assert.Equal(CheckStatus.Blocked, r.Flexure.Governing.Result.Status));
            // insufficient steel fails; minimum steel governs light reinforcement
            var light = F(Layout(600, 60, 12, 250));
            Assert.Equal(CheckStatus.Fail, light.Flexure.Governing.Result.Status);
        }

        [Fact]
        public void Face_beyond_the_edge_never_passes_and_missing_parameter_blocks()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(1.2, 1.2, 0.6, 0.6, 400));
            var r = Flexure.Evaluate(loads, B3.Col(1.2), Layout(600, 60, 16, 150), Stress.Megapascals(30), B3.Seed);
            Assert.All(r.Flexure.Details, d => Assert.Equal(CheckStatus.Blocked, d.Result.Status));
            Assert.All(r.Flexure.Details, d => Assert.Contains("outside the actual foundation geometry", d.Result.Reason));
            var noP04 = new CodeProfile(B3.Seed.ProfileId, "test-no-P04", B3.Seed.Jurisdiction, B3.Seed.Parameters.Where(p => p.Id != "P04"));
            var big = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            var b = Flexure.Evaluate(big, B3.Col(0.6), Layout(600, 60, 20, 150), Stress.Megapascals(30), noP04);
            Assert.Equal(CheckStatus.Blocked, b.Flexure.Governing.Result.Status);
            Assert.Contains("P04", b.Flexure.Governing.Result.Reason);
        }

        [Fact]
        public void Layout_feeds_shear_and_punching_with_the_same_effective_depths()
        {
            var lay = Layout(600, 60, 20, 150);
            var s = lay.ToSlabReinforcement();
            Assert.Equal(530, s.DX.Millimetre, 12);
            Assert.Equal(510, s.DY.Millimetre, 12);
            Assert.Equal(B3.Ø20at150, s.AsX, 9);
        }
    }

    public sealed class B4_RegistryTests
    {
        [Fact]
        public void Registry_maps_only_supported_checks_and_defines_no_mandatory_set()
        {
            var reg = CheckDefinitionRegistry.Controlled;
            Assert.StartsWith("CDR-0.3", reg.Version);                         // Batch 07 (B12 registrations)
            Assert.True(reg.TryGet("GT01-BEARING-ULS", out var uls));
            Assert.Equal(new[] { "P12" }, uls.RequiredParameterIds);
            Assert.True(reg.TryGet("RC03-FLEXURE", out var rc3));
            Assert.Equal(new[] { "P01", "P03", "P04", "P05" }, rc3.RequiredParameterIds);
            Assert.True(reg.TryGet("RC07-PUNCHING-FACE", out _));
            Assert.Empty(reg.MandatorySets);
            Assert.True(reg.TryGet("GT03-SETTLEMENT", out var gt3));             // Batch 07: registered (B12), engineer-declared settlement domain
            Assert.False(gt3.Metadata!.Verified);
            Assert.Equal(CheckStatus.Blocked, ProfileGate.Apply(reg, CheckResult.Evaluate("UNREGISTERED-CHECK", 1, 2), B3.Seed).Status);
        }
    }

    /// <summary>Batch 04 corrections (PM review 7373267648).</summary>
    public sealed class B4C_CorrectionTests
    {
        private static CalculationSet Geo(string id, GeotechnicalInput gi, LoadAccountingResult l, DesignSituation s) => B4.Run(gi, (l, s))[id]!;

        [Fact]
        public void Invalid_or_incomplete_load_accounting_blocks_EQU_and_UPL()
        {
            var bad = B3.Pad(3, 3, 0.5, 0.5, 1800); bad.StructuralActionIncludesBackfill = null;   // validation failure
            var l = FoundationLoadAccounting.Evaluate(bad);
            Assert.False(l.ActionsAccounted);
            foreach (var id in new[] { GeotechnicalChecks.Overturning, GeotechnicalChecks.Uplift })
            {
                var g = Geo(id, new GeotechnicalInput(), l, DesignSituation.EQU).Governing;
                Assert.Equal(CheckStatus.Blocked, g.Result.Status);
                Assert.Contains("not accounted", g.Result.Reason);
            }
        }

        [Fact]
        public void Legitimate_uplift_and_overturning_are_evaluated_without_contact_equilibrium()
        {
            // net tension with an eccentric moment: no compression-only contact, actions fully accounted
            var l = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -200, action: B4.Act(-200, my: 100)));
            Assert.False(l.IsValid);
            Assert.True(l.ActionsAccounted);
            Assert.Equal(ContactStatus.NoCompression, l.Contact!.Status);
            var eq = Geo(GeotechnicalChecks.Overturning, B4.Stb(), l, DesignSituation.EQU);
            Assert.Equal(4, eq.Details.Count);
            var px = eq.Details.First(d => d.Location.Contains("x = +L/2"));
            Assert.Equal(0, px.Value("contact_valid"), 12);
            Assert.Equal(200 * 1.5 + 100, px.Value("E_dst"), 9);       // tension lever + concurrent moment, signs preserved
            Assert.Equal(0.9 * 112.5 * 1.5, px.Value("E_stb"), 9);            // R1-T3e: self-weight × γ_G,stb 0.9 (was × 1.0)
            Assert.Equal(CheckStatus.Fail, px.Result.Status);
            var mx = eq.Details.First(d => d.Location.Contains("x = −L/2"));
            Assert.Equal(200 * 1.5, mx.Value("E_dst"), 9);
            Assert.Equal(0.9 * 112.5 * 1.5 + 100, mx.Value("E_stb"), 9);      // R1-T3e (was 112.5 × 1.5 + 100)
            var up = Geo(GeotechnicalChecks.Uplift, B4.Stb(), l, DesignSituation.EQU).Governing;
            Assert.Equal(200, up.Value("V_dst"), 9);
            Assert.Equal(0.9 * 112.5, up.Value("G_stb+R_d"), 9);               // R1-T3e (was 112.5)
            // factored weights are preserved: γG = 0.9 on the self-weight
            var lf = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -50, gG: 0.9));
            Assert.Equal(0.9 * 112.5, Geo(GeotechnicalChecks.Uplift, B4.Stb(), lf, DesignSituation.EQU).Governing.Value("G_stb+R_d"), 9);
            // R1-T3e: a combination factor already below γ_G,stb is kept, min(γ_G, γ_G,stb); γG = 0.8 on the self-weight
            var l8 = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -50, gG: 0.8));
            Assert.Equal(0.8 * 112.5, Geo(GeotechnicalChecks.Uplift, B4.Stb(), l8, DesignSituation.EQU).Governing.Value("G_stb+R_d"), 9);
        }

        [Fact]
        public void Non_finite_intermediates_block_instead_of_throwing()
        {
            // horizontal actions whose squares overflow: H_d is computed by scaled hypot (finite) and the result is a FAIL, not an exception
            var big = B4.Total(2000, hx: 1e200, hy: 1e200);
            var s = Geo(GeotechnicalChecks.Sliding, new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.3 }, big, DesignSituation.ULS).Governing;
            Assert.Equal(CheckStatus.Fail, s.Result.Status);
            Assert.Equal(1.0, s.Value("H_d") / (Math.Sqrt(2) * 1e200), 12);
            // moment sums that overflow block
            var huge = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 1.5e308, inclWeight: true, action: B4.Act(1.5e308)));
            var e = Geo(GeotechnicalChecks.Overturning, new GeotechnicalInput(), huge, DesignSituation.EQU);
            Assert.All(e.Details, d => Assert.Equal(CheckStatus.Blocked, d.Result.Status));
            // non-finite / invalid resistance inputs
            var l = B4.Total(2000, hx: 250);
            foreach (var bad in new[] { double.NaN, double.PositiveInfinity, 0, -0.1 })
            {
                Assert.Equal(CheckStatus.Blocked, Geo(GeotechnicalChecks.Sliding, new GeotechnicalInput { DesignInterfaceFrictionTanDelta = bad }, l, DesignSituation.ULS).Governing.Result.Status);
                Assert.Equal(CheckStatus.Blocked, Geo(GeotechnicalChecks.BearingUls, new GeotechnicalInput { UlsDesignBearingResistanceKPa = bad }, l, DesignSituation.ULS).Governing.Result.Status);
                Assert.Equal(CheckStatus.Blocked, Geo(GeotechnicalChecks.BearingSls, new GeotechnicalInput { AllowablePressureKPa = bad, AllowableBasis = AllowableBasis.Gross }, l, DesignSituation.SLS).Governing.Result.Status);
            }
            // ULS resistance overflow (q_Rd·A′) blocks
            Assert.Contains("Non-finite", Geo(GeotechnicalChecks.BearingUls, new GeotechnicalInput { UlsDesignBearingResistanceKPa = 1e308 }, l, DesignSituation.ULS).Governing.Result.Reason);
        }

        [Fact]
        public void Declared_passive_and_uplift_resistance_require_provenance_and_are_traced_as_declared()
        {
            var l = B4.Total(2000, hx: 250);
            var noProv = new GeotechnicalInput { DesignInterfaceFrictionTanDelta = 0.1, DesignPassiveResistanceKN = 100, PassiveResistanceJustification = "embedment justified" };
            Assert.Contains("provenance", Geo(GeotechnicalChecks.Sliding, noProv, l, DesignSituation.ULS).Governing.Result.Reason);
            noProv.PassiveResistanceProvenance = "GR-01 §5";
            var ok = Geo(GeotechnicalChecks.Sliding, noProv, l, DesignSituation.ULS).Governing;
            Assert.Contains("DECLARED", ok.Trace.First(t => t.Symbol == "R_p,d").Expression);
            Assert.Equal(CheckStatus.Blocked, B4.Gated(ok));                    // P12: declared inputs never become verified resistance
            var t = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -200));
            var u = B4.Stb(new GeotechnicalInput { UpliftAdditionalResistanceKN = 100, UpliftAdditionalResistanceJustification = "anchors" });
            Assert.Contains("provenance", Geo(GeotechnicalChecks.Uplift, u, t, DesignSituation.EQU).Governing.Result.Reason);
            u.UpliftAdditionalResistanceProvenance = "AD-01";
            var uu = Geo(GeotechnicalChecks.Uplift, u, t, DesignSituation.EQU).Governing;
            Assert.Contains("DECLARED", uu.Trace.First(x => x.Symbol == "R_d").Expression);
            Assert.Equal(CheckStatus.NotVerified, uu.Result.Status);            // screening basis
        }

        [Fact]
        public void RC03_keeps_diagnostics_but_never_passes_and_failures_remain_failures()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            var ok = Flexure.Evaluate(loads, B3.Col(0.6), B4_FlexureTests.Layout(600, 60, 20, 150), Stress.Megapascals(30), B3.Seed);
            Assert.All(ok.Flexure.Details, d =>
            {
                Assert.Equal(CheckStatus.NotVerified, d.Result.Status);
                Assert.True(d.Value("M_Rd") > 0);
                Assert.True(d.Value("A_s,req") > 0);
                Assert.Equal(3, d.Value("final_pass_prerequisites_open"));
            });
            var light = Flexure.Evaluate(loads, B3.Col(0.6), B4_FlexureTests.Layout(600, 60, 12, 250), Stress.Megapascals(30), B3.Seed);
            Assert.Equal(CheckStatus.Fail, light.Flexure.Governing.Result.Status);
            // eccentric column: the near face falls outside the plan edge region → that section is BLOCKED, the others computed
            var edge = Flexure.Evaluate(loads, B3.Col(0.6, 1.2), B4_FlexureTests.Layout(600, 60, 20, 150), Stress.Megapascals(30), B3.Seed);
            Assert.Equal(CheckStatus.Blocked, edge.Flexure.Details.First(d => d.Location.StartsWith("X+")).Result.Status);
            Assert.NotEqual(CheckStatus.Blocked, edge.Flexure.Details.First(d => d.Location.StartsWith("X−")).Result.Status);   // long cantilever still computed
            Assert.Equal(CheckStatus.Blocked, edge.Flexure.Governing.Result.Status);
        }
    }
}
