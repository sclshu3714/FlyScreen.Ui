#if WINDOWS
using Microsoft.UI.Windowing;
using WinRT.Interop;
using WinColor = Windows.UI.Color;

namespace FlyScreen.Ui.Gallery.Maui;

/// <summary>
/// 对标 FlyScreen MauiWindowChrome：壁纸主题下系统标题栏用半透明色，让壁纸透出。
/// </summary>
internal static class GalleryWindowChrome
{
    public static void Apply(bool translucent, Microsoft.Maui.Graphics.Color chrome, Microsoft.Maui.Graphics.Color foreground)
    {
        try
        {
            var app = Microsoft.Maui.Controls.Application.Current;
            if (app is null) return;

            foreach (var window in app.Windows)
            {
                if (window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window native)
                    continue;

                var hwnd = WindowNative.GetWindowHandle(native);
                var id = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
                var appWindow = AppWindow.GetFromWindowId(id);
                if (!AppWindowTitleBar.IsCustomizationSupported()) continue;

                PaintTitleBar(appWindow.TitleBar, translucent, chrome, foreground);
            }
        }
        catch
        {
            // ignore platform chrome failures
        }
    }

    private static void PaintTitleBar(
        AppWindowTitleBar bar,
        bool translucent,
        Microsoft.Maui.Graphics.Color chrome,
        Microsoft.Maui.Graphics.Color foreground)
    {
        // WinUI 标题栏忽略 alpha；半透明靠透明按钮底 + 页内 Maui TitleBar 半透明色透出壁纸。
        var bg = ToWinColor(chrome, forceOpaque: !translucent);
        var fg = ToWinColor(foreground, forceOpaque: true);
        var hover = translucent
            ? WinColor.FromArgb(0x99, 0xE5, 0xE7, 0xEB)
            : WinColor.FromArgb(255, 0xE5, 0xE7, 0xEB);
        var clear = WinColor.FromArgb(0, 0, 0, 0);

        bar.BackgroundColor = translucent ? clear : bg;
        bar.ForegroundColor = fg;
        bar.InactiveBackgroundColor = translucent ? clear : bg;
        bar.InactiveForegroundColor = fg;
        bar.ButtonBackgroundColor = translucent ? clear : bg;
        bar.ButtonForegroundColor = fg;
        bar.ButtonInactiveBackgroundColor = translucent ? clear : bg;
        bar.ButtonInactiveForegroundColor = fg;
        bar.ButtonHoverBackgroundColor = hover;
        bar.ButtonHoverForegroundColor = fg;
        bar.ButtonPressedBackgroundColor = hover;
        bar.ButtonPressedForegroundColor = fg;
    }

    private static WinColor ToWinColor(Microsoft.Maui.Graphics.Color c, bool forceOpaque) =>
        WinColor.FromArgb(
            forceOpaque ? (byte)255 : (byte)(Math.Clamp(c.Alpha, 0, 1) * 255),
            (byte)(Math.Clamp(c.Red, 0, 1) * 255),
            (byte)(Math.Clamp(c.Green, 0, 1) * 255),
            (byte)(Math.Clamp(c.Blue, 0, 1) * 255));
}
#endif
