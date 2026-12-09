using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Theme;
using SkiaSharp;

namespace FlyScreen.Ui.Maui;

/// <summary>
/// MAUI 主题服务。宿主将 <see cref="GetColorMap"/> 写入 Application.Resources（Color）。
/// </summary>
public static class ThemeService
{
    public static ApplicationTheme Current { get; private set; } = ApplicationTheme.Light;

    /// <summary>全局壁纸；背景图主题下由 Gallery / FluentWindow 消费。</summary>
    public static ImageSource? WallpaperImage { get; private set; }

    /// <summary>壁纸模式下布局衬底透明度（0–1，对标 WPF FluentWindow.SurfaceOpacity）。</summary>
    public static double SurfaceOpacity { get; private set; } = 0.72;

    private static Action<IReadOnlyDictionary<string, string>>? _applyToResources;

    public static event EventHandler<ApplicationTheme>? Changed;

    public static IReadOnlyDictionary<string, string> GetColorMap(ApplicationTheme? theme = null) =>
        ThemePalette.ToColorMap(theme ?? Current, SurfaceOpacity);

    /// <summary>弹层页写入实心 ForDialog 色板（<see cref="Controls.DialogShell.PrepareOverlayPage"/> 等）。</summary>
    public static void ApplyForDialogColors(Page page, ApplicationTheme? theme = null, bool useWallpaper = false)
    {
        ArgumentNullException.ThrowIfNull(page);
        var map = ThemePalette.ToColorMap(ThemePalette.ForDialog(theme ?? Current, useWallpaper));
        foreach (var (key, hex) in map)
            page.Resources[key] = Color.FromArgb(hex);
    }

    public static void Apply(ApplicationTheme theme, Action<IReadOnlyDictionary<string, string>> applyToResources)
    {
        Current = theme;
        _applyToResources = applyToResources;
        var map = GetColorMap(theme);
        applyToResources(map);
        ApplyListAliases(map);
        Changed?.Invoke(null, theme);
    }

    /// <summary>按壁纸亮度与透明度刷新文字高对比色。</summary>
    public static void RefreshContrast()
    {
        if (Current != ApplicationTheme.Wallpaper || _applyToResources is null)
            return;
        var map = GetColorMap(Current);
        _applyToResources(map);
        ApplyListAliases(map);
        Changed?.Invoke(null, Current);
    }

    public static void Toggle(Action<IReadOnlyDictionary<string, string>> applyToResources)
    {
        var next = Current switch
        {
            ApplicationTheme.Light => ApplicationTheme.Dark,
            ApplicationTheme.Dark => ApplicationTheme.Wallpaper,
            _ => ApplicationTheme.Light
        };
        Apply(next, applyToResources);
    }

    public static void SetWallpaper(ImageSource? image)
    {
        WallpaperImage = image;
        if (Current == ApplicationTheme.Wallpaper && _applyToResources is not null)
            RefreshContrast();
        else
            Changed?.Invoke(null, Current);
    }

    public static void SetWallpaper(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            WallpaperContrast.Clear();
            SetWallpaper((ImageSource?)null);
            return;
        }

        WallpaperContrast.SetWallpaperLuminance(SampleLuminanceFromFile(path));
        SetWallpaper(ImageSource.FromFile(path));
    }

    public static void SetSurfaceOpacity(double opacity)
    {
        SurfaceOpacity = Math.Clamp(opacity, 0, 1);
        if (Current == ApplicationTheme.Wallpaper)
            RefreshContrast();
        else
            Changed?.Invoke(null, Current);
    }

    private static double? SampleLuminanceFromFile(string path)
    {
        try
        {
            using var bmp = SKBitmap.Decode(path);
            if (bmp is null) return null;
            using var scaled = bmp.Resize(new SKImageInfo(48, 48), SKFilterQuality.Low) ?? bmp;
            var n = scaled.Width * scaled.Height;
            if (n <= 0) return null;
            var pixels = scaled.Pixels;
            var bgra = new byte[n * 4];
            for (var i = 0; i < n; i++)
            {
                var c = pixels[i];
                var o = i * 4;
                bgra[o] = c.Blue;
                bgra[o + 1] = c.Green;
                bgra[o + 2] = c.Red;
                bgra[o + 3] = c.Alpha;
            }

            return WallpaperContrast.FromBgra32(bgra, n);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>写入 ListView* 语义色（与 WPF / Avalonia 同名）。</summary>
    public static void ApplyListAliases(IReadOnlyDictionary<string, string> map)
    {
        var app = Application.Current;
        if (app?.Resources is null) return;

        void Alias(string name, string sourceKey)
        {
            if (!map.TryGetValue(sourceKey, out var hex)) return;
            var color = Color.FromArgb(hex);
            app.Resources[name] = color;
            app.Resources[$"{name}Brush"] = color;
        }

        Alias("ListViewHeaderBackground", "Layer");
        Alias("ListViewHeaderHover", "ControlFillHover");
        Alias("ListViewRowHover", "ControlFillHover");
        Alias("ListViewRowSelected", "AccentLight");
        Alias("ListViewGridLine", "StrokeSecondary");
        Alias("ListViewHeaderForeground", "TextPrimary");

        Alias("ListViewHeaderBackgroundBrush", "Layer");
        Alias("ListViewHeaderHoverBrush", "ControlFillHover");
        Alias("ListViewRowHoverBrush", "ControlFillHover");
        Alias("ListViewRowSelectedBrush", "AccentLight");
        Alias("ListViewGridLineBrush", "StrokeSecondary");
        Alias("ListViewHeaderForegroundBrush", "TextPrimary");

        Alias("TabViewStripBackground", "Background");
        Alias("TabViewContentBackground", "CardBackground");
        Alias("TabViewItemInactive", "ControlFillPressed");
        Alias("TabViewItemActive", "CardBackground");
        Alias("TabViewItemHover", "ControlFillHover");
        Alias("TabViewSeparator", "StrokeSecondary");
        Alias("TabViewChromeHover", "ControlFillHover");
        Alias("TabViewIcon", "TextSecondary");
        Alias("TabViewHeaderForeground", "TextPrimary");
        Alias("TabViewCloseHover", "ControlFillPressed");

        foreach (var key in ThemePalette.LegacyColorKeys)
        {
            if (!map.TryGetValue(key, out var hex)) continue;
            var color = Color.FromArgb(hex);
            app.Resources[key] = color;
            app.Resources[$"{key}Brush"] = color;
        }

        app.Resources["PlaybackAccent"] = Color.FromArgb("#00D4C8");
        app.Resources["PlaybackTrackBg"] = Color.FromArgb("#66FFFFFF");
    }
}
