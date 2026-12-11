using System.ComponentModel;
using System.Globalization;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Bootstrap;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Typography;
using Microsoft.Maui.Controls.Shapes;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Pages;

/// <summary>「图标」「Shell」「其它」分类。</summary>
internal static class ShellDemos
{
    public static View GettingStarted()
    {
        var snippets = LibraryBootstrapSamples.ForMaui;
        var step = new Fui.ComboBox
        {
            WidthRequest = 280,
            HorizontalOptions = LayoutOptions.Start,
            ItemsSource = snippets.Select(s => s.Title).ToList(),
            SelectedIndex = 0
        };
        string Current() =>
            step.SelectedIndex is >= 0 and var i && i < snippets.Count
                ? snippets[i].Content.Trim()
                : snippets[0].Content.Trim();

        var preview = DemoUi.Stack(
            new Fui.TextBlock
            {
                Text = "按右侧步骤复制到新项目对应位置",
                FontTypography = FontTypography.BodyStrong,
                HorizontalOptions = LayoutOptions.Center
            },
            new Fui.TextBlock
            {
                Text = "引用 FlyScreen.Ui.Maui 后即可使用全部控件、主题色板与 SymbolIcon 图标库。",
                FontTypography = FontTypography.Caption,
                LineBreakMode = LineBreakMode.WordWrap,
                MaximumWidthRequest = 420,
                Margin = new Thickness(0, 8, 0, 20),
                HorizontalOptions = LayoutOptions.Center
            },
            new Fui.Button
            {
                Text = "已启用示例",
                Appearance = ControlAppearance.Primary,
                Icon = new Fui.SymbolIcon(Symbol.Check) { IconSize = 16 },
                HorizontalOptions = LayoutOptions.Center
            });

        return DemoUi.Build(
            preview,
            DemoUi.Stack(
                DemoUi.Hint("选择步骤后，下方代码区即为可整段复制的启用内容。"),
                DemoUi.Label("启用步骤", 8),
                step,
                DemoUi.Hint("顺序：工程引用 → MauiProgram → App 主题 → ThemeResources → 页面使用 Fui 控件。", 12)),
            Current,
            Current);
    }

    public static View SymbolIcon()
    {
        const string code = "icon.app.gallery.star";
        const string path =
            "M12,17.27L18.18,21L16.54,13.97L22,9.24L14.81,8.62L12,2L9.19,8.62L2,9.24L7.45,13.97L5.82,21L12,17.27Z";
        IconPack.Register(code, path, overwrite: true);

        var builtIn = new Fui.SymbolIcon(Symbol.Home) { IconSize = 48 };
        var custom = new Fui.SymbolIcon(code) { IconSize = 48 };
        var preview = new HorizontalStackLayout
        {
            HorizontalOptions = LayoutOptions.Center,
            Spacing = 24,
            Children = { builtIn, custom }
        };

        var defaultPicker = new Fui.ColorPicker { WidthRequest = 200, PlaceholderText = "默认色" };
        var hoverPicker = new Fui.ColorPicker { WidthRequest = 200, PlaceholderText = "悬停色" };
        var activePicker = new Fui.ColorPicker { WidthRequest = 200, PlaceholderText = "激活色" };

        defaultPicker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(Fui.ColorPicker.SelectedColor)) return;
            builtIn.Foreground = defaultPicker.SelectedColor;
            custom.Foreground = defaultPicker.SelectedColor;
        };
        hoverPicker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(Fui.ColorPicker.SelectedColor)) return;
            builtIn.HoverForeground = hoverPicker.SelectedColor;
            custom.HoverForeground = hoverPicker.SelectedColor;
        };
        activePicker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(Fui.ColorPicker.SelectedColor)) return;
            builtIn.ActiveForeground = activePicker.SelectedColor;
            custom.ActiveForeground = activePicker.SelectedColor;
        };

        var colorPanel = DemoUi.Stack(
            DemoUi.Label("默认色"),
            defaultPicker,
            DemoUi.Label("悬停色", 8),
            hoverPicker,
            DemoUi.Label("激活色", 8),
            activePicker,
            DemoUi.Hint("悬停/按下预览图标可查看三态；清空 ColorPicker 恢复主题 Icon*。", 8));

        return DemoUi.Build(
            preview,
            custom,
            [("IconCode", "图标"), ("Symbol", "图标"), ("IconSize", "图标")],
            colorPanel,
            () => $"""<ui:SymbolIcon IconCode="{code}" IconSize="48" Foreground="#2563EB" HoverForeground="#F59E0B" ActiveForeground="#EF4444"/>""",
            () => $$"""
                  IconPack.Register("{{code}}", "...path...");
                  var icon = new SymbolIcon("{{code}}")
                  {
                      IconSize = 48,
                      Foreground = Colors.DodgerBlue,
                      HoverForeground = Colors.Orange,
                      ActiveForeground = Colors.Crimson
                  };
                  """);
    }

    public static View TitleBar()
    {
        var log = DemoUi.Hint("", 12);
        var bar = new Fui.TitleBar { Title = "Sample Window", Icon = Symbol.Home };
        bar.MinimizeRequested += (_, _) => log.Text = "MinimizeRequested";
        bar.MaximizeRequested += (_, _) => log.Text = "MaximizeRequested";
        bar.CloseRequested += (_, _) => log.Text = "CloseRequested";
        var frame = new Border
        {
            WidthRequest = 460,
            HeightRequest = 48,
            Stroke = Colors.Gray,
            StrokeThickness = 1,
            Padding = new Thickness(8, 0, 0, 0),
            Content = bar
        };

        return DemoUi.Build(
            DemoUi.Stack(frame, log),
            bar,
            [
                ("Title", "标题栏"),
                ("ShowMinimize", "按钮"),
                ("ShowMaximize", "按钮"),
                ("ShowClose", "按钮")
            ],
            DemoUi.Hint("MAUI 端窗口命令以事件交给宿主处理（此处仅记录事件）。", 8),
            () => $$"""<ui:TitleBar Title="{{bar.Title}}" Icon="{x:Static icons:Symbol.Home}" ShowMinimize="{{bar.ShowMinimize}}" ShowMaximize="{{bar.ShowMaximize}}"/>""",
            () => """
                  var bar = new TitleBar { Title = "Sample Window", Icon = Symbol.Home };
                  bar.CloseRequested += (_, _) => Application.Current?.CloseWindow(window);
                  """);
    }

    public static View FluentWindow()
    {
        var windowOpts = new FluentWindowDemoOptions();
        var open = new Fui.Button { Text = "打开示例窗口", Appearance = ControlAppearance.Primary, Margin = new Thickness(0, 16, 0, 0), HorizontalOptions = LayoutOptions.Start };
        open.Clicked += (_, _) => OpenSampleWindow(windowOpts.BackdropType);

        var preview = DemoUi.Stack(
            DemoUi.Body("Gallery 本身即 Fluent 风格窗口。可在独立窗口中使用 ui:FluentWindow 页面，扩展内容到标题栏并声明 WindowBackdropType。"),
            open);
        preview.MaximumWidthRequest = 460;

        return DemoUi.Build(
            preview,
            windowOpts,
            [("BackdropType", "窗口")],
            DemoUi.Hint("ExtendsContentIntoTitleBar + WindowBackdropType"),
            () => $"""
                   <ui:FluentWindow ExtendsContentIntoTitleBar="True" WindowBackdropType="{windowOpts.BackdropType}">
                     <ui:TitleBar Title="App"/>
                   </ui:FluentWindow>
                   """,
            () => $"Application.Current.OpenWindow(new Window(new FluentWindow {{ WindowBackdropType = WindowBackdropType.{windowOpts.BackdropType} }}));");
    }

    public static View ClientAreaBorder()
    {
        var border = new Fui.ClientAreaBorder
        {
            MaximumWidthRequest = 460,
            Padding = 16,
            Content = DemoUi.Body("ClientAreaBorder 在最大化时自动补齐 WindowChrome 非客户区边距，常用于 FluentWindow 模板。MAUI 端固定使用 Padding。")
        };
        return DemoUi.Build(
            border,
            border,
            [("MaximizedPadding", "边距"), ("Padding", "边距")],
            DemoUi.Hint("嵌在窗口模板 ContentPresenter 外包一层即可。"),
            () => """
                  <ui:ClientAreaBorder>
                    <ContentPresenter/>
                  </ui:ClientAreaBorder>
                  """,
            () => """// 窗口最大化时 Padding 自动变为非客户区厚度""");
    }

    public static View Arc()
    {
        var arc = new Fui.Arc
        {
            WidthRequest = 64,
            HeightRequest = 64,
            StrokeThickness = 4,
            Stroke = ThemeColors.Get("Accent", Colors.DodgerBlue),
            StartAngle = 0,
            EndAngle = 270
        };
        return DemoUi.Build(
            arc,
            arc,
            [("StartAngle", "几何"), ("EndAngle", "几何"), ("StrokeThickness", "几何")],
            DemoUi.Hint("StartAngle / EndAngle"),
            () => $"""<ui:Arc WidthRequest="64" HeightRequest="64" StartAngle="{arc.StartAngle}" EndAngle="{arc.EndAngle}" StrokeThickness="{arc.StrokeThickness}"/>""",
            () => $"var arc = new Arc {{ StartAngle = {arc.StartAngle}, EndAngle = {arc.EndAngle} }};");
    }

    public static View FontIcon()
    {
        var icon = new Fui.FontIcon { Glyph = "\uE80F", IconSize = 28 };
        return DemoUi.Build(
            icon,
            icon,
            [("Glyph", "图标"), ("IconSize", "图标")],
            DemoUi.Hint("Segoe Fluent Icons Glyph"),
            () => $"""<ui:FontIcon Glyph="&#x{char.ConvertToUtf32(icon.Glyph is { Length: > 0 } g ? g : " ", 0):X4};" IconSize="{icon.IconSize}"/>""",
            () => """var icon = new FontIcon { Glyph = "\uE80F", IconSize = 28 };""");
    }

    public static View ImageIcon()
    {
        var image = new Fui.ImageIcon { Source = DemoUi.Glyph("\uE7F4", Colors.DodgerBlue, 64), IconSize = 32 };
        var symbol = new Fui.SymbolIcon(Symbol.Home) { IconSize = 32 };
        var glyph = new Fui.FontIcon { Glyph = "\uE80F", IconSize = 28 };
        return DemoUi.Build(
            DemoUi.Row(16, image, symbol, glyph),
            image,
            [("IconSize", "图标")],
            DemoUi.Hint("ImageIcon 使用 Source（此处为 FontImageSource）；并列展示 Symbol/Font。"),
            () => $"""<ui:ImageIcon Source="icon.png" IconSize="{image.IconSize}"/>""",
            () => """var icon = new ImageIcon { Source = ImageSource.FromFile("icon.png"), IconSize = 32 };""");
    }

    public static View NotifyIcon()
    {
        var tray = new Fui.NotifyIcon { TooltipText = "FlyScreen", Icon = Symbol.Computer };
        var log = DemoUi.Hint("", 12);
        tray.Clicked += (_, _) => log.Text = "Tray clicked";

        // MAUI 没有系统托盘 API：NotifyIcon 只承载状态，这里画一条模拟通知区来呈现 ShowInTray / TooltipText / Click。
        var trayIcon = new Border
        {
            StrokeThickness = 0,
            Padding = 6,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            Content = DemoUi.Icon(Symbol.Computer, 18),
            IsVisible = tray.ShowInTray
        };
        ToolTipProperties.SetText(trayIcon, tray.TooltipText);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => tray.RaiseClicked();
        trayIcon.GestureRecognizers.Add(tap);

        var clock = new Fui.TextBlock { Text = DateTime.Now.ToString("HH:mm"), FontTypography = FontTypography.Caption, VerticalOptions = LayoutOptions.Center };
        var taskbar = new Border
        {
            StrokeThickness = 1,
            Stroke = ThemeColors.Get("StrokeSecondary", Colors.LightGray),
            BackgroundColor = ThemeColors.Get("Layer", Colors.WhiteSmoke),
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Padding = new Thickness(12, 4),
            HorizontalOptions = LayoutOptions.End,
            Content = DemoUi.Row(8, trayIcon, clock)
        };

        tray.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Fui.NotifyIcon.ShowInTray))
            {
                trayIcon.IsVisible = tray.ShowInTray;
                log.Text = tray.ShowInTray ? "托盘已显示（模拟通知区，可悬停 / 点击）" : "托盘已隐藏";
            }
            else if (e.PropertyName == nameof(Fui.NotifyIcon.TooltipText))
            {
                ToolTipProperties.SetText(trayIcon, tray.TooltipText);
            }
        };

        var preview = DemoUi.Stack(
            DemoUi.Body("NotifyIcon 使用 ShowInTray 控制托盘可见；支持 TooltipText / Menu / Click。"),
            new ContentView { Margin = new Thickness(0, 16, 0, 0), Content = taskbar },
            log);
        preview.WidthRequest = 420;

        return DemoUi.Build(
            preview,
            tray,
            [("TooltipText", "托盘"), ("ShowInTray", "托盘")],
            DemoUi.Hint("演示页不默认常驻托盘，避免干扰。MAUI 无系统托盘，桌面宿主监听属性接入平台托盘。"),
            () => $"""<ui:NotifyIcon TooltipText="{tray.TooltipText}" ShowInTray="{tray.ShowInTray}"/>""",
            () => $$"""var tray = new NotifyIcon { TooltipText = "{{tray.TooltipText}}", ShowInTray = true };""");
    }

    private sealed class FluentWindowDemoOptions : INotifyPropertyChanged
    {
        private Fui.WindowBackdropType _backdropType = Fui.WindowBackdropType.Mica;
        public Fui.WindowBackdropType BackdropType
        {
            get => _backdropType;
            set { _backdropType = value; OnChanged(); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    private static void OpenSampleWindow(Fui.WindowBackdropType backdrop)
    {
        var content = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        content.Add(new Fui.TitleBar { Title = "App", Icon = Symbol.Home, ShowMinimize = false, ShowMaximize = false, ShowClose = false }, 0, 0);
        content.Add(new Fui.TextBlock
        {
            Text = $"WindowBackdropType = {backdrop}",
            FontTypography = FontTypography.Subtitle,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        }, 0, 1);
        var page = new Fui.FluentWindow { Title = "FluentWindow 示例", WindowBackdropType = backdrop, Content = content };
        Application.Current?.OpenWindow(new Window(page) { Title = "FluentWindow 示例", Width = 480, Height = 320 });
    }
}
