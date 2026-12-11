using System.Windows;
using System.Windows.Controls;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 默认隐藏控件焦点虚线框；需要时 <c>FocusAssist.SetShowVisual(element, true)</c> 再显示系统焦点样式。
/// 在 <see cref="Themes.ControlsDictionary"/> 加载时自动启用。
/// </summary>
public static class FocusAssist
{
    private static bool _installed;

    /// <summary>为 true 时允许显示焦点虚线框（默认 false）。</summary>
    public static readonly DependencyProperty ShowVisualProperty =
        DependencyProperty.RegisterAttached(
            "ShowVisual",
            typeof(bool),
            typeof(FocusAssist),
            new PropertyMetadata(false, OnShowVisualChanged));

    public static bool GetShowVisual(DependencyObject element) =>
        (bool)element.GetValue(ShowVisualProperty);

    public static void SetShowVisual(DependencyObject element, bool value) =>
        element.SetValue(ShowVisualProperty, value);

    /// <summary>安装全局强制：默认 FocusVisualStyle 被强制为 null。</summary>
    public static void Install()
    {
        if (_installed)
            return;
        _installed = true;

        // Control 及子类（Button/TextBox/…）样式里写的 FocusVisualStyle 也会被 coerce 掉
        FrameworkElement.FocusVisualStyleProperty.OverrideMetadata(
            typeof(Control),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.None,
                propertyChangedCallback: null,
                coerceValueCallback: CoerceFocusVisualStyle));
    }

    private static object? CoerceFocusVisualStyle(DependencyObject d, object? baseValue)
    {
        if (!GetShowVisual(d))
            return null;

        if (baseValue is not null)
            return baseValue;

        return Application.Current?.TryFindResource(SystemParameters.FocusVisualStyleKey) as Style;
    }

    private static void OnShowVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        d.CoerceValue(FrameworkElement.FocusVisualStyleProperty);
}
