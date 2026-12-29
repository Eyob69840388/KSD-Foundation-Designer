using System.Collections.Generic;
using Ksd.Abstractions;
using Ksd.Presentation;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>R1-CI4, AUD-R1-033 (PM log 2026-12-29 19:30): the engineer chooses the mode in a dialog; the choice is recorded.</summary>
    public sealed class CI4_ModeChoiceTests
    {
        [Fact]
        public void Enough_memory_starts_parallel_without_asking()
        {
            var asked = new List<string>();
            var c = IsolatedImportMode.Initial(3.0, q => { asked.Add(q); return true; });
            Assert.Equal(ExtractionMode.Parallel, c.Mode);
            Assert.Equal("parallel (default)", c.Reason);
            Assert.Empty(asked);
            Assert.Equal(ExtractionMode.Parallel, IsolatedImportMode.Initial(2.5, q => true).Mode);   // 2.50 does not warn (frozen M1)
            Assert.Equal(ExtractionMode.Parallel, IsolatedImportMode.Initial(null, q => true).Mode);  // unknown memory: default
        }

        [Fact]
        public void Below_2_5_GB_KSD_recommends_sequential_and_the_engineer_decides()
        {
            string? q = null;
            var yes = IsolatedImportMode.Initial(2.49, x => { q = x; return true; });
            Assert.Contains("2.49 GB, below 2.5 GB", q);
            Assert.Contains("recommends the sequential mode", q);
            Assert.Equal(ExtractionMode.Sequential, yes.Mode);
            Assert.Equal("sequential", yes.ToolArgument);
            Assert.Contains("recommended by KSD at 2.49 GB", yes.Reason);
            var no = IsolatedImportMode.Initial(1.2, x => false);
            Assert.Equal(ExtractionMode.Parallel, no.Mode);
            Assert.Contains("chosen by the engineer although free memory was 1.20 GB", no.Reason);
        }

        [Fact]
        public void A_failed_second_instance_offers_sequential_and_a_refusal_imports_nothing()
        {
            string? q = null;
            var c = IsolatedImportMode.AfterStartFailure("licence refused", x => { q = x; return true; });
            Assert.Contains("licence refused", q);
            Assert.Equal(ExtractionMode.Sequential, c!.Mode);
            Assert.Contains("could not start", c.Reason);
            Assert.Null(IsolatedImportMode.AfterStartFailure("time-out", x => false));
            Assert.Contains("KSD never closes your ETABS", IsolatedImportMode.CloseYourEtabs);
            Assert.DoesNotContain("\"", c.Reason);   // passed to the tool as one quoted argument
        }
    }
}
