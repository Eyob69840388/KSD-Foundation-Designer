// R1-N4 benchmarks for the INACTIVE gate 4 candidate v2 (analysis only; no production behaviour).
// The case generators and the reference search are copied in method from the auditor's probes (audit/r1/probe/Wp1Punching.cs and
// audit/r1/probe-std/Program.cs on branch audit/r1-independent-acceptance); the auditor's files are not modified.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Loads;
using Ksd.Presentation;
using V2 = Ksd.Engineering.Concrete.EccentricPunchingCandidateV2;

static class P
{
    sealed record Case(string Id, double L, double B, double H, double Cx, double Cy, double Df, int Phi, int S, double Fck, double N, double Gamma);
    sealed record Row(Case C, double Hor, double Mx, double My, V2.Result Full, V2.Result Keep, V2.Result LineFull, V2.Result LineKeep, V2.Result Prod, V2.Result Shapes, V2.Result Before);
    static readonly CodeProfile Prof = TestOnlyProfile.Build(EthEc2015.Seed());

    static IEnumerable<Case> Sweep()
    {
        var rnd = new Random(20261217);
        double[] Ls = { 1.8, 2.2, 2.6, 3.0, 3.4, 4.0 }; double[] hs = { 0.45, 0.5, 0.6, 0.7, 0.8, 0.9 };
        double[] cs = { 0.3, 0.4, 0.5, 0.6 }; int[] phis = { 12, 14, 16, 20, 25 }; int[] ss = { 100, 125, 150, 200, 250 }; double[] fcks = { 20, 25, 30, 37, 40 };
        for (int i = 0; i < 36; i++)
        {
            double L = Ls[rnd.Next(Ls.Length)], B = Math.Round(L * (0.75 + 0.5 * rnd.NextDouble()), 2), h = hs[rnd.Next(hs.Length)];
            double cx = cs[rnd.Next(cs.Length)], cy = cs[rnd.Next(cs.Length)], nmax = 0.9 * 250 * L * B;
            yield return new Case($"S{i:00}", L, B, h, cx, cy, h + 0.6 + 0.3 * rnd.Next(3), phis[rnd.Next(phis.Length)], ss[rnd.Next(ss.Length)], fcks[rnd.Next(fcks.Length)],
                                  Math.Round(nmax * (0.4 + 0.8 * rnd.NextDouble())), rnd.Next(2) == 0 ? 1.35 : 1.0);
        }
        double dB = (600 - 60 - 8 + 600 - 60 - 24) / 2.0 / 1000, Lin = 2 * (0.2 + 2 * dB) + 0.002, Lout = 2 * (0.2 + 2 * dB) - 0.002;
        yield return new Case("EDGE-IN", Lin, Lin, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        yield return new Case("EDGE-OUT", Lout, Lout, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        yield return new Case("RHO-CAP", 3.0, 3.0, 0.45, 0.4, 0.4, 1.2, 25, 75, 30, 2000, 1.35);
        yield return new Case("VMIN", 3.4, 3.4, 0.9, 0.5, 0.5, 1.8, 12, 250, 20, 2500, 1.35);
    }

    static IEnumerable<Case> Narrow()
    {
        var rnd = new Random(20261220);
        for (int i = 0; i < 600; i++)
        {
            double cx = .3 + .1 * rnd.Next(4), cy = .3 + .1 * rnd.Next(4), hh = new[] { .45, .5, .6, .7, .8 }[rnd.Next(5)], d = hh - .076, clr = d * (.1 + 1.8 * rnd.NextDouble()), B = cy + 2 * clr, LL = B * (1 + 2.5 * rnd.NextDouble()); if (LL < cx + 2 * clr) LL = cx + 2 * clr;
            yield return new Case("N" + i, Math.Round(LL, 3), Math.Round(B, 3), hh, cx, cy, hh + .9, 16, 125, 30, Math.Round(400 * LL * B), 1.35);
        }
    }

    static Row Run(Case c, double hor = 0, double mx = 0, double my = 0, double? z = null, double baseMy = double.NaN)
    {
        // the moments are stated at the slab top (z = h) unless a level is given
        var l = FoundationLoadAccounting.Evaluate(new FoundationLoadInput
        {
            LoadCaseId = "ULS1", L = Length.Metres(c.L), B = Length.Metres(c.B), Thickness = Length.Metres(c.H), FoundingDepth = Length.Metres(c.Df),
            ConcreteUnitWeight = 25, ConcreteUnitWeightSource = "study", BackfillUnitWeight = 18, PermanentFactor = c.Gamma, SurchargeFactor = 1, UpliftFactor = 1,
            StructuralAction = new PointAction(new Point3(0, 0, z ?? c.H), new ForceVector(hor, 0, -c.N), new MomentVector(mx, double.IsNaN(baseMy) ? my : baseMy, 0), "S"),
            Stem = new StemFootprint(Length.Metres(c.Cx), Length.Metres(c.Cy), Length.Metres(0), Length.Metres(0)),
            StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false, StructuralActionIncludesStemWeight = true,
        });
        var s = Section(c);
        var reo = new SlabReinforcement(Length.Millimetres(s.dX), Length.Millimetres(s.dY), s.asX, s.asY);
        var col = new ColumnFootprint(Length.Metres(c.Cx), Length.Metres(c.Cy), Length.Metres(0), Length.Metres(0));
        V2.Result E(bool deduct, bool straight, bool open = false, bool rule = false, bool symmetric = false) => V2.Evaluate(l, col, reo, Stress.Megapascals(c.Fck), Prof, new V2.Options { DeductSoilPressureMoment = deduct, StraightPerimeters = straight, OneEdgeAndCornerShapes = open, EdgeColumnRule = rule, EdgeColumnRuleOnSymmetricCuts = symmetric, GridPoints = 1500 });
        return new Row(c, hor, mx, my, E(true, true), E(false, true), E(true, false), E(false, false), E(true, true, true, true), E(true, true, true, false), E(true, true, true, true, true));
    }

    // ---------- reference: the auditor's method (numerical quadrant), with the number of arc points n as a parameter
    static (double dX, double dY, double asX, double asY, double d, double vb, double q) Section(Case c)
    {
        double dX = c.H * 1000 - 60 - c.Phi / 2.0, dY = dX - c.Phi, d = (dX + dY) / 2, bar = Math.PI * c.Phi * c.Phi / 4;
        double asX = (Math.Floor((c.B * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.B, asY = (Math.Floor((c.L * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.L;
        double k = Math.Min(1 + Math.Sqrt(200 / d), 2), rho = Math.Min(Math.Sqrt(asX / 1000 / dX * (asY / 1000 / dY)), .02);
        double F = c.L * c.B, wo = c.Gamma * 18 * (c.Df - c.H);
        return (dX, dY, asX, asY, d / 1000, Math.Max(.12 * k * Math.Pow(100 * rho * c.Fck, 1 / 3.0), .035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck)), (c.N + wo * (F - c.Cx * c.Cy)) / F - wo);
    }
    static double KT(double r) => r <= .5 ? .45 : r <= 1 ? .45 + (r - .5) * .3 : r <= 2 ? .6 + (r - 1) * .1 : r <= 3 ? .7 + (r - 2) * .1 : .8;
    static double RefU(Case c, double a, double mx, double my, bool relief, int n)
    {
        double X = c.L / 2, Y = c.B / 2, hx = c.Cx / 2, hy = c.Cy / 2, u = 0, A = 0, wx = 0, wy = 0, ixx = 0, iyy = 0, dt = Math.PI / 2 / n; var s = Section(c);
        if (hy + a <= Y) { u += hx; wx += hx * hx / 2; wy += hx * (hy + a); }
        if (hx + a <= X) { u += hy; wy += hy * hy / 2; wx += hy * (hx + a); }
        for (int i = 0; i < n; i++) { double t = (i + .5) * dt, x = hx + a * Math.Cos(t), y = hy + a * Math.Sin(t); if (x <= X && y <= Y) { u += a * dt; wx += x * a * dt; wy += y * a * dt; } }
        double xm = Math.Min(X, hx + a), dx = xm / n;
        for (int i = 0; i < n; i++) { double x = (i + .5) * dx, y = Math.Min(Y, x <= hx ? hy + a : hy + Math.Sqrt(Math.Max(0, a * a - (x - hx) * (x - hx)))); A += (Y - y) * dx; ixx += x * x * y * dx; iyy += y * y * y / 3 * dx; }
        A += (X - xm) * Y; u *= 4; double v = s.q * 4 * A; if (u < 1e-9 || v <= 0) return 0;
        double sx = relief ? Math.Max(0, 1 - ixx / (X * X * X * Y / 3)) : 1, sy = relief ? Math.Max(0, 1 - iyy / (Y * Y * Y * X / 3)) : 1;
        double beta = 1 + u / v * (KT(c.Cx / c.Cy) * Math.Abs(my) * sx / (4 * wx) + KT(c.Cy / c.Cx) * Math.Abs(mx) * sy / (4 * wy));
        return beta * v / (u * s.d * 1000) / (s.vb * 2 * s.d / a);
    }
    static (double U, double a) RefSearch(Case c, double mx, double my, bool cut, bool relief, int arc, int grid)
    {
        double d = Section(c).d, clear = Math.Min((c.L - c.Cx) / 2, (c.B - c.Cy) / 2), lo = cut ? clear : 0, hi = cut ? 2 * d : Math.Min(2 * d, clear), bu = 0, ba = 0;
        if (hi <= lo) return (0, 0);
        for (int i = 1; i <= grid; i++) { double a = lo + (hi - lo) * i / grid, U = RefU(c, a, mx, my, relief, arc); if (U > bu) { bu = U; ba = a; } }
        return (bu, ba);
    }

    static string F(double v) => double.IsPositiveInfinity(v) ? "no limit" : v.ToString("0.0000");
    static string TypeOf(V2.Governing g) => g.Type == V2.PerimeterType.EdgeCut ? "edge-cut" + (g.Straight ? " (straight)" : " (offset)") : g.Type == V2.PerimeterType.Corner ? "corner" : "inside";
    static string Line(string set, IReadOnlyList<V2.Result> r)
    {
        var v = r.Where(x => x.InScope).Select(x => x.Overall).ToArray(); int T(Func<V2.Governing, bool> f) => v.Count(f);
        return $"| {set} | {v.Length} of {r.Count} | {T(x => x.U <= 1)} | {T(x => x.U > 1)} | {T(x => x.Type == V2.PerimeterType.Inside)} | {T(x => x.Type == V2.PerimeterType.EdgeCut)} | {T(x => x.Type == V2.PerimeterType.Corner)} | {T(x => x.Unbounded)} | {r.Count(x => x.InScope && x.EdgeReinforcementRequired)} |";
    }

    // R1-T2: the activated method against the same method without the one-edge / corner shapes and without §6.4.3(4)–(5)
    static void Trial(string path, Row[] co, Row[] mo, Row[] na, Row[] rows)
    {
        var md = new StringBuilder("# R1-T2: activated punching method\n\nGenerated by `dotnet run --project tools/r1-gate4-v2 -- <N4 file> <this file>`. TEST-ONLY parameter values; computed check results, not approved verdicts.\n\n");
        bool F1(V2.Result r) => r.Overall.U > 1; var sets = new[] { ("40-case sweep (concentric)", co), ("160 moment cases", mo), ("600 narrow footings (concentric)", na), ("Rows 3.3 and 8.8", rows) };
        md.AppendLine("| Set | Candidate v2: PASS / FAIL | + one-edge and corner shapes: PASS / FAIL | + §6.4.3(4)–(5): PASS / FAIL (production) | Shape governs (v2 + shapes) | Largest increase from shapes | §6.4.3(4)–(5) governs | FAIL only because of it | Largest increase from it |\n|---|---|---|---|---|---|---|---|---|");
        foreach (var (n, s) in sets)
        {
            var fin = s.Where(r => !r.Prod.Overall.Unbounded && !r.Full.Overall.Unbounded).ToArray(); int T(Func<Row, bool> f) => s.Count(f);
            md.AppendLine($"| {n} | {T(r => !F1(r.Full))} / {T(r => F1(r.Full))} | {T(r => !F1(r.Shapes))} / {T(r => F1(r.Shapes))} | {T(r => !F1(r.Prod))} / {T(r => F1(r.Prod))} | {T(r => r.Shapes.Overall.U > r.Full.Overall.U * (1 + 1e-9))} | {fin.Max(r => r.Shapes.Overall.U / r.Full.Overall.U):0.000} | {T(r => r.Prod.Overall.EdgeColumnRuleGoverns)} | {T(r => F1(r.Prod) && !F1(r.Shapes))} | {fin.Max(r => r.Prod.Overall.U / r.Shapes.Overall.U):0.000} |");
        }
        md.AppendLine("\n## Concentric narrow footings where a one-edge or corner shape governs (AUD-R1-026)\n\n| Case | Footing (m) | Column (m) | U candidate v2 | U with shapes | Ratio | Shape |\n|---|---|---|---|---|---|---|");
        foreach (var r in na.Where(r => r.Shapes.Overall.U > r.Full.Overall.U * (1 + 1e-6))) md.AppendLine($"| {r.C.Id} | {r.C.L} × {r.C.B} × {r.C.H} | {r.C.Cx:0.0} × {r.C.Cy:0.0} | {r.Full.Overall.U:0.0000} | {r.Shapes.Overall.U:0.0000} | {r.Shapes.Overall.U / r.Full.Overall.U:0.0000} | {r.Shapes.Overall.Type} {r.Shapes.Overall.Facing} |");
        md.AppendLine("\n## Moment cases where §6.4.3(4)–(5) governs\n\n| Case | Clear distance / 2d | U without | U with | a* (m) | β | Facing |\n|---|---|---|---|---|---|---|");
        foreach (var r in mo.Where(r => r.Prod.Overall.EdgeColumnRuleGoverns)) md.AppendLine($"| {r.C.Id} ({r.Mx:0}, {r.My:0}) | {Math.Min(r.C.L - r.C.Cx, r.C.B - r.C.Cy) / 2 / r.Prod.TwoD:0.00} | {F(r.Shapes.Overall.U)} | {F(r.Prod.Overall.U)} | {r.Prod.Overall.A:0.000} | {r.Prod.Overall.Beta:0.000} | {r.Prod.Overall.Facing} |");
        md.AppendLine($"\nRows 3.3 and 8.8 (production): U = {rows[0].Prod.Overall.U:0.0000} and {rows[1].Prod.Overall.U:0.0000}, {rows[0].Prod.Overall.Type}; column-face β for RC07: see the RC07 trace.");
        File.WriteAllText(path, md.ToString().Replace("\r\n", "\n"));
    }

    // R1-T2b: production (§6.4.3(4)–(5) for asymmetric cuts only) against the method at 406032f (also for symmetric cuts)
    static void T2b(string path, Row[] co, Row[] mo, Row[] na, Row[] rows)
    {
        var md = new StringBuilder("# R1-T2b: §6.4.3(4)–(5) for asymmetric cuts only (PM ruling 2026-12-21)\n\nGenerated by `dotnet run --project tools/r1-gate4-v2 -- <N4 file> <T2 file> <this file>`. TEST-ONLY parameter values; computed check results, not approved verdicts.\n\n");
        md.AppendLine("| Set | At `406032f`: PASS / FAIL | Now: PASS / FAIL | U lower | U equal | U higher | Rule governs before / now | Now equal to the Table 6.1 linear sum |\n|---|---|---|---|---|---|---|---|");
        foreach (var (n, s) in new[] { ("40-case sweep (concentric)", co), ("160 moment cases", mo), ("600 narrow footings (concentric)", na), ("Rows 3.3 and 8.8", rows) })
        {
            int T(Func<Row, bool> f) => s.Count(f);
            md.AppendLine($"| {n} | {T(r => !(r.Before.Overall.U > 1))} / {T(r => r.Before.Overall.U > 1)} | {T(r => !(r.Prod.Overall.U > 1))} / {T(r => r.Prod.Overall.U > 1)} | {T(r => r.Prod.Overall.U < r.Before.Overall.U)} | {T(r => r.Prod.Overall.U.Equals(r.Before.Overall.U))} | {T(r => r.Prod.Overall.U > r.Before.Overall.U)} | {T(r => r.Before.Overall.EdgeColumnRuleGoverns)} / {T(r => r.Prod.Overall.EdgeColumnRuleGoverns)} | {T(r => r.Prod.Overall.U.Equals(r.Shapes.Overall.U))} of {s.Length} |");
        }
        md.AppendLine($"\nRows 3.3 and 8.8: U = {rows[0].Before.Overall.U:0.0000} and {rows[1].Before.Overall.U:0.0000} before, {rows[0].Prod.Overall.U:0.0000} and {rows[1].Prod.Overall.U:0.0000} now.\n");
        string Cuts(Row r) { bool x = (r.C.L - r.C.Cx) / 2 < r.Prod.TwoD, y = (r.C.B - r.C.Cy) / 2 < r.Prod.TwoD; return x && y ? "all four sides" : x ? "two opposite sides (x)" : y ? "two opposite sides (y)" : "none"; }
        md.AppendLine("## Verdicts that change\n\n| Case (M_x, M_y) | 2d perimeter cut on | U at `406032f` | Governing before | U now | Governing now |\n|---|---|---|---|---|---|");
        string G(V2.Governing g) => g.Type + (g.Facing == "" ? "" : " " + g.Facing) + (g.EdgeColumnRuleGoverns ? ", u1*" : "");
        foreach (var r in co.Concat(mo).Concat(na).Concat(rows).Where(r => r.Before.Overall.U > 1 != r.Prod.Overall.U > 1)) md.AppendLine($"| {r.C.Id} ({r.Mx:0}, {r.My:0}) | {Cuts(r)} | {F(r.Before.Overall.U)} | {G(r.Before.Overall)} | {F(r.Prod.Overall.U)} | {G(r.Prod.Overall)} |");
        md.AppendLine("\n## All cases with a lower U, by how the 2d perimeter is cut\n\n| 2d perimeter cut on | Cases | Largest U before / U now |\n|---|---|---|");
        foreach (var g in mo.Where(r => r.Prod.Overall.U < r.Before.Overall.U).GroupBy(Cuts)) md.AppendLine($"| {g.Key} | {g.Count()} | {g.Max(r => r.Before.Overall.U / r.Prod.Overall.U):0.000} |");
        md.AppendLine("\nEvery column in these sets is centred, so every cut is symmetric. No asymmetric (edge or corner) case can be computed: RC06 is BLOCKED for an off-centre column (EP-5).");
        File.WriteAllText(path, md.ToString().Replace("\r\n", "\n"));
    }

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder();
        var sweep = Sweep().ToArray(); var sets = new[] { (0.0, 1.0), (1.0, 0.0), (.7, .7), (.3, -1.0) };
        var co = sweep.Select(c => Run(c)).ToArray();
        var mo = sweep.SelectMany(c => sets.Select(s => { double m = c.N * Math.Min(c.L, c.B) / 30; return Run(c, 0, s.Item1 * m, s.Item2 * m); })).ToArray();
        var na = Narrow().Select(c => Run(c)).ToArray();
        var geo = new Case("ROW-3.3", 3, 3, .6, .4, .4, 1.5, 16, 150, 30, 2100, 1.35);
        var rows = new[] { Run(geo, 75, 0, 225), Run(geo with { Id = "ROW-8.8" }, 75, 0, 225, 0, 270) };

        md.AppendLine("# Gate 4 candidate v2: benchmark results\n\nGenerated by `dotnet run --project tools/r1-gate4-v2 -- <output file>`. TEST-ONLY parameter values; computed check results, not approved verdicts. The candidate is inactive.\n");
        void Table(string title, Func<Row, V2.Result> f)
        {
            md.AppendLine($"## {title}\n\n| Set | Evaluated | PASS | FAIL | Governed inside | Edge-cut | Corner | No upper limit | Edge reinforcement flagged |\n|---|---|---|---|---|---|---|---|---|");
            md.AppendLine(Line("40-case sweep (concentric)", co.Select(f).ToArray())); md.AppendLine(Line("160 moment cases", mo.Select(f).ToArray()));
            md.AppendLine(Line("600 narrow footings (concentric)", na.Select(f).ToArray())); md.AppendLine(Line("Rows 3.3 and 8.8", rows.Select(f).ToArray()) + "\n");
        }
        Table("A. Soil-pressure moment deducted (PM recommendation)", r => r.Full); Table("B. Not deducted (alternative)", r => r.Keep);
        Table("C. As A, offset line only (no straight perimeters)", r => r.LineFull); Table("D. As B, offset line only", r => r.LineKeep);

        if (args.Length > 2) T2b(args[2], co, mo, na, rows);
        if (args.Length > 1) Trial(args[1], co, mo, na, rows);
        md.AppendLine("## Rows 3.3 and 8.8\n\n| Row | M_Ed (kN·m) | Deducted: U, a* (m), β | Not deducted: U, a* (m), β | Governing |\n|---|---|---|---|---|");
        foreach (var r in rows) md.AppendLine($"| {r.C.Id} | {r.Full.MyEd:0.0} | {F(r.Full.Overall.U)}, {r.Full.Overall.A:0.000}, {r.Full.Overall.Beta:0.0000} | {F(r.Keep.Overall.U)}, {r.Keep.Overall.A:0.000}, {r.Keep.Overall.Beta:0.0000} | {TypeOf(r.Full.Overall)} |");

        md.AppendLine("\n## Concentric cases that reach an edge (RC06 is BLOCKED today)\n\n| Case | Clearance / 2d | U inside | U cut, offset line | U cut, with straight lines | Governing |\n|---|---|---|---|---|---|");
        foreach (var r in co.Where(x => x.Full.CutOnly != null)) md.AppendLine($"| {r.C.Id} | {Math.Min(r.C.L - r.C.Cx, r.C.B - r.C.Cy) / 2 / r.Full.TwoD:0.00} | {F(r.Full.InsideOnly.U)} | {F(r.LineFull.CutOnly!.U)} | {F(r.Full.CutOnly!.U)} | {TypeOf(r.Full.Overall)} |");

        // ---------- comparison with the auditor
        md.AppendLine("\n## Comparison with the auditor's published figures (offset line only)\n\n| Quantity | Auditor | Candidate v2 |\n|---|---|---|");
        bool Cut(Row r) => r.LineKeep.CutOnly != null; bool Gov(V2.Result r) => r.CutOnly!.U > r.InsideOnly.U;
        var b0 = co.Where(Cut).ToArray(); var b1 = mo.Where(Cut).ToArray(); var nc = na.Where(Cut).ToArray();
        md.AppendLine($"| Sweep: cases with cut perimeters; cut governs | 22; 0 | {b0.Length}; {b0.Count(r => Gov(r.LineKeep))} |\n| Sweep: highest U inside / cut | 0.603 / 0.312 | {b0.Max(r => r.LineKeep.InsideOnly.U):0.000} / {b0.Max(r => r.LineKeep.CutOnly!.U):0.000} |");
        md.AppendLine($"| Moments deducted: cases; cut governs | 88; 0 | {b1.Length}; {b1.Count(r => Gov(r.LineFull))} |\n| Moments deducted: highest U inside / cut | 0.712 / 0.356 | {b1.Max(r => r.LineFull.InsideOnly.U):0.000} / {b1.Max(r => r.LineFull.CutOnly!.U):0.000} |");
        md.AppendLine($"| Moments not deducted: cut governs | 24 | {b1.Count(r => Gov(r.LineKeep))} |\n| Moments not deducted: highest U inside | 0.719 | {b1.Max(r => r.LineKeep.InsideOnly.U):0.000} |\n| Moments not deducted: highest U cut | 7.320 | no limit in {b1.Count(r => r.LineKeep.CutOnly!.Unbounded)}; else {b1.Where(r => !r.LineKeep.CutOnly!.Unbounded).Max(r => r.LineKeep.CutOnly!.U):0.000} |");
        md.AppendLine($"| Narrow: cut governs | 471 of 600 | {nc.Count(r => Gov(r.LineKeep))} of {nc.Length} |\n| Narrow: inside PASS, cut FAIL | 86 | {nc.Count(r => r.LineKeep.InsideOnly.U <= 1 && r.LineKeep.CutOnly!.U > 1)} |");
        md.AppendLine($"| Narrow: inside PASS, cut FAIL with straight lines | not evaluated | {na.Count(r => r.Keep.CutOnly != null && r.Keep.InsideOnly.U <= 1 && r.Keep.CutOnly!.U > 1)} |");
        var vm = sweep.Single(c => c.Id == "VMIN"); var ev = co.Single(r => r.C.Id == "VMIN").LineKeep.CutOnly!;
        md.AppendLine($"\nArc resolution of the auditor's method, case VMIN (published U cut 0.1906): 400 points, 1500 perimeters {RefSearch(vm, 0, 0, true, false, 400, 1500).U:0.00000}; 4000 points {RefSearch(vm, 0, 0, true, false, 4000, 1500).U:0.00000}; 40 000 points {RefSearch(vm, 0, 0, true, false, 40000, 400).U:0.00000}; candidate v2 (closed form) {ev.U:0.00000}.\n");
        // the two narrow-footing counts: the auditor's settings (400 arc points, 600 perimeters), then the differing cases refined
        var nr = nc.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(r => (r, i: RefSearch(r.C, 0, 0, false, false, 400, 600).U, t: RefSearch(r.C, 0, 0, true, false, 400, 600).U)).ToArray();
        md.AppendLine($"Narrow footings with the auditor's settings re-run here: cut governs {nr.Count(x => x.t > x.i)}; inside PASS, cut FAIL {nr.Count(x => x.i <= 1 && x.t > 1)}. Cases where this differs from the candidate:\n\n| Case | U inside / cut, 400 points | U inside / cut, 20 000 points | Candidate v2 |\n|---|---|---|---|");
        foreach (var x in nr.Where(x => (x.t > x.i) != Gov(x.r.LineKeep) || (x.i <= 1 && x.t > 1) != (x.r.LineKeep.InsideOnly.U <= 1 && x.r.LineKeep.CutOnly!.U > 1)))
            md.AppendLine($"| {x.r.C.Id} | {x.i:0.00000} / {x.t:0.00000} | {RefSearch(x.r.C, 0, 0, false, false, 20000, 600).U:0.00000} / {RefSearch(x.r.C, 0, 0, true, false, 20000, 600).U:0.00000} | {x.r.LineKeep.InsideOnly.U:0.00000} / {x.r.LineKeep.CutOnly!.U:0.00000} |");
        md.AppendLine();
        double w0 = 0, w1 = 0; int cnt = 0;   // same a, same moment: candidate against the reference at high resolution
        foreach (var r in co.Concat(mo).Concat(na))
            foreach (var (res, relief) in new[] { (r.LineFull, true), (r.LineKeep, false) })
                foreach (var g in new[] { res.InsideOnly, res.CutOnly })
                {
                    if (g == null || g.Unbounded || Near(r.C, g.A)) continue;
                    double e = Math.Abs(RefU(r.C, g.A, r.Mx, r.My, relief, 40000) / g.U - 1); cnt++; if (g == res.InsideOnly) w0 = Math.Max(w0, e); else w1 = Math.Max(w1, e);
                }
        md.AppendLine($"Candidate v2 against the auditor's method at 40 000 points, at the same a: {cnt} values; largest relative difference {w0:0.0E+0} inside, {w1:0.0E+0} cut. Values exactly at the limit where an edge is reached are left out, because the side that is lost there is counted or not by rounding.");
        File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n")); Console.WriteLine(md.ToString()); return 0;
    }
    static bool Near(Case c, double a) => Math.Abs(a - (c.L - c.Cx) / 2) < 1e-6 || Math.Abs(a - (c.B - c.Cy) / 2) < 1e-6;
}
