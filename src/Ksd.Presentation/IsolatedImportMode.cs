using System;
using System.Globalization;
using Ksd.Abstractions;
using Ksd.Application;

namespace Ksd.Presentation
{
    /// <summary>One answer of the mode dialog: the mode and how it was chosen (recorded in the import summary).</summary>
    public sealed class ModeChoice
    {
        public ModeChoice(ExtractionMode mode, string reason) { Mode = mode; Reason = reason; }
        public ExtractionMode Mode { get; }
        public string Reason { get; }
        public string ToolArgument => Mode == ExtractionMode.Sequential ? "sequential" : "parallel";
    }

    /// <summary>
    /// R1-CI4, AUD-R1-033 (PM log 2026-12-29 19:30): the engineer chooses the mode in a dialog. Parallel is the default. Below 2.5 GB free
    /// memory KSD recommends sequential; when the second instance cannot start, KSD offers sequential. KSD never closes the engineer's ETABS.
    /// </summary>
    public static class IsolatedImportMode
    {
        public const string CloseYourEtabs =
            "Sequential mode: save your model in ETABS and close ETABS now. KSD waits until your ETABS is closed (up to 10 minutes), then reads a "
            + "disposable copy of the saved model on its own. KSD never closes your ETABS. Reopen your model afterwards.";

        private static string Gb(double g) => g.ToString("0.00", CultureInfo.InvariantCulture) + " GB";

        public static string MemoryQuestion(double freeGb) =>
            $"Free memory is {Gb(freeGb)}, below 2.5 GB. KSD recommends the sequential mode: you save and close your ETABS, and KSD reads the copy "
            + "in one ETABS instance only.\n\nUse the sequential mode? (No = parallel: a second ETABS instance opens beside yours.)";

        public static string FallbackQuestion(string detail) =>
            "The second ETABS instance could not be started (licence refusal, start error or time-out):\n" + detail
            + "\n\nImport in the sequential mode instead? You save and close your ETABS, and KSD reads the copy alone.";

        /// <summary>The first choice, before any run.</summary>
        public static ModeChoice Initial(double? freeGb, Func<string, bool> confirm)
        {
            if (freeGb is double g && g < IsolatedCopyExtraction.MemoryWarningGb)
                return confirm(MemoryQuestion(g))
                    ? new ModeChoice(ExtractionMode.Sequential, $"sequential: recommended by KSD at {Gb(g)} free memory; chosen by the engineer")
                    : new ModeChoice(ExtractionMode.Parallel, $"parallel: chosen by the engineer although free memory was {Gb(g)}, below 2.5 GB");
            return new ModeChoice(ExtractionMode.Parallel, "parallel (default)");
        }

        /// <summary>After a parallel run in which the second instance failed: sequential if the engineer agrees, else null (nothing imported).</summary>
        public static ModeChoice? AfterStartFailure(string detail, Func<string, bool> confirm) =>
            confirm(FallbackQuestion(detail))
                ? new ModeChoice(ExtractionMode.Sequential, "sequential: the second ETABS instance could not start; chosen by the engineer")
                : null;
    }
}
