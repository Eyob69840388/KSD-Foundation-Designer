using System;
using System.Linq;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>R1-T10: the new declarations are stored in the project, mark designs stale and reach the engine.</summary>
    public sealed class R1T10_ProjectDeclarationTests
    {
        [Fact]
        public void Declarations_are_stored_and_start_undeclared()
        {
            Assert.Null(new ProjectDocument().Settings.ReactionsIncludeStemWeight);
            Assert.Equal(SlsCombinationType.NotDeclared, new CombinationRecord().SlsType);
            var ws = T.Ws(T.F01("F1", 1500));
            var bar = new BarSpec(16, 100); ws.Evaluate("F1", 2800, 2800, 500, bar, bar);
            Assert.False(ws.IsStale(ws.Document.Get("F1")));
            ws.Edit(d => d.Get("F1").Combinations[0].SlsType = SlsCombinationType.Characteristic);
            Assert.True(ws.IsStale(ws.Document.Get("F1")));
            ws.Evaluate("F1", 2800, 2800, 500, bar, bar);
            Assert.DoesNotContain(ws.State("F1")!.Result![Detailing.CrackCheckId]!.Details, d => d.LoadCaseId == "SLS");
            ws.Edit(d => d.Settings.ReactionsIncludeStemWeight = false);
            Assert.True(ws.IsStale(ws.Document.Get("F1")));
            ws.Edit(d => d.Imports.Add(new ImportProvenance { UnmappedCombinations = { "ENV" }, UnmappedAcknowledgedBy = "eng", UnmappedAcknowledgedUtc = new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc) }));

            var back = ProjectJson.Deserialize(ProjectJson.Serialize(ws.Document));
            Assert.Equal(SlsCombinationType.Characteristic, back.Get("F1").Combinations[0].SlsType);
            Assert.False(back.Settings.ReactionsIncludeStemWeight);
            Assert.Equal("ENV", Assert.Single(back.Imports[0].UnmappedCombinations)); Assert.Equal("eng", back.Imports[0].UnmappedAcknowledgedBy);
        }
    }
}
