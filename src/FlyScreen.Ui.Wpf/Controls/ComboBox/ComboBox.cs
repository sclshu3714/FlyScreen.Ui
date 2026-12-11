using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 下拉框，对标 WPF-UI ComboBox（实心下拉浮层）。
/// 配合 <see cref="ComboBoxItem.Icon"/> 或数据项 Icon 属性，可选展示图标（列表与选中态共用）。
/// 可通过 <see cref="IsDeleteButtonVisible"/> 在下拉行右侧显示删除按钮，并触发删除事件。
/// </summary>
public class ComboBox : System.Windows.Controls.ComboBox
{
    private static DataTemplate? _entryTemplate;

    static ComboBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ComboBox),
            new FrameworkPropertyMetadata(typeof(ComboBox)));
        // 禁止默认/继承 ItemTemplate：项为 ComboBoxItem 时 WPF 会报 ignored
        ItemTemplateProperty.OverrideMetadata(typeof(ComboBox),
            new FrameworkPropertyMetadata(null, OnItemTemplateChanged));
    }

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ComboBox),
            new PropertyMetadata(new CornerRadius(6)));

    public static readonly DependencyProperty IsDeleteButtonVisibleProperty =
        DependencyProperty.Register(nameof(IsDeleteButtonVisible), typeof(bool), typeof(ComboBox),
            new PropertyMetadata(false));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>为 true 时在下拉列表每行右侧显示删除图标按钮。</summary>
    public bool IsDeleteButtonVisible
    {
        get => (bool)GetValue(IsDeleteButtonVisibleProperty);
        set => SetValue(IsDeleteButtonVisibleProperty, value);
    }

    /// <summary>点击删除按钮后、移除项前触发；设置 <c>Cancel=true</c> 可取消默认移除并自行处理业务。</summary>
    public event EventHandler<ComboBoxItemDeletingEventArgs>? ItemDeleting;

    /// <summary>项已从 Items / ItemsSource 成功移除后触发。</summary>
    public event EventHandler<ComboBoxItemDeletingEventArgs>? ItemDeleted;

    public override void OnApplyTemplate()
    {
        // 样式或外部若误设 ItemTemplate，在生成容器前清掉
        if (ItemTemplate is not null && HasOwnContainerItems())
            ClearValue(ItemTemplateProperty);

        base.OnApplyTemplate();
    }

    protected override DependencyObject GetContainerForItemOverride() => new ComboBoxItem();

    protected override bool IsItemItsOwnContainerOverride(object item) =>
        item is ComboBoxItem || item is System.Windows.Controls.ComboBoxItem;

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        // 自身即容器：绝不能带 ItemTemplate，否则每项一条 Trace 错误
        if (IsItemItsOwnContainerOverride(item))
        {
            if (ItemTemplate is not null || ItemTemplateSelector is not null)
            {
                ClearValue(ItemTemplateProperty);
                ClearValue(ItemTemplateSelectorProperty);
            }

            base.PrepareContainerForItemOverride(element, item);
            return;
        }

        base.PrepareContainerForItemOverride(element, item);

        // 数据项：未显式设 ItemTemplate 时用入口模板（文案 + 可选 Icon）
        if (ItemTemplate is not null || ItemTemplateSelector is not null)
            return;

        if (element is System.Windows.Controls.ComboBoxItem container)
            container.ContentTemplate ??= ResolveEntryTemplate();
    }

    /// <summary>由行内删除按钮调用：触发事件并在未取消时移除对应项。</summary>
    internal void RequestDeleteFromContainer(System.Windows.Controls.ComboBoxItem container)
    {
        var item = ItemContainerGenerator.ItemFromContainer(container);
        if (ReferenceEquals(item, DependencyProperty.UnsetValue) || item is null)
            item = container;

        var index = Items.IndexOf(item);
        RequestDeleteItem(item, index);
    }

    /// <summary>删除指定项：先 <see cref="ItemDeleting"/>，未取消则尝试移除，成功后 <see cref="ItemDeleted"/>。</summary>
    public bool RequestDeleteItem(object? item, int index = -1)
    {
        if (index < 0 && item is not null)
            index = Items.IndexOf(item);

        var args = new ComboBoxItemDeletingEventArgs(item, index);
        ItemDeleting?.Invoke(this, args);
        if (args.Cancel)
            return false;

        if (!TryRemoveItem(item, index))
            return false;

        ItemDeleted?.Invoke(this, new ComboBoxItemDeletingEventArgs(item, index));
        return true;
    }

    private bool TryRemoveItem(object? item, int index)
    {
        if (ItemsSource is IList { IsReadOnly: false } list)
        {
            var removeIndex = index;
            if (removeIndex < 0 || removeIndex >= list.Count || !Equals(list[removeIndex], item))
                removeIndex = IndexOfInList(list, item);

            if (removeIndex < 0)
                return false;

            var selected = SelectedIndex;
            list.RemoveAt(removeIndex);
            if (selected == removeIndex)
                SelectedIndex = list.Count == 0 ? -1 : Math.Min(removeIndex, list.Count - 1);
            else if (selected > removeIndex)
                SelectedIndex = selected - 1;
            return true;
        }

        if (ItemsSource is not null)
            return false;

        if (index < 0 || index >= Items.Count)
        {
            if (item is null)
                return false;
            index = Items.IndexOf(item);
        }

        if (index < 0 || index >= Items.Count)
            return false;

        var selectedIndex = SelectedIndex;
        Items.RemoveAt(index);
        if (selectedIndex == index)
            SelectedIndex = Items.Count == 0 ? -1 : Math.Min(index, Items.Count - 1);
        else if (selectedIndex > index)
            SelectedIndex = selectedIndex - 1;
        return true;
    }

    private static int IndexOfInList(IList list, object? item)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (Equals(list[i], item))
                return i;
        }

        return -1;
    }

    private bool HasOwnContainerItems()
    {
        foreach (var item in Items)
        {
            if (IsItemItsOwnContainerOverride(item))
                return true;
        }

        return false;
    }

    private DataTemplate? ResolveEntryTemplate()
    {
        if (_entryTemplate is not null)
            return _entryTemplate;
        _entryTemplate = TryFindResource("FlyComboBoxEntryTemplate") as DataTemplate;
        return _entryTemplate;
    }

    private static void OnItemTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBox combo || e.NewValue is null)
            return;
        // 当前项已是 ComboBoxItem 时自动撤掉，避免 Trace 错误
        if (combo.HasOwnContainerItems())
            combo.ClearValue(ItemTemplateProperty);
    }
}
