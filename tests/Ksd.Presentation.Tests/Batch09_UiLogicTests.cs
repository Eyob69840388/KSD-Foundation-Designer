using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation;
using Ksd.Presentation.Model;
using Xunit;

namespace Ksd.Presentation.Tests
{
    /// <summary>
    /// Batch 09 UI-logic helpers. <see cref="TestProfiles"/> is TEST ONLY (same construction as the Batch 08 benchmark profile: unresolved
    /// parameters take their informational candidate or textbook values). The production provider is used where honesty of the shipped
    /// behaviour is under test.
    /// </summary>
    internal sealed class TestProfiles : ICodeProfileProvider
    {
        private static readonly Dictionary<string, double> Extra = new Dictionary<string, double>
        {
            ["P31"] = 0.45, ["P32"] = 0.7, ["P18"] = 2.0, ["P22"] = 0.3, ["P10"] = 0.5, ["P11"] = 1.5, ["P12"] = 1, ["P13"] = 40, ["P14"] = 1,
        };
        private static readonly CodeProfile Seed = EthEc2015.Seed();
        public static readonly CodeProfile Profile = new CodeProfile(Seed.ProfileId, "test-b09-candidates", Seed.Jurisdiction,
            Seed.Parameters.Select(p => p.Value.HasValue ? p
                : new ParameterRecord(p.Id, p.Name, p.CandidateValues.Count > 0 ? p.CandidateValues[0] : Extra[p.Id], p.Unit, p.Standard, p.Clause,
                    SourceType.PublicObserved, "TEST ONLY: candidate value for benchmarking (not verified)")));
        public IReadOnlyList<string> Available => new[] { Seed.ProfileId };
        public CodeProfile Get(string id) => id == Seed.ProfileId ? Profile : throw new KeyNotFoundException(id);
    }

    internal sealed class ScriptedUi : IUserInteraction
    {
        public bool ConfirmAnswer = true;
        public readonly List<string> Messages = new List<string>();
        public string? OpenFile(string title, string filter) => null;
        public string? SaveFile(string title, string filter, string defaultName) => null;
        public bool Confirm(string message) { Messages.Add("?" + message); return ConfirmAnswer; }
        public void Inform(string message) => Messages.Add(message);
    }

    internal static class T
    {
        public static ProjectDocument Doc()
        {
            var d = new ProjectDocument();
            d.Info.Name = "B09 test";
            d.Settings.Geotechnical = new GeotechnicalInput { AllowablePressureKPa = 250, AllowableBasis = AllowableBasis.Gross, AllowableSource = "test report",
                UlsDesignBearingResistanceKPa = 400, DesignInterfaceFrictionTanDelta = 0.4 };
            d.Settings.Detailing = new DetailingInput
            {
                AggregateSizeMm = 20, ExposureClass = "XC2", StructuralClass = "S4", MinCoverDurabilityMm = 25, CoverDeviationMm = 10,
                BottomCasting = CastingCondition.PreparedGround, CrackWidthLimitMm = 0.3, CrackWidthLimitProvenance = "spec",
                CrackLoadDuration = CrackLoadDuration.ShortTerm, CharacteristicTensileStrength5MPa = 2.0, TensileStrengthJustification = "C30/37 table (test)",
                TensileStrengthProvenance = "test", LapsPresent = false,
            };
            d.Settings.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" };
            return d;
        }

        /// <summary>F01, column c (m), SLS N_s and ULS 1.4·N_s (γ_G 1.35), concentric, engineer-confirmed.</summary>
        public static FoundationRecord F01(string id, double nSls, double x = 0, double y = 0, double c = 0.4) => new FoundationRecord
        {
            Ref = id, Type = FoundationType.F01, SupportCxM = c, SupportCyM = c, X = x, Y = y,
            Combinations =
            {
                new CombinationRecord { Id = "SLS", Situation = DesignSituation.SLS, SlsType = SlsCombinationType.QuasiPermanent, PermanentFactor = 1, SurchargeFactor = 1, UpliftFactor = 1, Fz = -nSls, ConfirmedBy = "eng" },
                new CombinationRecord { Id = "ULS", Situation = DesignSituation.ULS, PermanentFactor = 1.35, SurchargeFactor = 1, UpliftFactor = 1, Fz = -1.4 * nSls, ConfirmedBy = "eng" },
            },
        };

        public static ProjectWorkspace Ws(params FoundationRecord[] recs)
        {
            var d = Doc(); d.Foundations.AddRange(recs);
            return new ProjectWorkspace(d, new TestProfiles());
        }

        public static string TempFile() => Path.Combine(Path.GetTempPath(), "ksd-b09-" + Guid.NewGuid().ToString("N") + ".ksdproj");

        public static string SnapshotJson(string units = "kN_m_C", bool? locked = true)
        {
            var fx = new[] { true, true, true, true, true, true };
            var s = new ReactionSnapshot(new SourceIdentity("ETABS", "22.7.0", 22.7, @"D:\KSD-B09\disposable.EDB", locked, units, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)), "test",
                new[] { new SourceSupport("1", 10, 20, 0, fx, false), new SourceSupport("2", 16, 20, 0, fx, false) },
                new[] { new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"), new SourceCombination("SLS1", SourceComboType.LinearAdditive, "0"),
                        new SourceCombination("RSA-X", SourceComboType.Envelope, "1") },
                new[]
                {
                    new SourceReactionRow("1", "ULS1", "", 0, 0, 0, 2100, 0, 0, 0), new SourceReactionRow("1", "SLS1", "", 0, 0, 0, 1500, 0, 0, 0),
                    new SourceReactionRow("2", "ULS1", "", 0, 0, 0, 2000, 0, 0, 0), new SourceReactionRow("2", "SLS1", "", 0, 0, 0, 1450, 0, 0, 0),
                    new SourceReactionRow("1", "RSA-X", "Max", 0, 0, 0, 300, 0, 0, 0),
                }, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)) { Origin = "simulated" };
            return ReactionSnapshotJson.Serialize(s);
        }
    }

    // ------------------------------------------------------------------ project creation and reopening, persistence
    public sealed class B9_ProjectLifecycleTests
    {
        [Fact]
        public async Task Create_save_reopen_preserves_inputs_designs_and_engine_results()
        {
            var path = T.TempFile(); var ui = new ScriptedUi();
            try
            {
                double u1; string label1;
                using (var vm = new MainViewModel(new TestProfiles(), ui))
                {
                    vm.Workspace.Edit(d => { d.Info = T.Doc().Info; d.Settings = T.Doc().Settings; d.Foundations.Add(T.F01("F1", 1500)); });
                    await vm.Sizing.RunAsync(new[] { "F1" }, CancellationToken.None);
                    var rep = vm.Save(path)!;
                    Assert.Single(rep.NewRevisions);
                    Assert.False(vm.Workspace.HasUnsavedChanges);
                    u1 = vm.Sizing.Rows.Single().MaxUtilization!.Value; label1 = vm.Sizing.Rows.Single().Status.Label;
                    Assert.Single(vm.RevisionHistory);
                }
                using (var vm2 = new MainViewModel(new TestProfiles(), ui))
                {
                    vm2.Open(path);
                    var rec = vm2.Workspace.Document.Get("F1");
                    Assert.Equal(2800, rec.Design!.LMm);                      // 2700 before R1-T8 (peak pressure × 1.07)
                    Assert.False(vm2.Workspace.IsStale(rec));
                    Assert.NotNull(rec.Design.RevisionId);
                    // re-derived by the engine on reopen, identical (unrounded) to the original session
                    Assert.Equal(u1, vm2.Sizing.Rows.Single().MaxUtilization!.Value);
                    Assert.Equal(label1, vm2.Sizing.Rows.Single().Status.Label);
                    Assert.Single(vm2.RevisionHistory);
                    Assert.False(vm2.Workspace.HasUnsavedChanges);
                }
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Create_refuses_to_overwrite_an_existing_file_and_open_errors_are_reported_not_thrown()
        {
            var path = T.TempFile();
            try
            {
                using (ProjectRepository.Create(path, T.Doc())) { }
                Assert.Throws<InvalidOperationException>(() => ProjectRepository.Create(path, T.Doc()));
                var ui = new ScriptedUi();
                using var vm = new MainViewModel(new TestProfiles(), ui);
                vm.Open(path + ".missing");
                Assert.Contains(ui.Messages, m => m.StartsWith("Could not open the project", StringComparison.Ordinal));
                var junk = T.TempFile(); File.WriteAllText(junk, "not a database");
                try { vm.Open(junk); } finally { File.Delete(junk); }
                Assert.Equal(2, ui.Messages.Count(m => m.StartsWith("Could not open", StringComparison.Ordinal)));
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Approved_revision_is_never_overwritten_and_unverified_designs_cannot_be_approved()
        {
            var path = T.TempFile();
            try
            {
                var ws = T.Ws(T.F01("F1", 1500));
                await ws.SizeAsync(new[] { "F1" }, null, CancellationToken.None);
                using var repo = ProjectRepository.Create(path, ws.Document);
                repo.Save(ws);
                var rev = ws.Document.Get("F1").Design!.RevisionId!;
                // PRELIMINARY design: approval refused by the UI guard
                var ex = Assert.Throws<InvalidOperationException>(() => repo.Approve(ws, "F1", "eng"));
                Assert.Contains("only a current VERIFIED FEASIBLE design can be approved", ex.Message);
                // record approved at store level (simulates a previously approved revision), then the engineer edits and re-designs
                repo.Store.Approve(rev, "eng");
                ws.Evaluate("F1", 2800, 2800, 500, new BarSpec(16, 150), new BarSpec(16, 150));
                var r2 = repo.Save(ws);
                Assert.Contains(r2.Messages, m => m.Contains("approved revision " + rev + " preserved unchanged"));
                var hist = repo.History();
                Assert.Equal("Approved", hist.Single(h => h.RevisionId == rev).Status);
                var child = hist.Single(h => h.RevisionId == r2.NewRevisions.Single());
                Assert.Equal(rev, child.ParentId);
                Assert.NotEqual("Approved", child.Status);
                Assert.True(repo.InputHistory().Count >= 2);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Grouping_history_and_calculation_revisions_are_persisted()
        {
            var path = T.TempFile();
            try
            {
                var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1450, 6));
                await ws.GroupAsync(null, CancellationToken.None);
                using (var repo = ProjectRepository.Create(path, ws.Document)) repo.Save(ws);
                using var re = ProjectRepository.Open(path, out var doc);
                Assert.Contains(doc.GroupingHistory, e => e.Action == "Recommend");
                Assert.Equal(ws.Document.GroupingHistory.Count, doc.GroupingHistory.Count);
            }
            finally { File.Delete(path); }
        }
    }

    // ------------------------------------------------------------------ import and input validation
    public sealed class B9_ImportTests
    {
        private static ImportViewModel Loaded(ProjectWorkspace ws, string? json = null)
        {
            var vm = new ImportViewModel(ws, new ScriptedUi());
            vm.LoadText(json ?? T.SnapshotJson());
            return vm;
        }

        [Fact]
        public void Import_requires_engineer_confirmation_and_declared_founding_distance_then_maps_reactions()
        {
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            var vm = Loaded(ws);
            var s = vm.Session;
            Assert.Null(vm.Error);
            Assert.Contains("kN_m_C", s.UnitsText);
            Assert.Contains("NOT CONFIRMED UNCHANGED", s.ProtectionText);   // no file fingerprints in this simulated snapshot
            Assert.True(s.HasNonConcurrent);
            var rsa = s.Combinations.Single(c => c.Name == "RSA-X");
            rsa.Include = true;
            Assert.False(rsa.Include);                                       // non-concurrent results cannot be included in R1
            Assert.StartsWith("Not concurrent", rsa.R1Status);

            Assert.Contains(vm.ValidationMessages, m => m.Contains("founding plane"));
            foreach (var p in s.Supports) p.Selected = true;
            s.ProposeColumnFootings();
            Assert.Equal(2, s.Definitions.Count);
            foreach (var c in s.Combinations.Where(c => c.Concurrent)) c.Include = true;
            Assert.Contains(s.Validate(), m => m.Contains("not confirmed by the engineer"));
            Assert.Null(vm.Apply());                                         // refused while validation errors remain
            Assert.NotNull(vm.Error);
            foreach (var c in s.Combinations.Where(c => c.Include)) c.ConfirmedBy = "eng";
            s.SupportToFoundingPlaneM = 1.5;
            foreach (var d in s.Definitions) { d.SupportCxM = 0.4; d.SupportCyM = 0.4; }
            // CI-5 (R1-T10): RSA-X is not mapped, so it must be acknowledged; a later change of the selection needs a new acknowledgement
            Assert.Contains("RSA-X", Assert.Single(s.Validate()));
            s.UnmappedAcknowledgedBy = "eng";
            Assert.Empty(s.Validate());
            s.Combinations.Single(c => c.Name == "ULS1").Include = false;
            Assert.Contains("ULS1", Assert.Single(s.Validate()));
            s.Combinations.Single(c => c.Name == "ULS1").Include = true;
            s.Combinations.Single(c => c.Name == "SLS1").SlsType = SlsCombinationType.QuasiPermanent;
            Assert.Empty(s.Validate());

            var o = vm.Apply()!;
            Assert.True(o.ShowRsaNotice);
            Assert.Contains(o.Excluded, e => e.StartsWith("RSA-X", StringComparison.Ordinal));
            Assert.Equal(new[] { "F-1", "F-2" }, o.Footings);
            var f1 = ws.Document.Get("F-1");
            Assert.Equal(2, f1.Combinations.Count);
            Assert.Equal(-1.5, f1.FoundingLevelZ, 9);
            Assert.Equal(10, f1.X, 9);
            Assert.Equal(-1500, f1.Combinations.Single(c => c.Id == "SLS1").Fz, 6);   // reaction on the structure → action on the footing
            Assert.Equal(DesignSituation.ULS, f1.Combinations.Single(c => c.Id == "ULS1").Situation);
            Assert.Equal(SlsCombinationType.QuasiPermanent, f1.Combinations.Single(c => c.Id == "SLS1").SlsType);
            Assert.Single(vm.Provenance);
            Assert.Equal(new[] { "RSA-X" }, vm.Provenance[0].UnmappedCombinations); Assert.Equal("eng", vm.Provenance[0].UnmappedAcknowledgedBy);
            Assert.Equal(ReactionSnapshotJson.Sha256(T.SnapshotJson()), vm.Provenance[0].SnapshotSha256);
        }

        [Fact]
        public void Runbook_sample_snapshot_loads_and_is_marked_simulated()
        {
            var dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "KSD.FoundationDesigner.sln"))) dir = Path.GetDirectoryName(dir);
            var json = File.ReadAllText(Path.Combine(dir!, "docs", "dev", "Batch-09", "sample-snapshot.json"));
            var vm = Loaded(new ProjectWorkspace(T.Doc(), new TestProfiles()), json);
            Assert.Null(vm.Error);
            Assert.Equal(3, vm.Session.Supports.Count);
            Assert.Contains("Origin SIMULATED", vm.Session.ProtectionText);
        }

        [Fact]
        public void Unreadable_snapshot_invalid_units_and_unlocked_models_are_reported()
        {
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            var bad = Loaded(ws, "{ not json");
            Assert.StartsWith("Snapshot not readable", bad.Error);
            var units = Loaded(ws, T.SnapshotJson(units: "bogus_units"));
            Assert.Contains(units.ValidationMessages, m => m.StartsWith("BLOCKED", StringComparison.Ordinal));
            var unlocked = Loaded(ws, T.SnapshotJson(locked: false));
            Assert.Contains(unlocked.ValidationMessages, m => m.Contains("not locked"));
        }

        [Fact]
        public void Field_parsing_rejects_invalid_values_without_changing_the_document()
        {
            var ws = new ProjectWorkspace(T.Doc(), new TestProfiles());
            var setup = new ProjectSetupViewModel(ws);
            var fck = setup.Fields.Single(f => f.Label == "Concrete f_ck");
            int v0 = ws.Version;
            fck.Value = "thirty";
            Assert.NotNull(fck.Error);
            Assert.Equal(30, ws.Document.Settings.FckMPa);
            Assert.Equal(v0, ws.Version);
            fck.Value = "35";
            Assert.Null(fck.Error);
            Assert.Equal(35, ws.Document.Settings.FckMPa);
            var wt = setup.Fields.Single(f => f.Label == "Water table depth below ground");
            wt.Value = "";
            Assert.Null(ws.Document.Settings.WaterTableDepthM);
            var settings = new DesignSettingsViewModel(ws);
            var bars = settings.Basic.Single(f => f.Label == "Bar diameters (catalogue)");
            bars.Value = "16, 12, 20, 12";
            Assert.Equal(new double[] { 12, 16, 20 }, ws.Document.Sizing.BarDiameters);
            bars.Value = "12, -4";
            Assert.NotNull(bars.Error);
            Assert.Equal(new double[] { 12, 16, 20 }, ws.Document.Sizing.BarDiameters);
            var mode = settings.Basic.Single(f => f.Label == "Plan mode");
            Assert.Contains("Square", mode.Choices);
        }

        [Fact]
        public void Code_verification_table_shows_pending_parameters_as_blocking_in_production()
        {
            var ws = new ProjectWorkspace(T.Doc(), new ProductionProfileProvider());
            var setup = new ProjectSetupViewModel(ws);
            Assert.Contains(setup.Parameters, p => p.Value == "(null)" && p.Status.Contains("BLOCKED"));
            Assert.DoesNotContain(setup.Parameters, p => p.Status.StartsWith("VERIFIED", StringComparison.Ordinal) && p.Value == "(null)");
            Assert.Contains("no design can be VERIFIED FEASIBLE", setup.VerificationSummary);
        }
    }

    // ------------------------------------------------------------------ foundation list
    public sealed class B9_FoundationListTests
    {
        [Fact]
        public void Filter_sort_select_bulk_edit_and_missing_input_indicators()
        {
            var noUls = T.F01("F3", 900); noUls.Combinations.RemoveAll(c => c.Situation == DesignSituation.ULS);
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 2500), noUls);
            var vm = new FoundationListViewModel(ws);
            Assert.Equal(new[] { "F1", "F2", "F3" }, vm.Rows.Select(r => r.Ref));
            vm.Sort = FoundationSort.MaxCompression;
            Assert.Equal("F2", vm.Rows[0].Ref);
            vm.MissingOnly = true;
            Assert.Contains(vm.Rows, r => r.Ref == "F3" && r.MissingText.Contains("No ULS combination"));
            Assert.DoesNotContain(vm.Rows, r => r.Missing.Any(m => m.Contains("ULS")) && r.Ref != "F3");
            vm.MissingOnly = false; vm.Filter = "F1";
            Assert.Single(vm.Rows);
            vm.Filter = "";
            vm.SelectAll();
            Assert.Equal(3, ws.Selection.Count);
            Assert.All(vm.Rows, r => Assert.True(r.IsSelected));
            int n = vm.BulkEdit(r => r.LockedThicknessMm = 600);
            Assert.Equal(3, n);
            Assert.All(ws.Document.Foundations, f => Assert.Equal(600, f.LockedThicknessMm));
            vm.ClearSelection();
            vm.EditOne("F2", r => r.Notes = "edge");
            Assert.Equal("edge", ws.Document.Get("F2").Notes);
            var added = vm.AddManual(FoundationType.F02);
            Assert.Contains(vm.Rows, r => r.Ref == added.Ref && r.MissingText.Contains("localized-loading"));
            vm.Delete(new[] { added.Ref });
            Assert.DoesNotContain(ws.Document.Foundations, f => f.Ref == added.Ref);
        }
    }

    // ------------------------------------------------------------------ sizing, progress, cancellation, manual override, staleness
    public sealed class B9_SizingTests
    {
        [Fact]
        public async Task Individual_sizing_matches_the_engine_and_hand_calculation()
        {
            var ws = T.Ws(T.F01("F1", 1500));
            var vm = new SizingViewModel(ws);
            await vm.RunAsync(new[] { "F1" }, CancellationToken.None);
            var rec = ws.Document.Get("F1");
            // independent: A ≥ 1500/(250 − 25h − 18(1.5 − h)) → 2700 mm square (Batch 08 benchmark); with 250/1.07 (R1-T8) → 2800 mm
            Assert.Equal(2800, rec.Design!.LMm); Assert.Equal(2800, rec.Design.BMm);
            Assert.Equal(SizingOutcome.PreliminaryOptimum, rec.Design.Outcome);
            var row = vm.Rows.Single();
            Assert.Equal(DisplayStatus.PreliminaryScreening, row.Status.Status);
            Assert.False(row.Status.PresentableAsCompliant);
            Assert.Equal("established", row.Optimality);
            // UI-to-engine consistency: same candidate and identical unrounded utilization as a direct engine call
            var direct = FootingSizer.Size(ModelFactory.Template(ws.Document, rec, ws.Profile), ModelFactory.Preferences(ws.Document, rec));
            Assert.Equal(direct.Best!.Id, ws.State("F1")!.Sizing!.Best!.Id);
            var maxU = direct.Best.Result!.Summary.Rows.Where(r => r.Utilization.HasValue).Max(r => r.Utilization!.Value);
            Assert.Equal(maxU, row.MaxUtilization);
            Assert.Equal(direct.Best.GoverningCheck, row.GoverningCheck);
            Assert.Equal(direct.PipelineEvaluations, row.Evaluations);
        }

        [Fact]
        public async Task Bulk_sizing_runs_off_the_calling_thread_and_reports_progress()
        {
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1200, 6), T.F01("F3", 1800, 12));
            var vm = new SizingViewModel(ws);
            var seen = new List<(int Done, int Thread)>();
            vm.ProgressFactory = h => new SyncProgress<SizingProgress>(p => { seen.Add((p.Done, Environment.CurrentManagedThreadId)); h(p); });
            int caller = Environment.CurrentManagedThreadId;
            await vm.RunAllCommand.ExecuteAsync();
            Assert.Null(vm.RunAllCommand.LastError);
            Assert.Equal(6, seen.Count);
            Assert.Equal(3, seen.Max(s => s.Done));
            Assert.All(seen, s => Assert.NotEqual(caller, s.Thread));
            Assert.Equal(1.0, vm.Progress);
            Assert.All(ws.Document.Foundations, f => Assert.True(f.Design!.LMm > 0));
            Assert.Equal(new[] { 2800.0, 2500, 3000 }, ws.Document.Foundations.Select(f => f.Design!.LMm));
        }

        [Fact]
        public async Task Cancellation_keeps_completed_results_and_leaves_the_rest_unchanged()
        {
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1200, 6), T.F01("F3", 1800, 12));
            var vm = new SizingViewModel(ws);
            using var cts = new CancellationTokenSource();
            vm.ProgressFactory = h => new SyncProgress<SizingProgress>(p => { h(p); if (p.Done == 1) cts.Cancel(); });
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => vm.RunAsync(new[] { "F1", "F2", "F3" }, cts.Token));
            Assert.StartsWith("Cancelled", vm.ProgressText);
            Assert.NotNull(ws.Document.Get("F1").Design);
            Assert.Null(ws.Document.Get("F3").Design);
            // command path: cancellation is reported, not thrown
            var cmd = new AsyncCommand(ct => { ct.ThrowIfCancellationRequested(); return Task.CompletedTask; });
            cmd.Cancel();
            var t = cmd.ExecuteAsync(); await t;
        }

        [Fact]
        public void Sizing_inside_one_foundation_observes_cancellation()
        {
            var ws = T.Ws(T.F01("F1", 1500));
            ws.Edit(d => { d.Sizing.Mode = PlanMode.Independent; d.Sizing.MaxLMm = 6000; d.Sizing.MaxBMm = 6000; });
            var rec = ws.Document.Get("F1");
            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
            Assert.ThrowsAny<OperationCanceledException>(() => FootingSizer.Size(ModelFactory.Template(ws.Document, rec, ws.Profile), ModelFactory.Preferences(ws.Document, rec), cts.Token));
        }

        [Fact]
        public async Task Manual_override_is_re_evaluated_by_the_engine_and_invalid_overrides_are_refused()
        {
            var ws = T.Ws(T.F01("F1", 1500));
            var vm = new SizingViewModel(ws);
            await vm.RunAsync(new[] { "F1" }, CancellationToken.None);
            var r = vm.ApplyManual("F1", 2600, 2600, 500, new BarSpec(16, 150), new BarSpec(16, 150))!;
            Assert.NotNull(r);
            Assert.Equal(CheckStatus.Fail, r["GT01-BEARING-SLS"]!.Governing!.Result.Status);   // 2600 is below the bearing requirement
            var rec = ws.Document.Get("F1");
            Assert.Equal(DesignSource.Manual, rec.Design!.Source);
            Assert.Equal(DisplayStatus.Failed, ws.Badge(rec).Status);
            Assert.Equal("manual (not optimized)", vm.Rows.Single().Optimality);
            Assert.Null(vm.ApplyManual("F1", 300, 300, 500, new BarSpec(16, 150), new BarSpec(16, 150)));
            Assert.StartsWith("Invalid manual design", vm.ManualMessage);
            Assert.Equal(2600, rec.Design.LMm);                                   // refused override does not touch the design
        }

        [Fact]
        public async Task Input_edits_invalidate_results_but_plan_position_does_not()
        {
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1450, 6));
            await ws.GroupAsync(null, CancellationToken.None);
            var vm = new SizingViewModel(ws);
            var rec = ws.Document.Get("F1");
            Assert.False(ws.IsStale(rec)); Assert.False(ws.GroupingStale);
            ws.Edit(d => d.Get("F1").X = 3.3);
            Assert.False(ws.IsStale(rec));
            ws.Edit(d => d.Get("F1").Combinations[0].Fz = -1600);
            Assert.True(ws.IsStale(rec));
            Assert.True(ws.GroupingStale);
            Assert.Equal(DisplayStatus.Stale, ws.Badge(rec).Status);
            var row = vm.Rows.Single(x => x.Ref == "F1");
            Assert.Null(row.MaxUtilization); Assert.Equal("", row.GoverningCheck);
            var results = new ResultsViewModel(ws) { Reference = "F1" };
            Assert.Empty(results.Checks);                                         // stale engine results are not displayed as current
            Assert.Contains("NOT A VERIFIED DESIGN", results.ReportPreview());
            ws.Edit(d => d.Get("F2").Notes = "x");
            Assert.False(ws.IsStale(ws.Document.Get("F2")));
            ws.Edit(d => d.Settings.FckMPa = 35);                                // project-level edits invalidate every design
            Assert.True(ws.IsStale(ws.Document.Get("F2")));
        }

        [Fact]
        public async Task Production_profile_sizing_is_blocked_with_actionable_explanations()
        {
            var d = T.Doc(); d.Foundations.Add(T.F01("F1", 1500));
            var ws = new ProjectWorkspace(d, new ProductionProfileProvider());
            await ws.SizeAsync(new[] { "F1" }, null, CancellationToken.None);
            var rec = ws.Document.Get("F1");
            // every candidate is BLOCKED by pending parameters: no optimum is ever reported (Blocked, or SearchIncomplete when the budget expires first)
            Assert.Contains(rec.Design!.Outcome, new SizingOutcome?[] { SizingOutcome.Blocked, SizingOutcome.SearchIncomplete });
            Assert.False(rec.Design.LMm > 0 && rec.Design.Outcome == SizingOutcome.PreliminaryOptimum);
            var b = ws.Badge(rec);
            Assert.Contains(b.Status, new[] { DisplayStatus.Blocked, DisplayStatus.SearchIncomplete });
            Assert.False(b.PresentableAsCompliant);
            // evaluate a manual design under the production profile: blocked checks explain the code-verification dependency
            ws.Evaluate("F1", 2700, 2700, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var res = new ResultsViewModel(ws) { Reference = "F1" };
            Assert.Contains(res.Checks, c => c.Formal == "Blocked" && c.Explanation.Category == ExplanationCategory.CodeVerification && c.Explanation.Target == WorkflowPage.ProjectSetup);
            Assert.DoesNotContain(res.Checks, c => c.Badge.PresentableAsCompliant);
        }
    }

    // ------------------------------------------------------------------ grouping
    public sealed class B9_GroupingTests
    {
        [Fact]
        public async Task Recommend_show_comparison_split_merge_and_apply()
        {
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1450, 6), T.F01("F3", 1550, 12));
            var vm = new GroupingViewModel(ws);
            await vm.RecommendCommand.ExecuteAsync();
            Assert.Null(vm.RecommendCommand.LastError);
            var g = vm.Groups.Single(x => x.Group.MemberRefs.Count == 3);
            Assert.Equal(GroupStatus.Accepted, g.Group.Status);
            Assert.False(g.Status.PresentableAsCompliant);
            Assert.True(g.Group.ObjectiveIncrease <= ws.Document.Grouping.MaxMaterialIncrease);
            Assert.EndsWith("%", g.ConcreteIncrease);
            vm.Selected = g;
            Assert.Equal(3, vm.Members.Count);
            Assert.All(vm.Members, m => Assert.True(m.GroupedConcreteM3 >= m.IndividualConcreteM3 - 1e-9));
            Assert.NotEmpty(vm.Governing);
            Assert.Contains(vm.Governing, x => x.CheckId == "GT01-BEARING-SLS" && x.Member == "F3");   // heaviest member governs bearing

            vm.Split(g.Id, new[] { "F3" });
            Assert.Null(vm.Message);
            var withF3 = vm.Groups.Single(x => x.Group.MemberRefs.Contains("F3"));
            var others = vm.Groups.Single(x => x.Group.MemberRefs.Contains("F1"));
            Assert.Single(withF3.Group.MemberRefs);
            vm.Merge(others.Id, withF3.Id);
            Assert.Null(vm.Message);
            var merged = vm.Groups.Single(x => x.Group.MemberRefs.Count == 3);
            vm.Apply(merged.Id);
            Assert.Null(vm.Message);
            foreach (var r in new[] { "F1", "F2", "F3" })
            {
                var d = ws.Document.Get(r).Design!;
                Assert.Equal(merged.Id, d.GroupId); Assert.Equal(DesignSource.Group, d.Source);
                Assert.Equal(merged.Group.Common!.LMm, d.LMm);
                Assert.NotNull(ws.State(r)!.Result);                                // each member re-evaluated under its own combinations
            }
            Assert.Equal(new[] { "Recommend", "Split", "Merge", "Apply" }, ws.Document.GroupingHistory.Select(e => e.Action));
        }

        [Fact]
        public async Task Rejected_group_cannot_be_applied_and_errors_are_shown()
        {
            var ws = T.Ws(T.F01("F1", 1500), T.F01("F2", 1450, 6));
            ws.Edit(d => d.Grouping.MaxMaterialIncrease = 0.0);
            var vm = new GroupingViewModel(ws);
            vm.Merge("G1", "G2");
            Assert.Contains("run the grouping recommendation first", vm.Message);
            await ws.GroupAsync(null, CancellationToken.None);
            vm.Refresh();
            var rejected = vm.Groups.FirstOrDefault(x => x.Group.Status != GroupStatus.Accepted && x.Group.Status != GroupStatus.Single);
            if (rejected == null) rejected = vm.Groups.First(x => x.Group.Status == GroupStatus.Single);
            vm.Apply(rejected.Id);
            Assert.Contains("only an accepted group can be applied", vm.Message);
        }
    }

    // ------------------------------------------------------------------ plan coordination
    public sealed class B9_PlanTests
    {
        [Fact]
        public void Overlaps_are_displayed_and_selection_is_synchronized_with_the_list()
        {
            var ws = T.Ws(T.F01("F1", 1500, 0, 0), T.F01("F2", 1500, 2.5, 0), T.F01("F3", 1500, 10, 0));
            foreach (var r in new[] { "F1", "F2", "F3" }) ws.Evaluate(r, 2700, 2700, 500, new BarSpec(16, 150), new BarSpec(16, 150));
            var plan = new PlanViewModel(ws);
            var list = new FoundationListViewModel(ws);
            var ov = plan.Issues.Single(i => i.Kind == "Overlap");
            Assert.Contains("F1", ov.Footings); Assert.Contains("F2", ov.Footings);
            Assert.True(plan.Shapes.Single(s => s.Ref == "F1" && s.Kind == "footing").HasIssue);
            Assert.False(plan.Shapes.Single(s => s.Ref == "F3" && s.Kind == "footing").HasIssue);
            var f1 = plan.Shapes.Single(s => s.Ref == "F1" && s.Kind == "footing");
            Assert.Equal(1.35, f1.Points.Max(p => p.X), 9);                       // 2700 mm outline about the support at x = 0
            Assert.Contains("2700×2700×500", f1.Label);
            Assert.Equal("F3", plan.HitTest(10.2, 0.3));
            plan.Select("F3", false);
            Assert.True(list.Rows.Single(r => r.Ref == "F3").IsSelected);
            Assert.True(plan.Shapes.Single(s => s.Ref == "F3" && s.Kind == "footing").Selected);
            plan.Select("F1", true);
            Assert.Equal(new[] { "F3", "F1" }, ws.Selection);
            list.Rows.Single(r => r.Ref == "F3").IsSelected = false;
            Assert.False(plan.Shapes.Single(s => s.Ref == "F3" && s.Kind == "footing").Selected);
            // rotation is drawn with the same geometry the engine checks
            ws.Edit(d => d.Get("F3").RotationDeg = 45);
            var rot = plan.Shapes.Single(s => s.Ref == "F3" && s.Kind == "footing");
            Assert.Equal(10 + 2.7 / Math.Sqrt(2), rot.Points.Max(p => p.X), 6);
            ws.Edit(d => d.Grouping.MinClearanceMm = 6000);
            Assert.Contains(plan.Issues, i => i.Kind == "ClearanceBelowMinimum");
        }
    }

    // ------------------------------------------------------------------ status presentation and results
    public sealed class B9_StatusAndResultsTests
    {
        [Theory]
        [InlineData(CheckStatus.Pass, CheckStatus.Pass, DisplayStatus.Pass, Severity.Ok)]
        [InlineData(CheckStatus.Fail, CheckStatus.Fail, DisplayStatus.Failed, Severity.Failure)]
        [InlineData(CheckStatus.Blocked, CheckStatus.Pass, DisplayStatus.Blocked, Severity.Warning)]
        [InlineData(CheckStatus.Blocked, CheckStatus.Fail, DisplayStatus.Blocked, Severity.Failure)]
        [InlineData(CheckStatus.NotVerified, CheckStatus.Pass, DisplayStatus.NotVerified, Severity.Caution)]
        [InlineData(CheckStatus.NotVerified, CheckStatus.Fail, DisplayStatus.NotVerified, Severity.Failure)]
        [InlineData(CheckStatus.NotApplicable, CheckStatus.NotApplicable, DisplayStatus.NotApplicable, Severity.Neutral)]
        public void Check_badges_keep_underlying_failures_prominent(CheckStatus formal, CheckStatus computed, DisplayStatus expected, Severity sev)
        {
            var b = StatusPresenter.ForCheck(formal, computed, false);
            Assert.Equal(expected, b.Status); Assert.Equal(sev, b.Severity);
            Assert.False(b.PresentableAsCompliant);
            if (computed == CheckStatus.Fail && formal != CheckStatus.Fail) { Assert.True(b.UnderlyingFailure); Assert.Contains("CALCULATED FAIL", b.Label); }
        }

        [Fact]
        public void Outcome_and_group_badges_distinguish_every_state_and_only_verified_is_presentable_as_compliant()
        {
            var map = Enum.GetValues(typeof(SizingOutcome)).Cast<SizingOutcome>().ToDictionary(o => o, o => StatusPresenter.ForOutcome(o, true));
            Assert.Equal(DisplayStatus.VerifiedFeasible, map[SizingOutcome.VerifiedOptimum].Status);
            Assert.Equal(DisplayStatus.PreliminaryScreening, map[SizingOutcome.PreliminaryOptimum].Status);
            Assert.Equal(DisplayStatus.NoFeasibleSolution, map[SizingOutcome.NoFeasibleSolution].Status);
            Assert.Equal(DisplayStatus.Blocked, map[SizingOutcome.Blocked].Status);
            Assert.Equal(DisplayStatus.SearchIncomplete, map[SizingOutcome.SearchIncomplete].Status);
            Assert.Equal(DisplayStatus.InvalidInput, map[SizingOutcome.InvalidPreferences].Status);
            Assert.Single(map.Values, b => b.PresentableAsCompliant);
            Assert.Contains("not for construction", map[SizingOutcome.PreliminaryOptimum].Label);
            Assert.Contains("optimality not established", StatusPresenter.ForOutcome(SizingOutcome.PreliminaryOptimum, false).Label);
            Assert.All(Enum.GetValues(typeof(GroupStatus)).Cast<GroupStatus>(), s => Assert.False(StatusPresenter.ForGroup(s).PresentableAsCompliant));
            Assert.Equal(DisplayStatus.Blocked, StatusPresenter.ForCandidate(CandidateClass.Blocked, true).Status);
            Assert.True(StatusPresenter.ForCandidate(CandidateClass.Blocked, true).UnderlyingFailure);
        }

        [Theory]
        [InlineData(CheckStatus.Blocked, CheckStatus.Blocked, "Code profile unresolved: P07 pending verification", ExplanationCategory.CodeVerification)]
        [InlineData(CheckStatus.Blocked, CheckStatus.Blocked, "Missing mandatory input: settlement provenance", ExplanationCategory.MissingInput)]
        [InlineData(CheckStatus.Blocked, CheckStatus.Pass, "Eccentric punching is not supported in R1", ExplanationCategory.UnsupportedR1)]
        [InlineData(CheckStatus.Blocked, CheckStatus.Blocked, "2d perimeter reaches a free edge", ExplanationCategory.UnsupportedR1)]
        [InlineData(CheckStatus.Blocked, CheckStatus.Blocked, "Incomplete import: blocked combinations", ExplanationCategory.Import)]
        [InlineData(CheckStatus.Fail, CheckStatus.Fail, "U = 1.04 > 1", ExplanationCategory.CalculatedFailure)]
        [InlineData(CheckStatus.NotVerified, CheckStatus.Pass, "Screening basis (Batch 05)", ExplanationCategory.Screening)]
        public void Explanations_are_actionable(CheckStatus formal, CheckStatus computed, string reason, ExplanationCategory expected)
        {
            var e = StatusPresenter.Explain(formal, computed, reason);
            Assert.Equal(expected, e.Category);
            if (expected != ExplanationCategory.Screening) Assert.False(string.IsNullOrEmpty(e.Action));
        }

        [Fact]
        public async Task Results_show_all_checks_details_traces_unrounded_utilization_and_a_report_preview()
        {
            var ws = T.Ws(T.F01("F1", 1500));
            await ws.SizeAsync(new[] { "F1" }, null, CancellationToken.None);
            var vm = new ResultsViewModel(ws) { Reference = "F1" };
            var engine = ws.State("F1")!.Result!;
            Assert.Equal(engine.Summary.Rows.Count, vm.Checks.Count);
            Assert.Equal(engine.Summary.Rows.Select(r => r.CheckId), vm.Checks.Select(c => c.CheckId));
            Assert.All(vm.Checks.Zip(engine.Summary.Rows, (c, r) => (c, r)), x => Assert.Equal(x.r.Utilization, x.c.Utilization));
            // every computed failure is shown with failure severity, whatever the formal status
            Assert.All(vm.Checks.Where(c => c.Computed == "Fail"), c => Assert.Equal(Severity.Failure, c.Badge.Severity));
            Assert.Equal(DisplayStatus.PreliminaryScreening, vm.Overall.Status);
            vm.SelectedCheck = vm.Checks.First(c => c.CheckId == "GT01-BEARING-SLS");
            Assert.NotEmpty(vm.Details);
            Assert.Single(vm.Details, d => d.Governing);
            Assert.Equal(engine["GT01-BEARING-SLS"]!.Details.Count, vm.Details.Count);
            vm.SelectedDetail = vm.Details.First(d => d.Governing);
            Assert.NotEmpty(vm.Trace);
            var u = vm.Checks.First(c => c.Utilization.HasValue);
            Assert.Equal(u.Utilization!.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture), u.UtilizationText);
            var preview = vm.ReportPreview();
            Assert.Contains("NOT A VERIFIED DESIGN - NOT FOR CONSTRUCTION", preview);
            Assert.Contains("GT01-BEARING-SLS", preview);
            Assert.Contains("PREVIEW", preview);
            Assert.Contains(u.UtilizationText, preview);
        }

        [Fact]
        public async Task Selection_drives_the_results_page_and_status_line_reports_staleness()
        {
            var ui = new ScriptedUi();
            using var vm = new MainViewModel(new TestProfiles(), ui);
            vm.Workspace.Edit(d => { d.Settings = T.Doc().Settings; d.Foundations.Add(T.F01("F1", 1500)); d.Foundations.Add(T.F01("F2", 1200, 6)); });
            await vm.Sizing.RunAsync(new[] { "F1", "F2" }, CancellationToken.None);
            vm.Workspace.Selection.Add("F2");
            Assert.Equal("F2", vm.Results.Reference);
            Assert.NotEmpty(vm.Results.Checks);
            vm.Workspace.Edit(d => d.Get("F1").Combinations[0].Fz = -1700);
            Assert.Contains("1 stale", vm.StatusLine);
            Assert.Contains("unsaved changes", vm.StatusLine);
            vm.NavigateCommand.Execute(WorkflowPage.Grouping);
            Assert.Equal(WorkflowPage.Grouping, vm.CurrentPage);
            Assert.Equal(5, MainViewModel.PageList.Count(p => p.Primary));
            ui.ConfirmAnswer = false;
            vm.New();                                                             // unsaved changes: the engineer declines, nothing is lost
            Assert.Equal(2, vm.Workspace.Document.Foundations.Count);
        }
    }
}
