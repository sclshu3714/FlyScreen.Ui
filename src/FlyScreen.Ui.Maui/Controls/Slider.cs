using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 通用滑块，参照 HandyControl Slider：Accent 已选段、FillTertiary 轨道、白色 Thumb。
/// 继承原生 <see cref="Microsoft.Maui.Controls.Slider"/>。MAUI 原生不支持刻度与选区，
/// 竖向以旋转近似；数值气泡由 <see cref="SliderTipHost"/> 叠加承载。
/// </summary>
public class Slider : Microsoft.Maui.Controls.Slider
{
    public static readonly BindableProperty OrientationProperty =
        BindableProperty.Create(nameof(Orientation), typeof(StackOrientation), typeof(Slider),
            StackOrientation.Horizontal, propertyChanged: (b, _, _) => ((Slider)b).ApplyOrientation());

    public static readonly BindableProperty TipPlacementProperty =
        BindableProperty.Create(nameof(TipPlacement), typeof(SliderPlacement), typeof(Slider), SliderPlacement.Top);

    public static readonly BindableProperty IsTipVisibleProperty =
        BindableProperty.Create(nameof(IsTipVisible), typeof(bool), typeof(Slider), false);

    public static readonly BindableProperty TipStringFormatProperty =
        BindableProperty.Create(nameof(TipStringFormat), typeof(string), typeof(Slider), "#0");

    /// <summary>轨道是否透明（色相色谱轨叠加渐变背景时置 true，隐藏原生纯色轨道）。</summary>
    public static readonly BindableProperty TrackTransparentProperty =
        BindableProperty.Create(nameof(TrackTransparent), typeof(bool), typeof(Slider), false,
            propertyChanged: (b, _, _) => ((Slider)b).ApplyTheme());

    public Slider()
    {
        Minimum = 0;
        Maximum = 100;
        FlyVisuals.TrackTheme(this, ApplyTheme);
        ApplyTheme();
    }

    /// <summary>滑块方向（MAUI 原生仅水平，竖向绕中心旋转 90° 近似）。</summary>
    public StackOrientation Orientation
    {
        get => (StackOrientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>气泡相对 Thumb 的方位。</summary>
    public SliderPlacement TipPlacement
    {
        get => (SliderPlacement)GetValue(TipPlacementProperty);
        set => SetValue(TipPlacementProperty, value);
    }

    /// <summary>气泡是否可见（指针悬停时显示）。</summary>
    public bool IsTipVisible
    {
        get => (bool)GetValue(IsTipVisibleProperty);
        set => SetValue(IsTipVisibleProperty, value);
    }

    /// <summary>数值格式化串（默认 "#0"）。</summary>
    public string TipStringFormat
    {
        get => (string)GetValue(TipStringFormatProperty);
        set => SetValue(TipStringFormatProperty, value);
    }

    /// <summary>轨道是否透明（色相色谱轨叠加渐变背景时置 true）。</summary>
    public bool TrackTransparent
    {
        get => (bool)GetValue(TrackTransparentProperty);
        set => SetValue(TrackTransparentProperty, value);
    }

    private void ApplyOrientation() =>
        Rotation = Orientation == StackOrientation.Vertical ? 90 : 0;

    private void ApplyTheme()
    {
        if (TrackTransparent)
        {
            MinimumTrackColor = Colors.Transparent;
            MaximumTrackColor = Colors.Transparent;
        }
        else
        {
            MinimumTrackColor = ThemeColors.Get("Accent", Color.FromArgb("#2563EB"));
            MaximumTrackColor = ThemeColors.Get("FillTertiary", ThemeColors.Get("SubtleBg", Colors.LightGray));
        }
        ThumbColor = Colors.White;
    }
}
