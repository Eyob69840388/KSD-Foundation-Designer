using System;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Presentation.Model;
using Xunit;
using static Ksd.Presentation.Tests.R1T3b_CarryOverTests;

namespace Ksd.Presentation.Tests
{
    /// <summary>R1-CI4: the isolated-copy run is shown in the import summary and kept with the import provenance; the plug-in passes the live selection file.</summary>
    public sealed class CI4_IsolatedImportTests
    {
        private static string IsolatedSnapshot()
        {
            var s = SnapshotReader.Parse(Snapshot());
            s.IsolatedRun = new IsolatedRunRecord
            {
                RunId = "20261229T160000Z-abcd1234", OriginalModelPath = @"D:\Jobs\B06-F01.EDB", FileCount = 21, FolderBytes = 451029, CopyMs = 25, OpenMs = 14350,
                ExtractMs = 350, CloseMs = 900, TotalMs = 15800, FreeMemoryGbBefore = 1.1, FreeMemoryGbAfter = 1.05, MemoryWarning = true, LiveProcessId = 10196,
                CopyProcessId = 11000, SelectedPoints = new[] { "1", "2" }, CopyClosedWithoutSaving = true, TempFolderDeleted = true, OriginalUnchanged = true,
                Warnings = new[] { "Free memory is 1.10 GB, below 2.5 GB." },
                Mode = ExtractionMode.Sequential, ModeChoice = "sequential: recommended by KSD at 1.10 GB free memory; chosen by the engineer",
                OriginalEdbSha256 = "ab12", CopyForcedEnd = false,
            };
            // R1-T3j: an isolated-copy snapshot carries the linearity of each combination (without it, its combinations are not importable)
            foreach (var c in s.Combinations) { c.LinearOnly = true; c.LinearityNote = "linear cases: Dead, Live"; }
            return ReactionSnapshotJson.Serialize(s);
        }

        [Fact]
        public void The_import_summary_shows_the_isolated_run_and_the_provenance_keeps_it()
        {
            var json = IsolatedSnapshot();
            var back = SnapshotReader.Parse(json);
            Assert.Equal(json, ReactionSnapshotJson.Serialize(back));                       // round trip, byte for byte
            Assert.Equal(451029, back.IsolatedRun!.FolderBytes); Assert.Equal(new[] { "1", "2" }, back.IsolatedRun.SelectedPoints);
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            var o = Import(ws, json);
            Assert.Contains(o.Extraction, l => l.StartsWith("Reactions read from a disposable copy (run 20261229T160000Z-abcd1234); the live ETABS session was only read."));
            Assert.Contains(o.Extraction, l => l == "Copy: 21 files, 451,029 bytes, 25 ms. ETABS open: 14350 ms. Extraction: 350 ms. Close: 900 ms. Total: 15800 ms.");
            Assert.Contains(o.Extraction, l => l == "Warning: Free memory is 1.10 GB, below 2.5 GB.");
            // AUD-R1-033 and frozen M2: the engineer's mode choice and the original .EDB hash are in the summary
            Assert.Contains(o.Extraction, l => l == @"Mode: sequential (sequential: recommended by KSD at 1.10 GB free memory; chosen by the engineer). Original model: D:\Jobs\B06-F01.EDB, .EDB SHA-256 ab12.");
            Assert.Equal(ExtractionMode.Sequential, back.IsolatedRun.Mode);
            Assert.Equal(o.Extraction, ws.Document.Imports.Last().Extraction);
            var doc = ProjectJson.Deserialize(ProjectJson.Serialize(ws.Document));
            Assert.Equal(o.Extraction, doc.Imports.Last().Extraction);
        }

        [Fact]
        public void Other_snapshots_have_no_extraction_lines_and_write_nothing_new()
        {
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            var o = Import(ws, Snapshot());
            Assert.Empty(o.Extraction);
            Assert.Null(ws.Document.Imports.Last().Extraction);
            Assert.DoesNotContain("\"Extraction\"", ProjectJson.Serialize(ws.Document));
            Assert.DoesNotContain("isolatedCopy", Snapshot());
        }

        [Fact]
        public void The_plugin_passes_the_live_selection_file_to_the_shell()
        {
            var a = PluginLaunch.BuildShellArguments(@"D:\Jobs\B06-F01.EDB", @"C:\Temp\KSD\live-1.txt");
            Assert.Equal("--etabs-model \"D:\\Jobs\\B06-F01.EDB\" --etabs-live \"C:\\Temp\\KSD\\live-1.txt\"", a);
            var p = PluginLaunch.ParseShellArguments(new[] { "--etabs-model", @"D:\Jobs\B06-F01.EDB", "--etabs-live", @"C:\Temp\KSD\live-1.txt" });
            Assert.Equal(@"D:\Jobs\B06-F01.EDB", p.EtabsModelPath); Assert.Equal(@"C:\Temp\KSD\live-1.txt", p.LiveSelectionPath); Assert.Null(p.ProjectPath);
            Assert.Null(PluginLaunch.ParseShellArguments(new[] { "--etabs-model", @"D:\m.EDB" }).LiveSelectionPath);
            Assert.Throws<ArgumentException>(() => PluginLaunch.BuildShellArguments(@"D:\m.EDB", "C:\\a\"b.txt"));
        }
    }
}
