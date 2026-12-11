using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Theme;

namespace FlyScreen.Ui.Themes;

/// <summary>运行时主题切换，对标 WPF-UI ApplicationThemeManager。</summary>
public static class ThemeService
{
    static ThemeService() => FocusAssist.Install();

    public static ApplicationTheme Current { get; private set; } = ApplicationTheme.Light;

    /// <summary>全局壁纸图（背景图主题下 FluentWindow 默认使用）。</summary>
    public static ImageSource? WallpaperImage { get; private set; }

    /// <summary>壁纸模式下布局衬底透明度（写入各 FluentWindow.SurfaceOpacity）。</summary>
    public static double SurfaceOpacity { get; private set; } = 0.72;

    public static event EventHandler<ApplicationTheme>? Changed;

    /// <summary>
    /// 仅同步 <see cref="Current"/>（如 ThemesDictionary 已通过 XAML 装入色板时），不重写资源。
    /// </summary>
    public static void SyncCurrent(ApplicationTheme theme)
    {
        if (Current == theme)
            return;
        Current = theme;
        if (Application.Current?.Resources is { } appRes)
        {
            var tokens = ThemePalette.Get(theme);
            appRes["Theme.SupportsWallpaper"] = tokens.SupportsWallpaper;
            appRes["Theme.IsWallpaper"] = theme == ApplicationTheme.Wallpaper;
        }
    }

    public static void Apply(ApplicationTheme theme, FrameworkElement? root = null)
    {
        Current = theme;
        WpfDialogTheme.ActiveTheme = theme;
        var tokens = ThemePalette.Get(theme);
        var map = ThemePalette.ToColorMap(theme, SurfaceOpacity);
        ApplyMaps(map, root);

        foreach (var dict in EnumerateThemeDictionaries(root).OfType<ThemesDictionary>())
            dict.Theme = theme;

        // 写入应用级标志，供样式/浮层绑定
        if (Application.Current?.Resources is { } appRes)
        {
            appRes["Theme.SupportsWallpaper"] = tokens.SupportsWallpaper;
            appRes["Theme.IsWallpaper"] = theme == ApplicationTheme.Wallpaper;
            appRes[WpfDialogTheme.ThemeIdResourceKey] = theme.ToString();
            IconResources.RegisterToApplication();
        }

        RefreshWindows();
        Changed?.Invoke(null, theme);
    }

    /// <summary>按当前壁纸亮度与透明度重写文字等高对比色（不改 SurfaceOpacity）。</summary>
    public static void RefreshContrast(FrameworkElement? root = null)
    {
        if (Current != ApplicationTheme.Wallpaper)
            return;
        ApplyMaps(ThemePalette.ToColorMap(Current, SurfaceOpacity), root);
        RefreshWindows();
        Changed?.Invoke(null, Current);
    }

    /// <summary>设置全局壁纸；在 Wallpaper 主题下立即刷新窗体与文字对比度。</summary>
    public static void SetWallpaper(ImageSource? image)
    {
        WallpaperImage = image;
        WallpaperContrast.SetWallpaperLuminance(SampleLuminance(image as BitmapSource));
        if (Current == ApplicationTheme.Wallpaper)
            RefreshContrast();
        else
            RefreshWindows();
    }

    public static void SetWallpaper(Uri uri) =>
        SetWallpaper(new BitmapImage(uri));

    public static void SetWallpaper(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
        {
            WallpaperContrast.Clear();
            SetWallpaper((ImageSource?)null);
            return;
        }

        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.UriSource = new Uri(path, UriKind.Absolute);
        bmp.EndInit();
        bmp.Freeze();
        SetWallpaper(bmp);
    }

    public static void SetSurfaceOpacity(double opacity)
    {
        SurfaceOpacity = Math.Clamp(opacity, 0, 1);
        if (Application.Current is null) return;
        foreach (Window window in Application.Current.Windows)
        {
            if (window is FluentWindow fluent)
                fluent.SurfaceOpacity = SurfaceOpacity;
        }

        // 透明度影响有效背景亮度 → 重算文字高对比，不改动用户设定的透明度值
        if (Current == ApplicationTheme.Wallpaper)
            RefreshContrast();
    }

    public static void Toggle(FrameworkElement? root = null)
    {
        var next = Current switch
        {
            ApplicationTheme.Light => ApplicationTheme.Dark,
            ApplicationTheme.Dark => ApplicationTheme.Wallpaper,
            _ => ApplicationTheme.Light
        };
        Apply(next, root);
    }

    private static void ApplyMaps(IReadOnlyDictionary<string, string> map, FrameworkElement? root)
    {
        foreach (var dict in EnumerateThemeDictionaries(root))
        {
            ApplyColors(dict, map);
            ApplyLegacyAliases(dict, map);
        }
    }

    private static void RefreshWindows()
    {
        if (Application.Current is null) return;
        foreach (Window window in Application.Current.Windows)
        {
            if (window is FluentWindow fluent)
            {
                fluent.SurfaceOpacity = SurfaceOpacity;
                fluent.ApplyThemeChrome(Current, WallpaperImage);
            }
            else
            {
                var map = ThemePalette.ToColorMap(Current, SurfaceOpacity);
                window.Background = Current == ApplicationTheme.Wallpaper && WallpaperImage is not null
                    ? Brushes.Transparent
                    : BrushFrom(map["Background"]);
            }
        }
    }

    /// <summary>缩略采样壁纸平均亮度（BT.709）。</summary>
    private static double? SampleLuminance(BitmapSource? source)
    {
        if (source is null)
            return null;
        try
        {
            BitmapSource bmp = source;
            if (source.PixelWidth > 64 || source.PixelHeight > 64)
            {
                var scale = 64.0 / Math.Max(source.PixelWidth, source.PixelHeight);
                bmp = new TransformedBitmap(source, new ScaleTransform(scale, scale));
            }

            var converted = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0);
            var w = converted.PixelWidth;
            var h = converted.PixelHeight;
            if (w <= 0 || h <= 0) return null;
            var stride = w * 4;
            var pixels = new byte[h * stride];
            converted.CopyPixels(pixels, stride, 0);
            return WallpaperContrast.FromBgra32(pixels, w * h);
        }
        catch
        {
            return null;
        }
    }

    private static IEnumerable<ResourceDictionary> EnumerateThemeDictionaries(FrameworkElement? root)
    {
        if (Application.Current?.Resources is { } app)
            foreach (var d in Walk(app))
                yield return d;

        if (root?.Resources is { } local)
            foreach (var d in Walk(local))
                yield return d;
    }

    private static IEnumerable<ResourceDictionary> Walk(ResourceDictionary dict)
    {
        yield return dict;
        foreach (var child in dict.MergedDictionaries)
        foreach (var nested in Walk(child))
            yield return nested;
    }

    private static void ApplyColors(ResourceDictionary dict, IReadOnlyDictionary<string, string> map)
    {
        foreach (var (key, hex) in map)
        {
            var colorKey = key.EndsWith("Color", StringComparison.Ordinal) ? key : key + "Color";
            var brushKey = key.EndsWith("Brush", StringComparison.Ordinal) ? key : key + "Brush";
            var color = (Color)ColorConverter.ConvertFromString(hex)!;

            if (dict.Contains(colorKey))
                dict[colorKey] = color;
            if (dict.Contains(brushKey))
            {
                if (dict[brushKey] is SolidColorBrush { IsFrozen: false } mutable)
                    mutable.Color = color;
                else
                    dict[brushKey] = new SolidColorBrush(color);
            }
        }
    }

    /// <summary>写入现网同名色键（Blue / CardBg / …），无 Brush 后缀。</summary>
    private static void ApplyLegacyAliases(ResourceDictionary dict, IReadOnlyDictionary<string, string> map)
    {
        foreach (var key in ThemePalette.LegacyColorKeys)
        {
            if (!map.TryGetValue(key, out var hex))
                continue;
            var color = (Color)ColorConverter.ConvertFromString(hex)!;
            if (dict.Contains(key) && dict[key] is SolidColorBrush { IsFrozen: false } mutable)
                mutable.Color = color;
            else
                dict[key] = new SolidColorBrush(color);
        }
    }

    private static SolidColorBrush BrushFrom(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex)!);
}
