using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>Avalonia ListView：HandyControl 卡片行；Columns 非空时显示表头多列。</summary>
public class ListView : global::Avalonia.Controls.ListBox
{
    public static readonly new StyledProperty<CornerRadius> CornerRadiusProperty =
        AvaloniaProperty.Register<ListView, CornerRadius>(nameof(CornerRadius), new CornerRadius(4));

    private readonly ObservableCollection<GridViewColumn> _columns = new();
    private global::Avalonia.Controls.StackPanel? _headerRow;
    private CheckBox? _headerSelectAll;
    private bool _syncingHeader;

    public ListView()
    {
        _columns.CollectionChanged += OnColumnsChanged;
        SelectionMode = global::Avalonia.Controls.SelectionMode.Single;
        SelectionChanged += (_, _) => UpdateHeaderSelectAll();
        AttachedToVisualTree += (_, _) => ThemeService.Changed += OnThemeChanged;
        DetachedFromVisualTree += (_, _) => ThemeService.Changed -= OnThemeChanged;
    }

    private bool SelectionCheckBoxActive =>
        SelectionMode is global::Avalonia.Controls.SelectionMode.Multiple
            or global::Avalonia.Controls.SelectionMode.Toggle;

    private void OnThemeChanged(object? sender, Appearance.ApplicationTheme theme)
    {
        // 表头单元格用代码刷，需随主题刷新；行容器走 ControlTheme DynamicResource
        RebuildHeader();
    }

    public new CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public ObservableCollection<GridViewColumn> Columns => _columns;

    protected override global::Avalonia.Controls.Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        new ListViewItem();

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return item is not ListViewItem;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _headerRow = e.NameScope.Find("PART_Header") as global::Avalonia.Controls.StackPanel;
        RebuildHeader();
        ApplyItemTemplate();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectionModeProperty)
        {
            RebuildHeader();
            ApplyItemTemplate();
        }
    }

    private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildHeader();
        ApplyItemTemplate();
    }

    private void RebuildHeader()
    {
        if (_headerRow is null) return;
        _headerRow.Children.Clear();
        _headerSelectAll = null;
        _headerRow.IsVisible = _columns.Count > 0 || SelectionCheckBoxActive;
        if (_columns.Count == 0 && !SelectionCheckBoxActive) return;

        if (SelectionCheckBoxActive)
        {
            _headerSelectAll = new CheckBox
            {
                Width = 40,
                Margin = new Thickness(6, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _headerSelectAll.IsCheckedChanged += (_, _) =>
            {
                if (_syncingHeader || _headerSelectAll is null) return;
                if (_headerSelectAll.IsChecked == true) SelectAllItems();
                else SelectedItems?.Clear();
            };
            _headerRow.Children.Add(_headerSelectAll);
            UpdateHeaderSelectAll();
        }

        foreach (var col in _columns)
        {
            _headerRow.Children.Add(new global::Avalonia.Controls.Border
            {
                Width = col.Width,
                Padding = new Thickness(12, 8),
                Background = Brush("ListViewHeaderBackgroundBrush"),
                Child = new global::Avalonia.Controls.TextBlock
                {
                    Text = col.Header ?? string.Empty,
                    FontWeight = FontWeight.SemiBold,
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = Brush("ListViewHeaderForegroundBrush")
                }
            });
        }
    }

    private void SelectAllItems()
    {
        if (ItemsSource is null) return;
        SelectedItems?.Clear();
        foreach (var item in ItemsSource)
            SelectedItems?.Add(item);
    }

    private void UpdateHeaderSelectAll()
    {
        if (_headerSelectAll is null) return;
        _syncingHeader = true;
        try
        {
            var total = ItemsSource is IEnumerable e ? e.Cast<object>().Count() : 0;
            var selected = SelectedItems?.Count ?? 0;
            _headerSelectAll.IsChecked = total > 0 && selected >= total;
        }
        finally
        {
            _syncingHeader = false;
        }
    }

    private void ApplyItemTemplate()
    {
        var showSel = SelectionCheckBoxActive;
        if (_columns.Count == 0 && !showSel)
        {
            ItemTemplate = null;
            return;
        }

        var columns = _columns.ToList();
        ItemTemplate = new FuncDataTemplate<object>((item, _) =>
        {
            // 选择复选框在 ListViewItem 模板中，与表头 40 宽占位对齐
            var row = new global::Avalonia.Controls.StackPanel { Orientation = Orientation.Horizontal };
            foreach (var col in columns)
            {
                row.Children.Add(new global::Avalonia.Controls.Border
                {
                    Width = col.Width,
                    Padding = new Thickness(12, 8),
                    Child = new global::Avalonia.Controls.TextBlock
                    {
                        Text = ResolveMember(item, col.DisplayMember),
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    }
                });
            }
            return row;
        }, true);
    }

    private static string ResolveMember(object? item, string? member)
    {
        if (item is null) return string.Empty;
        if (string.IsNullOrEmpty(member)) return item.ToString() ?? string.Empty;
        return item.GetType().GetProperty(member)?.GetValue(item)?.ToString() ?? string.Empty;
    }

    private IBrush Brush(string key)
    {
        if (global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var v) == true
            && v is IBrush b)
            return b;
        return Brushes.Gray;
    }
}
