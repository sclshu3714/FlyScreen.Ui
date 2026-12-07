using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>加载指示基类（对标 HandyControl LoadingBase）。</summary>
public abstract class LoadingBase : ContentView
{
    public static readonly BindableProperty IsRunningProperty =
        BindableProperty.Create(nameof(IsRunning), typeof(bool), typeof(LoadingBase), true,
            propertyChanged: (b, _, _) => ((LoadingBase)b).OnRunningChanged());

    public static readonly BindableProperty DotCountProperty =
        BindableProperty.Create(nameof(DotCount), typeof(int), typeof(LoadingBase), 5,
            propertyChanged: (b, _, _) => ((LoadingBase)b).RebuildDots());

    public static readonly BindableProperty DotIntervalProperty =
        BindableProperty.Create(nameof(DotInterval), typeof(double), typeof(LoadingBase), 10d,
            propertyChanged: (b, _, _) => ((LoadingBase)b).RebuildDots());

    public static readonly BindableProperty DotBorderBrushProperty =
        BindableProperty.Create(nameof(DotBorderBrush), typeof(Brush), typeof(LoadingBase), null,
            propertyChanged: (b, _, _) => ((LoadingBase)b).ApplyDotChrome());

    public static readonly BindableProperty DotBorderThicknessProperty =
        BindableProperty.Create(nameof(DotBorderThickness), typeof(double), typeof(LoadingBase), 0d,
            propertyChanged: (b, _, _) => ((LoadingBase)b).ApplyDotChrome());

    public static readonly BindableProperty DotDiameterProperty =
        BindableProperty.Create(nameof(DotDiameter), typeof(double), typeof(LoadingBase), 6d,
            propertyChanged: (b, _, _) => ((LoadingBase)b).RebuildDots());

    public static readonly BindableProperty DotSpeedProperty =
        BindableProperty.Create(nameof(DotSpeed), typeof(double), typeof(LoadingBase), 4d);

    public static readonly BindableProperty DotDelayTimeProperty =
        BindableProperty.Create(nameof(DotDelayTime), typeof(double), typeof(LoadingBase), 80d);

    public static readonly BindableProperty ForegroundProperty =
        BindableProperty.Create(nameof(Foreground), typeof(Color), typeof(LoadingBase),
            defaultValueCreator: _ => ThemeColors.Get("Accent", Color.FromArgb("#60A5FA")));

    protected readonly AbsoluteLayout Canvas;
    protected readonly List<Ellipse> Dots = [];
    private readonly IDispatcherTimer _timer;
    private DateTime _startUtc;
    private double _elapsedSeconds;
    private double _lastWidth = double.NaN;
    private double _lastHeight = double.NaN;

    protected LoadingBase()
    {
        InputTransparent = true;
        Canvas = new AbsoluteLayout { IsClippedToBounds = true };
        Content = Canvas;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(16);
        _timer.Tick += OnTick;

        // 尺寸抖动时勿反复 Rebuild，否则圆点会抖
        SizeChanged += (_, _) =>
        {
            if (Math.Abs(Width - _lastWidth) < 0.5 && Math.Abs(Height - _lastHeight) < 0.5)
                return;
            _lastWidth = Width;
            _lastHeight = Height;
            RebuildDots();
        };
        Loaded += (_, _) => { if (IsRunning) StartAnimation(); };
        Unloaded += (_, _) => StopAnimation();
        FlyVisuals.TrackTheme(this, () => ApplyDotChrome());
    }

    public bool IsRunning
    {
        get => (bool)GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    public int DotCount
    {
        get => (int)GetValue(DotCountProperty);
        set => SetValue(DotCountProperty, value);
    }

    public double DotInterval
    {
        get => (double)GetValue(DotIntervalProperty);
        set => SetValue(DotIntervalProperty, value);
    }

    public Brush? DotBorderBrush
    {
        get => (Brush?)GetValue(DotBorderBrushProperty);
        set => SetValue(DotBorderBrushProperty, value);
    }

    public double DotBorderThickness
    {
        get => (double)GetValue(DotBorderThicknessProperty);
        set => SetValue(DotBorderThicknessProperty, value);
    }

    public double DotDiameter
    {
        get => (double)GetValue(DotDiameterProperty);
        set => SetValue(DotDiameterProperty, value);
    }

    public double DotSpeed
    {
        get => (double)GetValue(DotSpeedProperty);
        set => SetValue(DotSpeedProperty, value);
    }

    public double DotDelayTime
    {
        get => (double)GetValue(DotDelayTimeProperty);
        set => SetValue(DotDelayTimeProperty, value);
    }

    public Color Foreground
    {
        get => (Color)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected double ElapsedSeconds => _elapsedSeconds;

    public void RefreshDots() => RebuildDots();

    protected virtual void RebuildDots()
    {
        Canvas.Children.Clear();
        Dots.Clear();
        var count = Math.Max(0, DotCount);
        for (var i = 0; i < count; i++)
        {
            var ellipse = CreateEllipse();
            Dots.Add(ellipse);
            Canvas.Children.Add(ellipse);
        }

        ApplyDotChrome();
        OnDotsRebuilt();
        UpdateFrame();
    }

    protected virtual Ellipse CreateEllipse() => new()
    {
        WidthRequest = DotDiameter,
        HeightRequest = DotDiameter
    };

    protected virtual void OnDotsRebuilt() { }

    protected abstract void UpdateFrame();

    private void OnTick(object? sender, EventArgs e)
    {
        _elapsedSeconds = (DateTime.UtcNow - _startUtc).TotalSeconds;
        UpdateFrame();
    }

    private void OnRunningChanged()
    {
        if (IsRunning && IsLoaded)
            StartAnimation();
        else
            StopAnimation();
    }

    protected void StartAnimation()
    {
        _startUtc = DateTime.UtcNow;
        _elapsedSeconds = 0;
        if (!_timer.IsRunning)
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
            dot.Fill = new SolidColorBrush(Foreground);
            if (DotBorderBrush is not null)
                dot.Stroke = DotBorderBrush;
            dot.StrokeThickness = DotBorderThickness;
            dot.WidthRequest = DotDiameter;
            dot.HeightRequest = DotDiameter;
        }
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(Foreground))
            ApplyDotChrome();
        else if (propertyName is nameof(DotCount) or nameof(DotInterval) or nameof(DotDiameter))
            RebuildDots();
        else if (propertyName == nameof(IsRunning))
            OnRunningChanged();
    }
}