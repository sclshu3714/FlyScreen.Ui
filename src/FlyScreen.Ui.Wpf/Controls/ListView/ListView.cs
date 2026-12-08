using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 列表视图。严格 HandyControl ListView：卡片行 + GridView 表头；色板走 FlyScreen 主题。
/// 多选时表头提供全选复选框，与行首选择列对齐。
/// </summary>
public class ListView : System.Windows.Controls.ListView
{
    private CheckBox? _selectAllCheckBox;
    private bool _syncingSelectAll;

    static ListView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ListView),
            new FrameworkPropertyMetadata(typeof(ListView)));
    }

    public ListView()
    {
        Loaded += (_, _) => HookSelectAll();
    }

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ListView),
            new FrameworkPropertyMetadata(new CornerRadius(4)));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // PART_SelectAllCheckBox 在 ScrollViewer 子模板内，Loaded 后再挂接
        Dispatcher.BeginInvoke(HookSelectAll, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        UpdateSelectAllState();
    }

    protected override DependencyObject GetContainerForItemOverride() => new ListViewItem();

    protected override bool IsItemItsOwnContainerOverride(object item) => item is ListViewItem;

    private void HookSelectAll()
    {
        var box = FindVisualChild<CheckBox>(this, "PART_SelectAllCheckBox");
        if (ReferenceEquals(box, _selectAllCheckBox)) return;
        DetachSelectAll();
        _selectAllCheckBox = box;
        if (_selectAllCheckBox is null) return;
        _selectAllCheckBox.Checked += OnSelectAllChecked;
        _selectAllCheckBox.Unchecked += OnSelectAllUnchecked;
        UpdateSelectAllState();
    }

    private void OnSelectAllChecked(object sender, RoutedEventArgs e)
    {
        if (_syncingSelectAll || SelectionMode == SelectionMode.Single) return;
        SelectAll();
    }

    private void OnSelectAllUnchecked(object sender, RoutedEventArgs e)
    {
        if (_syncingSelectAll) return;
        UnselectAll();
    }

    private void UpdateSelectAllState()
    {
        if (_selectAllCheckBox is null) return;
        _syncingSelectAll = true;
        try
        {
            var total = Items?.Count ?? 0;
            _selectAllCheckBox.IsChecked = total > 0 && SelectedItems.Count >= total;
        }
        finally
        {
            _syncingSelectAll = false;
        }
    }

    private void DetachSelectAll()
    {
        if (_selectAllCheckBox is null) return;
        _selectAllCheckBox.Checked -= OnSelectAllChecked;
        _selectAllCheckBox.Unchecked -= OnSelectAllUnchecked;
        _selectAllCheckBox = null;
    }

    private static T? FindVisualChild<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T fe && fe.Name == name)
                return fe;
            var nested = FindVisualChild<T>(child, name);
            if (nested is not null) return nested;
        }
        return null;
    }
}
