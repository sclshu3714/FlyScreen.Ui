using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Typography;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace FlyScreen.Ui.Avalonia.Controls;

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

    private StackPanel? _rows;
    private TextBox? _searchBox;
    private Button? _clearSearchBtn;
    private Control? _sortGroup;
    private Border? _catToggle;
    private Border? _alphaToggle;
    private Grid? _toolbar;
    private double _titleWidth = 120;
    private IReadOnlyList<PropertyEntry> _entries = Array.Empty<PropertyEntry>();
    private readonly List<PropertyDefinition> _definitions = [];
    private PropertyResolver _resolver = new();
    private INotifyPropertyChanged? _targetNpc;
    private bool _wired;

    public static readonly StyledProperty<object?> SelectedObjectProperty =
        AvaloniaProperty.Register<PropertyGrid, object?>(nameof(SelectedObject), null);

    public static readonly StyledProperty<PropertyGridViewMode> ViewModeProperty =
        AvaloniaProperty.Register<PropertyGrid, PropertyGridViewMode>(nameof(ViewMode), PropertyGridViewMode.Categorized);

    public static readonly StyledProperty<string> SearchTextProperty =
        AvaloniaProperty.Register<PropertyGrid, string>(nameof(SearchText), string.Empty);

    public static readonly StyledProperty<bool> ShowToolbarProperty =
        AvaloniaProperty.Register<PropertyGrid, bool>(nameof(ShowToolbar), true);

    public static readonly StyledProperty<bool> ShowSortButtonProperty =
        AvaloniaProperty.Register<PropertyGrid, bool>(nameof(ShowSortButton), true);

    public static readonly StyledProperty<double> MinTitleWidthProperty =
        AvaloniaProperty.Register<PropertyGrid, double>(nameof(MinTitleWidth), 120);

    public static readonly StyledProperty<double> MaxTitleWidthProperty =
        AvaloniaProperty.Register<PropertyGrid, double>(nameof(MaxTitleWidth), 200);

    public event EventHandler? PropertyValueChanged;

    static PropertyGrid()
    {
        SelectedObjectProperty.Changed.AddClassHandler<PropertyGrid>((g, e) => g.OnSelectedObjectChanged(e.OldValue, e.NewValue));
        ViewModeProperty.Changed.AddClassHandler<PropertyGrid>((g, _) => { g.SyncSortButtons(); g.Rebuild(); });
        SearchTextProperty.Changed.AddClassHandler<PropertyGrid>((g, _) => { g.UpdateClearButtonVisibility(); g.Rebuild(); });
        ShowToolbarProperty.Changed.AddClassHandler<PropertyGrid>((g, _) => g.ApplyChrome());
        ShowSortButtonProperty.Changed.AddClassHandler<PropertyGrid>((g, _) => g.ApplyChrome());
        MinTitleWidthProperty.Changed.AddClassHandler<PropertyGrid>((g, _) => g.RefreshTitleWidth());
        MaxTitleWidthProperty.Changed.AddClassHandler<PropertyGrid>((g, _) => g.RefreshTitleWidth());
    }

    public PropertyGrid()
    {
        Padding = new Thickness(10);
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(4);
        Background = Brushes.Transparent;
        AttachedToVisualTree += (_, _) => EnsureChrome();
        SizeChanged += (_, _) => RefreshTitleWidth();
        FlyTheme.Track(this, ApplyTheme);
    }

    public object? SelectedObject
    {
        get => GetValue(SelectedObjectProperty);
        set => SetValue(SelectedObjectProperty, value);
    }

    public PropertyGridViewMode ViewMode
    {
        get => GetValue(ViewModeProperty);
        set => SetValue(ViewModeProperty, value);
    }

    public string SearchText
    {
        get => GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public bool ShowToolbar
    {
        get => GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    public bool ShowSortButton
    {
        get => GetValue(ShowSortButtonProperty);
        set => SetValue(ShowSortButtonProperty, value);
    }

    public double MinTitleWidth
    {
        get => GetValue(MinTitleWidthProperty);
        set => SetValue(MinTitleWidthProperty, value);
    }

    public double MaxTitleWidth
    {
        get => GetValue(MaxTitleWidthProperty);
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
        Background = Resource("CardBackgroundBrush", Brushes.Transparent);
        BorderBrush = Resource("StrokeSecondaryBrush", Brushes.Gray);
    }

    private void OnSelectedObjectChanged(object? oldValue, object? newValue)
    {
        if (_targetNpc is not null)
            _targetNpc.PropertyChanged -= OnTargetPropertyChanged;
        _targetNpc = newValue as INotifyPropertyChanged;
        if (_targetNpc is not null)
            _targetNpc.PropertyChanged += OnTargetPropertyChanged;
        ReloadEntries();
        Rebuild();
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
        var w = Bounds.Width > 1 ? Bounds.Width : 0;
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

        var shell = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };

        _toolbar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            Margin = new Thickness(0, 0, 0, 6)
        };

        _catToggle = CreateSortToggle(PropertyGridViewMode.Categorized, "按分类", Symbol.List);
        _alphaToggle = CreateSortToggle(PropertyGridViewMode.Alphabetical, "按名称", Symbol.Sort);
        var sortPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0 };
        sortPanel.Children.Add(_catToggle);
        sortPanel.Children.Add(_alphaToggle);

        var sortBorder = new Border
        {
            Margin = new Thickness(0, 0, 6, 0),
            BorderBrush = Resource("StrokeSecondaryBrush", Brushes.Gray),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = sortPanel,
            VerticalAlignment = VerticalAlignment.Center
        };
        _sortGroup = sortBorder;
        Grid.SetColumn(sortBorder, 0);
        _toolbar.Children.Add(sortBorder);

        _searchBox = new TextBox
        {
            Watermark = "搜索属性",
            Height = 32,
            Padding = new Thickness(10, 0, 56, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        _searchBox.TextChanged += (_, _) => SearchText = _searchBox.Text ?? string.Empty;

        _clearSearchBtn = new Button
        {
            Appearance = ControlAppearance.Transparent,
            Width = 28,
            Height = 28,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 28, 0),
            Icon = new SymbolIcon { Symbol = Symbol.Close, IconSize = 12 },
            ShowContent = false,
            IsVisible = false
        };
        ToolTip.SetTip(_clearSearchBtn, "清除");
        _clearSearchBtn.Click += (_, _) =>
        {
            SearchText = string.Empty;
            if (_searchBox is not null) _searchBox.Text = string.Empty;
        };

        var searchHost = new Grid();
        searchHost.Children.Add(_searchBox);
        searchHost.Children.Add(_clearSearchBtn);
        searchHost.Children.Add(new SymbolIcon
        {
            Symbol = Symbol.Search,
            IconSize = 14,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            IsHitTestVisible = false,
            Opacity = 0.55
        });
        Grid.SetColumn(searchHost, 1);
        _toolbar.Children.Add(searchHost);
        Grid.SetRow(_toolbar, 0);
        shell.Children.Add(_toolbar);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _rows = new StackPanel();
        scroll.Content = _rows;
        Grid.SetRow(scroll, 1);
        shell.Children.Add(scroll);

        Child = shell;
        ApplyChrome();
        ApplyTheme();
        SyncSortButtons();
        UpdateClearButtonVisibility();
        Rebuild();
    }

    private Border CreateSortToggle(PropertyGridViewMode mode, string tip, Symbol symbol)
    {
        var icon = new SymbolIcon { Symbol = symbol, IconSize = 16 };
        var toggle = new Border
        {
            Width = 36,
            Height = 32,
            Background = Brushes.Transparent,
            Child = icon
        };
        ToolTip.SetTip(toggle, tip);
        toggle.PointerPressed += (_, _) => ViewMode = mode;
        return toggle;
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
        toggle.Background = active
            ? Resource("AccentBrush", Brushes.DodgerBlue)
            : Resource("CardBackgroundBrush", Brushes.Transparent);
        if (toggle.Child is SymbolIcon icon)
            icon.Foreground = active
                ? Resource("TextOnAccentBrush", Brushes.White)
                : Resource("TextPrimaryBrush", Brushes.Black);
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

    private Control CreateCategoryGroup(string title, IEnumerable<PropertyEntry> entries)
    {
        var body = new StackPanel { Margin = new Thickness(10, 6, 6, 0) };
        foreach (var entry in entries)
            body.Children.Add(CreateRow(entry));

        var stroke = Resource("StrokeSecondaryBrush", Brushes.Gray);
        var content = new Border
        {
            BorderBrush = stroke,
            BorderThickness = new Thickness(1, 0, 1, 1),
            Background = Resource("CardBackgroundBrush", Brushes.Transparent),
            CornerRadius = new CornerRadius(0, 0, 4, 4),
            Child = body,
            Padding = new Thickness(0, 0, 0, 6)
        };

        var chevron = new SymbolIcon
        {
            Symbol = Symbol.ChevronDown,
            IconSize = 12,
            Margin = new Thickness(8, 0, 10, 0),
            Opacity = 0.75
        };
        var headerInner = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(chevron, Dock.Right);
        headerInner.Children.Add(chevron);
        headerInner.Children.Add(new TextBlock
        {
            Text = title,
            FontTypography = FontTypography.Body,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0)
        });

        var header = new Border
        {
            Height = 36,
            BorderBrush = stroke,
            BorderThickness = new Thickness(1, 1, 1, 0),
            Background = Resource("LayerBrush", Resource("ControlFillBrush", Brushes.Transparent)),
            CornerRadius = new CornerRadius(4, 4, 0, 0),
            Child = headerInner,
            Cursor = new global::Avalonia.Input.Cursor(global::Avalonia.Input.StandardCursorType.Hand)
        };

        var root = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
        root.Children.Add(header);
        root.Children.Add(content);

        var expanded = true;
        header.PointerPressed += (_, _) =>
        {
            expanded = !expanded;
            content.IsVisible = expanded;
            chevron.Symbol = expanded ? Symbol.ChevronDown : Symbol.ChevronRight;
            header.CornerRadius = expanded ? new CornerRadius(4, 4, 0, 0) : new CornerRadius(4);
            header.BorderThickness = expanded ? new Thickness(1, 1, 1, 0) : new Thickness(1);
        };
        return root;
    }

    private Control CreateRow(PropertyEntry entry)
    {
        var grid = new Grid
        {
            Margin = new Thickness(0, 0, 0, 6),
            MinHeight = 32,
            ColumnDefinitions = new ColumnDefinitions($"{_titleWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)},*")
        };

        var label = new TextBlock
        {
            Text = entry.DisplayName,
            FontTypography = FontTypography.Body,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        ToolTip.SetTip(label, string.IsNullOrWhiteSpace(entry.Description)
            ? $"{entry.PropertyTypeName}  {entry.Name}"
            : $"{entry.Description}\n{entry.PropertyTypeName}  {entry.Name}");
        Grid.SetColumn(label, 0);
        grid.Children.Add(label);

        var editor = CreateEditor(entry);
        editor.VerticalAlignment = VerticalAlignment.Center;
        editor.MinWidth = 0;
        // 默认靠左；文本/数值/枚举/日期铺满值列
        editor.HorizontalAlignment = IsFillEditor(entry)
            ? HorizontalAlignment.Stretch
            : HorizontalAlignment.Left;
        Grid.SetColumn(editor, 1);
        grid.Children.Add(editor);
        return grid;
    }

    private static bool IsFillEditor(PropertyEntry entry) =>
        entry.EditorKind is PropertyEditorKind.String or PropertyEditorKind.Number
            or PropertyEditorKind.Enum or PropertyEditorKind.DateTime or PropertyEditorKind.Time
            || (entry.EditorKind is PropertyEditorKind.Auto or PropertyEditorKind.ReadOnly
                && entry.PropertyType == typeof(object));

    private Control CreateEditor(PropertyEntry entry)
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
                VerticalAlignment = VerticalAlignment.Center,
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

    private static Control CreateStringEditor(PropertyEntry entry)
    {
        var box = new TextBox
        {
            Text = entry.Value?.ToString() ?? string.Empty,
            Height = 32,
            IsEnabled = !entry.IsReadOnly
        };
        // 复合/视觉对象（如按钮内部图标+文本组合）不是可标量化的数据，
        // 不回写文本框，避免把控件内部组合内容当字符串往返而形成反馈死循环。
        box.TextChanged += (_, _) =>
        {
            if (entry.Value is global::Avalonia.Visual) return;
            entry.Value = box.Text;
        };
        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PropertyEntry.Value)) return;
            if (entry.Value is global::Avalonia.Visual) return;
            var t = entry.Value?.ToString() ?? string.Empty;
            if (box.Text != t) box.Text = t;
        };
        return box;
    }

    private static Control CreateBoolEditor(PropertyEntry entry)
    {
        var toggle = new ToggleSwitch
        {
            IsChecked = entry.Value is true,
            HorizontalAlignment = HorizontalAlignment.Left,
            IsEnabled = !entry.IsReadOnly
        };
        toggle.IsCheckedChanged += (_, _) => entry.Value = toggle.IsChecked == true;
        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PropertyEntry.Value))
                toggle.IsChecked = entry.Value is true;
        };
        return toggle;
    }

    private static Control CreateNumberEditor(PropertyEntry entry)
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
            Height = 32,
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

    private static Control CreateEnumEditor(PropertyEntry entry)
    {
        var values = Enum.GetValues(entry.PropertyType);
        var combo = new ComboBox
        {
            ItemsSource = values,
            SelectedItem = entry.Value,
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = !entry.IsReadOnly
        };
        combo.SelectionChanged += (_, _) =>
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

    private Control CreateAlignmentEditor(PropertyEntry entry)
    {
        var values = Enum.GetValues(entry.PropertyType).Cast<object>().ToList();
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            IsEnabled = !entry.IsReadOnly
        };

        var cells = new List<(Border Shell, ShapePath Icon, object Value)>();

        void ApplySelectedChrome(Border shell, ShapePath icon, bool selected)
        {
            shell.Background = selected
                ? Resource("AccentBrush", Brushes.DodgerBlue)
                : Resource("CardBackgroundBrush", Brushes.Transparent);
            shell.BorderBrush = selected
                ? Resource("AccentBrush", Brushes.DodgerBlue)
                : Resource("StrokeSecondaryBrush", Brushes.Gray);
            icon.Fill = selected
                ? Resource("TextOnAccentBrush", Brushes.White)
                : Resource("TextPrimaryBrush", Brushes.Black);
            shell.ZIndex = selected ? 1 : 0;
        }

        for (var i = 0; i < values.Count; i++)
        {
            var v = values[i];
            var isHorizontal = entry.PropertyType.Name == "HorizontalAlignment";
            var path = new ShapePath
            {
                Width = isHorizontal ? 12 : 10,
                Height = isHorizontal ? 10 : 12,
                Stretch = Stretch.Uniform,
                Data = ParseAlignGeometry(entry.PropertyType, v),
                Fill = Resource("TextPrimaryBrush", Brushes.Black),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            var radius = values.Count == 1
                ? new CornerRadius(4)
                : i == 0 ? new CornerRadius(4, 0, 0, 4)
                : i == values.Count - 1 ? new CornerRadius(0, 4, 4, 0)
                : new CornerRadius(0);

            var border = new Border
            {
                MinWidth = 40,
                MinHeight = 32,
                BorderBrush = Resource("StrokeSecondaryBrush", Brushes.Gray),
                BorderThickness = new Thickness(1),
                Background = Resource("CardBackgroundBrush", Brushes.Transparent),
                CornerRadius = radius,
                Margin = i == 0 ? new Thickness(0) : new Thickness(-1, 0, 0, 0),
                Child = path,
                Padding = new Thickness(10, 0, 10, 0),
                Cursor = entry.IsReadOnly
                    ? new global::Avalonia.Input.Cursor(global::Avalonia.Input.StandardCursorType.Arrow)
                    : new global::Avalonia.Input.Cursor(global::Avalonia.Input.StandardCursorType.Hand)
            };

            border.PointerPressed += (_, e) =>
            {
                if (entry.IsReadOnly) return;
                e.Handled = true;
                entry.Value = v;
                foreach (var c in cells)
                    ApplySelectedChrome(c.Shell, c.Icon, Equals(c.Value, v));
            };

            ApplySelectedChrome(border, path, Equals(v, entry.Value));
            cells.Add((border, path, v));
            panel.Children.Add(border);
        }

        if (cells.Count > 0 && cells.All(c => !Equals(c.Value, entry.Value)))
            ApplySelectedChrome(cells[0].Shell, cells[0].Icon, true);

        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PropertyEntry.Value)) return;
            foreach (var c in cells)
                ApplySelectedChrome(c.Shell, c.Icon, Equals(c.Value, entry.Value));
        };

        return panel;
    }

    private Control CreateImageEditor(PropertyEntry entry)
    {
        var accent = Resource("AccentBrush", Brushes.DodgerBlue);
        var dash = new Rectangle
        {
            Width = 50,
            Height = 50,
            StrokeDashArray = new global::Avalonia.Collections.AvaloniaList<double> { 2, 2 },
            Stroke = accent,
            StrokeThickness = 1,
            RadiusX = 4,
            RadiusY = 4,
            Fill = Brushes.Transparent
        };

        var preview = new Border
        {
            Width = 50,
            Height = 50,
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(0),
            Background = Resource("ControlFillBrush", Brushes.Transparent),
            HorizontalAlignment = HorizontalAlignment.Left,
            ClipToBounds = true,
            Child = new SymbolIcon
            {
                Symbol = Symbol.Add,
                IconSize = 18,
                Foreground = accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        var host = new Panel { Width = 50, Height = 50, HorizontalAlignment = HorizontalAlignment.Left };
        host.Children.Add(dash);
        host.Children.Add(preview);

        void ApplyPreview(object? value)
        {
            if (value is IImage img)
            {
                dash.IsVisible = false;
                preview.Child = new Image { Source = img, Stretch = Stretch.UniformToFill };
                return;
            }

            if (value is string path && !string.IsNullOrWhiteSpace(path) && System.IO.File.Exists(path))
            {
                try
                {
                    dash.IsVisible = false;
                    preview.Child = new Image { Source = new global::Avalonia.Media.Imaging.Bitmap(path), Stretch = Stretch.UniformToFill };
                    ToolTip.SetTip(preview, path);
                    return;
                }
                catch
                {
                    /* plus */
                }
            }

            dash.IsVisible = true;
            preview.Child = new SymbolIcon
            {
                Symbol = Symbol.Add,
                IconSize = 18,
                Foreground = accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        ApplyPreview(entry.Value);

        if (!entry.IsReadOnly)
        {
            host.PointerPressed += async (_, _) =>
            {
                var top = TopLevel.GetTopLevel(this);
                if (top?.StorageProvider is not { } storage) return;
                var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "选择图像",
                    FileTypeFilter = [FilePickerFileTypes.ImageAll]
                });
                if (files.Count == 0) return;
                var local = files[0].TryGetLocalPath();
                if (string.IsNullOrWhiteSpace(local)) return;
                try
                {
                    entry.Value = new global::Avalonia.Media.Imaging.Bitmap(local);
                    ApplyPreview(entry.Value);
                }
                catch
                {
                    entry.Value = local;
                    ApplyPreview(local);
                }
            };
        }

        entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PropertyEntry.Value))
                ApplyPreview(entry.Value);
        };
        return host;
    }

    private static Control CreateDateTimeEditor(PropertyEntry entry)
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
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = !entry.IsReadOnly
        };

        picker.PropertyChanged += (_, e) =>
        {
            if (e.Property != CalendarDatePicker.SelectedDateProperty) return;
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

    private static Control CreateTimeEditor(PropertyEntry entry)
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
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = !entry.IsReadOnly
        };

        picker.PropertyChanged += (_, e) =>
        {
            if (e.Property != TimePicker.SelectedTimeProperty) return;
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

    private static Geometry? ParseAlignGeometry(Type enumType, object value)
    {
        var data = ResolveAlignPathData(enumType, value);
        return string.IsNullOrWhiteSpace(data) ? null : StreamGeometry.Parse(data);
    }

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

    private IBrush Resource(string key, IBrush fallback)
        => this.TryGetResource(key, ActualThemeVariant, out var value) && value is IBrush brush
            ? brush
            : fallback;
}