using System;
using System.Linq;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>FD-04 T42 / FD-02 ARC-01: the pure engineering layers reference only the BCL and each other.</summary>
    public sealed class CoreDependencyTests
    {
        [Theory]
        [InlineData(typeof(Ksd.Domain.Units.Force))]
        [InlineData(typeof(Ksd.Engineering.Actions.LoadTransfer))]
        public void Pure_layers_reference_no_csi_ui_or_database_assemblies(Type t)
        {
            var refs = t.Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "").ToArray();
            Assert.All(refs, n => Assert.True(
                n == "netstandard" || n.StartsWith("System", StringComparison.Ordinal) || n.StartsWith("Ksd.Domain", StringComparison.Ordinal)
                || n == "mscorlib", $"Unexpected reference: {n}"));
        }
    }
}
