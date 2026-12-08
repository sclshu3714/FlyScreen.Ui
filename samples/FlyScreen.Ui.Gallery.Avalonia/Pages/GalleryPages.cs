using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Avalonia;
using FlyScreen.Ui.Bootstrap;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Avalonia.Controls;

namespace FlyScreen.Ui.Gallery.Avalonia.Pages;

/// <summary>首页 Dashboard / 分类页 / 帮助页，对标 WPF HomePage、CategoryPage、HelpPage。</summary>
internal static class GalleryPages
{
    private static readonly string[] PopularTitles =
        ["Button", "NumberBox", "Card", "ListView", "DataGrid", "TabView", "NavigationView", "InfoBar"];

    private static readonly string[] PopularColors =
        ["#4CC9F0", "#4895EF", "#4361EE", "#3A0CA3", "#7209B7", "#F72585", "#4ADE80", "#FBBF24"];

    private static readonly string[] CategoryOrder = ["基础", "表面", "列表", "导航", "反馈", "图标", "Shell", "其它"];

    public static Control Home(IReadOnlyList<DemoPageInfo> pages, Action<DemoPageInfo> openDemo, Action<string> openCategory)
    {
        var featured = pages.FirstOrDefault(p => p.Title == "Button") ?? pages[0];
        var panel = new StackPanel();
        panel.Children.Add(Hero(featured, openDemo));

        panel.Children.Add(new Fui.TextBlock { Text = "Most popular", FontTypography = FontTypography.Subtitle, Margin = new Thickness(0, 0, 0, 16) });
        var popular = new UniformGrid { Columns = 4 };
        var hits = PopularTitles
            .Select(t => pages.FirstOrDefault(p => p.Title == t))
            .OfType<DemoPageInfo>()
            .ToList();
        for (var i = 0; i < hits.Count; i++)
        {
            var info = hits[i];
            popular.Children.Add(DashboardCard(info.Title, info.Category, Color.Parse(PopularColors[i % PopularColors.Length]), () => openDemo(info)));
        }
        panel.Children.Add(popular);

        panel.Children.Add(new Fui.TextBlock { Text = "Categories", FontTypography = FontTypography.Subtitle, Margin = new Thickness(0, 28, 0, 16) });
        var categories = new UniformGrid { Columns = 3 };
        foreach (var group in pages.GroupBy(p => p.Category).OrderBy(g => Array.IndexOf(CategoryOrder, g.Key)))
        {
            var key = group.Key;
            categories.Children.Add(DashboardCard(key, $"{group.Count()} 个控件", Color.Parse("#60A5FA"), () => openCategory(key)));
        }
        panel.Children.Add(categories);

        return Scroll(panel);
    }

    public static Control Category(IReadOnlyList<DemoPageInfo> pages, Action<DemoPageInfo> openDemo)
    {
        var panel = new StackPanel();
        panel.Children.Add(new Fui.TextBlock
        {
            Text = pages.Count == 0 ? "暂无控件" : $"{pages.Count} 个控件",
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 0, 0, 16)
        });

        var wrap = new WrapPanel();
        foreach (var info in pages.OrderBy(p => p.Order).ThenBy(p => p.Title, StringComparer.Ordinal))
        {
            var local = info;
            var btn = new Fui.Button
            {
                Appearance = ControlAppearance.Secondary,
                Width = 220,
                Height = 112,
                Margin = new Thickness(0, 0, 12, 12),
                Padding = new Thickness(16),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                VerticalContentAlignment = VerticalAlignment.Top,
                CornerRadius = new CornerRadius(8),
                Content = new StackPanel
                {
                    Children =
                    {
                        new Fui.SymbolIcon
                        {
                            Symbol = DemoCatalog.ResolveIcon(local),
                            IconSize = 28,
                            HorizontalAlignment = HorizontalAlignment.Left,
                            Margin = new Thickness(0, 0, 0, 10)
                        },
                        new Fui.TextBlock { Text = local.Title, FontTypography = FontTypography.BodyStrong },
                        new Fui.TextBlock { Text = local.Category, FontTypography = FontTypography.Caption, Margin = new Thickness(0, 4, 0, 0) }
                    }
                }
            };
            btn.Click += (_, _) => openDemo(local);
            wrap.Children.Add(btn);
        }
        panel.Children.Add(wrap);
        return Scroll(panel);
    }

    public static Control Help()
    {
        static Fui.TextBlock Heading(string text) => new()
        {
            Text = text,
            FontTypography = FontTypography.Subtitle,
            Margin = new Thickness(0, 8, 0, 8)
        };

        static Fui.TextBlock Body(string text) => new()
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };

        var panel = new StackPanel
        {
            MaxWidth = 860,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        panel.Children.Add(Body(
            "新项目请按下方步骤，将完整片段复制到对应文件即可引入控件、主题样式与图标库。也可打开 Shell →「启用」切换步骤复制。"));
        panel.Children.Add(Heading("导航"));
        panel.Children.Add(Body("左侧图标轨按分类浏览；首页 Dashboard 展示热门控件；顶部可搜索。"));
        panel.Children.Add(Heading("主题"));
        panel.Children.Add(Body("左侧「设置」可切换浅色 / 深色 / 背景图，并选择壁纸与布局透明度。"));
        panel.Children.Add(Heading("Avalonia 启用（完整可复制）"));
        panel.Children.Add(Body("引用 FlyScreen.Ui.Avalonia 会传递引入 FlyScreen.Ui 与图标库。按顺序粘贴："));
        foreach (var snip in LibraryBootstrapSamples.ForAvalonia)
        {
            panel.Children.Add(new Fui.TextBlock
            {
                Text = snip.Title,
                FontTypography = FontTypography.BodyStrong,
                Margin = new Thickness(0, 8, 0, 6)
            });
            panel.Children.Add(new Fui.TextBox
            {
                Text = snip.Content.Trim(),
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new FontFamily("Consolas"),
                MinHeight = 120,
                MaxHeight = 360,
                Margin = new Thickness(0, 0, 0, 16)
            });
        }
        panel.Children.Add(Heading("对标"));
        panel.Children.Add(Body("完整控件对标进度见仓库 docs/wpfui-parity.md。"));
        return Scroll(panel);
    }

    /// <summary>外观设置：主题模式、背景图与布局透明度。</summary>
    public static Control Settings(Action? onChromeChanged = null)
    {
        static Fui.TextBlock Heading(string text) => new()
        {
            Text = text,
            FontTypography = FontTypography.Subtitle,
            Margin = new Thickness(0, 8, 0, 8)
        };
        static Fui.TextBlock Body(string text) => new()
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };

        var themeBox = new Fui.ComboBox
        {
            Width = 220,
            ItemsSource = new[] { "浅色", "深色", "背景图" },
            SelectedIndex = ThemeIndex(ThemeService.Current),
            HorizontalAlignment = HorizontalAlignment.Left
        };

        var wallpaperPath = new Fui.TextBlock
        {
            Text = ThemeService.WallpaperImage is null ? "未选择" : "已设置壁纸",
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 8, 0, 0)
        };

        var pick = new Fui.Button
        {
            Content = "选择背景图…",
            Appearance = ControlAppearance.Secondary,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0)
        };

        var opacityLabel = new Fui.TextBlock
        {
            Text = $"布局透明度：{ThemeService.SurfaceOpacity:0.00}",
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 12, 0, 4)
        };
        var opacity = new Slider
        {
            Minimum = 0.2,
            Maximum = 1,
            Value = ThemeService.SurfaceOpacity,
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left
        };

        var wallpaperPanel = new StackPanel
        {
            IsVisible = ThemeService.Current == ApplicationTheme.Wallpaper,
            Children =
            {
                Heading("背景图"),
                Body("仅「背景图」主题生效：选择图片，并用透明度控制布局衬底（壁纸透过程度）。"),
                pick,
                wallpaperPath,
                opacityLabel,
                opacity
            }
        };

        void SyncWallpaperPanel()
        {
            wallpaperPanel.IsVisible = ThemeService.Current == ApplicationTheme.Wallpaper;
            wallpaperPath.Text = ThemeService.WallpaperImage is null ? "未选择" : "已设置壁纸";
        }

        themeBox.SelectionChanged += (_, _) =>
        {
            var theme = themeBox.SelectedIndex switch
            {
                1 => ApplicationTheme.Dark,
                2 => ApplicationTheme.Wallpaper,
                _ => ApplicationTheme.Light
            };
            if (theme != ThemeService.Current)
                ThemeService.Apply(theme);
            SyncWallpaperPanel();
            onChromeChanged?.Invoke();
        };

        pick.Click += async (_, _) =>
        {
            var files = await TopLevel.GetTopLevel(pick)!.StorageProvider.OpenFilePickerAsync(
                new global::Avalonia.Platform.Storage.FilePickerOpenOptions
                {
                    Title = "选择窗体背景图",
                    AllowMultiple = false,
                    FileTypeFilter =
                    [
                        new global::Avalonia.Platform.Storage.FilePickerFileType("图像")
                        {
                            Patterns = ["*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp"]
                        }
                    ]
                });
            var file = files.FirstOrDefault();
            if (file is null) return;
            await using var stream = await file.OpenReadAsync();
            ThemeService.SetWallpaper(new Bitmap(stream));
            if (ThemeService.Current != ApplicationTheme.Wallpaper)
                ThemeService.Apply(ApplicationTheme.Wallpaper);
            themeBox.SelectedIndex = ThemeIndex(ApplicationTheme.Wallpaper);
            SyncWallpaperPanel();
            onChromeChanged?.Invoke();
        };

        opacity.PropertyChanged += (_, e) =>
        {
            if (e.Property != RangeBase.ValueProperty) return;
            ThemeService.SetSurfaceOpacity(opacity.Value);
            opacityLabel.Text = $"布局透明度：{opacity.Value:0.00}";
            onChromeChanged?.Invoke();
        };

        var panel = new StackPanel
        {
            MaxWidth = 640,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children =
            {
                Heading("外观"),
                Body("主题与壁纸设置已从标题栏迁移至此。"),
                new Fui.TextBlock
                {
                    Text = "主题模式",
                    FontTypography = FontTypography.BodyStrong,
                    Margin = new Thickness(0, 12, 0, 6)
                },
                themeBox,
                wallpaperPanel
            }
        };
        return Scroll(panel);

        static int ThemeIndex(ApplicationTheme theme) => theme switch
        {
            ApplicationTheme.Dark => 1,
            ApplicationTheme.Wallpaper => 2,
            _ => 0
        };
    }

    private static Control Hero(DemoPageInfo featured, Action<DemoPageInfo> openDemo)
    {
        var action = new Fui.Button
        {
            Content = $"打开 {featured.Title}",
            Appearance = ControlAppearance.Secondary,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(16, 8)
        };
        action.Click += (_, _) => openDemo(featured);

        var top = new StackPanel
        {
            Children =
            {
                new Fui.TextBlock { Text = "Dashboard", FontTypography = FontTypography.Title, Foreground = Brushes.White },
                new Fui.TextBlock { Text = "FlyScreen.Ui 控件库演示", Opacity = 0.75, Foreground = Brushes.White, Margin = new Thickness(0, 4, 0, 0) }
            }
        };
        DockPanel.SetDock(top, Dock.Top);

        var bottom = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            MaxWidth = 520,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children =
            {
                new Fui.TextBlock { Text = featured.Title, FontTypography = FontTypography.Subtitle, Foreground = Brushes.White },
                new Fui.TextBlock
                {
                    Text = $"{featured.Category} · 查看预览、属性与示例代码",
                    FontTypography = FontTypography.Caption,
                    TextWrapping = TextWrapping.Wrap,
                    Opacity = 0.85,
                    Foreground = Brushes.White,
                    Margin = new Thickness(0, 6, 0, 14)
                },
                action
            }
        };

        var bars = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 48, 0),
            Opacity = 0.35
        };
        foreach (var (h, hex) in new[] { (160, "#4CC9F0"), (200, "#4895EF"), (140, "#4361EE"), (180, "#3A0CA3") })
            bars.Children.Add(new Border { Width = 28, Height = h, CornerRadius = new CornerRadius(6), Margin = new Thickness(6, 0), Background = SolidColorBrush.Parse(hex) });

        return new Border
        {
            Height = 280,
            CornerRadius = new CornerRadius(16),
            ClipToBounds = true,
            Margin = new Thickness(0, 0, 0, 28),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#1B3A4B"), 0),
                    new GradientStop(Color.Parse("#0D1B2A"), 0.45),
                    new GradientStop(Color.Parse("#1B263B"), 1)
                }
            },
            Child = new Grid
            {
                Children =
                {
                    bars,
                    new Border
                    {
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Height = 160,
                        Background = new LinearGradientBrush
                        {
                            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                            GradientStops =
                            {
                                new GradientStop(Color.Parse("#000D1B2A"), 0),
                                new GradientStop(Color.Parse("#CC0D1B2A"), 1)
                            }
                        }
                    },
                    new DockPanel { Margin = new Thickness(28), Children = { top, bottom } }
                }
            }
        };
    }

    private static Control DashboardCard(string title, string subtitle, Color accent, Action onClick)
    {
        Border Bar(double height, byte alpha) => new()
        {
            Width = 10,
            Height = height,
            CornerRadius = new CornerRadius(3),
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new SolidColorBrush(Color.FromArgb(alpha, accent.R, accent.G, accent.B))
        };

        var bars = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 16),
            Children = { Bar(40, 255), Bar(52, 180), Bar(32, 120) }
        };
        DockPanel.SetDock(bars, Dock.Top);

        var btn = new Fui.Button
        {
            Appearance = ControlAppearance.Secondary,
            Margin = new Thickness(0, 0, 12, 12),
            MinHeight = 120,
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Content = new DockPanel
            {
                Children =
                {
                    bars,
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Children =
                        {
                            new Fui.TextBlock { Text = title, FontTypography = FontTypography.BodyStrong },
                            new Fui.TextBlock { Text = subtitle, FontTypography = FontTypography.Caption, Margin = new Thickness(0, 4, 0, 0) }
                        }
                    }
                }
            }
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static ScrollViewer Scroll(Control content) => new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Padding = new Thickness(24, 8, 24, 24),
        Content = content
    };
}
