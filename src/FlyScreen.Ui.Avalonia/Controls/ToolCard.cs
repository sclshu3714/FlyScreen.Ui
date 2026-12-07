using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Contracts;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Icons;
namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>工具卡：图标 / 标题 / 状态 / 进度 / 更多菜单。</summary>
public class ToolCard : Border, IIconControl
{
    private const double CornerRadiusValue = 12;
    private const double BorderStrokeThickness = 2.5;

    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<ToolCard, string>(nameof(Title), string.Empty);

    public static readonly StyledProperty<string> SubtitleProperty =
        AvaloniaProperty.Register<ToolCard, string>(nameof(Subtitle), string.Empty);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<ToolCard, object?>(nameof(Icon));

    public static readonly StyledProperty<IBrush?> StatusBrushProperty =
        AvaloniaProperty.Register<ToolCard, IBrush?>(nameof(StatusBrush));

    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<ToolCard, double>(nameof(Progress));

    public static readonly StyledProperty<bool> IsProgressVisibleProperty =
        AvaloniaProperty.Register<ToolCard, bool>(nameof(IsProgressVisible));

    public static readonly StyledProperty<ToolCardProgressStyle> ProgressStyleProperty =
        AvaloniaProperty.Register<ToolCard, ToolCardProgressStyle>(nameof(ProgressStyle), ToolCardProgressStyle.Bar);

    public static readonly StyledProperty<ICommand?> MoreCommandProperty =
        AvaloniaProperty.Register<ToolCard, ICommand?>(nameof(MoreCommand));

    public static readonly StyledProperty<ContextMenu?> MoreMenuProperty =
        AvaloniaProperty.Register<ToolCard, ContextMenu?>(nameof(MoreMenu));

    public static readonly StyledProperty<object?> ContentProperty =
        ContentControl.ContentProperty.AddOwner<ToolCard>();

    private readonly Border _iconPlate;
    private readonly ContentPresenter _iconHost = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBlock _title = new() { FontWeight = FontWeight.SemiBold, FontSize = 14 };
    private readonly TextBlock _subtitle = new() { FontSize = 12, Margin = new Thickness(0, 2, 0, 0) };
    private readonly Button _more;
    private readonly ProgressBar _barProgress;
    private readonly Border _backgroundProgress;
    private readonly Rectangle _borderProgress;
    private readonly ContentPresenter _contentSlot = new() { Margin = new Thickness(0, 10, 0, 0) };
    private readonly Grid _body;

    public ToolCard()
    {
        CornerRadius = new CornerRadius(CornerRadiusValue);
        // 边框进度描边落在边缘，禁止裁掉外半圈
        ClipToBounds = false;
        BorderThickness = new Thickness(1);
        ClipToBounds = true;
        Padding = new Thickness(0);

        _iconPlate = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 12, 0),
            Child = _iconHost
        };

        _more = new Button
        {
            Appearance = ControlAppearance.Transparent,
            Icon = Symbol.MoreVertical,
            Width = 28,
            Height = 28,
            Padding = new Thickness(0),
            Focusable = false
        };
        _more.Click += (_, _) => OnMoreClick();

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        var titles = new StackPanel
        {
            Spacing = 0,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _title, _subtitle }
        };
        header.Children.Add(_iconPlate);
        header.Children.Add(titles);
        header.Children.Add(_more);
        Grid.SetColumn(titles, 1);
        Grid.SetColumn(_more, 2);

        _barProgress = new ProgressBar { Height = 4, Margin = new Thickness(0, 10, 0, 0), Maximum = 100 };
        _backgroundProgress = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            IsHitTestVisible = false,
            Opacity = 0.42,
            Width = 0,
            IsVisible = false
        };
        _borderProgress = new Rectangle
        {
            RadiusX = CornerRadiusValue,
            RadiusY = CornerRadiusValue,
            StrokeThickness = BorderStrokeThickness,
            Fill = Brushes.Transparent,
            IsHitTestVisible = false,
            IsVisible = false,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round
        };

        _body = new Grid
        {
            Margin = new Thickness(14),
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            },
            Children = { header, _barProgress, _contentSlot }
        };
        Grid.SetRow(_barProgress, 1);
        Grid.SetRow(_contentSlot, 2);

        var layer = new Grid { Children = { _backgroundProgress, _body, _borderProgress } };
        Child = layer;

        SizeChanged += (_, _) => UpdateProgressVisuals();
        FlyTheme.Track(this, ApplyTheme);
    }

    public event EventHandler? MoreClick;

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public IBrush? StatusBrush
    {
        get => GetValue(StatusBrushProperty);
        set => SetValue(StatusBrushProperty, value);
    }

    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public bool IsProgressVisible
    {
        get => GetValue(IsProgressVisibleProperty);
        set => SetValue(IsProgressVisibleProperty, value);
    }

    public ToolCardProgressStyle ProgressStyle
    {
        get => GetValue(ProgressStyleProperty);
        set => SetValue(ProgressStyleProperty, value);
    }

    public ICommand? MoreCommand
    {
        get => GetValue(MoreCommandProperty);
        set => SetValue(MoreCommandProperty, value);
    }

    public ContextMenu? MoreMenu
    {
        get => GetValue(MoreMenuProperty);
        set => SetValue(MoreMenuProperty, value);
    }

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty || change.Property == SubtitleProperty ||
            change.Property == IconProperty || change.Property == StatusBrushProperty ||
            change.Property == ProgressProperty || change.Property == IsProgressVisibleProperty ||
            change.Property == ProgressStyleProperty || change.Property == ContentProperty ||
            change.Property == MoreMenuProperty)
            ApplyTheme();
    }

    private void OnMoreClick()
    {
        if (MoreMenu is { } menu)
        {
            menu.Placement = PlacementMode.Bottom;
            menu.PlacementTarget = _more;
            menu.Open(_more);
        }

        if (MoreCommand?.CanExecute(null) == true)
            MoreCommand.Execute(null);
        MoreClick?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyTheme()
    {
        Background = Brush("CardBg") ?? Brush("CardBackgroundBrush") ?? Brushes.White;
        BorderBrush = Brush("Line") ?? Brush("StrokeSecondaryBrush") ?? Brushes.LightGray;
        _iconPlate.Background = StatusBrush ?? Brush("SubtleBg") ?? Brush("FillTertiaryBrush") ?? Brushes.Gainsboro;
        _iconHost.Content = Icon;
        _title.Text = Title;
        _title.Foreground = Brush("TextPrimaryBrush") ?? Brushes.Black;
        _subtitle.Text = Subtitle;
        _subtitle.Foreground = Brush("TextSecondaryBrush") ?? Brushes.Gray;
        _subtitle.IsVisible = !string.IsNullOrEmpty(Subtitle);
        _backgroundProgress.Background = Brush("ToolCardProgress") ?? Brush("AccentFillBrush") ?? Brushes.DodgerBlue;
        _borderProgress.Stroke = Brush("ToolCardProgress") ?? Brush("AccentFillBrush") ?? Brushes.DodgerBlue;
        _contentSlot.Content = Content;
        _contentSlot.IsVisible = Content is not null;
        UpdateProgressVisuals();
    }

    private void UpdateProgressVisuals()
    {
        var visible = IsProgressVisible;
        var style = ProgressStyle;
        var progress = Math.Clamp(Progress, 0, 100);
        var w = Bounds.Width;

        _barProgress.Value = progress;
        _barProgress.IsVisible = visible && style == ToolCardProgressStyle.Bar;

        var showBg = visible && style == ToolCardProgressStyle.Background;
        _backgroundProgress.IsVisible = showBg;
        _backgroundProgress.Width = showBg && w > 0 ? w * progress / 100d : 0;

        var showBorder = visible && style == ToolCardProgressStyle.Border;
        _borderProgress.IsVisible = showBorder;
        if (showBorder)
            UpdateBorderProgressPath(progress, Bounds.Width, Bounds.Height);
    }

    private void UpdateBorderProgressPath(double progress, double width, double height)
    {
        if (width <= 0 || height <= 0)
            return;

        var t = BorderStrokeThickness;
        var rw = Math.Max(0, width - t);
        var rh = Math.Max(0, height - t);
        var cr = Math.Min(CornerRadiusValue, Math.Min(rw, rh) / 2d);
        _borderProgress.RadiusX = cr;
        _borderProgress.RadiusY = cr;
        _borderProgress.StrokeThickness = t;

        // Avalonia Pen 与 WPF 相同：Dash 值 × Thickness 才是 DIP
        var perimeter = 2d * (rw + rh - 4d * cr) + 2d * Math.PI * cr;
        var filled = Math.Max(0.0001, perimeter * progress / 100d);
        var gap = Math.Max(0.0001, perimeter - filled);
        _borderProgress.StrokeDashArray = [filled / t, gap / t];
        _borderProgress.StrokeDashOffset = 0;
    }

    private IBrush? Brush(string key) =>
        global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var r) == true
            ? r as IBrush
            : null;
}
