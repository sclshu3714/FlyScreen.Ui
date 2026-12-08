using System.Collections;
using System.Collections.ObjectModel;
using System.Reflection;
using Microsoft.Maui.Controls.Shapes;
using SharedListBoxSize = FlyScreen.Ui.Controls.ListBoxSize;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// MAUI ListView：HandyControl 卡片行；Columns 非空时显示表头多列。
/// 多选时行内自绘选择列（CollectionView 保持 None，避免 WinUI 预留勾选槽错位）。
/// </summary>
public class ListView : Border
{
    public static readonly BindableProperty ItemsSourceProperty =
        BindableProperty.Create(nameof(ItemsSource), typeof(IEnumerable), typeof(ListView),
            propertyChanged: OnItemsChanged);

    public static readonly BindableProperty SelectedItemProperty =
        BindableProperty.Create(nameof(SelectedItem), typeof(object), typeof(ListView),
            defaultBindingMode: BindingMode.TwoWay, propertyChanged: OnSelectedChanged);

    public static readonly BindableProperty SelectedItemsProperty =
        BindableProperty.Create(nameof(SelectedItems), typeof(IList), typeof(ListView),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly BindableProperty SelectionModeProperty =
        BindableProperty.Create(nameof(SelectionMode), typeof(SelectionMode), typeof(ListView),
            SelectionMode.Single, propertyChanged: OnSelectionModeChanged);

    public static readonly BindableProperty SizeProperty =
        BindableProperty.Create(nameof(Size), typeof(SharedListBoxSize), typeof(ListView),
            SharedListBoxSize.Default, propertyChanged: OnStructureChanged);

    internal const string SelectionCheckBoxClassId = "FlySelectionCheckBox";
    private const double SelectionColumnWidth = 44;

    private readonly VerticalStackLayout _root = new() { Spacing = 0 };
    private readonly Border _headerHost = new() { StrokeThickness = 0, Padding = 0 };
    private readonly Grid _header = new() { Padding = 0 };
    private readonly CollectionView _list = new();
    private readonly ObservableCollection<GridViewColumn> _columns = new();
    private readonly List<WeakReference<Border>> _rows = new();
    private readonly List<object> _multiSelected = new();
    private CheckBox? _headerSelectAll;
    private bool _syncing;

    private bool IsSmall => Size == SharedListBoxSize.Small;
    private bool SelectionCheckBoxActive => SelectionMode == SelectionMode.Multiple;
    private double RowMinHeight => IsSmall ? 24 : 44;
    private Thickness RowPadding => IsSmall ? new Thickness(6, 2) : new Thickness(6, 0);
    private Thickness HeaderCellPadding => IsSmall ? new Thickness(8, 4) : new Thickness(12, 8);

    public ListView()
    {
        StrokeThickness = 1;
        Padding = new Thickness(6);
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(4) };
        Content = _root;
        _headerHost.Content = _header;
        _root.Children.Add(_headerHost);
        _root.Children.Add(_list);
        _headerHost.IsVisible = false;

        _columns.CollectionChanged += (_, _) => RebuildStructure();
        SyncListSelectionMode();
        _list.SelectionChanged += OnCollectionSelectionChanged;
        ThemeService.Changed += (_, _) =>
        {
            ApplyChrome();
            RefreshHeaderChrome();
            RefreshAllRows();
        };
        ApplyChrome();
        RebuildStructure();
    }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public IList? SelectedItems
    {
        get => (IList?)GetValue(SelectedItemsProperty);
        set => SetValue(SelectedItemsProperty, value);
    }

    public SelectionMode SelectionMode
    {
        get => (SelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public ObservableCollection<GridViewColumn> Columns => _columns;

    public SharedListBoxSize Size
    {
        get => (SharedListBoxSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    private void ApplyChrome()
    {
        Stroke = ThemeColors.Get("StrokePrimary", Colors.Gray);
        BackgroundColor = ThemeColors.Get("FillSecondary", ThemeColors.Get("CardBackground", Colors.White));
        Padding = new Thickness(6);
    }

    private void SyncListSelectionMode()
    {
        // Multiple：关闭平台选择，避免 WinUI 勾选列占位导致表头/行错位
        _list.SelectionMode = SelectionMode == SelectionMode.Single
            ? SelectionMode.Single
            : SelectionMode.None;
        if (SelectionMode != SelectionMode.Multiple)
            _multiSelected.Clear();
    }

    private static void OnItemsChanged(BindableObject b, object o, object n)
    {
        if (b is not ListView lv) return;
        lv.RebuildStructure();
        lv._list.ItemsSource = lv.ItemsSource;
    }

    private static void OnStructureChanged(BindableObject b, object o, object n)
    {
        if (b is not ListView lv) return;
        lv.RebuildStructure();
        lv._list.ItemsSource = lv.ItemsSource;
    }

    private static void OnSelectionModeChanged(BindableObject b, object o, object n)
    {
        if (b is not ListView lv) return;
        lv.SyncListSelectionMode();
        if (lv.SelectionMode == SelectionMode.None)
        {
            lv.SelectedItem = null;
            lv.SelectedItems = null;
        }
        lv.RebuildStructure();
    }

    private static void OnSelectedChanged(BindableObject b, object o, object n)
    {
        if (b is not ListView { _syncing: false } lv) return;
        lv._syncing = true;
        if (!lv.SelectionCheckBoxActive)
            lv._list.SelectedItem = n;
        lv._syncing = false;
        lv.RefreshAllRows();
    }

    private void OnCollectionSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncing || SelectionCheckBoxActive) return;
        _syncing = true;
        SelectedItem = _list.SelectedItem;
        SelectedItems = null;
        _syncing = false;
        RefreshAllRows();
    }

    private void RebuildStructure()
    {
        var grid = _columns.Count > 0;
        var showSel = SelectionCheckBoxActive;
        _headerHost.IsVisible = grid || showSel;
        _header.Children.Clear();
        _header.ColumnDefinitions.Clear();
        _headerSelectAll = null;
        RefreshHeaderChrome();

        var col = 0;
        if (showSel)
        {
            _header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SelectionColumnWidth) });
            _headerSelectAll = CreateSelectionCheckBox();
            _headerSelectAll.CheckedChanged += OnHeaderSelectAllChanged;
            Grid.SetColumn(_headerSelectAll, col++);
            _header.Children.Add(_headerSelectAll);
        }

        if (grid)
        {
            foreach (var c in _columns)
            {
                _header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(c.Width) });
                var label = new Label
                {
                    Text = c.Header ?? string.Empty,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = IsSmall ? 11 : 12,
                    Padding = HeaderCellPadding,
                    VerticalTextAlignment = TextAlignment.Center
                };
                Grid.SetColumn(label, col++);
                _header.Children.Add(label);
            }

            var columns = _columns.ToList();
            _list.ItemTemplate = new DataTemplate(() => BuildGridRow(columns, showSel));
        }
        else
        {
            _list.ItemTemplate = new DataTemplate(() => BuildCardItem(showSel));
        }

        UpdateHeaderSelectAll();
    }

    private void OnHeaderSelectAllChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_syncing || _headerSelectAll is null) return;
        if (e.Value) SelectAll();
        else ClearSelection();
    }

    private void SelectAll()
    {
        if (!SelectionCheckBoxActive || ItemsSource is null) return;
        _syncing = true;
        try
        {
            _multiSelected.Clear();
            foreach (var item in ItemsSource)
                if (item is not null) _multiSelected.Add(item);
            PublishMultiSelection();
            RefreshAllRows();
            UpdateHeaderSelectAll();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void ClearSelection()
    {
        _syncing = true;
        try
        {
            _multiSelected.Clear();
            _list.SelectedItem = null;
            SelectedItem = null;
            SelectedItems = null;
            RefreshAllRows();
            UpdateHeaderSelectAll();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void UpdateHeaderSelectAll()
    {
        if (_headerSelectAll is null) return;
        _syncing = true;
        try
        {
            var total = ItemsSource?.Cast<object>().Count() ?? 0;
            _headerSelectAll.IsChecked = total > 0 && _multiSelected.Count >= total;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void PublishMultiSelection()
    {
        SelectedItem = _multiSelected.FirstOrDefault();
        SelectedItems = _multiSelected.ToArray();
    }

    private void RefreshHeaderChrome()
    {
        if (_columns.Count == 0 && !SelectionCheckBoxActive) return;
        _headerHost.BackgroundColor = ThemeColors.Get("ListViewHeaderBackground", ThemeColors.Get("Layer", Colors.White));
        _headerHost.Stroke = ThemeColors.Get("ListViewGridLine", ThemeColors.Get("StrokeSecondary", Colors.LightGray));
        _headerHost.StrokeThickness = 1;
        foreach (var child in _header.Children.OfType<Label>())
            child.TextColor = ThemeColors.Get("ListViewHeaderForeground", ThemeColors.Get("TextPrimary", Colors.Black));
    }

    private void SetItemSelected(object? item, bool selected)
    {
        if (item is null || _syncing || !SelectionCheckBoxActive) return;
        _syncing = true;
        try
        {
            if (selected)
            {
                if (!_multiSelected.Contains(item))
                    _multiSelected.Add(item);
            }
            else
            {
                _multiSelected.Remove(item);
            }
            PublishMultiSelection();
            RefreshAllRows();
            UpdateHeaderSelectAll();
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>有选择列时左侧不加 Padding，否则行复选框相对表头右偏。</summary>
    private Thickness RowContentPadding(bool showSel) =>
        showSel
            ? new Thickness(0, RowPadding.Top, RowPadding.Right, RowPadding.Bottom)
            : RowPadding;

    private View BuildCardItem(bool showSel)
    {
        var border = new Border
        {
            Padding = RowContentPadding(showSel),
            Margin = new Thickness(0),
            MinimumHeightRequest = RowMinHeight,
            Stroke = ThemeColors.Get("ListViewGridLine", ThemeColors.Get("StrokeSecondary", Colors.LightGray)),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(0) }
        };

        View content;
        CheckBox? selChk = null;
        if (showSel)
        {
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(SelectionColumnWidth) },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };
            selChk = CreateRowSelectionCheckBox();
            Grid.SetColumn(selChk, 0);
            var label = new Label
            {
                Padding = new Thickness(RowPadding.Left, 0, 0, 0),
                VerticalTextAlignment = TextAlignment.Center
            };
            label.SetBinding(Label.TextProperty, ".");
            Grid.SetColumn(label, 1);
            row.Children.Add(selChk);
            row.Children.Add(label);
            content = row;
        }
        else
        {
            var label = new Label { VerticalTextAlignment = TextAlignment.Center };
            label.SetBinding(Label.TextProperty, ".");
            content = label;
        }

        border.Content = content;
        WireRowSelection(border, selChk);
        ListRowChrome.WireHover(border, () => ApplyRow(border));
        return border;
    }

    private View BuildGridRow(IReadOnlyList<GridViewColumn> columns, bool showSel)
    {
        var grid = new Grid { Padding = 0 };
        var border = new Border
        {
            Stroke = ThemeColors.Get("ListViewGridLine", ThemeColors.Get("StrokeSecondary", Colors.LightGray)),
            StrokeThickness = 1,
            Margin = new Thickness(0),
            MinimumHeightRequest = RowMinHeight,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(0) },
            // 选择列与表头同起点：左侧 Padding 挪到数据列，避免复选框右偏
            Padding = RowContentPadding(showSel),
            Content = grid
        };

        var col = 0;
        CheckBox? selChk = null;
        if (showSel)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SelectionColumnWidth) });
            selChk = CreateRowSelectionCheckBox();
            Grid.SetColumn(selChk, col++);
            grid.Children.Add(selChk);
        }

        var firstData = true;
        foreach (var c in columns)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(c.Width) });
            var label = new Label
            {
                // 无选择列时行已有左 Padding；有选择列时第一数据列补回原左内边距
                Padding = new Thickness(showSel && firstData ? RowPadding.Left + 6 : 6, 0, 0, 0),
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            };
            firstData = false;
            var member = c.DisplayMember;
            label.BindingContextChanged += (_, _) =>
                label.Text = ResolveMember(label.BindingContext, member);
            Grid.SetColumn(label, col++);
            grid.Children.Add(label);
        }

        WireRowSelection(border, selChk, syncLabels: true, grid);
        ListRowChrome.WireHover(border, () => ApplyRow(border));
        return border;
    }

    private CheckBox CreateSelectionCheckBox() => new()
    {
        ClassId = SelectionCheckBoxClassId,
        WidthRequest = SelectionColumnWidth,
        MinimumWidthRequest = SelectionColumnWidth,
        HorizontalOptions = LayoutOptions.Fill,
        VerticalOptions = LayoutOptions.Center,
        Margin = new Thickness(0)
    };

    private CheckBox CreateRowSelectionCheckBox()
    {
        var chk = CreateSelectionCheckBox();
        chk.CheckedChanged += (_, e) =>
        {
            if (_syncing) return;
            object? item = chk.Parent switch
            {
                Grid g when g.Parent is Border border => border.BindingContext,
                Border border => border.BindingContext,
                _ => chk.BindingContext
            };
            SetItemSelected(item, e.Value);
        };
        return chk;
    }

    private void WireRowSelection(Border border, CheckBox? selChk, bool syncLabels = false, Grid? grid = null)
    {
        border.BindingContextChanged += (_, _) =>
        {
            if (syncLabels && grid is not null)
            {
                foreach (var label in grid.Children.OfType<Label>())
                    label.BindingContext = border.BindingContext;
            }
            if (selChk is not null)
            {
                _syncing = true;
                try { selChk.IsChecked = IsSelected(border.BindingContext); }
                finally { _syncing = false; }
            }
            TrackRow(border);
            ApplyRow(border);
        };
        TrackRow(border);
        ApplyRow(border);
    }

    private void TrackRow(Border border)
    {
        _rows.RemoveAll(w => !w.TryGetTarget(out _));
        if (_rows.Any(w => w.TryGetTarget(out var existing) && ReferenceEquals(existing, border)))
            return;
        _rows.Add(new WeakReference<Border>(border));
    }

    private void RefreshAllRows()
    {
        _rows.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var weak in _rows)
        {
            if (weak.TryGetTarget(out var border))
                ApplyRow(border);
        }
    }

    private void ApplyRow(Border border)
    {
        var selected = IsSelected(border.BindingContext);
        var hovered = ListRowChrome.GetIsHovered(border);
        border.BackgroundColor = ListRowChrome.Background(selected, hovered, selectionActive: SelectionMode != SelectionMode.None);
        border.Stroke = ThemeColors.Get("ListViewGridLine", ThemeColors.Get("StrokeSecondary", Colors.LightGray));

        if (border.Content is Layout layout)
        {
            foreach (var chk in layout.Children.OfType<CheckBox>().Where(c => c.ClassId == SelectionCheckBoxClassId))
            {
                if (chk.IsChecked == selected) continue;
                _syncing = true;
                try { chk.IsChecked = selected; }
                finally { _syncing = false; }
            }
        }

        IEnumerable<Label> labels = border.Content switch
        {
            Label one => new[] { one },
            Layout layout2 => layout2.Children.OfType<Label>(),
            _ => Array.Empty<Label>()
        };
        ListRowChrome.ApplyLabels(labels, selected);
    }

    private bool IsSelected(object? item) =>
        item is not null && (SelectionCheckBoxActive
            ? _multiSelected.Contains(item)
            : Equals(item, SelectedItem));

    private static string ResolveMember(object? item, string? member)
    {
        if (item is null) return string.Empty;
        if (string.IsNullOrEmpty(member)) return item.ToString() ?? string.Empty;
        var prop = item.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
        return prop?.GetValue(item)?.ToString() ?? string.Empty;
    }
}
