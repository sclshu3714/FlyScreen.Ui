using FlyScreen.Ui.Loading;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 环形圆点加载条（对标 HandyControl LoadingCircle）。
/// 固定 AbsoluteLayout 槽位，用 Translation 驱动，避免每帧改 LayoutBounds 导致 WinUI 抖动。
/// </summary>
public class LoadingCircle : LoadingBase
{
    public static readonly BindableProperty DotOffSetProperty =
        BindableProperty.Create(nameof(DotOffSet), typeof(double), typeof(LoadingCircle), 20d);

    public static readonly BindableProperty NeedHiddenProperty =
        BindableProperty.Create(nameof(NeedHidden), typeof(bool), typeof(LoadingCircle), true);

    private double _layoutSize = 40;

    public LoadingCircle()
    {
        DotSpeed = 4;
        DotDelayTime = 90;
        DotDiameter = 5;
        DotInterval = 30;
        DotOffSet = 60;
        WidthRequest = 40;
        HeightRequest = 40;
        Canvas.IsClippedToBounds = false;
        RebuildDots();
        StartAnimation();
    }

    public double DotOffSet
    {
        get => (double)GetValue(DotOffSetProperty);
        set => SetValue(DotOffSetProperty, value);
    }

    public bool NeedHidden
    {
        get => (bool)GetValue(NeedHiddenProperty);
        set => SetValue(NeedHiddenProperty, value);
    }

    protected override void RebuildDots()
    {
        Canvas.Children.Clear();
        Dots.Clear();

        _layoutSize = ResolveSize();
        var diameter = Math.Max(1, Math.Round(DotDiameter));
        var count = Math.Max(0, DotCount);

        for (var i = 0; i < count; i++)
        {
            var ellipse = CreateEllipse();
            ellipse.WidthRequest = diameter;
            ellipse.HeightRequest = diameter;
            // 固定槽位在原点，运动只改 Translation，不触发 AbsoluteLayout 重测
            AbsoluteLayout.SetLayoutBounds(ellipse, new Rect(0, 0, diameter, diameter));
            AbsoluteLayout.SetLayoutFlags(ellipse, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.None);
            ellipse.TranslationX = 0;
            ellipse.TranslationY = 0;
            Dots.Add(ellipse);
            Canvas.Children.Add(ellipse);
        }

        ApplyDotChrome();
        UpdateFrame();
    }

    protected override void UpdateFrame()
    {
        if (Dots.Count < 1)
            return;

        var size = _layoutSize > 0 ? _layoutSize : ResolveSize();
        var diameter = Math.Max(1, Math.Round(DotDiameter));
        var radius = Math.Max(0, size / 2 - diameter / 2);
        var cx = size / 2;
        var cy = size / 2;

        for (var i = 0; i < Dots.Count; i++)
        {
            var angleDeg = LoadingCircleMotion.GetDotAngleDegrees(
                i, DotInterval, DotOffSet, DotSpeed, ElapsedSeconds, DotDelayTime);
            var rad = angleDeg * Math.PI / 180d;

            // 0° 底部，正角度顺时针（y 向下）
            var x = cx - radius * Math.Sin(rad) - diameter / 2;
            var y = cy + radius * Math.Cos(rad) - diameter / 2;

            var dot = Dots[i];
            dot.TranslationX = x;
            dot.TranslationY = y;
            // Opacity 避免 IsVisible 切换触发布局
            var visible = LoadingCircleMotion.GetDotVisible(
                NeedHidden, i, DotSpeed, ElapsedSeconds, DotDelayTime);
            dot.Opacity = visible ? 1 : 0;
            if (!dot.IsVisible)
                dot.IsVisible = true;
        }
    }

    private double ResolveSize()
    {
        var w = Width > 0 ? Width : WidthRequest;
        var h = Height > 0 ? Height : HeightRequest;
        var size = Math.Max(w, h);
        return size > 0 ? size : 40;
    }
}
