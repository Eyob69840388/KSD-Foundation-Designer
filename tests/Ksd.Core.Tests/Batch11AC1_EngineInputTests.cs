using System;
using Ksd.Domain.Checks;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>Batch 11A-C1 F-4 (PM item 4): the ENGINE blocks non-positive or non-finite geotechnical resistances, independently of any UI validation.</summary>
    public class B11AC1_EngineInputTests
    {
        public static readonly object[][] Bad = { new object[] { -100.0 }, new object[] { -0.001 }, new object[] { 0.0 }, new object[] { double.NaN }, new object[] { double.PositiveInfinity } };

        [Theory, MemberData(nameof(Bad))]
        public void Allowable_bearing_pressure_must_be_positive_and_finite(double qa)
        {
            var l = FoundationLoadAccounting.Evaluate(B4.E04());
            var r = B4.Run(new GeotechnicalInput { AllowablePressureKPa = qa }, (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing;
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("finite and positive", r.Result.Reason);
            Assert.NotEqual(CheckStatus.Blocked, B4.Run(new GeotechnicalInput { AllowablePressureKPa = 1000 }, (l, DesignSituation.SLS))[GeotechnicalChecks.BearingSls]!.Governing.Result.Status);   // control
        }

        [Theory, MemberData(nameof(Bad))]
        public void Uls_design_bearing_resistance_and_interface_friction_must_be_positive_and_finite(double v)
        {
            var l = FoundationLoadAccounting.Evaluate(B4.E04(lc: "ULS-1"));
            var set = B4.Run(new GeotechnicalInput { UlsDesignBearingResistanceKPa = v, DesignInterfaceFrictionTanDelta = v }, (l, DesignSituation.ULS));
            foreach (var id in new[] { GeotechnicalChecks.BearingUls, GeotechnicalChecks.Sliding })
            {
                var g = set[id]!.Governing;
                Assert.Equal(CheckStatus.Blocked, g.Result.Status);
                Assert.Contains("finite and positive", g.Result.Reason);
            }
        }
    }
}
