using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using FlyScreen.Ui.Contracts;
using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>开关，对标 WPF ToggleSwitch。</summary>
public class ToggleSwitch : global::Avalonia.Controls.ToggleSwitch
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.ToggleSwitch);
}

/// <summary>复选框，对标 WPF CheckBox。</summary>
public class CheckBox : global::Avalonia.Controls.CheckBox
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.CheckBox);

    public CheckBox()
    {
        MinHeight = 32;
    }
}

/// <summary>带圆角外观的下拉框；支持行内删除按钮与删除事件。</summary>
public class ComboBox : global::Avalonia.Controls.ComboBox
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.ComboBox);

    public static readonly StyledProperty<bool> IsDeleteButtonVisibleProperty =
        AvaloniaProperty.Register<ComboBox, bool>(nameof(IsDeleteButtonVisible));

    public ComboBox()
    {
        MinHeight = 32;
        CornerRadius = new CornerRadius(6);
    }

    /// <summary>为 true 时在下拉列表每行右侧显示删除图标按钮。</summary>
    public bool IsDeleteButtonVisible
    {
        get => GetValue(IsDeleteButtonVisibleProperty);
        set => SetValue(IsDeleteButtonVisibleProperty, value);
    }

    /// <summary>点击删除按钮后、移除项前触发；设置 <c>Cancel=true</c> 可取消默认移除并自行处理业务。</summary>
    public event EventHandler<ComboBoxItemDeletingEventArgs>? ItemDeleting;

    /// <summary>项已从 Items / ItemsSource 成功移除后触发。</summary>
    public event EventHandler<ComboBoxItemDeletingEventArgs>? ItemDeleted;

    protected override global::Avalonia.Controls.Control CreateContainerForItemOverride(
        object? item,
        int index,
        object? recycleKey) => new ComboBoxItem();

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        EnsureItemContainerTheme();
    }

    private void EnsureItemContainerTheme()
    {
        // Fluent ComboBox 会设置系统 ItemContainerTheme；改为我们的项主题以承载删除按钮
        ControlTheme? theme = null;
        if (this.TryFindResource("FlyComboBoxItem", out var local) && local is ControlTheme localTheme)
            theme = localTheme;
        else if (Application.Current?.TryGetResource("FlyComboBoxItem", ActualThemeVariant, out var app) == true
                 && app is ControlTheme appTheme)
            theme = appTheme;

        if (theme is not null)
            SetCurrentValue(ItemContainerThemeProperty, theme);
    }

    /// <summary>由行内删除按钮调用：触发事件并在未取消时移除对应项。</summary>
    internal void RequestDeleteFromContainer(ComboBoxItem container)
    {
        var fromContainer = ItemFromContainer(container);
        var item = fromContainer ?? container;
        var index = IndexFromContainer(container);
        if (index < 0 && item is not null)
            index = Items.IndexOf(item);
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
}

/// <summary>带可选图标的下拉项；支持行内删除按钮。</summary>
public class ComboBoxItem : global::Avalonia.Controls.ComboBoxItem, IIconControl
{
    private global::Avalonia.Controls.Button? _deleteButton;

    protected override Type StyleKeyOverride => typeof(ComboBoxItem);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<ComboBoxItem, object?>(nameof(Icon));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_deleteButton is not null)
            _deleteButton.Click -= OnDeleteClick;

        base.OnApplyTemplate(e);

        _deleteButton = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_DeleteButton");
        if (_deleteButton is not null)
            _deleteButton.Click += OnDeleteClick;
    }

    private void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        this.FindAncestorOfType<ComboBox>()?.RequestDeleteFromContainer(this);
    }
}
