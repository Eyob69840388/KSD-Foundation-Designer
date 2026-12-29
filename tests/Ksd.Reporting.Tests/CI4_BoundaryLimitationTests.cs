using System;
using System.IO;
using System.Linq;
using Ksd.Presentation.Model;
using Ksd.Presentation;
using Ksd.Reporting;
using Xunit;

namespace Ksd.Reporting.Tests
{
    /// <summary>PM log 2026-12-29 19:20 (PO decision): the R1 limitation on property and boundary lines is disclosed in the design basis.</summary>
    public sealed class CI4_BoundaryLimitationTests
    {
        private const string Line = "Property and boundary lines are not checked in this version; footings are centred under their columns.";

        private static string RepoRoot()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !d.GetFiles("KSD.FoundationDesigner.sln").Any()) d = d.Parent;
            return d!.FullName;
        }

        [Fact]
        public void The_design_basis_of_the_calculation_report_and_the_summary_states_the_limitation()
        {
            Assert.Equal(Line, ReportBuilder.BoundaryLimitation);
            var path = T.TempFile();
            var ws = T.Ws(T.F01("F1", 900));
            ws.Evaluate("F1", 2400, 2400, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            using (var repo = ProjectRepository.Create(path, ws.Document))
            {
                repo.Save(ws);
                var b = new ReportBuilder(repo);
                Assert.Contains(Line, b.Footing(ws.Document.Get("F1").Design!.RevisionId!).ToJson());
                Assert.Contains(Line, b.ProjectSummary().ToJson());
            }
            File.Delete(path);
            Assert.Contains("**" + Line.TrimEnd('.') + ".**", File.ReadAllText(Path.Combine(RepoRoot(), "docs/dev/Trial-1/TRIAL-GUIDE.md")));
        }
    }
}
