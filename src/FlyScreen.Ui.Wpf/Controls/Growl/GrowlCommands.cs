using System.Windows.Input;

namespace FlyScreen.Ui.Controls;

public static class GrowlCommands
{
    public static readonly RoutedUICommand Close = new(nameof(Close), nameof(Close), typeof(GrowlCommands));
    public static readonly RoutedUICommand Confirm = new(nameof(Confirm), nameof(Confirm), typeof(GrowlCommands));
    public static readonly RoutedUICommand Cancel = new(nameof(Cancel), nameof(Cancel), typeof(GrowlCommands));
}
