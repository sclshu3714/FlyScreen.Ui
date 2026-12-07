using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Loading;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>环形圆点加载条（对标 HandyControl LoadingCircle）。</summary>
public class LoadingCircle : LoadingBase
{
    public static readonly StyledProperty<double> DotOffSetProperty =
        AvaloniaProperty.Register<LoadingCircle, double>(nameof(DotOffSet), 20);

    public static readonly StyledProperty<bool> NeedHiddenProperty =
        AvaloniaProperty.Register<LoadingCircle, bool>(nameof(NeedHidden), true);

    private readonly List<Border> _holders = [];

    public LoadingCircle()
    {
        DotSpeed = 4;
        DotDelayTime = 90;
        DotDiameter = 5;
        DotInterval = 30;
        DotOffSet = 60;
        Width = 40;
        Height = 40;
        RebuildDots();
        StartAnimation();
    }

    public double DotOffSet
    {
        get => GetValue(DotOffSetProperty);
        set => SetValue(DotOffSetProperty, value);
    }

    public bool NeedHidden
    {
        get => GetValue(NeedHiddenProperty);
        set => SetValue(NeedHiddenProperty, value);
    }

    protected override void RebuildDots()
    {
        PrivateCanvas.Children.Clear();
        _holders.Clear();
        Dots.Clear();

        var count = Math.Max(0, DotCount);
        var w = Bounds.Width > 1 ? Bounds.Width : Width > 0 ? Width : 40;
        var h = Bounds.Height > 1 ? Bounds.Height : Height > 0 ? Height : 40;

        for (var i = 0; i < count; i++)
        {
            var ellipse = CreateEllipse();
            ellipse.HorizontalAlignment = HorizontalAlignment.Center;
            ellipse.VerticalAlignment = VerticalAlignment.Bottom;
            Dots.Add(ellipse);

            var group = new TransformGroup();
            group.Children.Add(new RotateTransform { Angle = 0 });
            var border = new Border
            {
                Width = w,
                Height = h,
                RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                RenderTransform = group,
                Child = ellipse,
                IsVisible = !NeedHidden
            };
            _holders.Add(border);
            PrivateCanvas.Children.Add(border);
            Canvas.SetLeft(border, 0);
            Canvas.SetTop(border, 0);
        }

        ApplyDotChrome();
        UpdateFrame();
    }

    protected override void UpdateFrame()
    {
        if (_holders.Count < 1) return;
        var w = Bounds.Width > 1 ? Bounds.Width : Width > 0 ? Width : 40;
        var h = Bounds.Height > 1 ? Bounds.Height : Height > 0 ? Height : 40;

        for (var i = 0; i < _holders.Count; i++)
        {
            var angle = LoadingCircleMotion.GetDotAngleDegrees(
                i, DotInterval, DotOffSet, DotSpeed, ElapsedSeconds, DotDelayTime);
            if (_holders[i].RenderTransform is TransformGroup { Children.Count: > 0 } group
                && group.Children[0] is RotateTransform rotate)
                rotate.Angle = angle;

            _holders[i].IsVisible = LoadingCircleMotion.GetDotVisible(
                NeedHidden, i, DotSpeed, ElapsedSeconds, DotDelayTime);
            _holders[i].Width = w;
            _holders[i].Height = h;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WidthProperty || change.Property == HeightProperty)
            RebuildDots();
    }
}