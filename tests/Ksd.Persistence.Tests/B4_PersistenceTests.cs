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
using Xunit;

namespace Ksd.Persistence.Tests
{
    /// <summary>Batch 04: geotechnical and flexure calculation sets persist gated, with all details and traces.</summary>
    public sealed class B4_PersistenceTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-b4-" + Guid.NewGuid().ToString("N"));
        private string Cs => $"Data Source={Path.Combine(_dir, "ksd.sqlite")};Pooling=False";
        private static readonly CodeProfile Profile = EthEc2015.Seed();

        public B4_PersistenceTests() { Directory.CreateDirectory(_dir); }
        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private static FoundationLoadInput Pad(string lc, double N, double gG, double hx = 0)
        {
            return new FoundationLoadInput
            {
                LoadCaseId = lc, L = Length.Metres(3), B = Length.Metres(3), Thickness = Length.Metres(0.6), FoundingDepth = Length.Metres(0.6),
                ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "test",
                StructuralAction = new PointAction(Point3.Origin, new ForceVector(hx, 0, -N), new MomentVector(0, 0, 0), "column"),
                PermanentFactor = gG, SurchargeFactor = 1, UpliftFactor = 1,
                StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
            };
        }

        [Fact]
        public void Geotechnical_and_flexure_sets_are_stored_gated_with_governing_combination_and_details()
        {
            var sls = FoundationLoadAccounting.Evaluate(Pad("SLS-1", 1960, 1.0));
            var uls = FoundationLoadAccounting.Evaluate(Pad("ULS-1", 2700, 1.35, hx: 200));
            var geo = GeotechnicalChecks.Evaluate(new[] { new GeotechnicalCase(sls, DesignSituation.SLS), new GeotechnicalCase(uls, DesignSituation.ULS) },
                new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, DesignInterfaceFrictionTanDelta = 0.3 });
            var lay = new ReinforcementLayout(Length.Millimetres(600), new FaceReinforcement(Length.Millimetres(60), new BarLayer(20, 150), new BarLayer(20, 150), LayerDirection.X));
            var flex = Flexure.Evaluate(uls, new ColumnFootprint(Length.Metres(0.6), Length.Metres(0.6), Length.Metres(0), Length.Metres(0)), lay, Stress.Megapascals(30), Profile);

            using var s = new KsdStore(Cs);
            var p = s.CreateProject("B04");
            var snap = s.AddSnapshot(p, "actions", "{\"cases\":[\"SLS-1\",\"ULS-1\"]}").Id;
            s.RegisterProfile(Profile);
            var rev = s.CreateRevision(p, snap, Profile.Hash, "ksd-core batch-04");
            foreach (var set in geo.Sets) s.AddCalculationSet(rev, Profile, set);
            long flexId = s.AddCalculationSet(rev, Profile, flex.Flexure);
            s.AddCalculations(rev, Profile, new[] { flex.Cover });

            var rows = s.GetResults(rev).ToDictionary(r => r.CheckId);
            Assert.Equal("NOT VERIFIED", rows["GT01-BEARING-SLS"].Status);            // screening allowable check
            Assert.Equal("SLS-1", rows["GT01-BEARING-SLS"].LoadCaseId);
            Assert.Equal("BLOCKED", rows["GT02-SLIDING"].Status);                     // P12 (PD-2)
            Assert.Equal("PASS", rows["GT02-SLIDING"].ComputedStatus);
            Assert.Contains("P12", rows["GT02-SLIDING"].UnresolvedParameters);
            Assert.Equal("NOT VERIFIED", rows["RC03-FLEXURE"].Status);                // provisional P01/P03/P04
            Assert.Equal("NOT VERIFIED", rows["RC03-FLEXURE"].ComputedStatus);    // screening (RC13 / max steel / RC02 open)
            Assert.Equal("BLOCKED", rows["RC02-COVER"].Status);
            Assert.Equal(CheckDefinitionRegistry.Controlled.Version, rows["RC03-FLEXURE"].DefinitionRegistryVersion);
            var details = s.GetDetails(flexId);
            Assert.Equal(4, details.Count);
            Assert.Single(details, d => d.Governing);
            Assert.Equal(rows["RC03-FLEXURE"].Location, details.Single(d => d.Governing).Location);
            Assert.All(details, d => Assert.Contains("\"symbol\":\"m_Ed\"", d.TraceJson));
            Assert.Contains("\"symbol\":\"f_cd\"", details[0].TraceJson);                 // RC01 values carried in the trace
            var t = s.Trace(rows["GT02-SLIDING"].Id);
            Assert.Equal(Profile.Hash, t.ProfileHash);
            Assert.Equal("ksd-core batch-04", t.EngineVersion);
            Assert.False(s.GetComplianceSummary(rev, "F01").AllChecksPass);
        }
    }
}
