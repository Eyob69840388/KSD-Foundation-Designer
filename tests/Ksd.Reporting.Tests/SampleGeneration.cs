using System;
using System.IO;
using System.Linq;
using Ksd.Reporting.Documents;
using Xunit;

namespace Ksd.Reporting.Tests
{
    /// <summary>Writes the sample reports. Into KSD_REPORT_SAMPLES when set (used to publish outputs/samples/batch-10), otherwise a temp folder.</summary>
    public sealed class B10_SampleGeneration
    {
        [Fact]
        public void Generate_sample_reports_in_every_format()
        {
            var dir = Environment.GetEnvironmentVariable("KSD_REPORT_SAMPLES") ?? Path.Combine(Path.GetTempPath(), "ksd-b10-samples-" + Guid.NewGuid().ToString("N"));
            lock (Samples.Gate)
            {
                var t = Samples.Test; var b = Samples.Builder(t);
                var files = ReportExporter.Export(b.Footing(t.Rev("F1")), dir, "B10-footing-F1-group-member").ToList();
                files.AddRange(ReportExporter.Export(b.Footing(t.Rev("F4")), dir, "B10-footing-F4-eccentric"));
                files.AddRange(ReportExporter.Export(b.Footing(t.Rev("F5")), dir, "B10-footing-F5-60-combinations"));
                files.AddRange(ReportExporter.Export(b.Group(t.GroupId), dir, "B10-group-" + t.GroupId));
                files.AddRange(ReportExporter.Export(b.ProjectSummary(), dir, "B10-project-summary"));
                files.AddRange(ReportExporter.Export(b.QuantitySchedule(), dir, "B10-quantity-schedule"));
                var p = Samples.Prod; var pb = Samples.Builder(p);
                files.AddRange(ReportExporter.Export(pb.Footing(p.Rev("P1")), dir, "B10-footing-P1-production-profile"));
                Assert.All(files, f => Assert.True(new FileInfo(f).Length > 0, f));
            }
        }
    }
}
