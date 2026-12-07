using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Microsoft.Data.Sqlite;

namespace Ksd.Persistence
{
    /// <summary>A versioned schema migration. Checksums of applied migrations are verified on every open.</summary>
    public sealed class Migration
    {
        public Migration(int version, string name, string sql) { Version = version; Name = name; Sql = sql; }
        public int Version { get; }
        public string Name { get; }
        public string Sql { get; }
        public string Checksum => KsdStore.Sha256(Sql);
    }

    public sealed class SnapshotInfo
    {
        public SnapshotInfo(string id, string sha256, bool isNew) { Id = id; Sha256 = sha256; IsNew = isNew; }
        public string Id { get; }
        public string Sha256 { get; }
        /// <summary>False when identical content already existed (change detection by content hash).</summary>
        public bool IsNew { get; }
    }

    public sealed class RevisionInfo
    {
        public string Id { get; set; } = "";
        public string ProjectId { get; set; } = "";
        public string? ParentId { get; set; }
        public string SnapshotId { get; set; } = "";
        public string ProfileHash { get; set; } = "";
        public string EngineVersion { get; set; } = "";
        public string Status { get; set; } = "";
        public string? ApprovedBy { get; set; }
    }

    public sealed class StoredResult
    {
        public long Id { get; set; }
        public string RevisionId { get; set; } = "";
        public string CheckId { get; set; } = "";
        public string Status { get; set; } = "";
        public double? Utilization { get; set; }
        public string Basis { get; set; } = "";
        public string Reason { get; set; } = "";
        public string ClauseRef { get; set; } = "";
        /// <summary>Status computed before the profile gate (traceability); the stored <see cref="Status"/> is the gated status.</summary>
        public string? ComputedStatus { get; set; }
        public string RequiredParameters { get; set; } = "";
        public string UnresolvedParameters { get; set; } = "";
        public string ProvisionalParameters { get; set; } = "";
        /// <summary>Registry version that gated this result; null for legacy rows (no gate evidence).</summary>
        public string? DefinitionRegistryVersion { get; set; }
        public string? LoadCaseId { get; set; }
        public string? Location { get; set; }
        /// <summary>Deterministic JSON of the calculation trace (intermediate values), when stored via AddCalculations.</summary>
        public string? TraceJson { get; set; }
    }

    /// <summary>Immutable per-location detail of a multi-location check (e.g. one RC04 critical section).</summary>
    public sealed class StoredDetail
    {
        public long ResultId { get; set; }
        public int Seq { get; set; }
        public bool Governing { get; set; }
        public string LoadCaseId { get; set; } = "";
        public string Location { get; set; } = "";
        /// <summary>Status computed before the profile gate (the gated status is on the governing check_result row).</summary>
        public string ComputedStatus { get; set; } = "";
        public double? Utilization { get; set; }
        public string Reason { get; set; } = "";
        public string TraceJson { get; set; } = "";
    }

    /// <summary>Compliance as recorded by gated check statuses; separate from revision approval.</summary>
    public sealed class ComplianceSummary
    {
        public string RevisionId { get; set; } = "";
        public bool RevisionApproved { get; set; }
        public int Total { get; set; }
        public int Pass { get; set; }
        public int Fail { get; set; }
        public int Blocked { get; set; }
        public int NotVerified { get; set; }
        public int NotApplicable { get; set; }
        /// <summary>True only when <see cref="Verdict"/> is PASS (complete, gated, all mandatory checks passing).</summary>
        public bool AllChecksPass { get; set; }
        public CheckStatus Verdict { get; set; } = CheckStatus.NotVerified;
        public bool MandatorySetDefined { get; set; }
        public IReadOnlyList<string> MissingMandatoryChecks { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> ResultsWithoutGateEvidence { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> UnknownChecks { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> ChangedRequirements { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Reasons { get; set; } = Array.Empty<string>();
        public string Note { get; set; } = "";
    }

    /// <summary>Full trace of a stored result back to its inputs, code profile and engine (FD-02 §3; SRS-12/13).</summary>
    public sealed class ResultTrace
    {
        public long ResultId { get; set; }
        public string CheckId { get; set; } = "";
        public string RevisionId { get; set; } = "";
        public string ProjectId { get; set; } = "";
        public string SnapshotId { get; set; } = "";
        public string SnapshotSha256 { get; set; } = "";
        public string ProfileHash { get; set; } = "";
        public string ProfileId { get; set; } = "";
        public string ProfileVersion { get; set; } = "";
        public string EngineVersion { get; set; } = "";
    }

    /// <summary>
    /// SQLite store (P1-01/P1-02): versioned migrations; projects; immutable content-addressed input
    /// snapshots; immutable code profiles; design revisions (Draft → Approved; approved revisions are
    /// immutable, edits create descendants, no revision is ever deleted); immutable result records;
    /// trace from result to snapshot, profile and engine. Immutability is enforced by database triggers,
    /// not only by this API. Multi-row writes run in one transaction (all-or-nothing).
    /// </summary>
    public sealed class KsdStore : IDisposable
    {
        public static readonly IReadOnlyList<Migration> Migrations = new[]
        {
            new Migration(1, "initial schema", @"
CREATE TABLE project (
  id TEXT PRIMARY KEY, name TEXT NOT NULL CHECK (length(name) > 0), created_utc TEXT NOT NULL);
CREATE TABLE source_snapshot (
  id TEXT PRIMARY KEY, project_id TEXT NOT NULL REFERENCES project(id), kind TEXT NOT NULL,
  payload TEXT NOT NULL, sha256 TEXT NOT NULL CHECK (length(sha256) = 64), created_utc TEXT NOT NULL,
  UNIQUE (project_id, kind, sha256));
CREATE TABLE code_profile (
  hash TEXT PRIMARY KEY CHECK (length(hash) = 64), profile_id TEXT NOT NULL, version TEXT NOT NULL,
  canonical TEXT NOT NULL, created_utc TEXT NOT NULL, UNIQUE (profile_id, version));
CREATE TABLE design_revision (
  id TEXT PRIMARY KEY, project_id TEXT NOT NULL REFERENCES project(id),
  parent_id TEXT REFERENCES design_revision(id), snapshot_id TEXT NOT NULL REFERENCES source_snapshot(id),
  profile_hash TEXT NOT NULL REFERENCES code_profile(hash), engine_version TEXT NOT NULL CHECK (length(engine_version) > 0),
  status TEXT NOT NULL CHECK (status IN ('Draft','Approved')), created_utc TEXT NOT NULL,
  approved_by TEXT, approved_utc TEXT,
  CHECK ((status = 'Approved') = (approved_by IS NOT NULL AND approved_utc IS NOT NULL)));
CREATE TABLE check_result (
  id INTEGER PRIMARY KEY AUTOINCREMENT, revision_id TEXT NOT NULL REFERENCES design_revision(id),
  check_id TEXT NOT NULL CHECK (length(check_id) > 0),
  status TEXT NOT NULL CHECK (status IN ('PASS','FAIL','BLOCKED','NOT VERIFIED','NOT APPLICABLE')),
  utilization REAL, basis TEXT NOT NULL CHECK (basis IN ('Final','Screening')), reason TEXT NOT NULL,
  clause_ref TEXT NOT NULL, created_utc TEXT NOT NULL,
  CHECK (utilization IS NULL OR utilization >= 0));

CREATE TRIGGER snapshot_no_update BEFORE UPDATE ON source_snapshot BEGIN SELECT RAISE(ABORT, 'source_snapshot is immutable'); END;
CREATE TRIGGER snapshot_no_delete BEFORE DELETE ON source_snapshot BEGIN SELECT RAISE(ABORT, 'source_snapshot is immutable'); END;
CREATE TRIGGER profile_no_update BEFORE UPDATE ON code_profile BEGIN SELECT RAISE(ABORT, 'code_profile is immutable'); END;
CREATE TRIGGER profile_no_delete BEFORE DELETE ON code_profile BEGIN SELECT RAISE(ABORT, 'code_profile is immutable'); END;
CREATE TRIGGER revision_no_delete BEFORE DELETE ON design_revision BEGIN SELECT RAISE(ABORT, 'design revisions are never deleted'); END;
CREATE TRIGGER revision_approved_immutable BEFORE UPDATE ON design_revision WHEN OLD.status = 'Approved'
  BEGIN SELECT RAISE(ABORT, 'approved revision is immutable'); END;
CREATE TRIGGER revision_draft_update_limited BEFORE UPDATE ON design_revision WHEN OLD.status = 'Draft' AND (
  NEW.id IS NOT OLD.id OR NEW.project_id IS NOT OLD.project_id OR NEW.parent_id IS NOT OLD.parent_id OR
  NEW.snapshot_id IS NOT OLD.snapshot_id OR NEW.profile_hash IS NOT OLD.profile_hash OR
  NEW.engine_version IS NOT OLD.engine_version OR NEW.created_utc IS NOT OLD.created_utc OR NEW.status <> 'Approved')
  BEGIN SELECT RAISE(ABORT, 'only the Draft -> Approved transition is permitted'); END;
CREATE TRIGGER result_no_update BEFORE UPDATE ON check_result BEGIN SELECT RAISE(ABORT, 'check_result is immutable'); END;
CREATE TRIGGER result_no_delete BEFORE DELETE ON check_result BEGIN SELECT RAISE(ABORT, 'check_result is immutable'); END;
CREATE TRIGGER result_only_on_draft BEFORE INSERT ON check_result
  WHEN (SELECT status FROM design_revision WHERE id = NEW.revision_id) <> 'Draft'
  BEGIN SELECT RAISE(ABORT, 'results can only be added to a Draft revision'); END;
CREATE TRIGGER revision_parent_same_project BEFORE INSERT ON design_revision
  WHEN NEW.parent_id IS NOT NULL AND (SELECT project_id FROM design_revision WHERE id = NEW.parent_id) IS NOT NEW.project_id
  BEGIN SELECT RAISE(ABORT, 'parent revision must belong to the same project'); END;
CREATE TRIGGER revision_snapshot_same_project BEFORE INSERT ON design_revision
  WHEN (SELECT project_id FROM source_snapshot WHERE id = NEW.snapshot_id) IS NOT NEW.project_id
  BEGIN SELECT RAISE(ABORT, 'snapshot must belong to the same project'); END;
"),
            new Migration(2, "current-input pointer, anti-replace guards, gated result columns", @"
CREATE TABLE input_state (
  project_id TEXT NOT NULL REFERENCES project(id), kind TEXT NOT NULL,
  snapshot_id TEXT NOT NULL REFERENCES source_snapshot(id), updated_utc TEXT NOT NULL,
  PRIMARY KEY (project_id, kind));
CREATE TABLE input_state_history (
  id INTEGER PRIMARY KEY AUTOINCREMENT, project_id TEXT NOT NULL REFERENCES project(id), kind TEXT NOT NULL,
  snapshot_id TEXT NOT NULL REFERENCES source_snapshot(id), recorded_utc TEXT NOT NULL);
CREATE TRIGGER input_history_no_update BEFORE UPDATE ON input_state_history BEGIN SELECT RAISE(ABORT, 'input_state_history is append-only'); END;
CREATE TRIGGER input_history_no_delete BEFORE DELETE ON input_state_history BEGIN SELECT RAISE(ABORT, 'input_state_history is append-only'); END;

CREATE UNIQUE INDEX check_result_unique_check ON check_result(revision_id, check_id);
ALTER TABLE check_result ADD COLUMN computed_status TEXT
  CHECK (computed_status IS NULL OR computed_status IN ('PASS','FAIL','BLOCKED','NOT VERIFIED','NOT APPLICABLE'));
ALTER TABLE check_result ADD COLUMN required_parameters TEXT NOT NULL DEFAULT '';
ALTER TABLE check_result ADD COLUMN unresolved_parameters TEXT NOT NULL DEFAULT '';
ALTER TABLE check_result ADD COLUMN provisional_parameters TEXT NOT NULL DEFAULT '';

-- INSERT OR REPLACE resolves a conflict by deleting the old row WITHOUT firing DELETE triggers
-- (unless recursive_triggers is on). BEFORE INSERT guards abort any insert that would collide with an
-- existing immutable row, so REPLACE cannot overwrite history on any connection.
CREATE TRIGGER snapshot_no_replace BEFORE INSERT ON source_snapshot
  WHEN EXISTS (SELECT 1 FROM source_snapshot WHERE id = NEW.id OR (project_id = NEW.project_id AND kind = NEW.kind AND sha256 = NEW.sha256))
  BEGIN SELECT RAISE(ABORT, 'source_snapshot is immutable (replace refused)'); END;
CREATE TRIGGER profile_no_replace BEFORE INSERT ON code_profile
  WHEN EXISTS (SELECT 1 FROM code_profile WHERE hash = NEW.hash OR (profile_id = NEW.profile_id AND version = NEW.version))
  BEGIN SELECT RAISE(ABORT, 'code_profile is immutable (replace refused)'); END;
CREATE TRIGGER revision_no_replace BEFORE INSERT ON design_revision
  WHEN EXISTS (SELECT 1 FROM design_revision WHERE id = NEW.id)
  BEGIN SELECT RAISE(ABORT, 'design revisions cannot be replaced'); END;
CREATE TRIGGER result_no_replace BEFORE INSERT ON check_result
  WHEN EXISTS (SELECT 1 FROM check_result WHERE id = NEW.id OR (revision_id = NEW.revision_id AND check_id = NEW.check_id))
  BEGIN SELECT RAISE(ABORT, 'check_result is immutable (replace refused)'); END;
CREATE TRIGGER input_history_no_replace BEFORE INSERT ON input_state_history
  WHEN EXISTS (SELECT 1 FROM input_state_history WHERE id = NEW.id)
  BEGIN SELECT RAISE(ABORT, 'input_state_history is append-only'); END;
"),
            new Migration(3, "gate evidence: definition registry version per result", @"
ALTER TABLE check_result ADD COLUMN definition_registry_version TEXT;
"),
            new Migration(4, "calculation traceability: load case, location, trace", @"
ALTER TABLE check_result ADD COLUMN load_case TEXT;
ALTER TABLE check_result ADD COLUMN location TEXT;
ALTER TABLE check_result ADD COLUMN trace_json TEXT;
"),
            new Migration(5, "multi-location calculation details (one gated governing result per check ID)", @"
CREATE TABLE check_result_detail (
  id INTEGER PRIMARY KEY AUTOINCREMENT, result_id INTEGER NOT NULL REFERENCES check_result(id),
  seq INTEGER NOT NULL CHECK (seq >= 0), governing INTEGER NOT NULL CHECK (governing IN (0,1)),
  load_case TEXT NOT NULL, location TEXT NOT NULL,
  computed_status TEXT NOT NULL CHECK (computed_status IN ('PASS','FAIL','BLOCKED','NOT VERIFIED','NOT APPLICABLE')),
  utilization REAL CHECK (utilization IS NULL OR utilization >= 0), reason TEXT NOT NULL, trace_json TEXT NOT NULL,
  UNIQUE (result_id, seq));
CREATE UNIQUE INDEX check_result_detail_one_governing ON check_result_detail(result_id) WHERE governing = 1;
CREATE TRIGGER detail_no_update BEFORE UPDATE ON check_result_detail BEGIN SELECT RAISE(ABORT, 'check_result_detail is immutable'); END;
CREATE TRIGGER detail_no_delete BEFORE DELETE ON check_result_detail BEGIN SELECT RAISE(ABORT, 'check_result_detail is immutable'); END;
CREATE TRIGGER detail_no_replace BEFORE INSERT ON check_result_detail
  WHEN EXISTS (SELECT 1 FROM check_result_detail WHERE id = NEW.id OR (result_id = NEW.result_id AND seq = NEW.seq))
  BEGIN SELECT RAISE(ABORT, 'check_result_detail is immutable (replace refused)'); END;
CREATE TRIGGER detail_only_on_draft BEFORE INSERT ON check_result_detail
  WHEN (SELECT dr.status FROM check_result cr JOIN design_revision dr ON dr.id = cr.revision_id WHERE cr.id = NEW.result_id) IS NOT 'Draft'
  BEGIN SELECT RAISE(ABORT, 'details can only be added to a result of a Draft revision'); END;
"),
            new Migration(6, "revision scope: foundation type and footing bound to a design revision", @"
CREATE TABLE revision_scope (
  revision_id TEXT PRIMARY KEY REFERENCES design_revision(id),
  foundation_type TEXT NOT NULL CHECK (foundation_type IN ('F01','F02')),
  footing_ref TEXT NOT NULL, created_utc TEXT NOT NULL);
CREATE TRIGGER scope_no_update BEFORE UPDATE ON revision_scope BEGIN SELECT RAISE(ABORT, 'revision_scope is immutable'); END;
CREATE TRIGGER scope_no_delete BEFORE DELETE ON revision_scope BEGIN SELECT RAISE(ABORT, 'revision_scope is immutable'); END;
CREATE TRIGGER scope_only_on_draft BEFORE INSERT ON revision_scope
  WHEN (SELECT status FROM design_revision WHERE id = NEW.revision_id) IS NOT 'Draft'
  BEGIN SELECT RAISE(ABORT, 'scope can only be bound to a Draft revision'); END;
"),
        };

        public const int CurrentSchemaVersion = 6;

        /// <summary>
        /// Meaning of revision approval: the engineer has approved the revision RECORD (inputs, profile,
        /// engine and stored results as a set). It does NOT assert engineering compliance; compliance is
        /// read from the gated check statuses (<see cref="GetComplianceSummary"/>).
        /// </summary>
        public const string ApprovalMeaning =
            "Revision approval records the engineer's approval of the stored revision record. It does not mean that the engineering checks passed; see the gated check statuses.";
        private readonly SqliteConnection _cn;

        /// <summary>Opens (or creates) the database and applies pending migrations.</summary>
        private readonly CheckDefinitionRegistry _registry;

        /// <summary>Opens (or creates) the database and applies pending migrations. Results are gated with the
        /// controlled check-definition registry unless another registry is supplied (tests only: custom
        /// registries can only be constructed inside the test assemblies).</summary>
        public KsdStore(string connectionString, IReadOnlyList<Migration>? migrations = null, CheckDefinitionRegistry? registry = null)
        {
            _registry = registry ?? CheckDefinitionRegistry.Controlled;
            _cn = new SqliteConnection(connectionString);
            try
            {
                _cn.Open();
                Exec("PRAGMA foreign_keys = ON;");
                Exec("PRAGMA recursive_triggers = ON;");   // defence in depth: REPLACE deletions fire DELETE triggers
                Migrate(migrations ?? Migrations);
            }
            catch
            {
                Dispose();   // F-1: a failed open or migration must not leave the file open
                throw;
            }
        }

        /// <summary>Closes the connection. F-1: a pooled connection is also cleared from the pool so the file handle is released.</summary>
        public void Dispose()
        {
            var pooled = new SqliteConnectionStringBuilder(_cn.ConnectionString).Pooling;
            if (pooled) SqliteConnection.ClearPool(_cn);
            _cn.Dispose();
        }

        public int SchemaVersion => Convert.ToInt32(Scalar("SELECT COALESCE(MAX(version), 0) FROM schema_migrations"), CultureInfo.InvariantCulture);

        private void Migrate(IReadOnlyList<Migration> migrations)
        {
            Exec("CREATE TABLE IF NOT EXISTS schema_migrations (version INTEGER PRIMARY KEY, name TEXT NOT NULL, checksum TEXT NOT NULL, applied_utc TEXT NOT NULL);");
            var applied = new Dictionary<int, string>();
            using (var cmd = Cmd("SELECT version, checksum FROM schema_migrations"))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) applied[r.GetInt32(0)] = r.GetString(1);

            foreach (var kv in applied)
            {
                var m = migrations.FirstOrDefault(x => x.Version == kv.Key)
                    ?? throw new InvalidOperationException($"Database has migration {kv.Key}, unknown to this build (newer database?).");
                if (!string.Equals(m.Checksum, kv.Value, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Migration {kv.Key} checksum mismatch: the applied schema differs from this build.");
            }

            foreach (var m in migrations.Where(x => !applied.ContainsKey(x.Version)).OrderBy(x => x.Version))
            {
                using (var tx = _cn.BeginTransaction())
                {
                    Exec(m.Sql, tx);
                    using (var c = Cmd("INSERT INTO schema_migrations(version, name, checksum, applied_utc) VALUES ($v, $n, $c, $t)", tx))
                    {
                        c.Parameters.AddWithValue("$v", m.Version);
                        c.Parameters.AddWithValue("$n", m.Name);
                        c.Parameters.AddWithValue("$c", m.Checksum);
                        c.Parameters.AddWithValue("$t", Now());
                        c.ExecuteNonQuery();
                    }
                    tx.Commit();   // a failing migration rolls back entirely (Dispose without Commit)
                }
            }
        }

        // ------------------------------------------------------------------ projects and snapshots
        /// <summary>All projects in the store (id, name), oldest first (read-only; Batch 09 reopen).</summary>
        /// <summary>Complete, consistent copy of the database to a new file (SQLite VACUUM INTO). Refuses an existing target.</summary>
        public void CopyTo(string path)
        {
            if (File.Exists(path)) throw new InvalidOperationException($"File already exists: {path}.");
            Exec("VACUUM INTO $p", null, ("$p", path));
        }

        /// <summary>Stored canonical text of an immutable code profile (one parameter per line after the header), or null.</summary>
        public string? GetProfileCanonical(string hash) => Scalar("SELECT canonical FROM code_profile WHERE hash=$h", null, ("$h", hash)) as string;

        public IReadOnlyList<(string Id, string Name)> GetProjects()
        {
            var list = new List<(string, string)>();
            using (var c = Cmd("SELECT id, name FROM project ORDER BY created_utc, rowid"))
            using (var r = c.ExecuteReader()) while (r.Read()) list.Add((r.GetString(0), r.GetString(1)));
            return list;
        }

        public string CreateProject(string name)
        {
            var id = Guid.NewGuid().ToString("N");
            Exec("INSERT INTO project(id, name, created_utc) VALUES ($id, $n, $t)", null, ("$id", id), ("$n", name), ("$t", Now()));
            return id;
        }

        /// <summary>
        /// Stores an immutable input snapshot (canonical payload text supplied by the caller). Identical
        /// content for the same project and kind returns the existing snapshot (IsNew = false).
        /// </summary>
        public SnapshotInfo AddSnapshot(string projectId, string kind, string payload)
        {
            if (payload == null) throw new ArgumentNullException(nameof(payload));
            var sha = Sha256(payload);
            using (var tx = _cn.BeginTransaction())
            {
                var existing = Scalar("SELECT id FROM source_snapshot WHERE project_id=$p AND kind=$k AND sha256=$s", tx,
                    ("$p", projectId), ("$k", kind), ("$s", sha)) as string;
                bool isNew = existing == null;
                var id = existing ?? Guid.NewGuid().ToString("N");
                if (isNew)
                    Exec("INSERT INTO source_snapshot(id, project_id, kind, payload, sha256, created_utc) VALUES ($id,$p,$k,$pl,$s,$t)", tx,
                        ("$id", id), ("$p", projectId), ("$k", kind), ("$pl", payload), ("$s", sha), ("$t", Now()));
                // Current input state: a mutable pointer to the (immutable, deduplicated) snapshot, plus an
                // append-only history. A -> B -> A therefore re-points to A's existing snapshot (PM review #6 item 6).
                var current = Scalar("SELECT snapshot_id FROM input_state WHERE project_id=$p AND kind=$k", tx, ("$p", projectId), ("$k", kind)) as string;
                if (!string.Equals(current, id, StringComparison.Ordinal))
                {
                    Exec("INSERT INTO input_state(project_id, kind, snapshot_id, updated_utc) VALUES ($p,$k,$id,$t) " +
                         "ON CONFLICT(project_id, kind) DO UPDATE SET snapshot_id = excluded.snapshot_id, updated_utc = excluded.updated_utc", tx,
                        ("$p", projectId), ("$k", kind), ("$id", id), ("$t", Now()));
                    Exec("INSERT INTO input_state_history(project_id, kind, snapshot_id, recorded_utc) VALUES ($p,$k,$id,$t)", tx,
                        ("$p", projectId), ("$k", kind), ("$id", id), ("$t", Now()));
                }
                tx.Commit();
                return new SnapshotInfo(id, sha, isNew);
            }
        }

        /// <summary>Change detection against the CURRENT input state (not the newest stored snapshot).</summary>
        public bool HasChanged(string projectId, string kind, string payload)
        {
            var currentSha = Scalar("SELECT ss.sha256 FROM input_state st JOIN source_snapshot ss ON ss.id = st.snapshot_id " +
                                    "WHERE st.project_id=$p AND st.kind=$k", null, ("$p", projectId), ("$k", kind)) as string;
            return currentSha == null || !string.Equals(currentSha, Sha256(payload), StringComparison.Ordinal);
        }

        /// <summary>Snapshot currently representing the input of that kind, or null.</summary>
        public string? GetCurrentSnapshotId(string projectId, string kind) =>
            Scalar("SELECT snapshot_id FROM input_state WHERE project_id=$p AND kind=$k", null, ("$p", projectId), ("$k", kind)) as string;

        /// <summary>Ordered history of input states (snapshot IDs), oldest first.</summary>
        public IReadOnlyList<string> GetInputHistory(string projectId, string kind)
        {
            var list = new List<string>();
            using (var c = Cmd("SELECT snapshot_id FROM input_state_history WHERE project_id=$p AND kind=$k ORDER BY id"))
            {
                c.Parameters.AddWithValue("$p", projectId);
                c.Parameters.AddWithValue("$k", kind);
                using (var r = c.ExecuteReader()) while (r.Read()) list.Add(r.GetString(0));
            }
            return list;
        }

        public string GetSnapshotPayload(string snapshotId, out string sha256)
        {
            using (var c = Cmd("SELECT payload, sha256 FROM source_snapshot WHERE id=$id"))
            {
                c.Parameters.AddWithValue("$id", snapshotId);
                using (var r = c.ExecuteReader())
                {
                    if (!r.Read()) throw new KeyNotFoundException($"Snapshot {snapshotId} not found.");
                    var payload = r.GetString(0);
                    sha256 = r.GetString(1);
                    if (!string.Equals(Sha256(payload), sha256, StringComparison.Ordinal))
                        throw new InvalidOperationException($"Snapshot {snapshotId} content does not match its stored hash (corruption).");
                    return payload;
                }
            }
        }

        // ------------------------------------------------------------------ code profiles
        /// <summary>Stores the profile's canonical text under its hash (idempotent). The hash is recomputed by the profile.</summary>
        public void RegisterProfile(CodeProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var exists = Scalar("SELECT hash FROM code_profile WHERE hash=$h", null, ("$h", profile.Hash)) as string;
            if (exists != null) return;
            Exec("INSERT INTO code_profile(hash, profile_id, version, canonical, created_utc) VALUES ($h,$id,$v,$c,$t)", null,
                ("$h", profile.Hash), ("$id", profile.ProfileId), ("$v", profile.Version), ("$c", profile.Canonical), ("$t", Now()));
        }

        // ------------------------------------------------------------------ revisions and results
        public string CreateRevision(string projectId, string snapshotId, string profileHash, string engineVersion, string? parentId = null)
        {
            var id = Guid.NewGuid().ToString("N");
            Exec("INSERT INTO design_revision(id, project_id, parent_id, snapshot_id, profile_hash, engine_version, status, created_utc) " +
                 "VALUES ($id,$p,$par,$s,$h,$e,'Draft',$t)", null,
                ("$id", id), ("$p", projectId), ("$par", (object?)parentId ?? DBNull.Value), ("$s", snapshotId), ("$h", profileHash),
                ("$e", engineVersion), ("$t", Now()));
            return id;
        }

        /// <summary>
        /// Stores check results for a Draft revision in ONE transaction (all rows or none). Each result's
        /// definition is taken from the controlled registry by check ID (an unknown ID is stored BLOCKED) and
        /// the result is gated with the revision's own code profile (hash must match). The stored status is the
        /// gated status; the computed status, required/unresolved/provisional parameters and the registry
        /// version are stored as gate evidence.
        /// </summary>
        public void AddResults(string revisionId, CodeProfile profile, IEnumerable<CheckResult> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            Insert(revisionId, profile, results.Select(r => (r ?? throw new ArgumentNullException(nameof(results), "Null result."), (string?)null, (string?)null, (string?)null)));
        }

        /// <summary>
        /// Stores calculation records (computed check + governing load case + governing location + full trace of
        /// intermediate values) through the same registry gate and transaction as <see cref="AddResults"/>.
        /// </summary>
        public void AddCalculations(string revisionId, CodeProfile profile, IEnumerable<CalculationRecord> calculations)
        {
            if (calculations == null) throw new ArgumentNullException(nameof(calculations));
            Insert(revisionId, profile, calculations.Select(c =>
            {
                if (c == null) throw new ArgumentNullException(nameof(calculations), "Null calculation.");
                return (c.Result, (string?)c.LoadCaseId, (string?)c.Location, (string?)c.TraceJson());
            }));
        }

        /// <summary>
        /// Stores a multi-location check (e.g. RC04's four critical sections): ONE gated governing row in
        /// check_result (governing load case, location and trace) plus every location as an immutable
        /// check_result_detail row with its own computed status, utilization and full trace, in one transaction.
        /// </summary>
        public long AddCalculationSet(string revisionId, CodeProfile profile, CalculationRecord governing, IReadOnlyList<CalculationRecord> details)
        {
            if (governing == null) throw new ArgumentNullException(nameof(governing));
            if (details == null || details.Count == 0) throw new ArgumentException("At least one detail record required.", nameof(details));
            if (details.Any(d => d == null)) throw new ArgumentNullException(nameof(details), "Null detail.");
            if (details.Count(d => ReferenceEquals(d, governing)) != 1)
                throw new ArgumentException("The governing record must be exactly one of the detail records.", nameof(governing));
            if (details.Any(d => d.Result.CheckId != governing.Result.CheckId))
                throw new ArgumentException("All detail records must have the governing check ID.", nameof(details));
            long id = 0;
            Insert(revisionId, profile, new[] { (governing.Result, (string?)governing.LoadCaseId, (string?)governing.Location, (string?)governing.TraceJson()) },
                (tx, ids) =>
                {
                    id = ids[0];
                    for (int i = 0; i < details.Count; i++)
                    {
                        var d = details[i];
                        Exec("INSERT INTO check_result_detail(result_id, seq, governing, load_case, location, computed_status, utilization, reason, trace_json) " +
                             "VALUES ($id,$q,$g,$lc,$loc,$cs,$u,$re,$tr)", tx,
                            ("$id", id), ("$q", i), ("$g", ReferenceEquals(d, governing) ? 1 : 0), ("$lc", d.LoadCaseId), ("$loc", d.Location),
                            ("$cs", StatusText.Of(d.Result.Status)),
                            ("$u", d.Result.Utilization.HasValue ? (object)d.Result.Utilization.Value.Value : DBNull.Value),
                            ("$re", d.Result.Reason), ("$tr", d.TraceJson()));
                    }
                });
            return id;
        }

        /// <summary>Stores a <see cref="CalculationSet"/>: gated governing row plus all detail records.</summary>
        public long AddCalculationSet(string revisionId, CodeProfile profile, CalculationSet set)
        {
            if (set == null) throw new ArgumentNullException(nameof(set));
            return AddCalculationSet(revisionId, profile, set.Governing, set.Details);
        }

        public IReadOnlyList<StoredDetail> GetDetails(long resultId)
        {
            var list = new List<StoredDetail>();
            using (var c = Cmd("SELECT result_id, seq, governing, load_case, location, computed_status, utilization, reason, trace_json FROM check_result_detail WHERE result_id=$id ORDER BY seq"))
            {
                c.Parameters.AddWithValue("$id", resultId);
                using (var r = c.ExecuteReader())
                    while (r.Read())
                        list.Add(new StoredDetail
                        {
                            ResultId = r.GetInt64(0), Seq = r.GetInt32(1), Governing = r.GetInt32(2) == 1, LoadCaseId = r.GetString(3),
                            Location = r.GetString(4), ComputedStatus = r.GetString(5),
                            Utilization = r.IsDBNull(6) ? (double?)null : r.GetDouble(6), Reason = r.GetString(7), TraceJson = r.GetString(8),
                        });
            }
            return list;
        }

        private void Insert(string revisionId, CodeProfile profile, IEnumerable<(CheckResult Result, string? LoadCase, string? Location, string? Trace)> items,
            Action<SqliteTransaction, IReadOnlyList<long>>? after = null)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var results = items.ToList();
            var rev = GetRevision(revisionId);
            if (!string.Equals(rev.ProfileHash, profile.Hash, StringComparison.Ordinal))
                throw new InvalidOperationException($"Profile {profile.ProfileId} {profile.Version} ({profile.Hash}) is not the code profile of revision {revisionId} ({rev.ProfileHash}).");
            var rows = results.Select(x =>
            {
                var r = x.Result;
                var g = ProfileGate.Apply(_registry, r, profile);
                var clause = _registry.TryGet(r.CheckId, out var def) ? def.ClauseRef : "(no controlled definition)";
                var required = def != null ? string.Join(",", def.RequiredParameterIds) : "";
                return (Result: r, Gated: g, Clause: clause, Required: required, x.LoadCase, x.Location, x.Trace);
            }).ToList();
            using (var tx = _cn.BeginTransaction())
            {
                var ids = new List<long>();
                foreach (var (res, g, clause, required, lc, loc, trace) in rows)
                {
                    Exec("INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc, " +
                         "computed_status, required_parameters, unresolved_parameters, provisional_parameters, definition_registry_version, " +
                         "load_case, location, trace_json) " +
                         "VALUES ($r,$c,$s,$u,$b,$re,$cl,$t,$cs,$rq,$ur,$pv,$rv,$lc,$loc,$tr)", tx,
                        ("$lc", (object?)lc ?? DBNull.Value), ("$loc", (object?)loc ?? DBNull.Value), ("$tr", (object?)trace ?? DBNull.Value),
                        ("$r", revisionId), ("$c", res.CheckId), ("$s", StatusText.Of(g.Status)),
                        ("$u", res.Utilization.HasValue ? (object)res.Utilization.Value.Value : DBNull.Value),
                        ("$b", res.Basis.ToString()), ("$re", g.Reason), ("$cl", clause), ("$t", Now()),
                        ("$cs", StatusText.Of(res.Status)), ("$rq", required),
                        ("$ur", string.Join(",", g.UnresolvedParameters)), ("$pv", string.Join(",", g.ProvisionalParameters)),
                        ("$rv", _registry.Version));
                    ids.Add((long)Scalar("SELECT last_insert_rowid()", tx)!);
                }
                after?.Invoke(tx, ids);
                tx.Commit();
            }
        }

        /// <summary>
        /// Approves the revision RECORD (Draft → Approved). See <see cref="ApprovalMeaning"/>: approval does not
        /// assert engineering compliance and does not change any stored check status.
        /// </summary>
        public void Approve(string revisionId, string engineer)
        {
            if (string.IsNullOrWhiteSpace(engineer)) throw new ArgumentException("Approving engineer required.", nameof(engineer));
            int n = Exec("UPDATE design_revision SET status='Approved', approved_by=$e, approved_utc=$t WHERE id=$id AND status='Draft'", null,
                ("$e", engineer), ("$t", Now()), ("$id", revisionId));
            if (n != 1) throw new InvalidOperationException($"Revision {revisionId} is not a Draft revision.");
        }

        public RevisionInfo GetRevision(string revisionId)
        {
            using (var c = Cmd("SELECT id, project_id, parent_id, snapshot_id, profile_hash, engine_version, status, approved_by FROM design_revision WHERE id=$id"))
            {
                c.Parameters.AddWithValue("$id", revisionId);
                using (var r = c.ExecuteReader())
                {
                    if (!r.Read()) throw new KeyNotFoundException($"Revision {revisionId} not found.");
                    return new RevisionInfo
                    {
                        Id = r.GetString(0), ProjectId = r.GetString(1), ParentId = r.IsDBNull(2) ? null : r.GetString(2),
                        SnapshotId = r.GetString(3), ProfileHash = r.GetString(4), EngineVersion = r.GetString(5),
                        Status = r.GetString(6), ApprovedBy = r.IsDBNull(7) ? null : r.GetString(7),
                    };
                }
            }
        }

        /// <summary>All revisions of a project, oldest first (history is preserved).</summary>
        public IReadOnlyList<RevisionInfo> GetHistory(string projectId)
        {
            var ids = new List<string>();
            using (var c = Cmd("SELECT id FROM design_revision WHERE project_id=$p ORDER BY created_utc, rowid"))
            {
                c.Parameters.AddWithValue("$p", projectId);
                using (var r = c.ExecuteReader()) while (r.Read()) ids.Add(r.GetString(0));
            }
            return ids.Select(GetRevision).ToArray();
        }

        /// <summary>
        /// Engineering compliance of a revision, independent of approval (PM review of 479fa66, item 2).
        /// Final acceptance (<see cref="ComplianceSummary.AllChecksPass"/>, verdict PASS) requires ALL of:
        /// a defined mandatory check set; every mandatory check present; every stored result carrying
        /// profile-gate evidence (legacy rows have none and are never upgraded); every result's check known to
        /// the current registry with unchanged required parameters; and every gated status PASS or documented
        /// NOT APPLICABLE. An undefined mandatory set gives NOT VERIFIED. Stored statuses are never modified.
        /// </summary>
        public ComplianceSummary GetComplianceSummary(string revisionId, string? mandatorySetId)
        {
            var rev = GetRevision(revisionId);
            var results = GetResults(revisionId);
            var reasons = new List<string>();
            int Count(string st) => results.Count(r => r.Status == st);

            bool setDefined = mandatorySetId != null && _registry.TryGetMandatorySet(mandatorySetId, out _);
            _registry.TryGetMandatorySet(mandatorySetId ?? "", out var set);
            if (!setDefined)
                reasons.Add(mandatorySetId == null
                    ? "No mandatory check set specified."
                    : $"Mandatory check set '{mandatorySetId}' is not defined in {_registry.Version}.");

            var present = new HashSet<string>(results.Select(r => r.CheckId), StringComparer.Ordinal);
            var missing = set == null ? Array.Empty<string>() : set.CheckIds.Where(c => !present.Contains(c)).ToArray();
            if (missing.Length > 0) reasons.Add("Missing mandatory checks: " + string.Join(", ", missing) + ".");

            var noEvidence = results.Where(r => r.ComputedStatus == null || r.DefinitionRegistryVersion == null).Select(r => r.CheckId).ToArray();
            if (noEvidence.Length > 0) reasons.Add("Results without profile-gate evidence (legacy, status not upgraded): " + string.Join(", ", noEvidence) + ".");

            var unknown = results.Where(r => !_registry.TryGet(r.CheckId, out _)).Select(r => r.CheckId).ToArray();
            if (unknown.Length > 0) reasons.Add("Checks without a controlled definition: " + string.Join(", ", unknown) + ".");

            var changed = results.Where(r => _registry.TryGet(r.CheckId, out var d)
                    && !string.Equals(r.RequiredParameters, string.Join(",", d.RequiredParameterIds), StringComparison.Ordinal))
                .Select(r => r.CheckId).ToArray();
            if (changed.Length > 0) reasons.Add("Required parameters differ from the current definition: " + string.Join(", ", changed) + ".");

            bool complete = setDefined && missing.Length == 0 && noEvidence.Length == 0 && unknown.Length == 0 && changed.Length == 0;
            CheckStatus verdict;
            if (Count("FAIL") > 0) verdict = CheckStatus.Fail;
            else if (Count("BLOCKED") > 0) verdict = CheckStatus.Blocked;
            else if (!complete || Count("NOT VERIFIED") > 0 || results.Count == 0) verdict = CheckStatus.NotVerified;
            else verdict = CheckStatus.Pass;
            if (results.Count == 0) reasons.Add("No results stored.");

            return new ComplianceSummary
            {
                RevisionId = revisionId,
                RevisionApproved = rev.Status == "Approved",
                Total = results.Count,
                Pass = Count("PASS"), Fail = Count("FAIL"), Blocked = Count("BLOCKED"),
                NotVerified = Count("NOT VERIFIED"), NotApplicable = Count("NOT APPLICABLE"),
                Verdict = verdict,
                AllChecksPass = verdict == CheckStatus.Pass,
                MandatorySetDefined = setDefined,
                MissingMandatoryChecks = missing,
                ResultsWithoutGateEvidence = noEvidence,
                UnknownChecks = unknown,
                ChangedRequirements = changed,
                Reasons = reasons,
                Note = ApprovalMeaning,
            };
        }

        public IReadOnlyList<StoredResult> GetResults(string revisionId)
        {
            var list = new List<StoredResult>();
            using (var c = Cmd("SELECT id, revision_id, check_id, status, utilization, basis, reason, clause_ref, computed_status, required_parameters, unresolved_parameters, provisional_parameters, definition_registry_version, load_case, location, trace_json FROM check_result WHERE revision_id=$r ORDER BY id"))
            {
                c.Parameters.AddWithValue("$r", revisionId);
                using (var r = c.ExecuteReader())
                    while (r.Read())
                        list.Add(new StoredResult
                        {
                            Id = r.GetInt64(0), RevisionId = r.GetString(1), CheckId = r.GetString(2), Status = r.GetString(3),
                            Utilization = r.IsDBNull(4) ? (double?)null : r.GetDouble(4), Basis = r.GetString(5),
                            Reason = r.GetString(6), ClauseRef = r.GetString(7),
                            ComputedStatus = r.IsDBNull(8) ? null : r.GetString(8),
                            RequiredParameters = r.GetString(9), UnresolvedParameters = r.GetString(10), ProvisionalParameters = r.GetString(11),
                            DefinitionRegistryVersion = r.IsDBNull(12) ? null : r.GetString(12),
                            LoadCaseId = r.IsDBNull(13) ? null : r.GetString(13),
                            Location = r.IsDBNull(14) ? null : r.GetString(14),
                            TraceJson = r.IsDBNull(15) ? null : r.GetString(15),
                        });
            }
            return list;
        }

        public ResultTrace Trace(long resultId)
        {
            using (var c = Cmd(@"SELECT cr.id, cr.check_id, dr.id, dr.project_id, ss.id, ss.sha256, cp.hash, cp.profile_id, cp.version, dr.engine_version
                                 FROM check_result cr JOIN design_revision dr ON dr.id = cr.revision_id
                                 JOIN source_snapshot ss ON ss.id = dr.snapshot_id JOIN code_profile cp ON cp.hash = dr.profile_hash
                                 WHERE cr.id = $id"))
            {
                c.Parameters.AddWithValue("$id", resultId);
                using (var r = c.ExecuteReader())
                {
                    if (!r.Read()) throw new KeyNotFoundException($"Result {resultId} not found.");
                    return new ResultTrace
                    {
                        ResultId = r.GetInt64(0), CheckId = r.GetString(1), RevisionId = r.GetString(2), ProjectId = r.GetString(3),
                        SnapshotId = r.GetString(4), SnapshotSha256 = r.GetString(5), ProfileHash = r.GetString(6),
                        ProfileId = r.GetString(7), ProfileVersion = r.GetString(8), EngineVersion = r.GetString(9),
                    };
                }
            }
        }

        // ------------------------------------------------------------------ helpers
        internal static string Sha256(string text)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }

        /// <summary>Binds a Draft revision to one R1 foundation type and footing (immutable; once per revision).</summary>
        public void SetRevisionScope(string revisionId, FoundationType type, string footingRef)
        {
            if (string.IsNullOrWhiteSpace(footingRef)) throw new ArgumentException("Footing reference required.", nameof(footingRef));
            GetRevision(revisionId);
            if (Scalar("SELECT 1 FROM revision_scope WHERE revision_id = $r", null, ("$r", revisionId)) != null)
                throw new InvalidOperationException("Revision scope is already bound (immutable).");
            Exec("INSERT INTO revision_scope(revision_id, foundation_type, footing_ref, created_utc) VALUES ($r,$t,$f,$c)", null,
                ("$r", revisionId), ("$t", type.ToString()), ("$f", footingRef), ("$c", Now()));
        }

        /// <summary>The revision's bound foundation type and footing, or null when unbound.</summary>
        public (FoundationType Type, string FootingRef)? GetRevisionScope(string revisionId)
        {
            using (var c = Cmd("SELECT foundation_type, footing_ref FROM revision_scope WHERE revision_id = $r"))
            {
                c.Parameters.AddWithValue("$r", revisionId);
                using (var rd = c.ExecuteReader())
                    if (rd.Read()) return ((FoundationType)Enum.Parse(typeof(FoundationType), rd.GetString(0)), rd.GetString(1));
            }
            return null;
        }

        /// <summary>
        /// Completeness of the stored, gated results of a revision against the candidate set of its BOUND foundation type.
        /// An unbound revision is BLOCKED. Candidate sets are unapproved, so the verdict is never PASS in R1.
        /// </summary>
        public CompletenessReport GetCompleteness(string revisionId)
        {
            GetRevision(revisionId);
            var scope = GetRevisionScope(revisionId);
            var results = GetResults(revisionId).Select(r => new KeyValuePair<string, CheckStatus>(r.CheckId, ParseStatus(r.Status)));
            if (scope == null)
                return new CompletenessReport { RevisionId = revisionId, Verdict = CheckStatus.Blocked,
                    Reasons = new[] { "Revision is not bound to a foundation type (SetRevisionScope)." } };
            return CheckCompleteness.Evaluate(revisionId, scope.Value.Type, scope.Value.FootingRef, results, CandidateCheckSets.For(scope.Value.Type));
        }

        private static CheckStatus ParseStatus(string s) => s switch
        {
            "PASS" => CheckStatus.Pass, "FAIL" => CheckStatus.Fail, "BLOCKED" => CheckStatus.Blocked,
            "NOT APPLICABLE" => CheckStatus.NotApplicable, _ => CheckStatus.NotVerified,
        };

        private static string Now() => DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

        private SqliteCommand Cmd(string sql, SqliteTransaction? tx = null)
        {
            var c = _cn.CreateCommand();
            c.CommandText = sql;
            c.Transaction = tx;
            return c;
        }

        private int Exec(string sql, SqliteTransaction? tx = null, params (string Name, object? Value)[] ps)
        {
            using (var c = Cmd(sql, tx))
            {
                foreach (var (n, v) in ps) c.Parameters.AddWithValue(n, v ?? DBNull.Value);
                return c.ExecuteNonQuery();
            }
        }

        private object? Scalar(string sql, SqliteTransaction? tx = null, params (string Name, object? Value)[] ps)
        {
            using (var c = Cmd(sql, tx))
            {
                foreach (var (n, v) in ps) c.Parameters.AddWithValue(n, v ?? DBNull.Value);
                var o = c.ExecuteScalar();
                return o is DBNull ? null : o;
            }
        }
    }
}
