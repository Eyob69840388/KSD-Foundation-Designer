using System.Linq;
using System.Text.Json.Nodes;
using Ksd.Abstractions;
using Ksd.Presentation.Model;
using Xunit;
using static Ksd.Presentation.Tests.R1T3b_CarryOverTests;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// R1-T3d (AUD-R1-032, PM log 2026-12-22 09:00): each imported footing stores the coordinates of its supports as imported
    /// (schema ksd.project/4). A re-import compares with these, never with the footing's editable plan position, and reports
    /// "support moved" only when the support itself moved. Older files have no stored coordinates, so they get no carry-over.
    /// </summary>
    public sealed class R1T3d_StoredSupportTests
    {
        [Fact]
        public void The_import_stores_the_support_coordinates_apart_from_the_plan_position()
        {
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            Import(ws, Snapshot(z1: 0.25));
            var f1 = ws.Document.Get("F-1");
            var s = Assert.Single(f1.ImportedSupports!);
            Assert.Equal(("1", 10.0, 20.0, 0.25), (s.Name, s.X, s.Y, s.Z));
            Assert.Equal(-1.25, f1.FoundingLevelZ, 9);
            ws.Edit(d => d.Get("F-1").X += 0.3);                                         // the plan position is editable; the stored support is not touched
            Assert.Equal(10.0, ws.Document.Get("F-1").ImportedSupports!.Single().X);
        }

        [Fact]   // auditor's case B8: footing moved on the plan by the user, support unchanged: carried, no "support moved"
        public void B8_footing_moved_on_the_plan_with_the_support_unchanged_is_carried()
        {
            var (ws, list) = Declared();
            list.EditOne("F-1", f => f.X += 0.3);
            Assert.Equal(10.3, ws.Document.Get("F-1").X, 9);
            var o = Import(ws, Snapshot(n1: 1600));
            var f1 = ws.Document.Get("F-1");
            var line = Assert.Single(o.Carried);
            Assert.StartsWith("F-1: carried; confirm: G_k = 900 kN (source: " + Src + ")", line);
            Assert.DoesNotContain(o.Imported, x => x.Contains("moved by") || x.Contains("not carried over"));
            Assert.Equal(900, f1.Carried!.ColumnPermanentKN); Assert.Equal(By, f1.Carried.ThinnerFooting!.Engineer);
            Assert.Null(f1.ColumnPermanentKN); Assert.Null(f1.ThinnerFooting);           // still not used before confirmation
        }

        [Fact]   // the support itself moved by 300 mm, the footing was not moved on the plan: nothing is carried, and the move is reported
        public void A_moved_support_is_not_carried_and_is_reported_with_the_support_move()
        {
            var (ws, _) = Declared();
            var o = Import(ws, Snapshot(x1: 10.3));
            var f1 = ws.Document.Get("F-1");
            Assert.Empty(o.Carried); Assert.Null(f1.Carried);
            Assert.Contains(o.Imported, x => x.StartsWith("F-1: the declared G_k (900 kN) was not carried over: support 1 moved by ΔX 300 mm, ΔY 0 mm, ΔZ 0 mm"));
        }

        [Fact]   // footing and support both moved by the same +300 mm: the support moved, so nothing is carried (the plan position is not compared)
        public void A_support_moved_to_where_the_user_had_put_the_footing_is_not_carried()
        {
            var (ws, list) = Declared();
            list.EditOne("F-1", f => f.X += 0.3);
            var o = Import(ws, Snapshot(x1: 10.3));
            Assert.Empty(o.Carried); Assert.Null(ws.Document.Get("F-1").Carried);
            Assert.Contains(o.Imported, x => x.Contains("was not carried over: support 1 moved by ΔX 300 mm"));
        }

        [Fact]   // a version 3 file has no stored support coordinates: they are unknown, so the next import carries nothing and says why
        public void A_version_3_file_opens_with_unknown_supports_and_gets_no_carry_over()
        {
            var (ws, _) = Declared();
            var node = JsonNode.Parse(ProjectJson.Serialize(ws.Document))!; node["Schema"] = "ksd.project/3";
            foreach (var f in node["Foundations"]!.AsArray()) f!.AsObject().Remove("ImportedSupports");
            var d = ProjectJson.Deserialize(node.ToJsonString());
            Assert.Equal("ksd.project/4", d.Schema);
            Assert.All(d.Foundations, f => Assert.Null(f.ImportedSupports));
            Assert.Equal(900, d.Get("F-1").ColumnPermanentKN);                               // the declarations themselves are kept

            var ws3 = new ProjectWorkspace(d, new TestProfiles());
            var o = Import(ws3, Snapshot());                                                 // same support, same position
            Assert.Empty(o.Carried); Assert.Null(ws3.Document.Get("F-1").Carried);
            Assert.Contains(o.Imported, x => x.StartsWith("F-1: the declared G_k (900 kN) was not carried over: the position of support 1 at the previous import is not stored"));
            Assert.DoesNotContain(o.Imported, x => x.Contains("moved by"));
            Assert.NotNull(ws3.Document.Get("F-1").ImportedSupports);                         // stored from now on
        }

        [Fact]   // a version 3 file that somehow lists coordinates is not trusted: that version had no such field
        public void Coordinates_in_a_version_3_file_are_not_trusted()
        {
            var (ws, _) = Declared();
            var node = JsonNode.Parse(ProjectJson.Serialize(ws.Document))!; node["Schema"] = "ksd.project/3";
            Assert.All(ProjectJson.Deserialize(node.ToJsonString()).Foundations, f => Assert.Null(f.ImportedSupports));
        }

        [Fact]   // round trip of version 4; a manual footing writes nothing; the stored coordinates do not enter the input hash
        public void Stored_supports_survive_save_and_reload_and_do_not_change_the_input_hash()
        {
            var (ws, _) = Declared();
            ws.Edit(d => d.Foundations.Add(T.F01("M1", 1500)));
            var json = ProjectJson.Serialize(ws.Document);
            var back = ProjectJson.Deserialize(json);
            Assert.Equal(json, ProjectJson.Serialize(back));
            Assert.Equal(10.0, back.Get("F-1").ImportedSupports!.Single().X);
            Assert.DoesNotContain("ImportedSupports", ProjectJson.Serialize(back.Get("M1")));
            var f1 = ws.Document.Get("F-1"); string h = ws.InputHash(f1);
            ws.Edit(d => d.Get("F-1").ImportedSupports = null);
            Assert.Equal(h, ws.InputHash(ws.Document.Get("F-1")));
        }
    }
}
