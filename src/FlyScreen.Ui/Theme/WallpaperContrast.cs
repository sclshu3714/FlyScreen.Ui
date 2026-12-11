using FlyScreen.Ui.Appearance;

namespace FlyScreen.Ui.Theme;

/// <summary>
/// 壁纸主题文字高对比度：按壁纸亮度与布局透明度估算有效背景，切换深/浅文字色。
/// 不修改用户设定的 <c>SurfaceOpacity</c>，只改编文字相关色键。
/// </summary>
public static class WallpaperContrast
{
    /// <summary>壁纸平均相对亮度 0–1；null 表示未采样。</summary>
    public static double? WallpaperLuminance { get; private set; }

    /// <summary>有效背景亮度低于此值时使用浅色字（高对比）。</summary>
    public const double LightTextThreshold = 0.52;

    /// <summary>
    /// Wallpaper 色板 Background（#4DF7F8FA）的固有 Alpha。
    /// FluentWindow 再乘 SurfaceOpacity，故透出壁纸的比例较高。
    /// </summary>
    public const double WallpaperSurfaceBaseAlpha = 0x4D / 255.0;

    public static void SetWallpaperLuminance(double? luminance) =>
        WallpaperLuminance = luminance is null ? null : Math.Clamp(luminance.Value, 0, 1);

    public static void Clear() => WallpaperLuminance = null;

    /// <summary>由 BGRA32 像素缓冲计算平均相对亮度（BT.709）。</summary>
    public static double FromBgra32(ReadOnlySpan<byte> pixels, int pixelCount)
    {
        if (pixelCount <= 0 || pixels.Length < pixelCount * 4)
            return 0.5;

        double sum = 0;
        var n = 0;
        for (var i = 0; i + 3 < pixels.Length && n < pixelCount; i += 4, n++)
        {
            var b = pixels[i] / 255.0;
            var g = pixels[i + 1] / 255.0;
            var r = pixels[i + 2] / 255.0;
            var a = pixels[i + 3] / 255.0;
            // 半透明像素按白底合成后再算亮度，避免透明区拉低均值
            r = r * a + (1 - a);
            g = g * a + (1 - a);
            b = b * a + (1 - a);
            sum += 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        return n == 0 ? 0.5 : sum / n;
    }

    /// <summary>
    /// 估算半透明浅色衬底下的有效背景亮度。
    /// coverage ≈ WallpaperBackgroundAlpha × SurfaceOpacity。
    /// </summary>
    public static double EstimateEffectiveLuminance(double wallpaperLuminance, double surfaceOpacity)
    {
        var coverage = Math.Clamp(WallpaperSurfaceBaseAlpha * Math.Clamp(surfaceOpacity, 0, 1), 0, 1);
        const double surfaceLuminance = 0.97; // 近白 Layer/Background
        return wallpaperLuminance * (1 - coverage) + surfaceLuminance * coverage;
    }

    public static bool PreferLightText(double? wallpaperLuminance, double surfaceOpacity)
    {
        if (wallpaperLuminance is null)
            return false;
        return EstimateEffectiveLuminance(wallpaperLuminance.Value, surfaceOpacity) < LightTextThreshold;
    }

    /// <summary>在色板 map 上覆写文字与控件衬底（浅字必须配深色半透明控件，避免白字压白底）。</summary>
    public static IReadOnlyDictionary<string, string> ApplyToColorMap(
        IReadOnlyDictionary<string, string> map,
        ApplicationTheme theme,
        double surfaceOpacity)
    {
        if (theme != ApplicationTheme.Wallpaper || !PreferLightText(WallpaperLuminance, surfaceOpacity))
            return map;

        var dark = ThemePalette.Dark;
        // 深色半透明表面：文字用 Dark 色；控件/侧栏底改为深色 ARGB，避免「浅字 + 浅控件」
        var result = new Dictionary<string, string>(map, StringComparer.Ordinal)
        {
            ["TextPrimary"] = dark.TextPrimary,
            ["TextSecondary"] = dark.TextSecondary,
            ["TextDisabled"] = dark.TextDisabled,
            ["Text"] = dark.TextPrimary,
            ["Muted"] = dark.TextSecondary,
            ["Placeholder"] = dark.TextDisabled,
            ["Icon"] = dark.Icon,
            ["IconHover"] = dark.IconHover,
            ["IconActive"] = dark.IconActive,
            ["StrokePrimary"] = "#94A3B8",
            ["StrokeSecondary"] = "#64748B",
            ["ControlStroke"] = "#94A3B8",
            ["Line"] = "#64748B",
            ["ControlBorder"] = "#94A3B8",
            // 大面积 / 控件衬底：深色半透明（Alpha 保留壁纸透出，RGB 用 Dark）
            ["Background"] = "#B30F172A",
            ["BackgroundAlt"] = "#99111827",
            ["Layer"] = "#B31E293B",
            ["LayerAlt"] = "#99111827",
            ["CardBackground"] = "#CC1E293B",
            ["FillPrimary"] = "#E61E293B",
            ["FillSecondary"] = "#D9334155",
            ["FillTertiary"] = "#CC475569",
            ["FillDisabled"] = "#99111827",
            ["ControlFill"] = "#E61E293B",
            ["ControlFillHover"] = "#F0334155",
            ["ControlFillPressed"] = "#D9243447",
            ["AccentLight"] = "#CC1E3A5F",
            ["PopupBackground"] = "#1E293B",
            ["WinBg"] = "#B30F172A",
            ["CardBg"] = "#CC1E293B",
            ["PaneBg"] = "#99111827",
            ["SubtleBg"] = "#D9334155",
            ["ControlBg"] = "#E61E293B",
            ["ControlHover"] = "#F0334155",
            ["PopupBg"] = "#1E293B",
            ["ListBg"] = "#99111827",
            ["BlueSoft"] = "#CC1E3A5F"
        };
        return result;
    }
}
