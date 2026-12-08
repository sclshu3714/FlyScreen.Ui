using System.Collections;
using System.Collections.ObjectModel;
using System.Reflection;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

public enum DataGridColumnKind
{
    Text,
    CheckBox
}

public class DataGridColumn
{
    public string Header { get; set; } = string.Empty;
    public string Binding { get; set; } = string.Empty;
    public double Width { get; set; } = 100;
    public DataGridColumnKind Kind { get; set; } = DataGridColumnKind.Text;
    /// <summary>数据 CheckBox 列是否只读；默认 false 可勾选。</summary>
    public bool IsReadOnly { get; set; }
}

/// <summary>
/// MAUI DataGrid：表头 + 行分割线 + 可选行号。
/// 多选时行内自绘选择列（CollectionView 保持 None，避免 WinUI 预留勾选槽错位）。
/// </summary>
public class DataGrid : Border
{
    public static readonly BindableProperty ItemsSourceProperty =
        BindableProperty.Create(nameof(ItemsSource), typeof(IEnumerable), typeof(DataGrid),
            propertyChanged: OnStructureChanged);

    public static readonly BindableProperty ShowRowNumberProperty =
        BindableProperty.Create(nameof(ShowRowNumber), typeof(bool), typeof(DataGrid), false,
            propertyChanged: OnStructureChanged);

    public static readonly BindableProperty SelectionModeProperty =
        BindableProperty.Create(nameof(SelectionMode), typeof(SelectionMode), typeof(DataGrid),
            SelectionMode.Single, propertyChanged: OnSelectionModeChanged);

    public static readonly BindableProperty SelectedItemProperty =
        BindableProperty.Create(nameof(SelectedItem), typeof(object), typeof(DataGrid),
            defaultBindingMode: BindingMode.TwoWay, propertyChanged: OnSelectedItemChanged);

    public static readonly BindableProperty SelectedItemsProperty =
        BindableProperty.Create(nameof(SelectedItems), typeof(IList), typeof(DataGrid),
            defaultBindingMode: BindingMode.TwoWay);

    private const double SelectionColumnWidth = 44;

    private readonly Grid _header = new();
    private readonly Border _headerHost = new() { StrokeThickness = 0 };
    private readonly CollectionView _list = new();
    private readonly ObservableCollection<DataGridColumn> _columns = new();
    private readonly List<WeakReference<Border>> _rows = new();
    private readonly List<object> _multiSelected = new();
    private CheckBox? _headerSelectAll;
    private bool _syncing;

    private bool SelectionCheckBoxActive => SelectionMode == SelectionMode.Multiple;

    public DataGrid()
    {
        StrokeThickness = 1;
        Padding = new Thickness(6);
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(4) };
        _headerHost.Content = _header;
        var root = new VerticalStackLayout { Spacing = 0 };
        root.Children.Add(_headerHost);
        root.Children.Add(_list);
        Content = root;

        _list.SelectionChanged += OnCollectionSelectionChanged;
        _columns.CollectionChanged += (_, _) => Rebuild();
        ThemeService.Changed += (_, _) =>
        {
            ApplyChrome();
            RebuildHeaderOnly();
            RefreshVisibleRows();
        };
        ApplyChrome();
        SyncListSelectionMode();
    }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public bool ShowRowNumber
    {
        get => (bool)GetValue(ShowRowNumberProperty);
        set => SetValue(ShowRowNumberProperty, value);
    }

    public SelectionMode SelectionMode
    {
        get => (SelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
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

    public ObservableCollection<DataGridColumn> Columns => _columns;

    private static void OnStructureChanged(BindableObject b, object o, object n)
    {
        if (b is DataGrid g)
        {
            g.SyncListSelectionMode();
            g.Rebuild();
        }
    }

    private static void OnSelectionModeChanged(BindableObject b, object o, object n)
    {
        if (b is not DataGrid g) return;
        g.SyncListSelectionMode();
        if (g.SelectionMode == SelectionMode.None)
        {
            g.SelectedItem = null;
            g.SelectedItems = null;
        }
        g.Rebuild();
    }

    private static void OnSelectedItemChanged(BindableObject b, object o, object n)
    {
        if (b is not DataGrid { _syncing: false } g) return;
        g._syncing = true;
        if (!g.SelectionCheckBoxActive)
            g._list.SelectedItem = n;
        g._syncing = false;
        g.RefreshVisibleRows();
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

    private void ApplyChrome()
    {
        Stroke = ThemeColors.Get("StrokePrimary", Colors.Gray);
        BackgroundColor = ThemeColors.Get("FillSecondary", ThemeColors.Get("CardBackground", Colors.White));
        _headerHost.BackgroundColor = ThemeColors.Get("ListViewHeaderBackground", ThemeColors.Get("Layer", Colors.White));
        _headerHost.Stroke = ThemeColors.Get("ListViewGridLine", ThemeColors.Get("StrokeSecondary", Colors.LightGray));
        _headerHost.StrokeThickness = 1;
    }

    private void RebuildHeaderOnly()
    {
        foreach (var child in _header.Children.OfType<Label>())
            child.TextColor = ThemeColors.Get("ListViewHeaderForeground", ThemeColors.Get("TextPrimary", Colors.Black));
    }

    private void Rebuild()
    {
        _header.Children.Clear();
        _header.ColumnDefinitions.Clear();
        _headerSelectAll = null;
        var col = 0;

        // 选择 | # | 数据列 —— 行内自绘选择列；表头勿加水平 Padding，否则 40 宽会被裁切
        if (SelectionCheckBoxActive)
        {
            _header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SelectionColumnWidth) });
            _headerSelectAll = CreateHeaderSelectAllCheckBox();
            Grid.SetColumn(_headerSelectAll, col++);
            _header.Children.Add(_headerSelectAll);
        }

        if (ShowRowNumber)
        {
            _header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            var num = HeaderLabel("#", 40);
            Grid.SetColumn(num, col++);
            _header.Children.Add(num);
        }

        foreach (var c in _columns)
        {
            _header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(c.Width) });
            var label = HeaderLabel(c.Header, c.Width);
            Grid.SetColumn(label, col++);
            _header.Children.Add(label);
        }

        var columns = _columns.ToList();
        var showNum = ShowRowNumber;
        var showSel = SelectionCheckBoxActive;
        _list.ItemTemplate = new DataTemplate(() => BuildRow(columns, showNum, showSel));
        _list.ItemsSource = ItemsSource;
        UpdateHeaderSelectAll();
    }

    private CheckBox CreateHeaderSelectAllCheckBox()
    {
        var chk = new CheckBox
        {
            ClassId = ListView.SelectionCheckBoxClassId,
            WidthRequest = SelectionColumnWidth,
            MinimumWidthRequest = SelectionColumnWidth,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0)
        };
        chk.CheckedChanged += OnHeaderSelectAllChanged;
        return chk;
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
            RefreshVisibleRows();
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
            RefreshVisibleRows();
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

    private void OnCollectionSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncing || SelectionCheckBoxActive) return;
        _syncing = true;
        SelectedItem = _list.SelectedItem;
        SelectedItems = null;
        _syncing = false;
        RefreshVisibleRows();
    }

    private void PublishMultiSelection()
    {
        SelectedItem = _multiSelected.FirstOrDefault();
        SelectedItems = _multiSelected.ToArray();
    }

    private bool IsItemSelected(object? item) =>
        item is not null && (SelectionCheckBoxActive
            ? _multiSelected.Contains(item)
            : Equals(item, SelectedItem));

    private void RefreshVisibleRows()
    {
        _rows.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var weak in _rows)
        {
            if (weak.TryGetTarget(out var border))
                ApplyRowChrome(border);
        }
    }

    private void ApplyRowChrome(Border border)
    {
        var selected = IsItemSelected(border.BindingContext);
        var hovered = ListRowChrome.GetIsHovered(border);
        border.BackgroundColor = ListRowChrome.Background(selected, hovered, selectionActive: SelectionMode != SelectionMode.None);
        border.Stroke = ThemeColors.Get("ListViewGridLine", ThemeColors.Get("StrokeSecondary", Colors.LightGray));
        if (border.Content is not Layout layout) return;
        foreach (var label in layout.Children.OfType<Label>())
            label.TextColor = ListRowChrome.Foreground(selected);
        foreach (var chk in layout.Children.OfType<CheckBox>().Where(c => c.ClassId == ListView.SelectionCheckBoxClassId))
        {
            if (chk.IsChecked == selected) continue;
            _syncing = true;
            try { chk.IsChecked = selected; }
            finally { _syncing = false; }
        }
    }

    private static Label HeaderLabel(string text, double width) => new()
    {
        Text = text,
        WidthRequest = width,
        FontAttributes = FontAttributes.Bold,
        FontSize = 12,
        TextColor = ThemeColors.Get("ListViewHeaderForeground", ThemeColors.Get("TextPrimary")),
        Padding = new Thickness(12, 8),
        VerticalTextAlignment = TextAlignment.Center
    };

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
            RefreshVisibleRows();
            UpdateHeaderSelectAll();
        }
        finally
        {
            _syncing = false;
        }
    }

    private View BuildRow(IReadOnlyList<DataGridColumn> columns, bool showNum, bool showSel)
    {
        var grid = new Grid();
        var border = new Border
        {
            Stroke = ThemeColors.Get("ListViewGridLine", ThemeColors.Get("StrokeSecondary", Colors.LightGray)),
            StrokeThickness = 1,
            MinimumHeightRequest = 44,
            Padding = new Thickness(0),
            Content = grid
        };
        border.BindingContextChanged += (_, _) =>
        {
            _rows.RemoveAll(w => !w.TryGetTarget(out _));
            if (!_rows.Any(w => w.TryGetTarget(out var existing) && ReferenceEquals(existing, border)))
                _rows.Add(new WeakReference<Border>(border));
            ApplyRowChrome(border);
        };
        ListRowChrome.WireHover(border, () => ApplyRowChrome(border));
        ApplyRowChrome(border);

        var col = 0;
        if (showSel)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SelectionColumnWidth) });
            var selChk = new CheckBox
            {
                ClassId = ListView.SelectionCheckBoxClassId,
                WidthRequest = SelectionColumnWidth,
                MinimumWidthRequest = SelectionColumnWidth,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(0)
            };
            selChk.CheckedChanged += (_, e) =>
            {
                if (_syncing) return;
                SetItemSelected(border.BindingContext, e.Value);
            };
            border.BindingContextChanged += (_, _) =>
            {
                _syncing = true;
                try { selChk.IsChecked = IsItemSelected(border.BindingContext); }
                finally { _syncing = false; }
            };
            Grid.SetColumn(selChk, col++);
            grid.Children.Add(selChk);
        }

        if (showNum)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            var idx = new Label
            {
                Padding = new Thickness(8, 0),
                VerticalTextAlignment = TextAlignment.Center,
                TextColor = ThemeColors.Get("TextSecondary", ThemeColors.Get("TextPrimary"))
            };
            border.BindingContextChanged += (_, _) =>
            {
                if (ItemsSource is IEnumerable list)
                {
                    var i = 0;
                    foreach (var item in list)
                    {
                        if (Equals(item, border.BindingContext))
                        {
                            idx.Text = (i + 1).ToString();
                            break;
                        }
                        i++;
                    }
                }
            };
            Grid.SetColumn(idx, col++);
            grid.Children.Add(idx);
        }

        foreach (var c in columns)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(c.Width) });
            View cell;
            if (c.Kind == DataGridColumnKind.CheckBox)
            {
                var path = c.Binding;
                var readOnly = c.IsReadOnly;
                var chk = new CheckBox
                {
                    IsEnabled = !readOnly,
                    VerticalOptions = LayoutOptions.Center
                };
                border.BindingContextChanged += (_, _) =>
                {
                    _syncing = true;
                    try
                    {
                        chk.BindingContext = border.BindingContext;
                        chk.IsChecked = ResolveBool(border.BindingContext, path);
                    }
                    finally { _syncing = false; }
                };
                if (!readOnly)
                {
                    chk.CheckedChanged += (_, e) =>
                    {
                        if (_syncing) return;
                        TrySetBool(border.BindingContext, path, e.Value);
                    };
                }
                cell = chk;
            }
            else
            {
                var label = new Label
                {
                    Padding = new Thickness(12, 8),
                    VerticalTextAlignment = TextAlignment.Center,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    TextColor = ThemeColors.Get("TextPrimary")
                };
                var path = c.Binding;
                border.BindingContextChanged += (_, _) =>
                    label.Text = ResolveMember(border.BindingContext, path);
                cell = label;
            }
            Grid.SetColumn(cell, col++);
            grid.Children.Add(cell);
        }

        return border;
    }

    private static string ResolveMember(object? item, string? member)
    {
        if (item is null) return string.Empty;
        if (string.IsNullOrEmpty(member)) return item.ToString() ?? string.Empty;
        return item.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)
            ?.GetValue(item)?.ToString() ?? string.Empty;
    }

    private static bool ResolveBool(object? item, string? member)
    {
        if (item is null || string.IsNullOrEmpty(member)) return false;
        var v = item.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)
            ?.GetValue(item);
        return v is true;
    }

    private static void TrySetBool(object? item, string? member, bool value)
    {
        if (item is null || string.IsNullOrEmpty(member)) return;
        var prop = item.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
        if (prop is null || !prop.CanWrite) return;
        try { prop.SetValue(item, value); }
        catch { /* init-only / 只读忽略 */ }
    }
}
