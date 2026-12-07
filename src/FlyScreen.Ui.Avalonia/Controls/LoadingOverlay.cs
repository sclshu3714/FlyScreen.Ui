using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Loading;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 加载遮罩（合并 HandyControl 加载条）：
/// <see cref="Kind"/> 选择 Line / LineLarge / Circle / CircleLight；可铺满区域 + 可选 Scrim + Message。
/// </summary>
public sealed class LoadingOverlay : Grid
{
    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<LoadingOverlay, bool>(nameof(IsActive));

    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<LoadingOverlay, string?>(nameof(Message));

    public static readonly StyledProperty<bool> ShowScrimProperty =
        AvaloniaProperty.Register<LoadingOverlay, bool>(nameof(ShowScrim), true);

    public static readonly StyledProperty<LoadingIndicatorKind> KindProperty =
        AvaloniaProperty.Register<LoadingOverlay, LoadingIndicatorKind>(nameof(Kind), LoadingIndicatorKind.Circle);

    public static readonly StyledProperty<double> SpinnerSizeProperty =
        AvaloniaProperty.Register<LoadingOverlay, double>(nameof(SpinnerSize), 40);

    private static readonly IBrush DefaultScrimBrush =
        new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0));

    private static readonly IBrush DefaultMessageBrush =
        new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));

    private static readonly IBrush LightDotBrush = Brushes.White;
    private static readonly IBrush LineLargeBrush = new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6));

    private readonly StackPanel _content;
    private readonly Border _accentHost;
    private readonly TextBlock _message;
    private LoadingBase? _loading;

    public LoadingOverlay()
    {
        IsHitTestVisible = false;
        IsVisible = false;
        Background = DefaultScrimBrush;

        _message = new TextBlock
        {
            Foreground = DefaultMessageBrush,
            FontSize = 13,
            Margin = new Thickness(0, 14, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            IsVisible = false
        };

        _accentHost = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };

        _content = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Children.Add(_content);

        RebuildIndicator();
        FlyTheme.Track(this, ApplyTheme);
    }

    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public bool ShowScrim
    {
        get => GetValue(ShowScrimProperty);
        set => SetValue(ShowScrimProperty, value);
    }

    public LoadingIndicatorKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public double SpinnerSize
    {
        get => GetValue(SpinnerSizeProperty);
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
        _accentHost.Background = Brush("AccentBrush", new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)));
        if (ShowScrim)
            Background = DefaultScrimBrush;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsActiveProperty)
            ApplyActive(change.GetNewValue<bool>());
        else if (change.Property == MessageProperty)
            ApplyMessage(change.GetNewValue<string?>());
        else if (change.Property == ShowScrimProperty)
            Background = change.GetNewValue<bool>() ? DefaultScrimBrush : Brushes.Transparent;
        else if (change.Property == KindProperty)
            RebuildIndicator();
        else if (change.Property == SpinnerSizeProperty)
            ApplySpinnerSize();
    }

    private void ApplyActive(bool active)
    {
        IsVisible = active;
        IsHitTestVisible = active;
        if (_loading is not null)
            _loading.IsRunning = active;
    }

    private void ApplyMessage(string? text)
    {
        var has = !string.IsNullOrWhiteSpace(text);
        _message.Text = has ? text! : string.Empty;
        _message.IsVisible = has;
    }

    private void ApplySpinnerSize()
    {
        if (_loading is LoadingCircle circle)
        {
            var size = Math.Max(16, SpinnerSize);
            circle.Width = size;
            circle.Height = size;
            circle.RefreshDots();
        }
    }

    private void RebuildIndicator()
    {
        _content.Children.Clear();
        _accentHost.Child = null;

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
            _accentHost.Child = _loading;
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

    private LoadingLine CreateLine(bool large)
    {
        var line = new LoadingLine
        {
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Center,
            DotDiameter = large ? 10 : 5
        };
        line.Foreground = large ? LineLargeBrush : Brush("AccentBrush", new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)));
        return line;
    }

    private LoadingCircle CreateCircle(bool light)
    {
        var circle = new LoadingCircle
        {
            Width = 40,
            Height = 40,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        circle.Foreground = light ? LightDotBrush : Brush("AccentBrush", new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)));
        return circle;
    }

    private IBrush Brush(string key, IBrush fallback) =>
        global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var value) == true
        && value is IBrush brush
            ? brush
            : fallback;
}