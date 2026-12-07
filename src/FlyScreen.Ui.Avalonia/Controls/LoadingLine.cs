using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using FlyScreen.Ui.Loading;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>直线圆点加载条（对标 HandyControl LoadingLine）。</summary>
public class LoadingLine : LoadingBase
{
    private const double DefaultMinWidth = 120;

    public LoadingLine()
    {
        DotDiameter = 5;
        MinWidth = DefaultMinWidth;
        Height = DotDiameter;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        RebuildDots();
        StartAnimation();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DotDiameterProperty)
            Height = Math.Max(1, DotDiameter);
    }

    protected override void UpdateFrame()
    {
        if (Dots.Count < 1) return;
        var width = Bounds.Width;
        if (width <= 1)
            width = Width > 0 ? Width : Math.Max(DefaultMinWidth, MinWidth);
        var metrics = LoadingLineMotion.ComputeMetrics(width, DefaultMinWidth, DotCount, DotInterval, DotDiameter);
        for (var i = 0; i < Dots.Count; i++)
        {
            var x = LoadingLineMotion.GetDotLeft(
                metrics, i, DotInterval, DotDiameter, DotSpeed, ElapsedSeconds, DotDelayTime);
            Canvas.SetLeft(Dots[i], x);
            Canvas.SetTop(Dots[i], 0);
        }
    }
}