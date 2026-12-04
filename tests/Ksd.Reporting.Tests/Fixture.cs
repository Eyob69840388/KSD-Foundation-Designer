using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Presentation;
using Ksd.Presentation.Model;

namespace Ksd.Reporting.Tests
{
    /// <summary>Saved sample projects (TEST-ONLY profile unless stated). Built once per test run and shared read-only.</summary>
    internal sealed class SampleProject : IDisposable
    {
        public string Path { get; }
        public ProjectWorkspace Ws { get; }
        public ProjectRepository Repo { get; }
        public string GroupId { get; }

        private SampleProject(string path, ProjectWorkspace ws, ProjectRepository repo, string groupId) { Path = path; Ws = ws; Repo = repo; GroupId = groupId; }

        /// <summary>F1–F3 grouped (applied), F4 with moments (eccentric: punching restricted in R1), F5 with 60 combinations (long tables).</summary>
        public static SampleProject TestProfile()
        {
            var f4 = T.F01("F4", 900, 0, 8);
            foreach (var c in f4.Combinations) { c.Mx = c.Situation == DesignSituation.SLS ? 90 : 126; c.Fx = c.Situation == DesignSituation.SLS ? 25 : 35; }
            var f5 = T.F01("F5", 1200, 6, 8);
            for (int i = 1; i <= 58; i++)
                f5.Combinations.Add(new CombinationRecord
                {
                    Id = $"ULS-{i:00}", Situation = DesignSituation.ULS, PermanentFactor = 1.35, SurchargeFactor = 1, UpliftFactor = 1,
                    Fz = -1200 * (1.0 + 0.4 * i / 58), My = 2.0 * i, ConfirmedBy = "eng",
                });
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1450, 6), T.F01("F3", 1550, 12), f4, f5);
            ws.Document.Info.Number = "KSD-S10";
            ws.Document.Info.Client = "Sample client";
            ws.Document.Info.Engineer = "Sample engineer";
            ws.GroupAsync(new[] { "F1", "F2", "F3" }, CancellationToken.None).GetAwaiter().GetResult();
            var g = ws.Grouping!.Groups.Single(x => x.MemberRefs.Count == 3);
            ws.ApplyGroup(g.Id);
            ws.Evaluate("F4", 2400, 2400, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            ws.Evaluate("F5", 2600, 2600, 550, new BarSpec(16, 150), new BarSpec(16, 150));
            var path = T.TempFile();
            var repo = ProjectRepository.Create(path, ws.Document);
            repo.Save(ws);
            return new SampleProject(path, ws, repo, g.Id);
        }

        /// <summary>Production seed profile (unverified parameters pending): manual F01 → BLOCKED / NOT VERIFIED with calculated failures underneath.</summary>
        public static SampleProject Production()
        {
            var d = T.Doc(); d.Info.Name = "KSD sample project (production profile)"; d.Info.Number = "KSD-S10P";
            d.Foundations.Add(T.F01("P1", 1500));
            var ws = new ProjectWorkspace(d, new ProductionProfileProvider());
            ws.Evaluate("P1", 2400, 2400, 450, new BarSpec(12, 200), new BarSpec(12, 200));
            var path = T.TempFile();
            var repo = ProjectRepository.Create(path, ws.Document);
            repo.Save(ws);
            return new SampleProject(path, ws, repo, "");
        }

        public string Rev(string footing) => Ws.Document.Get(footing).Design!.RevisionId!;

        public void Dispose() { Repo.Dispose(); try { File.Delete(Path); } catch (IOException) { } }
    }

    internal static class Samples
    {
        private static readonly Lazy<SampleProject> _test = new Lazy<SampleProject>(SampleProject.TestProfile, LazyThreadSafetyMode.ExecutionAndPublication);
        private static readonly Lazy<SampleProject> _prod = new Lazy<SampleProject>(SampleProject.Production, LazyThreadSafetyMode.ExecutionAndPublication);
        public static SampleProject Test => _test.Value;
        public static SampleProject Prod => _prod.Value;
        public static readonly object Gate = new object();
        public static ReportBuilder Builder(SampleProject p) => new ReportBuilder(p.Repo) { Clock = () => new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc) };
    }
}
