using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace FlyScreen.Ui.Controls;

/// <summary>加载指示基类（对标 HandyControl LoadingBase）：圆点 Canvas + Storyboard。</summary>
public abstract class LoadingBase : ContentControl
{
    protected Storyboard? Storyboard;
    private bool _dotsDirty = true;
    private Size _lastDotsSize;

    public static readonly DependencyProperty IsRunningProperty =
        DependencyProperty.Register(nameof(IsRunning), typeof(bool), typeof(LoadingBase),
            new PropertyMetadata(true, (o, e) =>
            {
                var ctl = (LoadingBase)o;
                if (ctl.Storyboard is null) return;
                if ((bool)e.NewValue)
                    ctl.Storyboard.Resume(ctl.PrivateCanvas);
                else
                    ctl.Storyboard.Pause(ctl.PrivateCanvas);
            }));

    public static readonly DependencyProperty DotCountProperty =
        DependencyProperty.Register(nameof(DotCount), typeof(int), typeof(LoadingBase),
            new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsMeasure, OnDotsParamChanged));

    public static readonly DependencyProperty DotIntervalProperty =
        DependencyProperty.Register(nameof(DotInterval), typeof(double), typeof(LoadingBase),
            new FrameworkPropertyMetadata(10d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnDotsParamChanged));

    public static readonly DependencyProperty DotBorderBrushProperty =
        DependencyProperty.Register(nameof(DotBorderBrush), typeof(Brush), typeof(LoadingBase),
            new FrameworkPropertyMetadata(null, OnDotsParamChanged));

    public static readonly DependencyProperty DotBorderThicknessProperty =
        DependencyProperty.Register(nameof(DotBorderThickness), typeof(double), typeof(LoadingBase),
            new FrameworkPropertyMetadata(0d, OnDotsParamChanged));

    public static readonly DependencyProperty DotDiameterProperty =
        DependencyProperty.Register(nameof(DotDiameter), typeof(double), typeof(LoadingBase),
            new FrameworkPropertyMetadata(6d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnDotsParamChanged));

    public static readonly DependencyProperty DotSpeedProperty =
        DependencyProperty.Register(nameof(DotSpeed), typeof(double), typeof(LoadingBase),
            new FrameworkPropertyMetadata(4d, OnDotsParamChanged));

    public static readonly DependencyProperty DotDelayTimeProperty =
        DependencyProperty.Register(nameof(DotDelayTime), typeof(double), typeof(LoadingBase),
            new FrameworkPropertyMetadata(80d, OnDotsParamChanged));

    protected readonly Canvas PrivateCanvas = new()
    {
        ClipToBounds = true,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch
    };

    protected LoadingBase()
    {
        Focusable = false;
        // 使用 ContentControl 默认模板呈现 Content，勿 Override DefaultStyleKey 到无 Template 的样式
        Content = PrivateCanvas;
        SetResourceReference(ForegroundProperty, "AccentBrush");
        Loaded += (_, _) => RequestUpdateDots(force: true);
        Unloaded += (_, _) =>
        {
            Storyboard?.Stop();
            Storyboard = null;
        };
        SizeChanged += (_, _) => RequestUpdateDots(force: false);
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
                RequestUpdateDots(force: true);
            else
            {
                Storyboard?.Pause();
            }
        };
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

    protected abstract void UpdateDots();

    private static void OnDotsParamChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingBase loading)
            loading.RequestUpdateDots(force: true);
    }

    /// <summary>重建圆点动画（Loaded / SizeChanged / 参数变化时调用）。</summary>
    public void RequestUpdateDots(bool force)
    {
        if (!IsLoaded || !IsVisible)
        {
            _dotsDirty = true;
            return;
        }

        var size = new Size(ActualWidth, ActualHeight);
        if (!force &&
            !_dotsDirty &&
            Math.Abs(size.Width - _lastDotsSize.Width) < 0.5 &&
            Math.Abs(size.Height - _lastDotsSize.Height) < 0.5)
            return;

        // Line 需要有效宽度；Circle 需要宽高
        if (size.Width < 1 && size.Height < 1)
        {
            _dotsDirty = true;
            Dispatcher.BeginInvoke(new Action(() => RequestUpdateDots(force: true)),
                System.Windows.Threading.DispatcherPriority.Loaded);
            return;
        }

        _dotsDirty = false;
        _lastDotsSize = size;
        UpdateDots();
    }

    protected virtual Ellipse CreateEllipse(int index)
    {
        var ellipse = new Ellipse
        {
            Width = DotDiameter,
            Height = DotDiameter,
            Fill = Foreground,
            Stroke = DotBorderBrush,
            StrokeThickness = DotBorderThickness
        };
        // 绑定随主题变化
        ellipse.SetBinding(Shape.FillProperty, new Binding(nameof(Foreground)) { Source = this });
        ellipse.SetBinding(WidthProperty, new Binding(nameof(DotDiameter)) { Source = this });
        ellipse.SetBinding(HeightProperty, new Binding(nameof(DotDiameter)) { Source = this });
        return ellipse;
    }
}
