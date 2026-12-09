using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Gallery.Maui.Pages;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Typography;
using Microsoft.Maui.Controls.Shapes;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui;

/// <summary>对标 WPF Gallery MainWindow：左侧分类图标轨 + 顶部标题/搜索 + 内容区。</summary>
public partial class MainPage : ContentPage
{
    private enum NavLayout
    {
        Fluent,
        Expanded,
        Compact
    }

    private readonly IReadOnlyList<DemoPageInfo> _pages = DemoCatalog.All;
    private readonly List<(Border Item, BoxView Accent, string Key)> _railItems = new();
    private string _activeKey = "Home";
    private NavLayout _navLayout = NavLayout.Fluent;
    private bool _navLayoutUserOverride;
    private Func<View>? _currentPage;
    private Border? _helpItem;
    private Border? _settingsItem;
    private BoxView? _helpAccent;
    private BoxView? _settingsAccent;
    private UiProfile _profile;

    /// <summary>对标 WPF GalleryNav：对称 padding，蓝条叠加不挤内容。</summary>
    private static Thickness NavContentPadding(NavLayout layout) => layout switch
    {
        NavLayout.Expanded => new Thickness(12, 10),
        NavLayout.Compact => new Thickness(8, 12),
        _ => new Thickness(6, 10)
    };

    public MainPage()
    {
        InitializeComponent();
        ThemeService.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(() =>
        {
            ApplyChrome();
            ApplyNavLayout();
            HighlightRail(_activeKey);
        });
        SizeChanged += (_, _) => ApplyUiProfile(Width, Height);
        DeviceDisplay.MainDisplayInfoChanged += (_, _) =>
            MainThread.BeginInvokeOnMainThread(() => ApplyUiProfile(Width, Height));
        Loaded += (_, _) =>
        {
            ApplyChrome();
            ApplyUiProfile(Width, Height);
        };
        HandlerChanged += (_, _) =>
        {
#if WINDOWS
            GalleryWindowChrome.Apply();
#endif
        };
        ApplyNavLayout();
        ApplyChrome();
        NavigateHome();
    }

    /// <summary>壁纸模式：侧栏用 Layer RGB + SurfaceOpacity（ARGB）。</summary>
    private static Color ResolveChromeColor()
    {
        var layer = ThemeColors.Get("Layer", Colors.White);
        var wallpaper = ThemeService.Current == ApplicationTheme.Wallpaper && ThemeService.WallpaperImage is not null;
        if (!wallpaper) return layer;
        return Color.FromRgba(layer.Red, layer.Green, layer.Blue, (float)ThemeService.SurfaceOpacity);
    }

    private void ApplyChrome()
    {
        var wallpaper = ThemeService.Current == ApplicationTheme.Wallpaper && ThemeService.WallpaperImage is not null;
        WallpaperImage.Source = ThemeService.WallpaperImage;
        WallpaperImage.IsVisible = wallpaper;
        WallpaperScrim.IsVisible = wallpaper;
        BackgroundColor = wallpaper ? Colors.Transparent : ThemeColors.Get("Background", Colors.White);
        NavPane.BackgroundColor = ResolveChromeColor();

#if WINDOWS
        GalleryWindowChrome.Apply();
#endif
    }

    /// <summary>按 UiProfile 适配平板/手机横竖屏（用户手动切布局后不再自动覆盖）。</summary>
    private void ApplyUiProfile(double width, double height)
    {
        if (width <= 1 || height <= 1) return;
        var previous = _profile;
        _profile = MauiUiProfile.Update(width, height);
        var shellChanged = previous.Device != _profile.Device
            || previous.Orientation != _profile.Orientation
            || previous.StackHeaderChrome != _profile.StackHeaderChrome
            || previous.SuggestedNav != _profile.SuggestedNav;

        if (!_navLayoutUserOverride)
        {
            var suggested = _profile.SuggestedNav switch
            {
                UiShellNavKind.Expanded => NavLayout.Expanded,
                UiShellNavKind.Compact => NavLayout.Compact,
                _ => NavLayout.Fluent
            };
            if (suggested != _navLayout)
            {
                _navLayout = suggested;
                ApplyNavLayout();
                HighlightRail(_activeKey);
            }
        }

        ApplyHeaderForProfile(_profile);
        var pad = MauiDialogLayout.PagePadding(width, height);
        ContentHost.Padding = new Thickness(pad.Left, 0, pad.Right, pad.Bottom);

        // 形态变化时重建当前页（首页列数等依赖 UiProfile）
        if (shellChanged && _currentPage is not null && previous.Width > 1)
            ContentHost.Content = _currentPage();
    }

    private void ApplyHeaderForProfile(UiProfile profile)
    {
        if (profile.StackHeaderChrome)
        {
            HeaderRow.ColumnDefinitions.Clear();
            HeaderRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            HeaderRow.RowDefinitions.Clear();
            HeaderRow.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            HeaderRow.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            HeaderRow.Padding = new Thickness(12, 8);
            HeaderRow.ColumnSpacing = 0;
            HeaderRow.RowSpacing = 8;
            Grid.SetRow(PageTitle, 0);
            Grid.SetColumn(PageTitle, 0);
            Grid.SetRow(SearchBox, 1);
            Grid.SetColumn(SearchBox, 0);
        }
        else
        {
            HeaderRow.RowDefinitions.Clear();
            HeaderRow.ColumnDefinitions.Clear();
            HeaderRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            HeaderRow.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(280)));
            HeaderRow.Padding = new Thickness(20, 12, 20, 8);
            HeaderRow.ColumnSpacing = 12;
            HeaderRow.RowSpacing = 0;
            Grid.SetRow(PageTitle, 0);
            Grid.SetColumn(PageTitle, 0);
            Grid.SetRow(SearchBox, 0);
            Grid.SetColumn(SearchBox, 1);
        }
    }

    private void ApplyNavLayout()
    {
        RootGrid.ColumnDefinitions[0].Width = new GridLength(_navLayout switch
        {
            NavLayout.Expanded => 200,
            NavLayout.Compact => 56,
            _ => 88
        });
        BuildRail();
        BuildFooter();
        HighlightRail(_activeKey);
    }

    private void BuildRail()
    {
        NavRail.Children.Clear();
        _railItems.Clear();
        foreach (var (key, title, icon) in DemoCatalog.RailDefs)
        {
            var (item, accent) = CreateNavItem(title, icon, () => OnRailClick(key));
            _railItems.Add((item, accent, key));
            NavRail.Children.Add(item);
        }
    }

    private void BuildFooter()
    {
        NavFooter.Children.Clear();
        var (layout, _) = CreateNavItem("布局", Symbol.Menu, OnCycleNavLayout);
        ToolTipProperties.SetText(layout, _navLayout switch
        {
            NavLayout.Expanded => "当前：水平图标+文字 → 切换到仅图标",
            NavLayout.Compact => "当前：仅图标 → 切换到上下布局",
            _ => "当前：上下布局 → 切换到水平图标+文字"
        });
        (_settingsItem, _settingsAccent) = CreateNavItem("设置", Symbol.Settings, OnSettings);
        (_helpItem, _helpAccent) = CreateNavItem("帮助", Symbol.Help, OnHelp);
        NavFooter.Children.Add(layout);
        NavFooter.Children.Add(_settingsItem);
        NavFooter.Children.Add(_helpItem);
    }

    private (Border Item, BoxView Accent) CreateNavItem(string title, Symbol icon, Action onClick)
    {
        var symbol = new Fui.SymbolIcon(icon)
        {
            IconSize = _navLayout == NavLayout.Compact ? 20 : 22,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = _navLayout == NavLayout.Expanded ? LayoutOptions.Start : LayoutOptions.Center
        };
        View content = _navLayout switch
        {
            NavLayout.Expanded => new HorizontalStackLayout
            {
                Spacing = 12,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Start,
                Children = { symbol, new Fui.TextBlock { Text = title, VerticalOptions = LayoutOptions.Center } }
            },
            NavLayout.Compact => symbol,
            _ => new VerticalStackLayout
            {
                Spacing = 4,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    symbol,
                    new Fui.TextBlock { Text = title, FontTypography = FontTypography.Caption, HorizontalOptions = LayoutOptions.Center }
                }
            }
        };
        content.Margin = NavContentPadding(_navLayout);
        content.HorizontalOptions = _navLayout == NavLayout.Expanded
            ? LayoutOptions.Start
            : LayoutOptions.Center;
        content.VerticalOptions = LayoutOptions.Center;

        // 短蓝条叠加左缘，不参与内容布局，避免选中后图标偏移
        var accent = new BoxView
        {
            WidthRequest = 3,
            HeightRequest = 16,
            Color = ThemeColors.Get("Accent", Colors.DodgerBlue),
            CornerRadius = 1.5,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(4, 0, 0, 0),
            IsVisible = false,
            InputTransparent = true
        };

        var grid = new Grid();
        grid.Children.Add(accent);
        grid.Children.Add(content);

        var item = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = 0,
            BackgroundColor = Colors.Transparent,
            Content = grid
        };
        ToolTipProperties.SetText(item, title);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => onClick();
        item.GestureRecognizers.Add(tap);
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) =>
        {
            if (!accent.IsVisible)
                item.BackgroundColor = ThemeColors.Get("ControlFillHover", Colors.Transparent);
        };
        pointer.PointerExited += (_, _) => HighlightRail(_activeKey);
        item.GestureRecognizers.Add(pointer);
        return (item, accent);
    }

    private void HighlightRail(string key)
    {
        var selectedBg = ThemeColors.Get("AccentLight", ThemeColors.Get("ControlFill", Colors.LightGray));
        var accentColor = ThemeColors.Get("Accent", Colors.DodgerBlue);
        foreach (var (item, accent, k) in _railItems)
        {
            var on = k == key;
            item.BackgroundColor = on ? selectedBg : Colors.Transparent;
            accent.Color = accentColor;
            accent.IsVisible = on;
        }

        ApplyFooterSelection(_settingsItem, _settingsAccent, key == "Settings", selectedBg, accentColor);
        ApplyFooterSelection(_helpItem, _helpAccent, key == "Help", selectedBg, accentColor);
        // 布局切换按钮不显示选中态
        if (NavFooter.Children.Count > 0 && NavFooter.Children[0] is Border layoutBtn)
            layoutBtn.BackgroundColor = Colors.Transparent;
    }

    private static void ApplyFooterSelection(Border? item, BoxView? accent, bool on, Color selectedBg, Color accentColor)
    {
        if (item is null || accent is null) return;
        item.BackgroundColor = on ? selectedBg : Colors.Transparent;
        accent.Color = accentColor;
        accent.IsVisible = on;
    }

    private void OnCycleNavLayout()
    {
        _navLayoutUserOverride = true;
        _navLayout = _navLayout switch
        {
            NavLayout.Fluent => NavLayout.Expanded,
            NavLayout.Expanded => NavLayout.Compact,
            _ => NavLayout.Fluent
        };
        ApplyNavLayout();
    }

    private void OnRailClick(string key)
    {
        _activeKey = key;
        HighlightRail(key);
        if (key == "Home")
        {
            NavigateHome();
            return;
        }
        OpenCategory(key);
    }

    private void OpenCategory(string key)
    {
        _activeKey = key;
        HighlightRail(key);
        PageTitle.Text = key;
        var pages = _pages.Where(p => p.Category == key).ToList();
        Show(() => GalleryPages.Category(pages, OpenDemo));
    }

    private void NavigateHome()
    {
        _activeKey = "Home";
        HighlightRail("Home");
        PageTitle.Text = "Dashboard";
        Show(() => GalleryPages.Home(_pages, OpenDemo, OpenCategory));
    }

    private void OpenDemo(DemoPageInfo info)
    {
        _activeKey = info.Category;
        HighlightRail(info.Category);
        PageTitle.Text = info.Title;
        Show(info.Create);
    }

    private void OnSettings()
    {
        _activeKey = "Settings";
        HighlightRail("Settings");
        PageTitle.Text = "设置";
        Show(() => GalleryPages.Settings(OnSettingsChromeChanged));
    }

    private void OnSettingsChromeChanged()
    {
        ApplyChrome();
        // 设置页内改主题时只刷新壳层，避免重建设置页打断交互
        if (_activeKey != "Settings")
        {
            ApplyNavLayout();
            if (_currentPage is not null)
                ContentHost.Content = _currentPage();
        }
    }

    private void OnHelp()
    {
        _activeKey = "Help";
        HighlightRail("Help");
        PageTitle.Text = "帮助";
        Show(GalleryPages.Help);
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        var q = e.NewTextValue?.Trim() ?? "";
        if (string.IsNullOrEmpty(q))
        {
            if (_activeKey == "Help") OnHelp();
            else if (_activeKey == "Settings") OnSettings();
            else OnRailClick(_activeKey);
            return;
        }

        var hits = _pages.Where(p =>
            p.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            p.Category.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        PageTitle.Text = $"搜索：{q}";
        Show(() => GalleryPages.Category(hits, OpenDemo));
    }

    private void Show(Func<View> factory)
    {
        _currentPage = factory;
        ContentHost.Content = factory();
    }
}
