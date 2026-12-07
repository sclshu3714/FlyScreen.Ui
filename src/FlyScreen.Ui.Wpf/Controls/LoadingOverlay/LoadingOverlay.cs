using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Loading;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 加载遮罩（合并 HandyControl 加载条）：
/// <see cref="Kind"/> 选择 Line / LineLarge / Circle / CircleLight；
/// 可铺满区域 + 可选 Scrim + Message。
/// </summary>
public sealed class LoadingOverlay : Grid
{
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive), typeof(bool), typeof(LoadingOverlay),
        new PropertyMetadata(false, OnIsActiveChanged));

    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message), typeof(string), typeof(LoadingOverlay),
        new PropertyMetadata(null, OnMessageChanged));

    public static readonly DependencyProperty ShowScrimProperty = DependencyProperty.Register(
        nameof(ShowScrim), typeof(bool), typeof(LoadingOverlay),
        new PropertyMetadata(true, OnShowScrimChanged));

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(LoadingIndicatorKind), typeof(LoadingOverlay),
        new PropertyMetadata(LoadingIndicatorKind.Circle, OnKindChanged));

    public static readonly DependencyProperty SpinnerSizeProperty = DependencyProperty.Register(
        nameof(SpinnerSize), typeof(double), typeof(LoadingOverlay),
        new PropertyMetadata(40d, OnSpinnerSizeChanged));

    private static readonly Brush DefaultScrimBrush = CreateFrozen(Color.FromArgb(0x66, 0, 0, 0));
    private static readonly Brush DefaultMessageBrush = CreateFrozen(Color.FromRgb(0xE2, 0xE8, 0xF0));
    private static readonly Brush LightDotBrush = CreateFrozen(Colors.White);

    private readonly StackPanel _content;
    private readonly Border? _accentHost;
    private readonly TextBlock _message;
    private FrameworkElement? _indicator;
    private LoadingBase? _loading;

    public LoadingOverlay()
    {
        IsHitTestVisible = false;
        Visibility = Visibility.Collapsed;
        Background = DefaultScrimBrush;
        Panel.SetZIndex(this, 1000);

        _message = new TextBlock
        {
            Foreground = DefaultMessageBrush,
            FontSize = 13,
            Margin = new Thickness(0, 14, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Visibility = Visibility.Collapsed
        };

        _accentHost = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed
        };
        _accentHost.SetResourceReference(Border.BackgroundProperty, "AccentBrush");

        _content = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Children.Add(_content);
        RebuildIndicator();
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

    /// <summary>加载指示样式（对标 HC LoadingDemo 四种变体）。</summary>
    public LoadingIndicatorKind Kind
    {
        get => (LoadingIndicatorKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>环形指示尺寸（Line 忽略；默认 40 对标 HC LoadingCircle）。</summary>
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

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingOverlay overlay)
            overlay.ApplyActive((bool)e.NewValue);
    }

    private static void OnMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingOverlay overlay)
            overlay.ApplyMessage(e.NewValue as string);
    }

    private static void OnShowScrimChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingOverlay overlay)
            overlay.Background = (bool)e.NewValue ? DefaultScrimBrush : Brushes.Transparent;
    }

    private static void OnKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingOverlay overlay)
            overlay.RebuildIndicator();
    }

    private static void OnSpinnerSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LoadingOverlay overlay)
            overlay.ApplySpinnerSize();
    }

    private void ApplyActive(bool active)
    {
        Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        if (_loading is not null)
            _loading.IsRunning = active;
        IsHitTestVisible = active;
    }

    private void ApplyMessage(string? text)
    {
        var has = !string.IsNullOrWhiteSpace(text);
        _message.Text = has ? text! : string.Empty;
        _message.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplySpinnerSize()
    {
        if (_loading is LoadingCircle circle)
        {
            var size = Math.Max(16, SpinnerSize);
            circle.Width = size;
            circle.Height = size;
        }
    }

    private void RebuildIndicator()
    {
        _content.Children.Clear();
        if (_accentHost is not null)
            _accentHost.Child = null;

        _loading = Kind switch
        {
            LoadingIndicatorKind.Line => CreateLine(large: false),
            LoadingIndicatorKind.LineLarge => CreateLine(large: true),
            LoadingIndicatorKind.CircleLight => CreateCircle(light: true),
            _ => CreateCircle(light: false)
        };
        _indicator = _loading;
        // 遮罩隐藏时指示器仍可在独立预览中运行；叠加层内跟随 IsActive
        _loading.IsRunning = true;
        ApplySpinnerSize();

        if (Kind == LoadingIndicatorKind.CircleLight && _accentHost is not null)
        {
            _accentHost.Child = _loading;
            _accentHost.Visibility = Visibility.Visible;
            _content.Children.Add(_accentHost);
        }
        else
        {
            if (_accentHost is not null)
                _accentHost.Visibility = Visibility.Collapsed;
            _content.Children.Add(_loading);
        }

        _content.Children.Add(_message);
    }

    private static LoadingLine CreateLine(bool large)
    {
        var line = new LoadingLine
        {
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Center,
            DotDiameter = large ? 10 : 5
        };
        if (large)
            line.Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6)); // BlueViolet-ish
        else
            line.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
        return line;
    }

    private static LoadingCircle CreateCircle(bool light)
    {
        var circle = new LoadingCircle
        {
            Width = 40,
            Height = 40,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        if (light)
            circle.Foreground = LightDotBrush;
        else
            circle.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
        return circle;
    }

    private static SolidColorBrush CreateFrozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
