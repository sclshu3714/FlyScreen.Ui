#if WINDOWS
using System.Runtime.InteropServices;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Theme;
using Microsoft.UI.Windowing;
using WinRT.Interop;
using WinColor = Windows.UI.Color;
using WinuiWindow = Microsoft.UI.Xaml.Window;
using AppTheme = FlyScreen.Ui.Appearance.ApplicationTheme;
using MauiTitleBar = Microsoft.Maui.Controls.TitleBar;

namespace FlyScreen.Ui.Gallery.Maui;

/// <summary>
/// 统一标题栏：扩展客户区 + 单一 Window.TitleBar，按钮区与标题区同色。
/// 非扩展模式下 DWM 标题区与 Caption 按钮区会各画各的，出现左右两色块。
/// </summary>
internal static class GalleryWindowChrome
{
    private static bool _iconApplied;
    private static bool _hooked;

    public static void Apply()
    {
        try
        {
            HookWindows();

            var (bgMaui, fgMaui, preferLight) = ResolveThemeChrome();
            var bg = ToWinColor(bgMaui);
            var fg = ToWinColor(fgMaui);
            var hover = preferLight
                ? WinColor.FromArgb(255, 51, 65, 85)
                : WinColor.FromArgb(255, 226, 232, 240);
            var pressed = preferLight
                ? WinColor.FromArgb(255, 30, 41, 59)
                : WinColor.FromArgb(255, 203, 213, 225);

            var app = Microsoft.Maui.Controls.Application.Current;
            if (app is null) return;

            foreach (var window in app.Windows)
            {
                SyncMauiTitleBar(window, bgMaui, fgMaui);
                ApplyToMauiWindow(window, bg, fg, hover, pressed);
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void HookWindows()
    {
        if (_hooked) return;
        var app = Microsoft.Maui.Controls.Application.Current;
        if (app is null) return;
        _hooked = true;
        foreach (var window in app.Windows)
            window.HandlerChanged += (_, _) => Apply();
    }

    /// <summary>解析与内容壳一致的不透明标题栏底/前景。</summary>
    public static (Color Bg, Color Fg, bool PreferLight) ResolveThemeChrome()
    {
        var wallpaper = ThemeService.Current == AppTheme.Wallpaper
            && ThemeService.WallpaperImage is not null;
        var preferLight = wallpaper
            ? WallpaperContrast.PreferLightText(
                WallpaperContrast.WallpaperLuminance,
                ThemeService.SurfaceOpacity)
            : ThemeService.Current == AppTheme.Dark;

        Color bg;
        Color fg;
        if (preferLight)
        {
            bg = ThemeColors.Get("Layer", Color.FromArgb("#1E293B"));
            bg = Color.FromRgb(bg.Red, bg.Green, bg.Blue);
            if (RelativeLuminance(bg) > 0.45)
                bg = Color.FromArgb("#1E293B");
            fg = ThemeColors.Get("TextPrimary", Colors.White);
            if (RelativeLuminance(fg) < 0.55)
                fg = Colors.White;
        }
        else
        {
            bg = ThemeColors.Get("Layer", Color.FromArgb("#FFFFFF"));
            bg = Color.FromRgb(bg.Red, bg.Green, bg.Blue);
            if (RelativeLuminance(bg) < 0.55)
                bg = Color.FromArgb("#FFFFFF");
            fg = ThemeColors.Get("TextPrimary", Colors.Black);
            if (RelativeLuminance(fg) > 0.45)
                fg = Color.FromArgb("#0F172A");
        }

        return (bg, fg, preferLight);
    }

    private static double RelativeLuminance(Color c) =>
        0.2126 * c.Red + 0.7152 * c.Green + 0.0722 * c.Blue;

    private static void SyncMauiTitleBar(Microsoft.Maui.Controls.Window window, Color bg, Color fg)
    {
        var titleBar = window.TitleBar as MauiTitleBar ?? EnsureTitleBar(window);
        titleBar.BackgroundColor = bg;
        titleBar.ForegroundColor = fg;
        if (titleBar.LeadingContent is Image img)
            img.Opacity = 1;
    }

    private static MauiTitleBar EnsureTitleBar(Microsoft.Maui.Controls.Window window)
    {
        var bar = new MauiTitleBar
        {
            HeightRequest = 40,
            Title = string.IsNullOrWhiteSpace(window.Title) ? "FlyScreen.Ui Gallery" : window.Title,
            LeadingContent = CreateTitleIcon()
        };
        window.TitleBar = bar;
        return bar;
    }

    private static View CreateTitleIcon()
    {
        var png = Path.Combine(AppContext.BaseDirectory,
            "appiconLogo.altform-unplated_targetsize-16.png");
        if (!File.Exists(png))
            png = Path.Combine(AppContext.BaseDirectory,
                "appiconLogo.altform-unplated_targetsize-32.png");
        if (File.Exists(png))
        {
            return new Image
            {
                Source = ImageSource.FromFile(png),
                WidthRequest = 16,
                HeightRequest = 16,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(8, 0, 4, 0)
            };
        }

        return new BoxView
        {
            Color = Color.FromArgb("#2563EB"),
            WidthRequest = 16,
            HeightRequest = 16,
            CornerRadius = 3,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(8, 0, 4, 0)
        };
    }

    private static void ApplyToMauiWindow(
        Microsoft.Maui.Controls.Window window, WinColor bg, WinColor fg, WinColor hover, WinColor pressed)
    {
        if (window.Handler?.PlatformView is not WinuiWindow native)
            return;

        // 扩展客户区：整条标题栏（含按钮区）由同一套颜色绘制，避免左右两色块
        native.SystemBackdrop = null;
        native.ExtendsContentIntoTitleBar = true;

        var hwnd = WindowNative.GetWindowHandle(native);
        DisableSystemBackdrop(hwnd);
        // 扩展模式下仍同步 DWM，减少闪白
        ApplyDwmColors(hwnd, bg, fg);
        EnsureIcon(hwnd);

        var id = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(id);
        EnsureAppWindowIcon(appWindow);

        if (!AppWindowTitleBar.IsCustomizationSupported())
            return;

        var bar = appWindow.TitleBar;
        // 标题拖拽区与按钮区必须同一不透明色
        bar.BackgroundColor = bg;
        bar.InactiveBackgroundColor = bg;
        bar.ForegroundColor = fg;
        bar.InactiveForegroundColor = fg;
        bar.ButtonBackgroundColor = bg;
        bar.ButtonInactiveBackgroundColor = bg;
        bar.ButtonForegroundColor = fg;
        bar.ButtonInactiveForegroundColor = fg;
        bar.ButtonHoverForegroundColor = fg;
        bar.ButtonPressedForegroundColor = fg;
        bar.ButtonHoverBackgroundColor = hover;
        bar.ButtonPressedBackgroundColor = pressed;
    }

    private static void DisableSystemBackdrop(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        uint disable = 1; // DWMSBT_DISABLE
        DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref disable, sizeof(uint));
    }

    private static void ApplyDwmColors(IntPtr hwnd, WinColor bg, WinColor fg)
    {
        if (hwnd == IntPtr.Zero) return;
        var caption = ToColorRef(bg);
        var text = ToColorRef(fg);
        DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref caption, sizeof(uint));
        DwmSetWindowAttribute(hwnd, DwmwaTextColor, ref text, sizeof(uint));
        DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref caption, sizeof(uint));
    }

    private static void EnsureAppWindowIcon(AppWindow appWindow)
    {
        try
        {
            var ico = FindIconPath();
            if (ico is null) return;
            appWindow.SetIcon(ico);
        }
        catch
        {
            // ignore
        }
    }

    private static void EnsureIcon(IntPtr hwnd)
    {
        if (_iconApplied || hwnd == IntPtr.Zero) return;
        try
        {
            var exe = Environment.ProcessPath
                ?? Path.Combine(AppContext.BaseDirectory, "FlyScreen.Ui.Gallery.Maui.exe");
            var big = NativeExtractIcon(IntPtr.Zero, exe, 0);
            var small = IntPtr.Zero;
            if (big == IntPtr.Zero)
            {
                var ico = FindIconPath();
                if (ico is not null)
                {
                    big = LoadImage(IntPtr.Zero, ico, ImageTypeIcon, 0, 0, LrLoadFromFile | LrDefaultSize);
                    small = LoadImage(IntPtr.Zero, ico, ImageTypeIcon, 16, 16, LrLoadFromFile);
                }
            }

            if (big == IntPtr.Zero)
            {
                var png = Path.Combine(AppContext.BaseDirectory,
                    "appiconLogo.altform-unplated_targetsize-32.png");
                if (File.Exists(png))
                    big = LoadIconFromPng(png, 32);
                var png16 = Path.Combine(AppContext.BaseDirectory,
                    "appiconLogo.altform-unplated_targetsize-16.png");
                if (File.Exists(png16))
                    small = LoadIconFromPng(png16, 16);
            }

            if (big != IntPtr.Zero)
            {
                SendMessage(hwnd, WmSetIcon, (IntPtr)IconBig, big);
                SendMessage(hwnd, WmSetIcon, (IntPtr)IconSmall, small != IntPtr.Zero ? small : big);
                _iconApplied = true;
            }
        }
        catch
        {
            // ignore
        }
    }

    private static string? FindIconPath()
    {
        foreach (var name in new[] { "appicon.ico", "appiconLogo.ico" })
        {
            var path = Path.Combine(AppContext.BaseDirectory, name);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    private static IntPtr LoadIconFromPng(string path, int size)
    {
        try
        {
            using var fs = File.OpenRead(path);
            using var bmp = System.Drawing.Image.FromStream(fs);
            using var sized = new System.Drawing.Bitmap(bmp, size, size);
            return sized.GetHicon();
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    private static WinColor ToWinColor(Color c) =>
        WinColor.FromArgb(
            255,
            (byte)(Math.Clamp(c.Red, 0, 1) * 255),
            (byte)(Math.Clamp(c.Green, 0, 1) * 255),
            (byte)(Math.Clamp(c.Blue, 0, 1) * 255));

    private static uint ToColorRef(WinColor c) =>
        (uint)(c.R | (c.G << 8) | (c.B << 16));

    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;
    private const int DwmwaSystemBackdropType = 38;
    private const int WmSetIcon = 0x0080;
    private const int IconSmall = 0;
    private const int IconBig = 1;
    private const uint ImageTypeIcon = 1;
    private const uint LrLoadFromFile = 0x0010;
    private const uint LrDefaultSize = 0x0040;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref uint value, int size);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadImage(IntPtr hInst, string name, uint type, int cx, int cy, uint fuLoad);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "ExtractIconW")]
    private static extern IntPtr NativeExtractIcon(IntPtr hInst, string path, int index);
}
#endif
