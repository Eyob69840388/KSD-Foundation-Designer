using System;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Pipeline;
using Ksd.Integration.Import;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// R1-T3b (backlog R1.1, PM log 2026-12-21 16:00): a new ETABS import carries the declared G_k and "Allow thinner footing" over to a
    /// column footing whose support name and coordinates (within 1 mm) are unchanged, as "carried; confirm". They are not used until the
    /// engineer confirms them; until then they are an open item. Nothing is carried when the name or the position changed.
    /// </summary>
    public sealed class R1T3b_CarryOverTests
    {
        internal const string Src = "load take-down rev 3, DL+SDL", By = "Eng A", Why = "FEM model rev B";

        /// <summary>Snapshot with support 1 at (x1, y1) (m) and support 2 at (16, 20).</summary>
        internal static string Snapshot(string name1 = "1", double x1 = 10, double y1 = 20, double n1 = 1500, double z1 = 0)
        {
            var fx = new[] { true, true, true, true, true, true };
            var s = new ReactionSnapshot(new SourceIdentity("ETABS", "22.7.0", 22.7, @"D:\KSD-T3b\disposable.EDB", true, "kN_m_C", new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc)), "test",
                new[] { new SourceSupport(name1, x1, y1, z1, fx, false), new SourceSupport("2", 16, 20, 0, fx, false) },
                new[] { new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"), new SourceCombination("SLS1", SourceComboType.LinearAdditive, "0") },
                new[]
                {
                    new SourceReactionRow(name1, "ULS1", "", 0, 0, 0, n1 * 1.4, 0, 0, 0), new SourceReactionRow(name1, "SLS1", "", 0, 0, 0, n1, 0, 0, 0),
                    new SourceReactionRow("2", "ULS1", "", 0, 0, 0, 2000, 0, 0, 0), new SourceReactionRow("2", "SLS1", "", 0, 0, 0, 1450, 0, 0, 0),
                }, new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc)) { Origin = "simulated" };
            return ReactionSnapshotJson.Serialize(s);
        }

        /// <summary>Complete import of both supports as column footings; <paramref name="ref1"/> renames the first footing reference.</summary>
        internal static ImportOutcome Import(ProjectWorkspace ws, string json, double distance = 1.5, string? ref1 = null)
        {
            var vm = new ImportViewModel(ws, new ScriptedUi());
            vm.LoadText(json);
            var s = vm.Session;
            foreach (var p in s.Supports) p.Selected = true;
            s.ProposeColumnFootings();
            if (ref1 != null) s.Definitions[0].Ref = ref1;
            foreach (var c in s.Combinations) { c.Include = true; c.ConfirmedBy = "eng"; }
            s.Combinations.Single(c => c.Name == "SLS1").SlsType = SlsCombinationType.QuasiPermanent;
            s.SupportToFoundingPlaneM = distance;
            foreach (var d in s.Definitions) { d.SupportCxM = 0.4; d.SupportCyM = 0.4; }
            Assert.Empty(s.Validate());
            return vm.Apply()!;
        }

        /// <summary>First import, then G_k and "Allow thinner footing" declared on F-1 (none on F-2).</summary>
        internal static (ProjectWorkspace Ws, FoundationListViewModel List) Declared()
        {
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            Import(ws, Snapshot());
            var list = new FoundationListViewModel(ws);
            Assert.Null(list.DeclarePermanentLoad("F-1", 900, Src));
            Assert.Null(list.AllowThinnerFooting("F-1", By, Why));
            return (ws, list);
        }

        [Fact]
        public void Unchanged_support_carries_both_declarations_as_carried_confirm_and_uses_neither()
        {
            var (ws, list) = Declared();
            var o = Import(ws, Snapshot(n1: 1600));                                     // new reactions, same support name and position
            var f1 = ws.Document.Get("F-1");
            Assert.Equal(-1600, f1.Combinations.Single(c => c.Id == "SLS1").Fz, 6);       // the new reactions replaced the old ones
            // shown in the import list as "carried; confirm"
            var line = Assert.Single(o.Carried);
            Assert.StartsWith("F-1: carried; confirm: G_k = 900 kN (source: " + Src + ")", line);
            Assert.Contains("\"Allow thinner footing\" (declared by " + By + ": " + Why + ")", line);
            Assert.Contains(line, o.Imported);
            Assert.DoesNotContain(o.Imported, x => x.StartsWith("F-2") && x.Contains("carried"));
            // not used: the active declarations stay empty, sizing keeps the limit, the engine reads no G_k
            Assert.Null(f1.ColumnPermanentKN); Assert.Null(f1.ColumnPermanentSource); Assert.Null(f1.ThinnerFooting);
            Assert.Equal(900, f1.Carried!.ColumnPermanentKN); Assert.Equal(By, f1.Carried.ThinnerFooting!.Engineer);
            Assert.Equal(ReactionSnapshotJson.Sha256(Snapshot(n1: 1600)), f1.Carried.SnapshotSha256);
            Assert.False(ModelFactory.Preferences(ws.Document, f1).AllowOutsideAnalyticalDomain);
            var m = ModelFactory.Template(ws.Document, f1, ws.Profile);
            Assert.All(m.Combinations, c => Assert.Null(c.Input.ColumnPermanentCharacteristicKN));
            Assert.Contains("carried; confirm", m.CarriedPermanentLoadItem);
            // open items on the Foundations page
            var row = list.Rows.Single(r => r.Ref == "F-1");
            Assert.StartsWith("carried; confirm: G_k = 900 kN", row.Carried);
            Assert.Contains(row.Missing, x => x.StartsWith("G_k carried; confirm"));
            Assert.Contains(row.Missing, x => x.StartsWith("\"Allow thinner footing\" carried; confirm"));
            Assert.Equal("", list.Rows.Single(r => r.Ref == "F-2").Carried);
        }

        [Fact]
        public void Carried_G_k_is_an_open_item_on_RC09_and_RC10_until_confirmed()
        {
            var (ws, list) = Declared();
            Import(ws, Snapshot());
            ws.Evaluate("F-1", 2800, 2800, 600, new BarSpec(16, 150), new BarSpec(16, 150));
            var r = ws.State("F-1")!.Result!;
            foreach (var id in new[] { "RC09-INTERFACE-SHEAR", "RC10-LOCAL-BEARING" })
            {
                var set = r[id]!;
                Assert.DoesNotContain(set.Details, d => d.Result.Status == CheckStatus.Pass);
                Assert.Contains(set.Details, d => d.Result.MissingInputs.Any(x => x.Contains("carried; confirm")) || d.Result.Status == CheckStatus.Blocked);
            }
            Assert.Contains(r.Sets.SelectMany(s => s.Details), d => d.Result.MissingInputs.Any(x => x.StartsWith("G_k carried; confirm")));
            Assert.DoesNotContain(r.Sets.Where(s => s.CheckId != "RC09-INTERFACE-SHEAR" && s.CheckId != "RC10-LOCAL-BEARING").SelectMany(s => s.Details),
                d => d.Result.MissingInputs.Any(x => x.Contains("carried; confirm")));

            Assert.Null(list.ConfirmCarried("F-1", By));
            ws.Evaluate("F-1", 2800, 2800, 600, new BarSpec(16, 150), new BarSpec(16, 150));
            var after = ws.State("F-1")!.Result!;
            Assert.DoesNotContain(after.Sets.SelectMany(s => s.Details), d => d.Result.MissingInputs.Any(x => x.Contains("carried; confirm")));
            Assert.All(ModelFactory.Template(ws.Document, ws.Document.Get("F-1"), ws.Profile).Combinations, c => Assert.Equal(900, c.Input.ColumnPermanentCharacteristicKN));
        }

        [Fact]
        public void Confirm_needs_a_name_and_then_the_declarations_are_used()
        {
            var (ws, list) = Declared();
            Import(ws, Snapshot());
            var f1 = ws.Document.Get("F-1");
            Assert.Contains("name", list.ConfirmCarried("F-1", " "));
            Assert.NotNull(f1.Carried); Assert.Null(f1.ColumnPermanentKN);
            Assert.Contains("no carried", list.ConfirmCarried("F-2", By));
            Assert.Null(list.ConfirmCarried("F-1", "Eng B"));
            Assert.Null(f1.Carried);
            Assert.Equal(900, f1.ColumnPermanentKN);
            Assert.StartsWith(Src + " (carried over by the import of ", f1.ColumnPermanentSource); Assert.Contains("confirmed by Eng B", f1.ColumnPermanentSource);
            Assert.True(f1.ThinnerFootingAllowed); Assert.Equal("Eng B", f1.ThinnerFooting!.Engineer);
            Assert.StartsWith(Why + " (declared by " + By, f1.ThinnerFooting.Reason);
            Assert.True(ModelFactory.Preferences(ws.Document, f1).AllowOutsideAnalyticalDomain);
            Assert.DoesNotContain(list.Rows.Single(r => r.Ref == "F-1").Missing, x => x.Contains("carried; confirm"));
        }

        [Fact]
        public void Discard_or_a_new_declaration_replaces_the_carried_values()
        {
            var (ws, list) = Declared();
            Import(ws, Snapshot());
            list.DiscardCarried("F-1");
            var f1 = ws.Document.Get("F-1");
            Assert.Null(f1.Carried); Assert.Null(f1.ColumnPermanentKN); Assert.Null(f1.ThinnerFooting);

            (ws, list) = Declared();
            Import(ws, Snapshot());
            f1 = ws.Document.Get("F-1");
            Assert.Null(list.DeclarePermanentLoad("F-1", 950, "new take-down"));     // a new G_k drops the carried one, the carried switch stays
            Assert.Null(f1.Carried!.ColumnPermanentKN); Assert.True(f1.Carried.HasThinnerFooting); Assert.Equal(950, f1.ColumnPermanentKN);
            list.WithdrawThinnerFooting("F-1");
            Assert.Null(f1.Carried);
        }

        [Theory]   // within 1 mm the support counts as unchanged
        [InlineData(0.0009, 0)]
        [InlineData(0, -0.001)]
        public void A_change_up_to_1_mm_still_carries(double dx, double dy)
        {
            var (ws, _) = Declared();
            var o = Import(ws, Snapshot(x1: 10 + dx, y1: 20 + dy));
            Assert.Single(o.Carried);
            Assert.NotNull(ws.Document.Get("F-1").Carried);
        }

        [Theory]   // a moved support: nothing is carried, and the import list says why
        [InlineData(0.0011, 0, 0, 1.5)]
        [InlineData(0, -0.5, 0, 1.5)]
        [InlineData(0, 0, 0, 1.6)]   // the founding level moved by 100 mm (another declared distance to the founding plane)
        [InlineData(0, 0, 0.1, 1.5)] // T3d: the support level moved by 100 mm
        public void A_moved_support_carries_nothing(double dx, double dy, double dz, double distance)
        {
            var (ws, list) = Declared();
            var o = Import(ws, Snapshot(x1: 10 + dx, y1: 20 + dy, z1: dz), distance);
            var f1 = ws.Document.Get("F-1");
            Assert.Empty(o.Carried);
            Assert.Null(f1.Carried); Assert.Null(f1.ColumnPermanentKN); Assert.Null(f1.ThinnerFooting);
            // T3d: "support moved" only when the support itself moved; a changed distance to the founding plane is named as such
            string why = distance != 1.5 ? "support 1 did not move, but the founding level changed by -100 mm" : "support 1 moved by";
            Assert.Contains(o.Imported, x => x.StartsWith("F-1: the declared G_k (900 kN) was not carried over: " + why) && x.Contains("Enter G_k"));
            Assert.Contains(o.Imported, x => x.StartsWith("F-1: the declaration \"Allow thinner footing\" was not carried over: " + why));
            Assert.Equal("", list.Rows.Single(r => r.Ref == "F-1").Carried);
        }

        [Fact]
        public void A_renamed_support_carries_nothing()
        {
            var (ws, _) = Declared();
            // the engineer keeps the footing reference F-1 for the renamed support 1A at the same position
            var o = Import(ws, Snapshot(name1: "1A"), ref1: "F-1");
            var f1 = ws.Document.Get("F-1");
            Assert.Empty(o.Carried); Assert.Null(f1.Carried); Assert.Null(f1.ColumnPermanentKN);
            Assert.Contains(o.Imported, x => x.StartsWith("F-1: the declared G_k (900 kN) was not carried over: the support name changed (1 → 1A)"));
            // with the default reference the renamed support is a new footing F-1A, and F-1 keeps its own declarations untouched
            var (ws2, _) = Declared();
            var o2 = Import(ws2, Snapshot(name1: "1A"));
            Assert.Empty(o2.Carried); Assert.Null(ws2.Document.Get("F-1A").Carried); Assert.Equal(900, ws2.Document.Get("F-1").ColumnPermanentKN);
        }

        [Fact]
        public void Wall_footings_are_never_carried()
        {
            var a = new FoundationRecord { Ref = "W-1", Type = FoundationType.F02, SupportNames = { "1", "2" }, X = 13, Y = 20 };
            var b = new FoundationRecord { Ref = "W-1", Type = FoundationType.F02, SupportNames = { "1", "2" }, X = 13, Y = 20 };
            Assert.StartsWith("wall footing (F02)", CarryOver.Mismatch(a, b));
            var c = new FoundationRecord { Ref = "F-1", SupportNames = { "1" }, ImportedSupports = new() { new ImportedSupport { Name = "1", X = 10, Y = 20, Z = 0 } } };
            var d = new FoundationRecord { Ref = "F-1", SupportNames = { "1" }, ImportedSupports = new() { new ImportedSupport { Name = "1", X = 10.001, Y = 19.999, Z = -0.001 } } };
            Assert.Null(CarryOver.Mismatch(c, d));
        }

        [Fact]
        public void An_unconfirmed_carry_is_carried_again_and_survives_save_and_reload()
        {
            var (ws, _) = Declared();
            Import(ws, Snapshot());
            var o = Import(ws, Snapshot(n1: 1700));                                       // re-imported again before confirmation
            Assert.Single(o.Carried); Assert.Equal(900, ws.Document.Get("F-1").Carried!.ColumnPermanentKN);
            var json = ProjectJson.Serialize(ws.Document);
            var back = ProjectJson.Deserialize(json);
            Assert.Equal(json, ProjectJson.Serialize(back));
            Assert.Equal(By, back.Get("F-1").Carried!.ThinnerFooting!.Engineer);
            Assert.Null(back.Get("F-2").Carried);
            // a footing without carried values writes nothing, so its input hash is the same as before T3b
            var f2 = ProjectJson.Serialize(ws.Document.Get("F-2"));
            Assert.DoesNotContain("Carried", f2);
        }
    }
}
