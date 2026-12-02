using System;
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
        };

        public const int CurrentSchemaVersion = 1;
        private readonly SqliteConnection _cn;

        /// <summary>Opens (or creates) the database and applies pending migrations.</summary>
        public KsdStore(string connectionString, IReadOnlyList<Migration>? migrations = null)
        {
            _cn = new SqliteConnection(connectionString);
            _cn.Open();
            Exec("PRAGMA foreign_keys = ON;");
            Migrate(migrations ?? Migrations);
        }

        public void Dispose() => _cn.Dispose();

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
            var existing = Scalar("SELECT id FROM source_snapshot WHERE project_id=$p AND kind=$k AND sha256=$s", null,
                ("$p", projectId), ("$k", kind), ("$s", sha)) as string;
            if (existing != null) return new SnapshotInfo(existing, sha, false);
            var id = Guid.NewGuid().ToString("N");
            Exec("INSERT INTO source_snapshot(id, project_id, kind, payload, sha256, created_utc) VALUES ($id,$p,$k,$pl,$s,$t)", null,
                ("$id", id), ("$p", projectId), ("$k", kind), ("$pl", payload), ("$s", sha), ("$t", Now()));
            return new SnapshotInfo(id, sha, true);
        }

        /// <summary>Change detection: true when the payload differs from the latest snapshot of that kind (or none exists).</summary>
        public bool HasChanged(string projectId, string kind, string payload)
        {
            var latest = Scalar("SELECT sha256 FROM source_snapshot WHERE project_id=$p AND kind=$k ORDER BY created_utc DESC, rowid DESC LIMIT 1", null,
                ("$p", projectId), ("$k", kind)) as string;
            return latest == null || !string.Equals(latest, Sha256(payload), StringComparison.Ordinal);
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

        /// <summary>Adds results to a Draft revision in ONE transaction: all rows or none.</summary>
        public void AddResults(string revisionId, IEnumerable<(CheckResult Result, string ClauseRef)> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            using (var tx = _cn.BeginTransaction())
            {
                foreach (var (res, clause) in results)
                {
                    Exec("INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc) " +
                         "VALUES ($r,$c,$s,$u,$b,$re,$cl,$t)", tx,
                        ("$r", revisionId), ("$c", res.CheckId), ("$s", StatusText.Of(res.Status)),
                        ("$u", res.Utilization.HasValue ? (object)res.Utilization.Value.Value : DBNull.Value),
                        ("$b", res.Basis.ToString()), ("$re", res.Reason), ("$cl", clause ?? ""), ("$t", Now()));
                }
                tx.Commit();
            }
        }

        /// <summary>Raw insert used to prove database-level constraints (tests); still transactional.</summary>
        public void AddRawResults(string revisionId, IEnumerable<(string CheckId, string Status, double? U)> rows)
        {
            using (var tx = _cn.BeginTransaction())
            {
                foreach (var (id, status, u) in rows)
                    Exec("INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc) " +
                         "VALUES ($r,$c,$s,$u,'Final','raw','',$t)", tx,
                        ("$r", revisionId), ("$c", id), ("$s", status), ("$u", u.HasValue ? (object)u.Value : DBNull.Value), ("$t", Now()));
                tx.Commit();
            }
        }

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

        public IReadOnlyList<StoredResult> GetResults(string revisionId)
        {
            var list = new List<StoredResult>();
            using (var c = Cmd("SELECT id, revision_id, check_id, status, utilization, basis, reason, clause_ref FROM check_result WHERE revision_id=$r ORDER BY id"))
            {
                c.Parameters.AddWithValue("$r", revisionId);
                using (var r = c.ExecuteReader())
                    while (r.Read())
                        list.Add(new StoredResult
                        {
                            Id = r.GetInt64(0), RevisionId = r.GetString(1), CheckId = r.GetString(2), Status = r.GetString(3),
                            Utilization = r.IsDBNull(4) ? (double?)null : r.GetDouble(4), Basis = r.GetString(5),
                            Reason = r.GetString(6), ClauseRef = r.GetString(7),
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

        /// <summary>Executes arbitrary SQL (tests use it to prove that triggers reject tampering).</summary>
        public int ExecuteRaw(string sql) => Exec(sql);

        // ------------------------------------------------------------------ helpers
        internal static string Sha256(string text)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }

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
