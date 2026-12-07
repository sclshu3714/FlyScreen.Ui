using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>加载指示基类（对标 HandyControl LoadingBase）。</summary>
public abstract class LoadingBase : ContentControl
{
    public static readonly StyledProperty<bool> IsRunningProperty =
        AvaloniaProperty.Register<LoadingBase, bool>(nameof(IsRunning), true);

    public static readonly StyledProperty<int> DotCountProperty =
        AvaloniaProperty.Register<LoadingBase, int>(nameof(DotCount), 5);

    public static readonly StyledProperty<double> DotIntervalProperty =
        AvaloniaProperty.Register<LoadingBase, double>(nameof(DotInterval), 10);

    public static readonly StyledProperty<IBrush?> DotBorderBrushProperty =
        AvaloniaProperty.Register<LoadingBase, IBrush?>(nameof(DotBorderBrush));

    public static readonly StyledProperty<double> DotBorderThicknessProperty =
        AvaloniaProperty.Register<LoadingBase, double>(nameof(DotBorderThickness));

    public static readonly StyledProperty<double> DotDiameterProperty =
        AvaloniaProperty.Register<LoadingBase, double>(nameof(DotDiameter), 6);

    public static readonly StyledProperty<double> DotSpeedProperty =
        AvaloniaProperty.Register<LoadingBase, double>(nameof(DotSpeed), 4);

    public static readonly StyledProperty<double> DotDelayTimeProperty =
        AvaloniaProperty.Register<LoadingBase, double>(nameof(DotDelayTime), 80);

    protected readonly Canvas PrivateCanvas = new() { ClipToBounds = true };
    protected readonly List<Ellipse> Dots = [];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private DateTime _startUtc;
    private double _elapsedSeconds;

    protected LoadingBase()
    {
        Focusable = false;
        Content = PrivateCanvas;
        Foreground = Brush("AccentBrush", new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)));

        _timer.Tick += (_, _) =>
        {
            _elapsedSeconds = (DateTime.UtcNow - _startUtc).TotalSeconds;
            UpdateFrame();
        };

        SizeChanged += (_, _) => RebuildDots();
        AttachedToVisualTree += (_, _) => { if (IsRunning) StartAnimation(); };
        DetachedFromVisualTree += (_, _) => StopAnimation();
        FlyTheme.Track(this, () => ApplyDotChrome());
    }

    public bool IsRunning
    {
        get => GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    public int DotCount
    {
        get => GetValue(DotCountProperty);
        set => SetValue(DotCountProperty, value);
    }

    public double DotInterval
    {
        get => GetValue(DotIntervalProperty);
        set => SetValue(DotIntervalProperty, value);
    }

    public IBrush? DotBorderBrush
    {
        get => GetValue(DotBorderBrushProperty);
        set => SetValue(DotBorderBrushProperty, value);
    }

    public double DotBorderThickness
    {
        get => GetValue(DotBorderThicknessProperty);
        set => SetValue(DotBorderThicknessProperty, value);
    }

    public double DotDiameter
    {
        get => GetValue(DotDiameterProperty);
        set => SetValue(DotDiameterProperty, value);
    }

    public double DotSpeed
    {
        get => GetValue(DotSpeedProperty);
        set => SetValue(DotSpeedProperty, value);
    }

    public double DotDelayTime
    {
        get => GetValue(DotDelayTimeProperty);
        set => SetValue(DotDelayTimeProperty, value);
    }

    protected double ElapsedSeconds => _elapsedSeconds;

    public void RefreshDots() => RebuildDots();

    protected virtual void RebuildDots()
    {
        PrivateCanvas.Children.Clear();
        Dots.Clear();
        var count = Math.Max(0, DotCount);
        for (var i = 0; i < count; i++)
        {
            var ellipse = CreateEllipse();
            Dots.Add(ellipse);
            PrivateCanvas.Children.Add(ellipse);
        }

        ApplyDotChrome();
        UpdateFrame();
    }

    protected virtual Ellipse CreateEllipse() => new()
    {
        Width = DotDiameter,
        Height = DotDiameter
    };

    protected abstract void UpdateFrame();

    protected void StartAnimation()
    {
        _startUtc = DateTime.UtcNow;
        _elapsedSeconds = 0;
        if (!_timer.IsEnabled)
            _timer.Start();
    }

    protected void StopAnimation()
    {
        _timer.Stop();
        _elapsedSeconds = 0;
        UpdateFrame();
    }

    protected void ApplyDotChrome()
    {
        foreach (var dot in Dots)
        {
            dot.Fill = Foreground;
            dot.Stroke = DotBorderBrush;
            dot.StrokeThickness = DotBorderThickness;
            dot.Width = DotDiameter;
            dot.Height = DotDiameter;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsRunningProperty)
        {
            if (change.GetNewValue<bool>() && IsVisible)
                StartAnimation();
            else
                StopAnimation();
        }
        else if (change.Property == DotCountProperty
                 || change.Property == DotIntervalProperty
                 || change.Property == DotDiameterProperty)
            RebuildDots();
        else if (change.Property == ForegroundProperty
                 || change.Property == DotBorderBrushProperty
                 || change.Property == DotBorderThicknessProperty)
            ApplyDotChrome();
    }

    private IBrush Brush(string key, IBrush fallback) =>
        global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var value) == true
        && value is IBrush brush
            ? brush
            : fallback;
}