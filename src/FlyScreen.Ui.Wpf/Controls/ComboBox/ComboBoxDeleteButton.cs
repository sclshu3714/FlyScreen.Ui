using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

/// <summary>ComboBox 行内删除按钮：点击时通知所属 <see cref="ComboBox"/>，并阻止选中/关下拉。</summary>
public sealed class ComboBoxDeleteButton : System.Windows.Controls.Button
{
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        // Handled 后不会再走 Button.Click；在此直接删除，并阻止项选中/关下拉
        e.Handled = true;
        var container = FindAncestor<System.Windows.Controls.ComboBoxItem>(this);
        if (container is null)
            return;

        var combo = FindAncestor<ComboBox>(this)
                    ?? ItemsControl.ItemsControlFromItemContainer(container) as ComboBox;
        combo?.RequestDeleteFromContainer(container);
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}
