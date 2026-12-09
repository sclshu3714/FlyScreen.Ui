using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Avalonia.Controls;
using FlyScreen.Ui.Theme;
using Thickness = Avalonia.Thickness;
using CornerRadius = Avalonia.CornerRadius;

namespace FlyScreen.Ui.Avalonia;

/// <summary>Avalonia 主题服务：将 Core 令牌写入 Application 资源。</summary>
public static class ThemeService
{
    public static ApplicationTheme Current { get; private set; } = ApplicationTheme.Light;

    /// <summary>全局壁纸；背景图主题下由 Gallery / FluentWindow 消费。</summary>
    public static IImage? WallpaperImage { get; private set; }

    /// <summary>壁纸模式下布局衬底透明度（0–1）。</summary>
    public static double SurfaceOpacity { get; private set; } = 0.72;

    /// <summary>主题切换后触发；代码绘制的列表行需据此刷新刷子。</summary>
    public static event EventHandler<ApplicationTheme>? Changed;

    public static void Apply(ApplicationTheme theme, Application? app = null)
    {
        Current = theme;
        app ??= Application.Current;
        if (app is null) return;

        var tokens = ThemePalette.Get(theme);
        WriteColorResources(app, ThemePalette.ToColorMap(theme, SurfaceOpacity));

        AvaloniaIcon.RegisterToApplication();
        app.Resources["Space.Xs"] = ThemeMetrics.SpaceXs;
        app.Resources["Space.Sm"] = ThemeMetrics.SpaceSm;
        app.Resources["Space.Md"] = ThemeMetrics.SpaceMd;
        app.Resources["Space.Lg"] = ThemeMetrics.SpaceLg;
        app.Resources["Control.Height"] = ThemeMetrics.ControlHeight;
        app.Resources["Button.MinWidth"] = ThemeMetrics.ButtonMinWidth;

        WriteListAliases(app);

        app.Resources["PlaybackAccentBrush"] = new SolidColorBrush(Color.Parse("#00D4C8"));
        app.Resources["PlaybackTrackBgBrush"] = new SolidColorBrush(Color.Parse("#66FFFFFF"));

        app.Resources["CornerRadiusSmall"] = new CornerRadius(4);
        app.Resources["CornerRadiusMedium"] = new CornerRadius(8);
        app.Resources["ControlHeight"] = 34d;
        app.Resources["ListViewCellPadding"] = new Thickness(12, 8, 12, 8);

        app.Resources["Theme.SupportsWallpaper"] = tokens.SupportsWallpaper;
        app.RequestedThemeVariant = theme == ApplicationTheme.Dark
            ? ThemeVariant.Dark
            : ThemeVariant.Light;

        Changed?.Invoke(null, theme);
    }

    /// <summary>按壁纸亮度与透明度刷新文字高对比色。</summary>
    public static void RefreshContrast(Application? app = null)
    {
        if (Current != ApplicationTheme.Wallpaper)
            return;
        app ??= Application.Current;
        if (app is null) return;
        WriteColorResources(app, ThemePalette.ToColorMap(Current, SurfaceOpacity));
        WriteListAliases(app);
        Changed?.Invoke(null, Current);
    }

    public static void Toggle(Application? app = null)
    {
        var next = Current switch
        {
            ApplicationTheme.Light => ApplicationTheme.Dark,
            ApplicationTheme.Dark => ApplicationTheme.Wallpaper,
            _ => ApplicationTheme.Light
        };
        Apply(next, app);
    }

    public static void SetWallpaper(IImage? image)
    {
        WallpaperImage = image;
        WallpaperContrast.SetWallpaperLuminance(SampleLuminance(image as Bitmap));
        if (Current == ApplicationTheme.Wallpaper)
            RefreshContrast();
        else
            Changed?.Invoke(null, Current);
    }

    public static void SetWallpaper(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            WallpaperContrast.Clear();
            SetWallpaper((IImage?)null);
            return;
        }

        SetWallpaper(new Bitmap(path));
    }

    public static void SetSurfaceOpacity(double opacity)
    {
        SurfaceOpacity = Math.Clamp(opacity, 0, 1);
        if (Current == ApplicationTheme.Wallpaper)
            RefreshContrast();
        else
            Changed?.Invoke(null, Current);
    }

    private static void WriteColorResources(Application app, IReadOnlyDictionary<string, string> map)
    {
        foreach (var (key, hex) in map)
        {
            var brush = new SolidColorBrush(Color.Parse(hex));
            app.Resources[$"{key}Brush"] = brush;
            app.Resources[key] = brush;
        }
    }

    private static void WriteListAliases(Application app)
    {
        void Alias(string name, string sourceKey)
        {
            if (app.Resources.TryGetValue($"{sourceKey}Brush", out var b) && b is IBrush brush)
                app.Resources[name] = brush;
        }

        Alias("ListViewHeaderBackgroundBrush", "Layer");
        Alias("ListViewHeaderHoverBrush", "ControlFillHover");
        Alias("ListViewRowHoverBrush", "ControlFillHover");
        Alias("ListViewRowSelectedBrush", "AccentLight");
        Alias("ListViewGridLineBrush", "StrokeSecondary");
        Alias("ListViewHeaderForegroundBrush", "TextPrimary");

        Alias("TabViewStripBackgroundBrush", "Background");
        Alias("TabViewContentBackgroundBrush", "CardBackground");
        Alias("TabViewItemInactiveBrush", "ControlFillPressed");
        Alias("TabViewItemActiveBrush", "CardBackground");
        Alias("TabViewItemHoverBrush", "ControlFillHover");
        Alias("TabViewSeparatorBrush", "StrokeSecondary");
        Alias("TabViewChromeHoverBrush", "ControlFillHover");
        Alias("TabViewIconBrush", "TextSecondary");
        Alias("TabViewHeaderForegroundBrush", "TextPrimary");
        Alias("TabViewCloseHoverBrush", "ControlFillPressed");
    }

    private static double? SampleLuminance(Bitmap? bitmap)
    {
        if (bitmap is null) return null;
        try
        {
            var src = bitmap;
            Bitmap? scaled = null;
            if (bitmap.PixelSize.Width > 64 || bitmap.PixelSize.Height > 64)
            {
                var scale = 64.0 / Math.Max(bitmap.PixelSize.Width, bitmap.PixelSize.Height);
                var w = Math.Max(1, (int)(bitmap.PixelSize.Width * scale));
                var h = Math.Max(1, (int)(bitmap.PixelSize.Height * scale));
                scaled = bitmap.CreateScaledBitmap(new PixelSize(w, h));
                src = scaled;
            }

            var pw = src.PixelSize.Width;
            var ph = src.PixelSize.Height;
            if (pw <= 0 || ph <= 0) return null;
            var stride = pw * 4;
            var pixels = new byte[ph * stride];
            var handle = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
            try
            {
                src.CopyPixels(new global::Avalonia.PixelRect(0, 0, pw, ph), handle.AddrOfPinnedObject(), pixels.Length, stride);
            }
            finally
            {
                handle.Free();
                scaled?.Dispose();
            }

            return WallpaperContrast.FromBgra32(pixels, pw * ph);
        }
        catch
        {
            return null;
        }
    }
}
