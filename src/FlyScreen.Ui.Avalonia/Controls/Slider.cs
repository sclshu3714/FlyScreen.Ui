using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 通用滑块，参照 HandyControl Slider：Accent 已选段、FillTertiary 轨道、白色 Thumb。
/// 继承原生 <see cref="global::Avalonia.Controls.Slider"/>，主题切换时刷新配色；
/// 数值气泡方位由附加属性 <see cref="SliderTip"/> 在代码后置切换 Thumb 主题。
/// </summary>
public class Slider : global::Avalonia.Controls.Slider
{
    private const string ThumbName = "thumb";

    public static readonly StyledProperty<IBrush?> SelectionBrushProperty =
        AvaloniaProperty.Register<Slider, IBrush?>(nameof(SelectionBrush), Brushes.DodgerBlue);

    /// <summary>已选段（Thumb 左侧）填充色；色相色谱轨可设为透明以露出轨道渐变。</summary>
    public IBrush? SelectionBrush
    {
        get => GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    public Slider()
    {
        Minimum = 0;
        Maximum = 100;
        FlyTheme.Track(this, ApplyChrome);
        ApplyChrome();
        PropertyChanged += OnPropertyChanged;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        ApplyTip();
    }

    private void ApplyChrome()
    {
        Foreground = Application.Current?.TryGetResource("AccentBrush", ActualThemeVariant, out var r) == true
            ? r as IBrush ?? Brushes.DodgerBlue
            : Brushes.DodgerBlue;
    }

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == SliderTip.IsVisibleProperty || e.Property == SliderTip.PlacementProperty)
        {
            ApplyTip();
        }
    }

    private void ApplyTip()
    {
        Thumb? thumb;
        try
        {
            thumb = this.FindControl<Thumb>(ThumbName);
        }
        catch (InvalidOperationException)
        {
            // 模板尚未应用、名称作用域未建立时忽略；OnApplyTemplate 后会再次应用。
            return;
        }

        if (thumb == null)
        {
            return;
        }

        if (!SliderTip.GetIsVisible(this))
        {
            thumb.Theme = ResolveTheme("FlySliderThumb");
            return;
        }

        thumb.Theme = SliderTip.GetPlacement(this) switch
        {
            SliderPlacement.Top => ResolveTheme("FlySliderTipTopThumb"),
            SliderPlacement.Bottom => ResolveTheme("FlySliderTipBottomThumb"),
            SliderPlacement.Left => ResolveTheme("FlySliderTipLeftThumb"),
            SliderPlacement.Right => ResolveTheme("FlySliderTipRightThumb"),
            _ => ResolveTheme("FlySliderThumb"),
        };
    }

    private ControlTheme? ResolveTheme(string key) =>
        global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var value) == true
            ? value as ControlTheme
            : null;
}
