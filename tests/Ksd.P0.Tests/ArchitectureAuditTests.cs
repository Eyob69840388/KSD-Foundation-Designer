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
            "SetCaseSelectedForOutput", "DeselectAllCasesAndCombosForOutput",
            "SetComboSelectedForOutput", "SetLoadCombo", "Unlock",
        };

        [Fact]
        public void Etabs_facing_code_contains_no_mutating_api_calls()
        {
            var root = Repo.Root();
            var files = new[] { "src/Ksd.Infrastructure.Etabs", "tools/Ksd.P0.Smoke" }
                .SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.cs", SearchOption.AllDirectories))
                .ToArray();
            Assert.NotEmpty(files);

            var violations = (from f in files
                              let code = StripComments(File.ReadAllText(f))
                              from name in Forbidden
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

        private static string StripComments(string code)
        {
            code = Regex.Replace(code, @"/\*.*?\*/", "", RegexOptions.Singleline);
            return Regex.Replace(code, @"//[^\n]*", "");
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
            foreach (var proj in new[] { "src/Ksd.Abstractions/Ksd.Abstractions.csproj", "src/Ksd.Application/Ksd.Application.csproj" })
            {
                var text = File.ReadAllText(Path.Combine(root, proj));
                Assert.DoesNotContain("ETABSv1", text);
                Assert.DoesNotContain("CSiAPIv1", text);
                Assert.DoesNotContain("UseWindowsForms", text);
                Assert.DoesNotContain("UseWPF", text);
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
