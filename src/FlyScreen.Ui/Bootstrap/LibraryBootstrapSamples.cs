namespace FlyScreen.Ui.Bootstrap;

/// <summary>
/// 新项目启用 FlyScreen.Ui 的完整可复制片段（控件 / 主题 / 图标随对应端程序集一并引入）。
/// Gallery「帮助」与「启用」演示直接展示这些内容。
/// </summary>
public static class LibraryBootstrapSamples
{
    public static IReadOnlyList<BootstrapSnippet> ForWpf { get; } =
    [
        new("1. 工程引用 (.csproj)", "csproj", WpfCsproj),
        new("2. App.xaml（主题 + 控件 + 图标）", "App.xaml", WpfAppXaml),
        new("3. 主窗口 (FluentWindow)", "MainWindow.xaml", WpfMainWindowXaml),
        new("4. 主题切换 (C#)", "Theme", WpfThemeCs),
        new("5. 页面控件示例", "Page", WpfPageSample)
    ];

    public static IReadOnlyList<BootstrapSnippet> ForMaui { get; } =
    [
        new("1. 工程引用 (.csproj)", "csproj", MauiCsproj),
        new("2. MauiProgram.cs", "MauiProgram.cs", MauiProgramCs),
        new("3. App 启动主题", "App.xaml.cs", MauiAppCs),
        new("4. 主题色写入 Resources", "ThemeResources", MauiThemeResourcesCs),
        new("5. 页面控件示例", "Page", MauiPageSample)
    ];

    public static IReadOnlyList<BootstrapSnippet> ForAvalonia { get; } =
    [
        new("1. 工程引用 (.csproj)", "csproj", AvaloniaCsproj),
        new("2. App.axaml（Fluent + Controls）", "App.axaml", AvaloniaAppAxaml),
        new("3. App 启动主题", "App.axaml.cs", AvaloniaAppCs),
        new("4. 主窗口 (FluentWindow)", "MainWindow.axaml", AvaloniaMainWindowAxaml),
        new("5. 主题切换 (C#)", "Theme", AvaloniaThemeCs)
    ];

    public const string WpfCsproj =
        """
        <ItemGroup>
          <!-- 引用 WPF 实现即可：传递引入 FlyScreen.Ui（主题令牌）与 FlyScreen.Ui.Icons（图标库） -->
          <ProjectReference Include="..\path\to\FlyScreen.Ui.Wpf\FlyScreen.Ui.Wpf.csproj" />
          <!-- 发布后也可：
          <PackageReference Include="FlyScreen.Ui.Wpf" Version="*" />
          -->
        </ItemGroup>
        """;

    public const string WpfAppXaml =
        """
        <Application x:Class="MyApp.App"
                     xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     xmlns:ui="clr-namespace:FlyScreen.Ui.Themes;assembly=FlyScreen.Ui.Wpf"
                     StartupUri="MainWindow.xaml">
          <Application.Resources>
            <ResourceDictionary>
              <ResourceDictionary.MergedDictionaries>
                <!-- Light / Dark / Wallpaper；一并注册图标资源 -->
                <ui:ThemesDictionary Theme="Light"/>
                <!-- 全部控件默认样式 -->
                <ui:ControlsDictionary/>
              </ResourceDictionary.MergedDictionaries>
            </ResourceDictionary>
          </Application.Resources>
        </Application>
        """;

    public const string WpfMainWindowXaml =
        """
        <ui:FluentWindow x:Class="MyApp.MainWindow"
                         xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:ui="clr-namespace:FlyScreen.Ui.Controls;assembly=FlyScreen.Ui.Wpf"
                         Title="MyApp"
                         Width="1100" Height="720"
                         WindowBackdropType="Mica"
                         ExtendsContentIntoTitleBar="True">
          <DockPanel>
            <ui:TitleBar DockPanel.Dock="Top" Title="MyApp">
              <ui:TitleBar.Icon>
                <ui:SymbolIcon Symbol="Home" FontSize="16"/>
              </ui:TitleBar.Icon>
            </ui:TitleBar>
            <ui:Button Content="Hello FlyScreen.Ui"
                       Appearance="Primary"
                       HorizontalAlignment="Center"
                       VerticalAlignment="Center"
                       Icon="{ui:SymbolIcon Save}"/>
          </DockPanel>
        </ui:FluentWindow>
        """;

    public const string WpfThemeCs =
        """
        using FlyScreen.Ui.Appearance;
        using FlyScreen.Ui.Themes; // ThemeService（WPF）

        // 启动时（若 App.xaml 已装 ThemesDictionary，可只 Sync；完整切换用 Apply）
        ThemeService.Apply(ApplicationTheme.Light, Application.Current);

        // 运行时循环：浅色 → 深色 → 壁纸
        ThemeService.Toggle(Application.Current);

        // 壁纸主题
        ThemeService.SetWallpaper(@"D:\wallpapers\bg.jpg");
        ThemeService.Apply(ApplicationTheme.Wallpaper, Application.Current);
        """;

    public const string WpfPageSample =
        """
        <!-- 任意 UserControl / Page：xmlns:ui 指向控件命名空间即可使用全部控件 -->
        <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     xmlns:ui="clr-namespace:FlyScreen.Ui.Controls;assembly=FlyScreen.Ui.Wpf"
                     xmlns:icons="clr-namespace:FlyScreen.Ui.Icons;assembly=FlyScreen.Ui.Icons">
          <StackPanel Margin="24">
            <ui:TextBlock Text="标题" FontTypography="Subtitle"/>
            <ui:TextBox PlaceholderText="邮箱"
                        IsValidationEnabled="True"
                        ValidationKind="Email"
                        Width="280" Margin="0,8,0,0"/>
            <ui:SymbolIcon Symbol="{x:Static icons:Symbol.Search}" FontSize="20" Margin="0,12,0,0"/>
            <ui:Button Content="提交" Appearance="Primary" Margin="0,12,0,0"/>
          </StackPanel>
        </UserControl>
        """;

    public const string MauiCsproj =
        """
        <ItemGroup>
          <ProjectReference Include="..\path\to\FlyScreen.Ui.Maui\FlyScreen.Ui.Maui.csproj" />
          <!-- Icons 已由 Maui 工程传递引用；显式引用亦可 -->
          <ProjectReference Include="..\path\to\FlyScreen.Ui.Icons\FlyScreen.Ui.Icons.csproj" />
        </ItemGroup>
        """;

    public const string MauiProgramCs =
        """
        using FlyScreen.Ui.Maui.Controls;

        public static class MauiProgram
        {
            public static MauiApp CreateMauiApp()
            {
                var builder = MauiApp.CreateBuilder();
                builder
                    .UseMauiApp<App>()
                    .UseFlyScreenInputHandlers(); // 输入控件平台挂接
                return builder.Build();
            }
        }
        """;

    public const string MauiAppCs =
        """
        using FlyScreen.Ui.Appearance;
        using FlyScreen.Ui.Maui;

        public partial class App : Application
        {
            public App()
            {
                InitializeComponent();
                // 将主题色板写入 Application.Resources（控件读 ThemeColors / *Brush）
                ThemeService.Apply(ApplicationTheme.Light, ThemeResources.Apply);
            }
        }

        // 将色板写入 MAUI Resources（可放在 App.xaml.cs 同文件）
        internal static class ThemeResources
        {
            public static void Apply(IReadOnlyDictionary<string, string> map)
            {
                var app = Application.Current;
                if (app?.Resources is null) return;
                foreach (var (key, hex) in map)
                {
                    var color = Color.FromArgb(hex);
                    app.Resources[key] = color;
                    app.Resources[$"{key}Brush"] = color;
                }
            }
        }
        """;

    public const string MauiThemeResourcesCs =
        """
        using FlyScreen.Ui.Appearance;
        using FlyScreen.Ui.Maui;

        // 切换主题（需传入写入 Resources 的回调）
        ThemeService.Apply(ApplicationTheme.Dark, ThemeResources.Apply);
        ThemeService.Toggle(ThemeResources.Apply);
        """;

    public const string MauiPageSample =
        """
        using FlyScreen.Ui.Appearance;
        using FlyScreen.Ui.Icons;
        using FlyScreen.Ui.Validation;
        using Fui = FlyScreen.Ui.Maui.Controls;

        var page = new ContentPage
        {
            Content = new VerticalStackLayout
            {
                Padding = 24,
                Children =
                {
                    new Fui.TextBlock { Text = "标题", FontTypography = FlyScreen.Ui.Typography.FontTypography.Subtitle },
                    new Fui.TextBox
                    {
                        PlaceholderText = "邮箱",
                        IsValidationEnabled = true,
                        ValidationKind = InputValidationKind.Email,
                        WidthRequest = 280
                    },
                    new Fui.SymbolIcon(Symbol.Search) { IconSize = 20 },
                    new Fui.Button
                    {
                        Text = "提交",
                        Appearance = ControlAppearance.Primary,
                        Icon = new Fui.SymbolIcon(Symbol.Save) { IconSize = 16 }
                    }
                }
            }
        };
        """;

    public const string AvaloniaCsproj =
        """
        <ItemGroup>
          <PackageReference Include="Avalonia" Version="11.3.*" />
          <PackageReference Include="Avalonia.Desktop" Version="11.3.*" />
          <PackageReference Include="Avalonia.Themes.Fluent" Version="11.3.*" />
          <ProjectReference Include="..\path\to\FlyScreen.Ui.Avalonia\FlyScreen.Ui.Avalonia.csproj" />
          <!-- 传递引入 FlyScreen.Ui + FlyScreen.Ui.Icons -->
        </ItemGroup>
        """;

    public const string AvaloniaAppAxaml =
        """
        <Application xmlns="https://github.com/avaloniaui"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     xmlns:themes="clr-namespace:FlyScreen.Ui.Avalonia.Themes;assembly=FlyScreen.Ui.Avalonia"
                     x:Class="MyApp.App"
                     RequestedThemeVariant="Light">
          <Application.Styles>
            <FluentTheme />
            <!-- 全部控件 ControlTheme / 样式 -->
            <themes:ControlsDictionary />
          </Application.Styles>
        </Application>
        """;

    public const string AvaloniaAppCs =
        """
        using Avalonia;
        using Avalonia.Controls.ApplicationLifetimes;
        using Avalonia.Markup.Xaml;
        using FlyScreen.Ui.Appearance;
        using FlyScreen.Ui.Avalonia;

        public partial class App : Application
        {
            public override void Initialize()
            {
                AvaloniaXamlLoader.Load(this);
                ThemeService.Apply(ApplicationTheme.Light, this);
            }

            public override void OnFrameworkInitializationCompleted()
            {
                if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                    desktop.MainWindow = new MainWindow();
                base.OnFrameworkInitializationCompleted();
            }
        }
        """;

    public const string AvaloniaMainWindowAxaml =
        """
        <ui:FluentWindow xmlns="https://github.com/avaloniaui"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:ui="clr-namespace:FlyScreen.Ui.Avalonia.Controls;assembly=FlyScreen.Ui.Avalonia"
                         x:Class="MyApp.MainWindow"
                         Title="MyApp"
                         Width="1100" Height="720"
                         WindowBackdropType="Mica"
                         ExtendsContentIntoTitleBar="True">
          <DockPanel>
            <ui:TitleBar DockPanel.Dock="Top" Title="MyApp">
              <ui:TitleBar.Icon>
                <ui:SymbolIcon Symbol="Home" IconSize="16"/>
              </ui:TitleBar.Icon>
            </ui:TitleBar>
            <ui:Button Content="Hello FlyScreen.Ui"
                       Appearance="Primary"
                       HorizontalAlignment="Center"
                       VerticalAlignment="Center"/>
          </DockPanel>
        </ui:FluentWindow>
        """;

    public const string AvaloniaThemeCs =
        """
        using FlyScreen.Ui.Appearance;
        using FlyScreen.Ui.Avalonia;

        ThemeService.Apply(ApplicationTheme.Dark, Application.Current);
        ThemeService.Toggle(Application.Current);
        """;
}

/// <param name="Title">属性面板中显示的步骤名。</param>
/// <param name="Key">短键。</param>
/// <param name="Content">完整可复制文本。</param>
public readonly record struct BootstrapSnippet(string Title, string Key, string Content);
