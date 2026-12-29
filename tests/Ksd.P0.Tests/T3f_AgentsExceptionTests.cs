using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ksd.Abstractions;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// R1-T3f (PM log 2026-12-29 20:10, item 1; 20:15 item 1): the AGENTS.md exception for option C. OpenFile, ApplicationStart and
    /// ApplicationExit(false) are permitted only on the ETABS instance KSD started for the run, after the path check; they must not be
    /// reachable from the live-session code.
    /// </summary>
    public sealed class T3f_AgentsExceptionTests
    {
        private const string IsolatedSite = "src/Ksd.Infrastructure.Etabs/EtabsIsolatedCopySession.cs";

        /// <summary>The three CSI calls of the exception, as calls (not the UI's file dialog IUserInteraction.OpenFile).</summary>
        private static readonly Regex ExceptionCall = new Regex(@"\.\s*File\s*\.\s*OpenFile\s*\(|\.\s*ApplicationStart\s*\(|\.\s*ApplicationExit\s*\(");

        /// <summary>Code that runs against, or holds data of, the engineer's live session.</summary>
        private static readonly string[] LiveSessionCode =
        {
            "tools/Ksd.Etabs.Plugin/cPlugin.cs",                                   // runs inside the live ETABS
            "src/Ksd.Abstractions/LiveSelectionFile.cs",                           // ILiveModelReads, LiveSessionReader
            "src/Ksd.Infrastructure.Etabs/EtabsSourceReader.cs",                   // the attach (live) reader
            "src/Ksd.Infrastructure.Etabs/EtabsSourceReader.OutputSelection.cs",
            "src/Ksd.Application/IsolatedCopyExtraction.cs",                       // has no live handle; reaches the copy only via the session port
        };

        private static string Code(string rel) => ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(Path.Combine(Repo.Root(), rel)));

        [Fact]
        public void Agents_md_carries_the_exception_exactly_and_cites_the_pm_ruling()
        {
            var a = File.ReadAllText(Path.Combine(Repo.Root(), "AGENTS.md"));
            Assert.Contains("PM log 2026-12-29 20:10", a);
            Assert.Contains("`OpenFile`, `ApplicationStart` and `ApplicationExit(false)` are permitted **only on the ETABS instance that KSD itself started for the run**, and only after G3 has confirmed that its model path lies inside that run's own folder.", a);
            Assert.Contains("They remain forbidden on every other instance, including the engineer's live session (G1/G2). Never by process name, never a Save.", a);
            Assert.Contains("- Forbidden everywhere: `Save`,", a);   // the general rule stays
            // T3g (PM log 2026-12-29 20:50, AUD-R1-034): positively identified instance only
            Assert.Contains("**Positively identified** (PM log 2026-12-29 20:50, AUD-R1-034)", a);
            Assert.Contains("`ApplicationExit(false)` and a forced end by PID apply only to a positively identified KSD-started PID, never to the live PID or an unknown one.", a);
        }

        [Fact]
        public void The_three_members_are_called_only_in_the_isolated_copy_session()
        {
            var root = Repo.Root();
            var callers = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(root, "tools"), "*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .Where(f => ExceptionCall.IsMatch(ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(f))))
                .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
                .Where(f => !f.StartsWith("tools/r1-") && !f.StartsWith("tools/eng02"))   // research tools: not production (G2.4 scan covers their references)
                .ToArray();
            Assert.Equal(new[] { IsolatedSite }, callers);
            var site = Code(IsolatedSite);
            Assert.All(Regex.Matches(site, @"\.\s*ApplicationExit\s*\(([^)]*)\)").Cast<Match>(), m => Assert.Equal("false", m.Groups[1].Value.Trim()));   // never a save
            Assert.DoesNotMatch(@"\.\s*Save\w*\s*\(|GetObject\s*\(|GetObjectProcess|GetProcessesByName", site);
            // the instance is one KSD started: the app object comes from CreateObjectProgID, and the session is constructed only by the launcher
            Assert.Single(Regex.Matches(site, @"new\s+EtabsIsolatedCopySession\s*\(").Cast<Match>());
            Assert.Matches(@"internal\s+sealed\s+class\s+EtabsIsolatedCopySession", site);
            Assert.Contains("CreateObjectProgID", site);
            // T3g (AUD-R1-034): ApplicationExit is called in one place only, CloseWithoutSaving; the start failure and the release never exit
            Assert.Single(Regex.Matches(site, @"\.\s*ApplicationExit\s*\(").Cast<Match>());
            int close = site.IndexOf("public OperationResult<bool> CloseWithoutSaving()", StringComparison.Ordinal);
            int exit = site.IndexOf(".ApplicationExit(", StringComparison.Ordinal);
            int release = site.IndexOf("public void ReleaseWithoutExit()", StringComparison.Ordinal);
            Assert.True(close > 0 && exit > close && release > exit, "ApplicationExit only inside CloseWithoutSaving");
            var start = site.Substring(site.IndexOf("internal static OperationResult<IIsolatedEtabsSession> Start()", StringComparison.Ordinal));
            start = start.Substring(0, start.IndexOf("public OperationResult<bool> OpenCopy", StringComparison.Ordinal));
            Assert.DoesNotContain("CloseWithoutSaving", start);
        }

        [Fact]
        public void The_members_are_not_reachable_from_the_live_session_code()
        {
            foreach (var f in LiveSessionCode)
            {
                var code = Code(f);
                Assert.DoesNotMatch(ExceptionCall, code);
                Assert.DoesNotContain("EtabsIsolatedCopySession", code);   // no live code can construct or reach the copy session
            }
            // the live interface has no such member; the plug-in project references no KSD assembly (it cannot reach the copy session)
            Assert.DoesNotContain(typeof(ILiveModelReads).GetMembers().Select(m => m.Name), n => n is "OpenFile" or "ApplicationStart" or "ApplicationExit" || n.StartsWith("Save"));
            Assert.DoesNotContain("ProjectReference", File.ReadAllText(Path.Combine(Repo.Root(), "tools/Ksd.Etabs.Plugin/Ksd.Etabs.Plugin.csproj")));
            // the attach mode of the tool never starts the isolated launcher
            var tool = Code("tools/Ksd.Etabs.Extract/Program.cs");
            var attach = tool.Substring(0, tool.IndexOf("private static int RunIsolatedCopy(", StringComparison.Ordinal));
            Assert.DoesNotContain("new EtabsIsolatedCopyLauncher(", attach.Substring(attach.IndexOf("static int Run(", StringComparison.Ordinal)));
        }

        [Fact]
        public void OpenFile_only_for_a_path_inside_the_run_folder_and_Set_or_Results_only_after_the_g3_check()
        {
            var run = Code("src/Ksd.Application/IsolatedCopyExtraction.cs");
            int pre = run.IndexOf("InsideFolder(copy, folder)", StringComparison.Ordinal), open = run.IndexOf("session.OpenCopy(", StringComparison.Ordinal);
            int g3 = run.IndexOf("InsideFolder(id.ModelPath, folder)", StringComparison.Ordinal), select = run.IndexOf("session.SelectForOutput(", StringComparison.Ordinal);
            int react = run.IndexOf("session.ReadReactions(", StringComparison.Ordinal);
            Assert.True(pre > 0 && pre < open, "the path to open is checked before OpenFile");
            Assert.True(open < g3 && g3 < select && g3 < react, "G3 runs before any Set or Results call");
            // T3g (AUD-R1-034): the positive identification comes before the path check and OpenFile; exit only when identified
            int ident = run.IndexOf("PositivelyNew(session.ProcessId", StringComparison.Ordinal);
            Assert.True(ident > 0 && ident < pre, "the new PID is identified before OpenFile");
            Assert.Contains("if (session != null && identified) CloseCopy(", run);
            Assert.Contains("session.ReleaseWithoutExit()", run);
        }
    }
}
