namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 默认关闭平台焦点虚线框；需要时 <c>FocusAssist.SetShowVisual(view, true)</c>。
/// </summary>
public static class FocusAssist
{
    public static readonly BindableProperty ShowVisualProperty =
        BindableProperty.CreateAttached(
            "ShowVisual",
            typeof(bool),
            typeof(FocusAssist),
            false,
            propertyChanged: OnShowVisualChanged);

    public static bool GetShowVisual(BindableObject element) =>
        (bool)element.GetValue(ShowVisualProperty);

    public static void SetShowVisual(BindableObject element, bool value) =>
        element.SetValue(ShowVisualProperty, value);

    /// <summary>挂到输入控件：Handler 就绪后按 ShowVisual 同步平台焦点框。</summary>
    public static void Track(VisualElement element)
    {
        element.HandlerChanged += (_, _) => Apply(element);
        if (element.Handler is not null)
            Apply(element);
    }

    public static void Apply(VisualElement element)
    {
        var show = GetShowVisual(element);
        SuppressPlatformFocusVisual(element.Handler?.PlatformView, show);
    }

    private static void OnShowVisualChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is VisualElement ve)
            Apply(ve);
    }

    private static void SuppressPlatformFocusVisual(object? platformView, bool showVisual)
    {
        if (platformView is null)
            return;

        var t = platformView.GetType();
        // WinUI Control.UseSystemFocusVisuals
        try
        {
            var prop = t.GetProperty("UseSystemFocusVisuals");
            if (prop?.PropertyType == typeof(bool) && prop.CanWrite)
                prop.SetValue(platformView, showVisual);
        }
        catch
        {
            // 平台差异忽略
        }
    }
}
