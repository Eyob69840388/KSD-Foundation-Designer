using System;
using System.Linq;
using Xunit;

namespace Ksd.Persistence.Tests
{
    /// <summary>The persistence layer stays independent of ETABS/CSI and of any UI framework.</summary>
    public sealed class PersistenceDependencyTests
    {
        [Fact]
        public void Persistence_references_no_etabs_csi_or_ui_assemblies()
        {
            var refs = typeof(KsdStore).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "").ToArray();
            Assert.DoesNotContain(refs, n => n.StartsWith("ETABS", StringComparison.OrdinalIgnoreCase)
                || n.StartsWith("CSi", StringComparison.OrdinalIgnoreCase) || n.StartsWith("Ksd.Infrastructure", StringComparison.Ordinal)
                || n.Contains("Windows.Forms") || n.StartsWith("PresentationFramework", StringComparison.Ordinal));
            Assert.Contains(refs, n => n == "Microsoft.Data.Sqlite");
        }
    }
}
