using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Abstractions;

namespace Ksd.Integration.Import
{
    /// <summary>An automatically proposed wall support group. Advisory until an engineer confirms it (Batch 06 follow-up 2).</summary>
    public sealed class WallGroupProposal
    {
        internal WallGroupProposal(IReadOnlyList<string> names, double elevationM, double lengthM, double directionRad, bool collinear, string note)
        {
            SupportNames = names; ElevationM = elevationM; LengthM = lengthM; DirectionRad = directionRad; Collinear = collinear; Note = note;
        }

        public IReadOnlyList<string> SupportNames { get; }
        public double ElevationM { get; }
        /// <summary>Distance between the two end joints (m).</summary>
        public double LengthM { get; }
        /// <summary>Plan direction of the group line from global X (rad).</summary>
        public double DirectionRad { get; }
        public bool Collinear { get; }
        public string Note { get; }
        public string? ConfirmedBy { get; private set; }
        public bool Confirmed => ConfirmedBy != null;

        /// <summary>Engineer confirmation. A non-collinear proposal cannot be confirmed (the engineer must split or define the group explicitly).</summary>
        public IReadOnlyList<string> Confirm(string engineer)
        {
            if (string.IsNullOrWhiteSpace(engineer)) throw new ArgumentException("Engineer confirmation required.", nameof(engineer));
            if (!Collinear) throw new InvalidOperationException("Non-collinear support group cannot be confirmed as one wall: " + Note);
            ConfirmedBy = engineer;
            return SupportNames;
        }
    }

    /// <summary>
    /// Proposes F02 wall support groups from restrained joints (Batch 06 follow-up 2): joints at one elevation (± tolerance) linked when
    /// their plan distance ≤ the maximum gap, each linked chain checked for collinearity. Proposals are never used until confirmed.
    /// Joints with rotated or unknown local axes are excluded (as in the import).
    /// </summary>
    public static class WallSupportGrouping
    {
        public static IReadOnlyList<WallGroupProposal> Propose(IReadOnlyList<SourceSupport> supports, double toMetre, double maxGapM,
            double elevationToleranceM = 0.001, double lineToleranceM = 0.01)
        {
            if (supports == null) throw new ArgumentNullException(nameof(supports));
            if (!(toMetre > 0) || !(maxGapM > 0)) throw new ArgumentOutOfRangeException(nameof(maxGapM), "Unit factor and maximum gap must be positive.");
            var pts = supports.Where(s => s.LocalAxesRotated == false)
                .Select(s => (s.Name, X: s.X * toMetre, Y: s.Y * toMetre, Z: s.Z * toMetre)).OrderBy(p => p.Z).ThenBy(p => p.Name, StringComparer.Ordinal).ToList();
            var result = new List<WallGroupProposal>();
            var levels = new List<List<(string Name, double X, double Y, double Z)>>();
            foreach (var p in pts)
            {
                if (levels.Count > 0 && Math.Abs(p.Z - levels[levels.Count - 1][0].Z) <= elevationToleranceM) levels[levels.Count - 1].Add(p);
                else levels.Add(new List<(string, double, double, double)> { p });
            }
            foreach (var lvl in levels)
            {
                var seen = new bool[lvl.Count];
                for (int i = 0; i < lvl.Count; i++)
                {
                    if (seen[i]) continue;
                    var comp = new List<int>(); var stack = new Stack<int>(); stack.Push(i); seen[i] = true;
                    while (stack.Count > 0)
                    {
                        int k = stack.Pop(); comp.Add(k);
                        for (int j = 0; j < lvl.Count; j++)
                            if (!seen[j] && Math.Sqrt(Sq(lvl[k].X - lvl[j].X) + Sq(lvl[k].Y - lvl[j].Y)) <= maxGapM + 1e-12) { seen[j] = true; stack.Push(j); }
                    }
                    if (comp.Count < 2) continue;
                    var g = comp.Select(k => lvl[k]).ToList();
                    // end points: farthest pair
                    double best = -1; int a = 0, b = 0;
                    for (int u = 0; u < g.Count; u++) for (int v = u + 1; v < g.Count; v++)
                    {
                        double dd = Sq(g[u].X - g[v].X) + Sq(g[u].Y - g[v].Y);
                        if (dd > best) { best = dd; a = u; b = v; }
                    }
                    double len = Math.Sqrt(best), dx = (g[b].X - g[a].X) / len, dy = (g[b].Y - g[a].Y) / len;
                    double maxOff = g.Max(q => Math.Abs((q.X - g[a].X) * dy - (q.Y - g[a].Y) * dx));
                    bool collinear = maxOff <= lineToleranceM;
                    var ordered = g.OrderBy(q => (q.X - g[a].X) * dx + (q.Y - g[a].Y) * dy).Select(q => q.Name).ToArray();
                    string note = collinear
                        ? $"{ordered.Length} joints at z = {g[0].Z:0.###} m, length {len:0.###} m, max offset {maxOff * 1000:0.#} mm: engineer confirmation required."
                        : $"{ordered.Length} linked joints are not collinear (max offset {maxOff * 1000:0.#} mm > {lineToleranceM * 1000:0.#} mm): define the wall group explicitly.";
                    result.Add(new WallGroupProposal(ordered, g[0].Z, len, Math.Atan2(dy, dx), collinear, note));
                }
            }
            return result;
        }

        private static double Sq(double v) => v * v;
    }
}
