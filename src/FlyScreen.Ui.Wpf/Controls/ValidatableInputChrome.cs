using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

internal static class ValidatableInputChrome
{
    public static Brush ResolveDangerBrush(FrameworkElement element) =>
        element.TryFindResource("DangerBrush") as Brush
        ?? element.TryFindResource("Danger") as Brush
        ?? Brushes.Red;

    public static void ApplyBorderBrush(FrameworkElement element, bool hasError, ref Brush? defaultBrush)
    {
        if (element is System.Windows.Controls.Border border)
        {
            defaultBrush ??= border.BorderBrush;
            border.BorderBrush = hasError ? ResolveDangerBrush(element) : defaultBrush;
            return;
        }

        if (element is System.Windows.Controls.Control control)
        {
            defaultBrush ??= control.BorderBrush;
            control.BorderBrush = hasError ? ResolveDangerBrush(element) : defaultBrush;
        }
    }
}