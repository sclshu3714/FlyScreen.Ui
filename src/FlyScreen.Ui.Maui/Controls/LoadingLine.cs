using FlyScreen.Ui.Loading;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>直线圆点加载条（对标 HandyControl LoadingLine）。</summary>
public class LoadingLine : LoadingBase
{
    private const double MinWidth = 120;

    public LoadingLine()
    {
        DotDiameter = 5;
        MinimumWidthRequest = MinWidth;
        HeightRequest = 5;
        HorizontalOptions = LayoutOptions.Fill;
        RebuildDots();
        StartAnimation();
    }

    protected override void OnDotsRebuilt()
    {
        HeightRequest = Math.Max(1, DotDiameter);
        var diameter = Math.Max(1, Math.Round(DotDiameter));
        foreach (var dot in Dots)
        {
            AbsoluteLayout.SetLayoutBounds(dot, new Rect(0, 0, diameter, diameter));
            AbsoluteLayout.SetLayoutFlags(dot, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.None);
            dot.TranslationX = 0;
            dot.TranslationY = 0;
        }
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(DotDiameter))
            HeightRequest = Math.Max(1, DotDiameter);
    }

    protected override void UpdateFrame()
    {
        if (Dots.Count < 1) return;
        var width = Width;
        if (width <= 0)
            width = WidthRequest > 0 ? WidthRequest : MinWidth;
        var metrics = LoadingLineMotion.ComputeMetrics(width, MinWidth, DotCount, DotInterval, DotDiameter);
        for (var i = 0; i < Dots.Count; i++)
        {
            var x = LoadingLineMotion.GetDotLeft(
                metrics, i, DotInterval, DotDiameter, DotSpeed, ElapsedSeconds, DotDelayTime);
            Dots[i].TranslationX = x;
            Dots[i].TranslationY = 0;
        }
    }
}