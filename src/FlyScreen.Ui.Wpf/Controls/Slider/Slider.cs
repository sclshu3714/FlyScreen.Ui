using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 通用滑块，参照 HandyControl Slider：轨道、18px 白色圆形 Thumb、Accent 已选段，
/// 支持刻度条、禁用半透明与 <see cref="SliderTip"/> 数值气泡。
/// 继承原生 <see cref="global::System.Windows.Controls.Slider"/>。
/// </summary>
public class Slider : global::System.Windows.Controls.Slider
{
    static Slider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Slider),
            new FrameworkPropertyMetadata(typeof(Slider)));
    }

    /// <summary>已选段（Thumb 左侧）填充色；色相色谱轨可设为透明以露出轨道渐变。</summary>
    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush), typeof(Slider),
            new FrameworkPropertyMetadata(Brushes.DodgerBlue));

    public Brush SelectionBrush
    {
        get => (Brush)GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    public Slider()
    {
        Minimum = 0;
        Maximum = 100;
        IsMoveToPointEnabled = true;
        Focusable = false;
    }
}
