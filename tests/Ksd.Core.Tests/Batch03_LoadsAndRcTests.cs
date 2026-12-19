using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Contact;
using Ksd.Engineering.Loads;
using Xunit;

namespace Ksd.Core.Tests
{
    internal static class B3
    {
        /// <summary>EV-04 C fixture: tension steel declared fully anchored beyond every section (l_bd = 0, no end cover): all provided steel counted.</summary>
        public static readonly ShearSteelAnchorage Anchored = new ShearSteelAnchorage(0, 0, 0, "fixture: steel declared anchored beyond the section");
        public static readonly CodeProfile Seed = EthEc2015.Seed();

        public static FoundationLoadInput Pad(double L, double B, double h, double Df, double N, double gc = 25, double? gSoil = null,
            double gG = 1.0, bool inclWeight = false, bool inclBackfill = false, PointAction? action = null, StemFootprint? stem = null)
        {
            return new FoundationLoadInput
            {
                LoadCaseId = "LC-TEST", L = Length.Metres(L), B = Length.Metres(B), Thickness = Length.Metres(h), FoundingDepth = Length.Metres(Df),
                ConcreteUnitWeight = gc, ConcreteUnitWeightSource = "test fixture", BackfillUnitWeight = gSoil,
                StructuralAction = action ?? new PointAction(Point3.Origin, new ForceVector(0, 0, -N), new MomentVector(0, 0, 0), "column"),
                PermanentFactor = gG, SurchargeFactor = 1.0, UpliftFactor = 1.0,
                StructuralActionIncludesFoundationWeight = inclWeight, StructuralActionIncludesBackfill = inclBackfill,
                StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true, Stem = stem,
            };
        }

        public static void KN(double actual, double reference)
        {
            var c = ToleranceRegistry.Compare("TOL-T01", Force.Kilonewtons(actual), Force.Kilonewtons(reference));
            Assert.True(c.Outcome == ComparisonOutcome.Within, c.ToString());
        }

        public static void KPa(double actual, double reference)
        {
            var c = ToleranceRegistry.Compare("TOL-T01", Stress.Kilopascals(actual), Stress.Kilopascals(reference));
            Assert.True(c.Outcome == ComparisonOutcome.Within, c.ToString());
        }

        public static void U(double actual, double reference)
        {
            var c = ToleranceRegistry.CompareUtilization(actual, reference);
            Assert.True(c.Outcome == ComparisonOutcome.Within, c.ToString());
        }

        public static ColumnFootprint Col(double c, double x0 = 0, double y0 = 0) =>
            new ColumnFootprint(Length.Metres(c), Length.Metres(c), Length.Metres(x0), Length.Metres(y0));

        public static SlabReinforcement Reo(double dx, double dy, double asx, double asy) =>
            new SlabReinforcement(Length.Millimetres(dx), Length.Millimetres(dy), asx, asy);

        public const double Ø16at150 = Math.PI * 16 * 16 / 4 * 1000 / 150;   // 1340.412866 mm²/m
        public const double Ø20at150 = Math.PI * 20 * 20 / 4 * 1000 / 150;   // 2094.395102 mm²/m
    }

    /// <summary>Foundation load accounting (FD-03 ETD-02, E04 §3).</summary>
    public sealed class B3_LoadAccountingTests
    {
        [Fact]
        public void E04_dry_fixture_gross_net_and_structural_pressures()
        {
            // FD-03 E04 §3: 3×3 m, t = 0.5, Df = 1.5, γc 25, soil 18, N = 1800 kN; full-plan backfill (no stem).
            var i = B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18);
            i.NetBasis = NetPressureBasis.ComputedOriginalEffectiveOverburden;
            i.OriginalSoilUnitWeight = 18;
            var r = FoundationLoadAccounting.Evaluate(i);
            Assert.True(r.IsValid, r.Detail);
            B3.KN(r.Contributions.Single(c => c.Name.StartsWith("Foundation concrete")).CharacteristicKN, 112.5);
            B3.KN(r.Contributions.Single(c => c.Name.StartsWith("Backfill")).CharacteristicKN, 162);
            B3.KPa(r.GrossAveragePressure, 230.5);
            B3.KPa(r.GrossMaxPressure, 230.5);
            B3.KPa(r.NetReference!.Value, 27);
            B3.KPa(r.NetAveragePressure!.Value, 203.5);
            // structural pressure: gross minus distributed downward loads = 1800/9
            B3.KN(r.StructuralUpwardForce(-1.5, 1.5, -1.5, 1.5), 1800);
            Assert.Equal(ComparisonOutcome.Within, r.Contact!.Equilibrium!.Outcome);
        }

        [Fact]
        public void Stem_displaces_backfill_and_eccentric_stem_shifts_backfill_resultant()
        {
            var centred = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18,
                stem: new StemFootprint(Length.Metres(0.6), Length.Metres(0.6), Length.Metres(0), Length.Metres(0))));
            B3.KN(centred.Contributions.Single(c => c.Name.StartsWith("Backfill")).CharacteristicKN, 18 * 1.0 * (9 - 0.36));
            // stem and column at x = 0.6: backfill centroid x̄ = −0.36·0.6/8.64 = −0.025 m
            var act = new PointAction(new Point3(0.6, 0, 0), new ForceVector(0, 0, -1800), new MomentVector(0, 0, 0));
            var ecc = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18, action: act,
                stem: new StemFootprint(Length.Metres(0.6), Length.Metres(0.6), Length.Metres(0.6), Length.Metres(0))));
            Assert.True(ecc.IsValid, ecc.Detail);
            Assert.Equal(-0.025, ecc.Contributions.Single(c => c.Name.StartsWith("Backfill")).X, 12);
            var c = ToleranceRegistry.Compare("TOL-T01", ecc.ContactInput!.Qx, Moment.KilonewtonMetres(1800 * 0.6 - 0.025 * 155.52));
            Assert.True(c.Outcome == ComparisonOutcome.Within, c.ToString());
        }

        [Fact]
        public void Groundwater_total_stress_with_base_uplift_keeps_gross_pressure_consistent()
        {
            // water table 1.0 m below grade; base at 1.5 m -> hw = 0.5 m; γw = 9.81 (explicit input)
            var i = B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18);
            i.BackfillSaturatedUnitWeight = 20; i.WaterTableDepth = Length.Metres(1.0); i.WaterUnitWeight = 9.81;
            i.NetBasis = NetPressureBasis.ComputedOriginalEffectiveOverburden; i.OriginalSoilUnitWeight = 18; i.OriginalSoilSaturatedUnitWeight = 20;
            var r = FoundationLoadAccounting.Evaluate(i);
            Assert.True(r.IsValid, r.Detail);
            B3.KN(r.UpliftKN, 9.81 * 0.5 * 9);
            B3.KPa(r.BaseWaterPressure, 4.905);
            B3.KN(r.EffectiveVerticalKN, 1800 + 112.5 + 162 - 44.145);
            B3.KPa(r.GrossAveragePressure, 230.5);                       // total stress: effective + water = total weight / area
            B3.KPa(r.NetReference!.Value, 18 * 1.0 + 20 * 0.5 - 9.81 * 0.5);   // σ'v0 = 23.095
            B3.KPa(r.NetAveragePressure!.Value, (1800 + 112.5 + 162 - 44.145) / 9 - 23.095);
            B3.KN(r.StructuralUpwardForce(-1.5, 1.5, -1.5, 1.5), 1800);  // structural equilibrium unchanged by water

            // water table inside the backfill: dw = 0.6 -> 0.6 m moist + 0.4 m saturated backfill; hw = 0.9
            i.WaterTableDepth = Length.Metres(0.6);
            var r2 = FoundationLoadAccounting.Evaluate(i);
            B3.KN(r2.Contributions.Single(c => c.Name.StartsWith("Backfill")).CharacteristicKN, (18 * 0.6 + 20 * 0.4) * 9);
            B3.KPa(r2.BaseWaterPressure, 9.81 * 0.9);
        }

        [Fact]
        public void Weights_already_in_the_structural_action_are_not_added_twice_but_still_load_the_slab()
        {
            var r = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18, inclWeight: true, inclBackfill: true));
            Assert.True(r.IsValid, r.Detail);
            Assert.All(r.Contributions.Where(c => c.Name.StartsWith("Foundation") || c.Name.StartsWith("Backfill")), c => Assert.False(c.AddedToResultant));
            B3.KN(r.EffectiveVerticalKN, 1800);
            B3.KPa(r.SlabDownwardPressure, 12.5);
            B3.KPa(r.BackfillDownwardPressure, 18);
            B3.KN(r.StructuralUpwardForce(-1.5, 1.5, -1.5, 1.5), 1800 - 274.5);   // column load net of the included weights
        }

        [Fact]
        public void Factors_from_the_combination_are_applied_to_weights_C04_F01()
        {
            // C04 F01: 3×3, h = 0.6, surface footing, ULS N = 2700, self-weight 135 kN × 1.35 -> gross 320.25, structural 300 kPa
            var r = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            Assert.True(r.IsValid, r.Detail);
            B3.KPa(r.GrossAveragePressure, 320.25);
            B3.KN(r.StructuralUpwardForce(-1.5, 1.5, -1.5, 1.5) / 9, 300);
        }

        [Fact]
        public void Horizontal_force_lever_arm_reaches_the_founding_plane_through_D4()
        {
            var act = new PointAction(new Point3(0, 0, 1.5), new ForceVector(50, 0, -1800), new MomentVector(0, 0, 0));
            var r = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 1800, action: act));
            var c = ToleranceRegistry.Compare("TOL-T01", r.ContactInput!.Qx, Moment.KilonewtonMetres(75));   // My = z·Fx
            Assert.True(c.Outcome == ComparisonOutcome.Within, c.ToString());
        }

        [Fact]
        public void Contributions_sum_to_the_resultant_and_contact_is_in_equilibrium()
        {
            var i = B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18);
            i.BackfillSaturatedUnitWeight = 20; i.WaterTableDepth = Length.Metres(1.0); i.WaterUnitWeight = 9.81; i.Surcharge = 10;
            var r = FoundationLoadAccounting.Evaluate(i);
            B3.KN(r.Contributions.Where(c => c.AddedToResultant).Sum(c => c.DesignKN), r.EffectiveVerticalKN);
            Assert.Equal(ComparisonOutcome.Within, r.Contact!.Equilibrium!.Outcome);
            Assert.NotEmpty(r.Assumptions);
        }

        [Fact]
        public void Net_pressure_is_not_reported_without_a_reference_basis()
        {
            var r = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18));
            Assert.Null(r.NetMaxPressure);
            Assert.Contains("NOT AVAILABLE", r.NetBasisNote);
            var s = B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18);
            s.NetBasis = NetPressureBasis.Supplied; s.SuppliedNetReference = 30;
            B3.KPa(FoundationLoadAccounting.Evaluate(s).NetAveragePressure!.Value, 230.5 - 30);
        }

        [Fact]
        public void Invalid_inputs_are_rejected_with_reasons()
        {
            Assert.False(FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.4, 1800)).IsValid);            // Df < h
            Assert.False(FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 1800)).IsValid);            // backfill weight missing
            var noFlags = B3.Pad(3, 3, 0.5, 0.5, 1800); noFlags.StructuralActionIncludesFoundationWeight = null;
            Assert.Contains("double counting", FoundationLoadAccounting.Evaluate(noFlags).Detail);
            var noGw = B3.Pad(3, 3, 0.5, 1.5, 1800, gSoil: 18); noGw.WaterTableDepth = Length.Metres(1.2); noGw.BackfillSaturatedUnitWeight = 20;
            Assert.Contains("water", FoundationLoadAccounting.Evaluate(noGw).Detail);
            var noFactor = B3.Pad(3, 3, 0.5, 0.5, 1800); noFactor.PermanentFactor = double.NaN;
            Assert.False(FoundationLoadAccounting.Evaluate(noFactor).IsValid);
            Assert.False(FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 1800,
                stem: new StemFootprint(Length.Metres(0.6), Length.Metres(0.6), Length.Metres(1.3), Length.Metres(0)))).IsValid);  // stem outside
            var notUplift = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -10));                // self-weight 112.5 kN outweighs 10 kN tension
            Assert.True(notUplift.IsValid, notUplift.Detail);
            var uplift = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, -200));                  // net tension −87.5 kN
            Assert.False(uplift.IsValid);
            Assert.Contains("NoCompression", uplift.Detail);
        }
    }

    /// <summary>One-way shear screening (CES 149 §6.2.2; FD-03 E06 §4, V09, C04 F01).</summary>
    public sealed class B3_OneWayShearTests
    {
        [Fact]
        public void V09_E06_strip_fixture_shear_fails_screening()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 2700));
            var r = OneWayShear.Evaluate(loads, B3.Col(0.6), B3.Reo(432, 432, B3.Ø16at150, B3.Ø16at150), Stress.Megapascals(30), B3.Seed);
            var g = r.Governing!;
            B3.KN(g.Value("V_Ed") / 3, 230.4);                 // per metre (FD-03 V09)
            B3.KN(g.Value("V_Rd,c") / 3, 183.248292);          // per metre (FD-03 V09)
            Assert.Equal(CheckStatus.Fail, g.Result.Status);
            Assert.Equal(230.4 / 183.248292, g.Result.Utilization!.Value.Value, 6);
            Assert.Equal(4, r.Sections.Count);
        }

        [Fact]
        public void C04_F01_both_directions_and_governing_section()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            // C04 historical basis: all tension steel counted; EV-04 C requires that to be declared (fixture anchorage, l_bd = 0)
            var r = OneWayShear.Evaluate(loads, B3.Col(0.6), B3.Reo(530, 510, B3.Ø20at150, B3.Ø20at150), Stress.Megapascals(30), B3.Seed, B3.Anchored);
            var x = r.Sections.First(s => s.Location.StartsWith("X+"));
            var y = r.Sections.First(s => s.Location.StartsWith("Y+"));
            B3.KN(x.Value("V_Ed") / 3, 300 * (1.2 - 0.53));    // 201.0 kN/m
            B3.KN(y.Value("V_Ed") / 3, 300 * (1.2 - 0.51));    // 207.0 kN/m
            Assert.Equal(234.1, x.Value("V_Rd,c") / 3, 1);     // C04 table (stated to 0.1 kN/m)
            Assert.Equal(229.9, y.Value("V_Rd,c") / 3, 1);
            Assert.StartsWith("Y", r.Governing!.Location);      // smaller d governs
            Assert.Equal(CheckStatus.Pass, r.Governing.Result.Status);
        }

        [Fact]
        public void Partial_contact_pressure_field_is_integrated_and_high_side_governs()
        {
            // V01 field (no weights added: included flag), 0.4 m column, d = 0.4: hand integration of q = 192(x+1) kPa
            var act = new PointAction(Point3.Origin, new ForceVector(0, 0, -1800), new MomentVector(0, 1200, 0));
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 1800, inclWeight: true, action: act));
            Assert.Equal(ContactStatus.PartialContact, loads.Contact!.Status);
            var r = OneWayShear.Evaluate(loads, B3.Col(0.4), B3.Reo(400, 400, B3.Ø16at150, B3.Ø16at150), Stress.Megapascals(30), B3.Seed);
            double wSlab = 12.5;
            B3.KN(r.Sections.First(s => s.Location.StartsWith("X+")).Value("V_Ed"), 3 * 192 * (2.5 * 2.5 - 1.6 * 1.6) / 2 - wSlab * 0.9 * 3);
            B3.KN(r.Sections.First(s => s.Location.StartsWith("X−")).Value("V_Ed"), 3 * 192 * (0.4 * 0.4) / 2 - wSlab * 0.9 * 3);   // slab weight acts on the separated part too
            Assert.StartsWith("X+", r.Governing!.Location);
        }

        [Fact]
        public void Section_beyond_the_edge_has_no_demand()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(1.2, 1.2, 0.6, 0.6, 400));
            var r = OneWayShear.Evaluate(loads, B3.Col(0.4), B3.Reo(500, 500, B3.Ø16at150, B3.Ø16at150), Stress.Megapascals(30), B3.Seed);
            Assert.All(r.Sections, s => Assert.Equal(0.0, s.Value("V_Ed")));
            Assert.All(r.Sections, s => Assert.Equal(CheckStatus.NotVerified, s.Result.Status));   // no shear plane inside: never PASS
            Assert.Equal(CheckStatus.NotVerified, r.Governing!.Result.Status);
        }

        [Fact]
        public void Unresolved_profile_parameter_blocks_and_gate_prevents_final_pass()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            var noP07 = new CodeProfile(B3.Seed.ProfileId, "test-pending-P07", B3.Seed.Jurisdiction, B3.Seed.Parameters.Select(p => p.Id == "P07"
                ? new ParameterRecord("P07", p.Name, null, p.Unit, p.Standard, p.Clause, SourceType.PendingDecision, "test", pendingDecisionId: "PD-TEST")
                : p));
            var blocked = OneWayShear.Evaluate(loads, B3.Col(0.6), B3.Reo(530, 510, B3.Ø20at150, B3.Ø20at150), Stress.Megapascals(30), noP07);
            Assert.Equal(CheckStatus.Blocked, blocked.Governing!.Result.Status);
            var ok = OneWayShear.Evaluate(loads, B3.Col(0.6), B3.Reo(530, 510, B3.Ø20at150, B3.Ø20at150), Stress.Megapascals(30), B3.Seed, B3.Anchored);
            var gated = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, ok.Governing!.Result, B3.Seed);
            Assert.Equal(CheckStatus.NotVerified, gated.Status);           // provisional P03/P07/P08: no final PASS
            Assert.Equal(CheckStatus.Pass, gated.Underlying.Status);
        }
    }

    /// <summary>Concentric punching screening (CES 149 §6.4.4; FD-03 E05, C04, V08).</summary>
    public sealed class B3_ConcentricPunchingTests
    {
        [Fact]
        public void E05_benchmark()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 2700));
            var r = ConcentricPunching.Evaluate(loads, B3.Col(0.6), B3.Reo(500, 500, 2000, 2000), Stress.Megapascals(30), B3.Seed);
            B3.U(r.Punching.Result.Utilization!.Value.Value, 0.803369);
            Assert.Equal(0.507746, r.Punching.Value("a*"), 4);
            Assert.Equal(0.448487, r.Punching.Value("v_Rd,c,base"), 6);
            B3.KPa(r.Punching.Value("q_struct"), 300);
        }

        [Fact]
        public void C04_F01_benchmark_and_face_demand()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700, gG: 1.35));
            var r = ConcentricPunching.Evaluate(loads, B3.Col(0.6), B3.Reo(530, 510, B3.Ø20at150, B3.Ø20at150), Stress.Megapascals(30), B3.Seed);
            B3.U(r.Punching.Result.Utilization!.Value.Value, 0.746626);
            Assert.Equal(0.507744, r.Punching.Value("a*"), 4);
            Assert.Equal(0.004028, r.Punching.Value("rho_l"), 6);
            Assert.Equal(1.620174, r.Punching.Value("k"), 6);
            Assert.Equal(2700 / (2.4 * 0.52) / 1000, r.Face.Value("v_Ed,0"), 9);   // 2.1635 MPa
            Assert.Equal(CheckStatus.Blocked, r.Face.Result.Status);
            Assert.Contains("P10", r.Face.Result.Reason);   // DR-01 (PD-1) coefficient unresolved in the seed
        }

        [Fact]
        public void C04_F04_per_column_fixture_on_an_equivalent_isolated_pad()
        {
            // Same P = 1200 kN, structural q = 114.285714 kPa, d = (530 + 510)/2, Ø20/150, C30: isolated pad 3.5 × 3 m (A = 10.5 m²).
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3.5, 3, 0.6, 0.6, 1200));
            var r = ConcentricPunching.Evaluate(loads, B3.Col(0.6), B3.Reo(530, 510, B3.Ø20at150, B3.Ø20at150), Stress.Megapascals(30), B3.Seed);
            B3.KPa(r.Punching.Value("q_struct"), 1200 / 10.5);
            B3.U(r.Punching.Result.Utilization!.Value.Value, 0.350104);
            Assert.Equal(0.550311, r.Punching.Value("a*"), 4);
        }

        [Fact]
        public void V08_single_perimeter()
        {
            double u = ConcentricPunching.UtilizationAt(0.4, 0.6, 0.6, 0.4, 0.005, 30, 2700, 300, 1.5, 0.18);
            B3.U(u, 1.084305729);
            Assert.Equal(1.084305729, u, 8);
        }

        [Fact]
        public void Backfill_and_stem_are_handled_and_relief_over_the_whole_plan_returns_the_column_load()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 1.5, 2700, gSoil: 18,
                stem: new StemFootprint(Length.Metres(0.6), Length.Metres(0.6), Length.Metres(0), Length.Metres(0))));
            Assert.True(loads.IsValid, loads.Detail);
            B3.KN(loads.StructuralUpwardForce(-1.5, 1.5, -1.5, 1.5), 2700);
            var r = ConcentricPunching.Evaluate(loads, B3.Col(0.6), B3.Reo(500, 500, 2000, 2000), Stress.Megapascals(30), B3.Seed);
            double qOut = (2700 + 112.5 + 155.52) / 9 - 12.5 - 18;                 // outside the stem
            B3.KPa(r.Punching.Value("q_struct"), qOut);
            double a = r.Punching.Value("a*"), A = 0.36 + 2.4 * a + Math.PI * a * a;
            B3.KN(r.Punching.Value("dV_Ed(a*)"), qOut * A + 18 * 0.36);            // no backfill on the stem area
        }

        [Fact]
        public void Out_of_scope_cases_are_blocked()
        {
            var ecc = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 2700,
                action: new PointAction(Point3.Origin, new ForceVector(0, 0, -2700), new MomentVector(0, 1800, 0))));
            // R1-T2 (P1): a moment or a near edge no longer blocks; partial contact (e ≈ 0.6 m > L/6) does
            Assert.Equal(CheckStatus.Blocked, ConcentricPunching.Evaluate(ecc, B3.Col(0.6), B3.Reo(500, 500, 2000, 2000), Stress.Megapascals(30), B3.Seed).Punching.Result.Status);
            var edge = FoundationLoadAccounting.Evaluate(B3.Pad(1.6, 1.6, 0.5, 0.5, 900));
            var e = ConcentricPunching.Evaluate(edge, B3.Col(0.4), B3.Reo(400, 400, 2000, 2000), Stress.Megapascals(30), B3.Seed);
            Assert.NotNull(e.Punching.Result.Utilization);                       // perimeters that reach an edge are evaluated (Fig. 6.15)
            var offCol = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 2700));
            Assert.Equal(CheckStatus.Blocked, ConcentricPunching.Evaluate(offCol, B3.Col(0.6, 0.3), B3.Reo(500, 500, 2000, 2000), Stress.Megapascals(30), B3.Seed).Punching.Result.Status);
        }

        [Fact]
        public void Gate_keeps_punching_provisional_and_face_blocked()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.5, 0.5, 2700));
            var r = ConcentricPunching.Evaluate(loads, B3.Col(0.6), B3.Reo(500, 500, 2000, 2000), Stress.Megapascals(30), B3.Seed);
            Assert.Equal(CheckStatus.NotVerified, ProfileGate.Apply(CheckDefinitionRegistry.Controlled, r.Punching.Result, B3.Seed).Status);
            Assert.Equal(CheckStatus.Blocked, ProfileGate.Apply(CheckDefinitionRegistry.Controlled, r.Face.Result, B3.Seed).Status);
            Assert.Equal(6, r.Samples.Count);
            Assert.True(r.Samples.Take(5).All(s => s.U <= r.Punching.Result.Utilization!.Value.Value + 1e-12));
        }
    }

    /// <summary>Batch 03 corrections: RC06 load basis, RC04/RC06 input validation.</summary>
    public sealed class B3_CorrectionTests
    {
        private static readonly SlabReinforcement Reo500 = B3.Reo(500, 500, 2000, 2000);
        private static readonly Stress C30 = Stress.Megapascals(30);

        private static StemFootprint Stem06() => new StemFootprint(Length.Metres(0.6), Length.Metres(0.6), Length.Metres(0), Length.Metres(0));

        private static FoundationLoadInput Buried(double N, bool inclW, bool inclB, double? wt = null)
        {
            var i = B3.Pad(3, 3, 0.5, 1.5, N, gSoil: 18, inclWeight: inclW, inclBackfill: inclB, stem: Stem06(), gG: 1.35);
            i.BackfillSaturatedUnitWeight = 20; i.WaterUnitWeight = 9.81;
            if (wt.HasValue) i.WaterTableDepth = Length.Metres(wt.Value);
            i.Surcharge = 10; i.SurchargeFactor = 1.5;
            return i;
        }

        private static (double Wc, double Wb, double Ws) DesignWeights(double? wt)
        {
            double hbAbove = wt.HasValue ? Math.Min(1.0, wt.Value) : 1.0, hbBelow = 1.0 - hbAbove;
            return (1.35 * 25 * 9 * 0.5, 1.35 * (18 * hbAbove + 20 * hbBelow) * (9 - 0.36), 1.5 * 10 * (9 - 0.36));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(1.2)]     // groundwater 0.3 m above the founding plane: saturated backfill + base uplift
        public void Punching_is_identical_whether_weights_are_excluded_or_included_in_the_imported_action(double? wt)
        {
            const double Ncol = 2700;
            var (Wc, Wb, Ws) = DesignWeights(wt);
            var cases = new[]
            {
                Buried(Ncol, false, false, wt),
                Buried(Ncol + Wc, true, false, wt),
                Buried(Ncol + Wc + Wb, true, true, wt),
            };
            var results = cases.Select(c =>
            {
                var loads = FoundationLoadAccounting.Evaluate(c);
                Assert.True(loads.IsValid, loads.Detail);
                B3.KN(loads.ColumnLoadKN, Ncol);
                B3.KN(loads.StructuralUpwardForce(-1.5, 1.5, -1.5, 1.5), loads.ColumnLoadKN);   // relief basis = column basis
                return ConcentricPunching.Evaluate(loads, B3.Col(0.6), Reo500, C30, B3.Seed);
            }).ToList();
            foreach (var r in results)
            {
                B3.KN(r.Punching.Value("V_Ed"), Ncol);
                B3.KN(r.Punching.Value("dV_Ed(a*)"), results[0].Punching.Value("dV_Ed(a*)"));
                B3.U(r.Punching.Result.Utilization!.Value.Value, results[0].Punching.Result.Utilization!.Value.Value);
                Assert.Equal(Ncol / (2.4 * 0.5) / 1000, r.Face.Value("v_Ed,0"), 9);     // face demand on the column force
            }
            Assert.Equal(Ncol, results[1].Punching.Value("N_imported") - Wc, 6);   // imported action carried in the trace
        }

        [Fact]
        public void Groundwater_does_not_change_the_column_basis_and_relief_is_not_double_counted()
        {
            var dry = FoundationLoadAccounting.Evaluate(Buried(2700, false, false));
            var wet = FoundationLoadAccounting.Evaluate(Buried(2700, false, false, 1.2));
            var pd = ConcentricPunching.Evaluate(dry, B3.Col(0.6), Reo500, C30, B3.Seed);
            var pw = ConcentricPunching.Evaluate(wet, B3.Col(0.6), Reo500, C30, B3.Seed);
            // Uniform pressure field: relief over A(a) = (N_col / A_plan)·A(a) + w_bf·A_stem (stem carries no backfill/surcharge)
            foreach (var (loads, p) in new[] { (dry, pd), (wet, pw) })
            {
                double a = p.Punching.Value("a*"), A = 0.36 + 2.4 * a + Math.PI * a * a;
                double wOut = loads.BackfillDownwardPressure + loads.SurchargeDownwardPressure;
                B3.KN(p.Punching.Value("dV_Ed(a*)"), (2700 - wOut * 0.36) / 9 * A + wOut * 0.36);
            }
        }

        [Theory]
        [InlineData(100, true)]     // imported 100 kN includes 151.875 kN design self-weight: column in tension
        [InlineData(0, false)]      // zero column force
        public void Non_compressive_column_force_blocks_punching(double N, bool inclW)
        {
            var i = B3.Pad(3, 3, 0.5, 0.5, N, inclWeight: inclW, gG: 1.35);
            var loads = FoundationLoadAccounting.Evaluate(i);
            if (!loads.IsValid) { Assert.Contains("NoCompression", loads.Detail); return; }
            Assert.True(loads.ColumnLoadKN <= 0);
            var r = ConcentricPunching.Evaluate(loads, B3.Col(0.6), Reo500, C30, B3.Seed);
            Assert.Equal(CheckStatus.Blocked, r.Punching.Result.Status);
            Assert.Equal(CheckStatus.Blocked, r.Face.Result.Status);
            Assert.Contains("not compressive", r.Punching.Result.Reason);
        }

        public static TheoryData<string, double, double, double, double, double, double> InvalidInputs => new TheoryData<string, double, double, double, double, double, double>
        {
            // reason fragment, col, x0, dX(mm), dY(mm), As, fck
            { "within the foundation plan", 0.6, 1.3, 500, 500, 2000, 30 },
            { "Column dimensions", 0, 0, 500, 500, 2000, 30 },
            { "Effective depths", 0.6, 0, 0, 500, 2000, 30 },
            { "Effective depths", 0.6, 0, 500, -10, 2000, 30 },
            { "exceed the foundation thickness", 0.6, 0, 650, 500, 2000, 30 },
            { "Reinforcement areas", 0.6, 0, 500, 500, 0, 30 },
            { "Reinforcement areas", 0.6, 0, 500, 500, double.NaN, 30 },
            { "Reinforcement areas", 0.6, 0, 500, 500, double.PositiveInfinity, 30 },
            { "fck", 0.6, 0, 500, 500, 2000, 0 },
        };

        [Theory]
        [MemberData(nameof(InvalidInputs))]
        public void Invalid_geometry_or_material_inputs_block_RC04_and_RC06(string reason, double c, double x0, double dx, double dy, double As, double fck)
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700));
            Assert.True(loads.IsValid);
            var col = B3.Col(c, x0);
            var reo = B3.Reo(dx, dy, As, 2000);
            var shear = OneWayShear.Evaluate(loads, col, reo, Stress.Megapascals(fck), B3.Seed);
            Assert.Equal(CheckStatus.Blocked, shear.Governing!.Result.Status);
            Assert.Contains(reason, shear.Governing.Result.Reason);
            Assert.Single(shear.Sections);
            var punch = ConcentricPunching.Evaluate(loads, col, reo, Stress.Megapascals(fck), B3.Seed);
            Assert.Equal(CheckStatus.Blocked, punch.Punching.Result.Status);
            Assert.Contains(reason, punch.Punching.Result.Reason);
        }

        [Fact]
        public void Column_at_the_plan_edge_is_accepted_within_tolerance()
        {
            var loads = FoundationLoadAccounting.Evaluate(B3.Pad(3, 3, 0.6, 0.6, 2700));
            var r = OneWayShear.Evaluate(loads, B3.Col(0.6, 1.2), B3.Reo(530, 510, B3.Ø20at150, B3.Ø20at150), C30, B3.Seed);
            Assert.NotEqual(CheckStatus.Blocked, r.Governing!.Result.Status);
            Assert.Equal(4, r.Sections.Count);
        }

        [Theory]
        [InlineData(0.0, 2700)]        // a = 0
        [InlineData(0.81, 2700)]       // a > 2d
        [InlineData(0.4, 0)]           // zero column force
        [InlineData(0.4, -100)]        // tension
        [InlineData(0.4, double.NaN)]
        public void UtilizationAt_rejects_invalid_arguments(double a, double n)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ConcentricPunching.UtilizationAt(a, 0.6, 0.6, 0.4, 0.005, 30, n, 300, 1.5, 0.18));
        }
    }
}
