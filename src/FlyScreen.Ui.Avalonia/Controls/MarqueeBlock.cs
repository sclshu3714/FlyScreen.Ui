using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 滚动块（跑马灯）：把内容按 <see cref="Direction"/> 匀速滚动，内容宽于可视区时无限循环。
/// 支持左右方向、边框显隐、背景色 / 背景图片。
/// </summary>
public class MarqueeBlock : Border
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<MarqueeBlock, object?>(nameof(Content));

    public static readonly StyledProperty<MarqueeDirection> DirectionProperty =
        AvaloniaProperty.Register<MarqueeBlock, MarqueeDirection>(nameof(Direction));

    public static readonly StyledProperty<double> SpeedProperty =
        AvaloniaProperty.Register<MarqueeBlock, double>(nameof(Speed), 60d);

    public static readonly StyledProperty<bool> IsRunningProperty =
        AvaloniaProperty.Register<MarqueeBlock, bool>(nameof(IsRunning), true);

    public static readonly StyledProperty<bool> ShowBorderProperty =
        AvaloniaProperty.Register<MarqueeBlock, bool>(nameof(ShowBorder), true);

    public static readonly StyledProperty<IImage?> BackgroundImageProperty =
        AvaloniaProperty.Register<MarqueeBlock, IImage?>(nameof(BackgroundImage));

    public static readonly StyledProperty<double> GapProperty =
        AvaloniaProperty.Register<MarqueeBlock, double>(nameof(Gap));

    private readonly Border _backdrop = new() { ClipToBounds = true };
    private readonly Grid _viewport = new() { ClipToBounds = true };
    private readonly Border _stage = new();
    private readonly ContentControl _presenter = new();
    private readonly Rectangle _mirror = new()
    {
        IsVisible = false,
        IsHitTestVisible = false
    };
    private readonly TranslateTransform _stageTransform = new();
    private readonly TranslateTransform _mirrorTransform = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch _clock = new();
    private TimeSpan _lastTick;
    private double _phase;

    public MarqueeBlock()
    {
        ClipToBounds = true;
        Background = Brush("CardBackgroundBrush") ?? Brushes.White;
        BorderBrush = Brush("ControlStrokeBrush") ?? Brushes.LightGray;
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(8);

        _stage.HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left;
        _stage.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;
        _mirror.HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left;
        _mirror.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;

        _stage.RenderTransform = _stageTransform;
        _stage.Child = _presenter;
        _mirror.RenderTransform = _mirrorTransform;
        _viewport.Children.Add(_stage);
        _viewport.Children.Add(_mirror);
        Child = new Grid { Children = { _backdrop, _viewport } };

        _presenter.SizeChanged += (_, _) => Relayout();
        _timer.Tick += (_, _) => Advance();

        ActualThemeVariantChanged += (_, _) => ApplyTheme();
    }

    #region 属性

    /// <summary>滚动内容（任意对象，字符串亦可）。</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public MarqueeDirection Direction
    {
        get => GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>滚动速度（像素 / 秒）。</summary>
    public double Speed
    {
        get => GetValue(SpeedProperty);
        set => SetValue(SpeedProperty, value);
    }

    public bool IsRunning
    {
        get => GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    /// <summary>是否显示边框。</summary>
    public bool ShowBorder
    {
        get => GetValue(ShowBorderProperty);
        set => SetValue(ShowBorderProperty, value);
    }

    /// <summary>背景图片（可选）：铺满控件内部，位于内容之下。</summary>
    public IImage? BackgroundImage
    {
        get => GetValue(BackgroundImageProperty);
        set => SetValue(BackgroundImageProperty, value);
    }

    /// <summary>循环接缝间距（像素）。</summary>
    public double Gap
    {
        get => GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    #endregion

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ContentProperty)
            _presenter.Content = change.NewValue;
        else if (change.Property == BackgroundImageProperty)
            ApplyBackdrop();
        else if (change.Property == ShowBorderProperty)
            ApplyBorder();
        else if (change.Property == CornerRadiusProperty)
            _backdrop.CornerRadius = CornerRadius;
        else if (change.Property == DirectionProperty || change.Property == SpeedProperty
                 || change.Property == IsRunningProperty || change.Property == GapProperty)
            Relayout();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // 鼠标悬停暂停：停在当前位移，移出后从当前位置继续。
        PointerEntered -= OnPointerOverChanged;
        PointerExited -= OnPointerOverChanged;
        PointerEntered += OnPointerOverChanged;
        PointerExited += OnPointerOverChanged;

        ApplyTheme();
        Relayout();
    }

    private void OnPointerOverChanged(object? sender, PointerEventArgs e) => SyncAnimation();

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        StopAnimation();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Relayout();
    }

    private void ApplyTheme()
    {
        Background = Brush("CardBackgroundBrush") ?? Brushes.White;
        BorderBrush = Brush("ControlStrokeBrush") ?? Brushes.LightGray;
        ApplyBorder();
    }

    private void ApplyBorder()
    {
        BorderThickness = ShowBorder ? new Thickness(1) : new Thickness(0);
    }

    private void ApplyBackdrop()
    {
        _backdrop.CornerRadius = CornerRadius;
        _backdrop.Background = BackgroundImage is IImageBrushSource source
            ? new ImageBrush(source) { Stretch = Stretch.Fill }
            : null;
    }

    /// <summary>按当前内容尺寸与可视宽度重排两份内容，决定是否需要滚动。</summary>
    private void Relayout()
    {
        ApplyBackdrop();

        var viewportWidth = _viewport.Bounds.Width;
        var viewportHeight = _viewport.Bounds.Height;
        var contentWidth = _presenter.Bounds.Width;
        var contentHeight = _presenter.Bounds.Height;

        var scrollable = contentWidth > 0 && viewportWidth > 0 && contentWidth > viewportWidth + 0.5;
        _mirror.IsVisible = scrollable;

        if (scrollable && (double.IsNaN(_mirror.Width) || Math.Abs(_mirror.Width - contentWidth) > 0.5
                           || double.IsNaN(_mirror.Height) || Math.Abs(_mirror.Height - contentHeight) > 0.5))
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

        if (viewportWidth > 0 && viewportHeight > 0)
        {
            var radius = Math.Max(Math.Max(CornerRadius.TopLeft, CornerRadius.TopRight),
                                  Math.Max(CornerRadius.BottomLeft, CornerRadius.BottomRight));
            _viewport.Clip = radius > 0.5
                ? new RectangleGeometry(new Rect(0, 0, viewportWidth, viewportHeight), radius, radius)
                : null;
        }

        if (!scrollable)
        {
            StopAnimation();
            _phase = 0;
            ApplyPosition(0);
            return;
        }

        ApplyPosition(contentWidth);
        SyncAnimation();
    }

    private void ApplyPosition(double contentWidth)
    {
        var period = contentWidth + Math.Max(0d, Gap);

        double first, second;
        if (Direction == MarqueeDirection.RightToLeft)
        {
            // 内容向左走：贴左覆盖可视区起步，位移递减；第二份从右侧接续。
            first = -_phase;
            second = period - _phase;
        }
        else
        {
            // 内容向右走：贴左覆盖可视区起步，位移递增；第二份从左侧准备接续。
            first = _phase;
            second = _phase - period;
        }

        _stageTransform.X = first;
        _mirrorTransform.X = second;
    }

    private void SyncAnimation()
    {
        var shouldRun = IsRunning && Speed > 0 && _mirror.IsVisible
                        && !IsPointerOver
                        && VisualRoot is not null;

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

        var contentWidth = _presenter.Bounds.Width;
        var period = contentWidth + Math.Max(0d, Gap);
        if (period <= 0) return;

        _phase += Speed * delta;
        if (_phase >= period)
            _phase %= period;

        ApplyPosition(contentWidth);
    }

    private IBrush? Brush(string key) =>
        global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var r) == true ? r as IBrush : null;
}
