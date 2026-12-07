using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// Batch 11A-C1 F-1: closing a project, or a failed open, must release the project file. On Windows a leaked SQLite handle made
    /// File.Delete fail ("being used by another process"); on Linux the same leak is visible as an open descriptor in /proc/self/fd.
    /// </summary>
    public class B11AC1_FileLockTests
    {
        private static string Tmp() => Path.Combine(Path.GetTempPath(), "ksd-c1-" + Guid.NewGuid().ToString("N") + ".ksdproj");

        /// <summary>True when this process still holds the file open (Linux: /proc/self/fd; Windows: an exclusive open fails).</summary>
        internal static bool HeldOpen(string path)
        {
            var full = Path.GetFullPath(path);
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && Directory.Exists("/proc/self/fd"))
                return Directory.GetFiles("/proc/self/fd").Any(fd =>
                {
                    try { var t = new FileInfo(fd).LinkTarget; return t != null && (t == full || t.StartsWith(full + "-", StringComparison.Ordinal)); }
                    catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
                });
            try { using (new FileStream(full, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false; }
            catch (IOException) { return true; }
        }

        [Fact]
        public void Disposing_a_created_or_opened_project_releases_the_file()
        {
            var p = Tmp();
            try
            {
                var repo = ProjectRepository.Create(p, new ProjectDocument());
                Assert.True(HeldOpen(p));          // the detector itself works while open
                repo.Dispose();
                Assert.False(HeldOpen(p));
                var again = ProjectRepository.Open(p, out _);
                again.Dispose();
                Assert.False(HeldOpen(p));
                File.Delete(p);                     // the Windows symptom
                Assert.False(File.Exists(p));
            }
            finally { if (File.Exists(p)) File.Delete(p); }
        }

        [Fact]
        public void A_failed_open_releases_the_file()
        {
            var p = Tmp();
            try
            {
                File.WriteAllText(p, "this is not a KSD project database");
                Assert.ThrowsAny<Exception>(() => ProjectRepository.Open(p, out _));
                Assert.False(HeldOpen(p));
                File.Delete(p);
            }
            finally { if (File.Exists(p)) File.Delete(p); }
        }

        [Fact]
        public void Project_connections_are_not_pooled()
        {
            Assert.Contains("Pooling=False", ProjectRepository.ConnectionString("x.ksdproj"), StringComparison.OrdinalIgnoreCase);
        }
    }
}

namespace Ksd.Presentation.Tests
{
    /// <summary>Batch 11A-C1 F-4: explicit rejection of non-positive soil and material values.</summary>
    public class B11AC1_ValidationTests
    {
        [Theory]
        [InlineData("Allowable bearing pressure (SLS)")]
        [InlineData("ULS design bearing resistance q_Rd")]
        [InlineData("Concrete f_ck")]
        public void Negative_or_zero_values_are_rejected_with_a_message_and_the_document_is_unchanged(string label)
        {
            var ws = T.Ws(T.F01("F1", 1500));
            var vm = new ProjectSetupViewModel(ws);
            var f = vm.Fields.Single(x => x.Label == label);
            var before = f.Value;
            foreach (var bad in new[] { "-100", "0" })
            {
                f.Value = bad;
                Assert.NotNull(f.Error);
                Assert.Contains("must be greater than zero", f.Error);
                Assert.Equal(before, f.Value);
            }
            f.Value = "180";
            Assert.Null(f.Error);
            Assert.Equal("180", f.Value);
        }

        [Fact]
        public void An_invalid_stored_value_is_reported_as_invalid_not_as_missing()
        {
            var ws = T.Ws(T.F01("F1", 1500));
            ws.Edit(d => d.Settings.Geotechnical.AllowablePressureKPa = -100);   // e.g. an older project file
            var missing = ws.MissingInputs(ws.Document.Get("F1"));
            Assert.Contains(missing, m => m.Contains("Allowable bearing pressure is invalid") && m.Contains("-100"));
            Assert.DoesNotContain(missing, m => m == "Allowable bearing pressure not entered.");
        }
    }

    /// <summary>Batch 11A-C1 O-1: overlaps involving footings that are not designed yet are reported.</summary>
    public class B11AC1_OverlapTests
    {
        [Fact]
        public void Undesigned_footing_inside_a_designed_outline_is_reported_as_overlap()
        {
            // acceptance case: F3 moved inside F1's outline while F3 had no design
            var ws = T.Ws(T.F01("F1", 1500, 0, 0), T.F01("F2", 1500, 10, 0), T.F01("F3", 1500, 0.8, 0));
            ws.Evaluate("F1", 2700, 2700, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var plan = new PlanViewModel(ws);
            var ov = plan.Issues.Single(i => i.Kind == "Overlap");
            Assert.Contains("F1", ov.Footings); Assert.Contains("F3", ov.Footings);
            Assert.Contains("not designed", ov.Message);
            Assert.True(plan.Shapes.Single(s => s.Ref == "F3" && s.Kind == "footing").HasIssue);
            Assert.False(plan.Shapes.Single(s => s.Ref == "F2" && s.Kind == "footing").HasIssue);
        }

        [Fact]
        public void Two_undesigned_footings_overlap_only_when_their_minimum_outlines_overlap()
        {
            // column 0.4 m + 2 x 100 mm projection = 0.6 m minimum outline
            var close = T.Ws(T.F01("A", 1500, 0, 0), T.F01("B", 1500, 0.5, 0));
            Assert.Contains(new PlanViewModel(close).Issues, i => i.Kind == "Overlap");
            var apart = T.Ws(T.F01("A", 1500, 0, 0), T.F01("B", 1500, 0.7, 0));
            Assert.DoesNotContain(new PlanViewModel(apart).Issues, i => i.Kind == "Overlap");
            // no projection/constructibility issues are invented for an undesigned footing
            Assert.DoesNotContain(new PlanViewModel(apart).Issues, i => i.Kind == "ProjectionBelowMinimum" || i.Kind == "NotConstructible");
        }

        [Fact]
        public void Drawn_outline_of_an_undesigned_footing_is_the_checked_minimum_outline()
        {
            var ws = T.Ws(T.F01("A", 1500, 0, 0));
            var a = new PlanViewModel(ws).Shapes.Single(s => s.Ref == "A" && s.Kind == "footing");
            Assert.Equal(0.3, a.Points.Max(p => p.X), 9);
        }
    }
}
