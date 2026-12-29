using Ksd.Abstractions;
using Ksd.Presentation;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>R1-T3g: the tool's --fixture gate uses the same switch as the app's TEST-ONLY profile.</summary>
    public sealed class T3g_FixtureGateSwitchTests
    {
        [Fact]
        public void The_fixture_gate_and_the_test_only_profile_share_one_switch() =>
            Assert.Equal(ProductionProfileProvider.AllowTestProfileVariable, FixtureModeGate.Variable);
    }
}
