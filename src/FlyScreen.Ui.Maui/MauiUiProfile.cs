using FlyScreen.Ui.Adaptive;

namespace FlyScreen.Ui.Maui;

/// <summary>
/// MAUI 侧 UiProfile：结合 <see cref="DeviceInfo"/> 与窗口尺寸，
/// 支持平板/手机横竖屏。
/// </summary>
public static class MauiUiProfile
{
    public static event EventHandler<UiProfile>? Changed;

    public static UiProfile Current { get; private set; } =
        UiProfileRules.Resolve(1024, 768);

    /// <summary>由页面 SizeChanged / 方向变化调用。</summary>
    public static UiProfile Update(double width, double height)
    {
        var phone = DeviceInfo.Idiom == DeviceIdiom.Phone;
        var tablet = DeviceInfo.Idiom == DeviceIdiom.Tablet;

        // 系统方向可纠正接近正方形时的判定
        if (DeviceDisplay.MainDisplayInfo.Orientation == DisplayOrientation.Portrait
            && width > height && height > 1)
            (width, height) = (height, width);
        else if (DeviceDisplay.MainDisplayInfo.Orientation == DisplayOrientation.Landscape
                 && height > width && width > 1)
            (width, height) = (height, width);

        var next = UiProfileRules.Resolve(width, height, phone, tablet);
        if (next != Current)
        {
            Current = next;
            Changed?.Invoke(null, next);
        }
        else
        {
            Current = next;
        }

        return Current;
    }
}
