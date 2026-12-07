using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Ksd.Presentation;

namespace Ksd.App.Wpf
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (_, e) =>
            {
                MessageBox.Show(e.Exception.Message, "KSD Foundation Designer - unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            var ui = new WpfInteraction();
            var vm = new MainViewModel(new ProductionProfileProvider(Environment.GetEnvironmentVariable(ProductionProfileProvider.AllowTestProfileVariable) == "1"), ui, ExtractToolSource.FromEnvironment(ui));
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            vm.UiContext = SynchronizationContext.Current;
            var w = new MainWindow(vm);
            // Batch 11A: an ETABS model path from the plug-in is announced, never opened as a project or read here
            var sa = PluginLaunch.ParseShellArguments(args);
            if (sa.ProjectPath != null && File.Exists(sa.ProjectPath)) vm.Open(sa.ProjectPath);
            if (sa.EtabsModelPath != null) w.Loaded += (_, __) => ui.Inform(PluginLaunch.ShellNotice(sa.EtabsModelPath));
            return app.Run(w);
        }
    }

    /// <summary>File dialogs and message boxes.</summary>
    public sealed class WpfInteraction : IUserInteraction
    {
        public string? OpenFile(string title, string filter)
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = title, Filter = filter + "|All files (*.*)|*.*" };
            return d.ShowDialog() == true ? d.FileName : null;
        }

        public string? SaveFile(string title, string filter, string defaultName)
        {
            var d = new Microsoft.Win32.SaveFileDialog { Title = title, Filter = filter, FileName = defaultName, OverwritePrompt = true };
            if (d.ShowDialog() != true) return null;
            if (File.Exists(d.FileName))
            {
                MessageBox.Show("KSD never overwrites an existing project file. Choose a new file name.", "Save", MessageBoxButton.OK, MessageBoxImage.Warning);
                return null;
            }
            return d.FileName;
        }

        public bool Confirm(string message) => MessageBox.Show(message, "KSD Foundation Designer", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        public void Inform(string message) => MessageBox.Show(message, "KSD Foundation Designer", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>
    /// Live snapshot source: runs the accepted read-only extraction tool (Batch 06, <c>Ksd.Etabs.Extract.exe</c>) on a DISPOSABLE analysed model
    /// chosen by the operator, then loads the snapshot JSON it writes on PASS. The UI process never loads CSI assemblies.
    /// Enabled only when KSD_EXTRACT_TOOL points to the tool executable.
    /// </summary>
    public sealed class ExtractToolSource : ISnapshotSource
    {
        private readonly string _tool; private readonly IUserInteraction _ui;
        private ExtractToolSource(string tool, IUserInteraction ui) { _tool = tool; _ui = ui; }
        public string Description => "Ksd.Etabs.Extract (read-only, disposable model): " + _tool;

        public static ISnapshotSource? FromEnvironment(IUserInteraction ui)
        {
            var p = Environment.GetEnvironmentVariable("KSD_EXTRACT_TOOL");
            return !string.IsNullOrEmpty(p) && File.Exists(p) ? new ExtractToolSource(p!, ui) : null;
        }

        public async Task<string> ExtractAsync(CancellationToken ct)
        {
            var model = _ui.OpenFile("Select the DISPOSABLE analysed ETABS model copy (never a production model)", "ETABS model (*.EDB)|*.EDB");
            if (model == null) throw new OperationCanceledException();
            if (!_ui.Confirm($"Run read-only extraction on\n{model}\n\nConfirm this is a disposable copy of the analysed model.")) throw new OperationCanceledException();
            var outDir = Path.Combine(Path.GetTempPath(), "ksd-extract-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"));
            Directory.CreateDirectory(outDir);
            var psi = new ProcessStartInfo(_tool, $"--fixture \"{model}\" --out \"{outDir}\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            using (var p = Process.Start(psi)!)
            {
                var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
                while (!p.HasExited)
                {
                    if (ct.IsCancellationRequested) { try { p.Kill(); } catch (InvalidOperationException) { } ct.ThrowIfCancellationRequested(); }
                    await Task.Delay(200).ConfigureAwait(true);
                }
                var snap = Directory.GetFiles(outDir, "B06-reactions-*.json").OrderBy(f => f).LastOrDefault();
                if (p.ExitCode != 0 || snap == null)
                    throw new InvalidOperationException($"Extraction did not PASS (exit {p.ExitCode}). Evidence in {outDir}.\n{await stderr.ConfigureAwait(true)}{await stdout.ConfigureAwait(true)}");
                return File.ReadAllText(snap);
            }
        }
    }
}
