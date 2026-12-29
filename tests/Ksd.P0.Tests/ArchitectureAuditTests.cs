using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Ksd.Abstractions;
using Ksd.Application;
using Xunit;

namespace Ksd.P0.Tests
{
    internal static class Repo
    {
        public static string Root()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "KSD.FoundationDesigner.sln")))
                dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("Repository root (KSD.FoundationDesigner.sln) not found.");
        }
    }

    /// <summary>
    /// Static audit: code that talks to ETABS must not contain any mutating CSI API call
    /// (FD-01 SRS-18; FD-02 §5; MDP P0-01 "never unlock, save or analyze source").
    /// This is a guard against regressions; the live smoke test supplies the runtime evidence.
    /// </summary>
    public sealed class ForbiddenEtabsApiAuditTests
    {
        // Member names that mutate the model, its state or the application lifetime.
        private static readonly string[] Forbidden =
        {
            "ApplicationStart", "ApplicationExit", "InitializeNewModel", "SetModelIsLocked",
            "RunAnalysis", "SetRunCaseFlag", "DeleteResults", "SetPresentUnits",
            "NewBlank", "NewGridOnly", "NewSteelDeck", "OpenFile", "Save", "SetActiveDOF",
            "DeselectAllCasesAndCombosForOutput", "SetLoadCombo", "Unlock",
            // R1-CI4: SetCaseSelectedForOutput / SetComboSelectedForOutput, ApplicationStart, ApplicationExit and OpenFile are allowed ONLY in the
            // separate instance on the disposable copy (EtabsIsolatedCopySession.cs); IsolatedCopyAuditTests pins how they are used there.
            // The EV-04C-I02 attached-session site (EtabsSourceReader.OutputSelection.cs) no longer has any exception.
            "SetCaseSelectedForOutput", "SetComboSelectedForOutput",
        };

        /// <summary>R1-CI4: the only site allowed to start ETABS, open a file, select for output and exit, all on the disposable copy.</summary>
        internal const string IsolatedSite = "EtabsIsolatedCopySession.cs";
        internal static readonly string[] IsolatedSiteMembers = { "ApplicationStart", "ApplicationExit", "OpenFile", "SetCaseSelectedForOutput", "SetComboSelectedForOutput" };

        [Fact]
        public void Etabs_facing_code_contains_no_mutating_api_calls()
        {
            var root = Repo.Root();
            var files = new[] { "src/Ksd.Infrastructure.Etabs", "tools/Ksd.P0.Smoke", "tools/Ksd.Etabs.Extract", "tools/Ksd.Etabs.Plugin" }
                .SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.cs", SearchOption.AllDirectories))
                .ToArray();
            Assert.NotEmpty(files);

            var violations = (from f in files
                              let code = StripComments(File.ReadAllText(f))
                              from name in Forbidden
                              where !(Path.GetFileName(f) == IsolatedSite && IsolatedSiteMembers.Contains(name))
                              where Regex.IsMatch(code, @"\.\s*" + Regex.Escape(name) + @"\s*\(")
                              select $"{Path.GetFileName(f)}: .{name}(").ToArray();
            Assert.True(violations.Length == 0, "Forbidden ETABS API calls found: " + string.Join("; ", violations));
        }

        [Fact]
        public void Audit_detects_a_planted_violation()
        {
            const string planted = "void X(){ _model.File.Save(@\"c:\\a.EDB\"); /* .Save( in comment is ignored */ }";
            var code = StripComments(planted);
            Assert.Matches(@"\.\s*Save\s*\(", code);
            Assert.Single(Regex.Matches(code, @"\.\s*Save\s*\(").Cast<Match>());
        }

        internal static string StripComments(string code)
        {
            code = Regex.Replace(code, @"/\*.*?\*/", "", RegexOptions.Singleline);
            return Regex.Replace(code, @"//[^\n]*", "");
        }
    }

    /// <summary>Batch 11A-C1 F-2/F-3: API discovery and instance choice (CSI-free logic, linked from Ksd.Infrastructure.Etabs).</summary>
    public sealed class EtabsLocationTests
    {
        [Fact]
        public void Pid_attach_identity_requires_the_window_to_name_the_reported_model()
        {
            Assert.True(Ksd.Infrastructure.Etabs.EtabsLocation.WindowShowsModel("ETABS Ultimate 22.7.0 - B06-F01", @"C:\KSD-B06\fixture\B06-F01.EDB"));
            Assert.False(Ksd.Infrastructure.Etabs.EtabsLocation.WindowShowsModel("ETABS Ultimate 22.7.0 - Real-Project", @"C:\KSD-B06\fixture\B06-F01.EDB"));
            Assert.Null(Ksd.Infrastructure.Etabs.EtabsLocation.WindowShowsModel("", @"C:\x\B06-F01.EDB"));
            Assert.Null(Ksd.Infrastructure.Etabs.EtabsLocation.WindowShowsModel("ETABS", null));
            Assert.Equal(4242, Ksd.Infrastructure.Etabs.EtabsLocation.ChooseInstance(4242, new[] { (4242, "a"), (5151, "b") }).Pid);   // explicit PID wins over "several running"
        }

        [Fact]
        public void Api_dll_is_looked_up_in_env_then_running_instance_then_installed_etabs_22_folders_highest_first()
        {
            var c = Ksd.Infrastructure.Etabs.EtabsLocation.ApiDirectoryCandidates(@"D:\api",
                new[] { @"E:\CSI\ETABS 22\ETABS.exe" },
                new[] { @"C:\Program Files\Computers and Structures\ETABS 21", @"C:\Program Files\Computers and Structures\ETABS 22",
                        @"C:\Program Files\Computers and Structures\ETABS 22.7" });
            Assert.Equal(@"D:\api", c[0]);
            Assert.Equal(@"E:\CSI\ETABS 22", c[1]);
            Assert.Equal(@"C:\Program Files\Computers and Structures\ETABS 22.7", c[2]);
            Assert.Equal(@"C:\Program Files\Computers and Structures\ETABS 22", c[3]);
            Assert.DoesNotContain(c, d => d.EndsWith("ETABS 21"));            // other major versions are never used
            Assert.Equal(new[] { @"E:\CSI\ETABS 22" }, Ksd.Infrastructure.Etabs.EtabsLocation.ApiDirectoryCandidates(null, new[] { @"E:\CSI\ETABS 22\ETABS.exe", @"e:\csi\etabs 22\ETABS.exe" }, null!));
        }

        [Fact]
        public void Instance_choice_never_guesses_between_several_etabs()
        {
            var L = Ksd.Infrastructure.Etabs.EtabsLocation.ChooseInstance;
            Assert.Equal(4712, L(null, new[] { (4712, "B06-F01") }).Pid);
            var many = L(null, new[] { (1, "B06-F01"), (2, "Real project") });
            Assert.Null(many.Pid);
            Assert.Contains("Several ETABS instances", many.Reason);
            Assert.Contains("--etabs-pid", many.Reason);
            Assert.Equal(2, L(2, new[] { (1, "a"), (2, "b") }).Pid);
            Assert.Null(L(9, new[] { (1, "a") }).Pid);                           // a PID that is not ETABS is refused
            Assert.Contains("No running ETABS", L(null, Array.Empty<(int, string)>()).Reason);
        }

        [Fact]
        public void Tools_install_the_resolver_before_any_csi_code_and_never_copy_the_api()
        {
            foreach (var t in new[] { "tools/Ksd.Etabs.Extract", "tools/Ksd.P0.Smoke" })
            {
                var code = File.ReadAllText(Path.Combine(Repo.Root(), t, "Program.cs"));
                var main = code.Substring(code.IndexOf("static int Main(", StringComparison.Ordinal));
                main = main.Substring(0, main.IndexOf("static int Run(", StringComparison.Ordinal));
                Assert.Contains("EtabsApiResolver.Install()", main);
                Assert.DoesNotContain("EtabsSourceReader", main);
            }
            foreach (var proj in new[] { "src/Ksd.Infrastructure.Etabs/Ksd.Infrastructure.Etabs.csproj", "tools/Ksd.Etabs.Plugin/Ksd.Etabs.Plugin.csproj" })
                Assert.Contains("<Private>false</Private>", File.ReadAllText(Path.Combine(Repo.Root(), proj)));
        }
    }

    /// <summary>
    /// Batch 11A: the native plug-in is a thin launcher. ETABS loads it in-process, so it may touch only the plug-in contract and
    /// the read-only model path; it must not extract data, keep the model, or load KSD/CSI-facing assemblies beyond the linked
    /// dependency-free launch contract.
    /// </summary>
    public sealed class EtabsPluginLauncherAuditTests
    {
        private static string Root => Repo.Root();

        /// <summary>R1-CI4 (option C, 19:20 addendum): the read-only calls the plug-in may make on the LIVE session. Nothing else; no Set*.</summary>
        public static readonly string[] LiveSessionMembers =
            { "GetModelFilename", "GetModelIsLocked", "GetPresentUnits", "Analyze.GetCaseStatus", "SelectObj.GetSelected", "PointObj.GetCoordCartesian" };

        [Fact]
        public void Plugin_uses_only_the_contract_and_read_only_live_members_each_tagged_unverified()
        {
            var code = ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(Path.Combine(Root, "tools/Ksd.Etabs.Plugin/cPlugin.cs")));
            var sapMembers = Regex.Matches(code, @"\bSapModel\s*\.\s*([A-Za-z_]\w*(?:\s*\.\s*[A-Za-z_]\w*)*)").Cast<Match>()
                .Select(m => Regex.Replace(m.Groups[1].Value, @"\s", "")).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.Equal(LiveSessionMembers.OrderBy(x => x, StringComparer.Ordinal).ToArray(), sapMembers);
            // the guard of the PO decision: no Set* (or other mutating) call anywhere in the code that runs inside the live ETABS
            Assert.DoesNotMatch(@"\.\s*(Set[A-Z]\w*|Clear\w*|Deselect\w*|Delete\w*|Save\w*|Run\w*|Unlock\w*|OpenFile|ApplicationStart|ApplicationExit|ClearSelection)\s*\(", code);
            code = File.ReadAllText(Path.Combine(Root, "tools/Ksd.Etabs.Plugin/cPlugin.cs"));
            var cbMembers = Regex.Matches(code, @"\bISapPlugin\s*\.\s*([A-Za-z_]\w*)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToArray();
            Assert.Equal(new[] { "Finish" }, cbMembers);
            Assert.Contains("finally", code);   // Finish is always called
            foreach (var l in code.Split('\n').Where(l => Regex.IsMatch(l, @"SapModel\s*\.|ISapPlugin\s*\.|class cPlugin|int Info\(|void Main\(")))
                Assert.Contains("[UNVERIFIED-API]", l);
            // no stored model reference: R1-CI4 allows exactly one instance field, in the read-only wrapper LiveModelReads (criterion G2.1),
            // which lives only for the call to Main; no static or other field
            Assert.DoesNotMatch(@"\bstatic\s+(?:readonly\s+)?cSapModel\s+\w+\s*[;=]", code);
            Assert.Single(Regex.Matches(code, @"\b(?:private|readonly)\s+(?:readonly\s+)?cSapModel\b").Cast<Match>());
            Assert.Contains("private readonly cSapModel SapModel;", code.Substring(code.IndexOf("class LiveModelReads : ILiveModelReads", StringComparison.Ordinal)));
            var stripped = ForbiddenEtabsApiAuditTests.StripComments(code);
            Assert.DoesNotMatch(@"\bHelper\b|GetObject|CreateObject|Results|RespCombo|DatabaseTables|LoadCases|\bSetup\b", stripped);
            // every live read goes through the wrapper: outside it, only Main's GetModelFilename touches SapModel
            var outside = stripped.Substring(0, stripped.IndexOf("class LiveModelReads", StringComparison.Ordinal));
            Assert.Equal(new[] { "GetModelFilename" }, Regex.Matches(outside, @"\bSapModel\s*\.\s*(\w+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToArray());
        }

        [Fact]
        public void Plugin_project_loads_no_ksd_assembly_and_does_not_copy_the_csi_api()
        {
            var proj = File.ReadAllText(Path.Combine(Root, "tools/Ksd.Etabs.Plugin/Ksd.Etabs.Plugin.csproj"));
            Assert.DoesNotContain("ProjectReference", proj);
            Assert.Contains("<Private>false</Private>", proj);
            var linked = Regex.Matches(proj, @"Compile Include=""([^""]+)""").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            // R1-CI4 adds the dependency-free live selection format, written by the plug-in
            Assert.Equal(new[] { @"..\..\src\Ksd.Presentation\PluginLaunch.cs", @"..\..\src\Ksd.Abstractions\LiveSelectionFile.cs" }, linked);
            foreach (var rel in new[] { "src/Ksd.Presentation/PluginLaunch.cs", "src/Ksd.Abstractions/LiveSelectionFile.cs" })
            {
                var contract = File.ReadAllText(Path.Combine(Root, rel));
                var usings = Regex.Matches(contract, @"^using\s+([\w.]+);", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
                Assert.All(usings, u => Assert.StartsWith("System", u));
            }
        }
    }

    /// <summary>
    /// PM review #4 finding 5: positive allowlist. The adapter may use only these CSI members; any
    /// new member must be added here deliberately, documented in docs/dev/P0-01/ETABS-API-Allowlist.md
    /// and verified live. Each use must carry the [UNVERIFIED-API] tag until P0-01-C confirms it.
    /// </summary>
    public sealed class EtabsApiAllowlistAuditTests
    {
        public static readonly string[] Allowlist =
        {
            "Helper", "GetObject", "GetObjectProcess", "SapModel", "GetVersion", "GetModelFilename", "GetModelIsLocked", "GetPresentUnits",
            // Batch 06 (read-only reaction extraction); sub-members are pinned by SubAllowlist.
            "PointObj", "RespCombo", "Results",
        };

        /// <summary>Batch 06: the only members allowed on the PointObj / RespCombo / Results interfaces.</summary>
        public static readonly string[] SubAllowlist =
        {
            "PointObj.GetNameList", "PointObj.GetRestraint", "PointObj.GetCoordCartesian", "PointObj.GetLocalAxes",
            "RespCombo.GetNameList", "RespCombo.GetTypeOAPI", "Results.JointReact",
        };

        [Fact]
        public void Reaction_reads_use_only_allowlisted_sub_members_and_never_touch_output_setup()
        {
            var code = ApiBranch();
            var used = Regex.Matches(code, @"\b_model\s*\.\s*(PointObj|RespCombo|Results)\s*\.\s*([A-Za-z_]\w*)")
                .Cast<Match>().Select(m => m.Groups[1].Value + "." + m.Groups[2].Value).Distinct().ToArray();
            Assert.NotEmpty(used);
            var outside = used.Except(SubAllowlist).ToArray();
            Assert.True(outside.Length == 0, "Sub-members outside the allowlist: " + string.Join(", ", outside));
            Assert.DoesNotMatch(@"\.\s*Setup\b", code);   // output selection is the operator's, never KSD's
            Assert.DoesNotMatch(@"\.\s*DatabaseTables\b", code);
        }

        // Types constructed in the adapter that are NOT CSI types (KSD contracts and BCL).
        private static readonly System.Collections.Generic.HashSet<string> KsdOrFrameworkTypes =
            new System.Collections.Generic.HashSet<string>(
                typeof(SourceIdentity).Assembly.GetTypes().Select(t => t.Name.Split('`')[0])
                    .Concat(new[] { "List", "Exception", "InvalidOperationException", "ArgumentException", "Dictionary" }));

        private static string ApiBranch()
        {
            var code = File.ReadAllText(Path.Combine(Repo.Root(), "src/Ksd.Infrastructure.Etabs/EtabsSourceReader.cs"));
            int start = code.IndexOf("#if KSD_ETABS_API", code.IndexOf("class EtabsSourceReader", StringComparison.Ordinal), StringComparison.Ordinal);
            int end = code.IndexOf("#else", start, StringComparison.Ordinal);
            Assert.True(start > 0 && end > start, "API branch not found");
            return code.Substring(start, end - start);
        }

        [Fact]
        public void Adapter_uses_only_allowlisted_csi_members()
        {
            var code = ApiBranch();
            // Member accesses on the CSI objects held by the adapter, plus construction of CSI types.
            var used = Regex.Matches(code, @"\b(?:_model|_app|helper)\s*\.\s*([A-Za-z_]\w*)")
                .Cast<Match>().Select(m => m.Groups[1].Value)
                .Concat(Regex.Matches(code, @"new\s+([A-Za-z_]\w*)\s*[(<]").Cast<Match>().Select(m => m.Groups[1].Value)
                    .Where(t => !KsdOrFrameworkTypes.Contains(t)))
                .Distinct().ToArray();
            var outside = used.Except(Allowlist).ToArray();
            Assert.True(outside.Length == 0, "CSI members outside the allowlist: " + string.Join(", ", outside));
        }

        [Fact]
        public void Every_csi_call_line_is_tagged_unverified_until_live_confirmation()
        {
            var lines = ApiBranch().Split('\n');
            var untagged = lines.Where(l => Regex.IsMatch(l, @"\b(?:_model|_app|helper)\s*\.\s*(GetObject|GetObjectProcess|SapModel|GetVersion|GetModelFilename|GetModelIsLocked|GetPresentUnits|PointObj|RespCombo|Results)\b|new\s+Helper\s*\("))
                .Where(l => !l.Contains("[UNVERIFIED-API]")).ToArray();
            Assert.True(untagged.Length == 0, "Untagged CSI calls: " + string.Join(" | ", untagged.Select(l => l.Trim())));
        }

        [Fact]
        public void Every_attach_failure_path_releases_partial_references()
        {
            var code = ApiBranch();
            int a = code.IndexOf("AttachToRunningInstance()", StringComparison.Ordinal);
            int b = code.IndexOf("public OperationResult<SourceIdentity> Identify()", a, StringComparison.Ordinal);
            var attach = code.Substring(a, b - a);
            var lines = attach.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].Contains("OperationResult<bool>.Failure")) continue;
                var window = string.Join("\n", lines.Skip(Math.Max(0, i - 3)).Take(4));
                Assert.True(window.Contains("ReleaseAll()"), "Failure return without prior ReleaseAll(): " + lines[i].Trim());
            }
            Assert.Contains("catch (Exception ex)", attach);
            Assert.Contains("ReleaseIfCom(helperObj)", attach);
            Assert.Contains("public void Detach() => ReleaseAll();", code);
        }
    }

    /// <summary>FD-04 T42: no CSI/ETABS reference in the engineering-free layers.</summary>
    public sealed class CoreDependencyAuditTests
    {
        [Theory]
        [InlineData(typeof(OperationResult<>))]
        [InlineData(typeof(SourceProtectionCheck))]
        public void Core_assemblies_do_not_reference_csi(Type typeInAssembly)
        {
            var refs = typeInAssembly.Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "").ToArray();
            Assert.DoesNotContain(refs, n => n.StartsWith("ETABS", StringComparison.OrdinalIgnoreCase)
                                          || n.StartsWith("CSi", StringComparison.OrdinalIgnoreCase)
                                          || n.StartsWith("SAP2000", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void Core_project_files_do_not_reference_csi_or_ui()
        {
            var root = Repo.Root();
            foreach (var proj in new[] { "src/Ksd.Abstractions/Ksd.Abstractions.csproj", "src/Ksd.Application/Ksd.Application.csproj", "src/Ksd.Integration/Ksd.Integration.csproj",
                "src/Ksd.Presentation/Ksd.Presentation.csproj" })
            {
                var text = File.ReadAllText(Path.Combine(root, proj));
                Assert.DoesNotContain("ETABSv1", text);
                Assert.DoesNotContain("CSiAPIv1", text);
                Assert.DoesNotContain("UseWindowsForms", text);
                Assert.DoesNotContain("UseWPF", text);
            }
        }

        [Fact]
        public void Desktop_shell_does_not_reference_csi_and_presentation_has_no_ui_framework_types()
        {
            var root = Repo.Root();
            var shell = File.ReadAllText(Path.Combine(root, "src/Ksd.App.Wpf/Ksd.App.Wpf.csproj"));
            Assert.DoesNotContain("ETABSv1", shell);
            Assert.DoesNotContain("CSiAPIv1", shell);
            Assert.DoesNotContain("Ksd.Infrastructure.Etabs", shell);
            foreach (var f in Directory.GetFiles(Path.Combine(root, "src/Ksd.App.Wpf"), "*.cs").Concat(Directory.GetFiles(Path.Combine(root, "src/Ksd.Presentation"), "*.cs")))
            {
                var text = File.ReadAllText(f);
                Assert.DoesNotContain("ETABSv1", text);
                Assert.DoesNotContain("CSiAPIv1", text);
            }
            foreach (var f in Directory.GetFiles(Path.Combine(root, "src/Ksd.Presentation"), "*.cs"))
            {
                var text = File.ReadAllText(f);
                // ICommand (System.Windows.Input in netstandard's System.ObjectModel) is allowed; WPF/WinForms namespaces are not.
                Assert.DoesNotMatch(new Regex(@"System\.Windows(?!\.Input\b)"), text);
                Assert.DoesNotContain("PresentationFramework", text);
            }
        }

        [Fact]
        public void Reporting_reads_stored_data_only_without_csi_ui_or_engine_recalculation()
        {
            var root = Repo.Root();
            foreach (var dir in new[] { "src/Ksd.Reporting", "src/Ksd.Reporting.Documents" })
            {
                foreach (var proj in Directory.GetFiles(Path.Combine(root, dir), "*.csproj"))
                {
                    var text = File.ReadAllText(proj);
                    Assert.DoesNotContain("ETABSv1", text); Assert.DoesNotContain("CSiAPIv1", text); Assert.DoesNotContain("UseWPF", text);
                }
                foreach (var f in Directory.GetFiles(Path.Combine(root, dir), "*.cs"))
                {
                    var text = File.ReadAllText(f);
                    Assert.DoesNotContain("ETABSv1", text); Assert.DoesNotContain("CSiAPIv1", text);
                    Assert.DoesNotMatch(new Regex(@"System\.Windows"), text);
                    // no engineering recalculation inside report generators: no engine entry points
                    Assert.DoesNotMatch(new Regex(@"\.Design\(\)|FootingSizer\.|FootingGrouper\.|ModelFactory\.|\.Evaluate\("), text);
                }
            }
        }

        [Fact]
        public void Operation_result_failure_requires_diagnostic_and_scope()
        {
            Assert.Throws<ArgumentException>(() => OperationResult<int>.Failure("", "scope"));
            Assert.Throws<ArgumentException>(() => OperationResult<int>.Failure("diag", " "));
            var f = OperationResult<int>.Failure("diag", "scope", true, "ev-1", 3);
            Assert.False(f.IsSuccess);
            Assert.Equal(3, f.ApiReturnCode);
            Assert.True(f.Retryable);
        }
    }
}
