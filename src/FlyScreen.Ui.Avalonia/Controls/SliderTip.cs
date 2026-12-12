using Avalonia;
using Avalonia.Controls;
using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 滑块数值气泡附加属性（参照 HandyControl TipElement）。
/// 挂在 <see cref="Slider"/> 上：<c>SliderTip.IsVisible="True"</c>。
/// </summary>
public static class SliderTip
{
    /// <summary>气泡是否可见（默认 False，指针悬停 Thumb 时显示）。</summary>
    public static readonly AttachedProperty<bool> IsVisibleProperty =
        AvaloniaProperty.RegisterAttached<Control, Control, bool>("IsVisible");

    /// <summary>气泡相对 Thumb 的方位。</summary>
    public static readonly AttachedProperty<SliderPlacement> PlacementProperty =
        AvaloniaProperty.RegisterAttached<Control, Control, SliderPlacement>("Placement", SliderPlacement.Top);

    /// <summary>数值格式化串（默认 "#0"）。</summary>
    public static readonly AttachedProperty<string> StringFormatProperty =
        AvaloniaProperty.RegisterAttached<Control, Control, string>("StringFormat", "#0");

    public static void SetIsVisible(Control element, bool value) => element.SetValue(IsVisibleProperty, value);

    public static bool GetIsVisible(Control element) => element.GetValue(IsVisibleProperty);

    public static void SetPlacement(Control element, SliderPlacement value) => element.SetValue(PlacementProperty, value);

    public static SliderPlacement GetPlacement(Control element) => element.GetValue(PlacementProperty);

    public static void SetStringFormat(Control element, string value) => element.SetValue(StringFormatProperty, value);

    public static string GetStringFormat(Control element) => element.GetValue(StringFormatProperty);
}
