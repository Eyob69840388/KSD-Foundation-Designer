// Batch 11A native ETABS plug-in launcher; R1-CI4 adds the read-only live selection (option C). NOT VERIFIED: the plug-in contract shape (cPluginContract, cPluginCallback,
// class name cPlugin, Main/Info signatures, Finish semantics) follows CSI's published plug-in documentation as recalled,
// has been compiled only against the compile-shape stub, and has never been loaded by ETABS. Each CSI touch point is tagged.
#if KSD_ETABS_API
using System;
using System.Diagnostics;
using System.IO;
using ETABSv1;
using Ksd.Abstractions;
using Ksd.Presentation;

namespace KsdEtabsPlugin
{
    /// <summary>
    /// Thin launcher. R1-CI4 (option C): reads, read-only, the live model's file path, lock state, present units, case run status and the
    /// selected points with their coordinates, writes them to a live selection file and starts the KSD shell in a separate process.
    /// It makes NO Set* call and touches no results, output or display selection of the live session (audited). No reference to the model
    /// is kept. The reactions are read later from a disposable copy in a separate ETABS instance.
    /// </summary>
    public class cPlugin : cPluginContract   // [UNVERIFIED-API] class name and contract
    {
        public int Info(ref string Text)   // [UNVERIFIED-API]
        {
            Text = "KSD Foundation Designer launcher (read-only). Reads the selected points and starts the KSD shell; never modifies the model. NOT VERIFIED build.";
            return 0;
        }

        public void Main(ref cSapModel SapModel, ref cPluginCallback ISapPlugin)   // [UNVERIFIED-API]
        {
            int code = 0;
            try
            {
                string model = SapModel.GetModelFilename(true);   // [UNVERIFIED-API] read-only
                string dir = Path.GetDirectoryName(typeof(cPlugin).Assembly.Location) ?? "";
                var shell = PluginLaunch.ResolveShell(dir, Environment.GetEnvironmentVariable, File.Exists,
                    f => { using (var r = new StreamReader(f)) return r.ReadLine(); }, out var reason);
                if (shell == null) { code = 1; Report(reason ?? "KSD shell not found."); return; }
                string liveFile = WriteLiveSelection(SapModel);
                Process.Start(new ProcessStartInfo(shell, PluginLaunch.BuildShellArguments(model, liveFile)) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(shell) ?? "" });
            }
            catch (Exception ex)
            {
                code = 1;
                Report("KSD plug-in launch failed: " + ex.Message);
            }
            finally
            {
                ISapPlugin.Finish(code);   // [UNVERIFIED-API] must always be called, or ETABS waits for the plug-in
            }
        }

        /// <summary>R1-CI4: the live session is read only through <see cref="LiveModelReads"/> (criterion G2.1); failures go into the file.</summary>
        private static string WriteLiveSelection(cSapModel SapModel)
        {
            int pid;
            using (var me = Process.GetCurrentProcess()) pid = me.Id;   // the plug-in runs inside the live ETABS process
            var live = LiveSessionReader.Read(new LiveModelReads(SapModel), pid, DateTime.UtcNow);
            var folder = Path.Combine(Path.GetTempPath(), "KSD");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "live-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".txt");
            File.WriteAllText(file, LiveSelectionFile.Write(live));
            return file;
        }

        private static void Report(string message) =>
            System.Windows.Forms.MessageBox.Show(message, "KSD Foundation Designer", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
    }

    /// <summary>
    /// R1-CI4, criterion G1/G2.1: the read-only wrapper of the LIVE model object; these six reads are the only calls KSD makes on the engineer's
    /// session; the static audit pins them. No Set*, Results, File, View or application call is possible through it.
    /// </summary>
    internal sealed class LiveModelReads : ILiveModelReads
    {
        private readonly cSapModel SapModel;
        public LiveModelReads(cSapModel model) { SapModel = model; }
        public string GetModelFilename() => SapModel.GetModelFilename(true);                                  // [UNVERIFIED-API] read-only
        public bool GetModelIsLocked() => SapModel.GetModelIsLocked();                                       // [UNVERIFIED-API] read-only
        public string GetPresentUnits() => SapModel.GetPresentUnits().ToString();                           // [UNVERIFIED-API] read-only
        public int GetCaseStatus(ref int n, ref string[] names, ref int[] status) => SapModel.Analyze.GetCaseStatus(ref n, ref names, ref status);   // [UNVERIFIED-API] read-only
        public int GetSelected(ref int n, ref int[] types, ref string[] names) => SapModel.SelectObj.GetSelected(ref n, ref types, ref names);       // [UNVERIFIED-API] read-only
        public int GetCoordCartesian(string name, ref double x, ref double y, ref double z) => SapModel.PointObj.GetCoordCartesian(name, ref x, ref y, ref z, "Global");   // [UNVERIFIED-API] read-only
    }
}
#endif
