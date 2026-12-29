using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using Ksd.Presentation;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>Batch 11A: CSI-free launch contract of the ETABS plug-in (the plug-in itself is NOT VERIFIED in ETABS).</summary>
    public class B11A_PluginLaunchTests
    {
        [Fact]
        public void Arguments_round_trip_and_a_model_is_never_opened_as_a_project()
        {
            var a = PluginLaunch.BuildShellArguments(@"C:\Models\Disposable copy\F01 test.EDB");
            Assert.Equal("--etabs-model \"C:\\Models\\Disposable copy\\F01 test.EDB\"", a);
            var parsed = PluginLaunch.ParseShellArguments(new[] { "--etabs-model", @"C:\Models\Disposable copy\F01 test.EDB" });
            Assert.Null(parsed.ProjectPath);
            Assert.Equal(@"C:\Models\Disposable copy\F01 test.EDB", parsed.EtabsModelPath);
            Assert.Null(PluginLaunch.ParseShellArguments(new[] { @"C:\m\x.edb" }).ProjectPath);
            Assert.Equal(@"C:\p\job.ksd", PluginLaunch.ParseShellArguments(new[] { @"C:\p\job.ksd" }).ProjectPath);
            Assert.Null(PluginLaunch.ParseShellArguments(Array.Empty<string>()).ProjectPath);
            Assert.Equal("", PluginLaunch.BuildShellArguments(""));   // unsaved model: shell starts without a model
            Assert.Throws<ArgumentException>(() => PluginLaunch.BuildShellArguments("C:\\a\"b.EDB"));
            Assert.Contains("does not change the open model", PluginLaunch.ShellNotice("m.EDB"));   // R1-CI4: the plug-in now reads the selection (read-only)
        }

        [Fact]
        public void Shell_resolution_order_and_no_guessing()
        {
            var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string? envValue = null;
            string? Env(string n) => n == PluginLaunch.ShellEnvironmentVariable ? envValue : null;
            var dir = Path.Combine("plug");
            var beside = Path.Combine(dir, PluginLaunch.ShellExeName);
            var cfg = Path.Combine(dir, PluginLaunch.ConfigFileName);

            Assert.Null(PluginLaunch.ResolveShell(dir, Env, files.Contains, _ => null, out var why));
            Assert.Contains("not found", why);

            files.Add(beside);
            Assert.Equal(beside, PluginLaunch.ResolveShell(dir, Env, files.Contains, _ => null, out _));

            files.Add(cfg); files.Add(@"D:\KSD\KsdFoundationDesigner.exe");
            Assert.Equal(@"D:\KSD\KsdFoundationDesigner.exe", PluginLaunch.ResolveShell(dir, Env, files.Contains, _ => "\"D:\\KSD\\KsdFoundationDesigner.exe\"", out _));

            envValue = @"E:\ksd\KsdFoundationDesigner.exe"; files.Add(envValue);
            Assert.Equal(envValue, PluginLaunch.ResolveShell(dir, Env, files.Contains, _ => null, out _));

            envValue = @"E:\ksd\run.bat"; files.Add(envValue);   // only executables
            Assert.Equal(beside, PluginLaunch.ResolveShell(dir, Env, files.Contains, _ => null, out _));
        }
    }
}

namespace Ksd.Presentation.Tests
{
    public class B11A_CodeTableDisplayTests
    {
        [Fact]
        public void Project_setup_lists_every_table_row_as_pending_with_its_key()
        {
            var ws = new ProjectWorkspace(new Ksd.Presentation.Model.ProjectDocument(), new ProductionProfileProvider());
            var vm = new ProjectSetupViewModel(ws);
            var rows = vm.Parameters;
            Assert.Contains(rows, r => r.Id == "P31[rough]" && r.Value == "(null)" && r.Status.StartsWith("PENDING VERIFICATION"));
            Assert.Equal(9, rows.Count(r => r.Id.StartsWith("P18[")));
            Assert.Contains("table rows", vm.VerificationSummary);
        }
    }
}
