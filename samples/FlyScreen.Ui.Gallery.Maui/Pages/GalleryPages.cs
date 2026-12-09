using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Bootstrap;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Typography;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Pages;

/// <summary>首页 Dashboard / 分类页 / 帮助页，对标 WPF HomePage、CategoryPage、HelpPage。</summary>
internal static class GalleryPages
{
    private static readonly string[] PopularTitles =
        ["Button", "NumberBox", "Card", "ListView", "DataGrid", "TabView", "NavigationView", "InfoBar"];

    private static readonly string[] PopularColors =
        ["#4CC9F0", "#4895EF", "#4361EE", "#3A0CA3", "#7209B7", "#F72585", "#4ADE80", "#FBBF24"];

    private static readonly string[] CategoryOrder = ["基础", "表面", "列表", "导航", "反馈", "图标", "Shell", "其它"];

    /// <summary>按 UiProfile：手机 1–2 列，平板竖 2–3 / 横 3–4，桌面更宽。</summary>
    private static (int Popular, int Categories) GridColumns(UiProfile profile) => profile.Device switch
    {
        UiDeviceKind.Phone when profile.IsPortrait => (1, 1),
        UiDeviceKind.Phone => (2, 2),
        UiDeviceKind.Tablet when profile.IsPortrait => (2, 2),
        UiDeviceKind.Tablet => (3, 3),
        _ when profile.Width < UiProfileRules.CompactShellWidth => (2, 2),
        _ when profile.Width < UiProfileRules.TabletMaxEdge => (3, 3),
        _ => (4, 3)
    };

    public static View Home(IReadOnlyList<DemoPageInfo> pages, Action<DemoPageInfo> openDemo, Action<string> openCategory)
    {
        var profile = MauiUiProfile.Current;
        var (popularCols, categoryCols) = GridColumns(profile);
        var featured = pages.FirstOrDefault(p => p.Title == "Button") ?? pages[0];
        var panel = new VerticalStackLayout();
        panel.Children.Add(Hero(featured, openDemo));

        panel.Children.Add(new Fui.TextBlock { Text = "Most popular", FontTypography = FontTypography.Subtitle, Margin = new Thickness(0, 0, 0, 16) });
        var hits = PopularTitles
            .Select(t => pages.FirstOrDefault(p => p.Title == t))
            .OfType<DemoPageInfo>()
            .ToList();
        panel.Children.Add(UniformGrid(popularCols, hits.Select((info, i) =>
            DashboardCard(info, Color.FromArgb(PopularColors[i % PopularColors.Length]), () => openDemo(info)))));

        panel.Children.Add(new Fui.TextBlock { Text = "Categories", FontTypography = FontTypography.Subtitle, Margin = new Thickness(0, 28, 0, 16) });
        var categories = pages
            .GroupBy(p => p.Category)
            .OrderBy(g => Array.IndexOf(CategoryOrder, g.Key))
            .Select(g => DashboardCard(g.Key, $"{g.Count()} 个控件", DemoCatalog.ResolveIcon(g.First()), Color.FromArgb("#60A5FA"), () => openCategory(g.Key)));
        panel.Children.Add(UniformGrid(categoryCols, categories));

        return Scroll(panel);
    }

    public static View Category(IReadOnlyList<DemoPageInfo> pages, Action<DemoPageInfo> openDemo)
    {
        var panel = new VerticalStackLayout();
        panel.Children.Add(new Fui.TextBlock
        {
            Text = pages.Count == 0 ? "暂无控件" : $"{pages.Count} 个控件",
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 0, 0, 16)
        });

        var wrap = new FlexLayout { Wrap = FlexWrap.Wrap, Direction = FlexDirection.Row, AlignItems = FlexAlignItems.Start, AlignContent = FlexAlignContent.Start };
        foreach (var info in pages.OrderBy(p => p.Order).ThenBy(p => p.Title, StringComparer.Ordinal))
        {
            var local = info;
            var tile = Tile(DemoUi.Stack(
                new Fui.SymbolIcon(DemoCatalog.ResolveIcon(local)) { IconSize = 28, HorizontalOptions = LayoutOptions.Start, Margin = new Thickness(0, 0, 0, 10) },
                new Fui.TextBlock { Text = local.Title, FontTypography = FontTypography.BodyStrong },
                new Fui.TextBlock { Text = local.Category, FontTypography = FontTypography.Caption, Margin = new Thickness(0, 4, 0, 0) }),
                () => openDemo(local));
            tile.WidthRequest = 220;
            // 勿写死 HeightRequest：112 刚好塞满内容，WinUI Border 底边描边会被裁切
            tile.MinimumHeightRequest = 120;
            wrap.Children.Add(tile);
        }
        panel.Children.Add(wrap);
        return Scroll(panel);
    }

    public static View Help()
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
            LineBreakMode = LineBreakMode.WordWrap,
            Margin = new Thickness(0, 0, 0, 12)
        };

        // 与 DemoLayout 代码区一致：只读 Editor 便于整段选中复制
        static View Code(string text) => new Editor
        {
            Text = text.Trim(),
            IsReadOnly = true,
            FontFamily = "OpenSansRegular",
            FontSize = 13,
            AutoSize = EditorAutoSizeOption.TextChanges,
            MinimumHeightRequest = 120,
            MaximumHeightRequest = 360,
            Margin = new Thickness(0, 0, 0, 16),
            BackgroundColor = Colors.Transparent,
            TextColor = ThemeColors.Get("TextPrimary", Colors.Black)
        };

        var stack = new VerticalStackLayout { MaximumWidthRequest = 860, HorizontalOptions = LayoutOptions.Start };
        stack.Children.Add(Body(
            "新项目请按下方步骤，将完整片段复制到对应文件即可引入控件、主题样式与图标库。也可打开 Shell →「启用」切换步骤复制。"));
        stack.Children.Add(Heading("导航"));
        stack.Children.Add(Body("左侧图标轨按分类浏览；首页 Dashboard 展示热门控件；顶部可搜索。"));
        stack.Children.Add(Heading("主题"));
        stack.Children.Add(Body("左侧「设置」可切换浅色 / 深色 / 背景图，并选择壁纸与布局透明度。"));
        stack.Children.Add(Heading("MAUI 启用（完整可复制）"));
        stack.Children.Add(Body("引用 FlyScreen.Ui.Maui 会传递引入 FlyScreen.Ui 与图标库。按顺序粘贴："));
        foreach (var snip in LibraryBootstrapSamples.ForMaui)
        {
            stack.Children.Add(new Fui.TextBlock
            {
                Text = snip.Title,
                FontTypography = FontTypography.BodyStrong,
                Margin = new Thickness(0, 8, 0, 6)
            });
            stack.Children.Add(Code(snip.Content));
        }
        stack.Children.Add(Heading("对标"));
        stack.Children.Add(Body("完整控件对标进度见仓库 docs/wpfui-parity.md。"));
        return Scroll(stack);
    }

    /// <summary>外观设置：主题模式、背景图与布局透明度。</summary>
    public static View Settings(Action? onChromeChanged = null)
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
            LineBreakMode = LineBreakMode.WordWrap,
            Margin = new Thickness(0, 0, 0, 12)
        };

        var themeBox = new Fui.ComboBox
        {
            WidthRequest = 220,
            ItemsSource = new[] { "浅色", "深色", "背景图" },
            SelectedIndex = ThemeIndex(ThemeService.Current),
            HorizontalOptions = LayoutOptions.Start
        };

        var wallpaperPath = new Fui.TextBlock
        {
            Text = ThemeService.WallpaperImage is null ? "未选择" : "已设置壁纸",
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 8, 0, 0)
        };

        var pick = new Fui.Button
        {
            Text = "选择背景图…",
            Appearance = ControlAppearance.Secondary,
            HorizontalOptions = LayoutOptions.Start,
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
            WidthRequest = 280,
            HorizontalOptions = LayoutOptions.Start
        };

        var wallpaperPanel = new VerticalStackLayout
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

        themeBox.SelectedIndexChanged += (_, _) =>
        {
            var theme = themeBox.SelectedIndex switch
            {
                1 => ApplicationTheme.Dark,
                2 => ApplicationTheme.Wallpaper,
                _ => ApplicationTheme.Light
            };
            if (theme != ThemeService.Current)
                ThemeService.Apply(theme, ThemeResources.Apply);
            SyncWallpaperPanel();
            onChromeChanged?.Invoke();
        };

        pick.Clicked += async (_, _) =>
        {
            try
            {
                // unpackaged WinUI 上 FilePicker.Default 易抛 COMException，改用绑定 HWND 的原生选择器
                var path = await WallpaperPicker.PickImageAsync();
                if (string.IsNullOrEmpty(path)) return;
                ThemeService.SetWallpaper(path);
                if (ThemeService.Current != ApplicationTheme.Wallpaper)
                    ThemeService.Apply(ApplicationTheme.Wallpaper, ThemeResources.Apply);
                themeBox.SelectedIndex = ThemeIndex(ApplicationTheme.Wallpaper);
                SyncWallpaperPanel();
                onChromeChanged?.Invoke();
            }
            catch (Exception ex)
            {
                var page = Application.Current?.Windows.FirstOrDefault()?.Page;
                if (page is not null)
                    await page.DisplayAlertAsync("无法选择图片", ex.Message, "确定");
            }
        };

        opacity.ValueChanged += (_, e) =>
        {
            ThemeService.SetSurfaceOpacity(e.NewValue);
            opacityLabel.Text = $"布局透明度：{e.NewValue:0.00}";
            onChromeChanged?.Invoke();
        };

        var stack = new VerticalStackLayout { MaximumWidthRequest = 640, HorizontalOptions = LayoutOptions.Start };
        stack.Children.Add(Heading("外观"));
        stack.Children.Add(Body("主题与壁纸设置已从标题栏迁移至此。"));
        stack.Children.Add(new Fui.TextBlock
        {
            Text = "主题模式",
            FontTypography = FontTypography.BodyStrong,
            Margin = new Thickness(0, 12, 0, 6)
        });
        stack.Children.Add(themeBox);
        stack.Children.Add(wallpaperPanel);
        return Scroll(stack);

        static int ThemeIndex(ApplicationTheme theme) => theme switch
        {
            ApplicationTheme.Dark => 1,
            ApplicationTheme.Wallpaper => 2,
            _ => 0
        };
    }

    private static View Hero(DemoPageInfo featured, Action<DemoPageInfo> openDemo)
    {
        static LinearGradientBrush Gradient(Point end, params (string Hex, float Offset)[] stops)
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = end };
            foreach (var (hex, offset) in stops)
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(hex), offset));
            return brush;
        }

        var action = new Fui.Button
        {
            Text = $"打开 {featured.Title}",
            Appearance = ControlAppearance.Secondary,
            HorizontalOptions = LayoutOptions.Start,
            Padding = new Thickness(16, 8)
        };
        action.Clicked += (_, _) => openDemo(featured);

        var bars = new HorizontalStackLayout
        {
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 48, 0),
            Opacity = 0.35,
            Spacing = 12
        };
        foreach (var (h, hex) in new[] { (160, "#4CC9F0"), (200, "#4895EF"), (140, "#4361EE"), (180, "#3A0CA3") })
        {
            bars.Children.Add(new Border
            {
                WidthRequest = 28,
                HeightRequest = h,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                BackgroundColor = Color.FromArgb(hex),
                VerticalOptions = LayoutOptions.Center
            });
        }

        var text = new Grid
        {
            Margin = 28,
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        text.Add(DemoUi.Stack(
            new Fui.TextBlock { Text = "Dashboard", FontTypography = FontTypography.Title, TextColor = Colors.White },
            new Fui.TextBlock { Text = "FlyScreen.Ui 控件库演示", TextColor = Colors.White, Opacity = 0.75, Margin = new Thickness(0, 4, 0, 0) }), 0, 0);
        var bottom = DemoUi.Stack(
            new Fui.TextBlock { Text = featured.Title, FontTypography = FontTypography.Subtitle, TextColor = Colors.White },
            new Fui.TextBlock
            {
                Text = $"{featured.Category} · 查看预览、属性与示例代码",
                FontTypography = FontTypography.Caption,
                TextColor = Colors.White,
                Opacity = 0.85,
                Margin = new Thickness(0, 6, 0, 14)
            },
            action);
        bottom.MaximumWidthRequest = 520;
        bottom.HorizontalOptions = LayoutOptions.Start;
        text.Add(bottom, 0, 2);

        return new Border
        {
            HeightRequest = 280,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Margin = new Thickness(0, 0, 0, 28),
            Background = Gradient(new Point(1, 1), ("#1B3A4B", 0f), ("#0D1B2A", 0.45f), ("#1B263B", 1f)),
            Content = new Grid
            {
                Children =
                {
                    bars,
                    new BoxView
                    {
                        VerticalOptions = LayoutOptions.End,
                        HeightRequest = 160,
                        Background = Gradient(new Point(0, 1), ("#000D1B2A", 0f), ("#CC0D1B2A", 1f))
                    },
                    text
                }
            }
        };
    }

    private static View DashboardCard(DemoPageInfo info, Color accent, Action onClick) =>
        DashboardCard(info.Title, info.Category, DemoCatalog.ResolveIcon(info), accent, onClick);

    private static View DashboardCard(string title, string subtitle, Symbol icon, Color accent, Action onClick)
    {
        var tile = Tile(DemoUi.Stack(
            new Fui.SymbolIcon(icon)
            {
                IconSize = 28,
                Foreground = accent,
                HorizontalOptions = LayoutOptions.Start,
                Margin = new Thickness(0, 0, 0, 12)
            },
            new Fui.TextBlock { Text = title, FontTypography = FontTypography.BodyStrong },
            new Fui.TextBlock { Text = subtitle, FontTypography = FontTypography.Caption, Margin = new Thickness(0, 4, 0, 0) }), onClick);
        tile.MinimumHeightRequest = 120;
        return tile;
    }

    /// <summary>可点击卡片：ControlFill 表面 + 悬停高亮。</summary>
    private static Border Tile(View content, Action onClick)
    {
        var normal = ThemeColors.Get("ControlFill", Colors.White);
        var tile = new Border
        {
            Padding = 16,
            Margin = new Thickness(0, 0, 12, 12),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Stroke = ThemeColors.Get("ControlStroke", Colors.LightGray),
            BackgroundColor = normal,
            Content = content
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => onClick();
        tile.GestureRecognizers.Add(tap);
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => tile.BackgroundColor = ThemeColors.Get("ControlFillHover", normal);
        pointer.PointerExited += (_, _) => tile.BackgroundColor = normal;
        tile.GestureRecognizers.Add(pointer);
        return tile;
    }

    private static Grid UniformGrid(int columns, IEnumerable<View> items)
    {
        var grid = new Grid();
        for (var c = 0; c < columns; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        var index = 0;
        foreach (var item in items)
        {
            if (index % columns == 0)
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(item, index % columns, index / columns);
            index++;
        }
        return grid;
    }

    private static ScrollView Scroll(View content) => new()
    {
        Padding = new Thickness(24, 8, 24, 24),
        Content = content
    };
}
