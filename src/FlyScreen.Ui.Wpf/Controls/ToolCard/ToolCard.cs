using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Controls;

/// <summary>工具卡：图标 / 标题 / 状态 / 进度 / 更多菜单。</summary>
public class ToolCard : ContentControl, IIconControl
{
    private const double CornerRadiusValue = 12;
    private const double BorderStrokeThickness = 2.5;

    private ButtonBase? _moreButton;
    private FrameworkElement? _layoutRoot;
    private Border? _root;
    private Border? _backgroundClipHost;
    private Border? _backgroundProgress;
    private ProgressBar? _barProgress;
    private Rectangle? _borderProgress;
    private FrameworkElement? _contentPresenter;
    private Brush? _defaultBorderBrush;

    static ToolCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolCard),
            new FrameworkPropertyMetadata(typeof(ToolCard)));
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ToolCard),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(ToolCard),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(object), typeof(ToolCard));

    public static readonly DependencyProperty StatusBrushProperty =
        DependencyProperty.Register(nameof(StatusBrush), typeof(Brush), typeof(ToolCard),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(double), typeof(ToolCard),
            new PropertyMetadata(0d, OnProgressVisualChanged));

    public static readonly DependencyProperty IsProgressVisibleProperty =
        DependencyProperty.Register(nameof(IsProgressVisible), typeof(bool), typeof(ToolCard),
            new PropertyMetadata(false, OnProgressVisualChanged));

    public static readonly DependencyProperty ProgressStyleProperty =
        DependencyProperty.Register(nameof(ProgressStyle), typeof(ToolCardProgressStyle), typeof(ToolCard),
            new PropertyMetadata(ToolCardProgressStyle.Bar, OnProgressVisualChanged));

    public static readonly DependencyProperty MoreCommandProperty =
        DependencyProperty.Register(nameof(MoreCommand), typeof(ICommand), typeof(ToolCard));

    public static readonly DependencyProperty MoreMenuProperty =
        DependencyProperty.Register(nameof(MoreMenu), typeof(ContextMenu), typeof(ToolCard));

    public static readonly RoutedEvent MoreClickEvent =
        EventManager.RegisterRoutedEvent(nameof(MoreClick), RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(ToolCard));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public Brush? StatusBrush
    {
        get => (Brush?)GetValue(StatusBrushProperty);
        set => SetValue(StatusBrushProperty, value);
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public bool IsProgressVisible
    {
        get => (bool)GetValue(IsProgressVisibleProperty);
        set => SetValue(IsProgressVisibleProperty, value);
    }

    public ToolCardProgressStyle ProgressStyle
    {
        get => (ToolCardProgressStyle)GetValue(ProgressStyleProperty);
        set => SetValue(ProgressStyleProperty, value);
    }

    public ICommand? MoreCommand
    {
        get => (ICommand?)GetValue(MoreCommandProperty);
        set => SetValue(MoreCommandProperty, value);
    }

    /// <summary>更多按钮点击时弹出的菜单（建议套用 ToolCardContextMenu / ToolCardMenuItem）。</summary>
    public ContextMenu? MoreMenu
    {
        get => (ContextMenu?)GetValue(MoreMenuProperty);
        set => SetValue(MoreMenuProperty, value);
    }

    public event RoutedEventHandler MoreClick
    {
        add => AddHandler(MoreClickEvent, value);
        remove => RemoveHandler(MoreClickEvent, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_moreButton is not null)
            _moreButton.Click -= OnMoreClick;
        if (_layoutRoot is not null)
            _layoutRoot.SizeChanged -= OnRootSizeChanged;

        _moreButton = GetTemplateChild("PART_MoreButton") as ButtonBase;
        _layoutRoot = GetTemplateChild("PART_LayoutRoot") as FrameworkElement;
        _root = GetTemplateChild("PART_Root") as Border;
        _backgroundClipHost = GetTemplateChild("PART_BackgroundClipHost") as Border;
        _backgroundProgress = GetTemplateChild("PART_BackgroundProgress") as Border;
        _barProgress = GetTemplateChild("PART_BarProgress") as ProgressBar;
        _borderProgress = GetTemplateChild("PART_BorderProgress") as Rectangle;
        _contentPresenter = GetTemplateChild("PART_Content") as FrameworkElement;
        _defaultBorderBrush = BorderBrush;

        if (_moreButton is not null)
            _moreButton.Click += OnMoreClick;
        if (_layoutRoot is not null)
            _layoutRoot.SizeChanged += OnRootSizeChanged;

        UpdateProgressVisuals();
    }

    private static void OnProgressVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ToolCard)d).UpdateProgressVisuals();

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e) => UpdateProgressVisuals();

    private void OnMoreClick(object sender, RoutedEventArgs e)
    {
        if (MoreMenu is { } menu)
        {
            menu.PlacementTarget = (UIElement?)_moreButton ?? this;
            menu.Placement = PlacementMode.Bottom;
            menu.HorizontalOffset = 0;
            menu.VerticalOffset = 4;
            menu.IsOpen = true;
        }

        if (MoreCommand?.CanExecute(null) == true)
            MoreCommand.Execute(null);

        RaiseEvent(new RoutedEventArgs(MoreClickEvent, this));
    }

    private void UpdateProgressVisuals()
    {
        if (_layoutRoot is null)
            return;

        var w = _layoutRoot.ActualWidth;
        var h = _layoutRoot.ActualHeight;
        var visible = IsProgressVisible;
        var style = ProgressStyle;
        var progress = Math.Clamp(Progress, 0, 100);

        if (_backgroundClipHost is not null)
        {
            _backgroundClipHost.Clip = w > 0 && h > 0
                ? new RectangleGeometry(new Rect(0, 0, w, h), CornerRadiusValue, CornerRadiusValue)
                : null;
        }

        if (_contentPresenter is not null)
        {
            var hasContent = Content is not null;
            _contentPresenter.Visibility = hasContent ? Visibility.Visible : Visibility.Collapsed;
            _contentPresenter.Margin = hasContent ? new Thickness(0, 10, 0, 0) : new Thickness(0);
        }

        if (_barProgress is not null)
        {
            _barProgress.Visibility = visible && style == ToolCardProgressStyle.Bar
                ? Visibility.Visible
                : Visibility.Collapsed;
            if (_barProgress.Visibility == Visibility.Visible)
                _barProgress.Value = progress;
        }

        if (_backgroundProgress is not null)
        {
            var showBg = visible && style == ToolCardProgressStyle.Background;
            _backgroundProgress.Visibility = showBg ? Visibility.Visible : Visibility.Collapsed;
            _backgroundProgress.Width = showBg && w > 0 ? w * progress / 100d : 0;
        }

        var showBorder = visible && style == ToolCardProgressStyle.Border;
        if (_root is not null)
        {
            // 边框进度时保留细线底轨，进度描边叠在上面
            if (showBorder)
            {
                _root.BorderBrush = TryFindResource("Line") as Brush
                                    ?? _defaultBorderBrush
                                    ?? BorderBrush;
            }
            else if (_defaultBorderBrush is not null)
            {
                _root.BorderBrush = BorderBrush;
            }
        }

        if (_borderProgress is not null)
        {
            _borderProgress.Visibility = showBorder ? Visibility.Visible : Visibility.Collapsed;
            if (showBorder)
                UpdateBorderProgressPath(progress, w, h);
        }
    }

    private void UpdateBorderProgressPath(double progress, double width, double height)
    {
        if (_borderProgress is null || width <= 0 || height <= 0)
            return;

        // Rectangle 铺满布局根；WPF/Skia Dash 单位 = 笔宽倍数（未 /t 时约在 Progress≈100/Thickness 处跑满）
        var t = BorderStrokeThickness;
        var rw = Math.Max(0, width - t);
        var rh = Math.Max(0, height - t);
        var cr = Math.Min(CornerRadiusValue, Math.Min(rw, rh) / 2d);
        _borderProgress.RadiusX = cr;
        _borderProgress.RadiusY = cr;
        _borderProgress.StrokeThickness = t;
        _borderProgress.StrokeDashCap = PenLineCap.Flat;

        var perimeter = ApproximateRoundedRectPerimeter(rw, rh, cr);
        var filled = Math.Max(0.0001, perimeter * progress / 100d);
        var gap = Math.Max(0.0001, perimeter - filled);
        _borderProgress.StrokeDashArray = new DoubleCollection { filled / t, gap / t };
        _borderProgress.StrokeDashOffset = 0;
    }

    private static double ApproximateRoundedRectPerimeter(double width, double height, double radius)
    {
        var r = Math.Max(0, radius);
        return 2d * (width + height - 4d * r) + 2d * Math.PI * r;
    }
}
