using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Integration.Import;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Infrastructure.Fake;
using Ksd.Infrastructure.Local;
using Xunit;
using Xunit.Abstractions;

namespace Ksd.Core.Tests
{
    internal static class B6
    {
        public static readonly bool[] Fixed = { true, true, true, true, true, true };

        public static ReactionSnapshot Snap(string units, IEnumerable<SourceSupport> s, IEnumerable<SourceCombination> c, IEnumerable<SourceReactionRow> r, bool? locked = true) =>
            new ReactionSnapshot(new SourceIdentity("ETABS", "22.7.0", 22.7, @"D:\KSD-B06\fixture\B06-F01.EDB", locked, units, DateTime.UtcNow), "test",
                s.ToArray(), c.ToArray(), r.ToArray(), DateTime.UtcNow) { Origin = "simulated" };

        public static SourceCombination Lin(string n) => new SourceCombination(n, SourceComboType.LinearAdditive, "0");

        public static FoundationLoadInput Template(double L = 3, double B = 3, double h = 0.6) => new FoundationLoadInput
        {
            LoadCaseId = "template", L = Length.Metres(L), B = Length.Metres(B), Thickness = Length.Metres(h), FoundingDepth = Length.Metres(h),
            ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "P06", StructuralAction = new Ksd.Engineering.Actions.PointAction(),
            PermanentFactor = 1, SurchargeFactor = 1, UpliftFactor = 1,
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
        };

        public static FootingSourceDefinition F01(string support = "1", double cx = 10, double cy = 20, double zf = -0.6, double rot = 0) => new FootingSourceDefinition
        {
            FootingRef = "F01-A", Type = FoundationType.F01, SupportNames = new[] { support }, CentreX = cx, CentreY = cy, FoundingLevelZ = zf,
            PlanRotationRad = rot, Support = B3.Col(0.6), Template = Template(),
        };

        /// <summary>CI-5: the two combinations of C04 that no test maps, acknowledged.</summary>
        public static FootingSourceDefinition Ack(FootingSourceDefinition d, params string[] names) { d.UnmappedAcknowledgement = new UnmappedAcknowledgement(names, "engineer", new DateTime(2026, 12, 19)); return d; }

        public static CombinationMapping Map(string n, DesignSituation s, double gG = 1.35) => new CombinationMapping(n, s, gG, 1, 1, "engineer");

        /// <summary>C04-like F01: reaction ON THE STRUCTURE at the column base (10, 20, 0): Fx −50, Fz +2700, My −100.</summary>
        public static ReactionSnapshot C04(string units = "kN_m_C", double f = 1, double l = 1, bool rotatedAxes = false) => Snap(units,
            new[] { new SourceSupport("1", 10 / l, 20 / l, 0, Fixed, rotatedAxes) },
            new[] { Lin("ULS1"), Lin("SLS1"), new SourceCombination("ENV", SourceComboType.Envelope, "1"), Lin("UNSEL") },
            new[]
            {
                new SourceReactionRow("1", "ULS1", "", 0, -50 / f, 0, 2700 / f, 0, -100 / (f * l), 0),
                new SourceReactionRow("1", "SLS1", "", 0, 0, 0, 1960 / f, 0, 0, 0),
                new SourceReactionRow("1", "ENV", "Max", 0, 0, 0, 3000 / f, 0, 0, 0),
                new SourceReactionRow("1", "ENV", "Min", 0, 0, 0, 1000 / f, 0, 0, 0),
            });

        /// <summary>Reads a snapshot JSON (schema ksd.etabs-reactions/1) for evaluating LIVE evidence.</summary>
        public static ReactionSnapshot Parse(string json)
        {
            using var d = JsonDocument.Parse(json);
            var r = d.RootElement;
            Assert.Equal(ReactionSnapshotJson.Schema, r.GetProperty("schema").GetString());
            double? Nd(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : e.GetDouble();
            bool? Nb(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : e.GetBoolean();
            var m = r.GetProperty("model");
            var id = new SourceIdentity(m.GetProperty("program").GetString()!, m.GetProperty("version").GetString(), Nd(m.GetProperty("versionNumber")),
                m.GetProperty("path").GetString(), Nb(m.GetProperty("locked")), m.GetProperty("presentUnits").GetString(), DateTime.UtcNow);
            var sup = r.GetProperty("supports").EnumerateArray().Select(s => new SourceSupport(s.GetProperty("name").GetString()!,
                s.GetProperty("x").GetDouble(), s.GetProperty("y").GetDouble(), s.GetProperty("z").GetDouble(),
                s.GetProperty("restraints").EnumerateArray().Select(b => b.GetBoolean()).ToArray(), Nb(s.GetProperty("localAxesRotated")))).ToArray();
            var com = r.GetProperty("combinations").EnumerateArray().Select(c => new SourceCombination(c.GetProperty("name").GetString()!,
                Enum.Parse<SourceComboType>(c.GetProperty("type").GetString()!), c.GetProperty("rawType").GetString()!)).ToArray();
            var rows = r.GetProperty("reactions").EnumerateArray().Select(x => new SourceReactionRow(x.GetProperty("support").GetString()!,
                x.GetProperty("case").GetString()!, x.GetProperty("stepType").GetString()!, Nd(x.GetProperty("stepNum")),
                x.GetProperty("F1").GetDouble(), x.GetProperty("F2").GetDouble(), x.GetProperty("F3").GetDouble(),
                x.GetProperty("M1").GetDouble(), x.GetProperty("M2").GetDouble(), x.GetProperty("M3").GetDouble())).ToArray();
            var f = r.GetProperty("file");
            return new ReactionSnapshot(id, r.GetProperty("adapter").GetString()!, sup, com, rows, DateTime.UtcNow)
            {
                Origin = r.GetProperty("origin").GetString()!,
                FileBefore = new FileFingerprint("", 0, f.GetProperty("sha256Before").GetString() ?? "", DateTime.MinValue),
                FileAfter = new FileFingerprint("", 0, f.GetProperty("sha256After").GetString() ?? "", DateTime.MinValue),
            };
        }
    }

    /// <summary>Batch 06 SIMULATED snapshots: units, transfer to the founding plane, rotation, wall grouping, combination gates.</summary>
    public sealed class B6_ReactionImportTests
    {
        private static readonly CombinationMapping[] Maps = { B6.Map("ULS1", DesignSituation.ULS), B6.Map("SLS1", DesignSituation.SLS, 1.0) };

        [Fact]
        public void F01_reaction_is_negated_transferred_to_the_founding_plane_and_kept_concurrent()
        {
            var imp = ReactionImport.Map(B6.C04(), B6.Ack(B6.F01(), "ENV", "UNSEL"), Maps);
            var a = imp.ActionsAtBase["ULS1"];
            Assert.Equal(50, a.F.KN.X, 9);                 // action on the foundation = −reaction
            Assert.Equal(-2700, a.F.KN.Z, 9);
            Assert.Equal(100 + 0.6 * 50, a.M.KNm.Y, 9);    // M' = M + r × F with r = (0, 0, 0.6)
            Assert.Equal(0, a.M.KNm.X, 9);
            Assert.Equal(2, imp.Combinations.Count);
            var uls = imp.Combinations.Single(c => c.Input.LoadCaseId == "ULS1");
            Assert.Equal(DesignSituation.ULS, uls.Situation);
            Assert.Equal(1.35, uls.Input.PermanentFactor);
            Assert.Equal(3, uls.Input.L.Metre, 12);        // template geometry carried
            Assert.Contains(imp.Findings, f => f.Severity == ImportSeverity.Excluded && f.Combination == "ENV");
            Assert.True(imp.Complete);
        }

        [Theory]
        [InlineData("N_mm_C", 1e-3, 1e-3)]
        [InlineData("kN_cm_C", 1.0, 0.01)]
        [InlineData("kip_ft_F", 4.4482216152605, 0.3048)]
        public void Present_units_are_converted_not_changed(string units, double toKN, double toM)
        {
            var a = ReactionImport.Map(B6.C04(units, toKN, toM), B6.F01(), Maps).ActionsAtBase["ULS1"];
            Assert.Equal(50, a.F.KN.X, 6);
            Assert.Equal(-2700, a.F.KN.Z, 6);
            Assert.Equal(130, a.M.KNm.Y, 6);
        }

        [Fact]
        public void Plan_rotation_maps_global_actions_to_footing_axes()
        {
            var a = ReactionImport.Map(B6.C04(), B6.F01(rot: Math.PI / 2), Maps).ActionsAtBase["ULS1"];
            Assert.Equal(0, a.F.KN.X, 9);
            Assert.Equal(-50, a.F.KN.Y, 9);                // local y = −global x for a +90° plan rotation
            Assert.Equal(130, a.M.KNm.X, 9);               // local x = global y
        }

        [Fact]
        public void F02_wall_support_group_resultant_about_the_footing_centroid()
        {
            var s = B6.Snap("kN_m_C",
                new[] { new SourceSupport("W1", 0, -1, 0, B6.Fixed, false), new SourceSupport("W2", 0, 0, 0, B6.Fixed, false), new SourceSupport("W3", 0, 1, 0, B6.Fixed, false) },
                new[] { B6.Lin("ULS1") },
                new[] { new SourceReactionRow("W1", "ULS1", "", 0, 0, 0, 50, 0, 0, 0), new SourceReactionRow("W2", "ULS1", "", 0, 0, 0, 100, 0, 0, 0), new SourceReactionRow("W3", "ULS1", "", 0, 0, 0, 150, 0, 0, 0) });
            var def = new FootingSourceDefinition
            {
                FootingRef = "W", Type = FoundationType.F02, SupportNames = new[] { "W1", "W2", "W3" }, FoundingLevelZ = -0.5,
                Support = new ColumnFootprint(Length.Metres(0.25), Length.Metres(2.0), Length.Metres(0), Length.Metres(0)), Template = B6.Template(1.6, 3.0, 0.5),
            };
            var imp = ReactionImport.Map(s, def, new[] { B6.Map("ULS1", DesignSituation.ULS) });
            var a = imp.ActionsAtBase["ULS1"];
            Assert.Equal(-300, a.F.KN.Z, 9);
            Assert.Equal(-100, a.M.KNm.X, 9);              // Σ y·Fz = (−1)(−50) + (1)(−150)
            Assert.True(imp.Complete);

            def.Support = new ColumnFootprint(Length.Metres(0.25), Length.Metres(1.0), Length.Metres(0), Length.Metres(0));
            Assert.Contains(ReactionImport.Map(s, def, new[] { B6.Map("ULS1", DesignSituation.ULS) }).Findings, f => f.Message.Contains("outside the declared wall footprint"));
            var stepped = B6.Snap("kN_m_C", new[] { new SourceSupport("W1", 0, -1, 0, B6.Fixed, false), new SourceSupport("W2", 0, 0, 0.2, B6.Fixed, false) }, new[] { B6.Lin("ULS1") }, Array.Empty<SourceReactionRow>());
            def.SupportNames = new[] { "W1", "W2" }; def.Support = null;
            Assert.Contains(ReactionImport.Map(stepped, def, new[] { B6.Map("ULS1", DesignSituation.ULS) }).Findings, f => f.Message.Contains("not at one elevation"));
        }

        [Fact]
        public void Non_concurrent_unselected_and_multistep_combinations_are_blocked_not_guessed()
        {
            var imp = ReactionImport.Map(B6.C04(), B6.F01(), new[] { B6.Map("ULS1", DesignSituation.ULS), B6.Map("ENV", DesignSituation.ULS), B6.Map("UNSEL", DesignSituation.ULS), B6.Map("NOPE", DesignSituation.ULS) });
            Assert.False(imp.Complete);
            Assert.Single(imp.Combinations);
            Assert.Contains(imp.Findings, f => f.Combination == "ENV" && f.Message.Contains("concurrent"));
            Assert.Contains(imp.Findings, f => f.Combination == "UNSEL" && f.Message.Contains("not selected for output"));
            Assert.Contains(imp.Findings, f => f.Combination == "NOPE" && f.Message.Contains("not found"));
            var multi = B6.Snap("kN_m_C", B6.C04().Supports, new[] { B6.Lin("ULS1") },
                new[] { new SourceReactionRow("1", "ULS1", "Step", 1, 0, 0, 1, 0, 0, 0), new SourceReactionRow("1", "ULS1", "Step", 2, 0, 0, 2, 0, 0, 0) });
            Assert.Contains(ReactionImport.Map(multi, B6.F01(), new[] { B6.Map("ULS1", DesignSituation.ULS) }).Findings, f => f.Message.Contains("multi-step"));
            Assert.Throws<ArgumentException>(() => new CombinationMapping("ULS1", DesignSituation.ULS, 1.35, 1, 1, " "));
        }

        [Fact]
        public void Footing_level_gates_block_the_whole_import()
        {
            string Why(ReactionSnapshot s, FootingSourceDefinition d) => ReactionImport.Map(s, d, Maps).Findings.First(f => f.Severity == ImportSeverity.Blocked).Message;
            Assert.Contains("not locked", Why(B6.Snap("kN_m_C", B6.C04().Supports, B6.C04().Combinations, B6.C04().Rows, locked: false), B6.F01()));
            Assert.Contains("units", Why(B6.C04("kN_furlong_C"), B6.F01()));
            Assert.Contains("local axes", Why(B6.C04(rotatedAxes: true), B6.F01()));
            Assert.Contains("below the founding plane", Why(B6.C04(), B6.F01(zf: 0.2)));
            Assert.Contains("outside the declared column footprint", Why(B6.C04(), B6.F01(cx: 11)));
            Assert.Contains("not a restrained joint", Why(B6.C04(), B6.F01(support: "7")));
            var two = B6.F01(); two.SupportNames = new[] { "1", "2" };
            Assert.Contains("exactly one support", Why(B6.C04(), two));
            Assert.True(ReactionImport.Map(B6.C04(), B6.F01(zf: 0.2), Maps).Blocked);
        }

        [Fact]
        public void Situation_proposal_is_advisory_only()
        {
            Assert.Equal(DesignSituation.EQU, SituationProposal.Propose("EQU-1"));
            Assert.Equal(DesignSituation.SLS, SituationProposal.Propose("SLS Char 1"));
            Assert.Equal(DesignSituation.Seismic, SituationProposal.Propose("SEIS+X"));
            Assert.Equal(DesignSituation.ULS, SituationProposal.Propose("ULS2"));
            Assert.Null(SituationProposal.Propose("COMB7"));
        }
    }

    /// <summary>
    /// Batch 06 STUB-BASED end-to-end: fake adapter → protected extraction → snapshot JSON round trip → import → FootingPipeline.
    /// Plus the LIVE evidence evaluator (runs only on snapshots placed in evidence/batch-06-live; otherwise reports NOT RUN).
    /// </summary>
    public sealed class B6_EndToEndTests : IDisposable
    {
        private readonly ITestOutputHelper _out;
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-b6e-" + Guid.NewGuid().ToString("N"));
        public B6_EndToEndTests(ITestOutputHelper o) { _out = o; Directory.CreateDirectory(_dir); }
        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private static FootingDesignInput Design(FootingImport imp) => new FootingDesignInput
        {
            FootingRef = imp.FootingRef, Type = FoundationType.F01, Combinations = imp.Combinations, Support = B3.Col(0.6),
            Layout = B5.Lay(), Fck = B5.C30, Profile = B3.Seed,
            Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross },
        };

        [Fact]
        public void Stub_extraction_round_trips_and_feeds_the_pipeline()
        {
            string fixture = Path.Combine(_dir, "B06-F01.EDB");
            File.WriteAllBytes(fixture, new byte[] { 1, 2 });
            var reader = new FakeSourceReader().Then(new SourceIdentity("ETABS", "22.7.0", 22.7, fixture, true, "kN_m_C", DateTime.UtcNow));
            var c04 = B6.C04();
            reader.Supports.AddRange(c04.Supports); reader.Combinations.AddRange(c04.Combinations); reader.Rows.AddRange(c04.Rows);
            var x = new ReactionExtraction(reader, new Sha256FileFingerprinter(), new FakeProcessObserver().Then(5), new FileIdentityResolver(), "stub").Run(fixture);
            Assert.Equal(Ksd.Abstractions.Verdict.Pass, x.Verdict);

            var parsed = B6.Parse(x.SnapshotJson!);
            Assert.Equal("stub", parsed.Origin);
            var imp = ReactionImport.Map(parsed, B6.Ack(B6.F01(), "ENV", "UNSEL"), new[] { B6.Map("ULS1", DesignSituation.ULS), B6.Map("SLS1", DesignSituation.SLS, 1.0) });
            Assert.True(imp.Complete);
            var r = FootingPipeline.Evaluate(Design(imp));
            Assert.Equal(new[] { "ULS1" }, r[Flexure.CheckId]!.Details.Select(d => d.LoadCaseId).Distinct().ToArray());
            Assert.Equal("SLS1", r[GeotechnicalChecks.BearingSls]!.Governing.LoadCaseId);
            B5.Near(1.07 * 2095.0 / 9, r[GeotechnicalChecks.BearingSls]!.Governing.Value("q_gross,max"), 1e-6);   // C04: 1960/9 + 25 × 0.6, peak × 1.07 (R1-T8)
            Assert.NotEqual(CheckStatus.Pass, r.Completeness.Verdict);
        }

        /// <summary>
        /// LIVE evaluator. Expected values are the closed-form equilibrium of the disposable fixtures in
        /// docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md (self-weight multiplier 0). Without live snapshots this is NOT RUN.
        /// </summary>
        [Fact]
        public void Live_snapshots_match_fixture_equilibrium_when_present()
        {
            var dir = Path.Combine(Repo(), "evidence", "batch-06-live");
            var files = Directory.Exists(dir) ? Directory.GetFiles(dir, "B06-reactions-*.json") : Array.Empty<string>();
            if (files.Length == 0) { _out.WriteLine("LIVE ETABS VALIDATION: NOT RUN (no snapshot in evidence/batch-06-live)."); return; }
            foreach (var file in files)
            {
                var s = B6.Parse(File.ReadAllText(file));
                Assert.Equal("live", s.Origin);
                bool wall = (s.Identity.ModelPath ?? "").IndexOf("B06-F02", StringComparison.OrdinalIgnoreCase) >= 0;
                var def = wall
                    ? new FootingSourceDefinition { FootingRef = "B06-F02", Type = FoundationType.F02, SupportNames = s.Supports.Select(x => x.Name).ToArray(),
                        CentreX = 1.5, FoundingLevelZ = -0.6, Template = B6.Template(4.0, 1.6) }
                    : new FootingSourceDefinition { FootingRef = "B06-F01", Type = FoundationType.F01, SupportNames = s.Supports.Select(x => x.Name).ToArray(),
                        FoundingLevelZ = -0.6, Support = B3.Col(0.6), Template = B6.Template() };
                // R1-T3h (PM log 2026-12-30 00:10, N6): CI-5 requires the unmapped combinations of the snapshot (ENV1 in the fixtures) to be acknowledged
                var unmapped = s.Combinations.Select(c => c.Name).Where(n => n != "ULS1" && n != "SLS1").ToArray();
                if (unmapped.Length > 0) B6.Ack(def, unmapped);
                var imp = ReactionImport.Map(s, def, new[] { B6.Map("ULS1", DesignSituation.ULS), B6.Map("SLS1", DesignSituation.SLS, 1.0) });
                Assert.True(imp.Complete, string.Join("; ", imp.Findings));
                var a = imp.ActionsAtBase["ULS1"];
                // F01: D −1000 kN, L −500 kN + 50 kN in +X at (0,0,3). F02: D −300 kN at each of x = 0, 1.5, 3 (z = 3); L +60 kN in +X at (3,0,3).
                double fx = wall ? 90 : 75, fz = wall ? -1215 : -2100, my = wall ? 3.6 * 90 : 3.6 * 75;
                Assert.InRange(a.F.KN.X, fx - 0.01, fx + 0.01);
                Assert.InRange(a.F.KN.Z, fz - 0.01, fz + 0.01);
                Assert.InRange(a.M.KNm.Y, my - 0.01, my + 0.01);
                Assert.InRange(a.M.KNm.X, -0.01, 0.01);
                _out.WriteLine($"LIVE ETABS VALIDATION PASSED: {Path.GetFileName(file)} ({def.FootingRef}).");
            }
        }

        private static string Repo()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "KSD.FoundationDesigner.sln"))) d = d.Parent;
            return d?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        }
    }
}
