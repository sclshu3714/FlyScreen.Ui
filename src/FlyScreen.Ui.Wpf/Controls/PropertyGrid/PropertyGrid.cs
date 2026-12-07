using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Typography;
using Microsoft.Win32;
using WpfPath = System.Windows.Shapes.Path;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 属性编辑器（对标 HandyControl PropertyGrid / PropertyGridBaseStyle）。
/// </summary>
public class PropertyGrid : Control
{
    private Border? _root;
    private StackPanel? _rows;
    private TextBox? _searchBox;
    private Button? _clearSearchBtn;
    private FrameworkElement? _toolbar;
    private FrameworkElement? _sortGroup;
    private ToggleButton? _catBtn;
    private ToggleButton? _alphaBtn;
    private double _titleWidth = 120;
    private IReadOnlyList<PropertyEntry> _entries = Array.Empty<PropertyEntry>();
    private readonly List<PropertyDefinition> _definitions = [];
    private PropertyResolver _resolver = new();
    private bool _wired;

    static PropertyGrid()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(PropertyGrid),
            new FrameworkPropertyMetadata(typeof(PropertyGrid)));
    }

    public static readonly DependencyProperty SelectedObjectProperty =
        DependencyProperty.Register(nameof(SelectedObject), typeof(object), typeof(PropertyGrid),
            new PropertyMetadata(null, OnSelectedObjectChanged));

    public static readonly DependencyProperty ViewModeProperty =
        DependencyProperty.Register(nameof(ViewMode), typeof(PropertyGridViewMode), typeof(PropertyGrid),
            new PropertyMetadata(PropertyGridViewMode.Categorized, (_, __) =>
            {
                var g = (PropertyGrid)_;
                g.SyncSortButtons();
                g.Rebuild();
            }));

    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(nameof(SearchText), typeof(string), typeof(PropertyGrid),
            new PropertyMetadata(string.Empty, OnSearchTextChanged));

    public static readonly DependencyProperty ShowToolbarProperty =
        DependencyProperty.Register(nameof(ShowToolbar), typeof(bool), typeof(PropertyGrid),
            new PropertyMetadata(true, (_, __) => ((PropertyGrid)_).ApplyChrome()));

    public static readonly DependencyProperty ShowSortButtonProperty =
        DependencyProperty.Register(nameof(ShowSortButton), typeof(bool), typeof(PropertyGrid),
            new PropertyMetadata(true, (_, __) => ((PropertyGrid)_).ApplyChrome()));

    public static readonly DependencyProperty MinTitleWidthProperty =
        DependencyProperty.Register(nameof(MinTitleWidth), typeof(double), typeof(PropertyGrid),
            new PropertyMetadata(120d, (_, __) => ((PropertyGrid)_).RefreshTitleWidth()));

    public static readonly DependencyProperty MaxTitleWidthProperty =
        DependencyProperty.Register(nameof(MaxTitleWidth), typeof(double), typeof(PropertyGrid),
            new PropertyMetadata(200d, (_, __) => ((PropertyGrid)_).RefreshTitleWidth()));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(PropertyGrid),
            new PropertyMetadata(null));

    public static readonly RoutedEvent SelectedObjectChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(SelectedObjectChanged), RoutingStrategy.Bubble,
        typeof(RoutedPropertyChangedEventHandler<object>), typeof(PropertyGrid));

    public static readonly RoutedEvent PropertyValueChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(PropertyValueChanged), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(PropertyGrid));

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

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public event RoutedPropertyChangedEventHandler<object> SelectedObjectChanged
    {
        add => AddHandler(SelectedObjectChangedEvent, value);
        remove => RemoveHandler(SelectedObjectChangedEvent, value);
    }

    public event RoutedEventHandler PropertyValueChanged
    {
        add => AddHandler(PropertyValueChangedEvent, value);
        remove => RemoveHandler(PropertyValueChangedEvent, value);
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

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild("PART_Root") as Border;
        _wired = false;
        EnsureChrome();
        ReloadEntries();
        Rebuild();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        // 对标 HC：TitleWidth = Max(Min, Min(Max, ActualWidth/3))
        RefreshTitleWidth();
    }

    private void RefreshTitleWidth()
    {
        var next = Math.Max(MinTitleWidth, Math.Min(MaxTitleWidth, ActualWidth / 3));
        if (double.IsNaN(next) || next <= 0) next = MinTitleWidth;
        if (Math.Abs(next - _titleWidth) < 0.5) return;
        _titleWidth = next;
        Rebuild();
    }

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var g = (PropertyGrid)d;
        g.UpdateClearButtonVisibility();
        g.Rebuild();
    }

    private static void OnSelectedObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (PropertyGrid)d;
        if (e.OldValue is INotifyPropertyChanged oldNpc)
            oldNpc.PropertyChanged -= grid.OnTargetPropertyChanged;
        if (e.NewValue is INotifyPropertyChanged newNpc)
            newNpc.PropertyChanged += grid.OnTargetPropertyChanged;
        grid.ReloadEntries();
        grid.Rebuild();
        grid.RaiseEvent(new RoutedPropertyChangedEventArgs<object>(e.OldValue, e.NewValue, SelectedObjectChangedEvent));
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
        _entries = PropertyGridReflector.CreateEntries(
            SelectedObject,
            _definitions.Count > 0 ? _definitions : null,
            _resolver);
        foreach (var e in _entries)
            e.ValueChanged += OnEntryValueChanged;
    }

    private void OnEntryValueChanged(object? sender, EventArgs e)
    {
        if (sender is PropertyEntry entry)
            Description = entry.Description;
        RaiseEvent(new RoutedEventArgs(PropertyValueChangedEvent, this));
    }

    private void EnsureChrome()
    {
        if (_root is null || _wired) return;
        _wired = true;

        var shell = new Grid();
        shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // 对标 HC：DockPanel + ButtonGroupSolid(Radio) + SearchBar
        var toolbar = new DockPanel { Margin = new Thickness(0, 0, 0, 6), LastChildFill = true };
        _toolbar = toolbar;

        var sortPanel = new StackPanel { Orientation = Orientation.Horizontal };
        _catBtn = CreateSortToggle(
            TryFindResource("PgSortByCategoryDrawingBrush") as Brush,
            "按分类",
            PropertyGridViewMode.Categorized);
        _alphaBtn = CreateSortToggle(
            TryFindResource("PgSortByNameDrawingBrush") as Brush,
            "按名称",
            PropertyGridViewMode.Alphabetical);
        sortPanel.Children.Add(_catBtn);
        sortPanel.Children.Add(_alphaBtn);

        var sortBorder = new Border
        {
            Margin = new Thickness(0, 0, 6, 0),
            BorderBrush = TryFindResource("StrokeSecondaryBrush") as Brush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            ClipToBounds = true,
            Child = sortPanel,
            VerticalAlignment = VerticalAlignment.Center
        };
        _sortGroup = sortBorder;
        DockPanel.SetDock(sortBorder, Dock.Left);
        toolbar.Children.Add(sortBorder);

        var searchHost = new Grid();
        _searchBox = new TextBox
        {
            PlaceholderText = "搜索属性",
            Height = 32,
            VerticalAlignment = VerticalAlignment.Center,
            Padding = new Thickness(10, 0, 56, 0)
        };
        _searchBox.TextChanged += (_, _) => SearchText = _searchBox.Text ?? string.Empty;

        var searchIcon = new SymbolIcon(Symbol.Search)
        {
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            Opacity = 0.55,
            IsHitTestVisible = false
        };

        _clearSearchBtn = new Button
        {
            Appearance = ControlAppearance.Transparent,
            Width = 28,
            Height = 28,
            MinWidth = 0,
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 28, 0),
            Icon = new SymbolIcon(Symbol.Close) { FontSize = 12 },
            ShowContent = false,
            Visibility = Visibility.Collapsed,
            ToolTip = "清除"
        };
        _clearSearchBtn.Click += (_, _) =>
        {
            SearchText = string.Empty;
            if (_searchBox is not null) _searchBox.Text = string.Empty;
        };

        searchHost.Children.Add(_searchBox);
        searchHost.Children.Add(_clearSearchBtn);
        searchHost.Children.Add(searchIcon);
        toolbar.Children.Add(searchHost);

        Grid.SetRow(toolbar, 0);
        shell.Children.Add(toolbar);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        _rows = new StackPanel();
        scroll.Content = _rows;
        Grid.SetRow(scroll, 1);
        shell.Children.Add(scroll);

        _root.Child = shell;
        ApplyChrome();
        SyncSortButtons();
        UpdateClearButtonVisibility();
    }

    private ToggleButton CreateSortToggle(Brush? iconBrush, string tip, PropertyGridViewMode mode)
    {
        var icon = new Rectangle
        {
            Width = 16,
            Height = 16,
            Fill = iconBrush ?? Brushes.Gray,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var btn = new ToggleButton
        {
            Width = 36,
            Height = 32,
            Content = icon,
            ToolTip = tip,
            Focusable = false,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Padding = new Thickness(0),
            Tag = mode,
            Template = CreateNakedToggleTemplate()
        };
        btn.Checked += (_, _) =>
        {
            if (btn.IsChecked != true) return;
            ViewMode = mode;
            SyncSortButtons();
        };
        btn.Unchecked += (_, _) =>
        {
            // 对标 Radio：不允许双灭
            if (ViewMode == mode)
                btn.IsChecked = true;
        };
        return btn;
    }

    private static ControlTemplate CreateNakedToggleTemplate()
    {
        var template = new ControlTemplate(typeof(ToggleButton));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetBinding(Border.BackgroundProperty,
            new System.Windows.Data.Binding(nameof(Background))
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent)
            });
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        template.VisualTree = border;
        return template;
    }

    private void ApplyChrome()
    {
        if (_toolbar is not null)
            _toolbar.Visibility = ShowToolbar ? Visibility.Visible : Visibility.Collapsed;
        if (_sortGroup is not null)
            _sortGroup.Visibility = ShowSortButton ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateClearButtonVisibility()
    {
        if (_clearSearchBtn is null) return;
        _clearSearchBtn.Visibility = string.IsNullOrEmpty(SearchText) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SyncSortButtons()
    {
        if (_catBtn is null || _alphaBtn is null) return;
        var cat = ViewMode == PropertyGridViewMode.Categorized;
        _catBtn.IsChecked = cat;
        _alphaBtn.IsChecked = !cat;
        ApplySortToggleChrome(_catBtn, cat);
        ApplySortToggleChrome(_alphaBtn, !cat);
    }

    private void ApplySortToggleChrome(ToggleButton btn, bool active)
    {
        var accent = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        var fill = TryFindResource("CardBackgroundBrush") as Brush ?? Brushes.Transparent;
        btn.Background = active ? accent : fill;
        if (btn.Content is Rectangle rect && rect.Fill is DrawingBrush db)
        {
            // 选中时图标保持原 DrawingBrush（自带色），背景变 Accent 对标 HC ButtonGroupSolid
            rect.Opacity = 1;
        }

        btn.Background = active ? accent : fill;
    }

    private void Rebuild()
    {
        EnsureChrome();
        SyncSortButtons();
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

    /// <summary>对标 HC PropertyGroupItemBaseStyle：Expander 头 + Border(1,0,1,1) Region。</summary>
    private FrameworkElement CreateCategoryGroup(string title, IEnumerable<PropertyEntry> entries)
    {
        var body = new StackPanel { Margin = new Thickness(10, 6, 6, 0) };
        foreach (var entry in entries)
            body.Children.Add(CreateRow(entry));

        var stroke = TryFindResource("StrokeSecondaryBrush") as Brush
                     ?? new SolidColorBrush(Color.FromRgb(0xD1, 0xD1, 0xD1));
        var region = TryFindResource("CardBackgroundBrush") as Brush;
        var headerBg = TryFindResource("LayerBrush") as Brush
                       ?? TryFindResource("ControlFillBrush") as Brush
                       ?? region;

        var content = new Border
        {
            BorderThickness = new Thickness(1, 0, 1, 1),
            BorderBrush = stroke,
            Background = region,
            CornerRadius = new CornerRadius(0, 0, 4, 4),
            Child = body,
            Padding = new Thickness(0, 0, 0, 6)
        };

        var chevron = new SymbolIcon(Symbol.ChevronDown)
        {
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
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
            Background = headerBg,
            BorderBrush = stroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4, 4, 0, 0),
            Child = headerInner,
            Cursor = Cursors.Hand
        };

        var root = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
        root.Children.Add(header);
        root.Children.Add(content);

        var expanded = true;
        header.MouseLeftButtonUp += (_, _) =>
        {
            expanded = !expanded;
            content.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            chevron.Symbol = expanded ? Symbol.ChevronDown : Symbol.ChevronRight;
            header.CornerRadius = expanded ? new CornerRadius(4, 4, 0, 0) : new CornerRadius(4);
            header.BorderThickness = expanded ? new Thickness(1, 1, 1, 0) : new Thickness(1);
            content.BorderThickness = new Thickness(1, 0, 1, 1);
        };
        // 展开态：头底边与内容顶边衔接（头 BorderThickness 底为 0）
        header.BorderThickness = new Thickness(1, 1, 1, 0);
        return root;
    }

    /// <summary>对标 HC PropertyItem：左标题定宽 + 值列编辑器默认左对齐。</summary>
    private FrameworkElement CreateRow(PropertyEntry entry)
    {
        var grid = new Grid
        {
            Margin = new Thickness(0, 0, 0, 6),
            MinHeight = 32
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(_titleWidth) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var label = new TextBlock
        {
            Text = entry.DisplayName,
            FontTypography = FontTypography.Body,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = CreateRowToolTip(entry)
        };
        label.MouseEnter += (_, _) => Description = entry.Description;
        Grid.SetColumn(label, 0);
        grid.Children.Add(label);

        var editor = CreateEditor(entry);
        editor.VerticalAlignment = VerticalAlignment.Center;
        // 默认靠左；文本/数值/枚举/日期铺满值列（仍从左侧展开）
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

    private static object CreateRowToolTip(PropertyEntry entry)
    {
        var panel = new StackPanel { MaxWidth = 280 };
        if (!string.IsNullOrWhiteSpace(entry.Description))
        {
            panel.Children.Add(new TextBlock
            {
                Text = entry.Description,
                FontTypography = FontTypography.Body,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
        }

        var meta = new StackPanel { Orientation = Orientation.Horizontal };
        meta.Children.Add(new TextBlock
        {
            Text = entry.PropertyTypeName,
            FontTypography = FontTypography.Caption,
            FontWeight = FontWeights.SemiBold
        });
        meta.Children.Add(new TextBlock
        {
            Text = entry.Name,
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(6, 0, 0, 0),
            Opacity = 0.85
        });
        panel.Children.Add(meta);
        return panel;
    }

    private FrameworkElement CreateEditor(PropertyEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(entry.CustomEditorTypeName))
        {
            var custom = TryCreateCustomEditor(entry);
            if (custom is not null)
                return custom;
        }

        // Content/Tag 等 object 属性：可写时一律文本编辑（避免被判成 ReadOnly）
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

    private static FrameworkElement? TryCreateCustomEditor(PropertyEntry entry)
    {
        try
        {
            var type = Type.GetType(entry.CustomEditorTypeName!, throwOnError: false);
            if (type is null || !typeof(PropertyEditorBase).IsAssignableFrom(type))
                return null;
            if (Activator.CreateInstance(type) is not PropertyEditorBase editor)
                return null;
            return editor.CreateElement(entry);
        }
        catch
        {
            return null;
        }
    }

    private static FrameworkElement CreateStringEditor(PropertyEntry entry)
    {
        var box = new TextBox
        {
            Text = entry.Value?.ToString() ?? string.Empty,
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = !entry.IsReadOnly
        };
        box.TextChanged += (_, _) => entry.Value = box.Text;
        entry.PropertyChanged += (_, _) =>
        {
            var t = entry.Value?.ToString() ?? string.Empty;
            if (box.Text != t) box.Text = t;
        };
        return box;
    }

    private static FrameworkElement CreateBoolEditor(PropertyEntry entry)
    {
        var toggle = new ToggleSwitch
        {
            IsChecked = entry.Value is true,
            HorizontalAlignment = HorizontalAlignment.Left,
            IsEnabled = !entry.IsReadOnly
        };
        toggle.Checked += (_, _) => entry.Value = true;
        toggle.Unchecked += (_, _) => entry.Value = false;
        entry.PropertyChanged += (_, _) => toggle.IsChecked = entry.Value is true;
        return toggle;
    }

    private static FrameworkElement CreateNumberEditor(PropertyEntry entry)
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
            HorizontalAlignment = HorizontalAlignment.Stretch,
            // 可空数值属性（如 NumberBox.Minimum）不套类型边界，便于清空=不限制
            Minimum = nullable ? null : entry.NumberMinimum,
            Maximum = nullable ? null : entry.NumberMaximum,
            AllowEmpty = nullable,
            IsEnabled = !entry.IsReadOnly
        };
        box.ValueChanged += (_, _) =>
        {
            if (box.Value is { } d)
                entry.Value = PropertyEntry.ConvertTo(d, entry.PropertyType);
            else if (nullable)
                entry.Value = null;
        };
        entry.PropertyChanged += (_, _) =>
        {
            var d = ToNullableDouble(entry.Value);
            if (!Equals(box.Value, d)) box.Value = d;
        };
        return box;
    }

    private static FrameworkElement CreateEnumEditor(PropertyEntry entry)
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
        entry.PropertyChanged += (_, _) =>
        {
            if (!Equals(combo.SelectedItem, entry.Value))
                combo.SelectedItem = entry.Value;
        };
        return combo;
    }

    /// <summary>对标 HC Horizontal/VerticalAlignmentPropertyEditor：胶囊 Path 图标，Border 直接点选。</summary>
    private FrameworkElement CreateAlignmentEditor(PropertyEntry entry)
    {
        var values = Enum.GetValues(entry.PropertyType).Cast<object>().ToList();
        var panel = new UniformGrid
        {
            Rows = 1,
            Columns = Math.Max(1, values.Count),
            HorizontalAlignment = HorizontalAlignment.Left,
            IsEnabled = !entry.IsReadOnly
        };

        var cells = new List<(Border Shell, WpfPath Icon, object Value)>();

        void ApplySelectedChrome(Border shell, WpfPath icon, bool selected)
        {
            var accent = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
            var card = TryFindResource("CardBackgroundBrush") as Brush;
            var stroke = TryFindResource("StrokeSecondaryBrush") as Brush ?? Brushes.Gray;
            var onAccent = TryFindResource("TextOnAccentBrush") as Brush ?? Brushes.White;
            var text = TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.Black;
            shell.Background = selected ? accent : card;
            shell.BorderBrush = selected ? accent : stroke;
            icon.Fill = selected ? onAccent : text;
            Panel.SetZIndex(shell, selected ? 1 : 0);
        }

        for (var i = 0; i < values.Count; i++)
        {
            var v = values[i];
            var path = new WpfPath
            {
                Width = entry.PropertyType == typeof(HorizontalAlignment) ? 12 : 10,
                Height = entry.PropertyType == typeof(HorizontalAlignment) ? 10 : 12,
                Stretch = Stretch.Uniform,
                Data = ResolveAlignGeometry(v),
                Fill = TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.Black,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            CornerRadius radius = values.Count == 1
                ? new CornerRadius(4)
                : i == 0 ? new CornerRadius(4, 0, 0, 4)
                : i == values.Count - 1 ? new CornerRadius(0, 4, 4, 0)
                : new CornerRadius(0);

            var border = new Border
            {
                MinWidth = 40,
                MinHeight = 32,
                BorderThickness = new Thickness(1),
                BorderBrush = TryFindResource("StrokeSecondaryBrush") as Brush ?? Brushes.Gray,
                Background = TryFindResource("CardBackgroundBrush") as Brush,
                CornerRadius = radius,
                Margin = i == 0 ? new Thickness(0) : new Thickness(-1, 0, 0, 0),
                Child = path,
                Padding = new Thickness(10, 0, 10, 0),
                Cursor = entry.IsReadOnly ? Cursors.Arrow : Cursors.Hand,
                Focusable = false,
                Tag = v
            };

            border.MouseLeftButtonDown += (_, e) =>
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

        entry.PropertyChanged += (_, _) =>
        {
            foreach (var c in cells)
                ApplySelectedChrome(c.Shell, c.Icon, Equals(c.Value, entry.Value));
        };

        return panel;
    }

    private Geometry? ResolveAlignGeometry(object value) => value switch
    {
        HorizontalAlignment.Left => TryFindResource("PgAlignLeftGeometry") as Geometry,
        HorizontalAlignment.Center => TryFindResource("PgAlignHCenterGeometry") as Geometry,
        HorizontalAlignment.Right => TryFindResource("PgAlignRightGeometry") as Geometry,
        HorizontalAlignment.Stretch => TryFindResource("PgAlignHStretchGeometry") as Geometry,
        VerticalAlignment.Top => TryFindResource("PgAlignTopGeometry") as Geometry,
        VerticalAlignment.Center => TryFindResource("PgAlignVCenterGeometry") as Geometry,
        VerticalAlignment.Bottom => TryFindResource("PgAlignBottomGeometry") as Geometry,
        VerticalAlignment.Stretch => TryFindResource("PgAlignVStretchGeometry") as Geometry,
        _ => null
    };

    private static FrameworkElement CreateDateTimeEditor(PropertyEntry entry)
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

        DependencyPropertyDescriptor
            .FromProperty(CalendarDatePicker.SelectedDateProperty, typeof(CalendarDatePicker))
            ?.AddValueChanged(picker, (_, _) =>
            {
                if (picker.SelectedDate is not { } d) return;
                var time = current?.TimeOfDay ?? TimeSpan.Zero;
                entry.Value = PropertyEntry.ConvertTo(d.Date + time, entry.PropertyType);
                current = d.Date + time;
            });

        entry.PropertyChanged += (_, _) =>
        {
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

    private static FrameworkElement CreateTimeEditor(PropertyEntry entry)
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

        DependencyPropertyDescriptor
            .FromProperty(TimePicker.SelectedTimeProperty, typeof(TimePicker))
            ?.AddValueChanged(picker, (_, _) =>
            {
                if (picker.SelectedTime is { } t)
                    entry.Value = PropertyEntry.ConvertTo(t, entry.PropertyType);
            });

        entry.PropertyChanged += (_, _) =>
        {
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

    /// <summary>对标 HC ImageSelector：50×50 虚线框 + 加号。</summary>
    private FrameworkElement CreateImageEditor(PropertyEntry entry)
    {
        var dash = new Rectangle
        {
            StrokeDashArray = new DoubleCollection { 2, 2 },
            Stroke = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue,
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
            Background = TryFindResource("ControlFillBrush") as Brush ?? Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Left,
            Cursor = entry.IsReadOnly ? Cursors.Arrow : Cursors.Hand,
            ClipToBounds = true,
            IsEnabled = !entry.IsReadOnly
        };

        var host = new Grid
        {
            Width = 50,
            Height = 50,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        host.Children.Add(dash);
        host.Children.Add(preview);

        void ApplyPreview(object? value)
        {
            preview.ToolTip = value?.ToString();
            if (value is ImageSource src)
            {
                dash.Visibility = Visibility.Collapsed;
                preview.Child = new System.Windows.Controls.Image { Source = src, Stretch = Stretch.UniformToFill };
                return;
            }

            if (value is string path && !string.IsNullOrWhiteSpace(path) && System.IO.File.Exists(path))
            {
                try
                {
                    var bmp = new System.Windows.Media.Imaging.BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(path, UriKind.Absolute);
                    bmp.DecodePixelWidth = 100;
                    bmp.EndInit();
                    bmp.Freeze();
                    dash.Visibility = Visibility.Collapsed;
                    preview.Child = new System.Windows.Controls.Image { Source = bmp, Stretch = Stretch.UniformToFill };
                    return;
                }
                catch { /* plus */ }
            }

            dash.Visibility = Visibility.Visible;
            preview.Child = new SymbolIcon(Symbol.Add)
            {
                FontSize = 18,
                Foreground = TryFindResource("AccentBrush") as Brush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        ApplyPreview(entry.Value);
        if (!entry.IsReadOnly)
        {
            host.MouseLeftButtonUp += (_, _) =>
            {
                var dlg = new OpenFileDialog { Filter = "图像|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|全部|*.*" };
                if (dlg.ShowDialog() == true)
                {
                    entry.Value = dlg.FileName;
                    ApplyPreview(dlg.FileName);
                }
            };
        }

        entry.PropertyChanged += (_, _) => ApplyPreview(entry.Value);
        return host;
    }
}
