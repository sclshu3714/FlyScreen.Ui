namespace FlyScreen.Ui.Navigation;

/// <summary>胶囊面包屑的分隔符样式。</summary>
public enum CapsuleSeparatorStyle
{
    /// <summary>不显示分隔标识，胶囊之间只留 <c>ItemSpacing</c> 间隔。</summary>
    None = 0,
    /// <summary>竖线 |</summary>
    Bar,
    /// <summary>间隔点 ·</summary>
    Dot,
    /// <summary>左箭头 &lt;</summary>
    Left,
    /// <summary>右箭头 &gt;（历史默认外观）</summary>
    Right,
    /// <summary>自定义文本，取 <c>SeparatorText</c>。</summary>
    Custom
}

/// <summary>胶囊芯片外形。</summary>
public enum CapsuleChipShape
{
    /// <summary>圆角胶囊（默认）。</summary>
    Capsule = 0,
    /// <summary>平行四边形。</summary>
    Parallelogram,
    /// <summary>
    /// 无边框：不画外形、描边与底色，只保留文字；
    /// 激活项默认在底部显示一根标识短线，首末边缘样式对该模式无意义。
    /// </summary>
    Borderless
}

/// <summary>胶囊单侧边缘样式（首 / 末胶囊可单独控制）。</summary>
public enum CapsuleEdgeStyle
{
    /// <summary>直边直角，用于与相邻胶囊贴合。</summary>
    Flat = 0,
    /// <summary>圆角。</summary>
    Round,
    /// <summary>斜切边。</summary>
    Skew
}

/// <summary>胶囊面包屑的共享几何 / 文案规则（三端复用）。</summary>
public static class CapsuleBreadcrumbLayout
{
    public const double DefaultSeparatorSpacing = 8d;
    public const double DefaultItemSpacing = 8d;
    public const double DefaultChipSkew = 8d;
    public const double DefaultCornerRadius = 8d;
    public const double DefaultActiveIndicatorThickness = 2d;

    /// <summary>激活标识短线距胶囊底边的默认距离（等于旧的固定 3px，保证默认外观不变）。</summary>
    public const double DefaultActiveIndicatorGap = 3d;

    /// <summary>胶囊文字字号（三端统一；用于按字数换算最小宽度）。</summary>
    public const double ChipLabelFontSize = 13d;

    /// <summary>
    /// 按「字数」换算胶囊最小宽度：字数 × 字号 + 左右内边距。
    /// 汉字字宽约等于字号，故可按字数直接换算；文本更长时仍按内容自然宽度撑开，不会被截断。
    /// </summary>
    public static double ResolveChipMinWidth(int chars, double paddingLeft, double paddingRight)
        => chars <= 0 ? 0d : chars * ChipLabelFontSize + Math.Max(0d, paddingLeft) + Math.Max(0d, paddingRight);

    /// <summary>解析分隔符显示文本；<see cref="CapsuleSeparatorStyle.None"/> 返回空串。</summary>
    public static string ResolveSeparatorText(CapsuleSeparatorStyle style, string? custom) => style switch
    {
        CapsuleSeparatorStyle.Bar => "|",
        CapsuleSeparatorStyle.Dot => "·",
        CapsuleSeparatorStyle.Left => "<",
        CapsuleSeparatorStyle.Right => ">",
        CapsuleSeparatorStyle.Custom => custom ?? string.Empty,
        _ => string.Empty
    };

    /// <summary>
    /// 平行四边形四角（左上 → 右上 → 右下 → 左下）。斜量自动收敛到半宽以内，
    /// 避免窄胶囊被削成三角形。
    /// </summary>
    public static (double X, double Y)[] ParallelogramPoints(double width, double height, double skew)
    {
        var w = Math.Max(0d, width);
        var h = Math.Max(0d, height);
        var s = Math.Clamp(skew, 0d, Math.Max(0d, w / 2d - 1d));
        return new[]
        {
            (s, 0d),
            (w, 0d),
            (w - s, h),
            (0d, h)
        };
    }

    /// <summary><see cref="CapsuleChipShape"/> 对应的完整边缘样式。</summary>
    public static CapsuleEdgeStyle ResolveFullEdge(CapsuleChipShape shape) => shape switch
    {
        CapsuleChipShape.Parallelogram => CapsuleEdgeStyle.Skew,
        CapsuleChipShape.Borderless => CapsuleEdgeStyle.Flat,
        _ => CapsuleEdgeStyle.Round
    };

    /// <summary>无边框模式：不画外形，激活项默认显示底部标识短线。</summary>
    public static bool IsBorderless(CapsuleChipShape shape) => shape == CapsuleChipShape.Borderless;

    /// <summary>
    /// 解析单个胶囊左右两侧的样式。
    /// 零间距贴合时，相邻侧自动降为直角（<see cref="CapsuleEdgeStyle.Flat"/>），
    /// 只有整组最左 / 最右保留首末样式；有间隔时每个胶囊都是完整独立外形。
    /// 无边框模式没有外形，两侧恒为直角。
    /// </summary>
    public static (CapsuleEdgeStyle Left, CapsuleEdgeStyle Right) ResolveChipEdges(
        int index,
        int count,
        bool hasSeparator,
        double itemSpacing,
        CapsuleChipShape shape,
        CapsuleEdgeStyle? firstEdge,
        CapsuleEdgeStyle? lastEdge)
    {
        if (IsBorderless(shape))
            return (CapsuleEdgeStyle.Flat, CapsuleEdgeStyle.Flat);

        var full = ResolveFullEdge(shape);
        var glued = !hasSeparator && itemSpacing <= 0.01d;

        var left = glued && index > 0 ? CapsuleEdgeStyle.Flat : full;
        var right = glued && index < count - 1 ? CapsuleEdgeStyle.Flat : full;

        if (index == 0 && firstEdge is { } f) left = f;
        if (index == count - 1 && lastEdge is { } l) right = l;

        return (left, right);
    }

    /// <summary>
    /// 生成胶囊外形多边形的顺时针顶点（左上起，不重复首点）。
    /// 圆角按 <paramref name="arcSegments"/> 段折线近似；直角与斜切为单点。
    /// </summary>
    public static IReadOnlyList<(double X, double Y)> BuildChipPolygon(
        double width,
        double height,
        CapsuleEdgeStyle left,
        CapsuleEdgeStyle right,
        double cornerRadius,
        double skew,
        int arcSegments = 6)
    {
        var w = Math.Max(1d, width);
        var h = Math.Max(1d, height);
        var r = Math.Clamp(cornerRadius, 0d, Math.Min(w, h) / 2d);
        var s = Math.Clamp(skew, 0d, Math.Max(0d, w / 2d - 1d));
        var points = new List<(double X, double Y)>(4 + arcSegments * 4);

        // 左上
        if (left == CapsuleEdgeStyle.Skew)
            points.Add((s, 0d));
        else if (left == CapsuleEdgeStyle.Round && r > 0.5)
            AppendArc(points, r, r, r, 180d, 270d, arcSegments);
        else
            points.Add((0d, 0d));

        // 右上
        if (right == CapsuleEdgeStyle.Skew)
            points.Add((w, 0d));
        else if (right == CapsuleEdgeStyle.Round && r > 0.5)
            AppendArc(points, w - r, r, r, 270d, 360d, arcSegments);
        else
            points.Add((w, 0d));

        // 右下
        if (right == CapsuleEdgeStyle.Skew)
            points.Add((w - s, h));
        else if (right == CapsuleEdgeStyle.Round && r > 0.5)
            AppendArc(points, w - r, h - r, r, 0d, 90d, arcSegments);
        else
            points.Add((w, h));

        // 左下
        if (left == CapsuleEdgeStyle.Skew)
            points.Add((0d, h));
        else if (left == CapsuleEdgeStyle.Round && r > 0.5)
            AppendArc(points, r, h - r, r, 90d, 180d, arcSegments);
        else
            points.Add((0d, h));

        return points;
    }

    private static void AppendArc(
        List<(double X, double Y)> points,
        double cx, double cy, double radius,
        double fromDeg, double toDeg, int segments)
    {
        var steps = Math.Max(1, segments);
        for (var i = 0; i <= steps; i++)
        {
            var deg = fromDeg + (toDeg - fromDeg) * i / steps;
            var rad = deg * Math.PI / 180d;
            points.Add((cx + radius * Math.Cos(rad), cy + radius * Math.Sin(rad)));
        }
    }

    /// <summary>四角圆角半径（左上, 右上, 右下, 左下），供原生圆角矩形使用。</summary>
    public static (double TopLeft, double TopRight, double BottomRight, double BottomLeft) ResolveCornerRadii(
        CapsuleEdgeStyle left, CapsuleEdgeStyle right, double cornerRadius)
    {
        var r = Math.Max(0d, cornerRadius);
        return (
            left == CapsuleEdgeStyle.Round ? r : 0d,
            right == CapsuleEdgeStyle.Round ? r : 0d,
            right == CapsuleEdgeStyle.Round ? r : 0d,
            left == CapsuleEdgeStyle.Round ? r : 0d);
    }
}
