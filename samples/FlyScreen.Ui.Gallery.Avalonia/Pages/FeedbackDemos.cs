using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using FlyScreen.Ui.Notification;
using Fui = FlyScreen.Ui.Avalonia.Controls;

namespace FlyScreen.Ui.Gallery.Avalonia.Pages;

/// <summary>「反馈」分类：InfoBar / Snackbar / Progress / 对话框 / Badge / Flyout / Rating。</summary>
internal static class FeedbackDemos
{
    public static Control InfoBar()
    {
        var bar = new Fui.InfoBar
        {
            Width = 480,
            Title = "Update available",
            Message = "A new version of FlyScreen.Ui is ready.",
            Severity = Fui.InfoBarSeverity.Informational,
            IsOpen = true
        };
        return DemoUi.Build(
            bar,
            bar,
            [("Severity", "外观"), ("IsOpen", "状态"), ("IsClosable", "状态"), ("Title", "内容"), ("Message", "内容")],
            null,
            () => $"""<ui:InfoBar Title="{bar.Title}" Message="{bar.Message}" Severity="{bar.Severity}" IsOpen="{bar.IsOpen}" />""",
            () => """var bar = new InfoBar { Title = "Update available", Message = "..." };""");
    }

    public static Control Growl()
    {
        var options = new GrowlDemoOptions();
        var preview = new StackPanel { Spacing = 8, Width = 420 };
        preview.Children.Add(DemoUi.Label("窗口内"));
        preview.Children.Add(GrowlButtonRow(
            ("Info", () => Fui.Growl.Info("这是一条消息")),
            ("Success", () => Fui.Growl.Success("操作成功")),
            ("Warning", () => Fui.Growl.Warning("警告消息")),
            ("Error", () => Fui.Growl.Error("发生错误")),
            ("Ask", () => Fui.Growl.Ask("确认？", _ => true)),
            ("Fatal", () => Fui.Growl.Fatal("致命错误")),
            ("Clear", () => Fui.Growl.Clear())));
        preview.Children.Add(DemoUi.Label("Desktop / Global", 12));
        preview.Children.Add(GrowlButtonRow(
            ("Info", () => Fui.Growl.InfoGlobal("全局消息")),
            ("Success", () => Fui.Growl.SuccessGlobal("全局成功")),
            ("Warning", () => Fui.Growl.WarningGlobal("全局警告")),
            ("Error", () => Fui.Growl.ErrorGlobal("全局错误")),
            ("Ask", () => Fui.Growl.AskGlobal("确认？", _ => true)),
            ("Fatal", () => Fui.Growl.FatalGlobal("全局致命")),
            ("Clear", () => Fui.Growl.ClearGlobal())));

        return DemoUi.Build(
            preview,
            options,
            [("TransitionMode", "动画"), ("WaitTime", "行为"), ("ShowDateTime", "外观")],
            DemoUi.Hint("消息通知对标 HandyControl Growl。"),
            () => """
                  Growl.Info("消息");
                  Growl.InfoGlobal("桌面全局");
                  """,
            () => """
                  Growl.SetTransitionMode(window, GrowlTransitionMode.Right2LeftWithFade);
                  Growl.Success("操作成功");
                  """);
    }

    private static Control GrowlButtonRow(params (string Text, Action Action)[] items)
    {
        var row = new WrapPanel();
        foreach (var (text, action) in items)
        {
            var btn = new Fui.Button { Content = text, Margin = new Thickness(0, 0, 6, 6) };
            btn.Click += (_, _) => action();
            row.Children.Add(btn);
        }
        return row;
    }

    private sealed class GrowlDemoOptions : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private GrowlTransitionMode _transitionMode = GrowlTransitionMode.Right2LeftWithFade;
        public GrowlTransitionMode TransitionMode
        {
            get => _transitionMode;
            set { _transitionMode = value; PropertyChanged?.Invoke(this, new(nameof(TransitionMode))); }
        }
        public int WaitTime { get; set; } = 6;
        public bool ShowDateTime { get; set; } = true;
    }

    public static Control Snackbar()
    {
        var presenter = new Fui.SnackbarPresenter { Height = 80, MinWidth = 320 };
        var snackOptions = new SnackbarDemoOptions();
        var button = new Fui.Button { Content = "Show Snackbar", Appearance = ControlAppearance.Primary };
        button.Click += async (_, _) =>
        {
            var snackbar = new Fui.Snackbar(presenter)
            {
                Title = "Saved",
                Content = "Settings written.",
                Appearance = snackOptions.Appearance,
                Timeout = TimeSpan.FromSeconds(2)
            };
            await snackbar.ShowAsync();
        };
        return DemoUi.Build(
            DemoUi.Stack(button, presenter),
            snackOptions,
            [("Appearance", "外观")],
            DemoUi.Hint("Click to show temporary snackbar"),
            () => """
                  <ui:SnackbarPresenter x:Name="RootSnackbar"/>
                  <!-- code: await new Snackbar(RootSnackbar){ Title="Saved" }.ShowAsync(); -->
                  """,
            () => """
                  var snackbar = new Snackbar(presenter) { Title = "Saved", Content = "Settings written." };
                  await snackbar.ShowAsync();
                  """);
    }

    public static Control ProgressBar()
    {
        var bar = new Fui.ProgressBar { Width = 280, Minimum = 0, Maximum = 100, Value = 65, IsIndeterminate = false };
        return DemoUi.Build(
            bar,
            bar,
            [("IsIndeterminate", "状态"), ("Value", "数值"), ("Minimum", "数值"), ("Maximum", "数值")],
            null,
            () => $"""<ui:ProgressBar Value="{bar.Value}" Minimum="0" Maximum="100" Width="280" IsIndeterminate="{bar.IsIndeterminate}"/>""",
            () => """var bar = new ProgressBar { Value = 65, IsIndeterminate = false };""");
    }

    public static Control ProgressRing()
    {
        var ring = new Fui.ProgressRing { Width = 48, Height = 48, IsIndeterminate = false, Progress = 65 };
        return DemoUi.Build(
            ring,
            ring,
            [("IsIndeterminate", "状态"), ("Progress", "数值")],
            DemoUi.Hint("默认 Progress=65 确定弧；勾选 IsIndeterminate 看不确定动画", 8),
            () => $"""<ui:ProgressRing IsIndeterminate="{ring.IsIndeterminate}" Progress="{ring.Progress}" Width="48" Height="48"/>""",
            () => """var ring = new ProgressRing { IsIndeterminate = false, Progress = 65 };""");
    }

    public static Control PlaybackSlider()
    {
        var seek = new Fui.PlaybackSlider { Kind = Fui.PlaybackSliderKind.Seek, Width = 320, Value = 350 };
        var volume = new Fui.PlaybackSlider
        {
            Kind = Fui.PlaybackSliderKind.Volume,
            Value = 70,
            Margin = new Thickness(24, 0, 0, 0)
        };
        var row = DemoUi.Row(0, seek, volume);
        row.VerticalAlignment = VerticalAlignment.Center;
        return DemoUi.Build(
            row,
            DemoUi.Stack(
                DemoUi.Hint("Seek：青绿色已播轨 + 白点阴影；IsMoveToPointEnabled=False。"),
                DemoUi.Hint("Volume：竖向渐变轨。对标 VideoWall Playback*。", 8)),
            () => """
                  <ui:PlaybackSlider Kind="Seek" Maximum="1000" Value="350"/>
                  <ui:PlaybackSlider Kind="Volume" Value="70"/>
                  """,
            () => """var seek = new PlaybackSlider { Kind = PlaybackSliderKind.Seek };""");
    }

    public static Control Carousel()
    {
        var colors = new[] { "#0B3D3A", "#1D4ED8", "#7C3AED" };
        var items = colors.Select(c => new Border
        {
            Background = new SolidColorBrush(Color.Parse(c)),
            Child = new Fui.TextBlock
            {
                Text = "Slide",
                FontTypography = FontTypography.Subtitle,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        }).ToList();

        var carousel = new Fui.Carousel
        {
            Width = 420,
            Height = 200,
            ItemsSource = items,
            AutoPlay = true,
            ShowNavigation = true,
            NavigationMode = CarouselNavigationMode.Hover,
            FallbackContent = new Fui.TextBlock
            {
                Text = "无图片时的 Fallback",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        return DemoUi.Build(
            carousel,
            carousel,
            [("AutoPlay", "行为"), ("ShowNavigation", "行为"), ("NavigationMode", "行为")],
            DemoUi.Hint("对标 Installer 轮播 + VideoWall 箭头/圆点；Hover 显导航。", 8),
            () => """<ui:Carousel AutoPlay="True" ShowNavigation="True" NavigationMode="Hover"/>""",
            () => """var carousel = new Carousel { AutoPlay = true, ShowNavigation = true };""");
    }

    public static Control MarqueeBlock()
    {
        Fui.TextBlock Line(string text) => new() { Text = text, FontTypography = FontTypography.Body };

        var primary = new Fui.MarqueeBlock
        {
            Width = 520,
            Height = 46,
            Speed = 70,
            Gap = 40,
            Content = Line("滚动块 MarqueeBlock · 支持左右方向、边框显隐、背景色与背景图片扩展")
        };

        var reversed = new Fui.MarqueeBlock
        {
            Width = 520,
            Height = 46,
            Direction = MarqueeDirection.LeftToRight,
            Speed = 90,
            Gap = 24,
            ShowBorder = false,
            BackgroundImage = CreateBackdrop(),
            Content = Line("从左到右 · 无边框 · 背景图")
        };

        var log = DemoUi.Hint("内容宽于可视宽度才滚动；满一圈后自动接续。", 8);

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

        var directionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        directionRow.Children.Add(DemoUi.Hint("方向", 0));
        directionRow.Children.Add(Tool("右→左", () =>
        {
            primary.Direction = MarqueeDirection.RightToLeft;
            log.Text = "方向：右→左（内容自右进入、向左移出）";
        }));
        directionRow.Children.Add(Tool("左→右", () =>
        {
            primary.Direction = MarqueeDirection.LeftToRight;
            log.Text = "方向：左→右（内容自左进入、向右移出）";
        }));

        var borderRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        borderRow.Children.Add(DemoUi.Hint("边框", 0));
        borderRow.Children.Add(Tool("显示", () =>
        {
            primary.ShowBorder = true;
            log.Text = "边框：显示";
        }));
        borderRow.Children.Add(Tool("隐藏", () =>
        {
            primary.ShowBorder = false;
            log.Text = "边框：隐藏";
        }));

        var backgroundRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        backgroundRow.Children.Add(DemoUi.Hint("背景", 0));
        backgroundRow.Children.Add(Tool("主题色", () =>
        {
            primary.BackgroundImage = null;
            primary.Background = new SolidColorBrush(Color.Parse("#FFFFFF"));
            log.Text = "背景：纯白";
        }));
        backgroundRow.Children.Add(Tool("纯色", () =>
        {
            primary.BackgroundImage = null;
            primary.Background = new SolidColorBrush(Color.Parse("#EFF6FF"));
            log.Text = "背景：自定义纯色 #EFF6FF";
        }));
        backgroundRow.Children.Add(Tool("背景图", () =>
        {
            primary.BackgroundImage = CreateBackdrop();
            log.Text = "背景：渐变背景图";
        }));

        var speedRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        speedRow.Children.Add(DemoUi.Hint("速度", 0));
        foreach (var speed in new[] { 40d, 70d, 120d })
        {
            var s = speed;
            speedRow.Children.Add(Tool(s.ToString("0"), () =>
            {
                primary.Speed = s;
                log.Text = $"速度：{s} px/s";
            }));
        }

        var tools = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        tools.Children.Add(directionRow);
        tools.Children.Add(borderRow);
        tools.Children.Add(backgroundRow);
        tools.Children.Add(speedRow);

        return DemoUi.Build(
            new StackPanel
            {
                Children = { primary, new Border { Height = 12 }, reversed, tools, log },
                VerticalAlignment = VerticalAlignment.Center
            },
            primary,
            [("Direction", "行为"), ("Speed", "行为"), ("Gap", "行为"), ("ShowBorder", "外观"), ("BackgroundImage", "外观")],
            null,
            () => """
                  <ui:MarqueeBlock Width="520" Height="46" Speed="70" Gap="40"
                                  Direction="RightToLeft" ShowBorder="True">
                    <ui:TextBlock Text="滚动块 …"/>
                  </ui:MarqueeBlock>
                  """,
            () => """
                  var marquee = new MarqueeBlock
                  {
                      Speed = 70, Gap = 40,
                      Direction = MarqueeDirection.RightToLeft,
                      ShowBorder = true,
                      Content = new TextBlock { Text = "滚动块 …" }
                  };
                  """);
    }

    /// <summary>演示用背景图（纯代码渐变，避免依赖图片资源）。</summary>
    private static IImage CreateBackdrop()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#DBEAFE"), 0),
                new GradientStop(Color.Parse("#F5F3FF"), 1)
            }
        };
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing
        {
            Brush = brush,
            Geometry = new RectangleGeometry(new Rect(0, 0, 520, 46))
        });
        return new DrawingImage(group);
    }

    public static Control EmptyState()
    {
        var empty = new Fui.EmptyState
        {
            Title = "暂无内容",
            Description = "添加源或刷新列表后将显示在这里。",
            Icon = DemoUi.Icon(Symbol.List, 36),
            Action = new Fui.Button
            {
                Content = "添加",
                Appearance = ControlAppearance.Primary,
                Height = 34,
                MinWidth = 88
            }
        };
        return DemoUi.Build(
            empty,
            DemoUi.Hint("VideoWall / 列表空态共用。"),
            () => """<ui:EmptyState Title="暂无内容" Description="…"/>""",
            () => """var empty = new EmptyState { Title = "暂无内容" };""");
    }

    public static Control ActionToast()
    {
        var toast = new Fui.ActionToast
        {
            Title = "投影请求",
            Message = "对端请求开启投屏功能。",
            IsOpen = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0)
        };
        return DemoUi.Build(
            toast,
            toast,
            [("IsOpen", "状态"), ("Title", "内容"), ("Message", "内容")],
            DemoUi.Hint("对标投影 FeatureToast：主/次按钮 + 可选超时。", 8),
            () => """<ui:ActionToast Title="投影请求" Message="…" IsOpen="True"/>""",
            () => """var toast = new ActionToast { Title = "投影请求", IsOpen = true };""");
    }

    public static Control MediaTransportChrome()
    {
        var seek = new Fui.PlaybackSlider
        {
            Kind = Fui.PlaybackSliderKind.Seek,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Value = 350
        };
        var chrome = new Fui.MediaTransportChrome
        {
            Width = 420,
            Height = 240,
            Body = new Fui.TextBlock
            {
                Text = "播放区域",
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            TopBar = new Fui.TextBlock { Text = "标题", Foreground = Brushes.White },
            BottomBar = seek
        };
        return DemoUi.Build(
            chrome,
            chrome,
            [("IsChromeVisible", "状态")],
            DemoUi.Hint("顶栏 / 底栏运输条 + 中央内容；对标 VideoWall 播放器壳。", 8),
            () => """<ui:MediaTransportChrome>…</ui:MediaTransportChrome>""",
            () => """var chrome = new MediaTransportChrome { TopBar = title, BottomBar = seek };""");
    }

    public static Control LoadingOverlay()
    {
        var options = new LoadingOverlayDemoOptions();

        var line = new Fui.LoadingLine { Width = 360, HorizontalAlignment = HorizontalAlignment.Center };
        var lineLarge = new Fui.LoadingLine
        {
            Width = 360,
            DotDiameter = 10,
            Margin = new Thickness(0, 30, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6))
        };
        var circle = new Fui.LoadingCircle { HorizontalAlignment = HorizontalAlignment.Center };
        var circleLight = new Fui.LoadingCircle();
        circleLight.Foreground = Brushes.White;
        var circleLightHost = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10),
            Margin = new Thickness(32, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = circleLight
        };
        circleLightHost.Bind(Border.BackgroundProperty, circleLightHost.GetResourceObservable("AccentBrush"));

        var indicators = new StackPanel
        {
            Width = 400,
            Margin = new Thickness(0, 0, 0, 24),
            Children =
            {
                line,
                lineLarge,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 24, 0, 0),
                    Children = { circle, circleLightHost }
                }
            }
        };

        var overlay = new Fui.LoadingOverlay
        {
            Kind = options.Kind,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        options.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LoadingOverlayDemoOptions.Kind))
                overlay.Kind = options.Kind;
            if (e.PropertyName == nameof(LoadingOverlayDemoOptions.ShowScrim))
                overlay.ShowScrim = options.ShowScrim;
        };

        var host = new Grid
        {
            Width = 360,
            Height = 180,
            Background = Brushes.DimGray,
            Children =
            {
                new Fui.TextBlock
                {
                    Text = "内容区域",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = Brushes.White
                },
                overlay
            }
        };
        var toggle = new Fui.Button { Content = "显示 / 隐藏", Appearance = ControlAppearance.Primary, Margin = new Thickness(0, 12, 0, 0) };
        toggle.Click += (_, _) =>
        {
            if (overlay.IsActive)
                overlay.Hide();
            else
                overlay.Show("加载中…");
        };

        var preview = new StackPanel
        {
            Children =
            {
                new Fui.TextBlock
                {
                    Text = "HandyControl 加载条（LoadingLine / LoadingCircle）",
                    Margin = new Thickness(0, 0, 0, 12),
                    Opacity = 0.85
                },
                indicators,
                new Fui.TextBlock
                {
                    Text = "LoadingOverlay 遮罩（Kind 可选上述样式）",
                    Margin = new Thickness(0, 0, 0, 8),
                    Opacity = 0.85
                },
                host,
                toggle
            }
        };

        return DemoUi.Build(
            preview,
            DemoUi.Props(options,
                (nameof(LoadingOverlayDemoOptions.Kind), "外观"),
                (nameof(LoadingOverlayDemoOptions.ShowScrim), "外观")),
            () => $$"""
                  <ui:LoadingLine/>
                  <ui:LoadingLine DotDiameter="10"/>
                  <ui:LoadingCircle/>
                  <ui:LoadingOverlay Kind="{{options.Kind}}" ShowScrim="{{options.ShowScrim}}"/>
                  """,
            () => $$"""
                  var overlay = new LoadingOverlay { Kind = LoadingIndicatorKind.{{options.Kind}} };
                  overlay.Show("加载中…");
                  overlay.Hide();
                  """);
    }

    private sealed class LoadingOverlayDemoOptions : INotifyPropertyChanged
    {
        private FlyScreen.Ui.Loading.LoadingIndicatorKind _kind = FlyScreen.Ui.Loading.LoadingIndicatorKind.Circle;
        private bool _showScrim = true;

        public FlyScreen.Ui.Loading.LoadingIndicatorKind Kind
        {
            get => _kind;
            set { _kind = value; PropertyChanged?.Invoke(this, new(nameof(Kind))); }
        }

        public bool ShowScrim
        {
            get => _showScrim;
            set { _showScrim = value; PropertyChanged?.Invoke(this, new(nameof(ShowScrim))); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public static Control ContentDialog()
    {
        var host = new Fui.ContentDialogHost();
        var result = DemoUi.Hint("", 12);
        result.HorizontalAlignment = HorizontalAlignment.Center;
        var open = new Fui.Button { Content = "Open dialog", Appearance = ControlAppearance.Danger };
        open.Click += async (_, _) =>
        {
            var dialog = new Fui.ContentDialog
            {
                Title = "Confirm delete",
                Content = DemoUi.Body("This action cannot be undone."),
                PrimaryButtonText = "Delete",
                CloseButtonText = "Cancel"
            };
            var r = await dialog.ShowAsync(host);
            result.Text = $"Result: {r}";
        };

        var root = new Grid
        {
            MinHeight = 260,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        root.Children.Add(new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { open, result }
        });
        root.Children.Add(host);

        return DemoUi.Build(
            root,
            DemoUi.Hint("ContentDialogHost.ShowAsync 隔离浮层"),
            () => """<ui:ContentDialogHost x:Name="DialogHost"/>""",
            () => """var result = await dialog.ShowAsync(dialogHost);""");
    }

    public static Control MessageBox()
    {
        var log = DemoUi.Hint("", 12);
        log.HorizontalAlignment = HorizontalAlignment.Center;
        var msgOptions = new MessageBoxDemoOptions();
        var open = new Fui.Button { Content = "打开 MessageBox", Appearance = ControlAppearance.Primary };
        open.Click += async (_, _) =>
        {
            var box = new Fui.MessageBox
            {
                Title = "确认操作",
                Content = "是否保存当前更改？",
                PrimaryButtonText = "保存",
                SecondaryButtonText = "不保存",
                CloseButtonText = "取消",
                Severity = msgOptions.Severity
            };
            var r = await box.ShowDialogAsync(TopLevel.GetTopLevel(open) as Window);
            log.Text = $"Result: {r}";
        };
        return DemoUi.Build(
            DemoUi.Stack(open, log),
            msgOptions,
            [("Severity", "对话框")],
            DemoUi.Hint("ShowDialogAsync + Primary/Secondary/Close；扩展 Severity。"),
            () => """
                  var box = new MessageBox { Title = "确认", Content = "...", PrimaryButtonText = "确定" };
                  var result = await box.ShowDialogAsync();
                  """,
            () => """await MessageBox.ShowAsync("标题", "内容");""");
    }

    public static Control Badge()
    {
        var badge = new Fui.Badge { Content = "NEW", Appearance = ControlAppearance.Primary };
        return DemoUi.Build(
            badge,
            badge,
            [("Appearance", "外观"), ("Content", "内容")],
            null,
            () => $"""<ui:Badge Appearance="{badge.Appearance}" Content="{badge.Content}"/>""",
            () => """var badge = new Badge { Content = "NEW", Appearance = ControlAppearance.Primary };""");
    }

    public static Control Flyout()
    {
        var btn = new Fui.Button { Content = "打开 Flyout", Appearance = ControlAppearance.Secondary };
        var flyout = new Fui.Flyout
        {
            Content = DemoUi.Body("这是 Flyout 内容，点击外部关闭。"),
            Placement = PlacementMode.Bottom,
            PlacementTarget = btn
        };
        btn.Click += (_, _) => flyout.IsOpen = true;
        return DemoUi.Build(
            DemoUi.Stack(btn, flyout),
            flyout,
            [("IsOpen", "状态"), ("Placement", "布局")],
            null,
            () => """
                  <ui:Button x:Name="Anchor" Content="打开"/>
                  <ui:Flyout PlacementTarget="{Binding ElementName=Anchor}" IsOpen="True">...</ui:Flyout>
                  """,
            () => """
                  flyout.PlacementTarget = button;
                  flyout.IsOpen = true;
                  """);
    }

    public static Control InfoBadge()
    {
        var badge = new Fui.InfoBadge { Value = "3", Severity = Fui.InfoBadgeSeverity.Critical };
        return DemoUi.Build(
            badge,
            badge,
            [("Severity", "外观"), ("Value", "内容")],
            DemoUi.Hint("Severity + Value"),
            () => $"""<ui:InfoBadge Value="{badge.Value}" Severity="{badge.Severity}"/>""",
            () => """var badge = new InfoBadge { Value = "3", Severity = InfoBadgeSeverity.Critical };""");
    }

    public static Control ThumbRate()
    {
        var rate = new Fui.ThumbRate { State = Fui.ThumbRateState.None };
        var log = DemoUi.Hint("State: None", 12);
        log.HorizontalAlignment = HorizontalAlignment.Center;
        rate.StateChanged += (_, _) => log.Text = $"State: {rate.State}";
        return DemoUi.Build(
            DemoUi.Stack(rate, log),
            DemoUi.Hint("点击切换 Liked / Disliked；再点取消。"),
            () => $"""<ui:ThumbRate State="{rate.State}"/>""",
            () => """var rate = new ThumbRate { State = ThumbRateState.None };""");
    }

    public static Control RatingControl()
    {
        var rating = new Fui.RatingControl { Value = 3.5, HalfStarEnabled = true };
        return DemoUi.Build(
            rating,
            rating,
            [("Value", "数值"), ("HalfStarEnabled", "行为"), ("IsReadOnly", "行为")],
            null,
            () => $"""<ui:RatingControl Value="{rating.Value}" HalfStarEnabled="{rating.HalfStarEnabled}"/>""",
            () => """var rating = new RatingControl { Value = 3.5, MaxRating = 5 };""");
    }

    private sealed class SnackbarDemoOptions : INotifyPropertyChanged
    {
        private ControlAppearance _appearance = ControlAppearance.Success;
        public ControlAppearance Appearance
        {
            get => _appearance;
            set { _appearance = value; OnChanged(); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    private sealed class MessageBoxDemoOptions : INotifyPropertyChanged
    {
        private Fui.InfoBarSeverity _severity = Fui.InfoBarSeverity.Warning;
        public Fui.InfoBarSeverity Severity
        {
            get => _severity;
            set { _severity = value; OnChanged(); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}
