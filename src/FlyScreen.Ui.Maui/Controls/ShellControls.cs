using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

public enum WindowBackdropType
{
    None,
    Auto,
    Mica,
    Acrylic,
    Tabbed
}

/// <summary>
/// MAUI 的 FluentWindow 页面近似。MAUI 不公开跨平台客户区/系统背景材质 API，
/// 因此背景类型仅作为宿主平台可消费的状态。
/// </summary>
public class FluentWindow : ContentPage
{
    public static readonly BindableProperty ExtendsContentIntoTitleBarProperty =
        BindableProperty.Create(nameof(ExtendsContentIntoTitleBar), typeof(bool), typeof(FluentWindow), true);
    public static readonly BindableProperty WallpaperSourceProperty =
        BindableProperty.Create(nameof(WallpaperSource), typeof(ImageSource), typeof(FluentWindow), propertyChanged: Changed);
    public static readonly BindableProperty SurfaceOpacityProperty =
        BindableProperty.Create(nameof(SurfaceOpacity), typeof(double), typeof(FluentWindow), 1d, propertyChanged: Changed);
    public static readonly BindableProperty WindowBackdropTypeProperty =
        BindableProperty.Create(nameof(WindowBackdropType), typeof(WindowBackdropType), typeof(FluentWindow), WindowBackdropType.None);

    private readonly Grid _root = new();
    private readonly Microsoft.Maui.Controls.Image _wallpaper = new()
    {
        Aspect = Aspect.AspectFill,
        InputTransparent = true
    };
    private readonly BoxView _surfaceTint = new() { InputTransparent = true };
    private readonly ContentView _surface = new();
    private object? _pageContent;

    public FluentWindow()
    {
        _root.Children.Add(_wallpaper);
        _root.Children.Add(_surfaceTint);
        _root.Children.Add(_surface);
        base.Content = _root;
        FlyVisuals.TrackTheme(this, ApplyChrome);
    }

    public bool ExtendsContentIntoTitleBar { get => (bool)GetValue(ExtendsContentIntoTitleBarProperty); set => SetValue(ExtendsContentIntoTitleBarProperty, value); }
    public ImageSource? WallpaperSource { get => (ImageSource?)GetValue(WallpaperSourceProperty); set => SetValue(WallpaperSourceProperty, value); }
    public double SurfaceOpacity { get => (double)GetValue(SurfaceOpacityProperty); set => SetValue(SurfaceOpacityProperty, value); }
    public WindowBackdropType WindowBackdropType { get => (WindowBackdropType)GetValue(WindowBackdropTypeProperty); set => SetValue(WindowBackdropTypeProperty, value); }

    public new object? Content
    {
        get => _pageContent;
        set
        {
            if (ReferenceEquals(value, _root)) return;
            _pageContent = value;
            _surface.Content = FlyVisuals.ToView(value);
        }
    }

    private static void Changed(BindableObject bindable, object oldValue, object newValue) => ((FluentWindow)bindable).ApplyChrome();
    private void ApplyChrome()
    {
        var wallpaperMode = WallpaperSource is not null;
        _wallpaper.Source = WallpaperSource;
        _wallpaper.IsVisible = wallpaperMode;
        _surfaceTint.Color = ThemeColors.Get("Background", Colors.White);
        _surfaceTint.Opacity = wallpaperMode ? Math.Clamp(SurfaceOpacity, 0, 1) : 0;
        _surfaceTint.IsVisible = wallpaperMode;
        _surface.Opacity = 1;
        BackgroundColor = wallpaperMode || WindowBackdropType != WindowBackdropType.None
            ? Colors.Transparent
            : ThemeColors.Get("Background", Colors.White);
    }
}

/// <summary>
/// 页面内标题栏：靠左/靠右嵌入控件、标题左/中对齐；窗口命令通过事件交给宿主。
/// </summary>
public class TitleBar : Grid
{
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(TitleBar), string.Empty, propertyChanged: Changed);
    public static readonly BindableProperty IconProperty = BindableProperty.Create(nameof(Icon), typeof(object), typeof(TitleBar), propertyChanged: Changed);
    public static readonly BindableProperty LeftContentProperty = BindableProperty.Create(nameof(LeftContent), typeof(object), typeof(TitleBar), propertyChanged: Changed);
    public static readonly BindableProperty RightContentProperty = BindableProperty.Create(nameof(RightContent), typeof(object), typeof(TitleBar), propertyChanged: Changed);
    public static readonly BindableProperty TitleAlignmentProperty = BindableProperty.Create(nameof(TitleAlignment), typeof(TitleAlignment), typeof(TitleBar), TitleAlignment.Left, propertyChanged: Changed);
    public static readonly BindableProperty ShowMinimizeProperty = BindableProperty.Create(nameof(ShowMinimize), typeof(bool), typeof(TitleBar), true, propertyChanged: Changed);
    public static readonly BindableProperty ShowMaximizeProperty = BindableProperty.Create(nameof(ShowMaximize), typeof(bool), typeof(TitleBar), true, propertyChanged: Changed);
    public static readonly BindableProperty ShowCloseProperty = BindableProperty.Create(nameof(ShowClose), typeof(bool), typeof(TitleBar), true, propertyChanged: Changed);
    public static readonly BindableProperty IsMaximizedProperty = BindableProperty.Create(nameof(IsMaximized), typeof(bool), typeof(TitleBar), false, propertyChanged: OnMaximizedChanged);

    private readonly ContentView _leftContent = new();
    private readonly ContentView _leftIcon = new();
    private readonly Label _leftTitle = new() { VerticalTextAlignment = TextAlignment.Center };
    private readonly HorizontalStackLayout _leftTitleCluster = new() { Spacing = 8 };
    private readonly ContentView _centerIcon = new() { InputTransparent = true };
    private readonly Label _centerTitle = new() { VerticalTextAlignment = TextAlignment.Center, InputTransparent = true };
    private readonly HorizontalStackLayout _centerTitleCluster = new()
    {
        Spacing = 8,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
        InputTransparent = true
    };
    private readonly ContentView _rightContent = new();
    private readonly Button _min = CreateCaptionButton(Symbol.WindowMinimize);
    private readonly Button _max = CreateCaptionButton(Symbol.WindowMaximize);
    private readonly Button _close = CreateCaptionButton(Symbol.Close);

    public TitleBar()
    {
        HeightRequest = 40;
        _leftTitleCluster.Children.Add(_leftIcon);
        _leftTitleCluster.Children.Add(_leftTitle);
        _centerTitleCluster.Children.Add(_centerIcon);
        _centerTitleCluster.Children.Add(_centerTitle);

        var left = new HorizontalStackLayout
        {
            Spacing = 8,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Start,
            Children = { _leftContent, _leftTitleCluster }
        };
        var commands = new HorizontalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Start,
            HorizontalOptions = LayoutOptions.End,
            Children = { _rightContent, _min, _max, _close }
        };

        Children.Add(_centerTitleCluster);
        Children.Add(left);
        Children.Add(commands);

        _min.Clicked += (_, _) => MinimizeRequested?.Invoke(this, EventArgs.Empty);
        _max.Clicked += (_, _) =>
        {
            IsMaximized = !IsMaximized;
            MaximizeRequested?.Invoke(this, EventArgs.Empty);
        };
        _close.Clicked += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
        ThemeService.Changed += (_, _) => ApplyThemeChrome();
        Apply();
        SyncMaximizeIcon();
    }

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public object? Icon { get => GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public object? LeftContent { get => GetValue(LeftContentProperty); set => SetValue(LeftContentProperty, value); }
    public object? RightContent { get => GetValue(RightContentProperty); set => SetValue(RightContentProperty, value); }
    public object? Header { get => LeftContent; set => LeftContent = value; }
    public object? TrailingContent { get => RightContent; set => RightContent = value; }
    public TitleAlignment TitleAlignment
    {
        get => (TitleAlignment)GetValue(TitleAlignmentProperty);
        set => SetValue(TitleAlignmentProperty, value);
    }
    public bool ShowMinimize { get => (bool)GetValue(ShowMinimizeProperty); set => SetValue(ShowMinimizeProperty, value); }
    public bool ShowMaximize { get => (bool)GetValue(ShowMaximizeProperty); set => SetValue(ShowMaximizeProperty, value); }
    public bool ShowClose { get => (bool)GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }
    public bool IsMaximized { get => (bool)GetValue(IsMaximizedProperty); set => SetValue(IsMaximizedProperty, value); }
    public event EventHandler? MinimizeRequested;
    public event EventHandler? MaximizeRequested;
    public event EventHandler? CloseRequested;

    private static Button CreateCaptionButton(Symbol symbol) => new()
    {
        Appearance = ControlAppearance.Transparent,
        Bracket = ButtonBracketKind.Bottom,
        BracketRadius = 5,
        BracketStrokeThickness = 0,
        ShowContent = false,
        Icon = new SymbolIcon(symbol) { IconSize = 12 },
        WidthRequest = 46,
        HeightRequest = 28,
        Padding = new Thickness(0),
        VerticalOptions = LayoutOptions.Start
    };

    private static void Changed(BindableObject bindable, object oldValue, object newValue) => ((TitleBar)bindable).Apply();
    private static void OnMaximizedChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((TitleBar)bindable).SyncMaximizeIcon();

    private void Apply()
    {
        _leftTitle.Text = Title;
        _centerTitle.Text = Title;
        // 左右标题区各用独立视觉，避免同一 View 双挂载
        _leftIcon.Content = FlyVisuals.ToView(Icon is SymbolIcon si ? si.Symbol : Icon);
        _centerIcon.Content = FlyVisuals.ToView(Icon is SymbolIcon si2 ? si2.Symbol : Icon);
        _leftContent.Content = FlyVisuals.ToView(LeftContent);
        _leftContent.IsVisible = LeftContent is not null;
        _rightContent.Content = FlyVisuals.ToView(RightContent);
        _rightContent.IsVisible = RightContent is not null;
        var center = TitleAlignment == TitleAlignment.Center;
        _leftTitleCluster.IsVisible = !center;
        _centerTitleCluster.IsVisible = center;
        _min.IsVisible = ShowMinimize;
        _max.IsVisible = ShowMaximize;
        _close.IsVisible = ShowClose;
        ApplyThemeChrome();
    }

    private void ApplyThemeChrome()
    {
        var layer = ThemeColors.Get("Layer", Colors.Transparent);
        var wallpaper = ThemeService.Current == ApplicationTheme.Wallpaper && ThemeService.WallpaperImage is not null;
        BackgroundColor = wallpaper
            ? Color.FromRgba(layer.Red, layer.Green, layer.Blue, (float)ThemeService.SurfaceOpacity)
            : layer;
        var fg = ThemeColors.Get("TextPrimary", Colors.Black);
        _leftTitle.TextColor = fg;
        _centerTitle.TextColor = fg;
        if (_leftIcon.Content is SymbolIcon leftIcon)
            leftIcon.Foreground = fg;
        if (_centerIcon.Content is SymbolIcon centerIcon)
            centerIcon.Foreground = fg;
    }

    private void SyncMaximizeIcon()
    {
        if (_max.Icon is SymbolIcon icon)
            icon.Symbol = IsMaximized ? Symbol.WindowRestore : Symbol.WindowMaximize;
        else
            _max.Icon = new SymbolIcon(IsMaximized ? Symbol.WindowRestore : Symbol.WindowMaximize) { IconSize = 12 };
    }
}

/// <summary>客户区边框；MAUI 不暴露最大化非客户区，因此固定使用 Padding。</summary>
public class ClientAreaBorder : Border
{
    public static readonly BindableProperty MaximizedPaddingProperty =
        BindableProperty.Create(nameof(MaximizedPadding), typeof(Thickness), typeof(ClientAreaBorder), new Thickness(8));
    public Thickness MaximizedPadding { get => (Thickness)GetValue(MaximizedPaddingProperty); set => SetValue(MaximizedPaddingProperty, value); }

    public ClientAreaBorder()
    {
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 8 };
        FlyVisuals.TrackTheme(this, () => Stroke = ThemeColors.Get("StrokePrimary", Colors.Gray));
    }
}
