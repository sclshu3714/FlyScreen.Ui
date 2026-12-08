using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Themes;
using FlyScreen.Ui.Typography;
using Microsoft.Win32;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Pages;

/// <summary>Gallery 设置：主题模式、壁纸与布局透明度。</summary>
public sealed class SettingsPage : Page
{
    private readonly Fui.ComboBox _themeBox;
    private readonly Fui.TextBlock _wallpaperPath;
    private readonly Slider _opacity;
    private readonly Fui.TextBlock _opacityLabel;
    private readonly StackPanel _wallpaperPanel;

    public SettingsPage()
    {
        Background = System.Windows.Media.Brushes.Transparent;

        _themeBox = new Fui.ComboBox
        {
            Width = 220,
            Height = 32,
            ItemsSource = new[] { "浅色", "深色", "背景图" },
            SelectedIndex = ThemeIndex(ThemeService.Current)
        };
        _themeBox.SelectionChanged += (_, _) => ApplyThemeFromUi();

        _wallpaperPath = new Fui.TextBlock
        {
            Text = ThemeService.WallpaperImage is null ? "未选择" : "已设置壁纸",
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 8, 0, 0)
        };

        var pick = new Fui.Button
        {
            Content = "选择背景图…",
            Appearance = ControlAppearance.Secondary,
            Height = 32,
            Margin = new Thickness(0, 8, 0, 0)
        };
        pick.Click += OnPickWallpaper;

        _opacity = new Slider
        {
            Minimum = 0.2,
            Maximum = 1,
            Value = ThemeService.SurfaceOpacity,
            Width = 280,
            Margin = new Thickness(0, 8, 0, 0)
        };
        _opacityLabel = new Fui.TextBlock
        {
            Text = $"布局透明度：{ThemeService.SurfaceOpacity:0.00}",
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 4, 0, 0)
        };
        _opacity.ValueChanged += (_, _) =>
        {
            ThemeService.SetSurfaceOpacity(_opacity.Value);
            _opacityLabel.Text = $"布局透明度：{_opacity.Value:0.00}";
        };

        _wallpaperPanel = new StackPanel
        {
            Margin = new Thickness(0, 16, 0, 0),
            Children =
            {
                Heading("背景图"),
                Body("仅「背景图」主题生效：选择图片，并用透明度控制布局衬底（壁纸透过程度）。"),
                pick,
                _wallpaperPath,
                _opacityLabel,
                _opacity
            }
        };

        var panel = new StackPanel { MaxWidth = 640 };
        panel.Children.Add(Heading("外观"));
        panel.Children.Add(Body("主题与壁纸设置已从标题栏迁移至此。"));
        panel.Children.Add(new Fui.TextBlock
        {
            Text = "主题模式",
            FontTypography = FontTypography.BodyStrong,
            Margin = new Thickness(0, 12, 0, 6)
        });
        panel.Children.Add(_themeBox);
        panel.Children.Add(_wallpaperPanel);

        Content = new ScrollViewer
        {
            Padding = new Thickness(24),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = panel
        };

        SyncWallpaperPanel();
        ThemeService.Changed += (_, _) => Dispatcher.Invoke(SyncFromService);
    }

    private void SyncFromService()
    {
        if (_themeBox.SelectedIndex != ThemeIndex(ThemeService.Current))
            _themeBox.SelectedIndex = ThemeIndex(ThemeService.Current);
        if (Math.Abs(_opacity.Value - ThemeService.SurfaceOpacity) > 0.001)
            _opacity.Value = ThemeService.SurfaceOpacity;
        SyncWallpaperPanel();
    }

    private void SyncWallpaperPanel()
    {
        var wallpaper = ThemeService.Current == ApplicationTheme.Wallpaper;
        _wallpaperPanel.Visibility = wallpaper ? Visibility.Visible : Visibility.Collapsed;
        _wallpaperPath.Text = ThemeService.WallpaperImage is null ? "未选择" : "已设置壁纸";
    }

    private void ApplyThemeFromUi()
    {
        var theme = _themeBox.SelectedIndex switch
        {
            1 => ApplicationTheme.Dark,
            2 => ApplicationTheme.Wallpaper,
            _ => ApplicationTheme.Light
        };
        if (theme != ThemeService.Current)
            ThemeService.Apply(theme);
        SyncWallpaperPanel();
    }

    private void OnPickWallpaper(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "图像|*.png;*.jpg;*.jpeg;*.bmp;*.webp|所有文件|*.*",
            Title = "选择窗体背景图"
        };
        if (dlg.ShowDialog() != true) return;

        ThemeService.SetWallpaper(dlg.FileName);
        if (ThemeService.Current != ApplicationTheme.Wallpaper)
            ThemeService.Apply(ApplicationTheme.Wallpaper);
        _themeBox.SelectedIndex = ThemeIndex(ApplicationTheme.Wallpaper);
        SyncWallpaperPanel();
    }

    private static int ThemeIndex(ApplicationTheme theme) => theme switch
    {
        ApplicationTheme.Dark => 1,
        ApplicationTheme.Wallpaper => 2,
        _ => 0
    };

    private static Fui.TextBlock Heading(string text) => new()
    {
        Text = text,
        FontTypography = FontTypography.Subtitle,
        Margin = new Thickness(0, 8, 0, 8)
    };

    private static Fui.TextBlock Body(string text) => new()
    {
        Text = text,
        FontTypography = FontTypography.Body,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 0, 0, 12)
    };
}
