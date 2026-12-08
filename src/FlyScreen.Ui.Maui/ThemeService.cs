using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Theme;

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

    public static event EventHandler<ApplicationTheme>? Changed;

    public static IReadOnlyDictionary<string, string> GetColorMap(ApplicationTheme? theme = null) =>
        ThemePalette.ToColorMap(theme ?? Current);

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
        var map = GetColorMap(theme);
        applyToResources(map);
        ApplyListAliases(map);
        Changed?.Invoke(null, theme);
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
        Changed?.Invoke(null, Current);
    }

    public static void SetWallpaper(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            SetWallpaper((ImageSource?)null);
            return;
        }

        SetWallpaper(ImageSource.FromFile(path));
    }

    public static void SetSurfaceOpacity(double opacity)
    {
        SurfaceOpacity = Math.Clamp(opacity, 0, 1);
        Changed?.Invoke(null, Current);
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
