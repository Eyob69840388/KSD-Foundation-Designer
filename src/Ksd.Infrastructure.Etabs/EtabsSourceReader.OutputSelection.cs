using Ksd.Abstractions;

namespace Ksd.Infrastructure.Etabs
{
    /// <summary>
    /// R1-CI4 (option C, PM log 2026-12-29 19:10, item 2): DISABLED. The EV-04C-I02 controlled transaction and the EV-04C-R02 diagnostic
    /// changed the output selection of an ATTACHED ETABS session; R02 showed that such a change also enters the display selection and cannot
    /// be undone (D2 to D4). An attached session therefore never receives a Set* call from KSD: this reader refuses every grant and holds no
    /// CSI code here. Reactions with a changed output selection come only from a disposable copy in a separate instance
    /// (<see cref="EtabsIsolatedCopyLauncher"/>). The diagnostic tooling stays on <c>research/ev-04c-r02</c>.
    /// </summary>
    public sealed partial class EtabsSourceReader : IOutputSelectionCapable
    {
        public const string Disabled =
            "Disabled by R1-CI4 (option C): KSD never changes the output or display selection of an attached ETABS session. Use the isolated-copy import.";

        public IOutputSelectionPort? GrantOutputSelection(OutputSelectionAuthorization authorization, out string? refusal)
        {
            refusal = Disabled;
            return null;
        }
    }
}
