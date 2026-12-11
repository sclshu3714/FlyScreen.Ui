using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.VisualTree;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Avalonia.Controls;

public enum WindowBackdropType
{
    None,
    Auto,
    Mica,
    Acrylic,
    Tabbed
}

/// <summary>Avalonia 无边框 Fluent 窗口近似，映射到平台透明级别提示。</summary>
public class FluentWindow : Window
{
    public static readonly StyledProperty<bool> ExtendsContentIntoTitleBarProperty =
        AvaloniaProperty.Register<FluentWindow, bool>(nameof(ExtendsContentIntoTitleBar), true);
    public static readonly StyledProperty<IImage?> WallpaperSourceProperty =
        AvaloniaProperty.Register<FluentWindow, IImage?>(nameof(WallpaperSource));
    public static readonly StyledProperty<double> SurfaceOpacityProperty =
        AvaloniaProperty.Register<FluentWindow, double>(nameof(SurfaceOpacity), 1d);
    public static readonly StyledProperty<WindowBackdropType> WindowBackdropTypeProperty =
        AvaloniaProperty.Register<FluentWindow, WindowBackdropType>(nameof(WindowBackdropType));

    public FluentWindow()
    {
        SystemDecorations = SystemDecorations.None;
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaChromeHints = ExtendClientAreaChromeHints.NoChrome;
        TransparencyBackgroundFallback = Brushes.Transparent;
        ApplyBackdrop();
    }

    public bool ExtendsContentIntoTitleBar { get => GetValue(ExtendsContentIntoTitleBarProperty); set => SetValue(ExtendsContentIntoTitleBarProperty, value); }
    public IImage? WallpaperSource { get => GetValue(WallpaperSourceProperty); set => SetValue(WallpaperSourceProperty, value); }
    public double SurfaceOpacity { get => GetValue(SurfaceOpacityProperty); set => SetValue(SurfaceOpacityProperty, value); }
    public WindowBackdropType WindowBackdropType { get => GetValue(WindowBackdropTypeProperty); set => SetValue(WindowBackdropTypeProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ExtendsContentIntoTitleBarProperty)
            ExtendClientAreaToDecorationsHint = ExtendsContentIntoTitleBar;
        else if (change.Property == WindowBackdropTypeProperty)
            ApplyBackdrop();
    }

    private void ApplyBackdrop()
    {
        TransparencyLevelHint = WindowBackdropType switch
        {
            WindowBackdropType.None => new[] { WindowTransparencyLevel.None },
            WindowBackdropType.Acrylic => new[] { WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.Blur, WindowTransparencyLevel.Transparent },
            _ => new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.Blur }
        };
        // None：不覆盖宿主 Background（Gallery 用主题 BackgroundBrush）；其它模式透明以露出 backdrop
        if (WindowBackdropType != WindowBackdropType.None)
            Background = Brushes.Transparent;
    }
}

/// <summary>
/// 自定义标题栏：靠左/靠右嵌入控件、标题左对齐或居中；拖动与系统按钮；接入主题。
/// </summary>
public class TitleBar : Border
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<TitleBar, string>(nameof(Title), string.Empty);
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<TitleBar, object?>(nameof(Icon));
    public static readonly StyledProperty<object?> LeftContentProperty =
        AvaloniaProperty.Register<TitleBar, object?>(nameof(LeftContent));
    public static readonly StyledProperty<object?> RightContentProperty =
        AvaloniaProperty.Register<TitleBar, object?>(nameof(RightContent));
    public static readonly StyledProperty<TitleAlignment> TitleAlignmentProperty =
        AvaloniaProperty.Register<TitleBar, TitleAlignment>(nameof(TitleAlignment));
    public static readonly StyledProperty<bool> ShowMinimizeProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(ShowMinimize), true);
    public static readonly StyledProperty<bool> ShowMaximizeProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(ShowMaximize), true);
    public static readonly StyledProperty<bool> ShowCloseProperty =
        AvaloniaProperty.Register<TitleBar, bool>(nameof(ShowClose), true);

    private readonly ContentControl _leftContent = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    private readonly ContentControl _iconHost = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
    private readonly global::Avalonia.Controls.TextBlock _titleText = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _titleCluster = new()
    {
        Orientation = Orientation.Horizontal,
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Left,
        Margin = new Thickness(8, 0, 0, 0)
    };
    private readonly ContentControl _rightContent = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
    private readonly Button _min = CreateCaptionButton(Symbol.WindowMinimize);
    private readonly Button _max = CreateCaptionButton(Symbol.WindowMaximize);
    private readonly Button _close = CreateCaptionButton(Symbol.Close);
    private readonly Grid _root = new();
    private Window? _hostWindow;

    public TitleBar()
    {
        Height = 40;
        _titleCluster.Children.Add(_iconHost);
        _titleCluster.Children.Add(_titleText);

        _root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        _root.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        Grid.SetColumn(_leftContent, 0);
        Grid.SetColumn(_titleCluster, 1);
        _root.Children.Add(_leftContent);
        _root.Children.Add(_titleCluster);
        var commands = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { _rightContent, _min, _max, _close }
        };
        Grid.SetColumn(commands, 2);
        _root.Children.Add(commands);
        Child = _root;

        _min.Click += (_, _) => { if (TopLevel.GetTopLevel(this) is Window w) w.WindowState = WindowState.Minimized; };
        _max.Click += (_, _) => ToggleMaximize();
        _close.Click += (_, _) => (TopLevel.GetTopLevel(this) as Window)?.Close();
        _close.PointerEntered += (_, _) => _close.Appearance = ControlAppearance.Danger;
        _close.PointerExited += (_, _) => _close.Appearance = ControlAppearance.Transparent;
        PointerPressed += OnPointerPressed;
        AttachedToVisualTree += (_, _) =>
        {
            ThemeService.Changed += OnThemeChanged;
            AttachHostWindow();
            ApplyThemeChrome();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            ThemeService.Changed -= OnThemeChanged;
            DetachHostWindow();
        };
        Apply();
        SyncMaximizeIcon();
    }

    public string Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public object? Icon { get => GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public object? LeftContent { get => GetValue(LeftContentProperty); set => SetValue(LeftContentProperty, value); }
    public object? RightContent { get => GetValue(RightContentProperty); set => SetValue(RightContentProperty, value); }
    /// <summary>兼容旧名：等同 <see cref="LeftContent"/>。</summary>
    public object? Header { get => LeftContent; set => LeftContent = value; }
    /// <summary>兼容旧名：等同 <see cref="RightContent"/>。</summary>
    public object? TrailingContent { get => RightContent; set => RightContent = value; }
    public TitleAlignment TitleAlignment { get => GetValue(TitleAlignmentProperty); set => SetValue(TitleAlignmentProperty, value); }
    public bool ShowMinimize { get => GetValue(ShowMinimizeProperty); set => SetValue(ShowMinimizeProperty, value); }
    public bool ShowMaximize { get => GetValue(ShowMaximizeProperty); set => SetValue(ShowMaximizeProperty, value); }
    public bool ShowClose { get => GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty || change.Property == IconProperty ||
            change.Property == LeftContentProperty || change.Property == RightContentProperty ||
            change.Property == TitleAlignmentProperty || change.Property == ShowMinimizeProperty ||
            change.Property == ShowMaximizeProperty || change.Property == ShowCloseProperty)
            Apply();
    }

    private static Button CreateCaptionButton(Symbol symbol) => new()
    {
        Appearance = ControlAppearance.Transparent,
        Bracket = ButtonBracketKind.Bottom,
        BracketRadius = 5,
        BracketStrokeThickness = 0,
        BorderThickness = new Thickness(0),
        ShowContent = false,
        Icon = new SymbolIcon { Symbol = symbol, IconSize = 12 },
        Width = 46,
        Height = 28,
        Padding = new Thickness(0),
        VerticalAlignment = VerticalAlignment.Top,
        Focusable = false
    };

    private void OnThemeChanged(object? sender, Appearance.ApplicationTheme theme) => ApplyThemeChrome();

    private void Apply()
    {
        _titleText.Text = Title;
        _iconHost.Content = ResolveIconVisual(Icon);
        _iconHost.IsVisible = _iconHost.Content is not null;
        if (!_iconHost.IsVisible)
            _iconHost.Margin = new Thickness(0);

        _leftContent.Content = LeftContent as Control ?? (LeftContent is null ? null : new ContentControl { Content = LeftContent });
        // 无左侧内容时彻底隐藏，避免 Margin 造成标题左侧空隙
        _leftContent.IsVisible = LeftContent is not null;
        _leftContent.Margin = _leftContent.IsVisible ? new Thickness(8, 0, 0, 0) : default;

        _rightContent.Content = RightContent as Control ?? (RightContent is null ? null : new ContentControl { Content = RightContent });
        _rightContent.IsVisible = RightContent is not null;

        _titleCluster.HorizontalAlignment = TitleAlignment == TitleAlignment.Center
            ? HorizontalAlignment.Center
            : HorizontalAlignment.Left;
        _titleCluster.Margin = TitleAlignment == TitleAlignment.Center
            ? default
            : new Thickness(8, 0, 0, 0);

        _min.IsVisible = ShowMinimize;
        _max.IsVisible = ShowMaximize;
        _close.IsVisible = ShowClose;
        ApplyThemeChrome();
    }

    /// <summary>Symbol / SymbolIcon → 可展示控件；禁止同一实例挂到多处。</summary>
    private static Control? ResolveIconVisual(object? icon) => icon switch
    {
        null => null,
        Symbol symbol => new SymbolIcon { Symbol = symbol, IconSize = 16 },
        SymbolIcon symbolIcon => new SymbolIcon { Symbol = symbolIcon.Symbol, IconSize = symbolIcon.IconSize },
        Control control => control,
        _ => null
    };

    private void ApplyThemeChrome()
    {
        if (!IsSet(BackgroundProperty))
            Background = ResolveBrush("LayerBrush") ?? Brushes.Transparent;
        var fg = ResolveBrush("TextPrimaryBrush") ?? Brushes.Black;
        _titleText.Foreground = fg;
    }

    private IBrush? ResolveBrush(string key)
    {
        if (global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var v) == true
            && v is IBrush b)
            return b;
        return null;
    }

    private void AttachHostWindow()
    {
        DetachHostWindow();
        _hostWindow = TopLevel.GetTopLevel(this) as Window;
        if (_hostWindow is null) return;
        _hostWindow.PropertyChanged += OnHostPropertyChanged;
        SyncMaximizeIcon();
    }

    private void DetachHostWindow()
    {
        if (_hostWindow is not null)
            _hostWindow.PropertyChanged -= OnHostPropertyChanged;
        _hostWindow = null;
    }

    private void OnHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Window.WindowStateProperty)
            SyncMaximizeIcon();
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not Window window) return;
        if (e.Source is InputElement el && el.GetVisualAncestors().Concat(new[] { el }).Any(v =>
                v is Button or TextBox or ComboBox
                    or global::Avalonia.Controls.Primitives.ToggleButton))
            return;
        if (e.ClickCount == 2 && ShowMaximize) ToggleMaximize();
        else if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) window.BeginMoveDrag(e);
    }

    private void ToggleMaximize()
    {
        if (TopLevel.GetTopLevel(this) is Window window)
            window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        SyncMaximizeIcon();
    }

    private void SyncMaximizeIcon()
    {
        var maximized = (_hostWindow ?? TopLevel.GetTopLevel(this) as Window)?.WindowState == WindowState.Maximized;
        if (_max.Icon is SymbolIcon icon)
            icon.Symbol = maximized ? Symbol.WindowRestore : Symbol.WindowMaximize;
        else
            _max.Icon = new SymbolIcon
            {
                Symbol = maximized ? Symbol.WindowRestore : Symbol.WindowMaximize,
                IconSize = 12
            };
        ToolTip.SetTip(_max, maximized ? "还原" : "最大化");
    }
}

/// <summary>最大化时为客户区自动增加安全边距。</summary>
public class ClientAreaBorder : Border
{
    public static readonly StyledProperty<Thickness> MaximizedPaddingProperty =
        AvaloniaProperty.Register<ClientAreaBorder, Thickness>(nameof(MaximizedPadding), new Thickness(8));
    private Thickness _normalPadding;

    public Thickness MaximizedPadding { get => GetValue(MaximizedPaddingProperty); set => SetValue(MaximizedPaddingProperty, value); }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _normalPadding = Padding;
        if (TopLevel.GetTopLevel(this) is Window window)
        {
            window.PropertyChanged += WindowChanged;
            Sync(window);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window window) window.PropertyChanged -= WindowChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void WindowChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (sender is Window window && e.Property == Window.WindowStateProperty) Sync(window);
    }

    private void Sync(Window window) => Padding = window.WindowState == WindowState.Maximized ? MaximizedPadding : _normalPadding;
}
