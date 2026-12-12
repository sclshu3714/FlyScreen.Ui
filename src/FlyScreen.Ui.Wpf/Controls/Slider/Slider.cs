using System.Windows;
using System.Windows.Controls;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 通用滑块，参照 HandyControl Slider：2px 轨道、18px 白色圆形 Thumb、Accent 已选段，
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

    public Slider()
    {
        Minimum = 0;
        Maximum = 100;
        IsMoveToPointEnabled = true;
        Focusable = false;
    }
}
