using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Pipeline;
using Ksd.Engineering.Optimization;
using Ksd.Persistence;
using Ksd.Presentation;
using Ksd.Presentation.Model;

namespace Ksd.Reporting
{
    /// <summary>
    /// Builds report content from STORED data only: design revisions, their gated calculation records and traces (check_result tables),
    /// the immutable input snapshot the revision was calculated from, the stored code profile and the revision record. Nothing is
    /// recalculated, so a report regenerated from a revision is identical whatever the current engine or inputs (historical integrity).
    /// The exception is the status (AUD-R1-031): the latest revision of a footing is shown as STALE when the saved inputs changed after it. Its stored values stay as they are.
    /// Missing data is reported as missing; no value, clause or calculation is invented.
    /// </summary>
    public sealed class ReportBuilder
    {
        private readonly ProjectRepository _repo;
        public ReportBuilder(ProjectRepository repo) { _repo = repo ?? throw new ArgumentNullException(nameof(repo)); }
        private KsdStore Store => _repo.Store;
        public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;
        /// <summary>Hash of the code profile in use, as in the application. Null: the profile each design was calculated with.</summary>
        public string? CurrentProfileHash { get; set; }
        /// <summary>Test hook: replaces the stored revision-record lookup (e.g. to simulate a revision saved before Batch 10).</summary>
        internal Func<string, RevisionRecord?>? RecordSource { get; set; }

        public const string Preliminary = "PRELIMINARY — NOT FOR CONSTRUCTION";
        public const string NotApproved = "VERIFIED — REVISION NOT APPROVED";

        // ------------------------------------------------------------------ check catalogue (presentation order, hand-calculation sequence)
        internal static readonly (string Id, string Title, int Section, string Demand, string Resistance)[] Catalogue =
        {
            ("GT01-BEARING-SLS", "Bearing pressure, SLS allowable-pressure screen", 7, "q_gross,max", "q_allow"),
            ("GT01-BEARING-ULS", "Bearing resistance, ULS effective area", 7, "V_d", "R_d"),
            ("GT01-BEARING-SEISMIC", "Bearing, seismic situation", 7, "V_d", "R_d"),
            ("GT02-SLIDING", "Sliding resistance", 7, "H_d", "R_d"),
            ("AC01-EQU-OVERTURNING", "Overturning (EQU)", 7, "E_dst", "E_stb"),   // R1-T3e: both parts shown; factors in the steps (gamma_G,stb, gamma_Q,stb)
            ("AC01-UPL-UPLIFT", "Uplift", 7, "V_dst", "G_stb+R_d"),
            ("RC03-FLEXURE", "Flexural reinforcement", 8, "m_Ed", "M_Rd"),
            ("RC04-ONE-WAY-SHEAR", "One-way shear", 9, "V_Ed", "V_Rd,c"),
            ("RC06-PUNCHING-FOOTING", "Punching shear at control perimeters", 10, "v_Ed(a*)", "v_Rd(a*)"),
            ("RC07-PUNCHING-FACE", "Punching shear at the loaded face", 10, "v_Ed,0", "v_Rd,max"),
            ("RC12-ANCHORAGE", "Anchorage of bottom bars, starters and laps", 11, "l_bd", "l_avail"),
            ("RC09-INTERFACE-SHEAR", "Interface shear at the support joint", 11, "v_Edi", "v_Rdi"),
            ("RC10-LOCAL-BEARING", "Local bearing under the support", 11, "N_Ed", "F_Rdu"),
            ("RC11-CRACK-WIDTH", "Crack width", 12, "w_k", "w_max"),
            ("RC12-SPACING", "Bar spacing", 12, "", ""),
            ("RC13-REINF-LIMITS", "Reinforcement limits", 12, "", ""),
            ("RC02-COVER", "Concrete cover", 12, "", ""),
            ("GT03-SETTLEMENT", "Settlement", 13, "", ""),
        };

        private static readonly string[] SectionTitles =
        {
            "", "Project information and design basis", "Materials and geotechnical parameters", "Foundation geometry and reinforcement arrangement",
            "Imported actions and load combinations", "Load transfer, foundation weight and backfill", "Soil pressure and contact equilibrium",
            "Bearing resistance and stability", "Flexural reinforcement", "One-way shear", "Punching shear", "Anchorage and interface shear",
            "Crack control and detailing", "Settlement assessment", "Compliance and design summary", "Material quantities",
        };

        // ------------------------------------------------------------------ stored data
        internal sealed class RevisionData
        {
            public RevisionInfo Rev = null!;
            public string FootingRef = "";
            public FoundationType Type;
            public ProjectDocument Doc = null!;
            public string SnapshotSha = "";
            public RevisionRecord? Record;
            public List<StoredResult> Results = new List<StoredResult>();
            public Dictionary<long, IReadOnlyList<StoredDetail>> Details = new Dictionary<long, IReadOnlyList<StoredDetail>>();
            public Dictionary<string, string[]> Parameters = new Dictionary<string, string[]>(StringComparer.Ordinal);
            public string ProfileId = "", ProfileVersion = "";
            public FoundationRecord? Footing => Doc.Foundations.FirstOrDefault(f => f.Ref == FootingRef);
            public StoredResult? Result(string id) => Results.FirstOrDefault(r => r.CheckId == id);
        }

        internal RevisionData Load(string revisionId)
        {
            var rev = Store.GetRevision(revisionId);
            var scope = Store.GetRevisionScope(revisionId) ?? throw new InvalidOperationException($"Revision {revisionId} has no footing scope.");
            var data = new RevisionData { Rev = rev, FootingRef = scope.FootingRef, Type = scope.Type, Record = (RecordSource ?? _repo.GetRevisionRecord)(revisionId) };
            data.Doc = ProjectJson.Deserialize(Store.GetSnapshotPayload(rev.SnapshotId, out var sha));
            data.SnapshotSha = sha;
            data.Results = Store.GetResults(revisionId).ToList();
            foreach (var r in data.Results) data.Details[r.Id] = Store.GetDetails(r.Id);
            var canonical = Store.GetProfileCanonical(rev.ProfileHash) ?? "";
            foreach (var line in canonical.Split('\n'))
            {
                if (line.StartsWith("profile=", StringComparison.Ordinal)) data.ProfileId = line.Substring(8);
                else if (line.StartsWith("version=", StringComparison.Ordinal)) data.ProfileVersion = line.Substring(8);
                else if (line.Contains("|")) { var f = line.Split('|'); data.Parameters[f[0]] = f; }
            }
            return data;
        }

        private static List<CalcStep> ParseTrace(string? json)
        {
            var steps = new List<CalcStep>();
            if (string.IsNullOrWhiteSpace(json)) return steps;
            using (var d = JsonDocument.Parse(json!))
                foreach (var e in d.RootElement.EnumerateArray())
                {
                    var v = e.GetProperty("value").GetDouble();
                    steps.Add(new CalcStep
                    {
                        Symbol = e.GetProperty("symbol").GetString() ?? "", Equation = e.GetProperty("expression").GetString() ?? "", Unit = e.GetProperty("unit").GetString() ?? "",
                        Source = e.GetProperty("source").GetString() ?? "", Value = v.ToString("R", CultureInfo.InvariantCulture), Display = Sig(v),
                    });
                }
            // numerical substitution: values of earlier symbols referred to by each equation (stored values, no recomputation)
            for (int i = 0; i < steps.Count; i++)
            {
                var refs = new List<string>();
                foreach (var prev in steps.Take(i).GroupBy(p => p.Symbol).Select(g => g.Last()))
                    if (prev.Symbol != steps[i].Symbol && Mentions(steps[i].Equation, prev.Symbol) && refs.Count < 6)
                        refs.Add($"{prev.Symbol} = {prev.Display}{(prev.Unit.Length > 0 && prev.Unit != "-" ? " " + prev.Unit : "")}");
                steps[i].Substitution = string.Join("; ", refs);
            }
            return steps;
        }

        internal static bool Mentions(string text, string symbol)
        {
            int at = 0;
            while ((at = text.IndexOf(symbol, at, StringComparison.Ordinal)) >= 0)
            {
                bool before = at == 0 || !IsWord(text[at - 1]);
                int end = at + symbol.Length;
                // a comma ends the symbol only when no subscript follows it ("v_Rdi,0, 0.5…" names v_Rdi,0; "V_Rd,c" does not name V_Rd)
                bool after = end >= text.Length || !IsWord(text[end]) && text[end] != '\''
                             && !(text[end] == ',' && end + 1 < text.Length && IsWord(text[end + 1]));
                if (before && after) return true;
                at = end;
            }
            return false;
        }

        private static bool IsWord(char c) => char.IsLetterOrDigit(c) || c == '_';

        internal static string Sig(double v)
        {
            if (v == 0) return "0";
            double a = Math.Abs(v);
            int digits = Math.Max(0, 3 - (int)Math.Floor(Math.Log10(a)));
            return Math.Round(v, Math.Min(15, digits)).ToString(digits == 0 ? "0" : "0." + new string('#', Math.Min(15, digits)), CultureInfo.InvariantCulture);
        }

        public static string ShortId(string id) => id.Length > 12 ? id.Substring(0, 12) : id;

        /// <summary>Report revision of a multi-revision report: a stable id of the revision set (the full list is in the identification block).</summary>
        internal static string SetId(IEnumerable<string> revisionIds)
        {
            using (var h = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join(",", revisionIds.OrderBy(x => x, StringComparer.Ordinal))));
                return "set-" + string.Concat(bytes.Take(6).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
            }
        }

        private static string R(double? v) => v.HasValue ? v.Value.ToString("R", CultureInfo.InvariantCulture) : "";
        private static string F(double v, string fmt = "0.###") => v.ToString(fmt, CultureInfo.InvariantCulture);

        private static Tone ToneOf(Severity s) => s switch
        {
            Severity.Ok => Tone.Ok, Severity.Caution => Tone.Caution, Severity.Warning => Tone.Warning, Severity.Failure => Tone.Failure, _ => Tone.Normal,
        };

        internal static StatusBadge Overall(RevisionData d, out bool verified)
        {
            if (d.Record == null)
            {
                // legacy revision without record: conservative, from the gated stored statuses only (never a final PASS)
                var st = d.Results.Select(r => StatusPresenter.ParseStored(r.Status)).ToList();
                var under = d.Results.Any(r => StatusPresenter.ParseStored(r.ComputedStatus) == CheckStatus.Fail && StatusPresenter.ParseStored(r.Status) != CheckStatus.Fail);
                verified = false;
                return StatusPresenter.ForVerdict(st.Contains(CheckStatus.Fail) ? CheckStatus.Fail : st.Contains(CheckStatus.Blocked) ? CheckStatus.Blocked : CheckStatus.NotVerified, false, under);
            }
            verified = d.Record.FinalPass;
            return StatusPresenter.ForVerdict(d.Record.Verdict, d.Record.FinalPass, d.Record.AnyUnderlyingFailure);
        }

        // ------------------------------------------------------------------ status against the current inputs (AUD-R1-031)
        /// <summary>Status of a stored design as the reports show it. A design that is not current is never verified.</summary>
        internal sealed class Shown
        {
            public RevisionData D = null!;
            public StatusBadge Badge = null!;
            public bool Verified, Stale;
            /// <summary>"current", or what happened to the design after it was stored.</summary>
            public string Currency = "current";
            public bool Outdated => Currency != "current";
        }

        /// <summary>Same rule as <see cref="ProjectWorkspace.IsStale"/>: the hash of the saved inputs against the hash stored with the design.</summary>
        internal Shown Show(ProjectDocument current, RevisionData d)
        {
            var stored = Overall(d, out var verified); var s = new Shown { D = d, Badge = stored, Verified = verified };
            var f = current.Foundations.FirstOrDefault(x => x.Ref == d.FootingRef);
            bool same = f?.Design != null && f.Design.RevisionId == d.Rev.Id;
            var hash = d.Record != null && d.Record.InputHash.Length > 0 ? d.Record.InputHash : same ? f!.Design!.InputHash : null;
            s.Stale = f != null && hash != null && hash != ProjectWorkspace.InputHash(current, f, CurrentProfileHash ?? d.Rev.ProfileHash);
            if (s.Stale) s.Currency = "SUPERSEDED (STALE): inputs changed after this revision";
            else if (f == null) s.Currency = "SUPERSEDED: the foundation is no longer in the project";
            else if (f.Design == null) s.Currency = "SUPERSEDED: no current design";
            else if (!same) s.Currency = "SUPERSEDED: design changed after this revision";
            if (!s.Outdated) return s;
            bool failed = stored.Severity == Severity.Failure;                      // a calculated failure stays visible
            var label = s.Stale ? StatusPresenter.Stale.Label : "SUPERSEDED - not the current design";
            s.Badge = new StatusBadge(DisplayStatus.Stale, label + (failed ? $" (stored result: {stored.Label})" : ""), failed ? Severity.Failure : Severity.Warning,
                s.Stale ? StatusPresenter.Stale.Explanation : s.Currency + ". The stored result is kept for reference only.", stored.UnderlyingFailure);
            s.Verified = false;
            return s;
        }

        private static void OutdatedBanner(ReportDocument doc, IEnumerable<Shown> shown)
        {
            var all = shown.ToList();
            var stale = all.Where(x => x.Stale).Select(x => x.D.FootingRef).ToList(); var other = all.Where(x => x.Outdated && !x.Stale).Select(x => x.D.FootingRef).ToList();
            if (stale.Count > 0) doc.Banners.Add(new Banner($"STALE DESIGN: {string.Join(", ", stale)}. The inputs changed after the stored design, so the stored results do not apply to the current inputs. Design again, save and export.", Tone.Warning));
            if (other.Count > 0) doc.Banners.Add(new Banner($"SUPERSEDED DESIGN: {string.Join(", ", other)}. The stored revision is not the current design. Save a new design and export.", Tone.Warning));
        }

        /// <summary>As <see cref="ProjectWorkspace.GroupingStale"/>. Records saved before R1-T2d hold no hash: they are stale when a member design is stale or the limit changed.</summary>
        private bool GroupingStale(ProjectDocument current, GroupingRecord g)
        {
            if (g.InputHash != null && g.MemberRefs != null) return g.InputHash != ProjectWorkspace.GroupingHash(current, g.MemberRefs, CurrentProfileHash ?? g.ProfileHash ?? "");
            var latest = _repo.LatestRevisions(); var refs = g.Groups.SelectMany(x => x.Members).ToList();
            return g.MaxMaterialIncrease != current.Grouping.MaxMaterialIncrease || refs.Any(r => latest.TryGetValue(r, out var id) && Show(current, Load(id)).Stale);
        }

        private const string GroupingStaleSuffix = " - STALE: inputs changed after the grouping";

        // ------------------------------------------------------------------ footing report
        public ReportDocument Footing(string revisionId)
        {
            var d = Load(revisionId);
            var rec = d.Record;
            var badge = Overall(d, out var verified); Shown? shown = null;
            // an older revision is a historical record and stays as it was; the latest one stands for the current design
            if (_repo.LatestRevisions().TryGetValue(d.FootingRef, out var latest) && latest == revisionId) { shown = Show(CurrentInputs().Doc, d); badge = shown.Badge; verified = shown.Verified; }
            bool approved = d.Rev.Status == "Approved";
            var doc = NewDocument(ReportKind.Footing, $"Detailed calculation report — footing {d.FootingRef}", d.FootingRef, d.Doc, revisionId);
            doc.Watermark = verified && approved ? null : verified ? NotApproved : Preliminary;
            if (shown != null) OutdatedBanner(doc, new[] { shown });
            Safeguards(doc, d, badge, verified, approved);
            Identification(doc, d);

            var sections = Enumerable.Range(0, 16).Select(i => i == 0 ? null! : new ReportSection(i.ToString(CultureInfo.InvariantCulture), SectionTitles[i])).ToList();
            BasisSection(sections[1], d);
            MaterialsSection(sections[2], d);
            GeometrySection(sections[3], d);
            ActionsSection(sections[4], d);
            LoadTransferSection(sections[5], d);
            PressureSection(sections[6], d);
            foreach (var group in Catalogue.GroupBy(c => c.Section))
                foreach (var c in group) CheckEntry(sections[c.Section], d, c);
            // checks stored but not in the catalogue (future checks): listed in the summary section, never dropped
            foreach (var r in d.Results.Where(x => Catalogue.All(c => c.Id != x.CheckId)))
                CheckEntry(sections[14], d, (r.CheckId, r.CheckId, 14, "", ""));
            FiguresForChecks(sections, d);
            SummarySection(sections[14], d, badge, verified, approved);
            QuantitySection(sections[15], d);
            for (int i = 7; i <= 13; i++) if (sections[i].Blocks.Count == 0) sections[i].Add(new Paragraph("No check of this group is stored in this revision.", Tone.Note));
            sections[14].PageBreakBefore = true;
            doc.Sections.AddRange(sections.Skip(1));
            return doc;
        }

        private ReportDocument NewDocument(ReportKind kind, string title, string subject, ProjectDocument pd, string revision) => new ReportDocument
        {
            Kind = kind, Title = title, Subject = subject, ProjectName = pd.Info.Name, ProjectNumber = pd.Info.Number, ReportRevision = revision, GeneratedUtc = Clock(),
        };

        private static void Safeguards(ReportDocument doc, RevisionData d, StatusBadge badge, bool verified, bool approved)
        {
            var rec = d.Record;
            doc.Banners.Add(new Banner($"Design status: {badge.Label}. {badge.Explanation}", ToneOf(badge.Severity)));
            if (IsTestProfile(d)) doc.Banners.Add(new Banner($"TEST-ONLY CODE PROFILE ({d.ProfileId} v{d.ProfileVersion}): unresolved parameters carry candidate values for numerical verification only. Not a production calculation.", Tone.Failure));
            if (!verified) doc.Banners.Add(new Banner(Preliminary + ": this is not a verified design.", Tone.Failure));
            else if (!approved) doc.Banners.Add(new Banner("All mandatory checks pass on the final basis, but the revision is not approved by the engineer of record.", Tone.Warning));
            if (approved && !verified) doc.Banners.Add(new Banner("The revision RECORD is approved, but the design is NOT VERIFIED. Record approval is not a compliance claim.", Tone.Failure));
            var stat = d.Results.Select(r => (r.CheckId, F: StatusPresenter.ParseStored(r.Status), C: StatusPresenter.ParseStored(r.ComputedStatus ?? r.Status))).ToList();
            var failed = stat.Where(s => s.F == CheckStatus.Fail || s.C == CheckStatus.Fail).Select(s => s.CheckId).ToList();
            if (failed.Count > 0) doc.Banners.Add(new Banner("CALCULATED FAILURE: " + string.Join(", ", failed) + (stat.Any(s => s.C == CheckStatus.Fail && s.F != CheckStatus.Fail) ? " (including failures under a formal BLOCKED / NOT VERIFIED status)" : ""), Tone.Failure));
            var blocked = stat.Where(s => s.F == CheckStatus.Blocked).Select(s => s.CheckId).ToList();
            if (blocked.Count > 0) doc.Banners.Add(new Banner("BLOCKED: " + string.Join(", ", blocked), Tone.Warning));
            var nv = stat.Where(s => s.F == CheckStatus.NotVerified).Select(s => s.CheckId).ToList();
            if (nv.Count > 0) doc.Banners.Add(new Banner("NOT VERIFIED: " + string.Join(", ", nv), Tone.Caution));
            var unsupported = d.Results.Where(r => StatusPresenter.Explain(StatusPresenter.ParseStored(r.Status), StatusPresenter.ParseStored(r.ComputedStatus ?? r.Status), r.Reason).Category == ExplanationCategory.UnsupportedR1).Select(r => r.CheckId).ToList();
            if (unsupported.Count > 0) doc.Banners.Add(new Banner("UNSUPPORTED ENGINEERING CONDITION (outside the R1 calculation scope): " + string.Join(", ", unsupported), Tone.Failure));
            var unresolved = d.Results.SelectMany(r => Split(r.UnresolvedParameters)).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            var provisional = d.Results.SelectMany(r => Split(r.ProvisionalParameters)).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (unresolved.Count + provisional.Count > 0)
                doc.Banners.Add(new Banner($"UNVERIFIED CODE PARAMETERS: unresolved {(unresolved.Count == 0 ? "none" : string.Join(", ", unresolved))}; provisional {(provisional.Count == 0 ? "none" : string.Join(", ", provisional))}.", Tone.Warning));
            if (rec != null && !rec.ImportComplete) doc.Banners.Add(new Banner("INCOMPLETE ETABS IMPORT: " + string.Join(" | ", rec.ImportFindings), Tone.Failure));
            if (rec != null && rec.Source == DesignSource.Sizing && rec.Outcome == SizingOutcome.SearchIncomplete) doc.Banners.Add(new Banner("SEARCH INCOMPLETE: the evaluation budget ran out before a feasible candidate was found.", Tone.Warning));
            if (rec != null && rec.Source == DesignSource.Sizing && !rec.OptimalityEstablished) doc.Banners.Add(new Banner("OPTIMALITY NOT ESTABLISHED for this sizing result.", Tone.Caution));
            if (rec != null && rec.Source == DesignSource.Manual) doc.Banners.Add(new Banner("Manual design: dimensions and bars entered by the engineer, checked but not optimized.", Tone.Note));
            if (rec == null) doc.Banners.Add(new Banner("Revision saved before Batch 10: load-transfer, contact and quantity records are not stored; those sections state 'not stored'.", Tone.Warning));
        }

        private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? "(not entered)" : s!;

        private static IEnumerable<string> Split(string s) => (s ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);

        private void Identification(ReportDocument doc, RevisionData d)
        {
            var t = d.Results.Count > 0 ? Store.Trace(d.Results[0].Id) : null;
            doc.Identification.AddRange(new[]
            {
                new KeyValue("Project", $"{d.Doc.Info.Name} {d.Doc.Info.Number}".Trim()),
                new KeyValue("Client / engineer", $"{Or(d.Doc.Info.Client)} / {Or(d.Doc.Info.Engineer)}"),
                new KeyValue("Foundation", $"{d.FootingRef} ({d.Type})"),
                new KeyValue("Calculation revision", $"{d.Rev.Id} ({d.Rev.Status}{(d.Rev.ApprovedBy != null ? ", approved by " + d.Rev.ApprovedBy : "")}{(d.Rev.ParentId != null ? ", parent " + d.Rev.ParentId : "")})"),
                new KeyValue("Code profile", $"{d.ProfileId} v{d.ProfileVersion}, hash {d.Rev.ProfileHash}"),
                new KeyValue("Input snapshot", $"{d.Rev.SnapshotId}, SHA-256 {d.SnapshotSha}"),
                new KeyValue("Engine version", d.Rev.EngineVersion),
                new KeyValue("Check-definition registry", d.Results.Select(r => r.DefinitionRegistryVersion).FirstOrDefault(v => v != null) ?? "(not recorded)"),
                new KeyValue("Revision record", d.Record == null ? "not stored (legacy revision)" : $"saved {d.Record.SavedUtc:u}"),
            });
            if (t != null && t.ProfileHash != d.Rev.ProfileHash) doc.Identification.Add(new KeyValue("Warning", "trace profile hash differs from the revision profile hash"));
        }

        /// <summary>R1 limitation (PO decision 2026-12-29 19:20): boundary-line input and checks are deferred to R2.</summary>
        public const string BoundaryLimitation = "Property and boundary lines are not checked in this version; footings are centred under their columns.";

        private static void BasisSection(ReportSection s, RevisionData d)
        {
            var rec = d.Record;
            var kv = new KeyValueBlock()
                .Add("Foundation type", d.Type == FoundationType.F01 ? "F01 isolated column footing" : "F02 isolated rectangular wall footing")
                .Add("Code profile", $"{d.ProfileId} v{d.ProfileVersion}")
                .Add("Code-parameter verification", ParameterSummary(d))
                .Add("Units", "kN, kN·m, m (geometry and coordinates), mm (sections and bars), kPa (pressures), MPa (stresses)")
                .Add("Actions", "ETABS support reactions transferred to the founding plane as actions on the footing (Batch 06); structural action excludes foundation weight, backfill and surcharge (added by KSD)")
                .Add("Net-pressure convention", d.Doc.Settings.Geotechnical.NetConvention.ToString())
                .Add("Design source", rec == null ? d.Footing?.Design?.Source.ToString() ?? "(not stored)" : rec.Source + (rec.GroupId != null ? $" (group {rec.GroupId})" : ""))
                .Add("Sizing outcome", rec?.Outcome == null ? "not sized automatically" : $"{rec.Outcome}; optimality {(rec.OptimalityEstablished ? "established" : "NOT established")}; {rec.PipelineEvaluations} of {rec.EvaluationBudget} evaluations")
                .Add("Applicability rules", rec?.ApplicabilityVersion ?? "(not stored)")
                .Add("Decision basis", "All decisions use the stored unrounded values; displayed values are rounded to 4 significant figures.");
            s.Add(kv);
            if (rec != null && rec.DesignMessages.Count > 0) s.Add(new Paragraph("Design messages: " + string.Join(" | ", rec.DesignMessages), Tone.Note));
            s.Add(new Paragraph(BoundaryLimitation, Tone.Note));   // PO decision 2026-12-29 19:20 (R1 disclosure; checks deferred to R2)
            s.Add(new Paragraph("KSD performs no settlement calculation in R1, no punching with partial base contact, off-centre columns or wall ends, and no seismic capacity design beyond the declared basis; such conditions are reported as BLOCKED or NOT VERIFIED, never as completed checks.", Tone.Note));
        }

        internal static bool IsTestProfile(RevisionData d) =>
            d.ProfileVersion.IndexOf("test", StringComparison.OrdinalIgnoreCase) >= 0 || d.Parameters.Values.Any(f => f.Length > 7 && f[7].IndexOf("TEST ONLY", StringComparison.OrdinalIgnoreCase) >= 0);

        private static string ParameterSummary(RevisionData d)
        {
            int n = d.Parameters.Count, nul = d.Parameters.Values.Count(f => f.Length > 2 && f[2] == "null"), ver = d.Parameters.Values.Count(f => f.Length > 6 && f[6] == "ControlledVerified");
            return n == 0 ? "stored profile text not available" : $"{n} parameters: {ver} controlled-verified, {nul} pending (null), {n - ver - nul} other (project input, observed or provisional sources)";
        }

        private static void MaterialsSection(ReportSection s, RevisionData d)
        {
            var st = d.Doc.Settings; var g = st.Geotechnical;
            s.Add(new Heading("Materials"));
            s.Add(new KeyValueBlock().Add("Concrete f_ck", $"{F(d.Record?.FckMPa ?? st.FckMPa)} MPa").Add("Concrete unit weight γ_c", $"{F(st.ConcreteUnitWeight)} kN/m³ ({st.ConcreteUnitWeightSource})")
                .Add("Reinforcement", "properties from the code profile (table below)"));
            var used = d.Results.SelectMany(r => Split(r.RequiredParameters)).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            var t = new TableBlock { Title = "Code-profile parameters used by the stored checks" }.Columns(("Id", 0.6), ("Parameter", 3), ("Value", 1), ("Unit", 0.7), ("Clause", 2.2), ("Source / status", 2.2));
            foreach (var id in used)
            {
                if (!d.Parameters.TryGetValue(id, out var f)) { t.Row(Tone.Warning, id, "(not in the stored profile)", "", "", "", ""); continue; }
                bool nul = f.Length > 2 && f[2] == "null";
                t.Row(nul ? Tone.Warning : f[6] == "ControlledVerified" ? Tone.Normal : Tone.Caution, f[0], f[1], nul ? "pending (null)" : f[2], f[3], (f[4] + " " + f[5]).Trim(), f[6]);
            }
            if (used.Count == 0) t.Note = "No required parameters recorded.";
            s.Add(t);
            s.Add(new Heading("Geotechnical parameters (engineer input with provenance)"));
            s.Add(new KeyValueBlock()
                .Add("Allowable bearing pressure (SLS screen)", g.AllowablePressureKPa.HasValue ? $"{F(g.AllowablePressureKPa.Value)} kPa, basis {g.AllowableBasis}, source: {g.AllowableSource ?? "(none)"}" : "NOT ENTERED")
                .Add("ULS design bearing resistance q_Rd", g.UlsDesignBearingResistanceKPa.HasValue ? $"{F(g.UlsDesignBearingResistanceKPa.Value)} kPa" : "NOT ENTERED")
                .Add("Design interface friction tan δ_d", g.DesignInterfaceFrictionTanDelta.HasValue ? F(g.DesignInterfaceFrictionTanDelta.Value) : "NOT ENTERED")
                .Add("Backfill unit weight", $"{F(st.BackfillUnitWeight)} kN/m³{(st.BackfillSaturatedUnitWeight.HasValue ? $", saturated {F(st.BackfillSaturatedUnitWeight.Value)}" : "")}")
                .Add("Groundwater", st.WaterTableDepthM.HasValue ? $"{F(st.WaterTableDepthM.Value)} m below ground, γ_w {F(st.WaterUnitWeight ?? 0)} kN/m³" : "below the influence zone (engineer declaration)")
                .Add("Surcharge", $"{F(st.SurchargeKPa)} kPa")
                .Add("Settlement basis", $"{g.SettlementBasis}{(g.DeclaredSettlementMm.HasValue ? $", s = {F(g.DeclaredSettlementMm.Value)} mm" : "")}{(g.AllowableSettlementMm.HasValue ? $", allowable {F(g.AllowableSettlementMm.Value)} mm" : "")}{(g.SettlementProvenance != null ? " (" + g.SettlementProvenance + ")" : "")}"));
        }

        private const string ThinnerTitle = "Allow thinner footing (outside analytical domain)";
        private const string ThinnerNote = "Sizing may choose overhang/h > 2.0; the pressure-dependent checks are then NOT VERIFIED (FEM required).";

        private static void GeometrySection(ReportSection s, RevisionData d)
        {
            var r = d.Record;
            if (r == null)
            {
                var des = d.Footing?.Design;
                s.Add(new Paragraph("Revision record not stored: geometry from the input snapshot only; figures are not generated.", Tone.Warning));
                if (des != null) s.Add(new KeyValueBlock().Add("L × B × h", $"{F(des.LMm)} × {F(des.BMm)} × {F(des.ThicknessMm)} mm").Add("Bottom bars", $"X {des.BarsX}, Y {des.BarsY}"));
                return;
            }
            s.Add(new KeyValueBlock()
                .Add("Plan L × B", $"{F(r.LMm)} × {F(r.BMm)} mm").Add("Thickness h", $"{F(r.ThicknessMm)} mm")
                .Add("Founding depth / level", $"{F(r.FoundingDepthM)} m below ground; founding plane z = {F(r.FoundingLevelZ)} m")
                .Add(r.Type == FoundationType.F01 ? "Column" : "Wall", $"{F(r.SupportCxM * 1000)} × {F(r.SupportCyM * 1000)} mm at ({F(r.SupportX0M * 1000)}, {F(r.SupportY0M * 1000)}) mm from the footing centre")
                .Add("Position", $"X = {F(r.X)} m, Y = {F(r.Y)} m, rotation {F(r.RotationDeg)}°")
                .Add("Bottom bars spanning X", $"{r.BarCountX} T{F(r.BarsX.DiameterMm)} @ {F(r.BarsX.SpacingMm)} mm, length {F(r.BarLengthXMm)} mm")
                .Add("Bottom bars spanning Y", $"{r.BarCountY} T{F(r.BarsY.DiameterMm)} @ {F(r.BarsY.SpacingMm)} mm, length {F(r.BarLengthYMm)} mm")
                .Add("Layer order", $"{r.OuterLayer} bars in the outer (lowest) layer").Add("Nominal bottom cover", $"{F(r.CoverMm)} mm"));
            if (d.Footing?.ThinnerFootingAllowed == true)
                s.Add(new KeyValueBlock().Add(ThinnerTitle, $"DECLARED by {d.Footing.ThinnerFooting!.Engineer} ({d.Footing.ThinnerFooting.DeclaredUtc:yyyy-MM-dd}). Reason: {d.Footing.ThinnerFooting.Reason}. {ThinnerNote}"));
            s.Add(new FigureBlock("plan", $"Plan of {r.FootingRef}: dimensions, support and the bottom bar arrangement (generated from the stored revision geometry).", Figures.Plan(r)));
            var dx = RcD(d, "X"); var dy = RcD(d, "Y");
            s.Add(new FigureBlock("sections", "Sections: thickness, support, ground level, bottom layers in their order, cover and effective depths (d from the stored RC03 traces).", Figures.Sections(r, dx, dy)));
        }

        /// <summary>Effective depth per direction from the stored RC03 detail traces (d of the bars spanning that direction).</summary>
        private static double? RcD(RevisionData d, string dir)
        {
            var res = d.Result("RC03-FLEXURE"); if (res == null) return null;
            foreach (var det in d.Details[res.Id].Where(x => x.Location.StartsWith(dir, StringComparison.Ordinal)))
            {
                var tv = new TraceValues(ParseTrace(det.TraceJson));
                if (tv["d"].HasValue) return tv["d"];
            }
            return null;
        }

        private static void ActionsSection(ReportSection s, RevisionData d)
        {
            var f = d.Footing;
            if (f == null) { s.Add(new Paragraph("Footing not found in the input snapshot.", Tone.Failure)); return; }
            var t = new TableBlock { Title = "Combinations imported and confirmed (actions on the footing at the founding plane, footing axes)" }
                .Columns(("Combination", 1.4), ("Situation", 0.9), ("γ_G", 0.6), ("γ_Q", 0.6), ("γ_u", 0.6), ("Fx kN", 0.9), ("Fy kN", 0.9), ("Fz kN", 1), ("Mx kN·m", 1), ("My kN·m", 1), ("Mz kN·m", 0.9), ("Confirmed by", 1.1));
            foreach (var c in f.Combinations)
                t.Row(c.Id, c.Situation == DesignSituation.SLS ? $"SLS ({c.SlsType switch { SlsCombinationType.QuasiPermanent => "quasi-permanent", SlsCombinationType.Characteristic => "characteristic", SlsCombinationType.Frequent => "frequent", _ => "type not declared" }})" : c.Situation.ToString(), F(c.PermanentFactor), F(c.SurchargeFactor), F(c.UpliftFactor), F(c.Fx, "0.0"), F(c.Fy, "0.0"), F(c.Fz, "0.0"), F(c.Mx, "0.0"), F(c.My, "0.0"), F(c.Mz, "0.0"), c.ConfirmedBy);
            t.Note = "Sign convention: Fz < 0 is compression on the footing. Unrounded values are stored in the input snapshot.";
            s.Add(t);
            s.Add(new KeyValueBlock().Add("Stem weight (support concrete between slab top and ground level)", d.Doc.Settings.ReactionsIncludeStemWeight switch
                { true => "declared as included in the support reactions", false => "not in the support reactions: added by KSD", _ => "NOT DECLARED (open item, CI-10)" }));
            bool gk = f.ColumnPermanentKN.HasValue && !string.IsNullOrWhiteSpace(f.ColumnPermanentSource);
            s.Add(new KeyValueBlock().Add("Permanent part of the support force G_k", gk ? $"{F(f.ColumnPermanentKN!.Value)} kN (characteristic, compression +). Source: {f.ColumnPermanentSource}"
                : "NOT DECLARED: the minimum normal force at the joint is not known (RC09 and RC10)"));
            var split = d.Record?.Loads.Where(l => l.PermanentPartKN.HasValue).ToList() ?? new List<LoadRecord>();
            if (split.Count > 0)
            {
                var sp = new TableBlock { Title = "Minimum normal force at the support–footing joint (declared G_k)" }
                    .Columns(("Combination", 1.4), ("N kN", 1), ("γ_G", 0.6), ("G_k kN", 1), ("N_var kN", 1), ("N_min kN", 1), ("Finding", 2.4));
                foreach (var l in split)
                    sp.Row(l.VariablePartKN < 0 ? Tone.Warning : Tone.Normal, l.CombinationId, F(l.ColumnForceKN ?? 0, "0.0"), F(l.PermanentFactor ?? 0), F(l.PermanentPartKN!.Value, "0.0"), F(l.VariablePartKN ?? 0, "0.0"),
                        F(l.MinimumForceKN ?? 0, "0.0"), l.VariablePartKN < 0 ? "WARNING: N_var < 0" : "");
                sp.Note = "N_var = N − γ_G·G_k; N_min = min(1, γ_G)·G_k + min(0, N_var). " + string.Join(". ", split.SelectMany(l => l.PermanentPartFindings).Distinct()) + ".";
                s.Add(sp);
            }
            var imp = d.Doc.Imports.LastOrDefault();
            if (imp != null)
                s.Add(new KeyValueBlock().Add("ETABS source", $"{imp.Program} {imp.ProgramVersion}, model {imp.ModelPath}, units {imp.PresentUnits}, locked {imp.Locked}")
                    .Add("Origin", imp.Origin + (imp.Origin == "simulated" ? " (SIMULATED data, not a live ETABS extraction)" : ""))
                    .Add("Snapshot SHA-256", imp.SnapshotSha256 ?? "").Add("Model file hash before / after", $"{imp.FileSha256Before ?? "(none)"} / {imp.FileSha256After ?? "(none)"}")
                    .Add("Captured / imported", $"{imp.CapturedUtc:u} / {imp.ImportedUtc:u}"));
            else s.Add(new Paragraph("No ETABS import provenance stored: combinations were entered manually.", Tone.Note));
            if (imp != null && imp.UnmappedCombinations.Count > 0)
                s.Add(new KeyValueBlock().Add("Source combinations NOT used for this design", $"{string.Join(", ", imp.UnmappedCombinations)}. Acknowledged by {imp.UnmappedAcknowledgedBy}" + (imp.UnmappedAcknowledgedUtc.HasValue ? $" ({imp.UnmappedAcknowledgedUtc:yyyy-MM-dd})" : "")));
            if (!f.ImportComplete) s.Add(new BannerBlock("Import incomplete: " + string.Join(" | ", f.ImportFindings), Tone.Failure));
        }

        private static void LoadTransferSection(ReportSection s, RevisionData d)
        {
            var r = d.Record;
            if (r == null) { s.Add(new Paragraph("Load-transfer record not stored for this revision (saved before Batch 10).", Tone.Warning)); return; }
            var t = new TableBlock { Title = "Design vertical contributions per combination" }.Columns(("Combination", 1.2), ("Contribution", 2.6), ("Characteristic kN", 1.2), ("Factor", 0.8), ("Design kN", 1.1), ("In resultant", 0.9));
            foreach (var l in r.Loads)
                foreach (var c in l.Contributions) t.Row(l.CombinationId, c.Name, F(c.CharacteristicKN, "0.00"), F(c.Factor), F(c.DesignKN, "0.00"), c.AddedToResultant ? "yes" : "no (already in the structural action)");
            s.Add(t);
            var u = new TableBlock { Title = "Effective resultant at the founding plane" }.Columns(("Combination", 1.2), ("Situation", 0.9), ("ΣV kN", 1), ("Uplift kN", 0.9), ("u base kPa", 0.9), ("N' kN", 1), ("Resultant x, y (m)", 1.4), ("Hx, Hy kN", 1.2), ("Valid", 0.6));
            foreach (var l in r.Loads)
                u.Row(l.Valid ? Tone.Normal : Tone.Failure, l.CombinationId, l.Situation, F(l.TotalVerticalKN, "0.00"), F(l.UpliftKN, "0.00"), F(l.BaseWaterPressureKPa, "0.00"), F(l.EffectiveVerticalKN, "0.00"),
                    $"{F(l.ResultantX, "0.0000")}, {F(l.ResultantY, "0.0000")}", $"{F(l.HxKN, "0.0")}, {F(l.HyKN, "0.0")}", l.Valid ? "yes" : "NO: " + l.Detail);
            s.Add(u);
            var asm = r.Loads.SelectMany(l => l.Assumptions).Distinct().ToList();
            if (asm.Count > 0) s.Add(new Paragraph("Assumptions: " + string.Join(" | ", asm), Tone.Note));
        }

        private static void PressureSection(ReportSection s, RevisionData d)
        {
            var r = d.Record;
            if (r == null) { s.Add(new Paragraph("Contact record not stored for this revision.", Tone.Warning)); return; }
            var t = new TableBlock { Title = "Rigid-base contact solution per combination" }.Columns(("Combination", 1.2), ("Contact", 1.6), ("Fraction", 0.8), ("p'max kPa", 0.9), ("p'min kPa", 0.9), ("Gross max kPa", 1), ("Gross avg kPa", 1), ("Net max kPa", 0.9));
            foreach (var l in r.Loads)
                t.Row((l.ContactFraction ?? 1) < 1 ? Tone.Caution : Tone.Normal, l.CombinationId, l.ContactStatus ?? "(none)", l.ContactFraction.HasValue ? F(l.ContactFraction.Value, "0.0000") : "",
                    l.MaxPressureKPa.HasValue ? F(l.MaxPressureKPa.Value, "0.00") : "", l.MinPressureKPa.HasValue ? F(l.MinPressureKPa.Value, "0.00") : "", F(l.GrossMaxKPa, "0.00"), F(l.GrossAverageKPa, "0.00"), l.NetMaxKPa.HasValue ? F(l.NetMaxKPa.Value, "0.00") : "");
            s.Add(t);
            if (r.OverhangRatio.HasValue)
                s.Add(new KeyValueBlock().Add("Analytical domain (gate 5)", $"overhang/h = {F(r.OverhangRatio.Value, "0.###")}: {r.DomainNote}"));
            foreach (var id in new[] { "GT01-BEARING-SLS", "GT01-BEARING-ULS" })
            {
                var row = r.Rows.FirstOrDefault(x => x.CheckId == id);
                var load = row == null ? null : r.Loads.FirstOrDefault(l => l.CombinationId == row.GoverningLoadCase);
                if (load != null) s.Add(new FigureBlock("pressure-" + load.CombinationId, $"Effective contact pressure and compression-contact region, combination {load.CombinationId} (governing for {id}); engine coefficients p = A + Bx·x + By·y.", Figures.SoilPressure(r, load)));
            }
        }

        private static void CheckEntry(ReportSection s, RevisionData d, (string Id, string Title, int Section, string Demand, string Resistance) c)
        {
            var res = d.Result(c.Id);
            if (res == null)
            {
                s.Add(new Paragraph($"{c.Id} ({c.Title}): not evaluated in this revision (no stored record).", Tone.Note));
                return;
            }
            var formal = StatusPresenter.ParseStored(res.Status); var computed = StatusPresenter.ParseStored(res.ComputedStatus ?? res.Status);
            if (formal == CheckStatus.NotApplicable)
            {
                s.Add(new Paragraph($"{c.Id} ({c.Title}): NOT APPLICABLE. {res.Reason}", Tone.Note));
                return;
            }
            var badge = StatusPresenter.ForCheck(formal, computed, false);
            var details = d.Details.TryGetValue(res.Id, out var dl) ? dl : Array.Empty<StoredDetail>();
            var gov = details.FirstOrDefault(x => x.Governing);
            var steps = ParseTrace(res.TraceJson ?? gov?.TraceJson);
            var tv = new TraceValues(steps);
            CheckDefinitionRegistry.Controlled.TryGet(c.Id, out var def);
            var b = new CalcBlock
            {
                CheckId = c.Id, Title = c.Title, Clause = string.IsNullOrEmpty(res.ClauseRef) ? def?.ClauseRef ?? "(no clause recorded)" : res.ClauseRef,
                Method = def?.Metadata?.Method ?? "", Acceptance = def?.Metadata?.Acceptance ?? "", Applicability = def?.Metadata?.Applicability ?? "",
                Formal = res.Status, Computed = res.ComputedStatus ?? res.Status, StatusLabel = badge.Label, Tone = ToneOf(badge.Severity), UnderlyingFailure = badge.UnderlyingFailure,
                Utilization = R(res.Utilization), UtilizationRounded = res.Utilization.HasValue ? res.Utilization.Value.ToString("0.000", CultureInfo.InvariantCulture) : "",
                GoverningCase = res.LoadCaseId ?? gov?.LoadCaseId ?? "", Location = res.Location ?? gov?.Location ?? "", Reason = res.Reason,
                Action = StatusPresenter.Explain(formal, computed, res.Reason).Action, Steps = steps,
                UnresolvedParameters = Split(res.UnresolvedParameters).Select(p => d.Parameters.TryGetValue(p, out var f) ? $"{p} {f[1]}" : p).ToList(),
                ProvisionalParameters = Split(res.ProvisionalParameters).Select(p => d.Parameters.TryGetValue(p, out var f) ? $"{p} {f[1]}" : p).ToList(),
            };
            var dem = c.Demand.Length > 0 ? steps.LastOrDefault(x => x.Symbol == c.Demand) : null;
            var resi = c.Resistance.Length > 0 ? steps.LastOrDefault(x => x.Symbol == c.Resistance) : null;
            b.Demand = dem == null ? "" : $"{dem.Symbol} = {dem.Display} {dem.Unit}".Trim();
            b.Resistance = resi == null ? "" : $"{resi.Symbol} = {resi.Display} {resi.Unit}".Trim();
            if (details.Count > 1)
            {
                var t = new TableBlock { Title = "All evaluated combinations and locations" }.Columns(("Combination", 1.1), ("Location", 3), ("Computed status", 1.1), ("U (unrounded)", 1.9), ("Governing", 0.7));
                foreach (var x in details)
                    t.Row(x.ComputedStatus == "FAIL" ? Tone.Failure : x.Governing ? Tone.Note : Tone.Normal, x.LoadCaseId, x.Location, x.ComputedStatus, R(x.Utilization), x.Governing ? "yes" : "");
                b.Locations = t;
            }
            s.Add(b);
        }

        private static void FiguresForChecks(List<ReportSection> sections, RevisionData d)
        {
            var r = d.Record; if (r == null) return;
            // RC04 sections and RC06 perimeter (only where computed)
            var rc04 = new List<(string, double, string)>();
            var res4 = d.Result("RC04-ONE-WAY-SHEAR");
            if (res4 != null && StatusPresenter.ParseStored(res4.Status) != CheckStatus.NotApplicable)
                foreach (var det in d.Details[res4.Id])
                {
                    var tv = new TraceValues(ParseTrace(det.TraceJson));
                    if (tv["x_cr"].HasValue && det.ComputedStatus != "BLOCKED") rc04.Add((det.Location, tv["x_cr"]!.Value, det.ComputedStatus));
                }
            (double, double, string)? rc06 = null; int type6 = 0, fx6 = 0, fy6 = 0; string note = "check not stored";
            var res6 = d.Result("RC06-PUNCHING-FOOTING");
            if (res6 != null)
            {
                var gov = d.Details[res6.Id].FirstOrDefault(x => x.Governing);
                var tv = new TraceValues(ParseTrace(res6.TraceJson ?? gov?.TraceJson));
                var comp = res6.ComputedStatus ?? res6.Status;
                if (tv["a*"].HasValue && tv["u(a*)"].HasValue && comp != "BLOCKED") { rc06 = (tv["a*"]!.Value, tv["u(a*)"]!.Value, comp); type6 = (int)(tv["perimeter_type"] ?? 0); fx6 = (int)(tv["facing_x"] ?? 0); fy6 = (int)(tv["facing_y"] ?? 0); }
                else note = $"RC06 is {res6.Status} ({comp}): {res6.Reason}";
            }
            var sec = d.Type == FoundationType.F01 || rc04.Count > 0 || rc06.HasValue ? sections[9] : sections[9];
            sec.Add(new FigureBlock("critical-sections", "Critical sections in plan: RC04 one-way shear sections at d from the support face and the RC06 governing punching perimeter (from the stored traces; checks that were not computed are not drawn).", Figures.CriticalSections(r, rc04, rc06, note, type6, fx6, fy6)));
            // anchorage
            var res12 = d.Result("RC12-ANCHORAGE");
            if (res12 != null)
            {
                var gov = d.Details[res12.Id].FirstOrDefault(x => x.Governing);
                var tv = new TraceValues(ParseTrace(res12.TraceJson ?? gov?.TraceJson));
                var comp = res12.ComputedStatus ?? res12.Status;
                if (tv["l_bd"].HasValue && tv["projection"].HasValue && tv["x"].HasValue && tv["l_avail"].HasValue && comp != "BLOCKED")
                    sections[11].Add(new FigureBlock("anchorage", $"Anchorage geometry of the governing bottom bars ({gov?.Location}): stored x, available and required anchorage lengths.", Figures.Anchorage(r, tv, comp, gov?.Location ?? "")));
                else sections[11].Add(new Paragraph($"Anchorage figure not generated: RC12 governing record has no computed anchorage geometry ({comp}).", Tone.Note));
            }
        }

        private void SummarySection(ReportSection s, RevisionData d, StatusBadge badge, bool verified, bool approved)
        {
            s.Add(new BannerBlock($"{badge.Label} — {badge.Explanation}", ToneOf(badge.Severity)));
            var t = new TableBlock { Title = "Compliance summary (formal status after the code-profile gate; computed status underneath)" }
                .Columns(("Check", 1.8), ("Formal", 1), ("Computed", 1), ("U (unrounded)", 1.9), ("Governing combination", 1.1), ("Location", 2.2), ("Action required", 2.6));
            foreach (var r in d.Results)
            {
                var f = StatusPresenter.ParseStored(r.Status); var c = StatusPresenter.ParseStored(r.ComputedStatus ?? r.Status);
                var bd = StatusPresenter.ForCheck(f, c, false);
                t.Row(ToneOf(bd.Severity), r.CheckId, r.Status, r.ComputedStatus ?? r.Status, R(r.Utilization), r.LoadCaseId ?? "", r.Location ?? "", StatusPresenter.Explain(f, c, r.Reason).Action);
            }
            s.Add(t);
            var under = d.Results.Where(r => StatusPresenter.ParseStored(r.ComputedStatus) == CheckStatus.Fail && StatusPresenter.ParseStored(r.Status) != CheckStatus.Fail).ToList();
            foreach (var u in under) s.Add(new BannerBlock($"{u.CheckId}: formally {u.Status}, but the calculation FAILS (U = {R(u.Utilization)} at {u.Location}). The design is inadequate regardless of the open items.", Tone.Failure));
            if (d.Record != null && d.Record.SummaryReasons.Count > 0) s.Add(new Paragraph("Summary reasons: " + string.Join(" | ", d.Record.SummaryReasons), Tone.Note));
            var cs = Store.GetComplianceSummary(d.Rev.Id, null);
            s.Add(new KeyValueBlock().Add("Stored compliance counts", $"{cs.Total} checks: {cs.Pass} PASS, {cs.Fail} FAIL, {cs.Blocked} BLOCKED, {cs.NotVerified} NOT VERIFIED, {cs.NotApplicable} N/A")
                .Add("Revision record status", d.Rev.Status + (d.Rev.ApprovedBy != null ? " by " + d.Rev.ApprovedBy : ""))
                .Add("Approval meaning", KsdStore.ApprovalMeaning)
                .Add("Design statement", verified && approved ? "Verified design, approved revision." : verified ? "Verified design; revision not approved." : "NOT A VERIFIED DESIGN — NOT FOR CONSTRUCTION."));
        }

        private static void QuantitySection(ReportSection s, RevisionData d)
        {
            var r = d.Record;
            if (r == null) { s.Add(new Paragraph("Quantities not stored for this revision.", Tone.Warning)); return; }
            s.Add(new KeyValueBlock().Add("Concrete V_c = L·B·h", $"{F(r.ConcreteM3, "0.000")} m³")
                .Add("Bottom bars X", $"{r.BarCountX} × T{F(r.BarsX.DiameterMm)}, {F(r.BarLengthXMm)} mm each")
                .Add("Bottom bars Y", $"{r.BarCountY} × T{F(r.BarsY.DiameterMm)}, {F(r.BarLengthYMm)} mm each")
                .Add("Reinforcement mass", $"{F(r.SteelKg, "0.0")} kg (straight bars, 0.00617·φ² kg/m; no laps, bends or starters; ALG-C36)"));
        }

        // ------------------------------------------------------------------ project-level reports
        private (ProjectDocument Doc, string Sha, string SnapshotId) CurrentInputs()
        {
            var id = Store.GetCurrentSnapshotId(_repo.ProjectId, ProjectRepository.ProjectKind) ?? throw new InvalidOperationException("Project has no saved input snapshot.");
            var doc = ProjectJson.Deserialize(Store.GetSnapshotPayload(id, out var sha));
            return (doc, sha, id);
        }

        private List<RevisionData> Latest(ProjectDocument doc) =>
            _repo.LatestRevisions().Where(kv => doc.Foundations.Any(f => f.Ref == kv.Key)).OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => Load(kv.Value)).ToList();

        private static void ProjectIdentification(ReportDocument doc, ProjectDocument pd, string sha, string snapshotId, IReadOnlyList<RevisionData> revs)
        {
            doc.Identification.Add(new KeyValue("Project", $"{pd.Info.Name} {pd.Info.Number}".Trim()));
            doc.Identification.Add(new KeyValue("Client / engineer", $"{Or(pd.Info.Client)} / {Or(pd.Info.Engineer)}"));
            doc.Identification.Add(new KeyValue("Current input snapshot", $"{snapshotId}, SHA-256 {sha}"));
            doc.Identification.Add(new KeyValue("Code profile hash(es)", string.Join(", ", revs.Select(r => r.Rev.ProfileHash).Distinct())));
            doc.Identification.Add(new KeyValue("Engine version(s)", string.Join(", ", revs.Select(r => r.Rev.EngineVersion).Distinct())));
            var test = revs.Where(IsTestProfile).Select(r => r.FootingRef).ToList();
            if (test.Count > 0) doc.Banners.Add(new Banner("TEST-ONLY CODE PROFILE used for " + string.Join(", ", test) + ": candidate parameter values for numerical verification only. Not a production calculation.", Tone.Failure));
            doc.Identification.Add(new KeyValue("Report revision (revision set)", SetId(revs.Select(r => r.Rev.Id))));
            doc.Identification.Add(new KeyValue("Calculation revisions", string.Join(", ", revs.Select(r => $"{r.FootingRef}: {r.Rev.Id}"))));
        }

        public ReportDocument ProjectSummary()
        {
            var (pd, sha, sid) = CurrentInputs();
            var revs = Latest(pd);
            var doc = NewDocument(ReportKind.ProjectSummary, "Foundation design summary", pd.Info.Name, pd, SetId(revs.Select(r => r.Rev.Id)));
            ProjectIdentification(doc, pd, sha, sid, revs);
            var shown = revs.Select(r => Show(pd, r)).ToList();
            var badges = shown.Select(s => (r: s.D, b: s.Badge, v: s.Verified, approved: s.D.Rev.Status == "Approved")).ToList();
            bool allVerified = badges.Count > 0 && badges.All(x => x.v && x.approved) && pd.Foundations.All(f => revs.Any(r => r.FootingRef == f.Ref));
            doc.Watermark = allVerified ? null : Preliminary;
            int nVer = badges.Count(x => x.v);
            doc.Banners.Add(new Banner($"{pd.Foundations.Count} foundation(s); {revs.Count} with a stored revision; {nVer} verified; {badges.Count(x => x.b.Severity == Severity.Failure)} with calculated failures.", nVer == pd.Foundations.Count && nVer > 0 ? Tone.Ok : Tone.Warning));
            if (!allVerified) doc.Banners.Add(new Banner(Preliminary + ": the project contains foundations that are not verified, not approved or not designed.", Tone.Failure));
            OutdatedBanner(doc, shown);
            var s1 = new ReportSection("1", "Design basis");
            s1.Add(new KeyValueBlock().Add("Scope", "R1: F01 isolated column footings and F02 isolated wall footings").Add("Code profile", string.Join(", ", revs.Select(r => $"{r.ProfileId} v{r.ProfileVersion}").Distinct()))
                .Add("Reports", "Each foundation has a detailed calculation report generated from the revision listed below"));
            s1.Add(new Paragraph(BoundaryLimitation, Tone.Note));   // PO decision 2026-12-29 19:20
            var s2 = new ReportSection("2", "Foundation schedule and status");
            var t = new TableBlock { Title = "Foundations (latest stored revision of each)" }.Columns(("Ref", 0.8), ("Type", 0.5), ("L × B × h (mm)", 1.5), ("Bottom bars X / Y", 1.5), ("Group", 0.7), ("Status", 1.9), ("Max U (unrounded)", 1.9), ("Governing check", 1.5), ("Revision", 1.2), ("Currency", 1.4));
            foreach (var (r, b, v, ap) in badges)
            {
                var rec = r.Record; var maxRow = r.Results.Where(x => x.Utilization.HasValue).OrderByDescending(x => x.Utilization).FirstOrDefault();
                t.Row(ToneOf(b.Severity), r.FootingRef, r.Type.ToString(), rec == null ? "" : $"{F(rec.LMm)} × {F(rec.BMm)} × {F(rec.ThicknessMm)}",
                    rec == null ? "" : $"T{F(rec.BarsX.DiameterMm)}@{F(rec.BarsX.SpacingMm)} / T{F(rec.BarsY.DiameterMm)}@{F(rec.BarsY.SpacingMm)}", rec?.GroupId ?? "", b.Label, R(maxRow?.Utilization), maxRow?.CheckId ?? "",
                    $"{ShortId(r.Rev.Id)} ({r.Rev.Status})", shown.First(s => s.D == r).Currency);
            }
            foreach (var f in pd.Foundations.Where(f => revs.All(r => r.FootingRef != f.Ref)).OrderBy(f => f.Ref, StringComparer.Ordinal))
                t.Row(Tone.Warning, f.Ref, f.Type.ToString(), "", "", "", "NO STORED REVISION (not designed or not saved)", "", "", "", "");
            s2.Add(t);
            var thin = pd.Foundations.Where(f => f.ThinnerFootingAllowed).OrderBy(f => f.Ref, StringComparer.Ordinal).ToList();
            if (thin.Count > 0)
            {
                var tt = new TableBlock { Title = "Declarations: " + ThinnerTitle, Note = ThinnerNote }.Columns(("Ref", 0.8), ("overhang/h", 0.9), ("Engineer", 1.4), ("Date", 1), ("Reason", 4));
                foreach (var f in thin)
                {
                    var ratio = revs.FirstOrDefault(r => r.FootingRef == f.Ref)?.Record?.OverhangRatio;
                    tt.Row(Tone.Caution, f.Ref, ratio.HasValue ? F(ratio.Value) : "", f.ThinnerFooting!.Engineer, f.ThinnerFooting.DeclaredUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), f.ThinnerFooting.Reason);
                }
                s2.Add(tt);
            }
            var s3 = new ReportSection("3", "Foundation layout");
            s3.Add(new FigureBlock("layout", "Foundation layout from the stored revision records (outline, support, reference, group; colour = status).",
                Figures.Layout(revs.Where(r => r.Record != null).Select(r => r.Record!).ToList(), x => x.FootingRef + (x.GroupId != null ? $"\n[{x.GroupId}]" : "") + $"\n{F(x.LMm)}×{F(x.BMm)}",
                    x => ToneOf(shown.First(s => s.D.FootingRef == x.FootingRef).Badge.Severity))));
            var g = _repo.GetGroupingRecord();
            var s4 = new ReportSection("4", "Groups");
            if (g == null) s4.Add(new Paragraph("No grouping result stored.", Tone.Note));
            else
            {
                var gt = new TableBlock { Title = "Stored grouping result" }.Columns(("Group", 0.7), ("Members", 2.2), ("Status", 1.6), ("Common design", 2.2), ("Δ concrete", 0.9), ("Δ steel", 0.9), ("Δ objective", 0.9));
                bool groupStale = GroupingStale(pd, g);
                foreach (var x in g.Groups) gt.Row(groupStale ? Tone.Warning : x.Status == "Accepted" ? Tone.Normal : Tone.Caution, x.Id, string.Join(", ", x.Members), x.Status + (groupStale ? GroupingStaleSuffix : ""), x.Common ?? "", x.ConcreteIncrease.ToString("P2", CultureInfo.InvariantCulture), x.SteelIncrease.ToString("P2", CultureInfo.InvariantCulture), x.ObjectiveIncrease.ToString("P2", CultureInfo.InvariantCulture));
                s4.Add(gt);
            }
            doc.Sections.AddRange(new[] { s1, s2, s3, s4 });
            return doc;
        }

        public ReportDocument QuantitySchedule()
        {
            var (pd, sha, sid) = CurrentInputs();
            var revs = Latest(pd).Where(r => r.Record != null).ToList();
            var doc = NewDocument(ReportKind.QuantitySchedule, "Foundation and reinforcement quantity schedule", pd.Info.Name, pd, SetId(revs.Select(r => r.Rev.Id)));
            ProjectIdentification(doc, pd, sha, sid, revs);
            var shown = revs.ToDictionary(r => r.FootingRef, r => Show(pd, r), StringComparer.Ordinal);
            bool allVerified = revs.Count > 0 && revs.All(r => shown[r.FootingRef].Verified && r.Rev.Status == "Approved");
            doc.Watermark = allVerified ? null : Preliminary;
            if (!allVerified) doc.Banners.Add(new Banner(Preliminary + ": quantities of unverified designs are for estimating only.", Tone.Failure));
            OutdatedBanner(doc, shown.Values);
            var marks = revs.GroupBy(r => (r.Type, r.Record!.LMm, r.Record.BMm, r.Record.ThicknessMm, BX: r.Record.BarsX.ToString(), BY: r.Record.BarsY.ToString())).OrderBy(g => g.Min(x => x.FootingRef), StringComparer.Ordinal).ToList();
            var t = new TableBlock { Title = "Schedule by footing mark (identical type, dimensions and bars)", TotalsRow = true }
                .Columns(("Mark", 0.6), ("Footings", 1.6), ("No.", 0.4), ("L × B × h (mm)", 1.4), ("V_c each m³", 0.9), ("V_c total m³", 0.9), ("Bars X (each)", 1.5), ("Bars Y (each)", 1.5), ("Steel each kg", 0.9), ("Steel total kg", 0.9), ("Status", 1.4));
            double vt = 0, st = 0; int i = 0;
            foreach (var m in marks)
            {
                var r = m.First().Record!; int n = m.Count(); i++;
                vt += r.ConcreteM3 * n; st += r.SteelKg * n;
                var worst = m.Select(x => shown[x.FootingRef]).OrderByDescending(x => x.Badge.Severity).First();
                // identical footings share one mark: name the members that are not current unless all of them are
                var old = m.Where(x => shown[x.FootingRef].Outdated).Select(x => x.FootingRef).ToList();
                var status = old.Count == 0 || (old.Count == n && m.All(x => shown[x.FootingRef].Badge.Label == worst.Badge.Label)) ? worst.Badge.Label
                    : string.Join(" | ", m.GroupBy(x => shown[x.FootingRef].Badge.Label).Select(x => string.Join(", ", x.Select(y => y.FootingRef)) + ": " + x.Key));
                t.Row(ToneOf(worst.Badge.Severity), "M" + i.ToString(CultureInfo.InvariantCulture), string.Join(", ", m.Select(x => x.FootingRef)), n.ToString(CultureInfo.InvariantCulture),
                    $"{F(r.LMm)} × {F(r.BMm)} × {F(r.ThicknessMm)}", F(r.ConcreteM3, "0.000"), F(r.ConcreteM3 * n, "0.000"),
                    $"{r.BarCountX} T{F(r.BarsX.DiameterMm)} @ {F(r.BarsX.SpacingMm)} × {F(r.BarLengthXMm)}", $"{r.BarCountY} T{F(r.BarsY.DiameterMm)} @ {F(r.BarsY.SpacingMm)} × {F(r.BarLengthYMm)}",
                    F(r.SteelKg, "0.0"), F(r.SteelKg * n, "0.0"), status);
            }
            t.Row(Tone.Note, "Total", "", revs.Count.ToString(CultureInfo.InvariantCulture), "", "", F(vt, "0.000"), "", "", "", F(st, "0.0"), "");
            t.Note = "Straight bottom bars only (length = span − 2c, 0.00617·φ² kg/m, ALG-C36); laps, bends, starters, top bars and blinding are not included. Quantities are from the stored revision records.";
            var s1 = new ReportSection("1", "Quantity schedule"); s1.Add(t);
            var missing = pd.Foundations.Where(f => revs.All(r => r.FootingRef != f.Ref)).Select(f => f.Ref).ToList();
            if (missing.Count > 0) s1.Add(new BannerBlock("Not included (no stored revision with a quantity record): " + string.Join(", ", missing), Tone.Warning));
            var bars = revs.SelectMany(r => new[] { (r.Record!.BarsX.DiameterMm, r.Record.BarCountX * r.Record.BarLengthXMm / 1000), (r.Record.BarsY.DiameterMm, r.Record.BarCountY * r.Record.BarLengthYMm / 1000) })
                .GroupBy(x => x.Item1).OrderBy(g => g.Key).ToList();
            var bt = new TableBlock { Title = "Reinforcement by bar diameter", TotalsRow = true }.Columns(("Diameter", 1), ("Total length m", 1.2), ("Mass kg", 1.2));
            foreach (var b in bars) bt.Row($"T{F(b.Key)}", F(b.Sum(x => x.Item2), "0.0"), F(b.Sum(x => x.Item2) * Ksd.Engineering.Optimization.Quantities.KgPerMetrePerMm2 * b.Key * b.Key, "0.0"));
            bt.Row(Tone.Note, "Total", F(bars.SelectMany(g => g).Sum(x => x.Item2), "0.0"), F(st, "0.0"));
            s1.Add(bt);
            doc.Sections.Add(s1);
            return doc;
        }

        public ReportDocument Group(string groupId)
        {
            var (pd, sha, sid) = CurrentInputs();
            var gr = _repo.GetGroupingRecord() ?? throw new InvalidOperationException("No grouping result stored: run the grouping recommendation and save.");
            var g = gr.Groups.FirstOrDefault(x => x.Id == groupId) ?? throw new KeyNotFoundException($"Group {groupId} not found in the stored grouping result.");
            var latest = _repo.LatestRevisions();
            var members = g.Members.Where(latest.ContainsKey).Select(m => Load(latest[m])).ToList();
            var doc = NewDocument(ReportKind.Group, $"Group footing calculation report — group {g.Id}", g.Id, pd, SetId(members.Select(m => m.Rev.Id)));
            ProjectIdentification(doc, pd, sha, sid, members);
            doc.Identification.Add(new KeyValue("Grouping result", $"saved {gr.SavedUtc:u}; material-increase limit {gr.MaxMaterialIncrease:P0}"));
            var shown = members.Select(m => Show(pd, m)).ToList(); bool groupStale = GroupingStale(pd, gr);
            var statuses = shown.Select(s => (m: s.D, b: s.Badge, v: s.Verified)).ToList();
            bool allVer = !groupStale && statuses.Count == g.Members.Count && statuses.All(x => x.v && x.m.Rev.Status == "Approved");
            doc.Watermark = allVer ? null : Preliminary;
            doc.Banners.Add(new Banner($"Group status: {g.Status}{(groupStale ? GroupingStaleSuffix : "")}. Common design {g.Common ?? "(none)"}.", g.Status == "Accepted" && !groupStale ? Tone.Caution : Tone.Warning));
            if (groupStale) doc.Banners.Add(new Banner("STALE GROUPING: member inputs or grouping preferences changed after this result. Run the grouping again and save.", Tone.Warning));
            OutdatedBanner(doc, shown);
            if (!allVer) doc.Banners.Add(new Banner(Preliminary + ": one or more member designs are not verified or not approved.", Tone.Failure));
            if (!g.OptimalityEstablished && g.Common != null) doc.Banners.Add(new Banner("OPTIMALITY NOT ESTABLISHED for the common candidate.", Tone.Caution));
            foreach (var m in g.Members.Where(x => !latest.ContainsKey(x))) doc.Banners.Add(new Banner($"{m}: no stored revision; member calculations are missing.", Tone.Failure));
            foreach (var m in members.Where(x => x.Record?.GroupId != g.Id)) doc.Banners.Add(new Banner($"{m.FootingRef}: the latest stored revision {m.Rev.Id} is not the applied group design.", Tone.Warning));
            foreach (var (m, b, v) in statuses.Where(x => x.b.Severity == Severity.Failure)) doc.Banners.Add(new Banner($"{m.FootingRef}: {b.Label}", Tone.Failure));

            var s1 = new ReportSection("1", "Group definition");
            s1.Add(new KeyValueBlock().Add("Members", string.Join(", ", g.Members)).Add("Status", g.Status + (groupStale ? GroupingStaleSuffix : ""))
                .Add("Common design", g.Common == null ? "(none)" : $"{F(g.CommonLMm ?? 0)} × {F(g.CommonBMm ?? 0)} × {F(g.CommonThicknessMm ?? 0)} mm, X {g.CommonBarsX}, Y {g.CommonBarsY}")
                .Add("Material increase", $"concrete {g.ConcreteIncrease:P2}, steel {g.SteelIncrease:P2}, objective {g.ObjectiveIncrease:P2} (limit {gr.MaxMaterialIncrease:P0})")
                .Add("Method", "Common candidate searched over the intersection of member domains; every member re-verified under all of its own combinations (ALG-C35)."));
            if (g.Messages.Count > 0) s1.Add(new Paragraph("Messages: " + string.Join(" | ", g.Messages), Tone.Note));
            var s2 = new ReportSection("2", "Individual and grouped quantities");
            var qt = new TableBlock { Title = "Per member", TotalsRow = true }.Columns(("Member", 1), ("V_c individual m³", 1.2), ("V_c grouped m³", 1.2), ("Steel individual kg", 1.2), ("Steel grouped kg", 1.2), ("Grouped class", 1.4));
            foreach (var q in g.Quantities) qt.Row(q.Member, F(q.IndividualConcreteM3, "0.000"), F(q.GroupedConcreteM3, "0.000"), F(q.IndividualSteelKg, "0.0"), F(q.GroupedSteelKg, "0.0"), q.GroupedClass);
            qt.Row(Tone.Note, "Total", F(g.Quantities.Sum(q => q.IndividualConcreteM3), "0.000"), F(g.Quantities.Sum(q => q.GroupedConcreteM3), "0.000"), F(g.Quantities.Sum(q => q.IndividualSteelKg), "0.0"), F(g.Quantities.Sum(q => q.GroupedSteelKg), "0.0"), "");
            s2.Add(qt);
            var s3 = new ReportSection("3", "Governing member and combination for every check");
            var gt = new TableBlock { Title = "From the stored grouping result (common candidate, every member re-verified)" }.Columns(("Check", 1.8), ("Governing member", 1), ("Combination", 1.2), ("Location", 2.6), ("Computed", 1), ("U (unrounded)", 1.9), ("Member revision U", 1.9));
            foreach (var r in g.Governing)
            {
                var m = members.FirstOrDefault(x => x.FootingRef == r.Member);
                var mu = m?.Record?.GroupId == g.Id ? m.Result(r.CheckId)?.Utilization : null;
                gt.Row(r.ComputedStatus == "Fail" ? Tone.Failure : Tone.Normal, r.CheckId, r.Member, r.LoadCase, r.Location, r.ComputedStatus, R(r.Utilization), m?.Record?.GroupId == g.Id ? R(mu) : "(member revision is not the group design)");
            }
            s3.Add(gt);
            var s4 = new ReportSection("4", "Member compliance");
            var mt = new TableBlock { Title = "Latest stored revision of each member" }.Columns(("Member", 0.9), ("Revision", 1.4), ("Design", 1.8), ("Status", 2), ("Max U", 1.9), ("Governing check", 1.6));
            foreach (var (m, b, v) in statuses)
            {
                var mx = m.Results.Where(x => x.Utilization.HasValue).OrderByDescending(x => x.Utilization).FirstOrDefault();
                mt.Row(ToneOf(b.Severity), m.FootingRef, $"{ShortId(m.Rev.Id)} ({m.Rev.Status})", m.Record == null ? "" : $"{F(m.Record.LMm)}×{F(m.Record.BMm)}×{F(m.Record.ThicknessMm)} {m.Record.BarsX}/{m.Record.BarsY}", b.Label, R(mx?.Utilization), mx?.CheckId ?? "");
            }
            s4.Add(mt);
            s4.Add(new FigureBlock("group-layout", $"Layout of group {g.Id} members (stored placements).", Figures.Layout(members.Where(m => m.Record != null).Select(m => m.Record!).ToList(), x => x.FootingRef, x => ToneOf(shown.First(s => s.D.FootingRef == x.FootingRef).Badge.Severity))));
            var s5 = new ReportSection("A", "Appendix: member calculation summaries") { PageBreakBefore = true };
            foreach (var (m, b, v) in statuses)
            {
                s5.Add(new Heading($"Member {m.FootingRef} — revision {m.Rev.Id}"));
                s5.Add(new Paragraph($"Detailed hand calculation: individual footing report for {m.FootingRef}, revision {m.Rev.Id} (generated with this report). Status: {b.Label}.", ToneOf(b.Severity)));
                var at = new TableBlock().Columns(("Check", 1.8), ("Formal", 1), ("Computed", 1), ("U (unrounded)", 1.9), ("Combination", 1.2), ("Location", 2.6));
                foreach (var r in m.Results) at.Row(ToneOf(StatusPresenter.ForCheck(StatusPresenter.ParseStored(r.Status), StatusPresenter.ParseStored(r.ComputedStatus ?? r.Status), false).Severity), r.CheckId, r.Status, r.ComputedStatus ?? r.Status, R(r.Utilization), r.LoadCaseId ?? "", r.Location ?? "");
                s5.Add(at);
            }
            doc.Sections.AddRange(new[] { s1, s2, s3, s4, s5 });
            return doc;
        }
    }
}
