using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 默认隐藏焦点装饰（虚线框）；需要时 <c>FocusAssist.SetShowVisual(element, true)</c>。
/// </summary>
public static class FocusAssist
{
    public static readonly AttachedProperty<bool> ShowVisualProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("ShowVisual", typeof(FocusAssist));

    static FocusAssist()
    {
        ShowVisualProperty.Changed.AddClassHandler<Control>(OnShowVisualChanged);
    }

    public static bool GetShowVisual(AvaloniaObject element) =>
        element.GetValue(ShowVisualProperty);

    public static void SetShowVisual(AvaloniaObject element, bool value) =>
        element.SetValue(ShowVisualProperty, value);

    /// <summary>按当前 ShowVisual 刷新 FocusAdorner（默认 null）。</summary>
    public static void Apply(Control control)
    {
        if (GetShowVisual(control))
            control.ClearValue(Control.FocusAdornerProperty);
        else
            control.FocusAdorner = null;
    }

    private static void OnShowVisualChanged(Control control, AvaloniaPropertyChangedEventArgs e) =>
        Apply(control);
}
