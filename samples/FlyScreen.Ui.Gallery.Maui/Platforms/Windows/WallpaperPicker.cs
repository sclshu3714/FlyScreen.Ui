using System.Runtime.InteropServices;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace FlyScreen.Ui.Gallery.Maui;

/// <summary>
/// unpackaged WinUI 上 MAUI <c>FilePicker</c> 常因窗口句柄/提权抛 COMException。
/// 先绑定 HWND 调 WinRT 选择器，失败则回退 Win32 GetOpenFileName。
/// </summary>
internal static class WallpaperPicker
{
    private const int MaxPath = 260;

    public static async Task<string?> PickImageAsync()
    {
        try
        {
            var path = await PickWithWinRtAsync().ConfigureAwait(true);
            if (!string.IsNullOrEmpty(path)) return path;
        }
        catch (COMException)
        {
        }
        catch (InvalidCastException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (InvalidOperationException)
        {
        }

        return PickWithWin32();
    }

    private static async Task<string?> PickWithWinRtAsync()
    {
        var picker = new FileOpenPicker
        {
            ViewMode = PickerViewMode.Thumbnail,
            SuggestedStartLocation = PickerLocationId.PicturesLibrary
        };
        foreach (var ext in new[] { ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif" })
            picker.FileTypeFilter.Add(ext);

        var hwnd = GetActiveWindowHandle();
        if (hwnd == IntPtr.Zero)
            throw new InvalidOperationException("无法获取窗口句柄。");

        InitializeWithWindow.Initialize(picker, hwnd);
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private static IntPtr GetActiveWindowHandle()
    {
        var app = Microsoft.Maui.Controls.Application.Current;
        if (app?.Windows is { Count: > 0 } windows)
        {
            foreach (var window in windows)
            {
                if (window.Handler?.PlatformView is MauiWinUIWindow mauiWindow
                    && mauiWindow.WindowHandle != IntPtr.Zero)
                    return mauiWindow.WindowHandle;
            }
        }

        return GetActiveWindow();
    }

    private static string? PickWithWin32()
    {
        var fileBuffer = Marshal.AllocHGlobal(MaxPath * 2);
        var filterPtr = Marshal.StringToHGlobalUni(
            "图像\0*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.gif\0所有文件\0*.*\0\0");
        var titlePtr = Marshal.StringToHGlobalUni("选择窗体背景图");
        try
        {
            // 清零文件缓冲，供 OFN 写入
            for (var i = 0; i < MaxPath * 2; i++)
                Marshal.WriteByte(fileBuffer, i, 0);

            var ofn = new OpenFileName
            {
                lStructSize = Marshal.SizeOf<OpenFileName>(),
                hwndOwner = GetActiveWindowHandle(),
                lpstrFilter = filterPtr,
                lpstrFile = fileBuffer,
                nMaxFile = MaxPath,
                lpstrTitle = titlePtr,
                Flags = 0x00080000 | 0x00001000 // OFN_EXPLORER | OFN_FILEMUSTEXIST
            };

            if (!GetOpenFileNameW(ref ofn))
                return null;

            return Marshal.PtrToStringUni(fileBuffer);
        }
        finally
        {
            Marshal.FreeHGlobal(fileBuffer);
            Marshal.FreeHGlobal(filterPtr);
            Marshal.FreeHGlobal(titlePtr);
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetOpenFileNameW(ref OpenFileName ofn);

    [StructLayout(LayoutKind.Sequential)]
    private struct OpenFileName
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public IntPtr lpstrFilter;
        public IntPtr lpstrCustomFilter;
        public int nMaxCustFilter;
        public int nFilterIndex;
        public IntPtr lpstrFile;
        public int nMaxFile;
        public IntPtr lpstrFileTitle;
        public int nMaxFileTitle;
        public IntPtr lpstrInitialDir;
        public IntPtr lpstrTitle;
        public int Flags;
        public short nFileOffset;
        public short nFileExtension;
        public IntPtr lpstrDefExt;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public IntPtr lpTemplateName;
        public IntPtr pvReserved;
        public int dwReserved;
        public int FlagsEx;
    }
}
