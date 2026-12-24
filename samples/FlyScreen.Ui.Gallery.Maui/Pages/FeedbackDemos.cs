using System.ComponentModel;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using FlyScreen.Ui.Notification;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Pages;

/// <summary>「反馈」分类：InfoBar / Snackbar / Progress / 对话框 / Badge / Flyout / Rating。</summary>
internal static class FeedbackDemos
{
    public static View InfoBar()
    {
        var bar = new Fui.InfoBar
        {
            WidthRequest = 480,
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

    public static View Growl()
    {
        var options = new GrowlDemoOptions();
        var preview = new VerticalStackLayout { Spacing = 8, WidthRequest = 420 };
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
            ("Clear", Fui.Growl.ClearGlobal)));

        return DemoUi.Build(
            preview,
            options,
            [("TransitionMode", "动画"), ("WaitTime", "行为"), ("ShowDateTime", "外观")],
            DemoUi.Hint("消息通知对标 HandyControl Growl；Global 为页面顶层覆盖。"),
            () => """
                  Growl.Info("消息");
                  Growl.InfoGlobal("桌面全局");
                  Growl.ClearGlobal();
                  """,
            () => """
                  Growl.SetTransitionMode(page, GrowlTransitionMode.Right2LeftWithFade);
                  Growl.Success("操作成功");
                  """);
    }

    private static Layout GrowlButtonRow(params (string Text, Action Action)[] items)
    {
        var row = new VerticalStackLayout();
        var line = new HorizontalStackLayout { Spacing = 6 };
        foreach (var (text, action) in items)
        {
            var btn = new Fui.Button { Text = text };
            btn.Clicked += (_, _) => action();
            line.Children.Add(btn);
        }
        row.Children.Add(line);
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

    public static View Snackbar()
    {
        var presenter = new Fui.SnackbarPresenter { HeightRequest = 80, MinimumWidthRequest = 320 };
        var snackOptions = new SnackbarDemoOptions();
        var button = new Fui.Button { Text = "Show Snackbar", Appearance = ControlAppearance.Primary, HorizontalOptions = LayoutOptions.Center };
        button.Clicked += async (_, _) =>
        {
            var snackbar = new Fui.Snackbar(presenter)
            {
                Title = "Saved",
                Message = "Settings written.",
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
                  var snackbar = new Snackbar(presenter) { Title = "Saved", Message = "Settings written." };
                  await snackbar.ShowAsync();
                  """);
    }

    public static View ProgressBar()
    {
        var bar = new Fui.ProgressBar { WidthRequest = 280, Minimum = 0, Maximum = 100, Value = 65, IsIndeterminate = false };
        return DemoUi.Build(
            bar,
            bar,
            [("IsIndeterminate", "状态"), ("Value", "数值"), ("Minimum", "数值"), ("Maximum", "数值")],
            null,
            () => $"""<ui:ProgressBar Value="{bar.Value}" Minimum="0" Maximum="100" WidthRequest="280" IsIndeterminate="{bar.IsIndeterminate}"/>""",
            () => """var bar = new ProgressBar { Value = 65, IsIndeterminate = false };""");
    }

    public static View PlaybackSlider()
    {
        var seek = new Fui.PlaybackSlider
        {
            Kind = Fui.PlaybackSliderKind.Seek,
            WidthRequest = 320,
            Value = 350
        };
        var volume = new Fui.PlaybackSlider
        {
            Kind = Fui.PlaybackSliderKind.Volume,
            Value = 70,
            Margin = new Thickness(24, 0, 0, 0)
        };
        var row = new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
            Children = { seek, volume }
        };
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

    public static View Carousel()
    {
        var slideColors = new[] { "#0B3D3A", "#1D4ED8", "#7C3AED" };
        var items = slideColors.Select(c => new Border
        {
            BackgroundColor = Color.FromArgb(c),
            Content = new Fui.TextBlock
            {
                Text = "Slide",
                FontTypography = FontTypography.Subtitle,
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        }).ToList();

        var carousel = new Fui.Carousel
        {
            WidthRequest = 420,
            HeightRequest = 200,
            ItemsSource = items,
            AutoPlay = true,
            ShowNavigation = true,
            NavigationMode = CarouselNavigationMode.Hover,
            FallbackContent = new Fui.TextBlock
            {
                Text = "无图片时的 Fallback",
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        return DemoUi.Build(
            carousel,
            carousel,
            [("AutoPlay", "行为"), ("ShowNavigation", "行为"), ("Interval", "行为")],
            DemoUi.Stack(
                DemoUi.Hint("对标 Installer 轮播 + VideoWall 箭头/圆点；Hover 显导航。", 8)),
            () => """<ui:Carousel AutoPlay="True" ShowNavigation="True" NavigationMode="Hover"/>""",
            () => """var carousel = new Carousel { AutoPlay = true, ShowNavigation = true };""");
    }

    public static View MarqueeBlock()
    {
        var primary = new Fui.MarqueeBlock
        {
            WidthRequest = 320,
            HeightRequest = 44,
            Speed = 60,
            Gap = 32,
            Text = "滚动块 MarqueeBlock · 双份无缝循环，内容宽于可视区才滚动"
        };

        var custom = new Fui.MarqueeBlock
        {
            WidthRequest = 320,
            HeightRequest = 44,
            Direction = MarqueeDirection.LeftToRight,
            Speed = 80,
            Gap = 20,
            ShowBorder = false,
            BackgroundImage = CreateBackdrop(),
            MarqueeContent = new HorizontalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    DemoUi.Icon(Symbol.Play, 16),
                    new Fui.TextBlock { Text = "任意视图内容（单份循环）", VerticalOptions = LayoutOptions.Center }
                }
            }
        };

        var log = DemoUi.Hint("内容宽于可视宽度才滚动；文本模式双份无缝，视图模式单份循环。", 8);

        Fui.Button Tool(string text, Action act)
        {
            var btn = new Fui.Button
            {
                Text = text,
                Appearance = ControlAppearance.Secondary,
                Margin = new Thickness(0, 0, 6, 0)
            };
            btn.Clicked += (_, _) => act();
            return btn;
        }

        var directionRow = new HorizontalStackLayout
        {
            Spacing = 0,
            Margin = new Thickness(0, 0, 0, 6),
            Children =
            {
                DemoUi.Hint("方向", 0),
                Tool("右→左", () => { primary.Direction = MarqueeDirection.RightToLeft; log.Text = "方向：右→左"; }),
                Tool("左→右", () => { primary.Direction = MarqueeDirection.LeftToRight; log.Text = "方向：左→右"; })
            }
        };

        var borderRow = new HorizontalStackLayout
        {
            Spacing = 0,
            Margin = new Thickness(0, 0, 0, 6),
            Children =
            {
                DemoUi.Hint("边框", 0),
                Tool("显示", () => { primary.ShowBorder = true; log.Text = "边框：显示"; }),
                Tool("隐藏", () => { primary.ShowBorder = false; log.Text = "边框：隐藏"; })
            }
        };

        var backgroundRow = new HorizontalStackLayout
        {
            Spacing = 0,
            Margin = new Thickness(0, 0, 0, 6),
            Children =
            {
                DemoUi.Hint("背景", 0),
                Tool("纯色", () =>
                {
                    primary.BackgroundImage = null;
                    primary.Background = new SolidColorBrush(Color.FromArgb("#EFF6FF"));
                    log.Text = "背景：纯色 #EFF6FF";
                }),
                Tool("背景图", () =>
                {
                    primary.BackgroundImage = CreateBackdrop();
                    log.Text = "背景：渐变背景图";
                })
            }
        };

        var speedRow = new HorizontalStackLayout
        {
            Spacing = 0,
            Margin = new Thickness(0, 0, 0, 6),
            Children = { DemoUi.Hint("速度", 0) }
        };
        foreach (var speed in new[] { 40d, 60d, 120d })
        {
            var s = speed;
            speedRow.Children.Add(Tool(s.ToString("0"), () =>
            {
                primary.Speed = s;
                log.Text = $"速度：{s} px/s";
            }));
        }

        var tools = new VerticalStackLayout
        {
            Margin = new Thickness(0, 14, 0, 0),
            Children = { directionRow, borderRow, backgroundRow, speedRow }
        };

        return DemoUi.Build(
            new VerticalStackLayout { Spacing = 12, Children = { primary, custom, tools, log } },
            primary,
            [("Direction", "行为"), ("Speed", "行为"), ("Gap", "行为"), ("ShowBorder", "外观"), ("BackgroundImage", "外观")],
            null,
            () => """
                  <ui:MarqueeBlock WidthRequest="320" HeightRequest="44" Speed="60" Gap="32"
                                  Direction="RightToLeft" ShowBorder="True"
                                  Text="滚动块 …"/>
                  """,
            () => """
                  var marquee = new MarqueeBlock
                  {
                      Speed = 60, Gap = 32,
                      Direction = MarqueeDirection.RightToLeft,
                      ShowBorder = true,
                      Text = "滚动块 …"
                  };
                  """);
    }

    /// <summary>演示用背景图（SkiaSharp 现画渐变，避免依赖图片资源）。</summary>
    private static Microsoft.Maui.Controls.ImageSource CreateBackdrop()
    {
        using var bitmap = new SkiaSharp.SKBitmap(320, 44);
        using (var canvas = new SkiaSharp.SKCanvas(bitmap))
        using (var paint = new SkiaSharp.SKPaint
               {
                   Shader = SkiaSharp.SKShader.CreateLinearGradient(
                       new SkiaSharp.SKPoint(0, 0),
                       new SkiaSharp.SKPoint(320, 0),
                       new[]
                       {
                           new SkiaSharp.SKColor(0xDB, 0xEA, 0xFE),
                           new SkiaSharp.SKColor(0xF5, 0xF3, 0xFF)
                       },
                       null,
                       SkiaSharp.SKShaderTileMode.Clamp)
               })
        {
            canvas.DrawRect(new SkiaSharp.SKRect(0, 0, 320, 44), paint);
        }

        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        var bytes = data.ToArray();
        return Microsoft.Maui.Controls.ImageSource.FromStream(() => new MemoryStream(bytes));
    }

    public static View ProgressRing()
    {
        var ring = new Fui.ProgressRing { WidthRequest = 48, HeightRequest = 48, IsIndeterminate = false, Progress = 65 };
        return DemoUi.Build(
            ring,
            ring,
            [("IsIndeterminate", "状态"), ("Progress", "数值")],
            DemoUi.Hint("默认 Progress=65 确定弧；勾选 IsIndeterminate 看不确定动画", 8),
            () => $"""<ui:ProgressRing IsIndeterminate="{ring.IsIndeterminate}" Progress="{ring.Progress}" WidthRequest="48" HeightRequest="48"/>""",
            () => """var ring = new ProgressRing { IsIndeterminate = false, Progress = 65 };""");
    }

    public static View EmptyState()
    {
        var empty = new Fui.EmptyState
        {
            Title = "暂无内容",
            Description = "添加源或刷新列表后将显示在这里。",
            Icon = DemoUi.Icon(Symbol.List, 32),
            Action = new Fui.Button
            {
                Text = "添加",
                Appearance = ControlAppearance.Primary,
                HeightRequest = 34,
                MinimumWidthRequest = 88
            }
        };
        return DemoUi.Build(
            empty,
            DemoUi.Hint("VideoWall / 列表空态共用。"),
            () => """<ui:EmptyState Title="暂无内容" Description="…"/>""",
            () => """var empty = new EmptyState { Title = "暂无内容" };""");
    }

    public static View ActionToast()
    {
        var toast = new Fui.ActionToast
        {
            Title = "投影请求",
            Message = "对端请求开启投屏功能。",
            IsOpen = true,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center
        };
        return DemoUi.Build(
            toast,
            toast,
            [("IsOpen", "状态"), ("Title", "内容"), ("Message", "内容")],
            DemoUi.Hint("对标投影 FeatureToast：主/次按钮 + 可选超时。", 8),
            () => """<ui:ActionToast Title="投影请求" Message="…" IsOpen="True"/>""",
            () => """var toast = new ActionToast { Title = "投影请求", IsOpen = true };""");
    }

    public static View MediaTransportChrome()
    {
        var seek = new Fui.PlaybackSlider
        {
            Kind = Fui.PlaybackSliderKind.Seek,
            HorizontalOptions = LayoutOptions.Fill,
            Value = 350
        };
        var chrome = new Fui.MediaTransportChrome
        {
            WidthRequest = 420,
            HeightRequest = 240,
            Body = new Label
            {
                Text = "视频画面",
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            },
            TopBar = new Label { Text = "示例标题", TextColor = Colors.White },
            BottomBar = seek
        };
        return DemoUi.Build(
            chrome,
            chrome,
            [("IsChromeVisible", "状态")],
            DemoUi.Hint("顶/底运输条叠在 Body 上；对标 VideoWall 播放器壳。", 8),
            () => """<ui:MediaTransportChrome TopBar="…" BottomBar="…">…</ui:MediaTransportChrome>""",
            () => """var chrome = new MediaTransportChrome { TopBar = top, BottomBar = bottom, Body = stage };""");
    }

    public static View LoadingOverlay()
    {
        var options = new LoadingOverlayDemoOptions();

        var line = new Fui.LoadingLine { WidthRequest = 360, HorizontalOptions = LayoutOptions.Center };
        var lineLarge = new Fui.LoadingLine
        {
            WidthRequest = 360,
            DotDiameter = 10,
            Margin = new Thickness(0, 30, 0, 0),
            HorizontalOptions = LayoutOptions.Center,
            Foreground = Color.FromArgb("#8B5CF6")
        };
        var circle = new Fui.LoadingCircle { HorizontalOptions = LayoutOptions.Center };
        var circleLight = new Fui.LoadingCircle { Foreground = Colors.White };
        var circleLightHost = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
            Padding = 10,
            Margin = new Thickness(32, 0, 0, 0),
            VerticalOptions = LayoutOptions.Center,
            BackgroundColor = ThemeColors.Get("Accent", Color.FromArgb("#60A5FA")),
            Content = circleLight
        };

        var indicators = new VerticalStackLayout
        {
            WidthRequest = 400,
            Margin = new Thickness(0, 0, 0, 24),
            Children =
            {
                line,
                lineLarge,
                new HorizontalStackLayout
                {
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, 24, 0, 0),
                    Children = { circle, circleLightHost }
                }
            }
        };

        var overlay = new Fui.LoadingOverlay { Kind = options.Kind };
        options.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LoadingOverlayDemoOptions.Kind))
                overlay.Kind = options.Kind;
            if (e.PropertyName == nameof(LoadingOverlayDemoOptions.ShowScrim))
                overlay.ShowScrim = options.ShowScrim;
        };

        var host = new Grid
        {
            WidthRequest = 360,
            HeightRequest = 180,
            BackgroundColor = Colors.DimGray,
            Children =
            {
                new Label
                {
                    Text = "内容区域",
                    TextColor = Colors.White,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                },
                overlay
            }
        };
        var toggle = new Fui.Button
        {
            Text = "显示 / 隐藏",
            Appearance = ControlAppearance.Primary,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 12, 0, 0)
        };
        toggle.Clicked += (_, _) =>
        {
            if (overlay.IsActive)
                overlay.Hide();
            else
                overlay.Show("加载中…");
        };

        var preview = new VerticalStackLayout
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

    public static View ContentDialog()
    {
        var host = new Fui.ContentDialogHost();
        var result = DemoUi.Hint("", 12);
        result.HorizontalOptions = LayoutOptions.Center;
        var open = new Fui.Button { Text = "Open dialog", Appearance = ControlAppearance.Danger, HorizontalOptions = LayoutOptions.Center };
        open.Clicked += async (_, _) =>
        {
            var dialog = new Fui.ContentDialog
            {
                Title = "Confirm delete",
                Message = "This action cannot be undone.",
                PrimaryButtonText = "Delete",
                CloseButtonText = "Cancel"
            };
            var r = await dialog.ShowAsync(host);
            result.Text = $"Result: {r}";
        };

        var root = new Grid
        {
            MinimumHeightRequest = 260,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        root.Children.Add(new VerticalStackLayout
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { open, result }
        });
        root.Children.Add(host);

        return DemoUi.Build(
            root,
            "ContentDialogHost.ShowAsync 隔离浮层",
            () => """<ui:ContentDialogHost x:Name="DialogHost"/>""",
            () => """var result = await dialog.ShowAsync(dialogHost);""");
    }

    public static View MessageBox()
    {
        var log = DemoUi.Hint("", 12);
        log.HorizontalOptions = LayoutOptions.Center;
        var msgOptions = new MessageBoxDemoOptions();
        var open = new Fui.Button { Text = "打开 MessageBox", Appearance = ControlAppearance.Primary, HorizontalOptions = LayoutOptions.Center };
        open.Clicked += async (_, _) =>
        {
            var box = new Fui.MessageBox
            {
                Title = "确认操作",
                Message = "是否保存当前更改？",
                PrimaryButtonText = "保存",
                SecondaryButtonText = "不保存",
                CloseButtonText = "取消",
                Severity = msgOptions.Severity
            };
            var r = await box.ShowDialogAsync();
            log.Text = $"Result: {r}";
        };
        return DemoUi.Build(
            DemoUi.Stack(open, log),
            msgOptions,
            [("Severity", "对话框")],
            DemoUi.Hint("ShowDialogAsync + Primary/Secondary/Close；扩展 Severity。"),
            () => """
                  var box = new MessageBox { Title = "确认", Message = "...", PrimaryButtonText = "确定" };
                  var result = await box.ShowDialogAsync();
                  """,
            () => """await MessageBox.ShowAsync("标题", "内容");""");
    }

    public static View Badge()
    {
        var badge = new Fui.Badge { Text = "NEW", Appearance = ControlAppearance.Primary };
        return DemoUi.Build(
            badge,
            badge,
            [("Appearance", "外观"), ("Text", "内容")],
            null,
            () => $"""<ui:Badge Appearance="{badge.Appearance}" Text="{badge.Text}"/>""",
            () => """var badge = new Badge { Text = "NEW", Appearance = ControlAppearance.Primary };""");
    }

    public static View Flyout()
    {
        var btn = new Fui.Button { Text = "打开 Flyout", Appearance = ControlAppearance.Secondary };
        var flyout = new Fui.Flyout
        {
            Content = DemoUi.Body("这是 Flyout 内容，点击外部关闭。"),
            Placement = Fui.FlyoutPlacementMode.Bottom,
            PlacementTarget = btn
        };
        btn.Clicked += (_, _) => flyout.IsOpen = true;
        return DemoUi.Build(
            DemoUi.Stack(btn, flyout),
            flyout,
            [("IsOpen", "状态"), ("Placement", "布局")],
            null,
            () => $$"""
                    <ui:Button x:Name="Anchor" Text="打开"/>
                    <ui:Flyout PlacementTarget="{x:Reference Anchor}" Placement="{{flyout.Placement}}" IsOpen="True">...</ui:Flyout>
                    """,
            () => """
                  flyout.PlacementTarget = button;
                  flyout.IsOpen = true;
                  """);
    }

    public static View InfoBadge()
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

    public static View ThumbRate()
    {
        var rate = new Fui.ThumbRate { State = Fui.ThumbRateState.None, HorizontalOptions = LayoutOptions.Center };
        var log = DemoUi.Hint("State: None", 12);
        log.HorizontalOptions = LayoutOptions.Center;
        rate.StateChanged += (_, _) => log.Text = $"State: {rate.State}";
        return DemoUi.Build(
            DemoUi.Stack(rate, log),
            "点击切换 Liked / Disliked；再点取消。",
            () => $"""<ui:ThumbRate State="{rate.State}"/>""",
            () => """var rate = new ThumbRate { State = ThumbRateState.None };""");
    }

    public static View RatingControl()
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
        public ControlAppearance Appearance { get => _appearance; set { _appearance = value; OnChanged(); } }
        public event PropertyChangedEventHandler? PropertyChanged;
        void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    private sealed class MessageBoxDemoOptions : INotifyPropertyChanged
    {
        private Fui.InfoBarSeverity _severity = Fui.InfoBarSeverity.Warning;
        public Fui.InfoBarSeverity Severity { get => _severity; set { _severity = value; OnChanged(); } }
        public event PropertyChangedEventHandler? PropertyChanged;
        void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}
