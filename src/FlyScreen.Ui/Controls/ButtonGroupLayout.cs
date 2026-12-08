namespace FlyScreen.Ui.Controls;

/// <summary>按钮组子项排布（对标 HandyControl LinearLayout）。</summary>
public enum ButtonGroupLayout
{
    /// <summary>等分：横向一行 / 纵向一列。</summary>
    Uniform,

    /// <summary>按内容尺寸堆叠。</summary>
    Stack
}

/// <summary>按钮组四角半径（TL/TR/BR/BL，与 WPF / Avalonia 一致）。</summary>
public readonly record struct ButtonGroupCornerRadii(
    double TopLeft,
    double TopRight,
    double BottomRight,
    double BottomLeft)
{
    public static ButtonGroupCornerRadii All(double radius) =>
        new(radius, radius, radius, radius);

    public static ButtonGroupCornerRadii None { get; } = default;
}

/// <summary>按钮组间距 / 圆角规则。</summary>
public static class ButtonGroupChrome
{
    public const double DefaultItemCornerRadius = 8;
    public const double DefaultSeparatorSpacing = 4;
    public const double CollapsedBorderOverlap = 1;

    /// <summary>
    /// 解析子按钮圆角。
    /// Spacing &gt; 0 或单按钮段：四角全圆；Spacing == 0 的多按钮段：仅段外沿圆角（内接为直角）。
    /// 分隔符只切段，不把段内邻接按钮强制成全圆角。
    /// </summary>
    public static ButtonGroupCornerRadii ResolveCorners(
        bool horizontal,
        int indexInSegment,
        int segmentCount,
        double spacing,
        double radius,
        bool forceFullCorners = false)
    {
        // forceFullCorners 已废弃（曾错误地把分隔符旁的段尾按钮做成四角全圆）；保留参数以免破坏调用方签名
        _ = forceFullCorners;

        if (segmentCount <= 1 || spacing > 0)
            return ButtonGroupCornerRadii.All(radius);

        if (horizontal)
        {
            if (indexInSegment == 0)
                return new ButtonGroupCornerRadii(radius, 0, 0, radius);
            if (indexInSegment == segmentCount - 1)
                return new ButtonGroupCornerRadii(0, radius, radius, 0);
            return ButtonGroupCornerRadii.None;
        }

        if (indexInSegment == 0)
            return new ButtonGroupCornerRadii(radius, radius, 0, 0);
        if (indexInSegment == segmentCount - 1)
            return new ButtonGroupCornerRadii(0, 0, radius, radius);
        return ButtonGroupCornerRadii.None;
    }

    /// <summary>
    /// 非首项外边距：Spacing == 0 时用负边距叠边框；否则为正向间距。
    /// Uniform 等分布局禁用负边距，避免格子错位出现细缝。
    /// </summary>
    public static (double Left, double Top, double Right, double Bottom) ResolveItemMargin(
        bool horizontal,
        int indexInSegment,
        double spacing,
        bool allowBorderCollapse = true)
    {
        if (indexInSegment <= 0)
            return (0, 0, 0, 0);

        double gap;
        if (spacing > 0)
            gap = spacing;
        else if (allowBorderCollapse)
            gap = -CollapsedBorderOverlap;
        else
            gap = 0;

        return horizontal ? (gap, 0, 0, 0) : (0, gap, 0, 0);
    }
}
