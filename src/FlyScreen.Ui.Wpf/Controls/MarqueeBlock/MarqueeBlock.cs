using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 滚动块（跑马灯）：把内容按 <see cref="Direction"/> 匀速滚动，内容宽于可视区时无限循环。
/// 支持左右方向、边框显隐、背景色 / 背景图片。
/// </summary>
[ContentProperty(nameof(Content))]
[TemplatePart(Name = "PART_Viewport", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_Stage", Type = typeof(Border))]
[TemplatePart(Name = "PART_Presenter", Type = typeof(ContentPresenter))]
[TemplatePart(Name = "PART_Mirror", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_Backdrop", Type = typeof(Border))]
public class MarqueeBlock : Control
{
    private Canvas? _viewport;
    private Border? _stage;
    private ContentPresenter? _presenter;
    private Rectangle? _mirror;
    private Border? _backdrop;
    private TranslateTransform? _stageTransform;
    private TranslateTransform? _mirrorTransform;

    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = new();
    private TimeSpan _lastTick;
    private double _phase;

    static MarqueeBlock()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(MarqueeBlock),
            new FrameworkPropertyMetadata(typeof(MarqueeBlock)));
    }

    public MarqueeBlock()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _timer.Tick += (_, _) => Advance();

        Loaded += (_, _) => SyncAnimation();
        Unloaded += (_, _) => StopAnimation();
        IsVisibleChanged += (_, _) => SyncAnimation();
        SizeChanged += (_, _) => Relayout();
    }

    #region 属性

    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(null, OnContentOrVisualChanged));

    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction), typeof(MarqueeDirection), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(MarqueeDirection.RightToLeft, OnContentOrVisualChanged));

    /// <summary>滚动速度（像素 / 秒）。</summary>
    public static readonly DependencyProperty SpeedProperty = DependencyProperty.Register(
        nameof(Speed), typeof(double), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(60d, OnContentOrVisualChanged));

    /// <summary>是否滚动；false 时停在起点。</summary>
    public static readonly DependencyProperty IsRunningProperty = DependencyProperty.Register(
        nameof(IsRunning), typeof(bool), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(true, OnContentOrVisualChanged));

    /// <summary>是否显示边框。</summary>
    public static readonly DependencyProperty ShowBorderProperty = DependencyProperty.Register(
        nameof(ShowBorder), typeof(bool), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(true, OnContentOrVisualChanged));

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(CornerRadius), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(new CornerRadius(8), OnContentOrVisualChanged));

    /// <summary>背景图片（可选）：铺满控件内部，位于内容之下。</summary>
    public static readonly DependencyProperty BackgroundImageProperty = DependencyProperty.Register(
        nameof(BackgroundImage), typeof(ImageSource), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(null, OnContentOrVisualChanged));

    /// <summary>循环接缝间距（像素）。</summary>
    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
        nameof(Gap), typeof(double), typeof(MarqueeBlock),
        new FrameworkPropertyMetadata(0d, OnContentOrVisualChanged));

    /// <summary>滚动内容（任意对象，字符串亦可）。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public MarqueeDirection Direction
    {
        get => (MarqueeDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    public double Speed
    {
        get => (double)GetValue(SpeedProperty);
        set => SetValue(SpeedProperty, value);
    }

    public bool IsRunning
    {
        get => (bool)GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    public bool ShowBorder
    {
        get => (bool)GetValue(ShowBorderProperty);
        set => SetValue(ShowBorderProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public ImageSource? BackgroundImage
    {
        get => (ImageSource?)GetValue(BackgroundImageProperty);
        set => SetValue(BackgroundImageProperty, value);
    }

    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    private static void OnContentOrVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((MarqueeBlock)d).Relayout();

    #endregion

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_presenter is not null)
            _presenter.SizeChanged -= OnPresentedSizeChanged;

        _viewport = GetTemplateChild("PART_Viewport") as Canvas;
        _stage = GetTemplateChild("PART_Stage") as Border;
        _presenter = GetTemplateChild("PART_Presenter") as ContentPresenter;
        _mirror = GetTemplateChild("PART_Mirror") as Rectangle;
        _backdrop = GetTemplateChild("PART_Backdrop") as Border;

        _stageTransform = new TranslateTransform();
        _mirrorTransform = new TranslateTransform();
        if (_stage is not null) _stage.RenderTransform = _stageTransform;
        if (_mirror is not null) _mirror.RenderTransform = _mirrorTransform;

        if (_presenter is not null)
            _presenter.SizeChanged += OnPresentedSizeChanged;

        // 鼠标悬停暂停：停在当前位移，移出后从当前位置继续。
        MouseEnter -= OnMouseOverChanged;
        MouseLeave -= OnMouseOverChanged;
        MouseEnter += OnMouseOverChanged;
        MouseLeave += OnMouseOverChanged;

        Relayout();
    }

    /// <summary>
    /// 模板视口是 Canvas，Canvas 自身不折叠子元素的高度，未给控件设固定 Height 时高度会塌成 0。
    /// 这里按内容（ContentPresenter）的实测高度校正控件自身高度，宽度仍吃满可用宽度。
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var baseSize = base.MeasureOverride(availableSize);
        var contentHeight = _presenter is null ? 0 : _presenter.DesiredSize.Height;
        var height = contentHeight > 0 ? contentHeight : baseSize.Height;
        var width = double.IsInfinity(availableSize.Width) ? baseSize.Width : availableSize.Width;
        return new Size(Math.Max(0, width), Math.Max(0, height));
    }

    private void OnMouseOverChanged(object sender, System.Windows.Input.MouseEventArgs e) => SyncAnimation();

    private void OnPresentedSizeChanged(object? sender, SizeChangedEventArgs e) => Relayout();

    private void ApplyBackdrop()
    {
        if (_backdrop is null) return;
        _backdrop.Background = BackgroundImage is null
            ? null
            : new ImageBrush(BackgroundImage) { Stretch = Stretch.Fill };
    }

    /// <summary>按当前内容尺寸与可视宽度重排两份内容，决定是否需要滚动。</summary>
    private void Relayout()
    {
        if (_mirror is null || _presenter is null) return;

        ApplyBackdrop();

        var viewportWidth = _viewport?.ActualWidth ?? ActualWidth;
        var viewportHeight = _viewport?.ActualHeight ?? ActualHeight;
        var contentWidth = _presenter.ActualWidth;
        var contentHeight = _presenter.ActualHeight;

        var scrollable = contentWidth > 0 && viewportWidth > 0 && contentWidth > viewportWidth + 0.5;
        _mirror.Visibility = scrollable ? Visibility.Visible : Visibility.Collapsed;

        if (!scrollable)
        {
            StopAnimation();
            _phase = 0;
            ApplyPosition(0, viewportHeight, contentHeight);
            return;
        }

        if (double.IsNaN(_mirror.Width) || Math.Abs(_mirror.Width - contentWidth) > 0.5
            || double.IsNaN(_mirror.Height) || Math.Abs(_mirror.Height - contentHeight) > 0.5)
        {
            _mirror.Width = contentWidth;
            _mirror.Height = contentHeight;
            _mirror.Fill = new VisualBrush(_presenter)
            {
                Stretch = Stretch.None,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top
            };
        }

        var top = Math.Max(0d, (viewportHeight - contentHeight) / 2);
        if (_stage is not null) Canvas.SetTop(_stage, top);
        Canvas.SetTop(_mirror, top);

        // 圆角裁剪：Border 的 ClipToBounds 不按圆角裁，内容滚动时需要显式裁剪。
        if (_viewport is not null && viewportWidth > 0 && viewportHeight > 0)
        {
            var radius = Math.Max(Math.Max(CornerRadius.TopLeft, CornerRadius.TopRight),
                                  Math.Max(CornerRadius.BottomLeft, CornerRadius.BottomRight));
            _viewport.Clip = radius > 0.5
                ? new RectangleGeometry(new Rect(0, 0, viewportWidth, viewportHeight), radius, radius)
                : null;
        }

        ApplyPosition(contentWidth, viewportHeight, contentHeight);
        SyncAnimation();
    }

    private void ApplyPosition(double contentWidth, double viewportHeight, double contentHeight)
    {
        var period = contentWidth + Math.Max(0d, Gap);

        double first, second;
        if (Direction == MarqueeDirection.RightToLeft)
        {
            // 内容向左走：从贴左覆盖可视区开始，位移递减；第二份从右侧接续。
            first = -_phase;
            second = period - _phase;
        }
        else
        {
            // 内容向右走：从贴左覆盖可视区开始，位移递增；第二份从左侧准备接续。
            first = _phase;
            second = _phase - period;
        }

        if (_stageTransform is not null) _stageTransform.X = first;
        if (_mirrorTransform is not null) _mirrorTransform.X = second;
    }

    private void SyncAnimation()
    {
        var shouldRun = IsRunning && IsVisible && IsLoaded && !IsMouseOver
                        && _mirror is { Visibility: Visibility.Visible }
                        && Speed > 0;

        if (!shouldRun)
        {
            StopAnimation();
            return;
        }

        if (_timer.IsEnabled) return;

        _lastTick = _clock.Elapsed;
        _clock.Start();
        _timer.Start();
    }

    private void StopAnimation()
    {
        _timer.Stop();
        _clock.Reset();
    }

    private void Advance()
    {
        var now = _clock.Elapsed;
        var delta = (now - _lastTick).TotalSeconds;
        _lastTick = now;
        if (delta <= 0) return;

        var contentWidth = _presenter?.ActualWidth ?? 0;
        var contentHeight = _presenter?.ActualHeight ?? 0;
        var viewportHeight = _viewport?.ActualHeight ?? ActualHeight;
        var period = contentWidth + Math.Max(0d, Gap);
        if (period <= 0) return;

        _phase += Speed * delta;
        if (_phase >= period)
            _phase %= period;

        ApplyPosition(contentWidth, viewportHeight, contentHeight);
    }
}
