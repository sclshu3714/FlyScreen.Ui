using System.Windows.Input;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Contracts;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;
using MauiLabel = Microsoft.Maui.Controls.Label;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>工具卡：图标 / 标题 / 状态 / 进度 / 更多菜单。</summary>
public class ToolCard : FlyContentView, IIconControl
{
    private const double CornerRadiusValue = 12;
    private const double BorderStrokeThickness = 2.5;

    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(ToolCard), string.Empty,
            propertyChanged: RefreshOnChanged);

    public static readonly BindableProperty SubtitleProperty =
        BindableProperty.Create(nameof(Subtitle), typeof(string), typeof(ToolCard), string.Empty,
            propertyChanged: RefreshOnChanged);

    public static readonly BindableProperty IconProperty =
        BindableProperty.Create(nameof(Icon), typeof(object), typeof(ToolCard), propertyChanged: RefreshOnChanged);

    public static readonly BindableProperty StatusBrushProperty =
        BindableProperty.Create(nameof(StatusBrush), typeof(Color), typeof(ToolCard), propertyChanged: RefreshOnChanged);

    public static readonly BindableProperty ProgressProperty =
        BindableProperty.Create(nameof(Progress), typeof(double), typeof(ToolCard), 0d,
            propertyChanged: RefreshOnChanged);

    public static readonly BindableProperty IsProgressVisibleProperty =
        BindableProperty.Create(nameof(IsProgressVisible), typeof(bool), typeof(ToolCard), false,
            propertyChanged: RefreshOnChanged);

    public static readonly BindableProperty ProgressStyleProperty =
        BindableProperty.Create(nameof(ProgressStyle), typeof(ToolCardProgressStyle), typeof(ToolCard),
            ToolCardProgressStyle.Bar, propertyChanged: RefreshOnChanged);

    public static readonly BindableProperty MoreCommandProperty =
        BindableProperty.Create(nameof(MoreCommand), typeof(ICommand), typeof(ToolCard));

    public static readonly BindableProperty MoreMenuProperty =
        BindableProperty.Create(nameof(MoreMenu), typeof(Flyout), typeof(ToolCard));

    private readonly Grid _layer;
    private readonly Border _root;
    private readonly Border _iconPlate;
    private readonly ContentView _iconHost = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly MauiLabel _title = new() { FontAttributes = FontAttributes.Bold, FontSize = 14 };
    private readonly MauiLabel _subtitle = new() { FontSize = 12, Margin = new Thickness(0, 2, 0, 0) };
    private readonly Button _more;
    private readonly ProgressBar _barProgress;
    private readonly BoxView _backgroundProgress;
    private readonly RoundRectangle _borderProgress;
    private readonly ContentPresenter _contentSlot = new() { Margin = new Thickness(0, 10, 0, 0) };

    public ToolCard()
    {
        _iconPlate = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Margin = new Thickness(0, 0, 12, 0),
            Content = _iconHost
        };
        _more = new Button
        {
            Appearance = ControlAppearance.Transparent,
            Icon = Symbol.MoreVertical,
            WidthRequest = 28,
            HeightRequest = 28,
            Padding = new Thickness(0)
        };
        _more.Clicked += (_, _) => OnMoreClick();

        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        var titles = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _title, _subtitle } };
        header.Add(_iconPlate, 0, 0);
        header.Add(titles, 1, 0);
        header.Add(_more, 2, 0);

        _barProgress = new ProgressBar { HeightRequest = 4, Margin = new Thickness(0, 10, 0, 0) };
        _backgroundProgress = new BoxView
        {
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Fill,
            Opacity = 0.42,
            WidthRequest = 0,
            IsVisible = false,
            InputTransparent = true
        };
        _borderProgress = new RoundRectangle
        {
            CornerRadius = new CornerRadius(CornerRadiusValue),
            StrokeThickness = BorderStrokeThickness,
            Fill = Colors.Transparent,
            InputTransparent = true,
            IsVisible = false
        };

        var body = new Grid
        {
            Padding = new Thickness(14),
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        body.Add(header, 0, 0);
        body.Add(_barProgress, 0, 1);
        body.Add(_contentSlot, 0, 2);

        _layer = new Grid();
        _layer.Add(_backgroundProgress);
        _layer.Add(body);
        _layer.Add(_borderProgress);

        _root = FlyVisuals.CreateBorder(CornerRadiusValue);
        _root.Content = _layer;
        _root.SizeChanged += (_, _) => UpdateProgressVisuals();
        InitializeTemplate(_root);
    }

    public event EventHandler? MoreClick;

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

    public Color StatusBrush
    {
        get => (Color)GetValue(StatusBrushProperty);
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

    public Flyout? MoreMenu
    {
        get => (Flyout?)GetValue(MoreMenuProperty);
        set => SetValue(MoreMenuProperty, value);
    }

    private void OnMoreClick()
    {
        if (MoreMenu is { } flyout)
        {
            flyout.Placement = FlyoutPlacementMode.Bottom;
            flyout.PlacementTarget = _more;
            flyout.IsOpen = true;
        }

        if (MoreCommand?.CanExecute(null) == true)
            MoreCommand.Execute(null);
        MoreClick?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnRefresh()
    {
        _root.Padding = new Thickness(0);
        _root.BackgroundColor = ThemeColors.Get("CardBg", ThemeColors.Get("CardBackground", Colors.White));
        _root.Stroke = ThemeColors.Get("Line", ThemeColors.Get("StrokeSecondary", Colors.LightGray));
        _iconPlate.BackgroundColor = StatusBrush != default
            ? StatusBrush
            : ThemeColors.Get("SubtleBg", ThemeColors.Get("FillTertiary", Colors.LightGray));
        _iconHost.Content = FlyVisuals.ToView(Icon);
        _title.Text = Title;
        _title.TextColor = ThemeColors.Get("TextPrimary", Colors.Black);
        _subtitle.Text = Subtitle;
        _subtitle.TextColor = ThemeColors.Get("TextSecondary", Colors.Gray);
        _subtitle.IsVisible = !string.IsNullOrEmpty(Subtitle);
        _backgroundProgress.Color = ThemeColors.Get("ToolCardProgress", Colors.DodgerBlue);
        _borderProgress.Stroke = ThemeColors.Get("ToolCardProgress", Colors.DodgerBlue);
        _contentSlot.Content = Content;
        _contentSlot.IsVisible = Content is not null;
        UpdateProgressVisuals();
    }

    private void UpdateProgressVisuals()
    {
        var visible = IsProgressVisible;
        var style = ProgressStyle;
        var progress = Math.Clamp(Progress, 0, 100);
        var w = _root.Width;

        _barProgress.Value = progress;
        _barProgress.IsVisible = visible && style == ToolCardProgressStyle.Bar;

        var showBg = visible && style == ToolCardProgressStyle.Background;
        _backgroundProgress.IsVisible = showBg;
        _backgroundProgress.WidthRequest = showBg && w > 0 ? w * progress / 100d : 0;

        var showBorder = visible && style == ToolCardProgressStyle.Border;
        _borderProgress.IsVisible = showBorder;
        if (showBorder)
            UpdateBorderProgressPath(progress, _root.Width, _root.Height);
    }

    private void UpdateBorderProgressPath(double progress, double width, double height)
    {
        if (width <= 0 || height <= 0)
            return;

        var t = BorderStrokeThickness;
        var rw = Math.Max(0, width - t);
        var rh = Math.Max(0, height - t);
        var cr = Math.Min(CornerRadiusValue, Math.Min(rw, rh) / 2d);
        _borderProgress.CornerRadius = new CornerRadius(cr);
        _borderProgress.StrokeThickness = t;

        // MAUI StrokeDashArray 与 WPF 相同：值为笔宽倍数，不是绝对 DIP
        var perimeter = 2d * (rw + rh - 4d * cr) + 2d * Math.PI * cr;
        var filled = Math.Max(0.0001, perimeter * progress / 100d);
        var gap = Math.Max(0.0001, perimeter - filled);
        _borderProgress.StrokeDashArray = new DoubleCollection { filled / t, gap / t };
        _borderProgress.StrokeDashOffset = 0;
    }
}
