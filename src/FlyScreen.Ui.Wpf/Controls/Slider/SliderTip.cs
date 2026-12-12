using System.Windows;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 滑块数值气泡附加属性（参照 HandyControl TipElement）。
/// 挂在 <see cref="Slider"/> 上：<c>fui:SliderTip.Visibility="Visible"</c>。
/// </summary>
public static class SliderTip
{
    /// <summary>气泡是否可见（默认 Collapsed，悬停/拖拽 Thumb 时显示）。</summary>
    public static readonly DependencyProperty VisibilityProperty =
        DependencyProperty.RegisterAttached(
            "Visibility",
            typeof(Visibility),
            typeof(SliderTip),
            new PropertyMetadata(Visibility.Collapsed));

    /// <summary>气泡相对 Thumb 的方位。</summary>
    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.RegisterAttached(
            "Placement",
            typeof(SliderPlacement),
            typeof(SliderTip),
            new PropertyMetadata(SliderPlacement.Top));

    /// <summary>数值格式化串（默认 "#0"）。</summary>
    public static readonly DependencyProperty StringFormatProperty =
        DependencyProperty.RegisterAttached(
            "StringFormat",
            typeof(string),
            typeof(SliderTip),
            new PropertyMetadata("#0"));

    public static Visibility GetVisibility(DependencyObject obj) => (Visibility)obj.GetValue(VisibilityProperty);

    public static void SetVisibility(DependencyObject obj, Visibility value) => obj.SetValue(VisibilityProperty, value);

    public static SliderPlacement GetPlacement(DependencyObject obj) => (SliderPlacement)obj.GetValue(PlacementProperty);

    public static void SetPlacement(DependencyObject obj, SliderPlacement value) => obj.SetValue(PlacementProperty, value);

    public static string GetStringFormat(DependencyObject obj) => (string)obj.GetValue(StringFormatProperty);

    public static void SetStringFormat(DependencyObject obj, string value) => obj.SetValue(StringFormatProperty, value);
}
