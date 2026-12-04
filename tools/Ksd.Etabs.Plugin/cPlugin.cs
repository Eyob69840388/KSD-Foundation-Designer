// Batch 11A native ETABS plug-in launcher. NOT VERIFIED: the plug-in contract shape (cPluginContract, cPluginCallback,
// class name cPlugin, Main/Info signatures, Finish semantics) follows CSI's published plug-in documentation as recalled,
// has been compiled only against the compile-shape stub, and has never been loaded by ETABS. Each CSI touch point is tagged.
#if KSD_ETABS_API
using System;
using System.Diagnostics;
using System.IO;
using ETABSv1;
using Ksd.Presentation;

namespace KsdEtabsPlugin
{
    /// <summary>
    /// Thin launcher: reads the open model's file path (read-only) and starts the KSD shell in a separate process.
    /// No model data is read here and no reference to the model is kept; extraction stays in the isolated read-only tool.
    /// </summary>
    public class cPlugin : cPluginContract   // [UNVERIFIED-API] class name and contract
    {
        public int Info(ref string Text)   // [UNVERIFIED-API]
        {
            Text = "KSD Foundation Designer launcher (read-only). Starts the KSD shell; does not read or modify the model. NOT VERIFIED build.";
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
                Process.Start(new ProcessStartInfo(shell, PluginLaunch.BuildShellArguments(model)) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(shell) ?? "" });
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

        private static void Report(string message) =>
            System.Windows.Forms.MessageBox.Show(message, "KSD Foundation Designer", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
    }
}
#endif
