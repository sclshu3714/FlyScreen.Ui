namespace FlyScreen.Ui.Adaptive;

/// <summary>设备形态：桌面 / 平板 / 手机。</summary>
public enum UiDeviceKind
{
    Desktop,
    Tablet,
    Phone
}

/// <summary>屏幕方向。</summary>
public enum UiOrientationKind
{
    Landscape,
    Portrait
}

/// <summary>Gallery / 主壳建议的导航轨形态（与三端 GalleryNav 对齐）。</summary>
public enum UiShellNavKind
{
    /// <summary>图标上、文字下（约 88px）。</summary>
    Fluent,
    /// <summary>水平图标+文字（约 200px）。</summary>
    Expanded,
    /// <summary>仅图标（约 56px）。</summary>
    Compact
}

/// <summary>
/// 跨端 UI 形态快照：由窗口宽高 + 可选平台 Idiom 解析。
/// 供 MAUI 平板/手机横竖屏、以及桌面窄窗共用。
/// </summary>
public readonly record struct UiProfile(
    UiDeviceKind Device,
    UiOrientationKind Orientation,
    double Width,
    double Height)
{
    public bool IsPhone => Device == UiDeviceKind.Phone;
    public bool IsTablet => Device == UiDeviceKind.Tablet;
    public bool IsDesktop => Device == UiDeviceKind.Desktop;
    public bool IsPortrait => Orientation == UiOrientationKind.Portrait;
    public bool IsLandscape => Orientation == UiOrientationKind.Landscape;

    /// <summary>窄壳：手机任意方向，或平板竖屏，或宽度过窄。</summary>
    public bool IsCompactShell =>
        IsPhone
        || (IsTablet && IsPortrait)
        || Width > 1 && Width < UiProfileRules.CompactShellWidth;

    /// <summary>顶栏搜索是否改为单列占满。</summary>
    public bool StackHeaderChrome => IsPhone || Width < UiProfileRules.PhoneMaxEdge;

    /// <summary>建议导航轨。</summary>
    public UiShellNavKind SuggestedNav => Device switch
    {
        UiDeviceKind.Phone => UiShellNavKind.Compact,
        UiDeviceKind.Tablet when IsPortrait => UiShellNavKind.Fluent,
        UiDeviceKind.Tablet => UiShellNavKind.Expanded,
        _ when Width < UiProfileRules.CompactShellWidth => UiShellNavKind.Compact,
        _ when Width < UiProfileRules.TabletMaxEdge => UiShellNavKind.Fluent,
        _ => UiShellNavKind.Expanded
    };
}

/// <summary>UiProfile 断点与解析规则（无 UI 框架依赖）。</summary>
public static class UiProfileRules
{
    /// <summary>短边/逻辑宽低于此倾向手机。</summary>
    public const double PhoneMaxEdge = 600;

    /// <summary>长边低于此且非手机倾向平板。</summary>
    public const double TabletMaxEdge = 1024;

    /// <summary>壳层紧凑（Compact 导航）宽度阈值。</summary>
    public const double CompactShellWidth = 720;

    public static UiOrientationKind Orientation(double width, double height) =>
        width >= height ? UiOrientationKind.Landscape : UiOrientationKind.Portrait;

    /// <param name="isPhoneIdiom">平台 Phone Idiom；null 则仅按宽高推断。</param>
    /// <param name="isTabletIdiom">平台 Tablet Idiom；null 则仅按宽高推断。</param>
    public static UiDeviceKind Device(
        double width,
        double height,
        bool? isPhoneIdiom = null,
        bool? isTabletIdiom = null)
    {
        if (isPhoneIdiom == true)
            return UiDeviceKind.Phone;
        if (isTabletIdiom == true)
            return UiDeviceKind.Tablet;

        var shorter = Math.Min(width, height);
        var longer = Math.Max(width, height);
        if (width <= 1 || height <= 1)
            return UiDeviceKind.Desktop;
        if (longer < PhoneMaxEdge || shorter < 480)
            return UiDeviceKind.Phone;
        if (longer < TabletMaxEdge)
            return UiDeviceKind.Tablet;
        return UiDeviceKind.Desktop;
    }

    public static UiProfile Resolve(
        double width,
        double height,
        bool? isPhoneIdiom = null,
        bool? isTabletIdiom = null) =>
        new(
            Device(width, height, isPhoneIdiom, isTabletIdiom),
            Orientation(width, height),
            width,
            height);
}
