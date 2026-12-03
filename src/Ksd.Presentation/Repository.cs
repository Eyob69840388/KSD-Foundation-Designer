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
        public static string EngineVersion => "ksd-engineering/" + typeof(FootingSizer).Assembly.GetName().Version;

        private ProjectRepository(KsdStore store, string projectId, string path) { Store = store; ProjectId = projectId; Path = path; }
        public KsdStore Store { get; }
        public string ProjectId { get; }
        public string Path { get; }

        private static KsdStore OpenStore(string path) => new KsdStore("Data Source=" + path);

        public static ProjectRepository Create(string path, ProjectDocument doc)
        {
            if (System.IO.File.Exists(path)) throw new InvalidOperationException($"File already exists: {path}. Open it instead of overwriting.");
            var store = OpenStore(path);
            var id = store.CreateProject(string.IsNullOrWhiteSpace(doc.Info.Name) ? "Project" : doc.Info.Name);
            store.AddSnapshot(id, ProjectKind, ProjectJson.Serialize(doc));
            return new ProjectRepository(store, id, path);
        }

        public static ProjectRepository Open(string path, out ProjectDocument doc)
        {
            if (!System.IO.File.Exists(path)) throw new System.IO.FileNotFoundException("Project file not found.", path);
            var store = OpenStore(path);
            var projects = store.GetProjects();
            if (projects.Count != 1) { store.Dispose(); throw new InvalidOperationException($"Expected one project in {path}, found {projects.Count}."); }
            var snap = store.GetCurrentSnapshotId(projects[0].Id, ProjectKind) ?? throw new InvalidOperationException("Project has no saved input snapshot.");
            doc = ProjectJson.Deserialize(store.GetSnapshotPayload(snap, out _));
            return new ProjectRepository(store, projects[0].Id, path);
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
                d.RevisionId = rev; _stored[rev] = Signature(d);
                revs.Add(rev);
            }
            if (ws.Grouping != null || ws.Document.GroupingHistory.Count > 0)
                Store.AddSnapshot(ProjectId, GroupingKind, ProjectJson.Serialize(ws.Document.GroupingHistory));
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
