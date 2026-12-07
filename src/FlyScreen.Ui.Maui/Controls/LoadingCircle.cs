using FlyScreen.Ui.Loading;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>环形圆点加载条（对标 HandyControl LoadingCircle）。</summary>
public class LoadingCircle : LoadingBase
{
    public static readonly BindableProperty DotOffSetProperty =
        BindableProperty.Create(nameof(DotOffSet), typeof(double), typeof(LoadingCircle), 20d);

    public static readonly BindableProperty NeedHiddenProperty =
        BindableProperty.Create(nameof(NeedHidden), typeof(bool), typeof(LoadingCircle), true);

    private readonly List<ContentView> _holders = [];

    public LoadingCircle()
    {
        DotSpeed = 4;
        DotDelayTime = 90;
        DotDiameter = 5;
        DotInterval = 30;
        DotOffSet = 60;
        WidthRequest = 40;
        HeightRequest = 40;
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
        _holders.Clear();
        Dots.Clear();

        var count = Math.Max(0, DotCount);
        var w = Width > 0 ? Width : WidthRequest > 0 ? WidthRequest : 40;
        var h = Height > 0 ? Height : HeightRequest > 0 ? HeightRequest : 40;

        for (var i = 0; i < count; i++)
        {
            var ellipse = CreateEllipse();
            Dots.Add(ellipse);
            var grid = new Grid
            {
                WidthRequest = w,
                HeightRequest = h,
                Children = { ellipse }
            };
            ellipse.HorizontalOptions = LayoutOptions.Center;
            ellipse.VerticalOptions = LayoutOptions.End;

            var holder = new ContentView
            {
                Content = grid,
                AnchorX = 0.5,
                AnchorY = 0.5,
                InputTransparent = true
            };
            _holders.Add(holder);
            Canvas.Children.Add(holder);
            AbsoluteLayout.SetLayoutBounds(holder, new Rect(0, 0, w, h));
            AbsoluteLayout.SetLayoutFlags(holder, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.None);
        }

        ApplyDotChrome();
        UpdateFrame();
    }

    protected override void UpdateFrame()
    {
        if (_holders.Count < 1) return;
        var w = Width > 0 ? Width : WidthRequest;
        var h = Height > 0 ? Height : HeightRequest;
        if (w <= 0) w = 40;
        if (h <= 0) h = 40;

        for (var i = 0; i < _holders.Count; i++)
        {
            var angle = LoadingCircleMotion.GetDotAngleDegrees(
                i, DotInterval, DotOffSet, DotSpeed, ElapsedSeconds, DotDelayTime);
            _holders[i].Rotation = angle;
            _holders[i].IsVisible = LoadingCircleMotion.GetDotVisible(
                NeedHidden, i, DotSpeed, ElapsedSeconds, DotDelayTime);
            AbsoluteLayout.SetLayoutBounds(_holders[i], new Rect(0, 0, w, h));
        }
    }
}