using System;
using System.IO;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Ksd.Persistence.Tests
{
    /// <summary>Batch 05: the F01 pipeline persists into one revision bound to its foundation type; completeness is computed against the proposed (unapproved) candidate set.</summary>
    public sealed class B5_PersistenceTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-b5-" + Guid.NewGuid().ToString("N"));
        private string Cs => $"Data Source={Path.Combine(_dir, "ksd.sqlite")};Pooling=False";
        private static readonly CodeProfile Profile = EthEc2015.Seed();

        public B5_PersistenceTests() { Directory.CreateDirectory(_dir); }
        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private static FoundationLoadInput Pad(string lc, double N, double gG, double my = 0) => new FoundationLoadInput
        {
            LoadCaseId = lc, L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6), FoundingDepth = Length.Metres(0.6),
            ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "test",
            StructuralAction = new PointAction(Point3.Origin, new ForceVector(0, 0, -N), new MomentVector(0, my, 0), "column"),
            PermanentFactor = gG, SurchargeFactor = 1, UpliftFactor = 1,
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
        };

        private (KsdStore S, string Rev) NewRevision()
        {
            var s = new KsdStore(Cs);
            var p = s.CreateProject("B05");
            var snap = s.AddSnapshot(p, "actions", "{\"cases\":[\"SLS-1\",\"ULS-1\",\"ULS-2\"]}").Id;
            s.RegisterProfile(Profile);
            return (s, s.CreateRevision(p, snap, Profile.Hash, "ksd-core batch-05"));
        }

        [Fact]
        public void Pipeline_results_persist_in_a_revision_bound_to_F01_and_completeness_is_never_pass()
        {
            var r = FootingPipeline.Evaluate(new FootingDesignInput
            {
                FootingRef = "F01-A1", Type = FoundationType.F01, Support = new ColumnFootprint(Length.Metres(0.6), Length.Metres(0.6), Length.Metres(0), Length.Metres(0)),
                Layout = new ReinforcementLayout(Length.Millimetres(600), new FaceReinforcement(Length.Millimetres(60), new BarLayer(20, 150), new BarLayer(20, 150), LayerDirection.X)),
                Fck = Stress.Megapascals(30), Profile = Profile,
                Combinations = new[]
                {
                    new FootingCombination(Pad("SLS-1", 1960, 1.0), DesignSituation.SLS, SlsCombinationType.QuasiPermanent),
                    new FootingCombination(Pad("ULS-1", 2700, 1.35), DesignSituation.ULS),
                    new FootingCombination(Pad("ULS-2", 2000, 1.35, my: 300), DesignSituation.ULS),
                },
                Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross },
                Detailing = new DetailingInput { AggregateSizeMm = 20 },
            });
            var (s, rev) = NewRevision();
            using (s)
            {
                Assert.Equal(CheckStatus.Blocked, s.GetCompleteness(rev).Verdict);          // unbound revision
                s.SetRevisionScope(rev, FoundationType.F01, "F01-A1");
                Assert.Throws<InvalidOperationException>(() => s.SetRevisionScope(rev, FoundationType.F02, "X"));   // immutable
                foreach (var set in r.Sets) s.AddCalculationSet(rev, Profile, set);

                var rows = s.GetResults(rev).ToDictionary(x => x.CheckId);
                Assert.Equal(r.Sets.Count, rows.Count);
                Assert.Equal("BLOCKED", rows["RC12-ANCHORAGE"].Status);                     // Batch 07: f_ctk,0.05 (B7) and P33/P34 unresolved
                Assert.Equal("NOT VERIFIED", rows["RC02-COVER"].Status);                    // cover inputs missing (gate passes NOT VERIFIED through)
                Assert.Equal("NOT VERIFIED", rows["RC02-COVER"].ComputedStatus);
                Assert.Equal("BLOCKED", rows["RC11-CRACK-WIDTH"].ComputedStatus);           // Batch 07 (B8): k1–k4, k_t pending verification
                Assert.Equal(8, s.GetDetails(rows["RC03-FLEXURE"].Id).Count);               // 4 faces × 2 ULS combinations

                var c = s.GetCompleteness(rev);
                Assert.Equal(FoundationType.F01, c.FoundationType);
                Assert.Equal("F01-A1", c.FootingRef);
                Assert.Empty(c.Missing);
                Assert.False(c.CandidateSetApproved);
                Assert.NotEqual(CheckStatus.Pass, c.Verdict);
                Assert.False(s.GetComplianceSummary(rev, "F01").AllChecksPass);             // no mandatory set activated

                s.Approve(rev, "engineer");
            }
            var (s2, rev2) = NewRevision();
            using (s2)
            {
                s2.Approve(rev2, "engineer");
                Assert.ThrowsAny<SqliteException>(() => s2.SetRevisionScope(rev2, FoundationType.F01, "late"));   // only on Draft
            }
        }
    }
}
