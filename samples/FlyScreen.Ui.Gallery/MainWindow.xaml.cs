using System.Windows;
using System.Windows.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Demo;
using FlyScreen.Ui.Gallery.Pages;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Themes;

namespace FlyScreen.Ui.Gallery;

public partial class MainWindow : FluentWindow
{
    private readonly List<DemoPageInfo> _pages;
    private string _activeKey = "Home";

    private static readonly (string Key, string Title, Symbol Icon)[] RailDefs =
    [
        ("Home", "首页", Symbol.Home),
        ("基础", "基础", Symbol.Keyboard),
        ("表面", "表面", Symbol.Programs),
        ("列表", "列表", Symbol.List),
        ("导航", "导航", Symbol.Menu),
        ("反馈", "反馈", Symbol.Message),
        ("图标", "图标", Symbol.Placeholder),
        ("Shell", "Shell", Symbol.Computer)
    ];

    public MainWindow()
    {
        InitializeComponent();
        SurfaceOpacity = ThemeService.SurfaceOpacity;
        _pages = DemoPageCatalog.Discover().Where(p => p.Implemented).ToList();
        ConfigureShellNav();
        ThemeService.Changed += (_, _) => Dispatcher.Invoke(ApplyChrome);
        SyncNavColumnWidth();
        ApplyChrome();
        NavigateHome();
    }

    private void ConfigureShellNav()
    {
        ShellNav.Items.Clear();
        foreach (var (key, title, icon) in RailDefs)
            ShellNav.Items.Add(GalleryNavEntry.Create(key, title, icon));

        ShellNav.Items.Add(GalleryNavEntry.LayoutToggle("布局", Symbol.Menu));
        ShellNav.Items.Add(GalleryNavEntry.Create("Settings", "设置", Symbol.Settings, footer: true));
        ShellNav.Items.Add(GalleryNavEntry.Create("Help", "帮助", Symbol.Help, footer: true));
        ShellNav.SelectedKey = "Home";
    }

    private void OnShellNavItemInvoked(object sender, GalleryNavItemRoutedEventArgs e)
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
                OpenSettings();
                break;
            case "Help":
                OpenHelp();
                break;
            default:
                OpenCategory(key);
                break;
        }
    }

    private void OnShellNavLayoutModeChanged(object sender, RoutedEventArgs e) =>
        SyncNavColumnWidth();

    private void SyncNavColumnWidth() =>
        NavColumn.Width = new GridLength(ShellNav.PaneWidth);

    private void ApplyChrome()
    {
        SurfaceOpacity = ThemeService.SurfaceOpacity;
        WallpaperSource = ThemeService.WallpaperImage;

        var wallpaper = ThemeService.Current == ApplicationTheme.Wallpaper && ThemeService.WallpaperImage is not null;
        var chrome = ResolveChromeBrush(wallpaper);
        AppTitleBar.Background = chrome;
        ShellNav.SetChromeBackground(chrome);
    }

    private Brush ResolveChromeBrush(bool wallpaper)
    {
        if (!wallpaper)
            return TryFindResource("LayerBrush") as Brush ?? Brushes.White;

        var layer = TryFindResource("LayerColor") as Color?
                    ?? (TryFindResource("LayerBrush") as SolidColorBrush)?.Color
                    ?? Colors.White;
        var a = (byte)(Math.Clamp(SurfaceOpacity, 0, 1) * 255);
        return new SolidColorBrush(Color.FromArgb(a, layer.R, layer.G, layer.B));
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
        ContentFrame.Navigate(new CategoryPage(key, _pages.Where(p => p.Category == key).ToList(), OpenDemo));
    }

    private void NavigateHome()
    {
        SelectNav("Home");
        PageTitle.Text = "Dashboard";
        ContentFrame.Navigate(new HomePage(_pages, OpenDemo));
    }

    public void OpenDemo(DemoPageInfo info)
    {
        SelectNav(info.Category);
        PageTitle.Text = info.Title;
        ContentFrame.Navigate(Activator.CreateInstance(info.PageType));
    }

    private void OnSearchChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        var q = SearchBox.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(q))
        {
            if (_activeKey == "Help") OpenHelp();
            else if (_activeKey == "Settings") OpenSettings();
            else if (_activeKey == "Home") NavigateHome();
            else OpenCategory(_activeKey);
            return;
        }

        var hits = _pages.Where(p =>
            p.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            p.Category.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        PageTitle.Text = $"搜索：{q}";
        ContentFrame.Navigate(new CategoryPage("搜索", hits, OpenDemo));
    }

    private void OpenSettings()
    {
        SelectNav("Settings");
        PageTitle.Text = "设置";
        ContentFrame.Navigate(new SettingsPage());
    }

    private void OpenHelp()
    {
        SelectNav("Help");
        PageTitle.Text = "帮助";
        ContentFrame.Navigate(new HelpPage());
    }
}
