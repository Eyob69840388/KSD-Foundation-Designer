using System;

namespace Ksd.Abstractions
{
    /// <summary>
    /// R1-T3g (PM log 2026-12-29 20:50, item 4; DR-15 observation O-1): the Batch 06 <c>--fixture</c> mode of the extraction tool attaches to a
    /// running ETABS. It is TEST-ONLY: refused unless the TEST-ONLY profile is active (<see cref="Variable"/> = "1", the same switch that
    /// enables the ETH-EC-2015-TEST-ONLY profile in the app), so that it cannot be pointed at an engineer's session by mistake.
    /// </summary>
    public static class FixtureModeGate
    {
        /// <summary>The TEST-ONLY switch (same value as the app's ProductionProfileProvider.AllowTestProfileVariable).</summary>
        public const string Variable = "KSD_ALLOW_TEST_PROFILE";

        public const string Refusal =
            "The --fixture mode is TEST-ONLY (Batch 06 test fixtures; it attaches to a running ETABS). It is refused because the TEST-ONLY profile " +
            "is not active. For a production import use --isolated-copy through the KSD plug-in. To run a fixture test on a disposable model, set " +
            Variable + "=1 for this process only.";

        /// <summary>Null when the mode is allowed; otherwise the refusal message.</summary>
        public static string? Check(Func<string, string?> environment) =>
            environment?.Invoke(Variable) == "1" ? null : Refusal;
    }
}
