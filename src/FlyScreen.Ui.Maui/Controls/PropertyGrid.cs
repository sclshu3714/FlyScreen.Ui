using System.ComponentModel;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Typography;
using Microsoft.Maui.Controls.Shapes;
using ShapePath = Microsoft.Maui.Controls.Shapes.Path;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>属性编辑器（对标 HandyControl PropertyGrid / PropertyGridBaseStyle）。</summary>
public sealed class PropertyGrid : Border
{
    private const string AlignLeft = "M0,8 L4,8 4,10 0,10 z M0,4 L8,4 8,6 0,6 z M0,0 L12,0 12,2 0,2 z";
    private const string AlignRight = "M8,8 L12,8 12,10 8,10 z M4,4 L12,4 12,6 4,6 z M0,0 L12,0 12,2 0,2 z";
    private const string AlignHCenter = "M4,8 L8,8 8,10 4,10 z M2,4 L10,4 10,6 2,6 z M0,0 L12,0 12,2 0,2 z";
    private const string AlignHStretch = "M0,8 L12,8 12,10 0,10 z M0,4 L12,4 12,6 0,6 z M0,0 L12,0 12,2 0,2 z";
    private const string AlignTop = "M8,0 L10,0 10,4 8,4 z M4,0 L6,0 6,8 4,8 z M0,0 L2,0 2,12 0,12 z";
    private const string AlignBottom = "M8,8 L10,8 10,12 8,12 z M4,4 L6,4 6,12 4,12 z M0,0 L2,0 2,12 0,12 z";
    private const string AlignVCenter = "M8,4 L10,4 10,8 8,8 z M4,2 L6,2 6,10 4,10 z M0,0 L2,0 2,12 0,12 z";
    private const string AlignVStretch = "M8,0 L10,0 10,12 8,12 z M4,0 L6,0 6,12 4,12 z M0,0 L2,0 2,12 0,12 z";

    private static readonly PathGeometryConverter PathConverter = new();

    private VerticalStackLayout? _rows;
    private TextBox? _searchBox;
    private Button? _clearSearchBtn;
    private View? _sortGroup;
    private Border? _catToggle;
    private Border? _alphaToggle;
    private Grid? _toolbar;
    private double _titleWidth = 120;
    private IReadOnlyList<PropertyEntry> _entries = Array.Empty<PropertyEntry>();
    private readonly List<PropertyDefinition> _definitions = [];
    private PropertyResolver _resolver = new();
    private INotifyPropertyChanged? _targetNpc;
    private bool _wired;

    public static readonly BindableProperty SelectedObjectProperty =
        BindableProperty.Create(nameof(SelectedObject), typeof(object), typeof(PropertyGrid), null,
            propertyChanged: OnSelectedObjectChanged);

    public static readonly BindableProperty ViewModeProperty =
        BindableProperty.Create(nameof(ViewMode), typeof(PropertyGridViewMode), typeof(PropertyGrid),
            PropertyGridViewMode.Categorized, propertyChanged: OnViewModeChanged);

    public static readonly BindableProperty SearchTextProperty =
        BindableProperty.Create(nameof(SearchText), typeof(string), typeof(PropertyGrid), string.Empty,
            propertyChanged: OnSearchTextChanged);

    public static readonly BindableProperty ShowToolbarProperty =
        BindableProperty.Create(nameof(ShowToolbar), typeof(bool), typeof(PropertyGrid), true,
            propertyChanged: (b, _, _) => ((PropertyGrid)b).ApplyChrome());

    public static readonly BindableProperty ShowSortButtonProperty =
        BindableProperty.Create(nameof(ShowSortButton), typeof(bool), typeof(PropertyGrid), true,
            propertyChanged: (b, _, _) => ((PropertyGrid)b).ApplyChrome());

    public static readonly BindableProperty MinTitleWidthProperty =
        BindableProperty.Create(nameof(MinTitleWidth), typeof(double), typeof(PropertyGrid), 120d,
            propertyChanged: (b, _, _) => ((PropertyGrid)b).RefreshTitleWidth());

    public static readonly BindableProperty MaxTitleWidthProperty =
        BindableProperty.Create(nameof(MaxTitleWidth), typeof(double), typeof(PropertyGrid), 200d,
            propertyChanged: (b, _, _) => ((PropertyGrid)b).RefreshTitleWidth());

    public event EventHandler? PropertyValueChanged;

    public PropertyGrid()
    {
        Padding = new Thickness(10);
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 4 };
        Loaded += (_, _) => EnsureChrome();
        SizeChanged += (_, _) => RefreshTitleWidth();
        FlyVisuals.TrackTheme(this, ApplyTheme);
    }

    public object? SelectedObject
    {
        get => GetValue(SelectedObjectProperty);
        set => SetValue(SelectedObjectProperty, value);
    }

    public PropertyGridViewMode ViewMode
    {
        get => (PropertyGridViewMode)GetValue(ViewModeProperty);
        set => SetValue(ViewModeProperty, value);
    }

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public bool ShowToolbar
    {
        get => (bool)GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    public bool ShowSortButton
    {
        get => (bool)GetValue(ShowSortButtonProperty);
        set => SetValue(ShowSortButtonProperty, value);
    }

    public double MinTitleWidth
    {
        get => (double)GetValue(MinTitleWidthProperty);
        set => SetValue(MinTitleWidthProperty, value);
    }

    public double MaxTitleWidth
    {
        get => (double)GetValue(MaxTitleWidthProperty);
        set => SetValue(MaxTitleWidthProperty, value);
    }

    public PropertyResolver PropertyResolver
    {
        get => _resolver;
        set
        {
            _resolver = value ?? new PropertyResolver();
            ReloadEntries();
            Rebuild();
        }
    }

    public void SetDefinitions(IEnumerable<PropertyDefinition> definitions)
    {
        _definitions.Clear();
        _definitions.AddRange(definitions);
        ReloadEntries();
        Rebuild();
    }

    public void ClearDefinitions()
    {
        _definitions.Clear();
        ReloadEntries();
        Rebuild();
    }

    private void ApplyTheme()
    {
        BackgroundColor = ThemeColors.Get("CardBackground", Colors.Transparent);
        Stroke = ThemeColors.Get("StrokeSecondary", Colors.Gray);
    }

    private static void OnViewModeChanged(BindableObject b, object o, object n)
    {
        var g = (PropertyGrid)b;
        g.SyncSortButtons();
        g.Rebuild();
    }

    private static void OnSearchTextChanged(BindableObject b, object o, object n)
    {
        var g = (PropertyGrid)b;
        g.UpdateClearButtonVisibility();
        g.Rebuild();
    }

    private static void OnSelectedObjectChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var grid = (PropertyGrid)bindable;
        if (grid._targetNpc is not null)
            grid._targetNpc.PropertyChanged -= grid.OnTargetPropertyChanged;
        grid._targetNpc = newValue as INotifyPropertyChanged;
        if (grid._targetNpc is not null)
            grid._targetNpc.PropertyChanged += grid.OnTargetPropertyChanged;
        grid.ReloadEntries();
        grid.Rebuild();
    }

    private void OnTargetPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        foreach (var entry in _entries)
        {
            if (e.PropertyName is null || e.PropertyName == entry.Name)
                entry.RefreshFromTarget();
        }
    }

    private void ReloadEntries()
    {
        foreach (var e in _entries)
            e.ValueChanged -= OnEntryValueChanged;
        _entries = PropertyGridReflector.CreateEntries(SelectedObject,
            _definitions.Count > 0 ? _definitions : null,
            _resolver);
        foreach (var e in _entries)
            e.ValueChanged += OnEntryValueChanged;
    }

    private void OnEntryValueChanged(object? sender, EventArgs e) => PropertyValueChanged?.Invoke(this, EventArgs.Empty);

    private void RefreshTitleWidth()
    {
        var w = Width > 1 ? Width : 0;
        var next = Math.Max(MinTitleWidth, Math.Min(MaxTitleWidth, w / 3));
        if (double.IsNaN(next) || next <= 0) next = MinTitleWidth;
        if (Math.Abs(next - _titleWidth) < 0.5) return;
        _titleWidth = next;
        Rebuild();
    }

    private void EnsureChrome()
    {
        if (_wired) return;
        _wired = true;

        var shell = new Grid { RowDefinitions = new RowDefinitionCollection { new(GridLength.Auto), new(GridLength.Star) } };

        _toolbar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new(GridLength.Auto),
                new(GridLength.Star)
            },
            Margin = new Thickness(0, 0, 0, 6)
        };

        _catToggle = CreateSortToggle(PropertyGridViewMode.Categorized, "按分类", Symbol.List);
        _alphaToggle = CreateSortToggle(PropertyGridViewMode.Alphabetical, "按名称", Symbol.Sort);
        var sortPanel = new HorizontalStackLayout { Spacing = 0 };
        sortPanel.Children.Add(_catToggle);
        sortPanel.Children.Add(_alphaToggle);

        var sortBorder = new Border
        {
            Margin = new Thickness(0, 0, 6, 0),
            StrokeThickness = 1,
            Stroke = ThemeColors.Get("StrokeSecondary", Colors.Gray),
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            Content = sortPanel,
            VerticalOptions = LayoutOptions.Center
        };
        _sortGroup = sortBorder;
        _toolbar.Add(sortBorder, 0, 0);

        _searchBox = new TextBox
        {
            PlaceholderText = "搜索属性",
            HeightRequest = 32,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0),
            Padding = new Thickness(10, 0, 56, 0)
        };
        _searchBox.TextChanged += (_, e) => SearchText = e.NewTextValue ?? string.Empty;

        _clearSearchBtn = new Button
        {
            Appearance = ControlAppearance.Transparent,
            WidthRequest = 28,
            HeightRequest = 28,
            Padding = 0,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 28, 0),
            Icon = new SymbolIcon(Symbol.Close) { IconSize = 12 },
            ShowContent = false,
            IsVisible = false
        };
        ToolTipProperties.SetText(_clearSearchBtn, "清除");
        _clearSearchBtn.Clicked += (_, _) =>
        {
            SearchText = string.Empty;
            if (_searchBox is not null) _searchBox.Text = string.Empty;
        };

        var searchHost = new Grid();
        searchHost.Add(_searchBox);
        searchHost.Add(_clearSearchBtn);
        searchHost.Add(new SymbolIcon(Symbol.Search)
        {
            IconSize = 14,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 10, 0),
            InputTransparent = true,
            Opacity = 0.55
        });
        _toolbar.Add(searchHost, 1, 0);
        shell.Add(_toolbar, 0, 0);

        var scroll = new ScrollView();
        _rows = new VerticalStackLayout { Spacing = 0 };
        scroll.Content = _rows;
        shell.Add(scroll, 0, 1);

        Content = shell;
        ApplyChrome();
        ApplyTheme();
        SyncSortButtons();
        UpdateClearButtonVisibility();
        Rebuild();
    }

    private Border CreateSortToggle(PropertyGridViewMode mode, string tip, Symbol symbol)
    {
        var btn = new Border
        {
            WidthRequest = 36,
            HeightRequest = 32,
            Padding = 0,
            StrokeThickness = 0,
            Content = new SymbolIcon(symbol)
            {
                IconSize = 16,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        ToolTipProperties.SetText(btn, tip);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => ViewMode = mode;
        btn.GestureRecognizers.Add(tap);
        return btn;
    }

    private void ApplyChrome()
    {
        if (_toolbar is not null)
            _toolbar.IsVisible = ShowToolbar;
        if (_sortGroup is not null)
            _sortGroup.IsVisible = ShowToolbar && ShowSortButton;
    }

    private void UpdateClearButtonVisibility()
    {
        if (_clearSearchBtn is null) return;
        _clearSearchBtn.IsVisible = !string.IsNullOrEmpty(SearchText);
    }

    private void SyncSortButtons()
    {
        if (_catToggle is null || _alphaToggle is null) return;
        ApplySortToggleChrome(_catToggle, ViewMode == PropertyGridViewMode.Categorized);
        ApplySortToggleChrome(_alphaToggle, ViewMode == PropertyGridViewMode.Alphabetical);
    }

    private void ApplySortToggleChrome(Border toggle, bool active)
    {
        toggle.BackgroundColor = active
            ? ThemeColors.Get("Accent", Colors.DodgerBlue)
            : ThemeColors.Get("CardBackground", Colors.Transparent);
        if (toggle.Content is SymbolIcon icon)
            icon.Foreground = active
                ? ThemeColors.Get("TextOnAccent", Colors.White)
                : ThemeColors.Get("TextPrimary", Colors.Black);
    }

    private void Rebuild()
    {
        EnsureChrome();
        SyncSortButtons();
        ApplyChrome();
        UpdateClearButtonVisibility();
        if (_rows is null) return;
        _rows.Children.Clear();
        if (_searchBox is not null && _searchBox.Text != SearchText)
            _searchBox.Text = SearchText;

        var filter = SearchText?.Trim() ?? string.Empty;
        var visible = _entries
            .Where(e => string.IsNullOrEmpty(filter) ||
                        e.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                        e.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                        e.Category.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                        (e.Description?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

        if (ViewMode == PropertyGridViewMode.Alphabetical)
        {
            foreach (var entry in visible.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
                _rows.Children.Add(CreateRow(entry));
            return;
        }

        foreach (var group in visible.GroupBy(e => e.Category).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
            _rows.Children.Add(CreateCategoryGroup(group.Key,
                group.OrderBy(e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase)));
    }

    private View CreateCategoryGroup(string title, IEnumerable<PropertyEntry> entries)
    {
        var body = new VerticalStackLayout { Spacing = 0, Margin = new Thickness(10, 6, 6, 0) };
        foreach (var entry in entries)
            body.Children.Add(CreateRow(entry));

        var stroke = ThemeColors.Get("StrokeSecondary", Colors.Gray);
        var content = new Border
        {
            StrokeThickness = 1,
            Padding = new Thickness(0, 0, 0, 6),
            Content = body,
            Stroke = stroke,
            BackgroundColor = ThemeColors.Get("CardBackground", Colors.Transparent),
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(0, 0, 4, 4) }
        };
        // 仅底与侧描边对标 HC BorderThickness 1,0,1,1
        content.Stroke = stroke;

        var chevron = new SymbolIcon(Symbol.ChevronDown)
        {
            IconSize = 12,
            Margin = new Thickness(8, 0, 10, 0),
            VerticalOptions = LayoutOptions.Center,
            Opacity = 0.75
        };
        var titleLabel = new TextBlock
        {
            Text = title,
            FontTypography = FontTypography.Body,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(10, 0, 0, 0)
        };
        var headerInner = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            ]
        };
        headerInner.Add(titleLabel, 0, 0);
        headerInner.Add(chevron, 1, 0);

        var headerBorder = new Border
        {
            StrokeThickness = 1,
            HeightRequest = 36,
            Padding = 0,
            Content = headerInner,
            Stroke = stroke,
            BackgroundColor = ThemeColors.Get("Layer", ThemeColors.Get("ControlFill", Colors.Transparent)),
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(4, 4, 0, 0) }
        };

        var root = new VerticalStackLayout { Spacing = 0, Margin = new Thickness(0, 0, 0, 6) };
        root.Add(headerBorder);
        root.Add(content);

        var expanded = true;
        headerBorder.StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(4, 4, 0, 0) };

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            expanded = !expanded;
            content.IsVisible = expanded;
            chevron.Symbol = expanded ? Symbol.ChevronDown : Symbol.ChevronRight;
            headerBorder.StrokeShape = new RoundRectangle
            {
                CornerRadius = expanded ? new CornerRadius(4, 4, 0, 0) : new CornerRadius(4)
            };
        };
        headerBorder.GestureRecognizers.Add(tap);
        return root;
    }

    private View CreateRow(PropertyEntry entry)
    {
        var grid = new Grid
        {
            Margin = new Thickness(0, 0, 0, 6),
            MinimumHeightRequest = 32,
            ColumnDefinitions =
            [
                new ColumnDefinition { Width = new GridLength(_titleWidth) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            ]
        };
        var label = new TextBlock
        {
            Text = entry.DisplayName,
            FontTypography = FontTypography.Body,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 10, 0),
            LineBreakMode = LineBreakMode.TailTruncation
        };
        ToolTipProperties.SetText(label, string.IsNullOrWhiteSpace(entry.Description)
            ? $"{entry.PropertyTypeName}  {entry.Name}"
            : $"{entry.Description}\n{entry.PropertyTypeName}  {entry.Name}");
        grid.Add(label, 0, 0);

        var editor = CreateEditor(entry);
        editor.VerticalOptions = LayoutOptions.Center;
        // 默认靠左；文本/数值/枚举/日期铺满值列
        editor.HorizontalOptions = IsFillEditor(entry) ? LayoutOptions.Fill : LayoutOptions.Start;
        grid.Add(editor, 1, 0);
        return grid;
    }

    private static bool IsFillEditor(PropertyEntry entry) =>
        entry.EditorKind is PropertyEditorKind.String or PropertyEditorKind.Number
            or PropertyEditorKind.Enum or PropertyEditorKind.DateTime or PropertyEditorKind.Time
            || (entry.EditorKind is PropertyEditorKind.Auto or PropertyEditorKind.ReadOnly
                && entry.PropertyType == typeof(object));

    private View CreateEditor(PropertyEntry entry)
    {
        var kind = entry.EditorKind;
        if (!entry.IsReadOnly &&
            entry.PropertyType == typeof(object) &&
            kind is PropertyEditorKind.Auto or PropertyEditorKind.ReadOnly)
            kind = PropertyEditorKind.String;

        if (entry.IsReadOnly || kind == PropertyEditorKind.ReadOnly)
        {
            return new TextBlock
            {
                Text = entry.Value?.ToString() ?? string.Empty,
                FontTypography = FontTypography.Body,
                VerticalOptions = LayoutOptions.Center,
                Opacity = 0.85
            };
        }

        return kind switch
        {
            PropertyEditorKind.Boolean => CreateBoolEditor(entry),
            PropertyEditorKind.Number => CreateNumberEditor(entry),
            PropertyEditorKind.Enum => CreateEnumEditor(entry),
            PropertyEditorKind.Alignment => CreateAlignmentEditor(entry),
            PropertyEditorKind.Image => CreateImageEditor(entry),
            PropertyEditorKind.DateTime => CreateDateTimeEditor(entry),
            PropertyEditorKind.Time => CreateTimeEditor(entry),
            _ => CreateStringEditor(entry)
        };
    }

    private static View CreateStringEditor(PropertyEntry entry)
    {
        var box = new TextBox
        {
            Text = entry.Value?.ToString() ?? string.Empty,
            HeightRequest = 32,
            IsEnabled = !entry.IsReadOnly
        };
        box.TextChanged += (_, e) => entry.Value = e.NewTextValue;
        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PropertyEntry.Value)) return;
            var t = entry.Value?.ToString() ?? string.Empty;
            if (box.Text != t) box.Text = t;
        };
        return box;
    }

    private static View CreateBoolEditor(PropertyEntry entry)
    {
        var toggle = new ToggleSwitch
        {
            IsChecked = entry.Value is true,
            HorizontalOptions = LayoutOptions.Start,
            IsEnabled = !entry.IsReadOnly
        };
        toggle.Toggled += (_, e) => entry.Value = e.Value;
        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PropertyEntry.Value))
                toggle.IsChecked = entry.Value is true;
        };
        return toggle;
    }

    private static View CreateNumberEditor(PropertyEntry entry)
    {
        static double? ToNullableDouble(object? v)
        {
            if (v is null) return null;
            try { return Convert.ToDouble(v); }
            catch { return null; }
        }

        var nullable = Nullable.GetUnderlyingType(entry.PropertyType) is not null;
        var box = new NumberBox
        {
            Value = ToNullableDouble(entry.Value) ?? (nullable ? null : 0),
            SpinButtonVisible = true,
            HeightRequest = 32,
            Minimum = nullable ? null : entry.NumberMinimum,
            Maximum = nullable ? null : entry.NumberMaximum,
            AllowEmpty = nullable,
            IsEnabled = !entry.IsReadOnly
        };
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } d)
                entry.Value = PropertyEntry.ConvertTo(d, entry.PropertyType);
            else if (nullable)
                entry.Value = null;
        };
        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PropertyEntry.Value)) return;
            var d = ToNullableDouble(entry.Value);
            if (!Equals(box.Value, d)) box.Value = d;
        };
        return box;
    }

    private static View CreateEnumEditor(PropertyEntry entry)
    {
        var values = Enum.GetValues(entry.PropertyType);
        var combo = new ComboBox
        {
            ItemsSource = values,
            SelectedItem = entry.Value,
            HeightRequest = 32,
            HorizontalOptions = LayoutOptions.Fill,
            IsEnabled = !entry.IsReadOnly
        };
        combo.SelectedIndexChanged += (_, _) =>
        {
            if (combo.SelectedItem is not null)
                entry.Value = combo.SelectedItem;
        };
        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PropertyEntry.Value) && !Equals(combo.SelectedItem, entry.Value))
                combo.SelectedItem = entry.Value;
        };
        return combo;
    }

    private View CreateAlignmentEditor(PropertyEntry entry)
    {
        var values = Enum.GetValues(entry.PropertyType).Cast<object>().ToList();
        var row = new HorizontalStackLayout
        {
            Spacing = 0,
            HorizontalOptions = LayoutOptions.Start,
            IsEnabled = !entry.IsReadOnly
        };

        var toggles = new List<(Border Shell, ShapePath Icon, object Value)>();

        void ApplySelectedTo(Border shell, ShapePath icon, bool selected)
        {
            shell.BackgroundColor = selected
                ? ThemeColors.Get("Accent", Colors.DodgerBlue)
                : ThemeColors.Get("CardBackground", Colors.Transparent);
            shell.Stroke = selected
                ? ThemeColors.Get("Accent", Colors.DodgerBlue)
                : ThemeColors.Get("StrokeSecondary", Colors.Gray);
            icon.Fill = selected
                ? ThemeColors.Get("TextOnAccent", Colors.White)
                : ThemeColors.Get("TextPrimary", Colors.Black);
        }

        for (var i = 0; i < values.Count; i++)
        {
            var v = values[i];
            var isHorizontal = entry.PropertyType.Name == "HorizontalAlignment";
            var pathData = ResolveAlignPathData(entry.PropertyType, v);
            var icon = new ShapePath
            {
                WidthRequest = isHorizontal ? 12 : 10,
                HeightRequest = isHorizontal ? 10 : 12,
                Data = ParsePath(pathData),
                Fill = ThemeColors.Get("TextPrimary", Colors.Black),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Aspect = Stretch.Uniform,
                InputTransparent = true
            };

            var radius = values.Count == 1 ? 4
                : i == 0 ? new CornerRadius(4, 0, 0, 4)
                : i == values.Count - 1 ? new CornerRadius(0, 4, 4, 0)
                : new CornerRadius(0);

            var shell = new Border
            {
                MinimumWidthRequest = 40,
                MinimumHeightRequest = 32,
                StrokeThickness = 1,
                Stroke = ThemeColors.Get("StrokeSecondary", Colors.Gray),
                BackgroundColor = ThemeColors.Get("CardBackground", Colors.Transparent),
                StrokeShape = new RoundRectangle { CornerRadius = radius },
                Margin = i == 0 ? new Thickness(0) : new Thickness(-1, 0, 0, 0),
                Padding = new Thickness(10, 0, 10, 0),
                Content = icon
            };

            ApplySelectedTo(shell, icon, Equals(v, entry.Value));
            var tap = new TapGestureRecognizer();
            var captured = v;
            tap.Tapped += (_, _) =>
            {
                entry.Value = captured;
                foreach (var t in toggles)
                    ApplySelectedTo(t.Shell, t.Icon, Equals(t.Value, captured));
            };
            shell.GestureRecognizers.Add(tap);
            toggles.Add((shell, icon, v));
            row.Children.Add(shell);
        }

        if (toggles.Count > 0 && toggles.All(t => !Equals(t.Value, entry.Value)))
            ApplySelectedTo(toggles[0].Shell, toggles[0].Icon, true);

        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PropertyEntry.Value)) return;
            foreach (var t in toggles)
                ApplySelectedTo(t.Shell, t.Icon, Equals(t.Value, entry.Value));
        };

        return row;
    }

    private View CreateImageEditor(PropertyEntry entry)
    {
        var accent = ThemeColors.Get("Accent", Colors.DodgerBlue);
        var dash = new Border
        {
            WidthRequest = 50,
            HeightRequest = 50,
            Stroke = accent,
            StrokeThickness = 1,
            StrokeDashArray = new double[] { 2, 2 },
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            BackgroundColor = Colors.Transparent
        };

        var preview = new Border
        {
            WidthRequest = 50,
            HeightRequest = 50,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            StrokeThickness = 0,
            BackgroundColor = ThemeColors.Get("ControlFill", Colors.Transparent),
            HorizontalOptions = LayoutOptions.Start,
            Content = new SymbolIcon(Symbol.Add)
            {
                IconSize = 18,
                Foreground = accent,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var host = new Grid { WidthRequest = 50, HeightRequest = 50, HorizontalOptions = LayoutOptions.Start };
        host.Add(dash);
        host.Add(preview);

        void ApplyPreview(object? value)
        {
            if (value is ImageSource src)
            {
                dash.IsVisible = false;
                preview.Content = new Image { Source = src, Aspect = Aspect.AspectFill };
                return;
            }

            if (value is string path && !string.IsNullOrWhiteSpace(path))
            {
                try
                {
                    dash.IsVisible = false;
                    preview.Content = new Image { Source = ImageSource.FromFile(path), Aspect = Aspect.AspectFill };
                    ToolTipProperties.SetText(preview, path);
                    return;
                }
                catch
                {
                    /* plus */
                }
            }

            dash.IsVisible = true;
            preview.Content = new SymbolIcon(Symbol.Add)
            {
                IconSize = 18,
                Foreground = accent,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }

        ApplyPreview(entry.Value);

        if (!entry.IsReadOnly)
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                try
                {
                    var result = await FilePicker.Default.PickAsync(new PickOptions
                    {
                        PickerTitle = "选择图像",
                        FileTypes = FilePickerFileType.Images
                    });
                    if (result is null) return;
                    entry.Value = ImageSource.FromFile(result.FullPath);
                    ApplyPreview(entry.Value);
                }
                catch
                {
                    // 宿主未配置 FilePicker 时忽略
                }
            };
            host.GestureRecognizers.Add(tap);
        }

        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PropertyEntry.Value))
                ApplyPreview(entry.Value);
        };
        return host;
    }

    private static View CreateDateTimeEditor(PropertyEntry entry)
    {
        DateTime? current = entry.Value switch
        {
            DateTime dt => dt,
            DateTimeOffset dto => dto.DateTime,
            _ => null
        };

        var picker = new CalendarDatePicker
        {
            SelectedDate = current?.Date,
            HeightRequest = 32,
            HorizontalOptions = LayoutOptions.Fill,
            IsEnabled = !entry.IsReadOnly
        };

        picker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(CalendarDatePicker.SelectedDate)) return;
            if (picker.SelectedDate is not { } d) return;
            var time = current?.TimeOfDay ?? TimeSpan.Zero;
            entry.Value = PropertyEntry.ConvertTo(d.Date + time, entry.PropertyType);
            current = d.Date + time;
        };

        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PropertyEntry.Value)) return;
            DateTime? next = entry.Value switch
            {
                DateTime dt => dt,
                DateTimeOffset dto => dto.DateTime,
                _ => null
            };
            current = next;
            if (picker.SelectedDate != next?.Date)
                picker.SelectedDate = next?.Date;
        };
        return picker;
    }

    private static View CreateTimeEditor(PropertyEntry entry)
    {
        TimeSpan? current = entry.Value switch
        {
            TimeSpan ts => ts,
            DateTime dt => dt.TimeOfDay,
            _ => null
        };

        var picker = new TimePicker
        {
            SelectedTime = current,
            HeightRequest = 32,
            HorizontalOptions = LayoutOptions.Fill,
            IsEnabled = !entry.IsReadOnly
        };

        picker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(TimePicker.SelectedTime)) return;
            if (picker.SelectedTime is { } t)
                entry.Value = PropertyEntry.ConvertTo(t, entry.PropertyType);
        };

        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PropertyEntry.Value)) return;
            TimeSpan? next = entry.Value switch
            {
                TimeSpan ts => ts,
                DateTime dt => dt.TimeOfDay,
                _ => null
            };
            if (picker.SelectedTime != next)
                picker.SelectedTime = next;
        };
        return picker;
    }

    private static Geometry? ParsePath(string? data) =>
        string.IsNullOrWhiteSpace(data) ? null : (Geometry?)PathConverter.ConvertFromInvariantString(data);

    private static string? ResolveAlignPathData(Type enumType, object value)
    {
        var name = Enum.GetName(enumType, value);
        return enumType.Name switch
        {
            "HorizontalAlignment" => name switch
            {
                "Left" => AlignLeft,
                "Right" => AlignRight,
                "Center" => AlignHCenter,
                "Stretch" => AlignHStretch,
                _ => null
            },
            "VerticalAlignment" => name switch
            {
                "Top" => AlignTop,
                "Bottom" => AlignBottom,
                "Center" => AlignVCenter,
                "Stretch" => AlignVStretch,
                _ => null
            },
            _ => null
        };
    }
}