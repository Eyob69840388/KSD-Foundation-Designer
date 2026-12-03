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
            // Batch 04 extension (CDR-0.2): FD-05 RC02/RC03/GT01/GT02/AC01 via ADV-01 ALG-C11–C14, C20.
            // Batch 07 (CDR-0.3): RC09–RC13 and GT03 registered per owner decision B12 (not activated: parameters pending verification).
            Assert.Equal(new[] { "AC01-EQU-OVERTURNING", "AC01-UPL-UPLIFT", "GT01-BEARING-SEISMIC", "GT01-BEARING-SLS", "GT01-BEARING-ULS", "GT02-SLIDING", "GT03-SETTLEMENT",
                                 "RC02-COVER", "RC03-FLEXURE", "RC04-ONE-WAY-SHEAR", "RC06-PUNCHING-FOOTING", "RC07-PUNCHING-FACE",
                                 "RC09-INTERFACE-SHEAR", "RC10-LOCAL-BEARING", "RC11-CRACK-WIDTH", "RC12-ANCHORAGE", "RC12-SPACING", "RC13-REINF-LIMITS" },
                reg.Definitions.Select(d => d.CheckId).OrderBy(x => x, StringComparer.Ordinal));
            // Only the screening-basis allowable/EQU/UPL checks carry no code parameter (engineer inputs; never a final PASS).
            var screeningOnly = new[] { "AC01-EQU-OVERTURNING", "AC01-UPL-UPLIFT", "GT01-BEARING-SEISMIC", "GT01-BEARING-SLS", "GT03-SETTLEMENT" };
            Assert.All(reg.Definitions, d =>
            {
                if (!screeningOnly.Contains(d.CheckId)) Assert.NotEmpty(d.RequiredParameterIds);
                Assert.StartsWith("FD-05", d.MappingSource);
            });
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
