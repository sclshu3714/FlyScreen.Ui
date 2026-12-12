using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Maui;
using MauiTitleBar = Microsoft.Maui.Controls.TitleBar;

namespace FlyScreen.Ui.Gallery.Maui;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        ThemeService.Apply(ApplicationTheme.Light, ThemeResources.Apply);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // 扩展客户区下的唯一标题栏（与系统按钮同色，避免左右两色块）
        var (bg, fg, _) = ResolveInitialChrome();
        var window = new Window(new MainPage())
        {
            Title = "FlyScreen.Ui Gallery",
            TitleBar = CreateAppTitleBar(bg, fg)
        };
        return window;
    }

    private static (Color Bg, Color Fg, bool PreferLight) ResolveInitialChrome()
    {
#if WINDOWS
        return GalleryWindowChrome.ResolveThemeChrome();
#else
        return (Colors.White, Colors.Black, false);
#endif
    }

    private static MauiTitleBar CreateAppTitleBar(Color bg, Color fg)
    {
        View? icon = null;
#if WINDOWS
        var png = Path.Combine(AppContext.BaseDirectory,
            "appiconLogo.altform-unplated_targetsize-16.png");
        if (!File.Exists(png))
            png = Path.Combine(AppContext.BaseDirectory,
                "appiconLogo.altform-unplated_targetsize-32.png");
        if (File.Exists(png))
        {
            icon = new Image
            {
                Source = ImageSource.FromFile(png),
                WidthRequest = 16,
                HeightRequest = 16,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(8, 0, 4, 0)
            };
        }
#endif
        icon ??= new BoxView
        {
            Color = Color.FromArgb("#2563EB"),
            WidthRequest = 16,
            HeightRequest = 16,
            CornerRadius = 3,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(8, 0, 4, 0)
        };

        return new MauiTitleBar
        {
            HeightRequest = 40,
            Title = "FlyScreen.Ui Gallery",
            BackgroundColor = bg,
            ForegroundColor = fg,
            LeadingContent = icon
        };
    }
}

/// <summary>Gallery 将主题色写入 Application.Resources。</summary>
public static class ThemeResources
{
    public static void Apply(IReadOnlyDictionary<string, string> map)
    {
        var app = Microsoft.Maui.Controls.Application.Current;
        if (app?.Resources is null) return;
        foreach (var (key, hex) in map)
        {
            var color = Color.FromArgb(hex);
            app.Resources[key] = color;
            app.Resources[$"{key}Brush"] = color;
        }
    }
}
