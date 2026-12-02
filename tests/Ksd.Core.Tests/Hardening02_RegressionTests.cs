using System;
using System.Linq;
using System.Reflection;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>Batch 02 final integration hardening (PM review of 479fa66): authoritative check definitions.</summary>
    public sealed class Hardening02_CheckDefinitionRegistryTests
    {
        private static readonly CodeProfile Seed = EthEc2015.Seed();

        [Fact]
        public void Definitions_registries_and_mandatory_sets_cannot_be_constructed_by_production_callers()
        {
            foreach (var t in new[] { typeof(CheckDefinition), typeof(CheckDefinitionRegistry), typeof(MandatoryCheckSet) })
                Assert.Empty(t.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        }

        [Fact]
        public void Controlled_registry_contains_only_fd05_sourced_mappings_and_no_mandatory_sets()
        {
            var reg = CheckDefinitionRegistry.Controlled;
            Assert.Equal(new[] { "RC04-ONE-WAY-SHEAR", "RC06-PUNCHING-FOOTING", "RC07-PUNCHING-FACE" },
                reg.Definitions.Select(d => d.CheckId).OrderBy(x => x));
            Assert.All(reg.Definitions, d => { Assert.NotEmpty(d.RequiredParameterIds); Assert.StartsWith("FD-05", d.MappingSource); });
            Assert.True(reg.TryGet("RC07-PUNCHING-FACE", out var face));
            Assert.Contains("P10", face.RequiredParameterIds);          // PD-1 dependency explicit
            Assert.Empty(reg.MandatorySets);                            // not yet defined: compliance NOT VERIFIED
            Assert.False(reg.TryGetMandatorySet("F01", out _));
        }

        [Fact]
        public void Unknown_check_id_is_blocked_never_final_pass()
        {
            var g = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, CheckResult.Evaluate("ANY-UNDEFINED", 1, 2), Seed);
            Assert.Equal(CheckStatus.Blocked, g.Status);
            Assert.False(g.DefinitionKnown);
            Assert.Equal(CheckStatus.Pass, g.Underlying.Status);
        }

        [Fact]
        public void Registry_gate_applies_definition_requirements()
        {
            var face = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, CheckResult.Evaluate("RC07-PUNCHING-FACE", 2, 4.488), Seed);
            Assert.Equal(CheckStatus.Blocked, face.Status);            // P10 pending decision
            Assert.Contains("P10", face.UnresolvedParameters);
            var shear = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, CheckResult.Evaluate("RC04-ONE-WAY-SHEAR", 201, 234.1), Seed);
            Assert.Equal(CheckStatus.NotVerified, shear.Status);       // provisional parameters
            Assert.True(shear.DefinitionKnown);
        }

        [Fact]
        public void Mandatory_set_cannot_reference_undefined_checks()
        {
            Assert.Throws<ArgumentException>(() => new CheckDefinitionRegistry("R", new[] { new CheckDefinition("A", "c", new[] { "P05" }) },
                new[] { new MandatoryCheckSet("S", new[] { "A", "B" }, "t") }));
            Assert.Throws<ArgumentException>(() => new MandatoryCheckSet("S", new string[0], "t"));
        }
    }
}
