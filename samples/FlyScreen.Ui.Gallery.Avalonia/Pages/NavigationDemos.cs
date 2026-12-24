using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Validation;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Avalonia.Controls;

namespace FlyScreen.Ui.Gallery.Avalonia.Pages;

/// <summary>「导航」分类：NavigationView / BreadcrumbBar / CapsuleBreadcrumbBar / PathBreadcrumbBar / TabView。</summary>
internal static class NavigationDemos
{
    public static Control NavigationView()
    {
        var nav = DemoUi.WithBaseTheme(new Fui.NavigationView
        {
            PaneTitle = "Demo",
            Content = DemoUi.Body("Select an item"),
            Margin = new Thickness(16)
        }, typeof(ContentControl));

        var menu = new StackPanel { Spacing = 2, Margin = new Thickness(4, 0) };
        var paneTitle = new Fui.TextBlock
        {
            Text = nav.PaneTitle,
            FontTypography = FontTypography.BodyStrong,
            VerticalAlignment = VerticalAlignment.Center
        };

        Fui.NavigationViewItem Item(string name, Symbol icon)
        {
            var label = new Fui.TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center };
            var item = new Fui.NavigationViewItem
            {
                Content = DemoUi.Row(12, DemoUi.Icon(icon), label),
                Appearance = ControlAppearance.Transparent,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 8),
                Tag = label
            };
            item.Click += (_, _) =>
            {
                if (ReferenceEquals(nav.SelectedItem, item)) return;
                foreach (var other in nav.MenuItems.OfType<Fui.NavigationViewItem>())
                {
                    other.IsSelected = ReferenceEquals(other, item);
                    other.Appearance = other.IsSelected ? ControlAppearance.Secondary : ControlAppearance.Transparent;
                }
                nav.SelectedItem = item;
                nav.NavigateContent(DemoUi.Body($"Selected: {name}"));
            };
            nav.MenuItems.Add(item);
            menu.Children.Add(item);
            return item;
        }

        Item("Home", Symbol.Home);
        Item("Settings", Symbol.Settings);

        var back = new Fui.Button
        {
            Icon = DemoUi.Icon(Symbol.ChevronLeft),
            Appearance = ControlAppearance.Transparent,
            Padding = new Thickness(8, 6),
            IsVisible = false
        };
        back.Click += (_, _) => nav.GoBack();
        var toggle = new Fui.Button
        {
            Icon = DemoUi.Icon(Symbol.Menu),
            Appearance = ControlAppearance.Transparent,
            Padding = new Thickness(8, 6)
        };
        toggle.Click += (_, _) => nav.IsPaneOpen = !nav.IsPaneOpen;

        var split = new SplitView
        {
            IsPaneOpen = nav.IsPaneOpen,
            DisplayMode = SplitViewDisplayMode.CompactInline,
            OpenPaneLength = 200,
            CompactPaneLength = 48,
            Content = nav
        };
        var paneHeader = DemoUi.Row(4, back, toggle, paneTitle);
        paneHeader.Margin = new Thickness(4);
        DockPanel.SetDock(paneHeader, Dock.Top);
        split.Pane = new DockPanel { Children = { paneHeader, menu } };
        split.Bind(SplitView.PaneBackgroundProperty, split.GetResourceObservable("LayerBrush"));

        void SyncPane()
        {
            split.DisplayMode = nav.PaneDisplayMode switch
            {
                Fui.NavigationViewPaneDisplayMode.LeftMinimal => SplitViewDisplayMode.Overlay,
                Fui.NavigationViewPaneDisplayMode.LeftCompact => SplitViewDisplayMode.CompactOverlay,
                _ => SplitViewDisplayMode.CompactInline
            };
            split.IsPaneOpen = nav.IsPaneOpen;
            foreach (var item in nav.MenuItems.OfType<Fui.NavigationViewItem>())
                if (item.Tag is Control label) label.IsVisible = split.IsPaneOpen;
            paneTitle.IsVisible = split.IsPaneOpen;
        }

        nav.PropertyChanged += (_, e) =>
        {
            if (e.Property == Fui.NavigationView.CanGoBackProperty) back.IsVisible = nav.CanGoBack;
            else if (e.Property == Fui.NavigationView.IsPaneOpenProperty || e.Property == Fui.NavigationView.PaneDisplayModeProperty) SyncPane();
            else if (e.Property == Fui.NavigationView.PaneTitleProperty) paneTitle.Text = nav.PaneTitle;
        };
        split.PaneClosed += (_, _) => nav.IsPaneOpen = false;
        SyncPane();

        var host = DemoUi.Surface(split, 8);
        host.Width = 560;
        host.Height = 360;
        host.ClipToBounds = true;

        return DemoUi.Build(
            host,
            nav,
            [
                ("IsPaneOpen", "导航"),
                ("PaneDisplayMode", "导航"),
                ("PaneTitle", "导航")
            ],
            DemoUi.Hint("切换菜单项会通过 NavigateContent 入栈；CanGoBack 时显示返回。", 8),
            () => $$"""
                    <ui:NavigationView PaneTitle="{{nav.PaneTitle}}" PaneDisplayMode="{{nav.PaneDisplayMode}}" IsPaneOpen="{{nav.IsPaneOpen}}">
                      <ui:NavigationView.MenuItems>
                        <ui:NavigationViewItem Content="Home" Icon="{ui:SymbolIcon Symbol=Home}"/>
                        <ui:NavigationViewItem Content="Settings" Icon="{ui:SymbolIcon Symbol=Settings}"/>
                      </ui:NavigationView.MenuItems>
                    </ui:NavigationView>
                    """,
            () => """
                  var nav = new NavigationView { PaneTitle = "Demo" };
                  nav.NavigateContent(page);
                  if (nav.CanGoBack) nav.GoBack();
                  """);
    }

    public static Control BreadcrumbBar()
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
                    Content = title,
                    Appearance = ControlAppearance.Transparent,
                    Padding = new Thickness(6, 2),
                    FontSize = 18
                });
        }

        bar.ItemClicked += (_, e) =>
        {
            log.Text = $"Clicked[{e.Index}]: {e.Item.Content}";
            while (bar.Items.Count > e.Index + 1)
                bar.Items.RemoveAt(bar.Items.Count - 1);
        };
        Reset();

        var reset = new Fui.Button { Content = "重置路径", Appearance = ControlAppearance.Secondary, Margin = new Thickness(0, 12, 0, 0) };
        reset.Click += (_, _) =>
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
                    <ui:BreadcrumbBarItem Content="Home"/>
                    <ui:BreadcrumbBarItem Content="Library"/>
                    <ui:BreadcrumbBarItem Content="Button"/>
                  </ui:BreadcrumbBar>
                  """,
            () => """
                  var bar = new BreadcrumbBar();
                  bar.Items.Add(new BreadcrumbBarItem { Content = "Home" });
                  bar.ItemClicked += (_, e) => Navigate(e.Index);
                  """);
    }

    public static Control CapsuleBreadcrumbBar()
    {
        var bar = new Fui.CapsuleBreadcrumbBar { HorizontalAlignment = HorizontalAlignment.Left };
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

        var reset = new Fui.Button { Content = "重置", Appearance = ControlAppearance.Secondary, Margin = new Thickness(0, 12, 0, 0) };
        reset.Click += (_, _) =>
        {
            Reset();
            log.Text = "";
        };

        // —— 外观工具条：分隔符 / 外形 / 间距 / 宽度 / 内边距 / 背景图 ——
        Fui.Button Tool(string text, Action act)
        {
            var btn = new Fui.Button
            {
                Content = text,
                Appearance = ControlAppearance.Secondary,
                Margin = new Thickness(0, 0, 6, 0)
            };
            btn.Click += (_, _) => act();
            return btn;
        }

        Fui.Button[] SeparatorButtons()
        {
            var pairs = new (string Label, CapsuleSeparatorStyle Style)[]
            {
                ("无", CapsuleSeparatorStyle.None),
                ("|", CapsuleSeparatorStyle.Bar),
                ("·", CapsuleSeparatorStyle.Dot),
                ("<", CapsuleSeparatorStyle.Left),
                (">", CapsuleSeparatorStyle.Right),
                ("自定义 →", CapsuleSeparatorStyle.Custom)
            };
            var buttons = new Fui.Button[pairs.Length];
            for (var i = 0; i < pairs.Length; i++)
            {
                var target = pairs[i].Style;
                buttons[i] = Tool(pairs[i].Label, () =>
                {
                    bar.Separator = target;
                    if (target == CapsuleSeparatorStyle.Custom)
                        bar.SeparatorText = "→";
                    log.Text = $"分隔符：{target}";
                });
            }
            return buttons;
        }

        var toolRows = new StackPanel { Spacing = 6, Margin = new Thickness(0, 12, 0, 0) };
        toolRows.Children.Add(DemoUi.Row(6, SeparatorButtons()));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("胶囊", () => { bar.ChipShape = CapsuleChipShape.Capsule; log.Text = "外形：胶囊"; }),
            Tool("平行四边形", () =>
            {
                bar.ChipShape = CapsuleChipShape.Parallelogram;
                log.Text = $"外形：平行四边形（斜量 {bar.ChipSkew}）";
            })));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("间距 0", () => { bar.SeparatorSpacing = 0; bar.ItemSpacing = 0; log.Text = "间距：0"; }),
            Tool("间距 8", () => { bar.SeparatorSpacing = 8; bar.ItemSpacing = 8; log.Text = "间距：8"; }),
            Tool("间距 16", () => { bar.SeparatorSpacing = 16; bar.ItemSpacing = 16; log.Text = "间距：16"; })));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("自适应宽度", () => { bar.ChipWidth = 0; log.Text = "宽度：自适应"; }),
            Tool("宽 96", () => { bar.ChipWidth = 96; log.Text = "宽度：96"; }),
            Tool("宽 140", () => { bar.ChipWidth = 140; log.Text = "宽度：140"; })));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("内边距 12,5", () => { bar.ChipPadding = new Thickness(12, 5, 12, 5); log.Text = "内边距：12,5"; }),
            Tool("内边距 20,5", () => { bar.ChipPadding = new Thickness(20, 5, 20, 5); log.Text = "内边距：20,5"; }),
            Tool("背景图 开/关", () =>
            {
                bar.ChipBackgroundImage = bar.ChipBackgroundImage is null ? CreateChipBackdrop() : null;
                log.Text = bar.ChipBackgroundImage is null ? "背景图：关" : "背景图：开";
            })));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("标识线 开", () => { bar.ShowActiveIndicator = true; log.Text = "激活标识线：开"; }),
            Tool("标识线 关", () => { bar.ShowActiveIndicator = false; log.Text = "激活标识线：关"; })));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("首项 圆角", () => { bar.FirstEdgeStyle = CapsuleEdgeStyle.Round; log.Text = "首项：圆角"; }),
            Tool("首项 直角", () => { bar.FirstEdgeStyle = CapsuleEdgeStyle.Flat; log.Text = "首项：直角"; }),
            Tool("首项 斜切", () => { bar.FirstEdgeStyle = CapsuleEdgeStyle.Skew; log.Text = "首项：斜切"; })));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("末项 圆角", () => { bar.LastEdgeStyle = CapsuleEdgeStyle.Round; log.Text = "末项：圆角"; }),
            Tool("末项 直角", () => { bar.LastEdgeStyle = CapsuleEdgeStyle.Flat; log.Text = "末项：直角"; }),
            Tool("末项 斜切", () => { bar.LastEdgeStyle = CapsuleEdgeStyle.Skew; log.Text = "末项：斜切"; })));
        toolRows.Children.Add(DemoUi.Row(6,
            Tool("贴合分段", () =>
            {
                bar.Separator = CapsuleSeparatorStyle.None;
                bar.ItemSpacing = 0;
                bar.ChipShape = CapsuleChipShape.Parallelogram;
                bar.ShowActiveIndicator = true;
                log.Text = "贴合分段：无分隔符 + 间距 0 + 标识线";
            })));

        return DemoUi.Build(
            new StackPanel { Spacing = 0, Children = { bar, toolRows, log } },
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

    /// <summary>演示用胶囊背景图（纯代码渐变，避免依赖图片资源）。</summary>
    private static global::Avalonia.Media.IImage CreateChipBackdrop()
    {
        var brush = new global::Avalonia.Media.LinearGradientBrush
        {
            StartPoint = new global::Avalonia.RelativePoint(0, 0, global::Avalonia.RelativeUnit.Relative),
            EndPoint = new global::Avalonia.RelativePoint(1, 1, global::Avalonia.RelativeUnit.Relative),
            GradientStops =
            {
                new global::Avalonia.Media.GradientStop(global::Avalonia.Media.Color.Parse("#DBEAFE"), 0),
                new global::Avalonia.Media.GradientStop(global::Avalonia.Media.Color.Parse("#BFD3FE"), 1)
            }
        };
        var group = new global::Avalonia.Media.DrawingGroup();
        group.Children.Add(new global::Avalonia.Media.GeometryDrawing
        {
            Brush = brush,
            Geometry = new global::Avalonia.Media.RectangleGeometry(new global::Avalonia.Rect(0, 0, 96, 32))
        });
        return new global::Avalonia.Media.DrawingImage(group);
    }

    public static Control PathBreadcrumbBar()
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
            Width = 480,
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

        bar.SiblingProvider = parentId => parentId switch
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
        bar.SetNavTips("后退", "前进", "上一级", "刷新");
        bar.SegmentClicked += (_, e) =>
        {
            log.Text = $"段: {e.Item.Title} ({e.Item.Id})";
            var index = path.FindIndex(x => x.Id == e.Item.Id && x.Title == e.Item.Title);
            if (index >= 0)
                path.RemoveRange(index + 1, path.Count - index - 1);
            else if (e.Item.Id is null)
                path.Clear();
            else
            {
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
        bar.PathCommitted += (_, e) => log.Text = $"提交路径: {e.Path}";
        Apply();

        var reset = new Fui.Button { Content = "重置路径", Appearance = ControlAppearance.Secondary, Margin = new Thickness(0, 12, 0, 0) };
        reset.Click += (_, _) =>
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
                DemoUi.Hint("透明导航 + 单层地址栏；› 同级菜单；空白处编辑（无嵌套输入框描边）"),
                DemoUi.ValidationFooter(bar),
                reset),
            () => $$"""
                  <ui:PathBreadcrumbBar Width="480"
                                         {{DemoUi.ValidationAttrs(bar.IsValidationEnabled, bar.ValidationKind, bar.ValidationFormat, bar.ValidationPattern, bar.ValidationMessageTemplate, bar.AllowEmpty)}}/>
                  <!-- SetItems / SiblingProvider / SetNavState -->
                  """,
            () => $$"""
                  var bar = new PathBreadcrumbBar
                  {
                      {{DemoUi.ValidationCs(bar.IsValidationEnabled, bar.ValidationKind, bar.ValidationFormat, bar.ValidationPattern, bar.ValidationMessageTemplate, bar.AllowEmpty, indent: 6)}}
                  };
                  bar.SetItems(items);
                  bar.SetNavState(canBack: true, canForward: false, canUp: true);
                  bar.PathCommitted += (_, e) => Open(e.Path);
                  var group = new InputValidationGroup();
                  group.Add(bar);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static Control TabView()
    {
        var tabs = new Fui.TabView { Width = 520, Height = 280 };
        var log = DemoUi.Hint("", 8);
        var counter = 0;

        Fui.TabViewItem CreateTab(string header, string body, bool closable = true) =>
            new() { Header = header, Content = DemoUi.Body(body, 12), IsClosable = closable };

        tabs.TabAdding += (_, e) => e.TabItem = CreateTab($"新建 {++counter}", "通过 + 新增的页签。");
        tabs.TabClosing += (_, e) => log.Text = $"TabClosing: {e.TabItem.Header}";
        tabs.Tabs.Add(CreateTab("概况", "第一个页签内容。"));
        tabs.Tabs.Add(CreateTab("详情", "第二个页签内容。"));
        tabs.Tabs.Add(CreateTab("固定", "不可关闭的页签。", closable: false));
        tabs.SelectedItem = tabs.Tabs.FirstOrDefault();
        counter = tabs.Tabs.Count;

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
}
