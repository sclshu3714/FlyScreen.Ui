using FlyScreen.Ui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Layouts;
using FlyScreen.Ui.Maui;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 滚动块（跑马灯）：把内容按 <see cref="Direction"/> 匀速滚动，内容宽于可视区时循环。
/// 支持左右方向、边框显隐、背景色 / 背景图片。
/// 文本模式（<see cref="Text"/> 非空且未设置 <see cref="MarqueeContent"/>）为双份无缝循环；
/// 任意视图模式受 MAUI 无法复制视觉树的限制，为单份循环。
/// </summary>
[ContentProperty(nameof(MarqueeContent))]
public class MarqueeBlock : Border
{
    private const string ScrollAnimation = "FlyMarqueeBlockScroll";

    public static readonly BindableProperty MarqueeContentProperty =
        BindableProperty.Create(nameof(MarqueeContent), typeof(View), typeof(MarqueeBlock), null,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).RebuildStage());

    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(MarqueeBlock), null,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).RebuildStage());

    public static readonly BindableProperty TextColorProperty =
        BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(MarqueeBlock), null,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).RebuildStage());

    public static readonly BindableProperty FontSizeProperty =
        BindableProperty.Create(nameof(FontSize), typeof(double), typeof(MarqueeBlock), 14d,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).RebuildStage());

    public static readonly BindableProperty DirectionProperty =
        BindableProperty.Create(nameof(Direction), typeof(MarqueeDirection), typeof(MarqueeBlock),
            MarqueeDirection.RightToLeft,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).RestartScroll());

    public static readonly BindableProperty SpeedProperty =
        BindableProperty.Create(nameof(Speed), typeof(double), typeof(MarqueeBlock), 60d,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).RestartScroll());

    public static readonly BindableProperty IsRunningProperty =
        BindableProperty.Create(nameof(IsRunning), typeof(bool), typeof(MarqueeBlock), true,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).Relayout());

    public static readonly BindableProperty ShowBorderProperty =
        BindableProperty.Create(nameof(ShowBorder), typeof(bool), typeof(MarqueeBlock), true,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).ApplyBorder());

    public static readonly BindableProperty BackgroundImageProperty =
        BindableProperty.Create(nameof(BackgroundImage), typeof(ImageSource), typeof(MarqueeBlock), null,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).ApplyBackdrop());

    public static readonly BindableProperty GapProperty =
        BindableProperty.Create(nameof(Gap), typeof(double), typeof(MarqueeBlock), 0d,
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).RestartScroll());

    public static readonly BindableProperty CornerRadiusProperty =
        BindableProperty.Create(nameof(CornerRadius), typeof(CornerRadius), typeof(MarqueeBlock), new CornerRadius(8),
            propertyChanged: (b, _, _) => ((MarqueeBlock)b).ApplyCorner());

    private readonly Image _backdrop = new() { Aspect = Aspect.AspectFill, InputTransparent = true };
    private readonly Grid _viewport = new() { IsClippedToBounds = true };    private readonly ContentView _stage = new();

    /// <summary>文本模式下的首份 / 接续份标签；接续份只在需要滚动时显示。</summary>
    private Label? _textHead;
    private Label? _textTail;

    private bool _running;
    private double _runningPeriod;
    private MarqueeDirection _runningDirection;
    private bool _hovering;

    // 布局回环守卫：Relayout 会改 AbsoluteLayout 边界与 Clip，二者都会反向触发 SizeChanged，
    // 不设防会形成 Relayout → 布局 → SizeChanged → Relayout 的无限递归（WinUI 上表现为进程直接崩溃）。
    private bool _inRelayout;
    private double _lastTop = double.NaN;
    private Size _lastClip = Size.Zero;

    public MarqueeBlock()
    {
        Padding = 0;
        StrokeThickness = 1;
        ApplyTheme();

        _viewport.HorizontalOptions = LayoutOptions.Fill;
        _viewport.VerticalOptions = LayoutOptions.Fill;
        // 舞台放在 Auto 列：Auto 列会以无限宽测量子元素，内容才能保持自己的自然宽度；
        // 若直接放在 * 列，内容会被父级约束压到可视宽度，UnitWidth 判成「不比可视区宽」→ 永远不滚。
        _viewport.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _viewport.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        _stage.HorizontalOptions = LayoutOptions.Start;
        _stage.VerticalOptions = LayoutOptions.Center;
        _viewport.Children.Add(_stage);
        Grid.SetColumn(_stage, 0);
        Grid.SetRow(_stage, 0);

        var root = new Grid { Background = Brush.Transparent };
        // 显式 * 定义：不写时 MAUI 的隐式行列按内容尺寸撑开，_viewport 会等于内容宽度，
        // 于是「内容宽于可视区」永远不成立 → 永远不滚。这里固定成填满控件。
        root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        root.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        root.Children.Add(_backdrop);
        root.Children.Add(_viewport);
        Content = root;

        _stage.SizeChanged += (_, _) => Relayout();
        _viewport.SizeChanged += (_, _) => Relayout();
        SizeChanged += (_, _) => Relayout();

        // 鼠标悬停暂停：停在当前位移继续阅读，移出后恢复滚动。
        // MAUI 的 PointerGestureRecognizer 在此控件上收不到事件，改为挂平台元素的指针进出事件。
        HandlerChanged += (_, _) => AttachPlatformHover();
        Loaded += (_, _) => AttachPlatformHover();
    }

    #region 属性

    /// <summary>滚动内容（任意视图）。</summary>
    public View? MarqueeContent
    {
        get => (View?)GetValue(MarqueeContentProperty);
        set => SetValue(MarqueeContentProperty, value);
    }

    /// <summary>滚动文本（简洁用法，双份无缝循环）。</summary>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Color? TextColor
    {
        get => (Color?)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public MarqueeDirection Direction
    {
        get => (MarqueeDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>滚动速度（像素 / 秒）。</summary>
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

    /// <summary>是否显示边框。</summary>
    public bool ShowBorder
    {
        get => (bool)GetValue(ShowBorderProperty);
        set => SetValue(ShowBorderProperty, value);
    }

    /// <summary>背景图片（可选）：铺满控件内部，位于内容之下。</summary>
    public ImageSource? BackgroundImage
    {
        get => (ImageSource?)GetValue(BackgroundImageProperty);
        set => SetValue(BackgroundImageProperty, value);
    }

    /// <summary>循环接缝间距（像素）。</summary>
    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    /// <summary>圆角。</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    #endregion

    private bool TextMode => MarqueeContent is null && !string.IsNullOrEmpty(Text);

    /// <summary>重建滚动舞台：文本模式双份无缝，视图模式单份。</summary>
    private void RebuildStage()
    {
        _stage.TranslationX = 0;

        if (TextMode)
        {
            var stack = new HorizontalStackLayout { Spacing = Math.Max(0, Gap) };
            _textHead = CreateLabel();
            _textTail = CreateLabel();
            // 接续份先隐藏：内容不超过可视宽时不该出现第二份（否则看起来是重复文本）；
            // 真正需要滚动时由 Relayout 打开。
            _textTail.IsVisible = false;
            stack.Children.Add(_textHead);
            stack.Children.Add(_textTail);
            _stage.Content = stack;
        }
        else
        {
            _textHead = null;
            _textTail = null;
            _stage.Content = MarqueeContent;
        }

        Relayout();
    }

    private Label CreateLabel() => new()
    {
        Text = Text,
        TextColor = TextColor ?? ThemeColors.Get("TextPrimary", Colors.Black),
        FontSize = FontSize,
        LineBreakMode = LineBreakMode.NoWrap,
        VerticalOptions = LayoutOptions.Center
    };

    private void ApplyTheme()
    {
        Background = new SolidColorBrush(ThemeColors.Get("CardBackground", Colors.White));
        Stroke = new SolidColorBrush(ThemeColors.Get("ControlStroke", Color.FromArgb("#D1D5DB")));
        ApplyBorder();
        ApplyCorner();
    }

    private void ApplyCorner()
    {
        StrokeShape = new RoundRectangle { CornerRadius = CornerRadius };
        Relayout();
    }

    private void ApplyBorder() => StrokeThickness = ShowBorder ? 1 : 0;

    private void ApplyBackdrop()
    {
        _backdrop.Source = BackgroundImage;
        _backdrop.IsVisible = BackgroundImage is not null;
    }

    /// <summary>单份内容宽度（文本模式取首份标签宽度，避免依赖接续份是否可见）。</summary>
    private double UnitWidth()
    {
        if (TextMode)
            return Math.Max(0, _textHead?.Width ?? 0);
        return Math.Max(0, _stage.Width);
    }

    private void Relayout()
    {
        if (_inRelayout) return;
        _inRelayout = true;
        try
        {
            RelayoutCore();
        }
        finally
        {
            _inRelayout = false;
        }
    }

    private void RelayoutCore()
    {
        ApplyBackdrop();

        var viewportWidth = _viewport.Width;
        var viewportHeight = _viewport.Height;
        var unit = UnitWidth();
        var contentHeight = _stage.Height;

        if (viewportWidth <= 0 || viewportHeight <= 0) return;

        // 裁减交给 _viewport.IsClippedToBounds，不再写 Clip：
        // WinUI 上反复给面板换 RoundRectangleGeometry 会反向触发一轮又一轮测量，
        // 表现为整页白屏 / 拖不动。
        _lastClip = new Size(viewportWidth, viewportHeight);

        // 只有单份内容宽于可视区才需要滚动；接续份的显隐与「是否需要滚动」绑定，
        // 不受暂停/悬停影响，否则暂停时会让整行内容宽度跳变（表现为闪一下、位移回跳）。
        var needsScroll = unit > viewportWidth + 0.5;
        if (TextMode && _textTail is not null && _textTail.IsVisible != needsScroll)
            _textTail.IsVisible = needsScroll;

        if (needsScroll && IsRunning && !_hovering && Speed > 0)
            RestartScroll();
        else
            StopScroll(parkPosition: _hovering && needsScroll);
    }

    private void RestartScroll()
    {
        var unit = UnitWidth();
        var viewportWidth = _viewport.Width;
        if (unit <= 0 || viewportWidth <= 0 || unit <= viewportWidth + 0.5 || !IsRunning || Speed <= 0 || _hovering)
        {
            StopScroll(parkPosition: _hovering);
            return;
        }

        var period = unit + Math.Max(0d, Gap);
        var rtl = Direction == MarqueeDirection.RightToLeft;

        // 已在跑且参数没变：别打断（否则每次 Relayout 都会把动画从头重启，看起来"不动"）。
        if (_running && Math.Abs(_runningPeriod - period) < 0.5 && _runningDirection == Direction) return;

        this.AbortAnimation(ScrollAnimation);
        _running = true;
        _runningPeriod = period;
        _runningDirection = Direction;

        // 从当前位移接着走：悬停恢复时不要跳回起点。
        var current = _stage.TranslationX;
        var from = rtl ? Math.Min(0d, Math.Max(-period, current)) : Math.Max(0d, Math.Min(period, current));
        RunSegment(from, period, rtl);
    }

    /// <summary>跑一段 from → 终点；结束后回到起点继续下一轮，形成无缝循环。</summary>
    private void RunSegment(double from, double period, bool rtl)
    {
        var to = rtl ? -period : period;
        var distance = Math.Abs(to - from);
        if (distance <= 0.5)
        {
            _stage.TranslationX = 0;
            from = 0;
            distance = period;
            to = rtl ? -period : period;
        }

        var duration = (uint)Math.Max(16, distance / Math.Max(1d, Speed) * 1000);

        new Animation(v => _stage.TranslationX = v, from, to, Easing.Linear)
            .Commit(this, ScrollAnimation, length: duration, easing: Easing.Linear,
                finished: (_, canceled) =>
                {
                    if (canceled || !_running) return;
                    // 双份内容的第二轮正好接上第一轮起点。
                    _stage.TranslationX = 0;
                    RunSegment(0, period, rtl);
                });
    }

    private void StopScroll(bool parkPosition = false)
    {
        if (_running)
        {
            _running = false;
            this.AbortAnimation(ScrollAnimation);
        }

        if (!parkPosition)
            _stage.TranslationX = 0;
    }

    #region 悬停暂停

    private bool _hoverWatchStarted;

    /// <summary>
    /// 启动鼠标位置轮询。
    /// 该控件的平台元素上收不到 PointerEntered/PointerExited，MAUI 手势亦不回调，故只能轮询光标位置。
    /// </summary>
    private void AttachPlatformHover()
    {
        if (_hoverWatchStarted || !OperatingSystem.IsWindows()) return;
        _hoverWatchStarted = true;

        var timer = Dispatcher.CreateTimer();
        _hoverTimer = timer;
        timer.Interval = TimeSpan.FromMilliseconds(120);
        timer.Tick += (_, _) =>
        {
            // 控件已从可视树摘下时停止轮询，避免后台空转。
            if (Handler is null)
            {
                timer.Stop();
                _hoverWatchStarted = false;
                _hoverTimer = null;
                return;
            }

            var inside = IsPointerInside();
            if (inside == _hovering) return;
            if (inside)
                PauseOnHover();
            else
                ResumeAfterHover();
        };
        timer.Start();
    }

    private Microsoft.Maui.Dispatching.IDispatcherTimer? _hoverTimer;

    private bool IsPointerInside()
    {
        if (Handler?.PlatformView is not { } view || Width <= 0 || Height <= 0) return false;
        if (!GetCursorPos(out var cursor)) return false;
        if (!TryGetClientOrigin(out var origin, out var scale)) return false;
        if (!TryGetViewOrigin(view, out var x, out var y)) return false;

        var px = (cursor.X - origin.X) / scale;
        var py = (cursor.Y - origin.Y) / scale;
        return px >= x && px <= x + Width && py >= y && py <= y + Height;
    }

    private static IntPtr _windowHandle;

    private static bool TryGetClientOrigin(out POINT origin, out double scale)
    {
        origin = default;
        scale = 1;
        if (_windowHandle == IntPtr.Zero)
            _windowHandle = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
        if (_windowHandle == IntPtr.Zero) return false;

        var point = default(POINT);
        if (!ClientToScreen(_windowHandle, ref point)) return false;

        origin = point;
        var dpi = GetDpiForWindow(_windowHandle);
        scale = dpi > 96 ? dpi / 96.0 : 1.0;
        return true;
    }

    private System.Reflection.MethodInfo? _transformToVisual;
    private System.Reflection.MethodInfo? _transformPoint;

    /// <summary>控件在窗口客户区内的位置（DIP），取自平台 TransformToVisual。</summary>
    private bool TryGetViewOrigin(object view, out double x, out double y)
    {
        x = 0;
        y = 0;

        _transformToVisual ??= view.GetType()
            .GetMethods()
            .FirstOrDefault(m => m.Name == "TransformToVisual" && m.GetParameters().Length == 1);
        if (_transformToVisual is null) return false;

        object? transform;
        try
        {
            transform = _transformToVisual.Invoke(view, new object?[] { null });
        }
        catch
        {
            return false;
        }

        if (transform is null) return false;

        _transformPoint ??= transform.GetType().GetMethod("TransformPoint");
        var method = _transformPoint;
        if (method is null) return false;

        var pointType = method.GetParameters()[0].ParameterType;
        var result = method.Invoke(transform, new[] { Activator.CreateInstance(pointType, 0.0, 0.0) });
        if (result is null) return false;

        x = Convert.ToDouble(result.GetType().GetProperty("X")?.GetValue(result));
        y = Convert.ToDouble(result.GetType().GetProperty("Y")?.GetValue(result));
        return true;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr hwnd, ref POINT point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private void PauseOnHover()
    {
        if (_hovering) return;
        _hovering = true;
        StopScroll(parkPosition: true);
    }

    private void ResumeAfterHover()
    {
        if (!_hovering) return;
        _hovering = false;
        Relayout();
    }

    #endregion
}
