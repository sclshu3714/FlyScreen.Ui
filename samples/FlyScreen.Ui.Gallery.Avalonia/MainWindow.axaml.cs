using Avalonia.Controls;
using Avalonia.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Avalonia;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Gallery.Avalonia.Pages;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using Fui = FlyScreen.Ui.Avalonia.Controls;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Gallery.Avalonia;

/// <summary>对标 WPF Gallery：FluentWindow + GalleryNav + 内容区。</summary>
public partial class MainWindow : Fui.FluentWindow
{
    private readonly IReadOnlyList<DemoPageInfo> _pages = DemoCatalog.All;
    private string _activeKey = "Home";
    private Func<Control>? _currentPage;

    public MainWindow()
    {
        InitializeComponent();
        ConfigureShellNav();
        SearchBox.TextChanged += (_, _) => OnSearchChanged();
        ThemeService.Changed += (_, _) => global::Avalonia.Threading.Dispatcher.UIThread.Post(ApplyChrome);
        ShellNav.ItemInvoked += (_, e) => OnShellNavItemInvoked(e.Entry);
        ShellNav.LayoutModeChanged += (_, _) => SyncNavColumnWidth();
        SyncNavColumnWidth();
        ApplyChrome();
        NavigateHome();
    }

    private void ConfigureShellNav()
    {
        ShellNav.Items.Clear();
        foreach (var (key, title, icon) in DemoCatalog.RailDefs)
            ShellNav.Items.Add(GalleryNavEntry.Create(key, title, icon));

        ShellNav.Items.Add(GalleryNavEntry.LayoutToggle("布局", Symbol.Menu));
        ShellNav.Items.Add(GalleryNavEntry.Create("Settings", "设置", Symbol.Settings, footer: true));
        ShellNav.Items.Add(GalleryNavEntry.Create("Help", "帮助", Symbol.Help, footer: true));
        ShellNav.SelectedKey = "Home";
    }

    private void OnShellNavItemInvoked(GalleryNavEntry entry)
    {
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

    private void SyncNavColumnWidth() =>
        RootGrid.ColumnDefinitions[0].Width = new GridLength(ShellNav.PaneWidth);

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

    private void ApplyChrome()
    {
        var wallpaper = ThemeService.Current == ApplicationTheme.Wallpaper && ThemeService.WallpaperImage is not null;
        WallpaperImage.Source = ThemeService.WallpaperImage;
        WallpaperImage.IsVisible = wallpaper;
        WallpaperScrim.IsVisible = wallpaper;
        Background = wallpaper
            ? Brushes.Transparent
            : ThemeBrush("BackgroundBrush") ?? Brushes.White;
        SurfaceOpacity = ThemeService.SurfaceOpacity;
        WallpaperSource = ThemeService.WallpaperImage;

        var chrome = ResolveChromeBrush(wallpaper);
        AppTitleBar.Background = chrome;
        ShellNav.Background = chrome;
    }

    private IBrush ResolveChromeBrush(bool wallpaper)
    {
        if (!wallpaper)
            return ThemeBrush("LayerBrush") ?? Brushes.White;

        Color layer = Colors.White;
        if (AvaApp.Current?.TryGetResource("LayerColor", ActualThemeVariant, out var v) == true)
        {
            if (v is Color c) layer = c;
            else if (v is SolidColorBrush scb) layer = scb.Color;
        }
        else if (ThemeBrush("LayerBrush") is SolidColorBrush brush)
            layer = brush.Color;

        var a = (byte)(Math.Clamp(ThemeService.SurfaceOpacity, 0, 1) * 255);
        return new SolidColorBrush(Color.FromArgb(a, layer.R, layer.G, layer.B));
    }

    private void OnSearchChanged()
    {
        var q = SearchBox.Text?.Trim() ?? "";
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

    private void Show(Func<Control> factory)
    {
        _currentPage = factory;
        ContentHost.Content = factory();
    }

    private static IBrush? ThemeBrush(string key)
    {
        if (AvaApp.Current?.TryGetResource(key, AvaApp.Current.ActualThemeVariant, out var v) == true
            && v is IBrush b)
            return b;
        return null;
    }
}
