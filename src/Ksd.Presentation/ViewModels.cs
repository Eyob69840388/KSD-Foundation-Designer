using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation.Model;

namespace Ksd.Presentation
{
    /// <summary>Pages. The primary workflow is Import → Design (Sizing) → Group → Review (Results) → Report; the others stay one click away.</summary>
    public enum WorkflowPage { ProjectSetup, Import, Foundations, DesignSettings, Sizing, Grouping, Plan, Results, Report }

    public sealed class PageInfo
    {
        public PageInfo(WorkflowPage page, string title, bool primary, string step) { Page = page; Title = title; Primary = primary; Step = step; }
        public WorkflowPage Page { get; }
        public string Title { get; }
        public bool Primary { get; }
        public string Step { get; }
    }

    /// <summary>User interaction port (file dialogs, confirmations). The WPF shell implements it; tests script it.</summary>
    public interface IUserInteraction
    {
        string? OpenFile(string title, string filter);
        string? SaveFile(string title, string filter, string defaultName);
        bool Confirm(string message);
        void Inform(string message);
    }

    /// <summary>
    /// Editable field bound to the project document. Values are typed as text in the UI and parsed with the invariant culture; a parse
    /// error is shown on the field and the document is not changed. Every accepted edit goes through <see cref="ProjectWorkspace.Edit"/>.
    /// </summary>
    public sealed class FieldRow : ObservableObject
    {
        private readonly ProjectWorkspace _ws; private readonly Func<ProjectDocument, object?> _get; private readonly Action<ProjectDocument, object?> _set;
        private string? _error;
        public FieldRow(ProjectWorkspace ws, string group, string label, string unit, Type type, Func<ProjectDocument, object?> get, Action<ProjectDocument, object?> set, string? hint = null)
        { _ws = ws; Group = group; Label = label; Unit = unit; Type = type; _get = get; _set = set; Hint = hint ?? ""; }
        public string Group { get; }
        public string Label { get; }
        public string Unit { get; }
        public string Hint { get; }
        public Type Type { get; }
        public IReadOnlyList<string> Choices => (Nullable.GetUnderlyingType(Type) ?? Type).IsEnum ? Enum.GetNames(Nullable.GetUnderlyingType(Type) ?? Type) : Array.Empty<string>();
        public string? Error { get => _error; private set => Set(ref _error, value); }

        /// <summary>Batch 11A-C1 F-4: optional range rule for a parsed number; a non-null message rejects the value and leaves the document unchanged.</summary>
        public Func<double, string?>? Rule { get; set; }

        /// <summary>Batch 11A-C1: optional rule for a text value (e.g. the code profile must be one the catalogue offers).</summary>
        public Func<string, string?>? TextRule { get; set; }
        public string Value
        {
            get => Format(_get(_ws.Document));
            set
            {
                if (!TryParse(value, out var v, out var err)) { Error = err; Raise(); return; }
                if (v is double dv && Rule?.Invoke(dv) is string bad) { Error = bad; Raise(); return; }
                if (v is string sv && TextRule?.Invoke(sv) is string badText) { Error = badText; Raise(); return; }
                Error = null;
                if (Equals(Format(v), Format(_get(_ws.Document)))) return;
                _ws.Edit(d => _set(d, v));
                Raise();
            }
        }

        public static string Format(object? v) => v switch
        {
            null => "",
            double d => d.ToString("R", CultureInfo.InvariantCulture),
            IEnumerable<double> list => string.Join(", ", list.Select(x => x.ToString("R", CultureInfo.InvariantCulture))),
            bool b => b ? "true" : "false",
            _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "",
        };

        internal bool TryParse(string text, out object? value, out string? error)
        {
            error = null; value = null; text = (text ?? "").Trim();
            var t = Nullable.GetUnderlyingType(Type); bool nullable = t != null || !Type.IsValueType; t ??= Type;
            if (text.Length == 0)
            {
                if (nullable) return true;
                error = "Value required."; return false;
            }
            if (t == typeof(string)) { value = text; return true; }
            if (t == typeof(double))
            {
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && !double.IsNaN(d) && !double.IsInfinity(d)) { value = d; return true; }
                error = "Number expected (use '.' as decimal separator)."; return false;
            }
            if (t == typeof(int)) { if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)) { value = i; return true; } error = "Integer expected."; return false; }
            if (t == typeof(bool)) { if (bool.TryParse(text, out var b)) { value = b; return true; } error = "true or false expected."; return false; }
            if (t.IsEnum) { try { value = Enum.Parse(t, text, true); return true; } catch (ArgumentException) { error = "One of: " + string.Join(", ", Enum.GetNames(t)); return false; } }
            if (t == typeof(List<double>))
            {
                var parts = text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var list = new List<double>();
                foreach (var p in parts)
                {
                    if (!double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) || !(d > 0)) { error = $"'{p}' is not a positive number."; return false; }
                    list.Add(d);
                }
                value = list.Distinct().OrderBy(x => x).ToList(); return true;
            }
            error = "Unsupported field type."; return false;
        }

        public void Refresh() => Raise(nameof(Value));
    }

    public static class Fields
    {
        /// <summary>F-4: rule for physical quantities that must be strictly positive (pressures, resistances, strengths).</summary>
        public static Func<double, string?> Positive(string what) => v => v > 0 ? null : $"{what} must be greater than zero (entered {v.ToString("R", CultureInfo.InvariantCulture)}). Value not changed.";

        public static FieldRow WithRule(this FieldRow f, Func<double, string?> rule) { f.Rule = rule; return f; }

        public static FieldRow D(ProjectWorkspace ws, string g, string l, string u, Func<ProjectDocument, double> get, Action<ProjectDocument, double> set, string? hint = null) =>
            new FieldRow(ws, g, l, u, typeof(double), d => get(d), (d, v) => set(d, (double)v!), hint);
        public static FieldRow N(ProjectWorkspace ws, string g, string l, string u, Func<ProjectDocument, double?> get, Action<ProjectDocument, double?> set, string? hint = null) =>
            new FieldRow(ws, g, l, u, typeof(double?), d => get(d), (d, v) => set(d, (double?)v), hint);
        public static FieldRow S(ProjectWorkspace ws, string g, string l, Func<ProjectDocument, string?> get, Action<ProjectDocument, string?> set, string? hint = null) =>
            new FieldRow(ws, g, l, "", typeof(string), d => get(d), (d, v) => set(d, (string?)v), hint);
        public static FieldRow E<T>(ProjectWorkspace ws, string g, string l, Func<ProjectDocument, T> get, Action<ProjectDocument, T> set, string? hint = null) =>
            new FieldRow(ws, g, l, "", typeof(T), d => get(d), (d, v) => set(d, (T)v!), hint);
    }

    // ====================================================================== A. Project setup
    public sealed class ParameterRow
    {
        public string Id { get; internal set; } = "";
        public string Name { get; internal set; } = "";
        public string Value { get; internal set; } = "";
        public string Unit { get; internal set; } = "";
        public string Clause { get; internal set; } = "";
        public string Source { get; internal set; } = "";
        public string Status { get; internal set; } = "";
    }

    public sealed class ProjectSetupViewModel : ObservableObject
    {
        private readonly ProjectWorkspace _ws;
        public ProjectSetupViewModel(ProjectWorkspace ws)
        {
            _ws = ws;
            Fields = new ObservableCollection<FieldRow>(Build(ws));
            ws.Changed += (_, k) => { if (k == WorkspaceChangeKind.Document) { Fields.Clear(); foreach (var f in Build(ws)) Fields.Add(f); Raise(nameof(Parameters)); Raise(nameof(VerificationSummary)); } };
        }
        public ObservableCollection<FieldRow> Fields { get; }

        private static IEnumerable<FieldRow> Build(ProjectWorkspace ws)
        {
            yield return Fields_.S(ws, "Project", "Name", d => d.Info.Name, (d, v) => d.Info.Name = v ?? "");
            yield return Fields_.S(ws, "Project", "Number", d => d.Info.Number, (d, v) => d.Info.Number = v ?? "");
            yield return Fields_.S(ws, "Project", "Client", d => d.Info.Client, (d, v) => d.Info.Client = v ?? "");
            yield return Fields_.S(ws, "Project", "Engineer", d => d.Info.Engineer, (d, v) => d.Info.Engineer = v ?? "");
            yield return Fields_.S(ws, "Project", "Description", d => d.Info.Description, (d, v) => d.Info.Description = v ?? "");
            yield return Fields_.D(ws, "Materials", "Concrete f_ck", "MPa", d => d.Settings.FckMPa, (d, v) => d.Settings.FckMPa = v, "R1 domain: f_ck ≤ 50 MPa")
                .WithRule(Ksd.Presentation.Fields.Positive("Concrete f_ck"));
            var available = ws.AvailableProfiles;
            yield return new FieldRow(ws, "Materials", "Code profile", "", typeof(string), d => d.Settings.CodeProfileId, (d, v) => d.Settings.CodeProfileId = (string)v!,
                "Available: " + string.Join(", ", available) + (available.Count > 1 ? ". The TEST-ONLY profile is for numerical verification only: reports stay PRELIMINARY." : ""))
            { TextRule = t => available.Contains(t) ? null : "Unknown code profile. Available: " + string.Join(", ", available) + ". Value not changed." };
            yield return Fields_.D(ws, "Materials", "Concrete unit weight", "kN/m³", d => d.Settings.ConcreteUnitWeight, (d, v) => d.Settings.ConcreteUnitWeight = v);
            yield return Fields_.S(ws, "Materials", "Unit weight source", d => d.Settings.ConcreteUnitWeightSource, (d, v) => d.Settings.ConcreteUnitWeightSource = v ?? "");
            yield return Fields_.N(ws, "Soil", "Allowable bearing pressure (SLS)", "kPa", d => d.Settings.Geotechnical.AllowablePressureKPa, (d, v) => d.Settings.Geotechnical.AllowablePressureKPa = v)
                .WithRule(Ksd.Presentation.Fields.Positive("Allowable bearing pressure"));
            yield return Fields_.E(ws, "Soil", "Allowable pressure basis", d => d.Settings.Geotechnical.AllowableBasis, (d, v) => d.Settings.Geotechnical.AllowableBasis = v);
            yield return Fields_.S(ws, "Soil", "Allowable pressure source", d => d.Settings.Geotechnical.AllowableSource, (d, v) => d.Settings.Geotechnical.AllowableSource = v);
            yield return Fields_.N(ws, "Soil", "ULS design bearing resistance q_Rd", "kPa", d => d.Settings.Geotechnical.UlsDesignBearingResistanceKPa, (d, v) => d.Settings.Geotechnical.UlsDesignBearingResistanceKPa = v, "Engineer q_Rd with provenance (DR-02)")
                .WithRule(Ksd.Presentation.Fields.Positive("ULS design bearing resistance q_Rd"));
            yield return Fields_.N(ws, "Soil", "Interface friction tan δ_d", "-", d => d.Settings.Geotechnical.DesignInterfaceFrictionTanDelta, (d, v) => d.Settings.Geotechnical.DesignInterfaceFrictionTanDelta = v)
                .WithRule(Ksd.Presentation.Fields.Positive("Interface friction tan δ_d"));
            yield return Fields_.D(ws, "Soil", "Backfill unit weight", "kN/m³", d => d.Settings.BackfillUnitWeight, (d, v) => d.Settings.BackfillUnitWeight = v);
            yield return Fields_.N(ws, "Groundwater", "Water table depth below ground", "m", d => d.Settings.WaterTableDepthM, (d, v) => d.Settings.WaterTableDepthM = v, "Blank = below the influence zone (engineer declaration)");
            yield return Fields_.N(ws, "Groundwater", "Water unit weight", "kN/m³", d => d.Settings.WaterUnitWeight, (d, v) => d.Settings.WaterUnitWeight = v);
            yield return Fields_.N(ws, "Groundwater", "Backfill saturated unit weight", "kN/m³", d => d.Settings.BackfillSaturatedUnitWeight, (d, v) => d.Settings.BackfillSaturatedUnitWeight = v);
            yield return Fields_.E(ws, "Groundwater", "Net-pressure convention (B3)", d => d.Settings.Geotechnical.NetConvention, (d, v) => d.Settings.Geotechnical.NetConvention = v);
            yield return Fields_.D(ws, "Levels and cover", "Default founding depth below ground", "m", d => d.Settings.FoundingDepthM, (d, v) => d.Settings.FoundingDepthM = v);
            yield return Fields_.D(ws, "Levels and cover", "Surcharge on ground", "kPa", d => d.Settings.SurchargeKPa, (d, v) => d.Settings.SurchargeKPa = v);
            yield return Fields_.D(ws, "Levels and cover", "Bottom cover (nominal)", "mm", d => d.Settings.BottomCoverMm, (d, v) => d.Settings.BottomCoverMm = v, "Editable default 60 mm (DR-03/B10); required cover is still checked by RC02");
            yield return Fields_.E(ws, "Levels and cover", "Outer bottom layer", d => d.Settings.OuterLayer, (d, v) => d.Settings.OuterLayer = v);
            yield return Fields_.E(ws, "Settlement (GT03)", "Settlement basis", d => d.Settings.Geotechnical.SettlementBasis, (d, v) => d.Settings.Geotechnical.SettlementBasis = v, "KSD does not compute settlement in R1");
            yield return Fields_.N(ws, "Settlement (GT03)", "Settlement estimate", "mm", d => d.Settings.Geotechnical.DeclaredSettlementMm, (d, v) => d.Settings.Geotechnical.DeclaredSettlementMm = v);
            yield return Fields_.S(ws, "Settlement (GT03)", "Settlement provenance", d => d.Settings.Geotechnical.SettlementProvenance, (d, v) => d.Settings.Geotechnical.SettlementProvenance = v);
            yield return Fields_.N(ws, "Settlement (GT03)", "Allowable settlement", "mm", d => d.Settings.Geotechnical.AllowableSettlementMm, (d, v) => d.Settings.Geotechnical.AllowableSettlementMm = v);
            yield return Fields_.S(ws, "Settlement (GT03)", "Allowable settlement source", d => d.Settings.Geotechnical.AllowableSettlementSource, (d, v) => d.Settings.Geotechnical.AllowableSettlementSource = v);
        }

        public IReadOnlyList<ParameterRow> Parameters => _ws.Profile.Parameters.Select(p => new ParameterRow
        {
            Id = p.Id, Name = p.Name, Value = p.Value.HasValue ? p.Value.Value.ToString("R", CultureInfo.InvariantCulture) : "(null)", Unit = p.Unit,
            Clause = p.Standard + " " + p.Clause, Source = p.SourceType.ToString(), Status = StatusPresenter.ParameterStatus(p),
        }).Concat(_ws.Profile.Tables.SelectMany(t => t.Rows.Select(r => new ParameterRow   // CR-T1: one row per table row (row-level status)
        {
            Id = ParameterTable.Label(t.Id, r.Key), Name = $"{t.Name} [{t.KeyName}: {r.Key}] (table v{t.Version})",
            Value = r.Value.HasValue ? r.Value.Value.ToString("R", CultureInfo.InvariantCulture) : "(null)", Unit = t.Unit,
            Clause = t.Standard + " " + (r.Clause ?? t.Clause), Source = r.SourceType.ToString(), Status = StatusPresenter.RowStatus(r),
        }))).ToArray();

        public string VerificationSummary
        {
            get
            {
                // a parameter held as a table is counted by its rows, not by its (superseded) scalar record
                var ps = _ws.Profile.Parameters.Where(p => !_ws.Profile.HasTable(p.Id)).Select(p => (p.Resolution, p.SourceType))
                    .Concat(_ws.Profile.Tables.SelectMany(t => t.Rows).Select(r => (r.Resolution, r.SourceType))).ToList();
                int unresolved = ps.Count(p => p.Resolution == ParameterResolution.Unresolved), provisional = ps.Count(p => p.Resolution == ParameterResolution.Provisional);
                int verified = ps.Count(p => p.SourceType == SourceType.ControlledVerified);
                return $"Profile {_ws.Profile.ProfileId} v{_ws.Profile.Version} (hash {_ws.Profile.Hash.Substring(0, 12)}): {ps.Count} parameters and table rows; {verified} controlled-verified, {provisional} provisional, {unresolved} pending (null). "
                    + (unresolved > 0 ? "Checks depending on pending parameters are BLOCKED; no design can be VERIFIED FEASIBLE until controlled verification." : "");
            }
        }
    }

    internal static class Fields_
    {
        public static FieldRow D(ProjectWorkspace ws, string g, string l, string u, Func<ProjectDocument, double> get, Action<ProjectDocument, double> set, string? h = null) => Fields.D(ws, g, l, u, get, set, h);
        public static FieldRow N(ProjectWorkspace ws, string g, string l, string u, Func<ProjectDocument, double?> get, Action<ProjectDocument, double?> set, string? h = null) => Fields.N(ws, g, l, u, get, set, h);
        public static FieldRow S(ProjectWorkspace ws, string g, string l, Func<ProjectDocument, string?> get, Action<ProjectDocument, string?> set, string? h = null) => Fields.S(ws, g, l, get, set, h);
        public static FieldRow E<T>(ProjectWorkspace ws, string g, string l, Func<ProjectDocument, T> get, Action<ProjectDocument, T> set, string? h = null) => Fields.E(ws, g, l, get, set, h);
    }

    // ====================================================================== B. Import
    public sealed class ImportViewModel : ObservableObject
    {
        private readonly ProjectWorkspace _ws; private readonly IUserInteraction _ui; private ImportOutcome? _outcome; private string? _error;
        public ImportViewModel(ProjectWorkspace ws, IUserInteraction ui, ISnapshotSource? live = null)
        {
            _ws = ws; _ui = ui; Live = live;
            LoadFileCommand = new RelayCommand(() =>
            {
                var path = _ui.OpenFile("Open ETABS reaction snapshot", "KSD reaction snapshot (*.json)|*.json");
                if (path != null) LoadText(System.IO.File.ReadAllText(path));
            });
            ExtractCommand = new AsyncCommand(async ct =>
            {
                var json = await Live!.ExtractAsync(ct).ConfigureAwait(true);
                LoadText(json);
            }, () => Live != null);
            ProposeColumnsCommand = new RelayCommand(() => Session.ProposeColumnFootings());
            ProposeWallsCommand = new RelayCommand(() => Session.ProposeWallFootings());
            ApplyCommand = new RelayCommand(() => Apply());
        }
        public ImportSession Session { get; } = new ImportSession();
        public ISnapshotSource? Live { get; }
        public RelayCommand LoadFileCommand { get; }
        public AsyncCommand ExtractCommand { get; }
        public RelayCommand ProposeColumnsCommand { get; }
        public RelayCommand ProposeWallsCommand { get; }
        public RelayCommand ApplyCommand { get; }
        public ImportOutcome? Outcome { get => _outcome; private set => Set(ref _outcome, value); }
        public string? Error { get => _error; private set => Set(ref _error, value); }
        public IReadOnlyList<string> ValidationMessages => Session.Snapshot == null ? Array.Empty<string>() : Session.Validate();
        public IReadOnlyList<ImportProvenance> Provenance => _ws.Document.Imports;

        public void LoadText(string json)
        {
            try { Session.Load(json); Error = null; }
            catch (Exception e) when (e is FormatException || e is System.Text.Json.JsonException || e is KeyNotFoundException || e is InvalidOperationException || e is ArgumentException)
            { Error = "Snapshot not readable: " + e.Message; }
            Raise(nameof(ValidationMessages));
        }

        public ImportOutcome? Apply()
        {
            try { Outcome = Session.Apply(_ws); Error = null; Raise(nameof(Provenance)); return Outcome; }
            catch (InvalidOperationException e) { Error = e.Message; return null; }
            finally { Raise(nameof(ValidationMessages)); }
        }
    }

    /// <summary>Live snapshot source (Windows: runs the accepted read-only extraction tool; never touches ETABS from the UI process).</summary>
    public interface ISnapshotSource
    {
        string Description { get; }
        Task<string> ExtractAsync(CancellationToken ct);
    }

    // ====================================================================== C. Foundation list
    public sealed class FoundationRow : ObservableObject
    {
        private readonly ProjectWorkspace _ws;
        internal FoundationRow(ProjectWorkspace ws, FoundationRecord rec) { _ws = ws; Record = rec; }
        public FoundationRecord Record { get; }
        public string Ref => Record.Ref;
        public FoundationType Type => Record.Type;
        public string Support => Record.Type == FoundationType.F01 ? $"column {Record.SupportCxM * 1000:0}×{Record.SupportCyM * 1000:0}" : $"wall {Record.SupportCxM * 1000:0}×{Record.SupportCyM * 1000:0}";
        public double X => Record.X;
        public double Y => Record.Y;
        public double RotationDeg => Record.RotationDeg;
        public double FoundingLevelZ => Record.FoundingLevelZ;
        public int Combinations => Record.Combinations.Count;
        public double MaxCompressionKN => Record.Combinations.Count == 0 ? 0 : Record.Combinations.Max(c => -c.Fz);
        public double? PermanentKN => string.IsNullOrWhiteSpace(Record.ColumnPermanentSource) ? null : Record.ColumnPermanentKN;
        public string ThinnerFooting => Record.ThinnerFootingAllowed ? "allowed" : "";
        /// <summary>R1-T3b: declarations carried over by a re-import and awaiting confirmation.</summary>
        public string Carried => Record.Carried == null || Record.Carried.IsEmpty ? "" : $"{CarryOver.Label}: {Record.Carried.Describe()}";
        public string Design => Record.Design == null || !(Record.Design.LMm > 0) ? "" : $"{Record.Design.LMm:0}×{Record.Design.BMm:0}×{Record.Design.ThicknessMm:0} {Record.Design.BarsX}/{Record.Design.BarsY}";
        public StatusBadge Status => _ws.Badge(Record);
        public IReadOnlyList<string> Missing => _ws.MissingInputs(Record);
        public int MissingCount => Missing.Count;
        public string MissingText => string.Join(" | ", Missing);
        public bool IsSelected
        {
            get => _ws.Selection.Contains(Ref);
            set { if (value && !_ws.Selection.Contains(Ref)) _ws.Selection.Add(Ref); else if (!value) _ws.Selection.Remove(Ref); Raise(); }
        }
        public void Refresh() { foreach (var p in new[] { nameof(Status), nameof(Missing), nameof(MissingCount), nameof(MissingText), nameof(Design), nameof(IsSelected), nameof(Support), nameof(Combinations), nameof(MaxCompressionKN) }) Raise(p); }
    }

    /// <summary>G_k panel of the Foundations page: the split of the support force for one combination.</summary>
    public sealed class PermanentSplitRow
    {
        public string Combination { get; internal set; } = "";
        public string Situation { get; internal set; } = "";
        public double NCombKN { get; internal set; }
        public double GammaG { get; internal set; }
        public double? GkKN { get; internal set; }
        public double? NVarKN { get; internal set; }
        public double? NMinKN { get; internal set; }
        public string Finding { get; internal set; } = "";
    }

    public enum FoundationSort { Ref, Type, Status, MaxCompression, Missing }

    public sealed class FoundationListViewModel : ObservableObject
    {
        private readonly ProjectWorkspace _ws; private string _filter = ""; private FoundationType? _type; private DisplayStatus? _status; private FoundationSort _sort; private bool _missingOnly;
        public FoundationListViewModel(ProjectWorkspace ws)
        {
            _ws = ws;
            ws.Changed += (_, k) => { if (k == WorkspaceChangeKind.Selection) foreach (var r in Rows) r.Refresh(); else Rebuild(); };
            Rebuild();
        }
        public ObservableCollection<FoundationRow> Rows { get; } = new ObservableCollection<FoundationRow>();
        public string Filter { get => _filter; set { if (Set(ref _filter, value ?? "")) Rebuild(); } }
        public FoundationType? TypeFilter { get => _type; set { if (Set(ref _type, value)) Rebuild(); } }
        public DisplayStatus? StatusFilter { get => _status; set { if (Set(ref _status, value)) Rebuild(); } }
        public bool MissingOnly { get => _missingOnly; set { if (Set(ref _missingOnly, value)) Rebuild(); } }
        public FoundationSort Sort { get => _sort; set { if (Set(ref _sort, value)) Rebuild(); } }

        public void Rebuild()
        {
            IEnumerable<FoundationRow> q = _ws.Document.Foundations.Select(f => new FoundationRow(_ws, f));
            if (_filter.Length > 0) q = q.Where(r => r.Ref.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0 || r.Record.SupportNames.Any(n => n.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0));
            if (_type.HasValue) q = q.Where(r => r.Type == _type.Value);
            if (_status.HasValue) q = q.Where(r => r.Status.Status == _status.Value);
            if (_missingOnly) q = q.Where(r => r.MissingCount > 0);
            q = _sort switch
            {
                FoundationSort.Type => q.OrderBy(r => r.Type).ThenBy(r => r.Ref, StringComparer.Ordinal),
                FoundationSort.Status => q.OrderByDescending(r => r.Status.Severity).ThenBy(r => r.Ref, StringComparer.Ordinal),
                FoundationSort.MaxCompression => q.OrderByDescending(r => r.MaxCompressionKN).ThenBy(r => r.Ref, StringComparer.Ordinal),
                FoundationSort.Missing => q.OrderByDescending(r => r.MissingCount).ThenBy(r => r.Ref, StringComparer.Ordinal),
                _ => q.OrderBy(r => r.Ref, StringComparer.Ordinal),
            };
            Rows.Clear(); foreach (var r in q) Rows.Add(r);
        }

        public void SelectAll() { foreach (var r in Rows) if (!_ws.Selection.Contains(r.Ref)) _ws.Selection.Add(r.Ref); }
        public void ClearSelection() => _ws.Selection.Clear();
        public IReadOnlyList<string> SelectedRefs => _ws.Selection.ToArray();

        /// <summary>Bulk edit: applies one change to every selected foundation in a single edit (their designs become stale).</summary>
        public int BulkEdit(Action<FoundationRecord> change)
        {
            var refs = _ws.Selection.ToArray();
            if (refs.Length == 0) return 0;
            _ws.Edit(d => { foreach (var r in refs) change(d.Get(r)); });
            return refs.Length;
        }

        /// <summary>Declares G_k for one support. Returns null when stored, otherwise the reason it was refused (nothing is changed then).</summary>
        public string? DeclarePermanentLoad(string reference, double gkKN, string? source)
        {
            if (double.IsNaN(gkKN) || double.IsInfinity(gkKN)) return "G_k must be a number (kN, compression positive).";
            if (string.IsNullOrWhiteSpace(source)) return "Enter the source of G_k (for example the load take-down, or the model and its permanent load cases).";
            EditOne(reference, f => { f.ColumnPermanentKN = gkKN; f.ColumnPermanentSource = source!.Trim(); DropCarried(f, gk: true); });
            return null;
        }

        public void ClearPermanentLoad(string reference) => EditOne(reference, f => { f.ColumnPermanentKN = null; f.ColumnPermanentSource = null; DropCarried(f, gk: true); });

        /// <summary>T2c: allows sizing to choose overhang/h > 2.0 for one footing. Returns null when stored, otherwise the reason it was refused (nothing is changed then).</summary>
        public string? AllowThinnerFooting(string reference, string? engineer, string? reason)
        {
            if (string.IsNullOrWhiteSpace(engineer)) return "Enter the name of the engineer who allows the thinner footing.";
            if (string.IsNullOrWhiteSpace(reason)) return "Enter the reason for the thinner footing (for example the FEM analysis that will verify it).";
            EditOne(reference, f => { f.ThinnerFooting = new ThinnerFootingDeclaration { Engineer = engineer!.Trim(), Reason = reason!.Trim(), DeclaredUtc = DateTime.UtcNow }; DropCarried(f, thinner: true); });
            return null;
        }

        public void WithdrawThinnerFooting(string reference) => EditOne(reference, f => { f.ThinnerFooting = null; DropCarried(f, thinner: true); });

        /// <summary>
        /// R1-T3b: the engineer confirms the declarations carried over by a re-import ("carried; confirm"). They then become the footing's
        /// declarations and are used. Returns null when stored, otherwise the reason it was refused (nothing is changed then).
        /// </summary>
        public string? ConfirmCarried(string reference, string? engineer)
        {
            var c = _ws.Document.Get(reference).Carried;
            if (c == null || c.IsEmpty) return $"{reference} has no carried declarations to confirm.";
            if (string.IsNullOrWhiteSpace(engineer)) return "Enter the name of the engineer who confirms the carried declarations.";
            string by = engineer!.Trim(), on = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            EditOne(reference, f =>
            {
                var k = f.Carried!;
                if (k.HasPermanentLoad) { f.ColumnPermanentKN = k.ColumnPermanentKN; f.ColumnPermanentSource = $"{k.ColumnPermanentSource} (carried over by the import of {k.CarriedUtc:yyyy-MM-dd}; confirmed by {by} on {on})"; }
                if (k.HasThinnerFooting)
                    f.ThinnerFooting = new ThinnerFootingDeclaration
                    {
                        Engineer = by, DeclaredUtc = DateTime.UtcNow,
                        Reason = $"{k.ThinnerFooting!.Reason} (declared by {k.ThinnerFooting.Engineer} on {k.ThinnerFooting.DeclaredUtc:yyyy-MM-dd}; carried over by the import of {k.CarriedUtc:yyyy-MM-dd}; confirmed by {by} on {on})",
                    };
                f.Carried = null;
            });
            return null;
        }

        /// <summary>R1-T3b: the engineer rejects the carried declarations; the footing keeps none of them.</summary>
        public void DiscardCarried(string reference) => EditOne(reference, f => f.Carried = null);

        private static void DropCarried(FoundationRecord f, bool gk = false, bool thinner = false)
        {
            if (f.Carried == null) return;
            if (gk) { f.Carried.ColumnPermanentKN = null; f.Carried.ColumnPermanentSource = null; }
            if (thinner) f.Carried.ThinnerFooting = null;
            if (f.Carried.IsEmpty) f.Carried = null;
        }

        /// <summary>G_k, N_var and N_min per combination, from the engine (AUD-R1-025).</summary>
        public IReadOnlyList<PermanentSplitRow> PermanentSplits(string reference)
        {
            var rec = _ws.Document.Get(reference); var d = rec.Design;
            var m = d != null && d.LMm > 0 ? ModelFactory.Build(_ws.Document, rec, _ws.Profile, d.LMm, d.BMm, d.ThicknessMm, d.BarsX.ToLayer(), d.BarsY.ToLayer()) : ModelFactory.Template(_ws.Document, rec, _ws.Profile);
            return m.Combinations.Select((c, i) =>
            {
                var la = Ksd.Engineering.Loads.FoundationLoadAccounting.Evaluate(c.Input); var s = Ksd.Engineering.Pipeline.RestrictedDomain.SplitOf(la);
                return new PermanentSplitRow
                {
                    Combination = la.LoadCaseId, Situation = c.Situation.ToString(), NCombKN = la.IsValid ? la.ColumnLoadKN : -rec.Combinations[i].Fz, GammaG = rec.Combinations[i].PermanentFactor,
                    GkKN = s?.GkKN, NVarKN = s?.NVarKN, NMinKN = s?.NMinKN,
                    Finding = s != null ? string.Join(". ", s.Findings) : la.IsValid ? "G_k not declared: RC09 gives no PASS" : "Load accounting not valid: " + la.Detail,
                };
            }).ToArray();
        }

        public void EditOne(string reference, Action<FoundationRecord> change) => _ws.Edit(d => change(d.Get(reference)));

        public FoundationRecord AddManual(FoundationType type)
        {
            int n = _ws.Document.Foundations.Count + 1; string r;
            do r = (type == FoundationType.F01 ? "F" : "W") + n++; while (_ws.Document.Foundations.Any(f => f.Ref == r));
            var rec = new FoundationRecord { Ref = r, Type = type, SupportCxM = type == FoundationType.F01 ? 0.5 : 3.0, SupportCyM = type == FoundationType.F01 ? 0.5 : 0.25 };
            _ws.Edit(d => d.Foundations.Add(rec));
            return rec;
        }

        public void Delete(IReadOnlyList<string> refs) { _ws.Edit(d => d.Foundations.RemoveAll(f => refs.Contains(f.Ref))); foreach (var r in refs) _ws.Selection.Remove(r); }
    }

    // ====================================================================== D. Design settings
    public sealed class DesignSettingsViewModel : ObservableObject
    {
        public DesignSettingsViewModel(ProjectWorkspace ws)
        {
            Basic = new ObservableCollection<FieldRow>(new[]
            {
                Fields.E(ws, "Plan sizing", "Plan mode", d => d.Sizing.Mode, (d, v) => d.Sizing.Mode = v, "Square and equal projection are fastest; independent searches L and B separately"),
                Fields.N(ws, "Plan sizing", "Minimum L", "mm", d => d.Sizing.MinLMm, (d, v) => d.Sizing.MinLMm = v),
                Fields.N(ws, "Plan sizing", "Minimum B", "mm", d => d.Sizing.MinBMm, (d, v) => d.Sizing.MinBMm = v),
                Fields.D(ws, "Plan sizing", "Maximum L", "mm", d => d.Sizing.MaxLMm, (d, v) => d.Sizing.MaxLMm = v),
                Fields.D(ws, "Plan sizing", "Maximum B", "mm", d => d.Sizing.MaxBMm, (d, v) => d.Sizing.MaxBMm = v),
                Fields.D(ws, "Plan sizing", "Minimum projection beyond support", "mm", d => d.Sizing.MinProjectionMm, (d, v) => d.Sizing.MinProjectionMm = v),
                Fields.D(ws, "Increments", "Plan increment", "mm", d => d.Sizing.PlanIncrementMm, (d, v) => d.Sizing.PlanIncrementMm = v, "Approved default 100 mm"),
                Fields.D(ws, "Increments", "Thickness increment", "mm", d => d.Sizing.ThicknessIncrementMm, (d, v) => d.Sizing.ThicknessIncrementMm = v, "Approved default 50 mm"),
                Fields.D(ws, "Increments", "Minimum thickness", "mm", d => d.Sizing.MinThicknessMm, (d, v) => d.Sizing.MinThicknessMm = v, "Approved minimum 300 mm"),
                Fields.D(ws, "Increments", "Maximum thickness", "mm", d => d.Sizing.MaxThicknessMm, (d, v) => d.Sizing.MaxThicknessMm = v, "Also limited by the founding depth"),
                new FieldRow(ws, "Reinforcement", "Bar diameters (catalogue)", "mm", typeof(List<double>), d => d.Sizing.BarDiameters, (d, v) => d.Sizing.BarDiameters = (List<double>)v!, "Editable preference; code limits stay in the checks"),
                new FieldRow(ws, "Reinforcement", "Bar spacings", "mm", typeof(List<double>), d => d.Sizing.SpacingsMm, (d, v) => d.Sizing.SpacingsMm = (List<double>)v!),
                Fields.E(ws, "Optimization", "Objective", d => d.Sizing.Objective, (d, v) => d.Sizing.Objective = v),
                Fields.N(ws, "Optimization", "Balanced weighting r", "kg/m³", d => d.Sizing.BalanceKgPerM3, (d, v) => d.Sizing.BalanceKgPerM3 = v, "Required for Balanced; no default"),
                Fields.N(ws, "Optimization", "Concrete cap (minimum steel)", "m³", d => d.Sizing.ConcreteCapM3, (d, v) => d.Sizing.ConcreteCapM3 = v, "Required for minimum steel"),
                new FieldRow(ws, "Optimization", "Evaluation budget", "evaluations", typeof(int), d => d.Sizing.MaxEvaluations, (d, v) => d.Sizing.MaxEvaluations = (int)v!),
                Fields.D(ws, "Grouping", "Tolerance L", "mm", d => d.Grouping.ToleranceLMm, (d, v) => d.Grouping.ToleranceLMm = v),
                Fields.D(ws, "Grouping", "Tolerance B", "mm", d => d.Grouping.ToleranceBMm, (d, v) => d.Grouping.ToleranceBMm = v),
                Fields.D(ws, "Grouping", "Tolerance thickness", "mm", d => d.Grouping.ToleranceThicknessMm, (d, v) => d.Grouping.ToleranceThicknessMm = v),
                Fields.D(ws, "Grouping", "Maximum material increase", "fraction", d => d.Grouping.MaxMaterialIncrease, (d, v) => d.Grouping.MaxMaterialIncrease = v, "Initially 0.10 (10 %)"),
                Fields.D(ws, "Grouping", "Minimum clear distance between footings", "mm", d => d.Grouping.MinClearanceMm, (d, v) => d.Grouping.MinClearanceMm = v),
            });
            Advanced = new ObservableCollection<FieldRow>(new[]
            {
                Fields.N(ws, "Cover (B10)", "c_min,dur", "mm", d => d.Settings.Detailing.MinCoverDurabilityMm, (d, v) => d.Settings.Detailing.MinCoverDurabilityMm = v),
                Fields.N(ws, "Cover (B10)", "Δc_dev", "mm", d => d.Settings.Detailing.CoverDeviationMm, (d, v) => d.Settings.Detailing.CoverDeviationMm = v),
                Fields.S(ws, "Cover (B10)", "Exposure class", d => d.Settings.Detailing.ExposureClass, (d, v) => d.Settings.Detailing.ExposureClass = v),
                Fields.S(ws, "Cover (B10)", "Structural class", d => d.Settings.Detailing.StructuralClass, (d, v) => d.Settings.Detailing.StructuralClass = v),
                Fields.E(ws, "Cover (B10)", "Bottom casting condition", d => d.Settings.Detailing.BottomCasting, (d, v) => d.Settings.Detailing.BottomCasting = v),
                Fields.N(ws, "Detailing", "Maximum aggregate size", "mm", d => d.Settings.Detailing.AggregateSizeMm, (d, v) => d.Settings.Detailing.AggregateSizeMm = v),
                Fields.N(ws, "Crack control (B8)", "w_max", "mm", d => d.Settings.Detailing.CrackWidthLimitMm, (d, v) => d.Settings.Detailing.CrackWidthLimitMm = v),
                Fields.S(ws, "Crack control (B8)", "w_max provenance", d => d.Settings.Detailing.CrackWidthLimitProvenance, (d, v) => d.Settings.Detailing.CrackWidthLimitProvenance = v),
                Fields.E(ws, "Crack control (B8)", "Load duration", d => d.Settings.Detailing.CrackLoadDuration, (d, v) => d.Settings.Detailing.CrackLoadDuration = v),
                Fields.N(ws, "Concrete (B7)", "f_ctk,0.05 override", "MPa", d => d.Settings.Detailing.CharacteristicTensileStrength5MPa, (d, v) => d.Settings.Detailing.CharacteristicTensileStrength5MPa = v),
                Fields.S(ws, "Concrete (B7)", "f_ctk,0.05 justification", d => d.Settings.Detailing.TensileStrengthJustification, (d, v) => d.Settings.Detailing.TensileStrengthJustification = v),
                Fields.S(ws, "Concrete (B7)", "f_ctk,0.05 provenance", d => d.Settings.Detailing.TensileStrengthProvenance, (d, v) => d.Settings.Detailing.TensileStrengthProvenance = v),
                Fields.N(ws, "Starters (B6)", "Starter bar diameter", "mm", d => d.Settings.Detailing.StarterBarDiameterMm, (d, v) => d.Settings.Detailing.StarterBarDiameterMm = v),
                Fields.N(ws, "Starters (B6)", "Starter straight embedment", "mm", d => d.Settings.Detailing.StarterEmbedmentMm, (d, v) => d.Settings.Detailing.StarterEmbedmentMm = v),
                new FieldRow(ws, "Detailing", "Laps present", "", typeof(bool?), d => d.Settings.Detailing.LapsPresent, (d, v) => d.Settings.Detailing.LapsPresent = (bool?)v),
                new FieldRow(ws, "Loads (CI-10)", "Support reactions include the stem weight", "", typeof(bool?), d => d.Settings.ReactionsIncludeStemWeight, (d, v) => d.Settings.ReactionsIncludeStemWeight = (bool?)v, "Mandatory. Stem: support concrete between slab top and ground level. False: KSD adds it"),
                Fields.S(ws, "Interface (RC09)", "Joint roughness category", d => d.Settings.Interface.RoughnessCategory, (d, v) => d.Settings.Interface.RoughnessCategory = v),
                Fields.S(ws, "Interface (RC09)", "Roughness provenance", d => d.Settings.Interface.RoughnessProvenance, (d, v) => d.Settings.Interface.RoughnessProvenance = v),
                new FieldRow(ws, "Geotechnical (B1)", "ULS partial contact accepted", "", typeof(bool?), d => d.Settings.Geotechnical.UlsPartialContactGeotechnicallyAccepted, (d, v) => d.Settings.Geotechnical.UlsPartialContactGeotechnicallyAccepted = (bool?)v),
                Fields.S(ws, "Geotechnical (B1)", "Acceptance provenance", d => d.Settings.Geotechnical.UlsPartialContactAcceptanceProvenance, (d, v) => d.Settings.Geotechnical.UlsPartialContactAcceptanceProvenance = v),
            });
        }
        public ObservableCollection<FieldRow> Basic { get; }
        public ObservableCollection<FieldRow> Advanced { get; }
    }

    // ====================================================================== E. Automatic sizing
    public sealed class SizingRow
    {
        public string Ref { get; internal set; } = "";
        public StatusBadge Status { get; internal set; } = StatusPresenter.NotDesigned;
        public string Candidate { get; internal set; } = "";
        public double? MaxUtilization { get; internal set; }
        public string MaxUtilizationText => MaxUtilization.HasValue ? MaxUtilization.Value.ToString("R", CultureInfo.InvariantCulture) : "";
        public string GoverningCheck { get; internal set; } = "";
        public string GoverningCase { get; internal set; } = "";
        public string Optimality { get; internal set; } = "";
        public int Evaluations { get; internal set; }
        public string Budget { get; internal set; } = "";
        public string Messages { get; internal set; } = "";
        public string Source { get; internal set; } = "";
    }

    public sealed class SizingViewModel : ObservableObject
    {
        private readonly ProjectWorkspace _ws; private double _progress; private string _progressText = ""; private string? _manualMessage;
        public SizingViewModel(ProjectWorkspace ws)
        {
            _ws = ws;
            RunSelectedCommand = new AsyncCommand(ct => RunAsync(ws.Selection.ToArray(), ct), () => ws.Selection.Count > 0);
            RunAllCommand = new AsyncCommand(ct => RunAsync(ws.Document.Foundations.Select(f => f.Ref).ToArray(), ct), () => ws.Document.Foundations.Count > 0);
            CancelCommand = new RelayCommand(() => { RunSelectedCommand.Cancel(); RunAllCommand.Cancel(); });
            ws.Changed += (_, k) => { Refresh(); RunSelectedCommand.RaiseCanExecuteChanged(); RunAllCommand.RaiseCanExecuteChanged(); };
            Refresh();
        }
        public AsyncCommand RunSelectedCommand { get; }
        public AsyncCommand RunAllCommand { get; }
        public RelayCommand CancelCommand { get; }
        public ObservableCollection<SizingRow> Rows { get; } = new ObservableCollection<SizingRow>();
        public double Progress { get => _progress; private set => Set(ref _progress, value); }
        public string ProgressText { get => _progressText; private set => Set(ref _progressText, value); }
        public bool IsBusy => RunSelectedCommand.IsBusy || RunAllCommand.IsBusy;
        public string? ManualMessage { get => _manualMessage; private set => Set(ref _manualMessage, value); }

        /// <summary>Progress marshalling: the shell sets this to post onto the UI thread (default: synchronous, for tests).</summary>
        public Func<Action<SizingProgress>, IProgress<SizingProgress>> ProgressFactory { get; set; } = h => new SyncProgress<SizingProgress>(h);

        public async Task RunAsync(IReadOnlyList<string> refs, CancellationToken ct)
        {
            Progress = 0; ProgressText = $"Sizing {refs.Count} foundation(s)…";
            var p = ProgressFactory(x => { Progress = x.Fraction; ProgressText = $"{x.Done}/{x.Total} {(x.LastOutcome == null ? "sizing " + x.Current : x.Current + ": " + x.LastOutcome)}"; });
            try { await _ws.SizeAsync(refs, p, ct).ConfigureAwait(true); ProgressText = $"Done: {refs.Count} foundation(s)."; }
            catch (OperationCanceledException) { ProgressText = "Cancelled: foundations already sized keep their new results; the rest are unchanged."; throw; }
            finally { Refresh(); }
        }

        public void Refresh()
        {
            Rows.Clear();
            foreach (var rec in _ws.Document.Foundations.OrderBy(f => f.Ref, StringComparer.Ordinal))
            {
                var st = _ws.State(rec.Ref); var d = rec.Design; var stale = _ws.IsStale(rec);
                var b = st?.Sizing?.Best;
                Rows.Add(new SizingRow
                {
                    Ref = rec.Ref, Status = _ws.Badge(rec), Source = d?.Source.ToString() ?? "",
                    Candidate = d != null && d.LMm > 0 ? $"L{d.LMm:0}-B{d.BMm:0}-h{d.ThicknessMm:0}-X{d.BarsX}-Y{d.BarsY}" : "",
                    MaxUtilization = stale ? null : st?.Result?.Summary.Rows.Where(r => r.Utilization.HasValue).Select(r => r.Utilization).DefaultIfEmpty().Max(),
                    GoverningCheck = stale ? "" : b?.GoverningCheck ?? Governing(st)?.CheckId ?? "",
                    GoverningCase = stale ? "" : b?.GoverningCase ?? Governing(st)?.GoverningLoadCase ?? "",
                    Optimality = d?.Outcome == null ? (d?.Source == DesignSource.Manual ? "manual (not optimized)" : "") : d.OptimalityEstablished ? "established" : "NOT established",
                    Evaluations = d?.PipelineEvaluations ?? 0, Budget = $"{d?.PipelineEvaluations ?? 0} / {_ws.Document.Sizing.MaxEvaluations}",
                    Messages = d == null ? "" : string.Join(" | ", d.Messages),
                });
            }
        }

        private static CheckSummaryRow? Governing(DesignState? st) =>
            st?.Result?.Summary.Rows.Where(r => r.Utilization.HasValue).OrderByDescending(r => r.Utilization!.Value).FirstOrDefault();

        /// <summary>Manual override with immediate re-evaluation by the engine.</summary>
        public FootingDesignResult? ApplyManual(string reference, double l, double b, double h, BarSpec x, BarSpec y)
        {
            try
            {
                var r = _ws.Evaluate(reference, l, b, h, x, y);
                ManualMessage = $"{reference}: re-evaluated under {r.Loads.Count} combination(s): {StatusPresenter.ForSummary(r.Summary).Label}.";
                Refresh(); return r;
            }
            catch (InvalidOperationException e) { ManualMessage = e.Message; return null; }
        }
    }

    /// <summary>Synchronous IProgress (tests); the shell uses a dispatcher-posting implementation.</summary>
    public sealed class SyncProgress<T> : IProgress<T>
    {
        private readonly Action<T> _h; private readonly object _gate = new object();
        public SyncProgress(Action<T> h) { _h = h; }
        public void Report(T value) { lock (_gate) _h(value); }
    }

    // ====================================================================== F. Grouping
    public sealed class GroupRow
    {
        public string Id { get; internal set; } = "";
        public string Members { get; internal set; } = "";
        public StatusBadge Status { get; internal set; } = StatusPresenter.NotDesigned;
        public string Common { get; internal set; } = "";
        public string ConcreteIncrease { get; internal set; } = "";
        public string SteelIncrease { get; internal set; } = "";
        public string ObjectiveIncrease { get; internal set; } = "";
        public string Optimality { get; internal set; } = "";
        public string Messages { get; internal set; } = "";
        public FootingGroup Group { get; internal set; } = null!;
    }

    public sealed class MemberComparisonRow
    {
        public string Member { get; internal set; } = "";
        public string Individual { get; internal set; } = "";
        public string Grouped { get; internal set; } = "";
        public double IndividualConcreteM3 { get; internal set; }
        public double GroupedConcreteM3 { get; internal set; }
        public double IndividualSteelKg { get; internal set; }
        public double GroupedSteelKg { get; internal set; }
        public string GroupedClass { get; internal set; } = "";
    }

    public sealed class GoverningRow
    {
        public string CheckId { get; internal set; } = "";
        public string Member { get; internal set; } = "";
        public string LoadCase { get; internal set; } = "";
        public string Location { get; internal set; } = "";
        public string ComputedStatus { get; internal set; } = "";
        public string Utilization { get; internal set; } = "";
    }

    public sealed class GroupingViewModel : ObservableObject
    {
        private readonly ProjectWorkspace _ws; private GroupRow? _selected; private string? _message;
        public GroupingViewModel(ProjectWorkspace ws)
        {
            _ws = ws;
            RecommendCommand = new AsyncCommand(async ct => { await ws.GroupAsync(null, ct).ConfigureAwait(true); Refresh(); });
            ws.Changed += (_, k) => { if (k != WorkspaceChangeKind.Selection) Refresh(); };
            Refresh();
        }
        public AsyncCommand RecommendCommand { get; }
        public ObservableCollection<GroupRow> Groups { get; } = new ObservableCollection<GroupRow>();
        public ObservableCollection<MemberComparisonRow> Members { get; } = new ObservableCollection<MemberComparisonRow>();
        public ObservableCollection<GoverningRow> Governing { get; } = new ObservableCollection<GoverningRow>();
        public IReadOnlyList<string> Excluded => _ws.Grouping?.Excluded.Select(kv => $"{kv.Key}: {kv.Value}").ToArray() ?? Array.Empty<string>();
        public IReadOnlyList<GroupingEvent> History => _ws.Document.GroupingHistory;
        public bool Stale => _ws.GroupingStale;
        public string? Message { get => _message; private set => Set(ref _message, value); }
        public GroupRow? Selected { get => _selected; set { if (Set(ref _selected, value)) ShowDetails(); } }

        public void Refresh()
        {
            var keep = _selected?.Id;
            Groups.Clear();
            foreach (var g in _ws.Grouping?.Groups ?? Array.Empty<FootingGroup>())
                Groups.Add(new GroupRow
                {
                    Id = g.Id, Members = string.Join(", ", g.MemberRefs), Status = StatusPresenter.ForGroup(g.Status), Group = g,
                    Common = g.Common?.Id ?? "", ConcreteIncrease = g.Common == null ? "" : g.ConcreteIncrease.ToString("P2", CultureInfo.InvariantCulture),
                    SteelIncrease = g.Common == null ? "" : g.SteelIncrease.ToString("P2", CultureInfo.InvariantCulture),
                    ObjectiveIncrease = g.Common == null ? "" : g.ObjectiveIncrease.ToString("P2", CultureInfo.InvariantCulture),
                    Optimality = g.Common == null ? "" : g.OptimalityEstablished ? "established" : "NOT established", Messages = string.Join(" | ", g.Messages),
                });
            _selected = Groups.FirstOrDefault(x => x.Id == keep); Raise(nameof(Selected)); ShowDetails();
            Raise(nameof(Excluded)); Raise(nameof(History)); Raise(nameof(Stale));
        }

        private void ShowDetails()
        {
            Members.Clear(); Governing.Clear();
            var g = _selected?.Group; if (g == null) return;
            foreach (var q in g.Quantities)
            {
                var ind = _ws.State(q.MemberRef)?.Sizing?.Best;
                Members.Add(new MemberComparisonRow
                {
                    Member = q.MemberRef, Individual = ind?.Id ?? "", Grouped = g.Common?.Id ?? "", IndividualConcreteM3 = q.IndividualConcreteM3, GroupedConcreteM3 = q.GroupedConcreteM3,
                    IndividualSteelKg = q.IndividualSteelKg, GroupedSteelKg = q.GroupedSteelKg, GroupedClass = q.GroupedClass.ToString(),
                });
            }
            foreach (var r in g.Governing)
                Governing.Add(new GoverningRow { CheckId = r.CheckId, Member = r.MemberRef, LoadCase = r.LoadCase, Location = r.Location, ComputedStatus = r.ComputedStatus.ToString(),
                    Utilization = r.Utilization?.ToString("R", CultureInfo.InvariantCulture) ?? "" });
        }

        public void Merge(string a, string b) { Try(() => _ws.Merge(a, b)); }
        public void Split(string group, IReadOnlyList<string> members) { Try(() => _ws.Split(group, members)); }
        public void Apply(string group) { Try(() => _ws.ApplyGroup(group)); }

        private void Try(Action a)
        {
            try { a(); Message = null; }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException) { Message = e.Message; }
            Refresh();
        }
    }

    // ====================================================================== G. Plan coordination
    public struct PlanPoint
    {
        public PlanPoint(double x, double y) { X = x; Y = y; }
        public double X { get; }
        public double Y { get; }
    }

    public sealed class PlanShape
    {
        public string Ref { get; internal set; } = "";
        public string Kind { get; internal set; } = "";   // "footing" | "support"
        public IReadOnlyList<PlanPoint> Points { get; internal set; } = Array.Empty<PlanPoint>();
        public string Label { get; internal set; } = "";
        public bool Selected { get; internal set; }
        public bool HasIssue { get; internal set; }
        public bool Designed { get; internal set; }
        public Severity Severity { get; internal set; }
        public PlanPoint LabelAt { get; internal set; }
    }

    public sealed class PlanIssueRow
    {
        public string Kind { get; internal set; } = "";
        public string Footings { get; internal set; } = "";
        public string Message { get; internal set; } = "";
    }

    /// <summary>Plan layout primitives in global coordinates (m). The shell only scales and draws them.</summary>
    public sealed class PlanViewModel : ObservableObject
    {
        private readonly ProjectWorkspace _ws;
        public PlanViewModel(ProjectWorkspace ws) { _ws = ws; ws.Changed += (_, __) => Refresh(); Refresh(); }
        public ObservableCollection<PlanShape> Shapes { get; } = new ObservableCollection<PlanShape>();
        public ObservableCollection<PlanIssueRow> Issues { get; } = new ObservableCollection<PlanIssueRow>();
        public double MinX { get; private set; }
        public double MinY { get; private set; }
        public double MaxX { get; private set; }
        public double MaxY { get; private set; }

        public void Refresh()
        {
            Shapes.Clear(); Issues.Clear();
            IReadOnlyList<CoordinationIssue> issues;
            try { issues = _ws.Coordinate(); }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException) { issues = Array.Empty<CoordinationIssue>(); Issues.Add(new PlanIssueRow { Kind = "Error", Message = e.Message }); }
            var flagged = new HashSet<string>(issues.Where(i => i.Kind != CoordinationIssueKind.MissingPlacement).SelectMany(i => i.FootingRefs));
            foreach (var i in issues) Issues.Add(new PlanIssueRow { Kind = i.Kind.ToString(), Footings = string.Join(", ", i.FootingRefs), Message = i.Message });
            foreach (var rec in _ws.Document.Foundations.OrderBy(f => f.Ref, StringComparer.Ordinal))
            {
                var d = rec.Design; bool designed = d != null && d.LMm > 0;
                var mo = ModelFactory.MinimumOutline(_ws.Document, rec);   // O-1: the drawn outline is the one coordination checks
                double l = designed ? d!.LMm / 1000 : mo.LMm / 1000, b = designed ? d!.BMm / 1000 : mo.BMm / 1000;
                double a = rec.RotationDeg * Math.PI / 180;
                var label = rec.Ref + (designed ? $"\n{d!.LMm:0}×{d.BMm:0}×{d.ThicknessMm:0}" : "\n(not designed)") + (d?.GroupId != null ? $"\n[{d.GroupId}]" : "");
                bool sel = _ws.Selection.Contains(rec.Ref);
                Shapes.Add(new PlanShape { Ref = rec.Ref, Kind = "footing", Points = Rect(rec.X, rec.Y, a, l, b, 0, 0), Label = label, Selected = sel,
                    HasIssue = flagged.Contains(rec.Ref), Designed = designed, Severity = _ws.Badge(rec).Severity, LabelAt = new PlanPoint(rec.X, rec.Y) });
                Shapes.Add(new PlanShape { Ref = rec.Ref, Kind = "support", Points = Rect(rec.X, rec.Y, a, rec.SupportCxM, rec.SupportCyM, rec.SupportX0M, rec.SupportY0M), Selected = sel });
            }
            var all = Shapes.SelectMany(s => s.Points).ToArray();
            if (all.Length > 0) { MinX = all.Min(p => p.X) - 0.5; MaxX = all.Max(p => p.X) + 0.5; MinY = all.Min(p => p.Y) - 0.5; MaxY = all.Max(p => p.Y) + 0.5; }
            else { MinX = MinY = 0; MaxX = MaxY = 10; }
            Raise(nameof(MinX)); Raise(nameof(MaxX)); Raise(nameof(MinY)); Raise(nameof(MaxY));
        }

        private static PlanPoint[] Rect(double cx, double cy, double a, double l, double b, double x0, double y0)
        {
            double c = Math.Cos(a), s = Math.Sin(a);
            return new[] { (-l / 2, -b / 2), (l / 2, -b / 2), (l / 2, b / 2), (-l / 2, b / 2) }
                .Select(p => new PlanPoint(cx + (p.Item1 + x0) * c - (p.Item2 + y0) * s, cy + (p.Item1 + x0) * s + (p.Item2 + y0) * c)).ToArray();
        }

        /// <summary>Click selection: synchronized with the foundation list through the workspace selection.</summary>
        public void Select(string reference, bool additive)
        {
            if (!additive) _ws.Selection.Clear();
            if (_ws.Selection.Contains(reference)) { if (additive) _ws.Selection.Remove(reference); }
            else _ws.Selection.Add(reference);
        }

        public string? HitTest(double x, double y)
        {
            foreach (var s in Shapes.Where(s => s.Kind == "footing").Reverse())
                if (Inside(s.Points, x, y)) return s.Ref;
            return null;
        }

        private static bool Inside(IReadOnlyList<PlanPoint> poly, double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].Y > y) != (poly[j].Y > y) && x < (poly[j].X - poly[i].X) * (y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X) inside = !inside;
            return inside;
        }
    }

    // ====================================================================== H. Engineering results
    public sealed class CheckRow
    {
        public string CheckId { get; internal set; } = "";
        public StatusBadge Badge { get; internal set; } = StatusPresenter.NotDesigned;
        public string Formal { get; internal set; } = "";
        public string Computed { get; internal set; } = "";
        public bool UnderlyingFailure { get; internal set; }
        public double? Utilization { get; internal set; }
        /// <summary>Unrounded utilization ("R" format) used for decisions.</summary>
        public string UtilizationText => Utilization.HasValue ? Utilization.Value.ToString("R", CultureInfo.InvariantCulture) : "";
        public double? MaxComputedUtilization { get; internal set; }
        public string GoverningCase { get; internal set; } = "";
        public string GoverningLocation { get; internal set; } = "";
        public string Reason { get; internal set; } = "";
        public Explanation Explanation { get; internal set; } = null!;
    }

    public sealed class DetailRow
    {
        public string LoadCase { get; internal set; } = "";
        public string Location { get; internal set; } = "";
        public string Status { get; internal set; } = "";
        public string Utilization { get; internal set; } = "";
        public string Reason { get; internal set; } = "";
        public bool Governing { get; internal set; }
        public CalculationRecord Record { get; internal set; } = null!;
    }

    public sealed class TraceRow
    {
        public string Symbol { get; internal set; } = "";
        public string Value { get; internal set; } = "";
        public string Unit { get; internal set; } = "";
        public string Expression { get; internal set; } = "";
        public string Source { get; internal set; } = "";
    }

    public sealed class ResultsViewModel : ObservableObject
    {
        private readonly ProjectWorkspace _ws; private string? _ref; private CheckRow? _check; private DetailRow? _detail;
        public ResultsViewModel(ProjectWorkspace ws) { _ws = ws; ws.Changed += (_, k) => { if (k == WorkspaceChangeKind.Selection && ws.Selection.Count > 0) Reference = ws.Selection[ws.Selection.Count - 1]; else Load(); }; }
        public ObservableCollection<CheckRow> Checks { get; } = new ObservableCollection<CheckRow>();
        public ObservableCollection<DetailRow> Details { get; } = new ObservableCollection<DetailRow>();
        public ObservableCollection<TraceRow> Trace { get; } = new ObservableCollection<TraceRow>();
        public string? Reference { get => _ref; set { if (Set(ref _ref, value)) Load(); } }
        public StatusBadge Overall { get; private set; } = StatusPresenter.NotDesigned;
        public IReadOnlyList<string> SummaryReasons { get; private set; } = Array.Empty<string>();
        public IReadOnlyList<string> UnderlyingFailures => Checks.Where(c => c.UnderlyingFailure).Select(c => $"{c.CheckId}: calculated FAIL (max computed U = {c.MaxComputedUtilization?.ToString("R", CultureInfo.InvariantCulture) ?? "?"}) under formal {c.Formal}").ToArray();
        public CheckRow? SelectedCheck { get => _check; set { if (Set(ref _check, value)) LoadDetails(); } }
        public DetailRow? SelectedDetail { get => _detail; set { if (Set(ref _detail, value)) LoadTrace(); } }

        public void Load()
        {
            Checks.Clear(); Details.Clear(); Trace.Clear();
            var rec = _ref == null ? null : _ws.Document.Foundations.FirstOrDefault(f => f.Ref == _ref);
            Overall = rec == null ? StatusPresenter.NotDesigned : _ws.Badge(rec);
            var st = rec == null || _ws.IsStale(rec) ? null : _ws.State(rec.Ref);
            SummaryReasons = st?.Result?.Summary.Reasons ?? (rec?.Design?.Messages ?? new List<string>());
            if (st?.Result != null)
                foreach (var r in st.Result.Summary.Rows)
                    Checks.Add(new CheckRow
                    {
                        CheckId = r.CheckId, Badge = StatusPresenter.ForCheck(r), Formal = r.Status.ToString(), Computed = r.ComputedStatus.ToString(), UnderlyingFailure = r.UnderlyingFailure,
                        Utilization = r.Utilization, MaxComputedUtilization = r.MaxComputedUtilization, GoverningCase = r.GoverningLoadCase, GoverningLocation = r.GoverningLocation,
                        Reason = r.Reason, Explanation = StatusPresenter.Explain(r),
                    });
            Raise(nameof(Overall)); Raise(nameof(SummaryReasons)); Raise(nameof(UnderlyingFailures));
        }

        private void LoadDetails()
        {
            Details.Clear(); Trace.Clear();
            var st = _ref == null ? null : _ws.State(_ref);
            var set = _check == null ? null : st?.Result?[_check.CheckId];
            if (set == null) return;
            foreach (var d in set.Details)
                Details.Add(new DetailRow { LoadCase = d.LoadCaseId, Location = d.Location, Status = d.Result.Status.ToString(), Reason = d.Result.Reason ?? "",
                    Utilization = d.Result.Utilization?.Value.ToString("R", CultureInfo.InvariantCulture) ?? "", Governing = ReferenceEquals(d, set.Governing), Record = d });
        }

        private void LoadTrace()
        {
            Trace.Clear();
            if (_detail == null) return;
            foreach (var t in _detail.Record.Trace)
                Trace.Add(new TraceRow { Symbol = t.Symbol, Value = t.Value.ToString("R", CultureInfo.InvariantCulture), Unit = t.Unit, Expression = t.Expression, Source = t.Source });
        }

        /// <summary>Report preview (plain structured text) for the selected foundation; Batch 10 renders the formatted report from the same data.</summary>
        public string ReportPreview(ProjectRepository? repository = null)
        {
            Load();   // Batch 11A-C1 O-3: never render a stale check list
            var rec = _ref == null ? null : _ws.Document.Foundations.FirstOrDefault(f => f.Ref == _ref);
            var sb = new StringBuilder();
            sb.AppendLine("KSD Foundation Designer - calculation summary (PREVIEW, Batch 10 renders the report)");
            sb.AppendLine($"Project: {_ws.Document.Info.Name} {_ws.Document.Info.Number}   Profile: {_ws.Profile.ProfileId} v{_ws.Profile.Version} ({_ws.Profile.Hash.Substring(0, 12)})   Engine: {ProjectRepository.EngineVersion}");
            if (rec == null) { sb.AppendLine("No foundation selected."); return sb.ToString(); }
            sb.AppendLine($"Foundation {rec.Ref} ({rec.Type})   Status: {Overall.Label}");
            if (Overall.Status != DisplayStatus.VerifiedFeasible) sb.AppendLine("NOT A VERIFIED DESIGN - NOT FOR CONSTRUCTION.");
            var d = rec.Design;
            if (d != null && d.LMm > 0) sb.AppendLine($"Design: L = {d.LMm:0} mm, B = {d.BMm:0} mm, h = {d.ThicknessMm:0} mm, bottom X {d.BarsX}, Y {d.BarsY} ({d.Source}{(d.RevisionId != null ? ", revision " + d.RevisionId : ", not saved")})");
            foreach (var u in UnderlyingFailures) sb.AppendLine("UNDERLYING FAILURE: " + u);
            sb.AppendLine("Check | formal | computed | U (unrounded) | governing case | location | explanation");
            foreach (var c in Checks) sb.AppendLine($"{c.CheckId} | {c.Formal} | {c.Computed} | {c.UtilizationText} | {c.GoverningCase} | {c.GoverningLocation} | {c.Reason}");
            foreach (var r in SummaryReasons) sb.AppendLine("- " + r);
            sb.AppendLine(ExportSource(rec, repository));
            return sb.ToString();
        }

        /// <summary>
        /// Batch 11A-C1 O-3: exported reports read the latest SAVED revision, which can differ from the in-memory design shown above
        /// (e.g. after a new sizing or manual re-evaluation that has not been saved). Say which revision the export will use.
        /// </summary>
        internal string ExportSource(FoundationRecord rec, ProjectRepository? repository)
        {
            if (repository == null) return "EXPORT: the project has not been saved; reports are generated from saved revisions only.";
            var latest = repository.LatestRevisions().TryGetValue(rec.Ref, out var id) ? id : null;
            if (latest == null) return $"EXPORT: {rec.Ref} has no saved revision and will not appear in the exported reports. Save first.";
            if (_ws.HasUnsavedChanges || rec.Design?.RevisionId != latest)
                return $"WARNING: this preview shows the CURRENT design; the export uses saved revision {latest}, which may differ. Save to export what is shown.";
            if (_ws.IsStale(rec)) return $"WARNING: the inputs changed after saved revision {latest}. The exported reports show this design as STALE. Design again and save.";
            return $"Export source: saved revision {latest} (matches this preview).";
        }
    }

    // ====================================================================== shell
    /// <summary>Main view model: pages, workflow, project lifecycle (new / open / save) and the global status line.</summary>
    public sealed class MainViewModel : ObservableObject, IDisposable
    {
        private readonly ICodeProfileProvider _profiles; private readonly IUserInteraction _ui; private readonly ISnapshotSource? _live;
        private WorkflowPage _page = WorkflowPage.ProjectSetup; private ProjectRepository? _repo; private string _statusLine = "";

        public MainViewModel(ICodeProfileProvider profiles, IUserInteraction ui, ISnapshotSource? live = null)
        {
            _profiles = profiles; _ui = ui; _live = live;
            Workspace = new ProjectWorkspace(new ProjectDocument(), profiles);
            Build();
            NewCommand = new RelayCommand(() => New());
            OpenCommand = new RelayCommand(() => { var p = _ui.OpenFile("Open KSD project", "KSD project (*.ksdproj)|*.ksdproj"); if (p != null) Open(p); });
            SaveCommand = new RelayCommand(() => Save());
            SaveAsCommand = new RelayCommand(() => SaveAs());
            NavigateCommand = new RelayCommand(p => { if (p is WorkflowPage wp) CurrentPage = wp; else if (p is string s && Enum.TryParse<WorkflowPage>(s, out var x)) CurrentPage = x; });
        }

        public static readonly IReadOnlyList<PageInfo> PageList = new[]
        {
            new PageInfo(WorkflowPage.ProjectSetup, "Project setup", false, "0"),
            new PageInfo(WorkflowPage.Import, "1 Import", true, "1"),
            new PageInfo(WorkflowPage.Foundations, "Foundations", false, ""),
            new PageInfo(WorkflowPage.DesignSettings, "Design settings", false, ""),
            new PageInfo(WorkflowPage.Sizing, "2 Design", true, "2"),
            new PageInfo(WorkflowPage.Grouping, "3 Group", true, "3"),
            new PageInfo(WorkflowPage.Plan, "Plan", false, ""),
            new PageInfo(WorkflowPage.Results, "4 Review", true, "4"),
            new PageInfo(WorkflowPage.Report, "5 Report", true, "5"),
        };

        public ProjectWorkspace Workspace { get; private set; }
        public ProjectSetupViewModel Setup { get; private set; } = null!;
        public ImportViewModel Import { get; private set; } = null!;
        public FoundationListViewModel Foundations { get; private set; } = null!;
        public DesignSettingsViewModel Settings { get; private set; } = null!;
        public SizingViewModel Sizing { get; private set; } = null!;
        public GroupingViewModel Grouping { get; private set; } = null!;
        public PlanViewModel Plan { get; private set; } = null!;
        public ResultsViewModel Results { get; private set; } = null!;
        public RelayCommand NewCommand { get; }
        public RelayCommand OpenCommand { get; }
        public RelayCommand SaveCommand { get; }
        public RelayCommand SaveAsCommand { get; }
        public RelayCommand NavigateCommand { get; }
        public string? ProjectPath => _repo?.Path;
        public WorkflowPage CurrentPage { get => _page; set => Set(ref _page, value); }
        public string StatusLine { get => _statusLine; private set => Set(ref _statusLine, value); }
        public IReadOnlyList<RevisionRow> RevisionHistory => _repo?.History() ?? Array.Empty<RevisionRow>();

        private SynchronizationContext? _uiCtx;
        /// <summary>UI synchronization context (shell): applied to every workspace this view model creates.</summary>
        public SynchronizationContext? UiContext { get => _uiCtx; set { _uiCtx = value; Workspace.UiContext = value; } }

        private void Build()
        {
            Workspace.UiContext = _uiCtx;
            Setup = new ProjectSetupViewModel(Workspace); Import = new ImportViewModel(Workspace, _ui, _live); Foundations = new FoundationListViewModel(Workspace);
            Settings = new DesignSettingsViewModel(Workspace); Sizing = new SizingViewModel(Workspace); Grouping = new GroupingViewModel(Workspace);
            Plan = new PlanViewModel(Workspace); Results = new ResultsViewModel(Workspace);
            Workspace.Changed += (_, __) => UpdateStatus();
            foreach (var p in new[] { nameof(Setup), nameof(Import), nameof(Foundations), nameof(Settings), nameof(Sizing), nameof(Grouping), nameof(Plan), nameof(Results), nameof(Workspace) }) Raise(p);
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            var fs = Workspace.Document.Foundations;
            int stale = fs.Count(Workspace.IsStale), designed = fs.Count(f => f.Design != null && !Workspace.IsStale(f));
            StatusLine = $"{Workspace.Document.Info.Name} | {fs.Count} foundation(s), {designed} designed, {stale} stale | profile {Workspace.Profile.ProfileId}{(Workspace.Profile.ProfileId == TestOnlyProfile.ProfileId ? " - TEST ONLY, NOT FOR PRODUCTION" : " (controlled verification pending)")} | "
                + (Workspace.HasUnsavedChanges ? "unsaved changes" : "saved") + (ProjectPath != null ? " | " + ProjectPath : "");
        }

        public void New()
        {
            if (Workspace.HasUnsavedChanges && !_ui.Confirm("Discard unsaved changes?")) return;
            _repo?.Dispose(); _repo = null;
            Workspace = new ProjectWorkspace(new ProjectDocument(), _profiles);
            Build(); CurrentPage = WorkflowPage.ProjectSetup;
        }

        /// <summary>
        /// EV-04C-I02 (F-EV04-1): validate-then-commit. The file is opened, its code profile checked against the catalogue and the
        /// workspace fully built and restored in locals; only then is the current project replaced. A rejected project (e.g. a TEST-ONLY
        /// project in the production app) leaves the current project, repository, profile, revisions, dirty state, status line and
        /// view models exactly as they were, so the user can keep editing, create a new project or open another without restarting.
        /// </summary>
        public void Open(string path)
        {
            if (Workspace.HasUnsavedChanges && !_ui.Confirm("Discard unsaved changes?")) return;
            ProjectRepository? candidate = null;
            try
            {
                candidate = ProjectRepository.Open(path, out var doc);
                var profileId = doc.Settings.CodeProfileId;
                if (!_profiles.Available.Contains(profileId))
                    throw new KeyNotFoundException($"Code profile '{profileId}' is not available.");   // compatibility first, before any state change
                var ws = new ProjectWorkspace(doc, _profiles) { UiContext = _uiCtx };
                _ = ws.Profile;                                                                     // resolves, or throws before commit
                ws.RestoreResults(candidate.GetRevisionRecord);
                ws.HasUnsavedChanges = false;
                var historical = ws.HistoricalDifferences;

                // ---- commit (no failure path below) ----
                _repo?.Dispose(); _repo = candidate; candidate = null;
                Workspace = ws;
                Build(); Raise(nameof(ProjectPath)); Raise(nameof(RevisionHistory));
                foreach (var kv in historical)
                    _ui.Inform($"{kv.Key}: recalculation with the current engine differs from stored revision {Workspace.Document.Get(kv.Key).Design?.RevisionId}. The stored revision and its reports are unchanged; re-design and save to create a new revision.\n" + string.Join("\n", kv.Value.Take(10)));
            }
            catch (Exception e) when (e is InvalidOperationException || e is System.IO.IOException || e is FormatException || e is System.Text.Json.JsonException || e is Microsoft.Data.Sqlite.SqliteException || e is KeyNotFoundException || e is ArgumentException)
            { _ui.Inform("Could not open the project: " + e.Message + " The current project is unchanged."); }
            finally
            {
                candidate?.Dispose();                                                               // a rejected file is never left open
            }
        }

        /// <summary>Save As: copies the whole project (all revisions and history) to a new file and continues there; the original file is unchanged.</summary>
        public SaveReport? SaveAs(string? path = null)
        {
            path ??= _ui.SaveFile("Save KSD project as", "KSD project (*.ksdproj)|*.ksdproj", (Workspace.Document.Info.Name ?? "project") + ".ksdproj");
            if (path == null) return null;
            if (_repo == null) return Save(path);
            try
            {
                var copy = _repo.SaveAs(path);
                _repo.Dispose(); _repo = copy;
                return Save();
            }
            catch (Exception e) when (e is InvalidOperationException || e is System.IO.IOException || e is Microsoft.Data.Sqlite.SqliteException)
            { _ui.Inform("Save As failed: " + e.Message); return null; }
        }

        public ProjectRepository? Repository => _repo;

        public SaveReport? Save(string? path = null)
        {
            try
            {
                if (_repo == null)
                {
                    path ??= _ui.SaveFile("Save KSD project", "KSD project (*.ksdproj)|*.ksdproj", (Workspace.Document.Info.Name ?? "project") + ".ksdproj");
                    if (path == null) return null;
                    _repo = ProjectRepository.Create(path, Workspace.Document);
                }
                var r = _repo.Save(Workspace);
                foreach (var m in r.Messages) _ui.Inform(m);
                Raise(nameof(ProjectPath)); Raise(nameof(RevisionHistory)); UpdateStatus();
                return r;
            }
            catch (Exception e) when (e is InvalidOperationException || e is System.IO.IOException || e is Microsoft.Data.Sqlite.SqliteException)
            { _ui.Inform("Save failed: " + e.Message); return null; }
        }

        public void Dispose() => _repo?.Dispose();
    }
}
