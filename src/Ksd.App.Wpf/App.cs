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
            var sa = PluginLaunch.ParseShellArguments(args);
            var vm = new MainViewModel(new ProductionProfileProvider(Environment.GetEnvironmentVariable(ProductionProfileProvider.AllowTestProfileVariable) == "1"), ui, ExtractToolSource.FromEnvironment(ui, sa.LiveSelectionPath));
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            vm.UiContext = SynchronizationContext.Current;
            var w = new MainWindow(vm);
            // Batch 11A: an ETABS model path from the plug-in is announced, never opened as a project or read here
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
    /// Live snapshot source, R1-CI4 option C: runs the extraction tool (<c>Ksd.Etabs.Extract.exe --isolated-copy</c>) with the live selection the
    /// ETABS plug-in wrote. The tool copies the saved model, opens the copy in a separate ETABS instance, reads the reactions, closes it without
    /// saving and deletes it; the engineer's ETABS session is never changed. The UI process never loads CSI assemblies.
    /// Enabled only when KSD_EXTRACT_TOOL points to the tool executable.
    /// </summary>
    public sealed class ExtractToolSource : ISnapshotSource
    {
        private readonly string _tool; private readonly IUserInteraction _ui; private readonly string? _live;
        private ExtractToolSource(string tool, IUserInteraction ui, string? live) { _tool = tool; _ui = ui; _live = live; }
        public string Description => "Ksd.Etabs.Extract (isolated copy of the saved model; the live session is only read): " + _tool;

        public static ISnapshotSource? FromEnvironment(IUserInteraction ui, string? liveSelectionPath)
        {
            var p = Environment.GetEnvironmentVariable("KSD_EXTRACT_TOOL");
            return !string.IsNullOrEmpty(p) && File.Exists(p) ? new ExtractToolSource(p!, ui, liveSelectionPath) : null;
        }

        public async Task<string> ExtractAsync(CancellationToken ct)
        {
            if (_live == null || !File.Exists(_live))
                throw new InvalidOperationException("No live selection. In ETABS: analyse and save the model, select the support points, then start KSD from the plug-in and import again.");
            // AUD-R1-033 (PM log 19:30): the engineer chooses the mode; KSD recommends sequential below 2.5 GB and offers it if the second instance fails
            var choice = IsolatedImportMode.Initial(new Ksd.Infrastructure.Local.SystemMemoryProbe().FreePhysicalGb(), _ui.Confirm);
            while (true)
            {
                if (choice.Mode == Ksd.Abstractions.ExtractionMode.Sequential) _ui.Inform(IsolatedImportMode.CloseYourEtabs);
                var (exit, outDir, text) = await RunTool(choice).ConfigureAwait(true);
                ct.ThrowIfCancellationRequested();
                var snap = Directory.GetFiles(outDir, "isolated-reactions-*.json").OrderBy(f => f).LastOrDefault();
                if (exit == 0 && snap != null) return File.ReadAllText(snap);
                if (exit == 5 && choice.Mode == Ksd.Abstractions.ExtractionMode.Parallel)
                {
                    var next = IsolatedImportMode.AfterStartFailure(text, _ui.Confirm);
                    if (next != null) { choice = next; continue; }
                }
                throw new InvalidOperationException($"Extraction BLOCKED (exit {exit}{(exit == 4 ? ", SOURCE CHANGED" : "")}). Evidence in {outDir}.\n{text}");
            }
        }

        /// <summary>Runs the tool once. It is never killed: it must close the copy without saving and delete it; a cancel takes effect when it ends.</summary>
        private async Task<(int Exit, string OutDir, string Text)> RunTool(ModeChoice choice)
        {
            var outDir = Path.Combine(Path.GetTempPath(), "KSD", "extract-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"));
            Directory.CreateDirectory(outDir);
            if (choice.Reason.IndexOf('"') >= 0) throw new InvalidOperationException("Mode reason contains a quote character.");
            var psi = new ProcessStartInfo(_tool, $"--isolated-copy --live \"{_live}\" --out \"{outDir}\" --mode {choice.ToolArgument} --mode-reason \"{choice.Reason}\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            // R1-T3i (DR-19 O-7): the TEST-ONLY switch is for the app only; the extractor never inherits it, so its --fixture gate stays closed
            psi.EnvironmentVariables.Remove(Ksd.Abstractions.FixtureModeGate.Variable);
            using (var p = Process.Start(psi)!)
            {
                var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
                while (!p.HasExited) await Task.Delay(200).ConfigureAwait(true);
                return (p.ExitCode, outDir, await stderr.ConfigureAwait(true) + await stdout.ConfigureAwait(true));
            }
        }
    }
}
