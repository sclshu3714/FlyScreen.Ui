using FlyScreen.Ui.Loading;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 加载遮罩（合并 HandyControl 加载条）：
/// <see cref="Kind"/> 选择 Line / LineLarge / Circle / CircleLight；可铺满区域 + 可选 Scrim + Message。
/// </summary>
public sealed class LoadingOverlay : Grid
{
    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(
        nameof(IsActive), typeof(bool), typeof(LoadingOverlay), false,
        propertyChanged: OnIsActiveChanged);

    public static readonly BindableProperty MessageProperty = BindableProperty.Create(
        nameof(Message), typeof(string), typeof(LoadingOverlay), null,
        propertyChanged: OnMessageChanged);

    public static readonly BindableProperty ShowScrimProperty = BindableProperty.Create(
        nameof(ShowScrim), typeof(bool), typeof(LoadingOverlay), true,
        propertyChanged: OnShowScrimChanged);

    public static readonly BindableProperty KindProperty = BindableProperty.Create(
        nameof(Kind), typeof(LoadingIndicatorKind), typeof(LoadingOverlay), LoadingIndicatorKind.Circle,
        propertyChanged: OnKindChanged);

    public static readonly BindableProperty SpinnerSizeProperty = BindableProperty.Create(
        nameof(SpinnerSize), typeof(double), typeof(LoadingOverlay), 40d,
        propertyChanged: OnSpinnerSizeChanged);

    private static readonly Color DefaultScrimColor = Color.FromArgb("#66000000");
    private static readonly Color DefaultMessageColor = Color.FromArgb("#E2E8F0");
    private static readonly Color LightDotColor = Colors.White;
    private static readonly Color LineLargeColor = Color.FromArgb("#8B5CF6");

    private readonly VerticalStackLayout _content;
    private readonly Border _accentHost;
    private readonly Label _message;
    private LoadingBase? _loading;

    public LoadingOverlay()
    {
        InputTransparent = true;
        IsVisible = false;
        BackgroundColor = DefaultScrimColor;
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;
        ZIndex = 1000;

        _message = new Label
        {
            FontSize = 13,
            TextColor = DefaultMessageColor,
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center,
            IsVisible = false
        };

        _accentHost = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = 10,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            IsVisible = false
        };

        _content = new VerticalStackLayout
        {
            Spacing = 0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        Children.Add(_content);

        RebuildIndicator();
        FlyVisuals.TrackTheme(this, ApplyTheme);
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public string? Message
    {
        get => (string?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public bool ShowScrim
    {
        get => (bool)GetValue(ShowScrimProperty);
        set => SetValue(ShowScrimProperty, value);
    }

    public LoadingIndicatorKind Kind
    {
        get => (LoadingIndicatorKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public double SpinnerSize
    {
        get => (double)GetValue(SpinnerSizeProperty);
        set => SetValue(SpinnerSizeProperty, value);
    }

    public void Show(string? message = null)
    {
        if (message is not null)
            Message = message;
        IsActive = true;
    }

    public void Hide() => IsActive = false;

    private void ApplyTheme()
    {
        _accentHost.BackgroundColor = ThemeColors.Get("Accent", Color.FromArgb("#60A5FA"));
        if (ShowScrim)
            BackgroundColor = DefaultScrimColor;
    }

    private static void OnIsActiveChanged(BindableObject b, object o, object n)
    {
        if (b is LoadingOverlay overlay)
            overlay.ApplyActive((bool)n);
    }

    private static void OnMessageChanged(BindableObject b, object o, object n)
    {
        if (b is LoadingOverlay overlay)
            overlay.ApplyMessage(n as string);
    }

    private static void OnShowScrimChanged(BindableObject b, object o, object n)
    {
        if (b is LoadingOverlay overlay)
            overlay.BackgroundColor = (bool)n ? DefaultScrimColor : Colors.Transparent;
    }

    private static void OnKindChanged(BindableObject b, object o, object n)
    {
        if (b is LoadingOverlay overlay)
            overlay.RebuildIndicator();
    }

    private static void OnSpinnerSizeChanged(BindableObject b, object o, object n)
    {
        if (b is LoadingOverlay overlay)
            overlay.ApplySpinnerSize();
    }

    private void ApplyActive(bool active)
    {
        IsVisible = active;
        InputTransparent = !active;
        if (_loading is not null)
            _loading.IsRunning = active;
    }

    private void ApplyMessage(string? text)
    {
        var has = !string.IsNullOrWhiteSpace(text);
        _message.Text = has ? text! : string.Empty;
        _message.IsVisible = has;
        if (has)
            _message.Margin = new Thickness(0, 14, 0, 0);
    }

    private void ApplySpinnerSize()
    {
        if (_loading is LoadingCircle circle)
        {
            var size = Math.Max(16, SpinnerSize);
            circle.WidthRequest = size;
            circle.HeightRequest = size;
            circle.RefreshDots();
        }
    }

    private void RebuildIndicator()
    {
        _content.Children.Clear();
        _accentHost.Content = null;

        _loading = Kind switch
        {
            LoadingIndicatorKind.Line => CreateLine(large: false),
            LoadingIndicatorKind.LineLarge => CreateLine(large: true),
            LoadingIndicatorKind.CircleLight => CreateCircle(light: true),
            _ => CreateCircle(light: false)
        };
        _loading.IsRunning = IsActive;
        ApplySpinnerSize();

        if (Kind == LoadingIndicatorKind.CircleLight)
        {
            _accentHost.Content = _loading;
            _accentHost.IsVisible = true;
            _content.Children.Add(_accentHost);
        }
        else
        {
            _accentHost.IsVisible = false;
            _content.Children.Add(_loading);
        }

        _content.Children.Add(_message);
    }

    private static LoadingLine CreateLine(bool large)
    {
        var line = new LoadingLine
        {
            WidthRequest = 280,
            HorizontalOptions = LayoutOptions.Center,
            DotDiameter = large ? 10 : 5
        };
        line.Foreground = large ? LineLargeColor : ThemeColors.Get("Accent", Color.FromArgb("#60A5FA"));
        return line;
    }

    private static LoadingCircle CreateCircle(bool light)
    {
        var circle = new LoadingCircle
        {
            WidthRequest = 40,
            HeightRequest = 40,
            HorizontalOptions = LayoutOptions.Center
        };
        circle.Foreground = light ? LightDotColor : ThemeColors.Get("Accent", Color.FromArgb("#60A5FA"));
        return circle;
    }
}