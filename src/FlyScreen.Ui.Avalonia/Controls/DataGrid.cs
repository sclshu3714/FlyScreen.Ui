using System.Collections;
using System.Collections.ObjectModel;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using AvaSelectionMode = Avalonia.Controls.SelectionMode;

namespace FlyScreen.Ui.Avalonia.Controls;

public enum DataGridColumnKind
{
    Text,
    CheckBox
}

public class DataGridColumnDef
{
    public string Header { get; set; } = string.Empty;
    public string Binding { get; set; } = string.Empty;
    public double Width { get; set; } = 100;
    public DataGridColumnKind Kind { get; set; } = DataGridColumnKind.Text;
    /// <summary>数据 CheckBox 列是否只读；默认 false 可勾选。</summary>
    public bool IsReadOnly { get; set; }
}

/// <summary>
/// Avalonia DataGrid：表头 + 行分割线 + 行号。
/// <see cref="SelectionMode"/> 为 Multiple/Toggle 时在行首显示选择复选框列。
/// </summary>
public class DataGrid : Border
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<DataGrid, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<bool> ShowRowNumberProperty =
        AvaloniaProperty.Register<DataGrid, bool>(nameof(ShowRowNumber));

    public static readonly StyledProperty<AvaSelectionMode> SelectionModeProperty =
        AvaloniaProperty.Register<DataGrid, AvaSelectionMode>(nameof(SelectionMode), AvaSelectionMode.Single);

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<DataGrid, object?>(nameof(SelectedItem));

    private readonly StackPanel _header = new() { Orientation = Orientation.Horizontal, MinHeight = 32 };
    private readonly Border _headerBorder = new();
    private readonly ItemsControl _list = new();
    private readonly ObservableCollection<DataGridColumnDef> _columns = new();
    private readonly List<WeakReference<Border>> _rows = new();
    private readonly HashSet<object> _selected = new(ReferenceEqualityComparer.Instance);
    private CheckBox? _headerSelectAll;
    private bool _syncing;

    public DataGrid()
    {
        _headerBorder.Child = _header;
        var root = new DockPanel();
        DockPanel.SetDock(_headerBorder, Dock.Top);
        root.Children.Add(_headerBorder);
        root.Children.Add(new ScrollViewer
        {
            Content = _list,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        });
        Child = root;

        _columns.CollectionChanged += (_, _) => Rebuild();
        AttachedToVisualTree += (_, _) =>
        {
            ThemeService.Changed += OnThemeChanged;
            ApplyChrome();
            Rebuild();
        };
        DetachedFromVisualTree += (_, _) => ThemeService.Changed -= OnThemeChanged;
    }

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public bool ShowRowNumber
    {
        get => GetValue(ShowRowNumberProperty);
        set => SetValue(ShowRowNumberProperty, value);
    }

    public AvaSelectionMode SelectionMode
    {
        get => GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public ObservableCollection<DataGridColumnDef> Columns => _columns;

    private bool IsMultiSelect =>
        SelectionMode is AvaSelectionMode.Multiple or AvaSelectionMode.Toggle;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty
            || change.Property == ShowRowNumberProperty
            || change.Property == SelectionModeProperty)
        {
            Rebuild();
        }
        else if (change.Property == SelectedItemProperty && !_syncing)
        {
            _syncing = true;
            try
            {
                _selected.Clear();
                if (change.NewValue is not null)
                    _selected.Add(change.NewValue);
                RefreshVisibleRows();
                UpdateHeaderSelectAll();
            }
            finally
            {
                _syncing = false;
            }
        }
    }

    private void OnThemeChanged(object? sender, Appearance.ApplicationTheme theme)
    {
        ApplyChrome();
        RefreshHeaderColors();
        RefreshVisibleRows();
    }

    private void ApplyChrome()
    {
        Background = Brush("FillSecondaryBrush");
        BorderBrush = Brush("StrokePrimaryBrush");
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(4);
        Padding = new Thickness(6);
        _headerBorder.Background = Brush("ListViewHeaderBackgroundBrush");
        _headerBorder.BorderBrush = Brush("ListViewGridLineBrush");
        _headerBorder.BorderThickness = new Thickness(0, 0, 0, 1);
    }

    private void RefreshHeaderColors()
    {
        var fg = Brush("ListViewHeaderForegroundBrush");
        foreach (var tb in _header.Children.OfType<TextBlock>())
            tb.Foreground = fg;
    }

    private void Rebuild()
    {
        _header.Children.Clear();
        _headerSelectAll = null;
        _rows.Clear();
        var fg = Brush("ListViewHeaderForegroundBrush");
        var showSel = IsMultiSelect;

        if (showSel)
        {
            if (IsMultiSelect)
            {
                _headerSelectAll = new CheckBox
                {
                    Width = 40,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                _headerSelectAll.IsCheckedChanged += (_, _) =>
                {
                    if (_syncing || _headerSelectAll is null) return;
                    if (_headerSelectAll.IsChecked == true) SelectAll();
                    else ClearSelection();
                };
                _header.Children.Add(_headerSelectAll);
            }
            else
            {
                _header.Children.Add(new TextBlock { Width = 40 });
            }
        }

        if (ShowRowNumber)
        {
            _header.Children.Add(new TextBlock
            {
                Text = "#",
                Width = 40,
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0),
                Foreground = fg
            });
        }

        foreach (var c in _columns)
        {
            _header.Children.Add(new TextBlock
            {
                Text = c.Header,
                Width = c.Width,
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
                Foreground = fg
            });
        }

        var columns = _columns.ToList();
        var showNum = ShowRowNumber;
        var items = Materialize(ItemsSource);
        _list.ItemsSource = items;
        _list.ItemTemplate = new FuncDataTemplate<object>((item, _) =>
        {
            var row = new Border
            {
                BorderBrush = ListRowChrome.GridLine(this),
                BorderThickness = new Thickness(0, 0, 0, 1),
                MinHeight = 44,
                Tag = item
            };
            _rows.Add(new WeakReference<Border>(row));

            var line = new StackPanel { Orientation = Orientation.Horizontal };
            CheckBox? selChk = null;
            if (showSel)
            {
                selChk = new CheckBox
                {
                    Classes = { "SelectionCheckBox" },
                    Width = 40,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsChecked = IsItemSelected(item)
                };
                selChk.IsCheckedChanged += (_, _) =>
                {
                    if (_syncing || selChk is null) return;
                    var want = selChk.IsChecked == true;
                    if (want == IsItemSelected(item)) return;
                    SetItemSelected(item, want);
                };
                line.Children.Add(selChk);
            }

            if (showNum)
            {
                var idx = items.IndexOf(item) + 1;
                line.Children.Add(new TextBlock
                {
                    Text = idx.ToString(),
                    Width = 40,
                    Margin = new Thickness(8, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = ListRowChrome.Foreground(this, selected: false)
                });
            }

            foreach (var c in columns)
            {
                if (c.Kind == DataGridColumnKind.CheckBox)
                {
                    var path = c.Binding;
                    var readOnly = c.IsReadOnly;
                    var chk = new CheckBox
                    {
                        IsChecked = ResolveBool(item, path),
                        IsEnabled = !readOnly,
                        Width = c.Width,
                        Margin = new Thickness(12, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    if (!readOnly)
                    {
                        chk.IsCheckedChanged += (_, _) =>
                        {
                            if (_syncing) return;
                            TrySetBool(item, path, chk.IsChecked == true);
                        };
                    }
                    line.Children.Add(chk);
                }
                else
                {
                    line.Children.Add(new TextBlock
                    {
                        Text = ResolveMember(item, c.Binding),
                        Width = c.Width,
                        Margin = new Thickness(12, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Foreground = ListRowChrome.Foreground(this, selected: false)
                    });
                }
            }

            row.Child = line;
            row.PointerPressed += (_, e) =>
            {
                if (e.Source is CheckBox) return;
                if (e.GetCurrentPoint(row).Properties.IsLeftButtonPressed)
                {
                    if (IsMultiSelect && e.KeyModifiers.HasFlag(KeyModifiers.Control))
                        SetItemSelected(item, !IsItemSelected(item));
                    else
                        SetItemSelected(item, true);
                }
            };
            ListRowChrome.WireHover(row, () => ApplyRowChrome(row));
            ApplyRowChrome(row);
            return row;
        }, true);

        UpdateHeaderSelectAll();
    }

    private void SetItemSelected(object? item, bool selected)
    {
        if (item is null) return;
        _syncing = true;
        try
        {
            if (IsMultiSelect)
            {
                if (selected) _selected.Add(item);
                else _selected.Remove(item);
            }
            else if (selected)
            {
                _selected.Clear();
                _selected.Add(item);
            }
            else
            {
                _selected.Remove(item);
            }

            SelectedItem = _selected.FirstOrDefault();
            RefreshVisibleRows();
            UpdateHeaderSelectAll();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void SelectAll()
    {
        if (!IsMultiSelect || ItemsSource is null) return;
        _syncing = true;
        try
        {
            _selected.Clear();
            foreach (var item in ItemsSource)
                if (item is not null) _selected.Add(item);
            SelectedItem = _selected.FirstOrDefault();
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
            _selected.Clear();
            SelectedItem = null;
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
            _headerSelectAll.IsChecked = total > 0 && _selected.Count >= total;
        }
        finally
        {
            _syncing = false;
        }
    }

    private bool IsItemSelected(object? item) =>
        item is not null && _selected.Contains(item);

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
        var selected = IsItemSelected(border.Tag);
        var hovered = ListRowChrome.GetIsHovered(border);
        border.Background = ListRowChrome.Background(this, hovered, selected);
        border.BorderBrush = ListRowChrome.GridLine(this);
        if (border.Child is not Panel panel) return;
        ListRowChrome.ApplyLabels(panel.Children.OfType<TextBlock>(), this, selected);
        foreach (var chk in panel.Children.OfType<CheckBox>())
        {
            if (chk.Classes.Contains("SelectionCheckBox"))
            {
                _syncing = true;
                try { chk.IsChecked = selected; }
                finally { _syncing = false; }
            }
        }
    }

    private static List<object?> Materialize(IEnumerable? source)
    {
        var list = new List<object?>();
        if (source is null) return list;
        foreach (var item in source) list.Add(item);
        return list;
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
        return item.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)
            ?.GetValue(item) is true;
    }

    private static void TrySetBool(object? item, string? member, bool value)
    {
        if (item is null || string.IsNullOrEmpty(member)) return;
        var prop = item.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
        if (prop is null || !prop.CanWrite) return;
        try { prop.SetValue(item, value); }
        catch { /* ignore */ }
    }

    private IBrush Brush(string key)
    {
        if (global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var v) == true
            && v is IBrush b)
            return b;
        return Brushes.Gray;
    }

    private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceEqualityComparer Instance = new();
        bool IEqualityComparer<object>.Equals(object? x, object? y) => ReferenceEquals(x, y);
        int IEqualityComparer<object>.GetHashCode(object obj) =>
            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}
