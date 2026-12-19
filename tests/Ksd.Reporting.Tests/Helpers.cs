using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation;
using Ksd.Presentation.Model;

namespace Ksd.Reporting.Tests
{
    // Helpers duplicated from Ksd.Presentation.Tests (internal there). TestProfiles is TEST ONLY: unresolved parameters take candidate values.
    internal sealed class TestProfiles : ICodeProfileProvider
    {
        private static readonly Dictionary<string, double> Extra = new Dictionary<string, double>
        {
            ["P31"] = 0.45, ["P32"] = 0.7, ["P18"] = 2.0, ["P22"] = 0.3, ["P10"] = 0.5, ["P11"] = 1.5, ["P12"] = 1, ["P13"] = 40, ["P14"] = 1,
        };
        private static readonly CodeProfile Seed = EthEc2015.Seed();
        public static readonly CodeProfile Profile = new CodeProfile(Seed.ProfileId, "test-b09-candidates", Seed.Jurisdiction,
            Seed.Parameters.Select(p => p.Value.HasValue ? p
                : new ParameterRecord(p.Id, p.Name, p.CandidateValues.Count > 0 ? p.CandidateValues[0] : Extra[p.Id], p.Unit, p.Standard, p.Clause,
                    SourceType.PublicObserved, "TEST ONLY: candidate value for benchmarking (not verified)")));
        public IReadOnlyList<string> Available => new[] { Seed.ProfileId };
        public CodeProfile Get(string id) => id == Seed.ProfileId ? Profile : throw new KeyNotFoundException(id);
    }

    internal sealed class ScriptedUi : IUserInteraction
    {
        public bool ConfirmAnswer = true;
        public readonly List<string> Messages = new List<string>();
        public string? OpenFile(string title, string filter) => null;
        public string? SaveFile(string title, string filter, string defaultName) => null;
        public bool Confirm(string message) { Messages.Add("?" + message); return ConfirmAnswer; }
        public void Inform(string message) => Messages.Add(message);
    }

    internal static class T
    {
        public static ProjectDocument Doc()
        {
            var d = new ProjectDocument();
            d.Info.Name = "KSD sample project"; d.Settings.ReactionsIncludeStemWeight = true;
            d.Settings.Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, AllowableSource = "test report",
                UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 };
            d.Settings.Detailing = new DetailingInput
            {
                AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10,
                BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = 0.3, CrackWidthLimitProvenance = "spec",
                CrackLoadDuration = CrackLoadDuration.ShortTerm, CharacteristicTensileStrength5MPa = 2.0, TensileStrengthJustification = "C30/37 table (test)",
                TensileStrengthProvenance = "test", LapsPresent = false,
            };
            d.Settings.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" };
            return d;
        }

        /// <summary>F01, column c (m), SLS N_s and ULS 1.4·N_s (γ_G 1.35), concentric, engineer-confirmed.</summary>
        public static FoundationRecord F01(string id, double nSls, double x = 0, double y = 0, double c = 0.4) => new FoundationRecord
        {
            Ref = id, Type = FoundationType.F01, SupportCxM = c, SupportCyM = c, X = x, Y = y,
            Combinations =
            {
                new CombinationRecord { Id = "SLS", Situation = DesignSituation.SLS, SlsType = SlsCombinationType.QuasiPermanent, PermanentFactor = 1, SurchargeFactor = 1, UpliftFactor = 1, Fz = -nSls, ConfirmedBy = "eng" },
                new CombinationRecord { Id = "ULS", Situation = DesignSituation.ULS, PermanentFactor = 1.35, SurchargeFactor = 1, UpliftFactor = 1, Fz = -1.4 * nSls, ConfirmedBy = "eng" },
            },
        };

        public static ProjectWorkspace Ws(params FoundationRecord[] recs)
        {
            var d = Doc(); d.Foundations.AddRange(recs);
            return new ProjectWorkspace(d, new TestProfiles());
        }

        public static string TempFile() => Path.Combine(Path.GetTempPath(), "ksd-b10-" + Guid.NewGuid().ToString("N") + ".ksdproj");

        public static string SnapshotJson(string units = "kN_m_C", bool? locked = true)
        {
            var fx = new[] { true, true, true, true, true, true };
            var s = new ReactionSnapshot(new SourceIdentity("ETABS", "22.7.0", 22.7, @"D:\KSD-B09\disposable.EDB", locked, units, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)), "test",
                new[] { new SourceSupport("1", 10, 20, 0, fx, false), new SourceSupport("2", 16, 20, 0, fx, false) },
                new[] { new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"), new SourceCombination("SLS1", SourceComboType.LinearAdditive, "0"),
                        new SourceCombination("RSA-X", SourceComboType.Envelope, "1") },
                new[]
                {
                    new SourceReactionRow("1", "ULS1", "", 0, 0, 0, 2100, 0, 0, 0), new SourceReactionRow("1", "SLS1", "", 0, 0, 0, 1500, 0, 0, 0),
                    new SourceReactionRow("2", "ULS1", "", 0, 0, 0, 2000, 0, 0, 0), new SourceReactionRow("2", "SLS1", "", 0, 0, 0, 1450, 0, 0, 0),
                    new SourceReactionRow("1", "RSA-X", "Max", 0, 0, 0, 300, 0, 0, 0),
                }, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)) { Origin = "simulated" };
            return ReactionSnapshotJson.Serialize(s);
        }
    }

}
