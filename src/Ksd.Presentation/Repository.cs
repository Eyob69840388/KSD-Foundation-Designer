using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Optimization;
using Ksd.Persistence;
using Ksd.Presentation.Model;

namespace Ksd.Presentation
{
    public sealed class SaveReport
    {
        public string SnapshotId { get; internal set; } = "";
        public bool InputsChanged { get; internal set; }
        public IReadOnlyList<string> NewRevisions { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<string> Messages { get; internal set; } = Array.Empty<string>();
    }

    public sealed class RevisionRow
    {
        public string RevisionId { get; internal set; } = "";
        public string? ParentId { get; internal set; }
        public string FootingRef { get; internal set; } = "";
        public string Status { get; internal set; } = "";
        public string? ApprovedBy { get; internal set; }
        public string ProfileHash { get; internal set; } = "";
        public string EngineVersion { get; internal set; } = "";
    }

    /// <summary>
    /// Project persistence through the existing <see cref="KsdStore"/> (SQLite file per project). Every save stores the project document
    /// as an immutable content-addressed input snapshot; every fresh design is stored as a new Draft revision (scoped to its footing, with
    /// the code-profile hash, engine version and gated calculation records). Revisions are never modified: a new design of a footing whose
    /// previous revision was APPROVED becomes a new Draft descendant and the approved record is preserved (reported, never silent).
    /// Grouping history is stored as its own snapshot kind.
    /// </summary>
    public sealed class ProjectRepository : IDisposable
    {
        public const string ProjectKind = "ksd.project";
        public const string GroupingKind = "ksd.grouping";
        public const string GroupingResultKind = "ksd.grouping-result";
        public static string RecordKind(string revisionId) => "ksd.revision-record:" + revisionId;
        public static string EngineVersion => "ksd-engineering/" + typeof(FootingSizer).Assembly.GetName().Version;

        private ProjectRepository(KsdStore store, string projectId, string path) { Store = store; ProjectId = projectId; Path = path; }
        public KsdStore Store { get; }
        public string ProjectId { get; }
        public string Path { get; }

        /// <summary>
        /// Batch 11A-C1 F-1: pooling is disabled so that disposing the repository really closes the file. With Microsoft.Data.Sqlite's
        /// default pooling the native handle stayed open after Dispose, and Windows then refused to delete, move or re-copy the project.
        /// </summary>
        internal static string ConnectionString(string path) =>
            new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString();

        private static KsdStore OpenStore(string path) => new KsdStore(ConnectionString(path));

        public static ProjectRepository Create(string path, ProjectDocument doc)
        {
            if (System.IO.File.Exists(path)) throw new InvalidOperationException($"File already exists: {path}. Open it instead of overwriting.");
            var store = OpenStore(path);
            try
            {
                var id = store.CreateProject(string.IsNullOrWhiteSpace(doc.Info.Name) ? "Project" : doc.Info.Name);
                store.AddSnapshot(id, ProjectKind, ProjectJson.Serialize(doc));
                return new ProjectRepository(store, id, path);
            }
            catch
            {
                store.Dispose();
                throw;
            }
        }

        public static ProjectRepository Open(string path, out ProjectDocument doc)
        {
            if (!System.IO.File.Exists(path)) throw new System.IO.FileNotFoundException("Project file not found.", path);
            var store = OpenStore(path);
            try   // F-1: a failed open must not leave the file open
            {
                var projects = store.GetProjects();
                if (projects.Count != 1) throw new InvalidOperationException($"Expected one project in {path}, found {projects.Count}.");
                var snap = store.GetCurrentSnapshotId(projects[0].Id, ProjectKind) ?? throw new InvalidOperationException("Project has no saved input snapshot.");
                doc = ProjectJson.Deserialize(store.GetSnapshotPayload(snap, out _));
                return new ProjectRepository(store, projects[0].Id, path);
            }
            catch
            {
                store.Dispose();
                throw;
            }
        }

        public SaveReport Save(ProjectWorkspace ws)
        {
            var msgs = new List<string>();
            var profile = ws.Profile;
            Store.RegisterProfile(profile);
            var first = Store.AddSnapshot(ProjectId, ProjectKind, ProjectJson.Serialize(ws.Document));
            var revs = new List<string>();
            foreach (var rec in ws.Document.Foundations)
            {
                var d = rec.Design; var st = ws.State(rec.Ref);
                if (d == null || st?.Result == null || ws.IsStale(rec)) continue;
                if (d.RevisionId != null && st.InputHash == d.InputHash && RevisionMatches(d)) continue;   // already stored, unchanged
                string? parent = d.RevisionId ?? LatestRevision(rec.Ref);
                if (parent != null && Store.GetRevision(parent).Status == "Approved")
                    msgs.Add($"{rec.Ref}: approved revision {parent} preserved unchanged; the new design is stored as a Draft descendant.");
                var rev = Store.CreateRevision(ProjectId, first.Id, profile.Hash, EngineVersion, parent);
                Store.SetRevisionScope(rev, rec.Type, rec.Ref);
                foreach (var set in st.Result.Sets) Store.AddCalculationSet(rev, profile, set.Governing, set.Details);
                Store.AddSnapshot(ProjectId, RecordKind(rev), ProjectJson.Serialize(RevisionRecord.From(rev, ws.Document, rec, st.Result, EngineVersion, profile.Hash)));
                d.RevisionId = rev; _stored[rev] = Signature(d);
                revs.Add(rev);
            }
            if (ws.Grouping != null || ws.Document.GroupingHistory.Count > 0)
                Store.AddSnapshot(ProjectId, GroupingKind, ProjectJson.Serialize(ws.Document.GroupingHistory));
            if (ws.Grouping != null && !ws.GroupingStale)
                Store.AddSnapshot(ProjectId, GroupingResultKind, ProjectJson.Serialize(GroupingRecordFrom(ws)));
            var final = Store.AddSnapshot(ProjectId, ProjectKind, ProjectJson.Serialize(ws.Document));   // includes the new revision ids
            ws.HasUnsavedChanges = false;
            return new SaveReport { SnapshotId = final.Id, InputsChanged = first.IsNew, NewRevisions = revs, Messages = msgs };
        }

        private readonly Dictionary<string, string> _stored = new Dictionary<string, string>();
        private static string Signature(DesignRecord d) => $"{d.LMm}|{d.BMm}|{d.ThicknessMm}|{d.BarsX}|{d.BarsY}|{d.InputHash}";
        private bool RevisionMatches(DesignRecord d) => d.RevisionId != null && (!_stored.TryGetValue(d.RevisionId, out var sig) || sig == Signature(d));

        private string? LatestRevision(string footingRef) =>
            Store.GetHistory(ProjectId).Where(r => Store.GetRevisionScope(r.Id)?.FootingRef == footingRef).Select(r => r.Id).LastOrDefault();

        public IReadOnlyList<RevisionRow> History() => Store.GetHistory(ProjectId).Select(r => new RevisionRow
        {
            RevisionId = r.Id, ParentId = r.ParentId, FootingRef = Store.GetRevisionScope(r.Id)?.FootingRef ?? "", Status = r.Status,
            ApprovedBy = r.ApprovedBy, ProfileHash = r.ProfileHash, EngineVersion = r.EngineVersion,
        }).ToArray();

        /// <summary>The engine record stored with a revision (null for revisions saved before Batch 10).</summary>
        public RevisionRecord? GetRevisionRecord(string revisionId)
        {
            var id = Store.GetCurrentSnapshotId(ProjectId, RecordKind(revisionId));
            return id == null ? null : ProjectJson.Deserialize<RevisionRecord>(Store.GetSnapshotPayload(id, out _));
        }

        public GroupingRecord? GetGroupingRecord()
        {
            var id = Store.GetCurrentSnapshotId(ProjectId, GroupingResultKind);
            return id == null ? null : ProjectJson.Deserialize<GroupingRecord>(Store.GetSnapshotPayload(id, out _));
        }

        /// <summary>Latest revision of each footing (by save order).</summary>
        public IReadOnlyDictionary<string, string> LatestRevisions()
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var r in Store.GetHistory(ProjectId)) { var sc = Store.GetRevisionScope(r.Id); if (sc != null) map[sc.Value.FootingRef] = r.Id; }
            return map;
        }

        private static GroupingRecord GroupingRecordFrom(ProjectWorkspace ws)
        {
            var g = ws.Grouping!;
            return new GroupingRecord
            {
                SavedUtc = DateTime.UtcNow, MaxMaterialIncrease = ws.Document.Grouping.MaxMaterialIncrease,
                MemberRefs = g.MemberRefs.ToList(), InputHash = ws.GroupingInputHash, ProfileHash = ws.Profile.Hash,
                Excluded = g.Excluded.Select(kv => kv.Key + ": " + kv.Value).ToList(),
                Groups = g.Groups.Select(x => new GroupRecord
                {
                    Id = x.Id, Members = x.MemberRefs.ToList(), Status = x.Status.ToString(), Common = x.Common?.Id, CommonLMm = x.Common?.LMm, CommonBMm = x.Common?.BMm,
                    CommonThicknessMm = x.Common?.ThicknessMm,
                    CommonBarsX = x.Common == null ? null : new BarSpec(x.Common.Layout.Bottom.BarsX.DiameterMm, x.Common.Layout.Bottom.BarsX.SpacingMm),
                    CommonBarsY = x.Common == null ? null : new BarSpec(x.Common.Layout.Bottom.BarsY.DiameterMm, x.Common.Layout.Bottom.BarsY.SpacingMm),
                    ConcreteIncrease = x.ConcreteIncrease, SteelIncrease = x.SteelIncrease, ObjectiveIncrease = x.ObjectiveIncrease, OptimalityEstablished = x.OptimalityEstablished,
                    Messages = x.Messages.ToList(),
                    Quantities = x.Quantities.Select(q => new GroupQuantityRecord { Member = q.MemberRef, IndividualConcreteM3 = q.IndividualConcreteM3, GroupedConcreteM3 = q.GroupedConcreteM3,
                        IndividualSteelKg = q.IndividualSteelKg, GroupedSteelKg = q.GroupedSteelKg, GroupedClass = q.GroupedClass.ToString() }).ToList(),
                    Governing = x.Governing.Select(r => new GroupGoverningRecord { CheckId = r.CheckId, Member = r.MemberRef, LoadCase = r.LoadCase, Location = r.Location,
                        ComputedStatus = r.ComputedStatus.ToString(), Utilization = r.Utilization }).ToList(),
                }).ToList(),
            };
        }

        /// <summary>
        /// Save As: writes a complete copy of the project database (all snapshots, revisions, approvals and calculation records) to a new
        /// file, then continues in the copy. The original file is left unchanged. Existing files are never overwritten.
        /// </summary>
        public ProjectRepository SaveAs(string path)
        {
            if (System.IO.File.Exists(path)) throw new InvalidOperationException($"File already exists: {path}. Choose a new file name.");
            Store.CopyTo(path);
            return new ProjectRepository(OpenStore(path), ProjectId, path);
        }

        public IReadOnlyList<string> InputHistory() => Store.GetInputHistory(ProjectId, ProjectKind);

        /// <summary>
        /// Revision approval (record approval, not compliance; see <see cref="KsdStore.ApprovalMeaning"/>). The UI refuses it unless the
        /// footing's current, non-stale design is VERIFIED FEASIBLE, so an unverified design can never be shown as approved.
        /// </summary>
        public void Approve(ProjectWorkspace ws, string footingRef, string engineer)
        {
            var rec = ws.Document.Get(footingRef);
            var badge = ws.Badge(rec);
            if (badge.Status != DisplayStatus.VerifiedFeasible)
                throw new InvalidOperationException($"{footingRef} is {badge.Label}: only a current VERIFIED FEASIBLE design can be approved.");
            if (rec.Design?.RevisionId == null) throw new InvalidOperationException("Save the design before approval.");
            Store.Approve(rec.Design.RevisionId, engineer);
        }

        public void Dispose() => Store.Dispose();
    }
}
