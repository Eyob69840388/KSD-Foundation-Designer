// KSD-FD-AUDITOR, DR-12 preparation: T3a reference cases (AUD-R1-018). Not product code. NOT FOR CONSTRUCTION.
// Copied into a local clone of tests/Ksd.Core.Tests to run. Records, per case, the engine's RC12-SPACING s_max and U
// next to the auditor's frozen reference s_max,ref = min(2h, 250 mm) for principal bars crossing the column zone of an F01.
using System;
using System.Globalization;
using System.Linq;
using Ksd.Engineering.Concrete;
using Ksd.Domain.Units;
using Xunit;
using Xunit.Abstractions;

namespace Ksd.Core.Tests
{
    public sealed class AuditorT3aSpacingProbe
    {
        private readonly ITestOutputHelper _o;
        public AuditorT3aSpacingProbe(ITestOutputHelper o) { _o = o; }

        // (h mm, phi mm, s mm). Pairs straddle s_max,ref: at it (U = 1.000, PASS) and just above (FAIL).
        public static readonly (double h, double phi, double s)[] Cases =
        {
            (100, 10, 200), (100, 10, 210),          // 2h governs: s_max,ref 200
            (120, 10, 240), (120, 10, 245),          // 2h governs: 240
            (125, 10, 250), (125, 10, 255),          // 2h = 250: both limbs equal
            (130, 10, 250), (130, 10, 260),          // cap governs from here on: 250
            (300, 16, 250), (300, 16, 251), (300, 16, 300), (300, 16, 400), (300, 16, 401),
            (500, 16, 200), (500, 16, 250), (500, 16, 260), (500, 16, 350),
            (1500, 20, 250), (1500, 20, 275),
        };

        public static double RefSmax(double h) => Math.Min(2 * h, 250);

        [Fact]
        public void Record_engine_against_reference()
        {
            var inv = CultureInfo.InvariantCulture;
            _o.WriteLine("h;phi;s;engine_smax;engine_U_spacing;engine_status;ref_smax;ref_U;ref_verdict");
            foreach (var (h, phi, s) in Cases)
            {
                double cover = h < 200 ? 30 : 50;
                var lay = B5.Lay(h, cover, phi, s);
                var set = Detailing.Spacing(lay, B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", B7.Profile);
                var rec = set.Details.First();
                double smax = rec.Trace.First(t => t.Symbol == "s_max").Value;
                double rs = RefSmax(h);
                _o.WriteLine(string.Join(";", h.ToString(inv), phi.ToString(inv), s.ToString(inv), smax.ToString(inv), (s / smax).ToString("0.000", inv),
                    set.Governing.Result.Status, rs.ToString(inv), (s / rs).ToString("0.000", inv), s <= rs + 1e-9 ? "PASS" : "FAIL"));
            }
        }
    }
}
