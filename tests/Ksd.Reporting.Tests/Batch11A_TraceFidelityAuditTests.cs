using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ksd.Reporting;
using Xunit;

namespace Ksd.Reporting.Tests
{
    /// <summary>
    /// Batch 11A targeted audit: every number, equation, unit and governing case in a calculation block is compared with the raw
    /// stored rows (check_result / check_detail trace JSON read here independently of ReportBuilder). Nothing may be recalculated,
    /// rounded into the decision value, reordered, dropped or invented.
    /// </summary>
    public class B11A_TraceFidelityAuditTests
    {
        private sealed class Entry { public string Symbol = "", Expr = "", Unit = "", Source = ""; public double Value; }

        private static List<Entry> Raw(string? json)
        {
            var l = new List<Entry>();
            if (string.IsNullOrWhiteSpace(json)) return l;
            using (var d = JsonDocument.Parse(json))
                foreach (var e in d.RootElement.EnumerateArray())
                    l.Add(new Entry { Symbol = e.GetProperty("symbol").GetString()!, Expr = e.GetProperty("expression").GetString()!, Unit = e.GetProperty("unit").GetString()!, Source = e.GetProperty("source").GetString()!, Value = e.GetProperty("value").GetDouble() });
            return l;
        }

        private static IEnumerable<(SampleProject P, string Footing)> Cases()
        {
            foreach (var f in new[] { "F1", "F4", "F5" }) yield return (Samples.Test, f);
            yield return (Samples.Prod, "P1");
        }

        [Fact]
        public void Calculation_steps_are_the_stored_trace_verbatim_and_complete()
        {
            int blocks = 0, steps = 0;
            foreach (var (p, f) in Cases())
            {
                var rev = p.Rev(f);
                var doc = Samples.Builder(p).Footing(rev);
                foreach (var r in p.Repo.Store.GetResults(rev))
                {
                    var c = R.Calcs(doc).SingleOrDefault(x => x.CheckId == r.CheckId);
                    if (c == null) continue;
                    blocks++;
                    var det = p.Repo.Store.GetDetails(r.Id);
                    var gov = det.FirstOrDefault(x => x.Governing);
                    var raw = Raw(r.TraceJson ?? gov?.TraceJson);
                    Assert.Equal(raw.Count, c.Steps.Count);
                    for (int i = 0; i < raw.Count; i++)
                    {
                        var s = c.Steps[i]; var e = raw[i];
                        Assert.Equal(e.Symbol, s.Symbol); Assert.Equal(e.Expr, s.Equation); Assert.Equal(e.Unit, s.Unit); Assert.Equal(e.Source, s.Source);
                        Assert.Equal(e.Value, double.Parse(s.Value, CultureInfo.InvariantCulture));   // full precision, bit-exact
                        Assert.Equal(e.Value.ToString("R", CultureInfo.InvariantCulture), s.Value);
                        Assert.Equal(ReportBuilder.Sig(e.Value), s.Display);
                        steps++;
                    }
                    // governing case, location and U come from the stored rows
                    Assert.Equal(r.LoadCaseId ?? gov?.LoadCaseId ?? "", c.GoverningCase);
                    Assert.Equal(r.Location ?? gov?.Location ?? "", c.Location);
                    Assert.Equal(R.S(r.Utilization), c.Utilization);
                    Assert.Equal(r.Status, c.Formal);
                    Assert.Equal(r.ComputedStatus ?? r.Status, c.Computed);
                    // every stored location is listed with its stored U
                    if (det.Count > 1)
                    {
                        Assert.NotNull(c.Locations);
                        Assert.Equal(det.Count, c.Locations!.Rows.Count);
                        for (int i = 0; i < det.Count; i++)
                        {
                            Assert.Equal(det[i].LoadCaseId, c.Locations.Rows[i][0]);
                            Assert.Equal(det[i].Location, c.Locations.Rows[i][1]);
                            Assert.Equal(R.S(det[i].Utilization), c.Locations.Rows[i][3]);
                        }
                    }
                    // demand / resistance quote stored trace values only
                    foreach (var q in new[] { c.Demand, c.Resistance }.Where(x => x.Length > 0))
                    {
                        var sym = q.Substring(0, q.IndexOf(" = ", StringComparison.Ordinal));
                        var last = raw.Last(x => x.Symbol == sym);
                        Assert.Equal($"{sym} = {ReportBuilder.Sig(last.Value)} {last.Unit}".Trim(), q);
                    }
                    if (raw.Count == 0) { Assert.Empty(c.Steps); Assert.Equal("", c.Demand); Assert.Equal("", c.Resistance); }
                }
            }
            Assert.True(blocks >= 30 && steps >= 300, $"audit coverage too small: {blocks} blocks, {steps} steps");
        }

        [Fact]
        public void Substitutions_quote_only_earlier_stored_values_of_symbols_named_in_the_equation()
        {
            int checkedSubs = 0;
            foreach (var (p, f) in Cases())
            {
                var doc = Samples.Builder(p).Footing(p.Rev(f));
                foreach (var c in R.Calcs(doc))
                    for (int i = 0; i < c.Steps.Count; i++)
                    {
                        var s = c.Steps[i];
                        if (s.Substitution.Length == 0) continue;
                        foreach (var item in s.Substitution.Split(new[] { "; " }, StringSplitOptions.None))
                        {
                            var m = Regex.Match(item, @"^(.+?) = (\S+)(?: (.+))?$");
                            Assert.True(m.Success, item);
                            string sym = m.Groups[1].Value, disp = m.Groups[2].Value, unit = m.Groups[3].Value;
                            var prev = c.Steps.Take(i).LastOrDefault(x => x.Symbol == sym);
                            Assert.True(prev != null, $"{c.CheckId} step {s.Symbol}: '{sym}' is not an earlier stored step");
                            Assert.Equal(prev!.Display, disp);
                            Assert.Equal(prev.Unit == "-" ? "" : prev.Unit, unit);
                            Assert.True(ReportBuilder.Mentions(s.Equation, sym), $"{c.CheckId} {s.Symbol}: '{sym}' not named in '{s.Equation}'");
                            checkedSubs++;
                        }
                    }
            }
            Assert.True(checkedSubs >= 100, "substitution coverage: " + checkedSubs);
        }

        [Fact]
        public void Result_level_trace_equals_the_governing_detail_trace_where_both_are_stored()
        {
            int compared = 0;
            foreach (var (p, f) in Cases())
                foreach (var r in p.Repo.Store.GetResults(p.Rev(f)))
                {
                    var gov = p.Repo.Store.GetDetails(r.Id).Where(x => x.Governing).ToList();
                    Assert.True(gov.Count <= 1, $"{r.CheckId}: more than one governing detail");
                    if (r.TraceJson == null || gov.Count == 0 || string.IsNullOrEmpty(gov[0].TraceJson)) continue;
                    Assert.Equal(gov[0].TraceJson, r.TraceJson);
                    Assert.Equal(gov[0].LoadCaseId, r.LoadCaseId);
                    compared++;
                }
            Assert.True(compared > 0);
        }

        [Fact]
        public void Symbol_matching_accepts_comma_subscripts_and_rejects_partial_symbols()
        {
            Assert.True(ReportBuilder.Mentions("min(v_Rdi,0, 0.5·ν·f_cd)", "v_Rdi,0"));   // B11A defect fix: symbol followed by ", "
            Assert.False(ReportBuilder.Mentions("min(v_Rdi,0, 0.5·ν·f_cd)", "v_Rdi"));
            Assert.False(ReportBuilder.Mentions("V_Rd,c·d", "V_Rd"));
            Assert.True(ReportBuilder.Mentions("V_Ed/V_Rd,c", "V_Rd,c"));
            Assert.False(ReportBuilder.Mentions("f_ctd", "c"));
            Assert.True(ReportBuilder.Mentions("c·f_ctd + μσ_n", "c"));
            Assert.False(ReportBuilder.Mentions("d' + x", "d"));
        }
    }
}
