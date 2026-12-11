using System.ComponentModel;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// ComboBox 行删除事件参数；在 <c>ItemDeleting</c> 中设置 <see cref="CancelEventArgs.Cancel"/> 可取消默认移除。
/// </summary>
public sealed class ComboBoxItemDeletingEventArgs : CancelEventArgs
{
    public ComboBoxItemDeletingEventArgs(object? item, int index)
    {
        Item = item;
        Index = index;
    }

    /// <summary>即将删除的数据项（Items / ItemsSource 中的对象）。</summary>
    public object? Item { get; }

    /// <summary>删除前的项索引；无法定位时为 -1。</summary>
    public int Index { get; }
}
