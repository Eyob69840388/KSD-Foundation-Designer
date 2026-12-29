using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ksd.Abstractions
{
    /// <summary>Run status of one load case as ETABS reports it (1 not run, 2 could not start, 3 not finished, 4 finished).</summary>
    public sealed class CaseRunStatus
    {
        public CaseRunStatus(string name, int status) { Name = name ?? ""; Status = status; }
        public string Name { get; }
        public int Status { get; }
        public bool Finished => Status == 4;
    }

    /// <summary>A point the engineer selected in the live ETABS session, with its coordinates in the live present units.</summary>
    public sealed class LivePoint
    {
        public LivePoint(string name, double x, double y, double z) { Name = name ?? ""; X = x; Y = y; Z = z; }
        public string Name { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
    }

    /// <summary>
    /// R1-CI4: what the ETABS plug-in read, read-only, from the engineer's live session: the model file path, the selected points and their
    /// coordinates, the lock state, the present units and the case run status. The plug-in writes it; the extractor reads it.
    /// </summary>
    public sealed class LiveSelection
    {
        public string ModelPath { get; set; } = "";
        /// <summary>The live ETABS process (the plug-in runs inside it). The copy must be opened in another process.</summary>
        public int? LiveProcessId { get; set; }
        public bool? Locked { get; set; }
        public string PresentUnits { get; set; } = "";
        public DateTime ReadUtc { get; set; }
        public List<LivePoint> Points { get; set; } = new List<LivePoint>();
        public List<CaseRunStatus> CaseStatus { get; set; } = new List<CaseRunStatus>();
        /// <summary>Read failures in the plug-in (the extraction is then BLOCKED).</summary>
        public List<string> Errors { get; set; } = new List<string>();
    }

    /// <summary>
    /// R1-CI4, frozen criterion G2.1: the ONLY view of the engineer's live ETABS session. It exposes the allowlisted reads (G1) and nothing
    /// else; the plug-in implements it around the live cSapModel, and nothing in KSD holds the live model in any other form.
    /// Return codes follow the CSI convention (0 = success).
    /// </summary>
    public interface ILiveModelReads
    {
        string GetModelFilename();
        bool GetModelIsLocked();
        string GetPresentUnits();
        int GetCaseStatus(ref int numberItems, ref string[] caseName, ref int[] status);
        int GetSelected(ref int numberItems, ref int[] objectType, ref string[] objectName);
        int GetCoordCartesian(string name, ref double x, ref double y, ref double z);
    }

    /// <summary>R1-CI4: reads the live session through <see cref="ILiveModelReads"/> only, and records every failure instead of stopping.</summary>
    public static class LiveSessionReader
    {
        /// <summary>ETABS object type of a point in <c>SelectObj.GetSelected</c>.</summary>
        public const int PointObjectType = 1;

        public static LiveSelection Read(ILiveModelReads live, int? liveProcessId, DateTime readUtc)
        {
            if (live == null) throw new ArgumentNullException(nameof(live));
            var s = new LiveSelection { LiveProcessId = liveProcessId, ReadUtc = readUtc };
            try { s.ModelPath = live.GetModelFilename() ?? ""; } catch (Exception ex) { s.Errors.Add("GetModelFilename: " + ex.Message); }
            try { s.Locked = live.GetModelIsLocked(); } catch (Exception ex) { s.Errors.Add("GetModelIsLocked: " + ex.Message); }
            try { s.PresentUnits = live.GetPresentUnits() ?? ""; } catch (Exception ex) { s.Errors.Add("GetPresentUnits: " + ex.Message); }
            try
            {
                int n = 0; string[] names = new string[0]; int[] status = new int[0];
                int rc = live.GetCaseStatus(ref n, ref names, ref status);
                if (rc != 0) s.Errors.Add("Analyze.GetCaseStatus rc=" + rc);
                for (int i = 0; rc == 0 && i < n && i < names.Length && i < status.Length; i++) s.CaseStatus.Add(new CaseRunStatus(names[i], status[i]));
            }
            catch (Exception ex) { s.Errors.Add("Analyze.GetCaseStatus: " + ex.Message); }
            try
            {
                int n = 0; int[] types = new int[0]; string[] names = new string[0];
                int rc = live.GetSelected(ref n, ref types, ref names);
                if (rc != 0) s.Errors.Add("SelectObj.GetSelected rc=" + rc);
                for (int i = 0; rc == 0 && i < n && i < types.Length && i < names.Length; i++)
                {
                    if (types[i] != PointObjectType) continue;
                    double x = 0, y = 0, z = 0;
                    int prc = live.GetCoordCartesian(names[i], ref x, ref y, ref z);
                    if (prc != 0) { s.Errors.Add("PointObj.GetCoordCartesian(" + names[i] + ") rc=" + prc); continue; }
                    s.Points.Add(new LivePoint(names[i], x, y, z));
                }
            }
            catch (Exception ex) { s.Errors.Add("SelectObj.GetSelected: " + ex.Message); }
            return s;
        }
    }

    /// <summary>
    /// Line-based text format of <see cref="LiveSelection"/> (<c>ksd.live-selection/1</c>). Dependency-free (BCL only) because the plug-in,
    /// which runs inside ETABS, links this file as source.
    /// </summary>
    public static class LiveSelectionFile
    {
        public const string Schema = "ksd.live-selection/1";

        private static string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);
        private static string Clean(string s)
        {
            if (s.IndexOf('\t') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0) throw new ArgumentException("Tab or line break in a value: " + s);
            return s;
        }

        public static string Write(LiveSelection s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var b = new StringBuilder();
            b.Append(Schema).Append('\n');
            b.Append("modelPath\t").Append(Clean(s.ModelPath ?? "")).Append('\n');
            b.Append("livePid\t").Append(s.LiveProcessId.HasValue ? s.LiveProcessId.Value.ToString(CultureInfo.InvariantCulture) : "").Append('\n');
            b.Append("locked\t").Append(s.Locked.HasValue ? (s.Locked.Value ? "true" : "false") : "").Append('\n');
            b.Append("presentUnits\t").Append(Clean(s.PresentUnits ?? "")).Append('\n');
            b.Append("readUtc\t").Append(s.ReadUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)).Append('\n');
            foreach (var c in s.CaseStatus) b.Append("case\t").Append(Clean(c.Name)).Append('\t').Append(c.Status.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (var p in s.Points) b.Append("point\t").Append(Clean(p.Name)).Append('\t').Append(N(p.X)).Append('\t').Append(N(p.Y)).Append('\t').Append(N(p.Z)).Append('\n');
            foreach (var e in s.Errors) b.Append("error\t").Append((e ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')).Append('\n');
            return b.ToString();
        }

        /// <summary>Parses the text; throws <see cref="FormatException"/> on any malformed line.</summary>
        public static LiveSelection Parse(string text)
        {
            if (text == null) throw new FormatException("Empty live selection.");
            var lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0] != Schema) throw new FormatException("Not a KSD live selection (" + Schema + ").");
            var s = new LiveSelection();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue;
                var f = lines[i].Split('\t');
                double D(string v) => double.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture);
                switch (f[0])
                {
                    case "modelPath": s.ModelPath = f.Length > 1 ? f[1] : ""; break;
                    case "livePid": s.LiveProcessId = f.Length > 1 && f[1].Length > 0 ? int.Parse(f[1], CultureInfo.InvariantCulture) : (int?)null; break;
                    case "locked": s.Locked = f.Length > 1 && f[1].Length > 0 ? f[1] == "true" ? true : f[1] == "false" ? false : throw new FormatException("locked: " + f[1]) : (bool?)null; break;
                    case "presentUnits": s.PresentUnits = f.Length > 1 ? f[1] : ""; break;
                    case "readUtc": s.ReadUtc = DateTime.Parse(f[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind); break;
                    case "case": if (f.Length != 3) throw new FormatException("case line: " + lines[i]); s.CaseStatus.Add(new CaseRunStatus(f[1], int.Parse(f[2], CultureInfo.InvariantCulture))); break;
                    case "point": if (f.Length != 5) throw new FormatException("point line: " + lines[i]); s.Points.Add(new LivePoint(f[1], D(f[2]), D(f[3]), D(f[4]))); break;
                    case "error": s.Errors.Add(f.Length > 1 ? f[1] : ""); break;
                    default: throw new FormatException("Unknown live selection line: " + f[0]);
                }
            }
            return s;
        }

        /// <summary>
        /// Metres per length unit of an ETABS present-units name such as <c>kN_m_C</c>, <c>kip_ft_F</c> or <c>N_mm_C</c>
        /// (force_length_temperature); null when the length unit is not recognised.
        /// </summary>
        public static double? MetresPerLengthUnit(string? presentUnits)
        {
            if (string.IsNullOrWhiteSpace(presentUnits)) return null;
            var p = presentUnits!.Split('_');
            if (p.Length != 3) return null;
            switch (p[1].ToLowerInvariant())
            {
                case "m": return 1.0;
                case "cm": return 0.01;
                case "mm": return 0.001;
                case "ft": return 0.3048;
                case "in": return 0.0254;
                default: return null;
            }
        }
    }
}
