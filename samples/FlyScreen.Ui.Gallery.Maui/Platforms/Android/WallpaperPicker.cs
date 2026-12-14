namespace FlyScreen.Ui.Gallery.Maui;

/// <summary>Android / 非 Windows：用 MAUI FilePicker 选壁纸图。</summary>
internal static class WallpaperPicker
{
    public static async Task<string?> PickImageAsync()
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "选择窗体背景图",
            FileTypes = FilePickerFileType.Images
        });
        return result?.FullPath;
    }
}
