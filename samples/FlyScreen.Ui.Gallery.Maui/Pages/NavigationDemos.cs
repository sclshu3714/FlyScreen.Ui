using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.BubbleMenu;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Validation;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Pages;

/// <summary>「导航」分类：NavigationView / BreadcrumbBar / CapsuleBreadcrumbBar / PathBreadcrumbBar / TabView。</summary>
internal static class NavigationDemos
{
    public static View NavigationView()
    {
        var nav = new Fui.NavigationView { PaneTitle = "Demo", Content = DemoUi.Body("Select an item", 16) };

        void AddItem(string name, Symbol symbol)
        {
            var item = new Fui.NavigationViewItem
            {
                Text = name,
                Appearance = ControlAppearance.Transparent,
                Icon = symbol,
                HorizontalOptions = LayoutOptions.Fill,
                Margin = new Thickness(4, 0)
            };
            nav.MenuItems.Add(item);
        }

        AddItem("Home", Symbol.Home);
        AddItem("Settings", Symbol.Settings);
        nav.SelectionChanged += (_, _) =>
        {
            if (nav.SelectedItem is Fui.NavigationViewItem item)
                nav.NavigateContent(DemoUi.Body($"Selected: {item.Text}", 16));
        };

        var back = new Fui.Button
        {
            Icon = Symbol.ChevronLeft,
            Appearance = ControlAppearance.Transparent,
            Padding = new Thickness(8, 6),
            IsEnabled = false
        };
        back.Clicked += (_, _) => nav.GoBack();
        var toggle = new Fui.Button { Icon = Symbol.Menu, Appearance = ControlAppearance.Transparent, Padding = new Thickness(8, 6) };
        toggle.Clicked += (_, _) => nav.IsPaneOpen = !nav.IsPaneOpen;
        nav.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Fui.NavigationView.CanGoBack))
                back.IsEnabled = nav.CanGoBack;
        };

        var shell = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
            Padding = 4
        };
        shell.Add(DemoUi.Row(4, back, toggle), 0, 0);
        shell.Add(nav, 0, 1);
        var host = DemoUi.Surface(shell, 8);
        host.WidthRequest = 560;
        host.HeightRequest = 360;

        return DemoUi.Build(
            host,
            nav,
            [
                ("IsPaneOpen", "导航"),
                ("PaneDisplayMode", "导航"),
                ("PaneTitle", "导航")
            ],
            DemoUi.Hint("切换菜单项会通过 NavigateContent 入栈；CanGoBack 时返回可用。", 8),
            () => $$"""
                    <ui:NavigationView PaneTitle="{{nav.PaneTitle}}" PaneDisplayMode="{{nav.PaneDisplayMode}}" IsPaneOpen="{{nav.IsPaneOpen}}">
                      <ui:NavigationView.MenuItems>
                        <ui:NavigationViewItem Text="Home"/>
                        <ui:NavigationViewItem Text="Settings"/>
                      </ui:NavigationView.MenuItems>
                    </ui:NavigationView>
                    """,
            () => """
                  var nav = new NavigationView { PaneTitle = "Demo" };
                  nav.NavigateContent(page);
                  if (nav.CanGoBack) nav.GoBack();
                  """);
    }

    public static View BreadcrumbBar()
    {
        string[] initial = ["Home", "Library", "Button"];
        var bar = new Fui.BreadcrumbBar();
        var log = DemoUi.Hint("", 12);

        void Reset()
        {
            bar.Items.Clear();
            foreach (var title in initial)
                bar.Items.Add(new Fui.BreadcrumbBarItem
                {
                    Text = title,
                    Appearance = ControlAppearance.Transparent,
                    Padding = new Thickness(6, 2)
                });
        }

        bar.ItemClicked += (_, e) =>
        {
            log.Text = $"Clicked[{e.Index}]: {e.Item.Text}";
            while (bar.Items.Count > e.Index + 1)
                bar.Items.RemoveAt(bar.Items.Count - 1);
        };
        Reset();

        var reset = new Fui.Button { Text = "重置路径", Appearance = ControlAppearance.Secondary, Margin = new Thickness(0, 12, 0, 0), HorizontalOptions = LayoutOptions.Start };
        reset.Clicked += (_, _) =>
        {
            Reset();
            log.Text = "";
        };

        return DemoUi.Build(
            DemoUi.Stack(bar, log),
            bar,
            [("MaxDisplayedItems", "布局")],
            DemoUi.Stack(
                DemoUi.Hint("ItemClicked 含 Index；点击前段会截断后续项。"),
                reset),
            () => """
                  <ui:BreadcrumbBar>
                    <ui:BreadcrumbBarItem Text="Home"/>
                    <ui:BreadcrumbBarItem Text="Library"/>
                    <ui:BreadcrumbBarItem Text="Button"/>
                  </ui:BreadcrumbBar>
                  """,
            () => """
                  var bar = new BreadcrumbBar();
                  bar.Items.Add(new BreadcrumbBarItem { Text = "Home" });
                  bar.ItemClicked += (_, e) => Navigate(e.Index);
                  """);
    }

    public static View CapsuleBreadcrumbBar()
    {
        var bar = new Fui.CapsuleBreadcrumbBar();
        var log = DemoUi.Hint("", 12);

        void Reset() => bar.SetItems(
        [
            new CapsuleBreadcrumbSegment { Id = "net", Title = "网络" },
            new CapsuleBreadcrumbSegment { Id = "pc", Title = "本机" },
            new CapsuleBreadcrumbSegment { Id = "tools", Title = "工具", IsActive = true, ShowClose = true }
        ]);

        bar.SegmentClicked += (_, e) => log.Text = $"点击: {e.Segment.Title}";
        bar.SegmentCloseClicked += (_, e) =>
        {
            log.Text = $"关闭: {e.Segment.Title}";
            bar.Items.Remove(e.Segment);
        };
        Reset();

        var reset = new Fui.Button { Text = "重置", Appearance = ControlAppearance.Secondary, Margin = new Thickness(0, 12, 0, 0), HorizontalOptions = LayoutOptions.Start };
        reset.Clicked += (_, _) =>
        {
            Reset();
            log.Text = "";
        };

        // —— 外观工具条：分隔符 / 外形 / 间距 / 宽度 / 内边距 / 背景图 ——
        Fui.Button Tool(string text, Action act)
        {
            var btn = new Fui.Button { Text = text, Appearance = ControlAppearance.Secondary };
            btn.Clicked += (_, _) => act();
            return btn;
        }

        var toolRows = new VerticalStackLayout { Spacing = 6, Margin = new Thickness(0, 12, 0, 0) };
        toolRows.Add(DemoUi.Row(6,
            Tool("无", () => { bar.Separator = CapsuleSeparatorStyle.None; log.Text = "分隔符：None"; }),
            Tool("|", () => { bar.Separator = CapsuleSeparatorStyle.Bar; log.Text = "分隔符：Bar"; }),
            Tool("·", () => { bar.Separator = CapsuleSeparatorStyle.Dot; log.Text = "分隔符：Dot"; }),
            Tool("<", () => { bar.Separator = CapsuleSeparatorStyle.Left; log.Text = "分隔符：Left"; }),
            Tool(">", () => { bar.Separator = CapsuleSeparatorStyle.Right; log.Text = "分隔符：Right"; }),
            Tool("自定义 →", () =>
            {
                bar.SeparatorText = "→";
                bar.Separator = CapsuleSeparatorStyle.Custom;
                log.Text = "分隔符：Custom →";
            })));
        toolRows.Add(DemoUi.Row(6,
            Tool("胶囊", () => { bar.ChipShape = CapsuleChipShape.Capsule; log.Text = "外形：胶囊"; }),
            Tool("平行四边形", () =>
            {
                bar.ChipShape = CapsuleChipShape.Parallelogram;
                log.Text = $"外形：平行四边形（斜量 {bar.ChipSkew}）";
            })));
        toolRows.Add(DemoUi.Row(6,
            Tool("间距 0", () => { bar.SeparatorSpacing = 0; bar.ItemSpacing = 0; log.Text = "间距：0"; }),
            Tool("间距 8", () => { bar.SeparatorSpacing = 8; bar.ItemSpacing = 8; log.Text = "间距：8"; }),
            Tool("间距 16", () => { bar.SeparatorSpacing = 16; bar.ItemSpacing = 16; log.Text = "间距：16"; })));
        toolRows.Add(DemoUi.Row(6,
            Tool("自适应宽度", () => { bar.ChipWidth = 0; log.Text = "宽度：自适应"; }),
            Tool("宽 96", () => { bar.ChipWidth = 96; log.Text = "宽度：96"; }),
            Tool("宽 140", () => { bar.ChipWidth = 140; log.Text = "宽度：140"; })));
        toolRows.Add(DemoUi.Row(6,
            Tool("标识线 开", () => { bar.ShowActiveIndicator = true; log.Text = "激活标识线：开"; }),
            Tool("标识线 关", () => { bar.ShowActiveIndicator = false; log.Text = "激活标识线：关"; })));
        toolRows.Add(DemoUi.Row(6,
            Tool("首项 圆角", () => { bar.FirstEdgeStyle = CapsuleEdgeStyle.Round; log.Text = "首项：圆角"; }),
            Tool("首项 直角", () => { bar.FirstEdgeStyle = CapsuleEdgeStyle.Flat; log.Text = "首项：直角"; }),
            Tool("首项 斜切", () => { bar.FirstEdgeStyle = CapsuleEdgeStyle.Skew; log.Text = "首项：斜切"; })));
        toolRows.Add(DemoUi.Row(6,
            Tool("末项 圆角", () => { bar.LastEdgeStyle = CapsuleEdgeStyle.Round; log.Text = "末项：圆角"; }),
            Tool("末项 直角", () => { bar.LastEdgeStyle = CapsuleEdgeStyle.Flat; log.Text = "末项：直角"; }),
            Tool("末项 斜切", () => { bar.LastEdgeStyle = CapsuleEdgeStyle.Skew; log.Text = "末项：斜切"; })));
        toolRows.Add(DemoUi.Row(6,
            Tool("贴合分段", () =>
            {
                bar.Separator = CapsuleSeparatorStyle.None;
                bar.ItemSpacing = 0;
                bar.ChipShape = CapsuleChipShape.Parallelogram;
                bar.ShowActiveIndicator = true;
                log.Text = "贴合分段：无分隔符 + 间距 0 + 标识线";
            })));
        toolRows.Add(DemoUi.Row(6,
            Tool("内边距 12,5", () => { bar.ChipPadding = new Thickness(12, 5, 12, 5); log.Text = "内边距：12,5"; }),
            Tool("内边距 20,5", () => { bar.ChipPadding = new Thickness(20, 5, 20, 5); log.Text = "内边距：20,5"; }),
            Tool("背景图 开/关", () =>
            {
                bar.ChipBackgroundImage = bar.ChipBackgroundImage is null ? CreateChipBackdrop() : null;
                log.Text = bar.ChipBackgroundImage is null ? "背景图：关" : "背景图：开";
            })));

        return DemoUi.Build(
            new VerticalStackLayout { Spacing = 0, Children = { bar, toolRows, log } },
            DemoUi.Stack(DemoUi.Hint("步骤式焦点：点击只切换激活胶囊，不移除其它项；关闭需 ShowClose"), reset),
            () => """
                  bar.SetItems(new[] {
                    new CapsuleBreadcrumbSegment { Id="a", Title="网络" },
                    new CapsuleBreadcrumbSegment { Id="b", Title="工具", IsActive=true, ShowClose=true }
                  });
                  """,
            () => """
                  var bar = new CapsuleBreadcrumbBar();
                  bar.SegmentClicked += (_, e) => { /* 已 NavigateTo：仅切换 IsActive */ };
                  bar.SegmentCloseClicked += (_, e) => bar.Items.Remove(e.Segment);
                  """);
    }

    /// <summary>演示用胶囊背景图（SkiaSharp 现画渐变，避免依赖图片资源）。</summary>
    private static Microsoft.Maui.Controls.ImageSource CreateChipBackdrop()
    {
        var bytes = CreateChipBackdropPng();
        return Microsoft.Maui.Controls.ImageSource.FromStream(() => new MemoryStream(bytes));
    }

    private static byte[] CreateChipBackdropPng()
    {
        using var bitmap = new SkiaSharp.SKBitmap(96, 32);
        using (var canvas = new SkiaSharp.SKCanvas(bitmap))
        using (var paint = new SkiaSharp.SKPaint
               {
                   Shader = SkiaSharp.SKShader.CreateLinearGradient(
                       new SkiaSharp.SKPoint(0, 0),
                       new SkiaSharp.SKPoint(96, 32),
                       new[]
                       {
                           new SkiaSharp.SKColor(0xDB, 0xEA, 0xFE),
                           new SkiaSharp.SKColor(0xBF, 0xD3, 0xFE)
                       },
                       null,
                       SkiaSharp.SKShaderTileMode.Clamp)
               })
        {
            canvas.DrawRect(new SkiaSharp.SKRect(0, 0, 96, 32), paint);
        }

        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    public static View PathBreadcrumbBar()
    {
        var full = new List<PathBreadcrumbItem>
        {
            new() { Id = "docs", Title = "Documents" },
            new() { Id = "proj", Title = "Projects", ParentId = "docs" },
            new() { Id = "fly", Title = "FlyScreen", ParentId = "proj" },
            new() { Id = "src", Title = "src", ParentId = "fly" }
        };
        var path = full.ToList();
        var bar = new Fui.PathBreadcrumbBar
        {
            WidthRequest = 480,
            IsValidationEnabled = false,
            ValidationKind = InputValidationKind.Regex,
            ValidationPattern = @"^[\w/\\.-]+$"
        };
        var log = DemoUi.Hint("", 12);

        void Apply()
        {
            bar.SetItems(path.ToList());
            bar.SetNavState(canBack: true, canForward: false, canUp: path.Count > 0);
        }

        bar.SiblingProvider = parentId =>
        {
            // Demo：同级示意项
            return parentId switch
            {
                "docs" => new[]
                {
                    new PathBreadcrumbItem { Id = "proj", Title = "Projects", ParentId = "docs" },
                    new PathBreadcrumbItem { Id = "pics", Title = "Pictures", ParentId = "docs" }
                },
                "proj" => new[]
                {
                    new PathBreadcrumbItem { Id = "fly", Title = "FlyScreen", ParentId = "proj" },
                    new PathBreadcrumbItem { Id = "other", Title = "Other", ParentId = "proj" }
                },
                _ => Array.Empty<PathBreadcrumbItem>()
            };
        };
        bar.SetNavTips("后退", "前进", "上一级", "刷新");
        bar.SegmentClicked += (_, e) =>
        {
            log.Text = $"段: {e.Item.Title} ({e.Item.Id})";
            var index = path.FindIndex(x => x.Id == e.Item.Id && x.Title == e.Item.Title);
            if (index >= 0)
            {
                path.RemoveRange(index + 1, path.Count - index - 1);
                if (!ReferenceEquals(path[index], e.Item) && path[index].Id != e.Item.Id)
                    path[index] = e.Item;
            }
            else if (e.Item.Id is null)
            {
                path.Clear();
            }
            else
            {
                // 从 › 菜单跳到同级
                var parentIndex = path.FindIndex(x => x.Id == e.Item.ParentId);
                if (parentIndex >= 0)
                {
                    path.RemoveRange(parentIndex + 1, path.Count - parentIndex - 1);
                    path.Add(e.Item);
                }
            }
            Apply();
        };
        bar.UpClicked += (_, _) =>
        {
            if (path.Count == 0) return;
            path.RemoveAt(path.Count - 1);
            log.Text = "上一级";
            Apply();
        };
        bar.BackClicked += (_, _) => log.Text = "后退";
        bar.RefreshClicked += (_, _) => log.Text = "刷新";
        bar.PathCommitted += (_, e) =>
        {
            path = PathBreadcrumbPath.Parse(e.Path).ToList();
            log.Text = $"跳转到: {e.Path}";
            bar.SetNavState(canBack: path.Count > 0, canForward: false, canUp: path.Count > 0);
        };
        Apply();

        var reset = new Fui.Button { Text = "重置路径", Appearance = ControlAppearance.Secondary, Margin = new Thickness(0, 12, 0, 0), HorizontalOptions = LayoutOptions.Start };
        reset.Clicked += (_, _) =>
        {
            path = full.ToList();
            Apply();
            log.Text = "";
        };

        return DemoUi.Build(
            DemoUi.Stack(bar, log),
            bar,
            DemoUi.ValidationDefs,
            DemoUi.Stack(
                DemoUi.Hint("点空白进入编辑；可粘贴路径后回车跳转到对应分段。"),
                DemoUi.ValidationFooter(bar),
                reset),
            () => $$"""
                  <ui:PathBreadcrumbBar WidthRequest="480"
                                         {{DemoUi.ValidationAttrs(bar.IsValidationEnabled, bar.ValidationKind, bar.ValidationFormat, bar.ValidationPattern, bar.ValidationMessageTemplate, bar.AllowEmpty)}}/>
                  <!-- SetItems / SiblingProvider / PathCommitted -->
                  """,
            () => $$"""
                  var bar = new PathBreadcrumbBar
                  {
                      {{DemoUi.ValidationCs(bar.IsValidationEnabled, bar.ValidationKind, bar.ValidationFormat, bar.ValidationPattern, bar.ValidationMessageTemplate, bar.AllowEmpty, indent: 6)}}
                  };
                  bar.SetItems(items);
                  bar.PathCommitted += (_, e) => Open(e.Path);
                  var group = new InputValidationGroup();
                  group.Add(bar);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static View TabView()
    {
        var tabs = new Fui.TabView { WidthRequest = 520, HeightRequest = 280 };
        var log = DemoUi.Hint("", 8);
        Fui.TabViewItem Tab(string header, string body, bool closable = true) =>
            new() { Header = header, Content = DemoUi.Body(body, 12), IsClosable = closable };

        tabs.TabClosing += (_, e) => log.Text = $"TabClosing: {e.TabItem.Header}";
        tabs.Tabs.Add(Tab("概况", "第一个页签内容。"));
        tabs.Tabs.Add(Tab("详情", "第二个页签内容。"));
        tabs.Tabs.Add(Tab("固定", "不可关闭的页签。", closable: false));
        var counter = tabs.Tabs.Count;
        tabs.TabAdding += (_, e) =>
            e.TabItem = Tab($"新建 {++counter}", "通过 + 新增的页签。");

        return DemoUi.Build(
            DemoUi.Stack(tabs, log),
            tabs,
            [
                ("CanAddTabs", "页签"),
                ("CanReorderTabs", "页签"),
                ("CloseButtonOverlayMode", "页签"),
                ("CloseButtonPosition", "页签"),
                ("ActiveIndicatorPlacement", "页签")
            ],
            DemoUi.Hint("向日葵式 Tab；激活指示条可选顶/底；关闭钮 OverlayMode / Position 可调。"),
            () => $"""
                   <ui:TabView CanAddTabs="{tabs.CanAddTabs}"
                               CloseButtonOverlayMode="{tabs.CloseButtonOverlayMode}"
                               CloseButtonPosition="{tabs.CloseButtonPosition}"
                               ActiveIndicatorPlacement="{tabs.ActiveIndicatorPlacement}">
                     <ui:TabViewItem Header="概况">...</ui:TabViewItem>
                     <ui:TabViewItem Header="固定" IsClosable="False">...</ui:TabViewItem>
                   </ui:TabView>
                   """,
            () => """
                  var tabs = new TabView {
                    CanAddTabs = true,
                    ActiveIndicatorPlacement = TabViewActiveIndicatorPlacement.Top,
                    CloseButtonPosition = TabViewCloseButtonPosition.Right,
                    CloseButtonOverlayMode = TabViewCloseButtonOverlayMode.OnPointerOver
                  };
                  """);
    }

    public static View BubbleMenu()
    {
        var stage = new Grid
        {
            WidthRequest = 380,
            // 高度跟随卡片：固定 380 在缩放 125%+ 的屏幕上会超出预览卡，贴角时被卡片裁掉半个圆。
            VerticalOptions = LayoutOptions.Fill,
            // 固定宽度，不被外层横向拉伸。
            HorizontalOptions = LayoutOptions.Start,
            Padding = 0,
            // 不能裁切：程序内 / 屏幕内拖拽时主气泡要能拖出这块舞台。
            IsClippedToBounds = false,
            BackgroundColor = ThemeColors.Get("CardBackground", Colors.Transparent)
        };

        var menu = new Fui.BubbleMenu
        {
            MainIcon = Symbol.Menu,
            MenuStyle = BubbleMenuStyle.RingSegment,
            PositionMode = BubbleMenuPositionMode.DragInControl,
            // 手机 / 触屏设备默认不挂常驻气泡：长按舞台就地弹出菜单。
            ShowMainButton = DeviceInfo.Idiom != DeviceIdiom.Phone,
            LongPressDuration = 500
        };
        stage.Add(menu, 0, 0);

        var status = DemoUi.Hint("", 8);

        void Refresh() => status.Text = menu.IsExpanded
            ? $"已展开 · {menu.Items.Count} 项 · {menu.EffectiveDock}"
            : $"已收起 · {menu.EffectiveDock}";

        var icons = new[]
        {
            Symbol.Add, Symbol.Edit, Symbol.Delete, Symbol.Save, Symbol.Refresh, Symbol.Settings,
            Symbol.Play, Symbol.Stop, Symbol.Search, Symbol.Bolt, Symbol.Paste, Symbol.Build,
            Symbol.Placeholder, Symbol.More, Symbol.Close
        };

        void SyncItems(int count)
        {
            count = Math.Clamp(count, 1, 30);
            while (menu.Items.Count > count)
                menu.Items.RemoveAt(menu.Items.Count - 1);
            while (menu.Items.Count < count)
            {
                var index = menu.Items.Count;
                menu.Items.Add(new Fui.BubbleMenuItem
                {
                    Icon = icons[index % icons.Length],
                    ToolTip = $"操作 {index + 1}"
                });
            }

            Refresh();
        }

        menu.ItemInvoked += (_, item) => status.Text = $"点击：{item.ToolTip}";
        menu.DockChanged += (_, dock) => status.Text = dock == BubbleMenuDock.None
            ? "已居中"
            : $"已吸附：{dock} · 展开范围 {BubbleMenuLayout.ArcSpan(dock)}°";
        menu.ExpandedChanged += (_, _) => Refresh();

        SyncItems(8);
        menu.IsExpanded = true;

        Fui.Button CountButton(string text, int count)
        {
            var button = new Fui.Button
            {
                Text = text,
                Appearance = ControlAppearance.Secondary,
                Padding = new Thickness(8, 5),
                Margin = new Thickness(0, 0, 0, 6)
            };
            button.Clicked += (_, _) => SyncItems(count);
            return button;
        }

        Fui.Button PlaceButton(string text, BubbleMenuDock target)
        {
            var button = new Fui.Button
            {
                Text = text,
                Appearance = ControlAppearance.Secondary,
                Padding = new Thickness(8, 5),
                Margin = new Thickness(0, 0, 0, 6)
            };
            button.Clicked += (_, _) => menu.DockTo(target);
            return button;
        }

        Fui.Button SpillButton()
        {
            var button = new Fui.Button
            {
                Text = "更多溢出面板",
                Appearance = ControlAppearance.Secondary,
                Padding = new Thickness(8, 5),
                Margin = new Thickness(0, 0, 0, 6)
            };
            button.Clicked += (_, _) => menu.IsSpillOpen = !menu.IsSpillOpen;
            return button;
        }

        Fui.Button ModeButton(string text, BubbleMenuPositionMode mode)
        {
            var button = new Fui.Button
            {
                Text = text,
                Appearance = ControlAppearance.Secondary,
                Padding = new Thickness(8, 5),
                Margin = new Thickness(0, 0, 0, 6)
            };
            button.Clicked += (_, _) =>
            {
                menu.PositionMode = mode;
                status.Text = $"拖拽模式：{mode}";
            };
            return button;
        }

        Fui.Button MainButton(string text, bool show)
        {
            var button = new Fui.Button
            {
                Text = text,
                Appearance = ControlAppearance.Secondary,
                Padding = new Thickness(8, 5),
                Margin = new Thickness(0, 0, 0, 6)
            };
            button.Clicked += (_, _) =>
            {
                menu.ShowMainButton = show;
                status.Text = show
                    ? "主气泡：显示（点主气泡 / 拖拽）"
                    : $"主气泡：隐藏 · 长按舞台 {(int)menu.LongPressDuration}ms 弹出";
            };
            return button;
        }

        var sidePanel = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                DemoUi.Label("项数", 2),
                DemoUi.Row(4, CountButton("1 项", 1), CountButton("6 项", 6), CountButton("12 项", 12)),
                DemoUi.Row(4, CountButton("30 项", 30), SpillButton()),
                DemoUi.Label("拖拽模式", 2),
                DemoUi.Row(4, ModeButton("固定", BubbleMenuPositionMode.Fixed), ModeButton("控件内", BubbleMenuPositionMode.DragInControl)),
                DemoUi.Row(4, ModeButton("程序内", BubbleMenuPositionMode.DragInApp), ModeButton("屏幕内", BubbleMenuPositionMode.DragOnScreen)),
                DemoUi.Label("主气泡", 2),
                DemoUi.Row(4, MainButton("显示主气泡", true), MainButton("隐藏主气泡", false)),
                DemoUi.Label("贴边", 2),
                DemoUi.Row(4, PlaceButton("居中", BubbleMenuDock.None), PlaceButton("贴右", BubbleMenuDock.Right), PlaceButton("贴下", BubbleMenuDock.Bottom)),
                DemoUi.Row(4, PlaceButton("左上角", BubbleMenuDock.TopLeft), PlaceButton("右上角", BubbleMenuDock.TopRight)),
                DemoUi.Row(4, PlaceButton("左下角", BubbleMenuDock.BottomLeft), PlaceButton("右下角", BubbleMenuDock.BottomRight))
            }
        };

        var dock = new Grid
        {
            ColumnSpacing = 12,
            // 底部留白：贴下 / 贴角时主气泡压在卡片边缘上会被外层裁掉半圈。
            Margin = new Thickness(0, 0, 0, 12),
            ColumnDefinitions = { new ColumnDefinition(380), new ColumnDefinition(GridLength.Auto) }
        };
        dock.Add(stage, 0, 0);
        dock.Add(sidePanel, 1, 0);

        return DemoUi.Build(
            new VerticalStackLayout { Spacing = 8, Children = { dock, status } },
            menu,
            [
                ("MenuStyle", "外观"),
                ("MainIcon", "外观"),
                ("ItemDiameter", "尺寸"),
                ("MainDiameter", "尺寸"),
                ("RingRadius", "尺寸"),
                ("SegmentGapDegrees", "尺寸"),
                ("PositionMode", "位置"),
                ("Dock", "位置"),
                ("IsExpanded", "状态"),
                ("IsSpillOpen", "状态")
            ],
            null,
            () => $$"""
                    <ui:BubbleMenu MainIcon="Menu" MenuStyle="{{menu.MenuStyle}}"
                                   PositionMode="{{menu.PositionMode}}" Dock="{{menu.Dock}}"
                                   IsExpanded="{{menu.IsExpanded}}">
                      <ui:BubbleMenuItem Icon="Add" ToolTip="新建"/>
                      <ui:BubbleMenuItem Icon="Edit" ToolTip="编辑"/>
                    </ui:BubbleMenu>
                    """,
            () => """
                  var menu = new BubbleMenu { MainIcon = Symbol.Menu };
                  menu.Items.Add(new BubbleMenuItem { Icon = Symbol.Add, ToolTip = "新建" });
                  menu.ItemInvoked += (_, item) => Handle(item);
                  """,
            scrollPreview: false);
    }
}

