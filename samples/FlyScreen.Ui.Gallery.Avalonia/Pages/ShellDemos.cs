using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Bootstrap;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Avalonia.Controls;

namespace FlyScreen.Ui.Gallery.Avalonia.Pages;

/// <summary>「图标」「Shell」「其它」分类。</summary>
internal static class ShellDemos
{
    public static Control GettingStarted()
    {
        var snippets = LibraryBootstrapSamples.ForAvalonia;
        var step = new Fui.ComboBox
        {
            Width = 280,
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
                HorizontalAlignment = HorizontalAlignment.Center
            },
            new Fui.TextBlock
            {
                Text = "引用 FlyScreen.Ui.Avalonia 后即可使用全部控件、ControlsDictionary 与 SymbolIcon 图标库。",
                FontTypography = FontTypography.Caption,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 420,
                Margin = new Thickness(0, 8, 0, 20),
                HorizontalAlignment = HorizontalAlignment.Center
            },
            new Fui.Button
            {
                Content = "已启用示例",
                Appearance = ControlAppearance.Primary,
                Icon = new Fui.SymbolIcon { Symbol = Symbol.Check, IconSize = 16 },
                HorizontalAlignment = HorizontalAlignment.Center
            });

        return DemoUi.Build(
            preview,
            DemoUi.Stack(
                DemoUi.Hint("选择步骤后，下方代码区即为可整段复制的启用内容。"),
                DemoUi.Label("启用步骤", 8),
                step,
                DemoUi.Hint("顺序：工程引用 → App.axaml ControlsDictionary → ThemeService → FluentWindow。", 12)),
            Current,
            Current);
    }

    public static Control SymbolIcon()
    {
        const string code = "icon.app.gallery.star";
        const string path =
            "M12,17.27L18.18,21L16.54,13.97L22,9.24L14.81,8.62L12,2L9.19,8.62L2,9.24L7.45,13.97L5.82,21L12,17.27Z";
        IconPack.Register(code, path, overwrite: true);

        var builtIn = new Fui.SymbolIcon { Symbol = Symbol.Home, IconSize = 48 };
        var custom = new Fui.SymbolIcon { IconCode = code, IconSize = 48 };
        var preview = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 24,
            Children = { builtIn, custom }
        };

        var defaultPicker = new Fui.ColorPicker { Width = 200, PlaceholderText = "默认色" };
        var hoverPicker = new Fui.ColorPicker { Width = 200, PlaceholderText = "悬停色" };
        var activePicker = new Fui.ColorPicker { Width = 200, PlaceholderText = "激活色" };

        defaultPicker.PropertyChanged += (_, e) =>
        {
            if (e.Property != Fui.ColorPicker.SelectedColorProperty) return;
            if (defaultPicker.SelectedColor is { } c)
            {
                var brush = new SolidColorBrush(c);
                builtIn.Foreground = brush;
                custom.Foreground = brush;
            }
            else
            {
                builtIn.ClearValue(Fui.SymbolIcon.ForegroundProperty);
                custom.ClearValue(Fui.SymbolIcon.ForegroundProperty);
            }
        };
        hoverPicker.PropertyChanged += (_, e) =>
        {
            if (e.Property != Fui.ColorPicker.SelectedColorProperty) return;
            var brush = hoverPicker.SelectedColor is { } c ? new SolidColorBrush(c) : null;
            builtIn.HoverForeground = brush;
            custom.HoverForeground = brush;
        };
        activePicker.PropertyChanged += (_, e) =>
        {
            if (e.Property != Fui.ColorPicker.SelectedColorProperty) return;
            var brush = activePicker.SelectedColor is { } c ? new SolidColorBrush(c) : null;
            builtIn.ActiveForeground = brush;
            custom.ActiveForeground = brush;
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
                  var icon = new SymbolIcon
                  {
                      IconCode = "{{code}}",
                      IconSize = 48,
                      Foreground = Brushes.DodgerBlue,
                      HoverForeground = Brushes.Orange,
                      ActiveForeground = Brushes.Crimson
                  };
                  """);
    }

    public static Control TitleBar()
    {
        var bar = new Fui.TitleBar
        {
            Title = "Sample Window",
            Icon = Symbol.Home,
            Background = Brushes.Transparent
        };
        var frame = new Border
        {
            Width = 460,
            Height = 48,
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
            Child = bar
        };

        return DemoUi.Build(
            frame,
            bar,
            [
                ("Title", "标题栏"),
                ("TitleAlignment", "标题栏"),
                ("ShowMinimize", "按钮"),
                ("ShowMaximize", "按钮"),
                ("ShowClose", "按钮")
            ],
            DemoUi.Hint("Icon 可直接赋 Symbol；LeftContent/RightContent 无内容时不占位。", 8),
            () => $$"""<ui:TitleBar Title="{{bar.Title}}" Icon="{x:Static icons:Symbol.Home}" TitleAlignment="{{bar.TitleAlignment}}" ShowMinimize="{{bar.ShowMinimize}}" ShowMaximize="{{bar.ShowMaximize}}"/>""",
            () => $$"""var bar = new TitleBar { Title = "Sample Window", Icon = Symbol.Home, TitleAlignment = TitleAlignment.{{bar.TitleAlignment}} };""");
    }

    public static Control FluentWindow()
    {
        var windowOpts = new FluentWindowDemoOptions();
        var open = new Fui.Button { Content = "打开示例窗口", Appearance = ControlAppearance.Primary, Margin = new Thickness(0, 16, 0, 0) };
        open.Click += (_, _) => OpenSampleWindow(open, windowOpts.BackdropType);

        var preview = DemoUi.Stack(
            DemoUi.Body("Gallery 本身即 Fluent 风格窗口。可在独立窗口中继承 ui:FluentWindow，扩展客户区到标题栏并启用 Mica / Acrylic。"),
            open);
        preview.MaxWidth = 460;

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
            () => $"public partial class MainWindow : FluentWindow {{ WindowBackdropType = WindowBackdropType.{windowOpts.BackdropType}; }}");
    }

    public static Control ClientAreaBorder()
    {
        var border = new Fui.ClientAreaBorder
        {
            MaxWidth = 460,
            Padding = new Thickness(16),
            BorderThickness = new Thickness(1),
            BorderBrush = Brushes.Gray,
            CornerRadius = new CornerRadius(8),
            Child = DemoUi.Body("ClientAreaBorder 在最大化时自动补齐 WindowChrome 非客户区边距，常用于 FluentWindow 模板。最大化 Gallery 窗口可观察 Padding 变化。")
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

    public static Control Arc()
    {
        var arc = new Fui.Arc
        {
            Width = 64,
            Height = 64,
            StrokeThickness = 4,
            StartAngle = 0,
            EndAngle = 270
        };
        arc.Bind(Fui.Arc.StrokeProperty, arc.GetResourceObservable("AccentBrush"));
        return DemoUi.Build(
            arc,
            arc,
            [("StartAngle", "几何"), ("EndAngle", "几何"), ("StrokeThickness", "几何")],
            DemoUi.Hint("StartAngle / EndAngle"),
            () => $"""<ui:Arc Width="64" Height="64" StartAngle="{arc.StartAngle}" EndAngle="{arc.EndAngle}" StrokeThickness="{arc.StrokeThickness}"/>""",
            () => $"var arc = new Arc {{ StartAngle = {arc.StartAngle}, EndAngle = {arc.EndAngle} }};");
    }

    public static Control FontIcon()
    {
        var icon = new Fui.FontIcon { Glyph = "\uE80F", IconSize = 28, VerticalAlignment = VerticalAlignment.Center };
        return DemoUi.Build(
            icon,
            icon,
            [("Glyph", "图标"), ("IconSize", "图标")],
            DemoUi.Hint("Segoe Fluent Icons Glyph"),
            () => $"""<ui:FontIcon Glyph="&#x{char.ConvertToUtf32(icon.Glyph is { Length: > 0 } g ? g : " ", 0):X4};" IconSize="{icon.IconSize}"/>""",
            () => """var icon = new FontIcon { Glyph = "\uE80F", IconSize = 28 };""");
    }

    public static Control ImageIcon()
    {
        var image = new Fui.ImageIcon { Source = RenderSymbol(Symbol.Computer, 64), IconSize = 32, VerticalAlignment = VerticalAlignment.Center };
        var symbol = new Fui.SymbolIcon { Symbol = Symbol.Home, IconSize = 32, Margin = new Thickness(16, 0, 0, 0) };
        var glyph = new Fui.FontIcon { Glyph = "\uE80F", IconSize = 28, Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        return DemoUi.Build(
            DemoUi.Row(0, image, symbol, glyph),
            image,
            [("IconSize", "图标")],
            DemoUi.Hint("ImageIcon 使用 Source（此处为渲染出的位图）；并列展示 Symbol/Font。"),
            () => $"""<ui:ImageIcon Source="avares://..." IconSize="{image.IconSize}"/>""",
            () => """var icon = new ImageIcon { Source = bmp, IconSize = 32 };""");
    }

    public static Control NotifyIcon()
    {
        var menu = new NativeMenu();
        var log = DemoUi.Hint("", 12);
        var menuItem = new NativeMenuItem("FlyScreen.Ui Gallery");
        menuItem.Click += (_, _) => log.Text = "Menu: FlyScreen.Ui Gallery";
        menu.Items.Add(menuItem);

        var tray = new Fui.NotifyIcon
        {
            TooltipText = "FlyScreen",
            Icon = new WindowIcon(RenderSymbol(Symbol.Computer, 32)),
            Menu = menu
        };
        tray.PropertyChanged += (_, e) =>
        {
            if (e.Property == Fui.NotifyIcon.ShowInTrayProperty)
                log.Text = tray.ShowInTray ? "托盘已显示（见任务栏通知区，右键有菜单）" : "托盘已隐藏";
        };

        var preview = DemoUi.Stack(
            DemoUi.Body("NotifyIcon 使用 ShowInTray 控制托盘可见；支持 TooltipText / Menu / Click。"),
            log);
        preview.MaxWidth = 460;
        preview.DetachedFromVisualTree += (_, _) =>
        {
            tray.ShowInTray = false;
            tray.Dispose();
        };

        return DemoUi.Build(
            preview,
            tray,
            [("TooltipText", "托盘"), ("ShowInTray", "托盘")],
            DemoUi.Hint("演示页不默认常驻托盘，避免干扰；离开页面自动移除。"),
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

    private static Bitmap RenderSymbol(Symbol symbol, int size)
    {
        var icon = new Fui.SymbolIcon { Symbol = symbol, IconSize = size, Foreground = Brushes.DodgerBlue };
        icon.Measure(new Size(size, size));
        icon.Arrange(new Rect(0, 0, size, size));
        var bitmap = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96, 96));
        bitmap.Render(icon);
        return bitmap;
    }

    private static void OpenSampleWindow(Control anchor, Fui.WindowBackdropType backdrop)
    {
        var titleBar = new Fui.TitleBar { Title = "App", Icon = Symbol.Home };
        DockPanel.SetDock(titleBar, Dock.Top);
        var window = new Fui.FluentWindow
        {
            Title = "FluentWindow 示例",
            Width = 480,
            Height = 320,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            WindowBackdropType = backdrop,
            Content = new DockPanel
            {
                Children =
                {
                    titleBar,
                    new Fui.TextBlock
                    {
                        Text = $"WindowBackdropType = {backdrop}",
                        FontTypography = FontTypography.Subtitle,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            }
        };
        if (backdrop == Fui.WindowBackdropType.None)
            window.Bind(Window.BackgroundProperty, window.GetResourceObservable("BackgroundBrush"));

        if (TopLevel.GetTopLevel(anchor) is Window owner)
            window.Show(owner);
        else
            window.Show();
    }
}
