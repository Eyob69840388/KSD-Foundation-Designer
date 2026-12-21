// KSD-FD-AUDITOR, DR-12 preparation: T3a reference cases (AUD-R1-018). Not product code. NOT FOR CONSTRUCTION.
// Copied into a local clone of tests/Ksd.Core.Tests to run. Records, per case, the engine's RC12-SPACING s_max and U
// next to the auditor's frozen reference s_max,ref = min(2h, 250 mm) for principal bars crossing the column zone of an F01.
using System;
using System.Globalization;
using System.Linq;
using Ksd.Engineering.Concrete;
using Ksd.Domain.Units;
using Ksd.Domain.Checks;
using Xunit;
using Xunit.Abstractions;

namespace Ksd.Core.Tests
{
    public sealed class AuditorT3aSpacingProbeAfter
    {
        private readonly ITestOutputHelper _o;
        public AuditorT3aSpacingProbeAfter(ITestOutputHelper o) { _o = o; }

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
            int bad = 0; _o.WriteLine("h;phi;s;record;engine_smax_col;engine_U;engine_status;ref_smax;ref_U;ref_verdict;agreement");
            foreach (var (h, phi, s) in Cases)
            {
                double cover = h < 200 ? 30 : 50;
                var lay = B5.Lay(h, cover, phi, s);
                var set = Detailing.Spacing(lay, B5.L3, B5.L3, new DetailingInput { AggregateSizeMm = 20 }, "L", P, B3.Col(0.4));
                double rs = RefSmax(h); bool refPass = s <= rs + 1e-9;
                var zone = set.Details.Where(d => d.Location.Contains("column zone")).ToList();
                Assert.Equal(2, zone.Count);
                foreach (var z in zone)
                {
                    double smaxCol = z.Trace.First(t => t.Symbol == "s_max,col").Value, u = z.Trace.First(t => t.Symbol == "U").Value;
                    bool ok = Math.Abs(smaxCol - rs) < 1e-9 && Math.Abs(u - s / rs) < 1e-9 && (z.Result.Status == CheckStatus.Pass) == refPass;
                    if (!ok) bad++;
                    _o.WriteLine(string.Join(";", h.ToString(inv), phi.ToString(inv), s.ToString(inv), z.Location.Substring(0, 22), smaxCol.ToString(inv), u.ToString("0.000", inv), z.Result.Status,
                        rs.ToString(inv), (s / rs).ToString("0.000", inv), refPass ? "PASS" : "FAIL", ok ? "AGREE" : "DISAGREE"));
                }
                // the general records are unchanged: s_max = min(3h, 400)
                foreach (var g in set.Details.Where(d => !d.Location.Contains("column zone")))
                    if (Math.Abs(g.Trace.First(t => t.Symbol == "s_max").Value - Math.Min(3 * h, 400)) > 1e-9) { bad++; _o.WriteLine($"general s_max changed at h={h}"); }
            }
            _o.WriteLine($"disagreements: {bad}");
            Assert.Equal(0, bad);
        }

        // B7 candidates profile plus P43/P44 at their candidate values (as the TEST-ONLY profiles resolve them)
        private static readonly Ksd.Domain.CodeProfiles.CodeProfile P = new Ksd.Domain.CodeProfiles.CodeProfile(B7.Profile.ProfileId, "dr12-probe", B7.Profile.Jurisdiction,
            B7.Profile.Parameters.Select(x => x.Value.HasValue || x.CandidateValues.Count == 0 ? x
                : new Ksd.Domain.CodeProfiles.ParameterRecord(x.Id, x.Name, x.CandidateValues[0], x.Unit, x.Standard, x.Clause, Ksd.Domain.CodeProfiles.SourceType.PublicObserved, "TEST ONLY")));
    }
}
