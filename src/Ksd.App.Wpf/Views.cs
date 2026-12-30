using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Geotechnical;
using Ksd.Presentation;
using Ksd.Presentation.Model;

namespace Ksd.App.Wpf
{
    /// <summary>Compact KINSTRUCT engineering palette and control builders (no decoration: tables, numbers, plan).</summary>
    internal static class Ui
    {
        public static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37));
        public static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(0x5B, 0x67, 0x78));
        public static readonly Brush Rule = new SolidColorBrush(Color.FromRgb(0xD5, 0xDB, 0xE3));
        public static readonly Brush Panel = new SolidColorBrush(Color.FromRgb(0xF4, 0xF6, 0xF8));
        public static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(0x0B, 0x4F, 0x8A));

        public static Brush ForSeverity(Severity s) => s switch
        {
            Severity.Ok => new SolidColorBrush(Color.FromRgb(0xD8, 0xF0, 0xDC)),
            Severity.Caution => new SolidColorBrush(Color.FromRgb(0xFF, 0xF1, 0xC2)),
            Severity.Warning => new SolidColorBrush(Color.FromRgb(0xFD, 0xDC, 0xB5)),
            Severity.Failure => new SolidColorBrush(Color.FromRgb(0xF8, 0xC9, 0xC9)),
            _ => Brushes.Transparent,
        };

        public static TextBlock Text(string text, double size = 12, bool bold = false, Brush? fg = null) =>
            new TextBlock { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = fg ?? Ink, Margin = new Thickness(0, 2, 8, 2), TextWrapping = TextWrapping.Wrap };

        public static TextBlock Bound(string path, double size = 12, bool bold = false, Brush? fg = null)
        {
            var t = Text("", size, bold, fg); t.SetBinding(TextBlock.TextProperty, new Binding(path) { Mode = BindingMode.OneWay }); return t;
        }

        public static TextBlock Heading(string text) => new TextBlock { Text = text, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Accent, Margin = new Thickness(0, 4, 0, 6) };

        public static Button Button(string text, ICommand? cmd = null, Action? click = null)
        {
            var b = new Button { Content = text, Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 2, 6, 2), MinWidth = 70 };
            if (cmd != null) b.Command = cmd;
            if (click != null) b.Click += (_, __) => click();
            return b;
        }

        public static StackPanel Row(params UIElement[] items) { var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) }; foreach (var i in items) p.Children.Add(i); return p; }
        public static StackPanel Stack(params UIElement[] items) { var p = new StackPanel(); foreach (var i in items) p.Children.Add(i); return p; }

        public static TextBox Input(double width = 90, string? path = null, object? source = null)
        {
            var t = new TextBox { Width = width, Margin = new Thickness(0, 2, 6, 2), VerticalContentAlignment = VerticalAlignment.Center };
            if (path != null) t.SetBinding(TextBox.TextProperty, new Binding(path) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus, TargetNullValue = "" });
            return t;
        }

        public static DataGrid Grid(object? items = null, bool readOnly = true, double maxHeight = double.PositiveInfinity)
        {
            var g = new DataGrid
            {
                AutoGenerateColumns = false, IsReadOnly = readOnly, CanUserAddRows = false, CanUserDeleteRows = false, HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal, HorizontalGridLinesBrush = Rule, RowHeight = double.NaN, FontSize = 12,
                Margin = new Thickness(0, 2, 0, 6), MaxHeight = maxHeight, SelectionMode = DataGridSelectionMode.Extended, BorderBrush = Rule,
                AlternatingRowBackground = Panel,
            };
            if (items is IEnumerable e) g.ItemsSource = e;
            g.PreviewMouseWheel += ForwardWheelWhenAtEnd;
            return g;
        }

        /// <summary>
        /// Batch 11A-C1 U-1: a DataGrid swallows the mouse wheel even when it cannot scroll, so a page (e.g. Project setup) inside a
        /// ScrollViewer did not scroll. When the grid is at its scroll limit in the wheel direction, pass the wheel to the parent.
        /// </summary>
        private static void ForwardWheelWhenAtEnd(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled || !(sender is DependencyObject d)) return;
            var sv = FindChild<ScrollViewer>(d);
            var canScroll = sv != null && sv.ScrollableHeight > 0 && (e.Delta > 0 ? sv.VerticalOffset > 0 : sv.VerticalOffset < sv.ScrollableHeight);
            if (canScroll || !(VisualTreeHelper.GetParent(d) is UIElement parent)) return;
            e.Handled = true;
            parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = sender });
        }

        private static T? FindChild<T>(DependencyObject root) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var c = VisualTreeHelper.GetChild(root, i);
                if (c is T t) return t;
                var deeper = FindChild<T>(c);
                if (deeper != null) return deeper;
            }
            return null;
        }

        public static DataGrid Col(this DataGrid g, string header, string path, bool editable = false, string? format = null, double width = double.NaN)
        {
            var b = new Binding(path) { Mode = editable ? BindingMode.TwoWay : BindingMode.OneWay, StringFormat = format, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus, TargetNullValue = "" };
            g.Columns.Add(new DataGridTextColumn { Header = header, Binding = b, IsReadOnly = !editable, Width = double.IsNaN(width) ? DataGridLength.Auto : new DataGridLength(width) });
            return g;
        }

        public static DataGrid Check(this DataGrid g, string header, string path, string? enabledPath = null, string? toolTipPath = null)
        {
            var col = new DataGridCheckBoxColumn { Header = header, Binding = new Binding(path) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }, IsReadOnly = false };
            if (enabledPath != null)
            {
                // Batch 11A-C1 U-2: rows that the gate refuses show a disabled check box instead of a tick that reverts.
                var style = new Style(typeof(CheckBox));
                style.Setters.Add(new Setter(UIElement.IsEnabledProperty, new Binding(enabledPath)));
                if (toolTipPath != null)
                {
                    // R1-T3i: the reason is the tooltip of the disabled box (ShowOnDisabled, otherwise WPF hides it)
                    style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new Binding(toolTipPath) { TargetNullValue = null }));
                    style.Setters.Add(new Setter(ToolTipService.ShowOnDisabledProperty, true));
                }
                col.ElementStyle = style;
                var edit = new Style(typeof(CheckBox));
                edit.Setters.Add(new Setter(UIElement.IsEnabledProperty, new Binding(enabledPath)));
                col.EditingElementStyle = edit;
            }
            g.Columns.Add(col);
            return g;
        }

        public static DataGrid Combo(this DataGrid g, string header, string path, IEnumerable items)
        {
            g.Columns.Add(new DataGridComboBoxColumn { Header = header, ItemsSource = items, SelectedItemBinding = new Binding(path) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged } });
            return g;
        }

        /// <summary>Status badge column: label on a severity-coloured cell; the full explanation as a tooltip.</summary>
        public static DataGrid Badge(this DataGrid g, string header, string badgePath)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetBinding(Border.BackgroundProperty, new Binding(badgePath + ".Severity") { Converter = SeverityBrush.Instance });
            border.SetValue(Border.PaddingProperty, new Thickness(4, 1, 4, 1));
            border.SetBinding(FrameworkElement.ToolTipProperty, new Binding(badgePath + ".Explanation"));
            var text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new Binding(badgePath + ".Label"));
            text.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            border.AppendChild(text);
            g.Columns.Add(new DataGridTemplateColumn { Header = header, CellTemplate = new DataTemplate { VisualTree = border } });
            return g;
        }

        public static GroupBox Box(string header, UIElement content) => new GroupBox { Header = header, Content = content, Margin = new Thickness(0, 4, 0, 6), Padding = new Thickness(6), BorderBrush = Rule };

        public static ScrollViewer Scroll(UIElement content) => new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(12, 6, 12, 6) };

        /// <summary>Editable property table for <see cref="FieldRow"/>s (value typed as text; parse errors shown on the row, document unchanged).</summary>
        public static DataGrid Fields(IEnumerable rows)
        {
            var g = Grid(rows, readOnly: false);
            var view = (CollectionView)CollectionViewSource.GetDefaultView(rows);
            if (view.GroupDescriptions != null && view.GroupDescriptions.Count == 0) view.GroupDescriptions.Add(new PropertyGroupDescription("Group"));
            var header = new FrameworkElementFactory(typeof(TextBlock));
            header.SetBinding(TextBlock.TextProperty, new Binding("Name"));
            header.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            header.SetValue(TextBlock.ForegroundProperty, Accent);
            header.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 6, 0, 2));
            g.GroupStyle.Add(new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = header } });
            return g.Col("Input", "Label", width: 260).Col("Value", "Value", editable: true, width: 170).Col("Unit", "Unit", width: 70)
                    .Col("Validation", "Error", width: 220).Col("Note", "Hint", width: 320);
        }

        public static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        public static bool TryD(string s, out double v) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
    }

    internal sealed class SeverityBrush : IValueConverter
    {
        public static readonly SeverityBrush Instance = new SeverityBrush();
        public object Convert(object value, Type t, object p, CultureInfo c) => value is Severity s ? Ui.ForSeverity(s) : Brushes.Transparent;
        public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
    }

    // ====================================================================== main window
    public sealed class MainWindow : Window
    {
        private readonly MainViewModel _vm; private readonly ContentControl _host = new ContentControl();
        private readonly Dictionary<WorkflowPage, Func<UIElement>> _pages = new Dictionary<WorkflowPage, Func<UIElement>>();
        private readonly ListBox _nav = new ListBox();

        public MainWindow(MainViewModel vm)
        {
            _vm = vm; DataContext = vm;
            Title = "KSD Foundation Designer - R1"; Width = 1440; Height = 900; FontFamily = new FontFamily("Segoe UI"); FontSize = 12; Background = Brushes.White;
            _pages[WorkflowPage.ProjectSetup] = () => Pages.Setup(_vm);
            _pages[WorkflowPage.Import] = () => Pages.Import(_vm);
            _pages[WorkflowPage.Foundations] = () => Pages.Foundations(_vm);
            _pages[WorkflowPage.DesignSettings] = () => Pages.Settings(_vm);
            _pages[WorkflowPage.Sizing] = () => Pages.Sizing(_vm);
            _pages[WorkflowPage.Grouping] = () => Pages.Grouping(_vm);
            _pages[WorkflowPage.Plan] = () => Pages.Plan(_vm);
            _pages[WorkflowPage.Results] = () => Pages.Results(_vm);
            _pages[WorkflowPage.Report] = () => Pages.Report(_vm);

            var dock = new DockPanel();
            var bar = Ui.Row(Ui.Button("New", _vm.NewCommand), Ui.Button("Open…", _vm.OpenCommand), Ui.Button("Save", _vm.SaveCommand), Ui.Button("Save As…", _vm.SaveAsCommand), Ui.Button("Refresh (F5)", click: ShowPage),
                Ui.Text("   Import → Design → Group → Review → Report", 12, true, Ui.Accent));
            bar.Margin = new Thickness(8, 4, 8, 4);
            DockPanel.SetDock(bar, Dock.Top); dock.Children.Add(bar);
            var status = new Border { Background = Ui.Panel, BorderBrush = Ui.Rule, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(8, 3, 8, 3), Child = Ui.Bound(nameof(MainViewModel.StatusLine), 11, false, Ui.Muted) };
            DockPanel.SetDock(status, Dock.Bottom); dock.Children.Add(status);

            _nav.Width = 170; _nav.BorderThickness = new Thickness(0, 0, 1, 0); _nav.BorderBrush = Ui.Rule; _nav.Background = Ui.Panel;
            foreach (var p in MainViewModel.PageList)
                _nav.Items.Add(new ListBoxItem { Content = p.Title, Tag = p.Page, Padding = new Thickness(10, 6, 10, 6), FontWeight = p.Primary ? FontWeights.SemiBold : FontWeights.Normal });
            _nav.SelectionChanged += (_, __) => { if (_nav.SelectedItem is ListBoxItem i) _vm.CurrentPage = (WorkflowPage)i.Tag; };
            DockPanel.SetDock(_nav, Dock.Left); dock.Children.Add(_nav);
            dock.Children.Add(_host);
            Content = dock;

            _vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.CurrentPage)) ShowPage();
                else if (e.PropertyName == nameof(MainViewModel.Workspace)) ShowPage();   // new/open: rebuild the page for the new workspace
            };
            // Batch 11A-C1 U-3: pages are built from the view models when shown; F5 / Refresh rebuilds the current page after an action.
            KeyDown += (_, e) => { if (e.Key == Key.F5) { ShowPage(); e.Handled = true; } };
            Closing += (_, e) => { if (_vm.Workspace.HasUnsavedChanges && MessageBox.Show("Discard unsaved changes?", Title, MessageBoxButton.YesNo) != MessageBoxResult.Yes) e.Cancel = true; };
            ShowPage();
        }

        private void ShowPage()
        {
            _host.Content = _pages[_vm.CurrentPage]();
            foreach (ListBoxItem i in _nav.Items) if ((WorkflowPage)i.Tag == _vm.CurrentPage && !ReferenceEquals(_nav.SelectedItem, i)) _nav.SelectedItem = i;
        }
    }

    // ====================================================================== pages
    internal static class Pages
    {
        // ---------------------------------------------------------------- A
        public static UIElement Setup(MainViewModel vm)
        {
            var s = vm.Setup;
            var verification = Ui.Grid(s.Parameters, maxHeight: 360).Col("Id", "Id").Col("Parameter", "Name", width: 260).Col("Value", "Value").Col("Unit", "Unit")
                .Col("Standard / clause", "Clause", width: 200).Col("Source", "Source").Col("Verification status", "Status", width: 330);
            var summary = Ui.Text(s.VerificationSummary, 12, true, Brushes.DarkRed);
            s.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ProjectSetupViewModel.Parameters)) { verification.ItemsSource = s.Parameters; summary.Text = s.VerificationSummary; } };
            return Ui.Scroll(Ui.Stack(
                Ui.Heading("Project setup"),
                Ui.Text("Project information, materials and code profile, soil bearing resistance and groundwater, founding levels and cover. Every edit marks dependent designs STALE; nothing is recalculated silently.", 11, false, Ui.Muted),
                Ui.Fields(s.Fields),
                Ui.Heading("Code verification status"),
                summary, verification,
                Ui.Heading("Revisions (saved calculation records)"),
                Ui.Grid(vm.RevisionHistory, maxHeight: 220).Col("Revision", "RevisionId").Col("Parent", "ParentId").Col("Foundation", "FootingRef").Col("Record status", "Status")
                    .Col("Approved by", "ApprovedBy").Col("Profile hash", "ProfileHash", width: 160).Col("Engine", "EngineVersion"),
                Ui.Text("Record approval is not a compliance claim; only a current VERIFIED FEASIBLE design can be approved. Approved revisions are never overwritten: changes create Draft descendants.", 11, false, Ui.Muted)));
        }

        // ---------------------------------------------------------------- B
        public static UIElement Import(MainViewModel vm)
        {
            var i = vm.Import; var s = i.Session;
            var root = new StackPanel { DataContext = i };
            root.Children.Add(Ui.Heading("ETABS import"));
            root.Children.Add(Ui.Row(Ui.Button("Load snapshot file…", i.LoadFileCommand),
                Ui.Button(i.Live == null ? "Live extraction (not configured)" : "Extract from ETABS (read-only)…", i.ExtractCommand),
                Ui.Text(i.Live?.Description ?? "Live extraction runs the accepted read-only tool on a disposable model; set KSD_EXTRACT_TOOL to enable.", 11, false, Ui.Muted)));
            root.Children.Add(Ui.Bound("Error", 12, true, Brushes.DarkRed));
            root.Children.Add(Ui.Bound("ExtractCommand.LastError", 12, true, Brushes.DarkRed));
            var ident = Ui.Stack(Bound(s, nameof(ImportSession.IdentityText)), Bound(s, nameof(ImportSession.UnitsText)), Bound(s, nameof(ImportSession.ProtectionText)));
            root.Children.Add(Ui.Box("Connection, model identity, units and source protection", ident));
            var rsa = Ui.Text(s.RsaNotice, 12, true, Brushes.DarkRed);
            root.Children.Add(Ui.Box("R1 restriction", rsa));

            var combos = Ui.Grid(s.Combinations, readOnly: false, maxHeight: 260)
                .Check("Include", nameof(CombinationRow.Include), nameof(CombinationRow.CanInclude), nameof(CombinationRow.IncludeMessage)).Col("Combination", nameof(CombinationRow.Name)).Col("ETABS type", nameof(CombinationRow.RawType))
                .Col("Result availability", nameof(CombinationRow.Availability)).Combo("Situation", nameof(CombinationRow.Situation), Enum.GetValues(typeof(DesignSituation))).Combo("SLS type", nameof(CombinationRow.SlsType), Enum.GetValues(typeof(Ksd.Engineering.Pipeline.SlsCombinationType)))
                .Col("γ_G", nameof(CombinationRow.PermanentFactor), editable: true, format: "0.###").Col("γ_Q surcharge", nameof(CombinationRow.SurchargeFactor), editable: true, format: "0.###")
                .Col("γ uplift", nameof(CombinationRow.UpliftFactor), editable: true, format: "0.###").Col("Confirmed by (engineer)", nameof(CombinationRow.ConfirmedBy), editable: true)
                .Col("R1 status", nameof(CombinationRow.R1Status), width: 330).Col("Note", nameof(CombinationRow.IncludeMessage), width: 360);
            root.Children.Add(Ui.Box("Combinations (situation proposals are advisory; each included row needs engineer confirmation; crack width uses quasi-permanent SLS combinations only)", combos));
            root.Children.Add(Ui.Row(Ui.Text("Combinations not included are not needed for the design. Acknowledged by (engineer):"), Ui.Input(200, nameof(ImportSession.UnmappedAcknowledgedBy), s)));

            var supports = Ui.Grid(s.Supports, readOnly: false, maxHeight: 240).Check("Select", nameof(SupportRow.Selected)).Col("Support", nameof(SupportRow.Name))
                .Col("X (m)", nameof(SupportRow.X), format: "0.###").Col("Y (m)", nameof(SupportRow.Y), format: "0.###").Col("Z (m)", nameof(SupportRow.Z), format: "0.###")
                .Col("Fully fixed", nameof(SupportRow.FullyFixed)).Col("Local axes rotated", nameof(SupportRow.LocalAxesRotated)).Col("Assigned to", nameof(SupportRow.AssignedTo));
            var dist = Ui.Input(80, nameof(ImportSession.SupportToFoundingPlaneM), s);
            root.Children.Add(Ui.Box("Supports and wall groups", Ui.Stack(supports,
                Ui.Row(Ui.Button("Propose column footings (F01)", i.ProposeColumnsCommand), Ui.Button("Propose wall footings (F02)", i.ProposeWallsCommand),
                    Ui.Text("Support joint to founding plane (m, engineer):"), dist))));
            var defs = Ui.Grid(s.Definitions, readOnly: false, maxHeight: 240).Col("Footing", nameof(FootingDefinitionRow.Ref), editable: true).Col("Type", nameof(FootingDefinitionRow.Type))
                .Col("Support(s)", "Supports.Count").Col("Centre X", nameof(FootingDefinitionRow.CentreX), format: "0.###").Col("Centre Y", nameof(FootingDefinitionRow.CentreY), format: "0.###")
                .Col("Support cx (m)", nameof(FootingDefinitionRow.SupportCxM), editable: true, format: "0.###").Col("Support cy (m)", nameof(FootingDefinitionRow.SupportCyM), editable: true, format: "0.###")
                .Col("Wall group confirmed by", nameof(FootingDefinitionRow.ConfirmedBy), editable: true).Col("Note", nameof(FootingDefinitionRow.Note), width: 300);
            root.Children.Add(Ui.Box("Footing definitions", defs));

            var validation = new ListBox { MaxHeight = 140, Foreground = Brushes.DarkRed, BorderBrush = Ui.Rule };
            void RefreshValidation() => validation.ItemsSource = i.ValidationMessages;
            root.Children.Add(Ui.Row(Ui.Button("Validate", click: RefreshValidation), Ui.Button("Import into project", click: () => { i.Apply(); RefreshValidation(); })));
            root.Children.Add(validation);
            var imported = new ListBox { MaxHeight = 140 }; var excluded = new ListBox { MaxHeight = 140 }; var blocked = new ListBox { MaxHeight = 140, Foreground = Brushes.DarkRed };
            i.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ImportViewModel.Outcome) && i.Outcome != null) { imported.ItemsSource = i.Outcome.Extraction.Concat(i.Outcome.Imported).ToList(); /* R1-CI4: the isolated-copy run first */ excluded.ItemsSource = i.Outcome.Excluded; blocked.ItemsSource = i.Outcome.Blocked; } };
            root.Children.Add(Ui.Box("Imported", imported)); root.Children.Add(Ui.Box("Excluded", excluded)); root.Children.Add(Ui.Box("Blocked", blocked));
            root.Children.Add(Ui.Box("Snapshot provenance", Ui.Grid(i.Provenance, maxHeight: 160).Col("Origin", "Origin").Col("Program", "Program").Col("Version", "ProgramVersion")
                .Col("Model", "ModelPath", width: 260).Col("Units", "PresentUnits").Col("Snapshot SHA-256", "SnapshotSha256", width: 200).Col("Captured (UTC)", "CapturedUtc", format: "yyyy-MM-dd HH:mm:ss").Col("Imported (UTC)", "ImportedUtc", format: "yyyy-MM-dd HH:mm:ss")));
            return Ui.Scroll(root);
        }

        private static TextBlock Bound(object source, string path)
        {
            var t = Ui.Text(""); t.SetBinding(TextBlock.TextProperty, new Binding(path) { Source = source, Mode = BindingMode.OneWay }); return t;
        }

        // ---------------------------------------------------------------- C
        public static UIElement Foundations(MainViewModel vm)
        {
            var f = vm.Foundations;
            var filter = Ui.Input(140, nameof(FoundationListViewModel.Filter), f);
            ((TextBox)filter).SetBinding(TextBox.TextProperty, new Binding(nameof(FoundationListViewModel.Filter)) { Source = f, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            var type = new ComboBox { Width = 70, ItemsSource = new object[] { "All", FoundationType.F01, FoundationType.F02 }, SelectedIndex = 0, Margin = new Thickness(0, 2, 6, 2) };
            type.SelectionChanged += (_, __) => f.TypeFilter = type.SelectedItem is FoundationType t ? t : (FoundationType?)null;
            var sort = new ComboBox { Width = 120, ItemsSource = Enum.GetValues(typeof(FoundationSort)), SelectedIndex = 0, Margin = new Thickness(0, 2, 6, 2) };
            sort.SelectionChanged += (_, __) => f.Sort = (FoundationSort)sort.SelectedItem;
            var missing = new CheckBox { Content = "Missing input only", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 10, 2) };
            missing.Checked += (_, __) => f.MissingOnly = true; missing.Unchecked += (_, __) => f.MissingOnly = false;

            var grid = Ui.Grid(f.Rows, readOnly: false).Check("Sel", nameof(FoundationRow.IsSelected)).Col("Ref", nameof(FoundationRow.Ref)).Col("Type", nameof(FoundationRow.Type))
                .Col("Support (mm)", nameof(FoundationRow.Support)).Col("X (m)", nameof(FoundationRow.X), format: "0.###").Col("Y (m)", nameof(FoundationRow.Y), format: "0.###")
                .Col("Rot (°)", nameof(FoundationRow.RotationDeg), format: "0.#").Col("Founding Z (m)", nameof(FoundationRow.FoundingLevelZ), format: "0.###")
                .Col("Combs", nameof(FoundationRow.Combinations)).Col("Max N (kN)", nameof(FoundationRow.MaxCompressionKN), format: "0.0").Col("G_k (kN)", nameof(FoundationRow.PermanentKN), format: "0.0")
                .Col("Thinner", nameof(FoundationRow.ThinnerFooting)).Col("Carried", nameof(FoundationRow.Carried), width: 220).Col("Design", nameof(FoundationRow.Design)).Badge("Status", nameof(FoundationRow.Status)).Col("Missing", nameof(FoundationRow.MissingCount))
                .Col("Missing inputs", nameof(FoundationRow.MissingText), width: 420);
            grid.MaxHeight = 420;

            var combos = Ui.Grid(null, readOnly: false, maxHeight: 220).Col("Combination", nameof(CombinationRecord.Id)).Col("Situation", nameof(CombinationRecord.Situation)).Combo("SLS type", nameof(CombinationRecord.SlsType), Enum.GetValues(typeof(Ksd.Engineering.Pipeline.SlsCombinationType)))
                .Col("γ_G", nameof(CombinationRecord.PermanentFactor), editable: true).Col("Fx", nameof(CombinationRecord.Fx), editable: true).Col("Fy", nameof(CombinationRecord.Fy), editable: true)
                .Col("Fz", nameof(CombinationRecord.Fz), editable: true).Col("Mx", nameof(CombinationRecord.Mx), editable: true).Col("My", nameof(CombinationRecord.My), editable: true)
                .Col("Mz", nameof(CombinationRecord.Mz), editable: true).Col("Confirmed by", nameof(CombinationRecord.ConfirmedBy), editable: true);
            combos.CellEditEnding += (_, __) => combos.Dispatcher.BeginInvoke(new Action(() => vm.Workspace.Edit(_ => { })));   // mark edit → stale detection, unsaved flag
            var current = Ui.Text("Select one foundation to edit its imported reactions (kN, kN·m; action on the footing at the founding plane).", 11, false, Ui.Muted);
            // permanent part of the support force (R1-T4): entered per support, with its source
            string? gkRef = null; var gkBox = Ui.Input(90); var gkSource = Ui.Input(420); var gkTitle = Ui.Text("Select one foundation.", 11, false, Ui.Muted);
            var splits = Ui.Grid(null, maxHeight: 180).Col("Combination", nameof(PermanentSplitRow.Combination)).Col("Situation", nameof(PermanentSplitRow.Situation))
                .Col("N (kN)", nameof(PermanentSplitRow.NCombKN), format: "0.0").Col("γ_G", nameof(PermanentSplitRow.GammaG), format: "0.###").Col("G_k (kN)", nameof(PermanentSplitRow.GkKN), format: "0.0")
                .Col("N_var (kN)", nameof(PermanentSplitRow.NVarKN), format: "0.0").Col("N_min (kN)", nameof(PermanentSplitRow.NMinKN), format: "0.0").Col("Finding", nameof(PermanentSplitRow.Finding), width: 520);
            void ShowGk(string reference)
            {
                gkRef = reference; var rec = vm.Workspace.Document.Get(reference); gkTitle.Text = $"{reference}: G_k at the support–footing joint (kN, characteristic, compression positive; without foundation, backfill and surcharge)";
                gkBox.Text = rec.ColumnPermanentKN?.ToString("R", System.Globalization.CultureInfo.CurrentCulture) ?? ""; gkSource.Text = rec.ColumnPermanentSource ?? ""; splits.ItemsSource = f.PermanentSplits(reference);
            }
            var gkPanel = Ui.Stack(gkTitle, Ui.Row(Ui.Text("G_k"), gkBox, Ui.Text("Source (required)"), gkSource,
                Ui.Button("Declare G_k", click: () =>
                {
                    if (gkRef == null) { MessageBox.Show("Select one foundation in the list first."); return; }
                    string? why = Ui.TryD(gkBox.Text, out var v) ? f.DeclarePermanentLoad(gkRef, v, gkSource.Text) : "G_k must be a number (kN, compression positive).";
                    if (why != null) MessageBox.Show(why, "G_k not stored"); else ShowGk(gkRef);
                }),
                Ui.Button("Clear G_k", click: () => { if (gkRef != null) { f.ClearPermanentLoad(gkRef); ShowGk(gkRef); } })), splits);
            // T2c: allow overhang/h > 2.0 for one footing, with name and reason
            string? thinRef = null; var thinBy = Ui.Input(180); var thinWhy = Ui.Input(420); var thinState = Ui.Text("Select one foundation.", 11, false, Ui.Muted);
            void ShowThin(string reference)
            {
                thinRef = reference; var t = vm.Workspace.Document.Get(reference).ThinnerFooting;
                thinBy.Text = t?.Engineer ?? ""; thinWhy.Text = t?.Reason ?? "";
                thinState.Text = t != null && t.IsComplete ? $"{reference}: ALLOWED by {t.Engineer} ({t.DeclaredUtc:yyyy-MM-dd})" : $"{reference}: off. Sizing prefers footings with overhang/h ≤ 2.0.";
            }
            var thinPanel = Ui.Stack(thinState,
                Ui.Text("When on, sizing may choose overhang/h > 2.0. The pressure-dependent checks of such a footing stay NOT VERIFIED (FEM required).", 11, false, Ui.Muted),
                Ui.Row(Ui.Text("Engineer (required)"), thinBy, Ui.Text("Reason (required)"), thinWhy,
                    Ui.Button("Allow thinner footing", click: () =>
                    {
                        if (thinRef == null) { MessageBox.Show("Select one foundation in the list first."); return; }
                        string? why = f.AllowThinnerFooting(thinRef, thinBy.Text, thinWhy.Text);
                        if (why != null) MessageBox.Show(why, "Declaration not stored"); else ShowThin(thinRef);
                    }),
                    Ui.Button("Turn off", click: () => { if (thinRef != null) { f.WithdrawThinnerFooting(thinRef); ShowThin(thinRef); } })));
            // R1-T3b: declarations carried over by a re-import ("carried; confirm"); not used until confirmed
            string? carRef = null; var carBy = Ui.Input(180); var carState = Ui.Text("Select one foundation.", 11, false, Ui.Muted);
            void ShowCarried(string reference)
            {
                carRef = reference; var c = vm.Workspace.Document.Get(reference).Carried;
                carState.Text = c == null || c.IsEmpty ? $"{reference}: nothing carried over." : $"{reference}: {Ksd.Presentation.CarryOver.Label}: {c.Describe()}. Not used until confirmed.";
            }
            var carPanel = Ui.Stack(carState,
                Ui.Row(Ui.Text("Engineer (required)"), carBy,
                    Ui.Button("Confirm carried", click: () =>
                    {
                        if (carRef == null) { MessageBox.Show("Select one foundation in the list first."); return; }
                        string? why = f.ConfirmCarried(carRef, carBy.Text);
                        if (why != null) MessageBox.Show(why, "Not confirmed"); else { ShowCarried(carRef); ShowGk(carRef); ShowThin(carRef); }
                    }),
                    Ui.Button("Discard carried", click: () => { if (carRef != null) { f.DiscardCarried(carRef); ShowCarried(carRef); } })));
            grid.SelectionChanged += (_, __) => { if (grid.SelectedItem is FoundationRow r) { combos.ItemsSource = r.Record.Combinations; current.Text = $"{r.Ref}: combinations"; ShowGk(r.Ref); ShowThin(r.Ref); ShowCarried(r.Ref); } };

            var lockH = Ui.Input(70); var lockL = Ui.Input(70); var lockB = Ui.Input(70); var x = Ui.Input(70); var y = Ui.Input(70); var rot = Ui.Input(60);
            void Bulk(TextBox box, Action<FoundationRecord, double?> set)
            {
                double? v = string.IsNullOrWhiteSpace(box.Text) ? (double?)null : Ui.TryD(box.Text, out var d) ? d : double.NaN;
                if (v.HasValue && double.IsNaN(v.Value)) { MessageBox.Show("Number expected."); return; }
                var n = f.BulkEdit(r => set(r, v));
                if (n == 0) MessageBox.Show("Select foundations first (Sel column, plan or Select all).");
            }
            var bulk = Ui.Stack(
                Ui.Row(Ui.Text("Locked L"), lockL, Ui.Button("Apply", click: () => Bulk(lockL, (r, v) => r.LockedLMm = v)),
                       Ui.Text("Locked B"), lockB, Ui.Button("Apply", click: () => Bulk(lockB, (r, v) => r.LockedBMm = v)),
                       Ui.Text("Locked h"), lockH, Ui.Button("Apply", click: () => Bulk(lockH, (r, v) => r.LockedThicknessMm = v)), Ui.Text("(mm; blank clears)", 11, false, Ui.Muted)),
                Ui.Row(Ui.Text("X"), x, Ui.Button("Apply", click: () => Bulk(x, (r, v) => r.X = v ?? r.X)), Ui.Text("Y"), y, Ui.Button("Apply", click: () => Bulk(y, (r, v) => r.Y = v ?? r.Y)),
                       Ui.Text("Rotation °"), rot, Ui.Button("Apply", click: () => Bulk(rot, (r, v) => r.RotationDeg = v ?? 0))),
                Ui.Row(Ui.Button("F02: no localized loading (justify)…", click: () => f.BulkEdit(r => { if (r.Type == FoundationType.F02) { r.WallLocalizedLoading = Ksd.Engineering.Pipeline.WallLocalizedLoading.NoneDeclared; r.WallLocalizedLoadingJustification = "Engineer declaration (UI bulk edit)"; } })),
                       Ui.Button("F02: localized loading present", click: () => f.BulkEdit(r => { if (r.Type == FoundationType.F02) r.WallLocalizedLoading = Ksd.Engineering.Pipeline.WallLocalizedLoading.Present; }))));

            return Ui.Scroll(Ui.Stack(
                Ui.Heading("Foundations"),
                Ui.Row(Ui.Text("Filter"), filter, Ui.Text("Type"), type, Ui.Text("Sort"), sort, missing,
                    Ui.Button("Select all", click: f.SelectAll), Ui.Button("Clear selection", click: f.ClearSelection),
                    Ui.Button("Add F01", click: () => f.AddManual(FoundationType.F01)), Ui.Button("Add F02", click: () => f.AddManual(FoundationType.F02)),
                    Ui.Button("Delete selected", click: () => { if (MessageBox.Show("Delete the selected foundations?", "Foundations", MessageBoxButton.YesNo) == MessageBoxResult.Yes) f.Delete(f.SelectedRefs); })),
                grid, Ui.Box("Bulk edit (selected foundations; designs become STALE)", bulk), Ui.Box("Permanent part of the support force G_k (used by RC09 and RC10)", gkPanel), Ui.Box("Allow thinner footing (outside analytical domain)", thinPanel), Ui.Box("Carried over by the last import (carried; confirm)", carPanel), current, combos));
        }

        // ---------------------------------------------------------------- D
        public static UIElement Settings(MainViewModel vm) => Ui.Scroll(Ui.Stack(
            Ui.Heading("Design settings"),
            Ui.Text("Approved defaults are pre-filled (plan 100 mm, thickness 50 mm, minimum 300 mm, cover 60 mm, grouping 10 %). Bar catalogue and spacings are preferences; code limits stay in the checks.", 11, false, Ui.Muted),
            Ui.Fields(vm.Settings.Basic),
            new Expander { Header = "Advanced engineering inputs", Content = Ui.Fields(vm.Settings.Advanced), Margin = new Thickness(0, 6, 0, 0) }));

        // ---------------------------------------------------------------- E
        public static UIElement Sizing(MainViewModel vm)
        {
            var z = vm.Sizing;
            var progress = new ProgressBar { Height = 14, Width = 360, Maximum = 1, Margin = new Thickness(0, 2, 8, 2) };
            progress.SetBinding(RangeBase.ValueProperty, new Binding(nameof(SizingViewModel.Progress)) { Source = z, Mode = BindingMode.OneWay });
            var grid = Ui.Grid(z.Rows).Col("Ref", nameof(SizingRow.Ref)).Badge("Status", nameof(SizingRow.Status)).Col("Source", nameof(SizingRow.Source))
                .Col("Candidate", nameof(SizingRow.Candidate)).Col("Max U (unrounded)", nameof(SizingRow.MaxUtilizationText)).Col("Governing check", nameof(SizingRow.GoverningCheck))
                .Col("Governing combination", nameof(SizingRow.GoverningCase)).Col("Optimality", nameof(SizingRow.Optimality)).Col("Evaluations / budget", nameof(SizingRow.Budget))
                .Col("Messages", nameof(SizingRow.Messages), width: 420);
            grid.MaxHeight = 460;
            var l = Ui.Input(70); var b = Ui.Input(70); var h = Ui.Input(60); var xd = Ui.Input(40); var xs = Ui.Input(50); var yd = Ui.Input(40); var ys = Ui.Input(50);
            var who = Ui.Text("(select a row)", 12, true);
            grid.SelectionChanged += (_, __) =>
            {
                if (!(grid.SelectedItem is SizingRow r)) return;
                who.Text = r.Ref;
                var d = vm.Workspace.Document.Get(r.Ref).Design;
                if (d != null && d.LMm > 0) { l.Text = Ui.F(d.LMm); b.Text = Ui.F(d.BMm); h.Text = Ui.F(d.ThicknessMm); xd.Text = Ui.F(d.BarsX.DiameterMm); xs.Text = Ui.F(d.BarsX.SpacingMm); yd.Text = Ui.F(d.BarsY.DiameterMm); ys.Text = Ui.F(d.BarsY.SpacingMm); }
                if (!vm.Workspace.Selection.Contains(r.Ref)) { vm.Workspace.Selection.Clear(); vm.Workspace.Selection.Add(r.Ref); }
            };
            void Manual()
            {
                if (who.Text.StartsWith("(", StringComparison.Ordinal)) return;
                var v = new[] { l, b, h, xd, xs, yd, ys }.Select(t => Ui.TryD(t.Text, out var d) ? d : double.NaN).ToArray();
                if (v.Any(double.IsNaN)) { MessageBox.Show("Enter all dimensions and bars as numbers (mm)."); return; }
                z.ApplyManual(who.Text, v[0], v[1], v[2], new BarSpec(v[3], v[4]), new BarSpec(v[5], v[6]));
            }
            var manual = Ui.Stack(Ui.Row(who, Ui.Text("L"), l, Ui.Text("B"), b, Ui.Text("h"), h, Ui.Text("Bottom X  Ø"), xd, Ui.Text("@"), xs, Ui.Text("Y  Ø"), yd, Ui.Text("@"), ys,
                    Ui.Button("Re-evaluate", click: Manual)), Ui.Bound(nameof(SizingViewModel.ManualMessage)));
            manual.DataContext = z;
            var top = Ui.Stack(
                Ui.Heading("Automatic sizing"),
                Ui.Row(Ui.Button("Design selected", z.RunSelectedCommand), Ui.Button("Design all", z.RunAllCommand), Ui.Button("Cancel", z.CancelCommand), progress, Ui.Bound(nameof(SizingViewModel.ProgressText))),
                Ui.Bound("RunAllCommand.LastError", 12, true, Brushes.DarkRed), Ui.Bound("RunSelectedCommand.LastError", 12, true, Brushes.DarkRed),
                Ui.Text("Every candidate is checked by the engine under all combinations. PRELIMINARY results are never shown as approved. Calculation runs in the background; the window stays responsive.", 11, false, Ui.Muted),
                grid, Ui.Box("Manual dimension / reinforcement override (re-evaluated by the engine; marked 'manual, not optimized')", manual));
            top.DataContext = z;
            return Ui.Scroll(top);
        }

        // ---------------------------------------------------------------- F
        public static UIElement Grouping(MainViewModel vm)
        {
            var g = vm.Grouping;
            var groups = Ui.Grid(g.Groups).Col("Group", nameof(GroupRow.Id)).Col("Members", nameof(GroupRow.Members), width: 220).Badge("Status", nameof(GroupRow.Status))
                .Col("Common design", nameof(GroupRow.Common)).Col("Δ concrete", nameof(GroupRow.ConcreteIncrease)).Col("Δ steel", nameof(GroupRow.SteelIncrease))
                .Col("Δ objective (≤ limit)", nameof(GroupRow.ObjectiveIncrease)).Col("Optimality", nameof(GroupRow.Optimality)).Col("Messages", nameof(GroupRow.Messages), width: 360);
            groups.MaxHeight = 300;
            groups.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(GroupingViewModel.Selected)) { Source = g, Mode = BindingMode.TwoWay });
            var members = Ui.Grid(g.Members, maxHeight: 220).Col("Member", nameof(MemberComparisonRow.Member)).Col("Individual design", nameof(MemberComparisonRow.Individual))
                .Col("Grouped design", nameof(MemberComparisonRow.Grouped)).Col("V indiv. (m³)", nameof(MemberComparisonRow.IndividualConcreteM3), format: "0.000")
                .Col("V grouped (m³)", nameof(MemberComparisonRow.GroupedConcreteM3), format: "0.000").Col("Steel indiv. (kg)", nameof(MemberComparisonRow.IndividualSteelKg), format: "0.0")
                .Col("Steel grouped (kg)", nameof(MemberComparisonRow.GroupedSteelKg), format: "0.0").Col("Grouped class", nameof(MemberComparisonRow.GroupedClass));
            var governing = Ui.Grid(g.Governing, maxHeight: 260).Col("Check", nameof(GoverningRow.CheckId)).Col("Governing member", nameof(GoverningRow.Member))
                .Col("Combination", nameof(GoverningRow.LoadCase)).Col("Location", nameof(GoverningRow.Location), width: 260).Col("Computed", nameof(GoverningRow.ComputedStatus))
                .Col("U (unrounded)", nameof(GoverningRow.Utilization));
            var a = Ui.Input(60); var b = Ui.Input(60); var sg = Ui.Input(60); var sm = Ui.Input(160);
            var stale = Ui.Text("", 12, true, Brushes.DarkOrange);
            void Refresh() { stale.Text = g.Stale ? "STALE: member inputs or grouping preferences changed since this recommendation. Re-run it." : ""; }
            g.PropertyChanged += (_, e) => Refresh(); Refresh();
            var root = Ui.Stack(
                Ui.Heading("Grouping"),
                Ui.Row(Ui.Button("Recommend groups", g.RecommendCommand), Ui.Bound("RecommendCommand.LastError", 12, true, Brushes.DarkRed)),
                stale, Ui.Bound(nameof(GroupingViewModel.Message), 12, true, Brushes.DarkRed),
                groups,
                Ui.Row(Ui.Text("Merge"), a, Ui.Text("+"), b, Ui.Button("Merge and re-optimize", click: () => g.Merge(a.Text.Trim(), b.Text.Trim())),
                       Ui.Text("   Split from"), sg, Ui.Text("members"), sm, Ui.Button("Split and re-optimize", click: () => g.Split(sg.Text.Trim(), sm.Text.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))),
                       Ui.Button("Apply selected group", click: () => { if (g.Selected != null) g.Apply(g.Selected.Id); })),
                Ui.Box("Individual vs grouped (selected group)", members),
                Ui.Box("Governing member and combination per check", governing),
                Ui.Box("Excluded from grouping", new ListBox { ItemsSource = g.Excluded, MaxHeight = 120 }),
                Ui.Box("Grouping history", Ui.Grid(g.History, maxHeight: 180).Col("UTC", "Utc").Col("Action", "Action").Col("Description", "Description", width: 520)));
            root.DataContext = g;
            return Ui.Scroll(root);
        }

        // ---------------------------------------------------------------- G
        public static UIElement Plan(MainViewModel vm)
        {
            var canvas = new PlanCanvas(vm.Plan) { MinHeight = 520 };
            var issues = Ui.Grid(vm.Plan.Issues, maxHeight: 220).Col("Issue", nameof(PlanIssueRow.Kind)).Col("Footings", nameof(PlanIssueRow.Footings)).Col("Message", nameof(PlanIssueRow.Message), width: 700);
            var dock = new DockPanel { Margin = new Thickness(12, 6, 12, 6) };
            var head = Ui.Stack(Ui.Heading("Plan coordination"),
                Ui.Text("Footing outlines (designed size; dashed = not designed), supports, rotation, dimensions and group labels. Red = overlap or clearance issue. Click to select (Ctrl adds); selection is shared with the foundation list. Conflicts are reported only: no automatic conversion to combined or strap footings.", 11, false, Ui.Muted));
            DockPanel.SetDock(head, Dock.Top); dock.Children.Add(head);
            DockPanel.SetDock(issues, Dock.Bottom); dock.Children.Add(issues);
            dock.Children.Add(new Border { BorderBrush = Ui.Rule, BorderThickness = new Thickness(1), Child = canvas });
            return dock;
        }

        // ---------------------------------------------------------------- H
        public static UIElement Results(MainViewModel vm)
        {
            var r = vm.Results;
            var refs = new ComboBox { Width = 140, ItemsSource = vm.Workspace.Document.Foundations.Select(f => f.Ref).ToList(), Margin = new Thickness(0, 2, 8, 2) };
            refs.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(ResultsViewModel.Reference)) { Source = r, Mode = BindingMode.TwoWay });
            var overall = new Border { Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 2, 0, 2) };
            var overallText = Ui.Text("", 13, true); overall.Child = overallText;
            var underlying = new ListBox { Foreground = Brushes.DarkRed, FontWeight = FontWeights.SemiBold, MaxHeight = 120, BorderThickness = new Thickness(0) };
            var reasons = new ListBox { MaxHeight = 160, BorderThickness = new Thickness(0) };
            void Refresh()
            {
                overall.Background = Ui.ForSeverity(r.Overall.Severity); overallText.Text = r.Overall.Label + " - " + r.Overall.Explanation;
                underlying.ItemsSource = r.UnderlyingFailures; reasons.ItemsSource = r.SummaryReasons;
            }
            r.PropertyChanged += (_, __) => Refresh(); Refresh();
            var checks = Ui.Grid(r.Checks).Col("Check", nameof(CheckRow.CheckId)).Badge("Status", nameof(CheckRow.Badge)).Col("Formal", nameof(CheckRow.Formal))
                .Col("Computed", nameof(CheckRow.Computed)).Col("U (unrounded)", nameof(CheckRow.UtilizationText)).Col("Governing combination", nameof(CheckRow.GoverningCase))
                .Col("Location", nameof(CheckRow.GoverningLocation), width: 200).Col("Reason", nameof(CheckRow.Reason), width: 320).Col("What to do", "Explanation.Action", width: 360);
            checks.MaxHeight = 360;
            checks.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(ResultsViewModel.SelectedCheck)) { Source = r, Mode = BindingMode.TwoWay });
            var details = Ui.Grid(r.Details, maxHeight: 220).Col("Combination", nameof(DetailRow.LoadCase)).Col("Location", nameof(DetailRow.Location), width: 220)
                .Col("Status", nameof(DetailRow.Status)).Col("U (unrounded)", nameof(DetailRow.Utilization)).Col("Governing", nameof(DetailRow.Governing)).Col("Reason", nameof(DetailRow.Reason), width: 400);
            details.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(ResultsViewModel.SelectedDetail)) { Source = r, Mode = BindingMode.TwoWay });
            var trace = Ui.Grid(r.Trace, maxHeight: 300).Col("Symbol", nameof(TraceRow.Symbol)).Col("Value", nameof(TraceRow.Value)).Col("Unit", nameof(TraceRow.Unit))
                .Col("Expression", nameof(TraceRow.Expression), width: 420).Col("Source", nameof(TraceRow.Source), width: 260);
            return Ui.Scroll(Ui.Stack(
                Ui.Heading("Engineering results"),
                Ui.Row(Ui.Text("Foundation"), refs, Ui.Button("Go to report preview", click: () => vm.CurrentPage = WorkflowPage.Report)),
                overall, underlying, reasons,
                Ui.Box("Governing check summary (formal status, computed status underneath, unrounded utilization)", checks),
                Ui.Box("All combinations / locations for the selected check", details),
                Ui.Box("Calculation trace (selected row)", trace)));
        }

        public static UIElement Report(MainViewModel vm)
        {
            var box = new TextBox { IsReadOnly = true, FontFamily = new FontFamily("Consolas"), FontSize = 12, TextWrapping = TextWrapping.NoWrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Text = vm.Results.ReportPreview(vm.Repository) };
            var dock = new DockPanel { Margin = new Thickness(12, 6, 12, 6) };
            var head = Ui.Stack(Ui.Heading("Report preview"),
                Ui.Row(Ui.Button("Refresh", click: () => box.Text = vm.Results.ReportPreview(vm.Repository)),
                    Ui.Button("Export calculation reports (DOCX, PDF)…", click: () => ExportReports(vm)),
                    Ui.Text("Reports are generated from the SAVED revisions only (stored traces, snapshots and profiles); save first.", 11, false, Ui.Muted)));
            DockPanel.SetDock(head, Dock.Top); dock.Children.Add(head); dock.Children.Add(box);
            return dock;
        }

        private static void ExportReports(MainViewModel vm)
        {
            if (vm.Repository == null || vm.Workspace.HasUnsavedChanges) { MessageBox.Show("Save the project first: reports are generated from saved revisions only.", "Reports"); return; }
            var dlg = new Microsoft.Win32.SaveFileDialog { Title = "Choose the report folder (file name is ignored)", FileName = "reports", Filter = "Folder|*." };
            if (dlg.ShowDialog() != true) return;
            var dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(dlg.FileName) ?? ".", "KSD-reports-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
            try
            {
                var files = Ksd.Reporting.Documents.ProjectReportSet.ExportAll(vm.Repository, dir, vm.Workspace.Profile.Hash);
                MessageBox.Show($"{files.Count} files written to {dir}.", "Reports");
            }
            catch (Exception ex) { MessageBox.Show("Report export failed: " + ex.Message, "Reports"); }
        }
    }

    /// <summary>Plan drawing: scales the presentation-layer primitives (global metres) to the control; y axis up.</summary>
    internal sealed class PlanCanvas : FrameworkElement
    {
        private readonly PlanViewModel _vm;
        private static readonly Typeface Face = new Typeface("Segoe UI");
        public PlanCanvas(PlanViewModel vm)
        {
            _vm = vm; ClipToBounds = true; Focusable = true; Cursor = Cursors.Hand;
            vm.Shapes.CollectionChanged += (_, __) => InvalidateVisual();
            SizeChanged += (_, __) => InvalidateVisual();
        }

        private double _scale, _ox, _oy;
        private void Fit()
        {
            double w = Math.Max(1, ActualWidth - 40), h = Math.Max(1, ActualHeight - 40);
            double dx = Math.Max(1e-6, _vm.MaxX - _vm.MinX), dy = Math.Max(1e-6, _vm.MaxY - _vm.MinY);
            _scale = Math.Min(w / dx, h / dy); _ox = 20 - _vm.MinX * _scale + (w - dx * _scale) / 2; _oy = 20 + _vm.MaxY * _scale + (h - dy * _scale) / 2;
        }
        private Point P(PlanPoint p) => new Point(_ox + p.X * _scale, _oy - p.Y * _scale);

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight));
            if (_vm.Shapes.Count == 0) { dc.DrawText(Txt("No foundations.", 13, Ui.Muted), new Point(20, 20)); return; }
            Fit();
            foreach (var s in _vm.Shapes)
            {
                var geo = new StreamGeometry();
                using (var g = geo.Open()) { g.BeginFigure(P(s.Points[0]), true, true); g.PolyLineTo(s.Points.Skip(1).Select(P).ToList(), true, false); }
                if (s.Kind == "footing")
                {
                    var stroke = new Pen(s.HasIssue ? Brushes.Red : s.Selected ? Ui.Accent : Ui.Ink, s.Selected ? 2.5 : 1.2);
                    if (!s.Designed) stroke.DashStyle = DashStyles.Dash;
                    dc.DrawGeometry(s.Designed ? Ui.ForSeverity(s.Severity) : Brushes.Transparent, stroke, geo);
                    var at = P(s.LabelAt); var t = Txt(s.Label, 10, Ui.Ink);
                    dc.DrawText(t, new Point(at.X - t.Width / 2, at.Y - t.Height / 2));
                }
                else dc.DrawGeometry(Brushes.DimGray, null, geo);
            }
            // scale bar (1 m)
            dc.DrawLine(new Pen(Ui.Ink, 1.5), new Point(20, ActualHeight - 14), new Point(20 + _scale, ActualHeight - 14));
            dc.DrawText(Txt("1 m", 10, Ui.Ink), new Point(24 + _scale, ActualHeight - 22));
        }

        private FormattedText Txt(string s, double size, Brush b) =>
#pragma warning disable CS0618
            new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, b) { TextAlignment = TextAlignment.Left };
#pragma warning restore CS0618

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (_scale <= 0) return;
            var p = e.GetPosition(this);
            var hit = _vm.HitTest((p.X - _ox) / _scale, (_oy - p.Y) / _scale);
            if (hit != null) _vm.Select(hit, (Keyboard.Modifiers & ModifierKeys.Control) != 0);
        }
    }
}
