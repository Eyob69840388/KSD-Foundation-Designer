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
    internal static class B11
    {
        public static F02WallFootingModel F02(string id, double t, double nSls, CodeProfile profile) => new F02WallFootingModel
        {
            FootingRef = id, L = Length.Metres(3), B = Length.Metres(2), Thickness = Length.Metres(0.6),
            WallLength = Length.Metres(3.0), WallThickness = Length.Metres(t),
            Layout = B8.Lay(600, new BarLayer(16, 150), new BarLayer(16, 150)), Fck = Stress.Megapascals(30), Profile = profile,
            Combinations = new[] { new FootingCombination(B8.P("SLS", nSls, 1), DesignSituation.SLS, SlsCombinationType.QuasiPermanent), new FootingCombination(B8.P("ULS", nSls * 1.4, 1.35), DesignSituation.ULS) },
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 },
            Detailing = B8.Det(), Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" },
            WallLocalizedLoading = WallLocalizedLoading.NoneDeclared, WallLocalizedLoadingJustification = "uniform wall load, no openings (test)",
        };

        public static F01ColumnFootingModel F01Moment(string id, double c, double n, double my, CodeProfile profile, double gk = 0)
        {
            var m = B8.F01(id, c, n, ("ULS", n * 1.4)); m.Profile = profile;
            m.Combinations = m.Combinations.Select(k =>
            {
                var i = k.Input;
                var a = new PointAction(Point3.Origin, i.StructuralAction.F, new MomentVector(0, my * (k.Situation == DesignSituation.SLS ? 1 : 1.4), 0), "support");
                return new FootingCombination(new FoundationLoadInput
                {
                    LoadCaseId = i.LoadCaseId, L = i.L, B = i.B, Thickness = i.Thickness, FoundingDepth = i.FoundingDepth, ConcreteUnitWeight = i.ConcreteUnitWeight,
                    ConcreteUnitWeightSource = i.ConcreteUnitWeightSource, BackfillUnitWeight = i.BackfillUnitWeight, StructuralAction = a,
                    PermanentFactor = i.PermanentFactor, SurchargeFactor = i.SurchargeFactor, UpliftFactor = i.UpliftFactor,
                    StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
                    ColumnPermanentCharacteristicKN = gk > 0 ? gk : (double?)null, ColumnPermanentProvenance = gk > 0 ? "test" : null,
                }, k.Situation);
            }).ToArray();
            return m;
        }
    }

    /// <summary>Batch 11A priority 2: production sizing dependency preflight (no gate bypass).</summary>
    public sealed class B11A_PreflightTests
    {
        private static SizingPreferences Pref() => new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 3500, MaxBMm = 3500, MaxThicknessMm = 900 };

        [Fact]
        public void Seed_profile_F01_returns_blocked_immediately_with_exact_dependencies()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100)); m.Profile = B3.Seed;
            var sw = Stopwatch.StartNew();
            var r = FootingSizer.Size(m, Pref());
            Assert.True(sw.ElapsedMilliseconds < 2000);
            Assert.Equal(SizingOutcome.Blocked, r.Outcome);
            Assert.Null(r.Best);
            Assert.False(r.OptimalityEstablished);
            Assert.Equal(1, r.PipelineEvaluations);                                       // one probe, no search
            var d = r.BlockingDependencies.ToDictionary(x => x.CheckId);
            Assert.Equal(new[] { "P12" }, d[GeotechnicalChecks.BearingUls].Parameters);
            Assert.Equal(new[] { "P12" }, d[GeotechnicalChecks.Sliding].Parameters);
            Assert.Contains("P10", d[ConcentricPunching.FaceCheckId].Parameters);
            Assert.Contains("[PD-2]", d[GeotechnicalChecks.BearingUls].Descriptions.Single());
            Assert.Contains(r.Messages, x => x.StartsWith("Dependency preflight", StringComparison.Ordinal));
            Assert.Contains(r.Messages, x => x.Contains("No gate is bypassed"));
            // every dependency parameter is genuinely unresolved in the seed profile
            Assert.All(r.BlockingDependencies.SelectMany(x => x.Parameters), p => Assert.Equal(ParameterResolution.Unresolved, B3.Seed.Get(p).Resolution));
        }

        [Fact]
        public void Seed_profile_F02_and_groups_are_blocked_by_preflight_without_f02_punching_dependency()
        {
            var w = B11.F02("W1", 0.25, 600, B3.Seed);
            var r = FootingSizer.Size(w, new SizingPreferences { LockedLMm = 3000, MaxBMm = 3000, MaxThicknessMm = 900 });
            Assert.Equal(SizingOutcome.Blocked, r.Outcome);
            Assert.DoesNotContain(r.BlockingDependencies, x => x.CheckId == ConcentricPunching.FaceCheckId);   // F02 punching is geometry-dependent (B11)
            Assert.Contains(r.BlockingDependencies, x => x.CheckId == GeotechnicalChecks.BearingUls);

            var a = B8.F01("G1", 0.5, 1500, ("ULS", 2100)); a.Profile = B3.Seed;
            var b = B8.F01("G2", 0.5, 1400, ("ULS", 1960)); b.Profile = B3.Seed;
            var g = FootingGrouper.Group(new[] { a, b }.Select(x => new GroupingMember(x, Pref(), FootingSizer.Size(x, Pref()))).ToList(), new GroupingPreferences());
            Assert.DoesNotContain(g.Groups, x => x.Status == GroupStatus.Accepted);
        }

        [Fact]
        public void Test_profile_is_unaffected_by_the_preflight()
        {
            var m = B8.F01("F1", 0.5, 1500, ("ULS", 2100));
            var r = FootingSizer.Size(m, Pref());
            Assert.Empty(r.BlockingDependencies);
            Assert.Equal(SizingOutcome.PreliminaryOptimum, r.Outcome);
            Assert.Equal(2800, r.Best!.LMm);      // 2700 before R1-T8 (peak pressure × 1.07)
        }

        /// <summary>Soundness of the preflight rule: each reported dependency check is gate-BLOCKED for every sampled candidate of the domain.</summary>
        [Fact]
        public void Preflight_dependencies_hold_for_randomized_candidates_across_the_domain()
        {
            var rnd = new Random(1101);
            var models = new FootingModuleModel[]
            {
                B8.F01("A", 0.5, 1500, ("ULS", 2100)), B11.F01Moment("M", 0.4, 900, 120, B3.Seed), B11.F02("W", 0.3, 500, B3.Seed),
            };
            ((F01ColumnFootingModel)models[0]).Profile = B3.Seed;
            int checkedCandidates = 0;
            foreach (var m in models)
            {
                var p = m.Type == FoundationType.F02 ? new SizingPreferences { LockedLMm = 3000, MaxBMm = 3500, MaxThicknessMm = 1200 } : new SizingPreferences { MaxLMm = 4500, MaxBMm = 4500, MaxThicknessMm = 1200 };
                var deps = FootingSizer.Size(m, p).BlockingDependencies;
                Assert.NotEmpty(deps);
                for (int k = 0; k < 40; k++)
                {
                    double L = m.Type == FoundationType.F02 ? 3000 : 1000 + 100 * rnd.Next(0, 36), B = 1000 + 100 * rnd.Next(0, 26), h = 300 + 50 * rnd.Next(0, 19);
                    var bx = new BarLayer(new[] { 10.0, 12, 16, 20, 25 }[rnd.Next(5)], new[] { 100.0, 150, 200, 250 }[rnd.Next(4)]);
                    var by = new BarLayer(new[] { 10.0, 12, 16, 20, 25 }[rnd.Next(5)], new[] { 100.0, 150, 200, 250 }[rnd.Next(4)]);
                    var c = B8.At(m, p, L, B, h, bx, by);
                    if (c.Summary == null) continue;                                       // invalid geometry (validation) is itself blocked
                    checkedCandidates++;
                    foreach (var d in deps)
                        Assert.Equal(CheckStatus.Blocked, c.Summary.Rows.Single(x => x.CheckId == d.CheckId).Status);
                    Assert.NotEqual(CandidateClass.PreliminaryScreening, c.Class);
                    Assert.NotEqual(CandidateClass.VerifiedFeasible, c.Class);
                }
            }
            Assert.True(checkedCandidates > 80);
        }
    }

    /// <summary>Batch 11A priority 6 (RR-3): randomized exhaustive comparison of the pruned search against brute force.</summary>
    public sealed class B11A_PruningOracleTests
    {
        private readonly ITestOutputHelper _out;
        public B11A_PruningOracleTests(ITestOutputHelper o) { _out = o; }

        private static (double, double, double) Key(SizingPreferences p, SizingCandidate c) => Quantities.Key(p, c.ConcreteM3, c.SteelKg);

        private static SizingCandidate? BruteForce(FootingModuleModel m, SizingPreferences p, out int n)
        {
            var errors = new List<string>();
            var plans = FootingSizer.Plans(m, m.Support(), p, errors);
            var hs = FootingSizer.Thicknesses(m, p, errors);
            var pairs = FootingSizer.BarPairs(p);
            SizingCandidate? best = null; n = 0;
            foreach (var (L, B) in plans)
                foreach (var h in hs)
                {
                    if (p.Objective == SizingObjective.MinimumSteel && Quantities.ConcreteM3(L, B, h) > p.ConcreteCapM3!.Value + 1e-12) continue;
                    foreach (var (x, y) in pairs)
                    {
                        var c = B8.At(m, p, L, B, h, x, y); n++;
                        if (double.IsInfinity(c.SteelKg)) continue;
                        if (c.Class != CandidateClass.PreliminaryScreening && c.Class != CandidateClass.VerifiedFeasible) continue;
                        if (best == null || (B8.Outside(m, c), Key(p, c)).CompareTo((B8.Outside(m, best), Key(p, best))) < 0) best = c;   // AUD-R1-030: inside first
                    }
                }
            return best;
        }

        [Fact]
        public void Pruned_search_matches_brute_force_on_randomized_F01_F02_domains_all_modes_and_objectives() => Run(20261204, 36, false, 20);

        [Fact]
        public void Pruned_search_matches_brute_force_with_wider_bar_sets_and_locks() => Run(11011, 18, true, 10);

        [Fact]   // R1-T2: RC07 includes β, so the d-based pruning rule is checked against brute force for columns with moments as well
        public void Pruned_search_matches_brute_force_for_moment_columns() => Run(20261219, 12, false, 6, true);

        private void Run(int seed, int count, bool wide, int minFeasible, bool moments = false)
        {
            var rnd = new Random(seed);
            var modes = new[] { PlanMode.Independent, PlanMode.Square, PlanMode.EqualProjection };
            var objectives = new[] { SizingObjective.MinimumConcrete, SizingObjective.MinimumSteel, SizingObjective.Balanced };
            int cases = 0, feasible = 0, totalBrute = 0, totalSearch = 0;
            var counterexamples = new List<string>(); var notEstablished = new List<string>();
            for (int i = 0; i < count; i++)
            {
                bool f02 = !moments && i % 4 == 3;
                var mode = modes[i % 3]; var obj = objectives[(i / 3) % 3];
                double n = 700 + 100 * rnd.Next(0, 13);
                FootingModuleModel m;
                SizingPreferences p;
                var dias = wide ? new double[] { 10, 12, 16, 20 } : new[] { new double[] { 12, 16 }, new double[] { 16, 20 }, new double[] { 10, 16 } }[rnd.Next(3)];
                var sp = wide ? new double[] { 100, 150, 250 } : new[] { new double[] { 150, 200 }, new double[] { 100, 200 } }[rnd.Next(2)];
                if (f02)
                {
                    double t = 0.2 + 0.05 * rnd.Next(0, 4);
                    m = B11.F02("W" + i, t, 300 + 50 * rnd.Next(0, 8), B8.Profile);
                    p = new SizingPreferences { LockedLMm = 3000, MinBMm = 1000, MaxBMm = 2200, MinThicknessMm = 300, MaxThicknessMm = 500, Mode = PlanMode.Independent };
                }
                else
                {
                    double c = 0.3 + 0.1 * rnd.Next(0, 4);
                    m = B8.F01("F" + i, c, n, ("ULS", n * (1.3 + 0.1 * rnd.Next(0, 3))));
                    if (moments) m = B11.F01Moment("F" + i, c, n, n * (0.02 + 0.02 * rnd.Next(0, 3)), B8.Profile, 0.6 * n);
                    double side = Math.Ceiling(Math.Sqrt(n / 210.0) * 10) * 100;      // start just below the bearing requirement
                    p = new SizingPreferences { Mode = mode, MinLMm = side - 300, MinBMm = side - 300, MaxLMm = side + 300, MaxBMm = side + 300, MinThicknessMm = 350, MaxThicknessMm = 550 };
                }
                p.BarDiameters = dias; p.SpacingsMm = sp; p.Objective = obj; p.MaxEvaluations = 1_000_000;
                if (wide)
                {
                    switch (i % 3)
                    {
                        case 0: p.LockedThicknessMm = 450; break;
                        case 1: p.LockedBarsX = new BarLayer(16, 150); p.LockedBarsY = new BarLayer(16, 150); break;
                        default: if (!f02) { p.LockedLMm = p.MaxLMm; p.Mode = PlanMode.Independent; } break;
                    }
                }
                if (obj == SizingObjective.Balanced) p.BalanceKgPerM3 = 50 + 50 * rnd.Next(0, 4);
                if (obj == SizingObjective.MinimumSteel) p.ConcreteCapM3 = f02 ? 3.0 : Math.Pow((p.MaxLMm) / 1000, 2) * 0.5;

                var r = FootingSizer.Size(m, p);
                var oracle = BruteForce(m, p, out int nb);
                cases++; totalBrute += nb; totalSearch += r.PipelineEvaluations;
                string id = $"case {i} {(f02 ? "F02" : "F01")} {mode} {obj}";
                if (oracle == null)
                {
                    if (r.Best != null) counterexamples.Add($"{id}: search found {r.Best.Id} but brute force found no feasible candidate");
                    continue;
                }
                feasible++;
                if (r.Best == null) { counterexamples.Add($"{id}: brute force {oracle.Id}, search none ({r.Outcome})"); continue; }
                if (Key(p, r.Best).CompareTo(Key(p, oracle)) != 0) counterexamples.Add($"{id}: search {r.Best.Id} key {Key(p, r.Best)} vs brute force {oracle.Id} key {Key(p, oracle)}");
                if (!r.OptimalityEstablished) notEstablished.Add($"{id}: {string.Join(' ', r.Messages)}");   // honest flag (cheaper BLOCKED candidates), not a counterexample
            }
            _out.WriteLine($"{cases} cases ({feasible} feasible): brute force {totalBrute} evaluations, search {totalSearch}");
            foreach (var c in counterexamples) _out.WriteLine("COUNTEREXAMPLE " + c);
            foreach (var c in notEstablished) _out.WriteLine("optimality not established: " + c);
            Assert.Empty(counterexamples);
            Assert.True(feasible >= minFeasible, $"only {feasible} feasible cases");
            Assert.True(totalSearch < totalBrute);
        }
    }
}

namespace Ksd.Core.Tests
{
    /// <summary>Batch 11A priority 7: edge (wall-end) and localized punching remain BLOCKED and sizing cannot route around them.</summary>
    public sealed class B11A_PunchingRestrictionTests
    {
        private const string Rc06 = "RC06-PUNCHING-FOOTING";
        private static SizingPreferences Pref() => new SizingPreferences { Mode = PlanMode.Square, MaxLMm = 3500, MaxBMm = 3500, MaxThicknessMm = 900 };
        private static CheckSummaryRow Row(SizingCandidate c) => c.Summary!.Rows.Single(x => x.CheckId == Rc06);

        [Fact]
        public void Eccentric_punching_is_evaluated_and_sizing_stays_preliminary()
        {
            var m = B11.F01Moment("E1", 0.5, 1200, 90, B8.Profile, 700);              // R1-T2 (P1): was BLOCKED
            foreach (var (l, h) in new[] { (2400.0, 500.0), (3000.0, 700.0), (3500.0, 900.0) })
                Assert.Contains(Row(B8.At(m, Pref(), l, l, h, new BarLayer(16, 150), new BarLayer(16, 150))).Status, new[] { CheckStatus.Pass, CheckStatus.Fail, CheckStatus.NotVerified });
            var r = FootingSizer.Size(m, Pref());
            Assert.Equal(SizingOutcome.PreliminaryOptimum, r.Outcome);           // never a verified optimum with TEST-ONLY values
            Assert.NotEqual(CheckStatus.Blocked, Row(r.Best!).Status);
            Assert.NotEqual(CandidateClass.VerifiedFeasible, r.Best!.Class);
        }

        [Fact]
        public void Wall_end_edge_punching_between_0_and_2d_stays_blocked()
        {
            var m = B11.F02("W1", 0.25, 300, B8.Profile);
            m.WallLength = Length.Metres(2.8);   // end margin 100 mm < 2d
            var c = B8.At(m, Pref(), 3000, 2000, 600, new BarLayer(16, 150), new BarLayer(16, 150));
            Assert.Equal(CheckStatus.Blocked, Row(c).Status);
            Assert.Contains("wall-end", Row(c).Reason);
            Assert.NotEqual(CandidateClass.VerifiedFeasible, c.Class);
        }

        [Fact]
        public void Declared_localized_wall_loading_stays_blocked()
        {
            var m = B11.F02("W2", 0.25, 300, B8.Profile);
            m.WallLocalizedLoading = WallLocalizedLoading.Present;
            m.WallLocalizedLoadingJustification = "embedded column (test)";
            var c = B8.At(m, Pref(), 3000, 2000, 600, new BarLayer(16, 150), new BarLayer(16, 150));
            Assert.Equal(CheckStatus.Blocked, Row(c).Status);
            Assert.Contains("localized", Row(c).Reason);
            Assert.NotEqual(CandidateClass.VerifiedFeasible, c.Class);
        }
    }
}
