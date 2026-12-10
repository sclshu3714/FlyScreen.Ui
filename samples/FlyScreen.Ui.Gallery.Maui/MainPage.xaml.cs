using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Gallery.Maui.Pages;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Navigation;

namespace FlyScreen.Ui.Gallery.Maui;

/// <summary>对标 WPF Gallery MainWindow：左侧 GalleryNav + 顶部标题/搜索 + 内容区。</summary>
public partial class MainPage : ContentPage
{
    private readonly IReadOnlyList<DemoPageInfo> _pages = DemoCatalog.All;
    private string _activeKey = "Home";
    private bool _navLayoutUserOverride;
    private Func<View>? _currentPage;
    private UiProfile _profile;

    public MainPage()
    {
        InitializeComponent();
        ConfigureShellNav();
        ThemeService.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(ApplyChrome);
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
        SyncNavColumnWidth();
        ApplyChrome();
        NavigateHome();
    }

    /// <summary>动态配置导航轨：分类 + 页脚（布局/设置/帮助）。</summary>
    private void ConfigureShellNav()
    {
        ShellNav.Items.Clear();
        foreach (var (key, title, icon) in DemoCatalog.RailDefs)
            ShellNav.Items.Add(GalleryNavEntry.Create(key, title, icon));

        ShellNav.Items.Add(GalleryNavEntry.Create("Help", "帮助", Symbol.Help, footer: true));
        ShellNav.Items.Add(GalleryNavEntry.Create("Settings", "设置", Symbol.Settings, footer: true));
        ShellNav.Items.Add(GalleryNavEntry.LayoutToggle("布局", Symbol.Menu));
        ShellNav.SelectedKey = "Home";
    }

    private void OnShellNavItemInvoked(object? sender, GalleryNavItemEventArgs e)
    {
        var entry = e.Entry;
        if (entry.CyclesLayout)
            return;

        var key = entry.Key ?? "";
        _activeKey = key;
        switch (key)
        {
            case "Home":
                NavigateHome();
                break;
            case "Settings":
                OnSettings();
                break;
            case "Help":
                OnHelp();
                break;
            default:
                OpenCategory(key);
                break;
        }
    }

    private void OnShellNavLayoutModeChanged(object? sender, EventArgs e)
    {
        _navLayoutUserOverride = true;
        SyncNavColumnWidth();
    }

    private void SyncNavColumnWidth()
    {
        RootGrid.ColumnDefinitions[0].Width = new GridLength(ShellNav.PaneWidth);
    }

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
        ShellNav.BackgroundColor = ResolveChromeColor();

#if WINDOWS
        GalleryWindowChrome.Apply();
#endif
    }

    private void ApplyUiProfile(double width, double height)
    {
        if (width <= 1 || height <= 1) return;
        var previous = _profile;
        _profile = MauiUiProfile.Update(width, height);
        var shellChanged = previous.Device != _profile.Device
            || previous.Orientation != _profile.Orientation
            || previous.StackHeaderChrome != _profile.StackHeaderChrome
            || previous.SuggestedNav != _profile.SuggestedNav;

        if (!_navLayoutUserOverride && ShellNav.LayoutMode != _profile.SuggestedNav)
        {
            ShellNav.LayoutMode = _profile.SuggestedNav;
            SyncNavColumnWidth();
        }

        ApplyHeaderForProfile(_profile);
        var pad = MauiDialogLayout.PagePadding(width, height);
        ContentHost.Padding = new Thickness(pad.Left, 0, pad.Right, pad.Bottom);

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

    private void SelectNav(string key)
    {
        _activeKey = key;
        ShellNav.SelectedKey = key;
    }

    private void OpenCategory(string key)
    {
        SelectNav(key);
        PageTitle.Text = key;
        var pages = _pages.Where(p => p.Category == key).ToList();
        Show(() => GalleryPages.Category(pages, OpenDemo));
    }

    private void NavigateHome()
    {
        SelectNav("Home");
        PageTitle.Text = "Dashboard";
        Show(() => GalleryPages.Home(_pages, OpenDemo, OpenCategory));
    }

    private void OpenDemo(DemoPageInfo info)
    {
        SelectNav(info.Category);
        PageTitle.Text = info.Title;
        Show(info.Create);
    }

    private void OnSettings()
    {
        SelectNav("Settings");
        PageTitle.Text = "设置";
        Show(() => GalleryPages.Settings(OnSettingsChromeChanged));
    }

    private void OnSettingsChromeChanged()
    {
        ApplyChrome();
        if (_activeKey != "Settings" && _currentPage is not null)
            ContentHost.Content = _currentPage();
    }

    private void OnHelp()
    {
        SelectNav("Help");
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
            else if (_activeKey == "Home") NavigateHome();
            else OpenCategory(_activeKey);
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
