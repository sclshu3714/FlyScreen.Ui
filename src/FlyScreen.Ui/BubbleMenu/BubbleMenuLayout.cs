namespace FlyScreen.Ui.BubbleMenu;

/// <summary>与 UI 框架无关的二维点（屏幕坐标系：X 向右、Y 向下）。</summary>
public readonly record struct BubblePoint(double X, double Y)
{
    public static BubblePoint operator +(BubblePoint a, BubblePoint b) => new(a.X + b.X, a.Y + b.Y);

    public static BubblePoint operator -(BubblePoint a, BubblePoint b) => new(a.X - b.X, a.Y - b.Y);

    public double DistanceTo(BubblePoint other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>极坐标取点：角度为度，0° 指向 +X，顺时针为正（与屏幕 Y 向下一致）。</summary>
    public static BubblePoint Polar(BubblePoint center, double angleDegrees, double radius)
    {
        var rad = angleDegrees * Math.PI / 180d;
        return new BubblePoint(center.X + radius * Math.Cos(rad), center.Y + radius * Math.Sin(rad));
    }
}

/// <summary>一段环扇区（内半径 → 外半径，起止角度）。</summary>
public readonly record struct BubbleSector(double InnerRadius, double OuterRadius, double StartAngle, double SweepAngle)
{
    public double MidAngle => StartAngle + SweepAngle / 2d;
}

/// <summary>
/// 气泡菜单排版引擎：贴边方位 → 展开弧度（整圆 360° / 边 180° / 角 90°）、
/// 槽位角度、容量与溢出、吸附与吸附后位置、溢出方向。纯数学，三端共用。
/// </summary>
public static class BubbleMenuLayout
{
    /// <summary>是否为角落方位（只开 90°）。</summary>
    public static bool IsCorner(BubbleMenuDock dock) => dock is BubbleMenuDock.TopLeft
        or BubbleMenuDock.TopRight or BubbleMenuDock.BottomLeft or BubbleMenuDock.BottomRight;

    /// <summary>是否为单边方位（只开 180°）。</summary>
    public static bool IsEdge(BubbleMenuDock dock) => dock is BubbleMenuDock.Left
        or BubbleMenuDock.Top or BubbleMenuDock.Right or BubbleMenuDock.Bottom;

    /// <summary>展开弧度：居中 360、四边 180、四角 90。</summary>
    public static double ArcSpan(BubbleMenuDock dock) =>
        IsCorner(dock) ? 90d : IsEdge(dock) ? 180d : 360d;

    /// <summary>展开弧的起点与跨度（角度制，0° = +X，顺时针）。</summary>
    public static (double Start, double Span) ArcRange(BubbleMenuDock dock) => dock switch
    {
        // 右贴边：向左展开，自下（90°）经 180°（正左）到上（270°）
        BubbleMenuDock.Right => (90d, 180d),
        // 左贴边：向右展开，自上（-90°）经 0° 到下（90°）
        BubbleMenuDock.Left => (-90d, 180d),
        // 上贴边：向下展开，自右（0°）经 90° 到左（180°）
        BubbleMenuDock.Top => (0d, 180d),
        // 下贴边：向上展开，自左（180°）经 270° 到右（360°）
        BubbleMenuDock.Bottom => (180d, 180d),
        BubbleMenuDock.TopLeft => (0d, 90d),
        BubbleMenuDock.TopRight => (90d, 90d),
        BubbleMenuDock.BottomRight => (180d, 90d),
        BubbleMenuDock.BottomLeft => (270d, 90d),
        _ => (-90d, 360d)
    };

    /// <summary>
    /// 单层可容纳的气泡数：按环半径上的弧长与气泡直径反推最小角度步长，再按展开弧度取整。
    /// 结果夹在 1..<see cref="BubbleMenuLimits.MaxItems"/>。
    /// </summary>
    public static int Capacity(double spanDegrees, double ringRadius, double itemDiameter, double gap)
    {
        if (ringRadius <= 0 || itemDiameter <= 0)
            return 1;

        var step = Math.Max(6d, (itemDiameter + gap) / ringRadius * (180d / Math.PI));
        var slots = (int)Math.Floor(spanDegrees / step) + 1;
        return Math.Clamp(slots, 1, BubbleMenuLimits.MaxItems);
    }

    /// <summary>
    /// 容量分配：放得下就全部展示；放不下则留一个槽位给「更多」。
    /// </summary>
    public static (int Slots, int Overflow, bool ShowMore) Partition(int itemCount, int capacity)
    {
        if (itemCount <= 0)
            return (0, 0, false);

        capacity = Math.Clamp(capacity, 1, BubbleMenuLimits.MaxItems);
        if (itemCount <= capacity)
            return (itemCount, 0, false);

        if (capacity < 2)
            return (1, itemCount - 1, false);

        var slots = capacity - 1;
        return (slots, itemCount - slots, true);
    }

    /// <summary>
    /// 槽位单元：把整段展开弧度等分成 <paramref name="slotCount"/> 格，返回每格的中心角与宽度（宽度即该格的跨度）。
    /// 首尾格与展开弧的端点对齐（不留端点留白），因此贴边恒为完整 180°、贴角恒为完整 90°；
    /// 扇形按格宽绘制，扇区永远落在展开弧度内，不会越到贴边外侧被裁掉。
    /// </summary>
    public static (double Center, double Sweep)[] SlotCells(BubbleMenuDock dock, int slotCount)
    {
        if (slotCount <= 0)
            return Array.Empty<(double, double)>();

        var (start, span) = ArcRange(dock);
        var cell = span / slotCount;

        var cells = new (double Center, double Sweep)[slotCount];
        for (var i = 0; i < slotCount; i++)
            cells[i] = (start + cell * (i + 0.5d), cell);

        return cells;
    }

    /// <summary>
    /// 扇区之间的缝隙：只在相邻两格之间留缝，弧的两端不留缝，
    /// 保证贴边的半圆、贴角的四分圆两端与贴边直径齐平（不被收窄成 &lt;180° / &lt;90°）。
    /// </summary>
    public static (double Start, double Sweep) InsetCell(
        double startAngle, double sweepAngle, double gapDegrees, int index, int count)
    {
        if (count <= 1 || gapDegrees <= 0)
            return (startAngle, sweepAngle);

        var half = Math.Clamp(gapDegrees, 0d, sweepAngle * 0.4d) / 2d;
        var left = index <= 0 ? 0d : half;
        var right = index >= count - 1 ? 0d : half;
        return (startAngle + left, Math.Max(0.01d, sweepAngle - left - right));
    }

    /// <summary>
    /// 槽位角度：整圆按圆周均分；半圆/四分圆两端留 <paramref name="padRatio"/> 的端点留白。
    /// </summary>
    public static double[] SlotAngles(BubbleMenuDock dock, int slotCount, double padRatio = 0.06)
    {
        if (slotCount <= 0)
            return Array.Empty<double>();

        var (start, span) = ArcRange(dock);

        if (slotCount == 1)
            return new[] { start + span / 2d };

        if (span >= 359.5)
        {
            var step = 360d / slotCount;
            var full = new double[slotCount];
            for (var i = 0; i < slotCount; i++)
                full[i] = start + step * i;
            return full;
        }

        var pad = span * Math.Clamp(padRatio, 0d, 0.25);
        var usable = span - pad * 2d;
        var angles = new double[slotCount];
        for (var i = 0; i < slotCount; i++)
            angles[i] = start + pad + usable * i / (slotCount - 1);
        return angles;
    }

    /// <summary>以中心点判定贴边方位（未进入吸附阈值返回 <see cref="BubbleMenuDock.None"/>）。</summary>
    public static BubbleMenuDock DetermineDock(
        double centerX, double centerY, double width, double height,
        double threshold = BubbleMenuLimits.SnapDistance)
    {
        var nearLeft = centerX <= threshold;
        var nearRight = centerX >= width - threshold;
        var nearTop = centerY <= threshold;
        var nearBottom = centerY >= height - threshold;

        if (nearLeft && nearTop) return BubbleMenuDock.TopLeft;
        if (nearLeft && nearBottom) return BubbleMenuDock.BottomLeft;
        if (nearRight && nearTop) return BubbleMenuDock.TopRight;
        if (nearRight && nearBottom) return BubbleMenuDock.BottomRight;
        if (nearLeft) return BubbleMenuDock.Left;
        if (nearRight) return BubbleMenuDock.Right;
        if (nearTop) return BubbleMenuDock.Top;
        if (nearBottom) return BubbleMenuDock.Bottom;
        return BubbleMenuDock.None;
    }

    /// <summary>
    /// 中心点吸附：命中方位则该轴精确贴边（贴边后由宿主做半圆/四分圆裁切），否则夹在宿主内。
    /// </summary>
    public static (double X, double Y, BubbleMenuDock Dock) SnapCenter(
        double centerX, double centerY, double width, double height,
        double threshold = BubbleMenuLimits.SnapDistance)
    {
        var dock = DetermineDock(centerX, centerY, width, height, threshold);
        var x = Math.Clamp(centerX, 0d, width);
        var y = Math.Clamp(centerY, 0d, height);

        switch (dock)
        {
            case BubbleMenuDock.Left or BubbleMenuDock.TopLeft or BubbleMenuDock.BottomLeft:
                x = 0d;
                break;
            case BubbleMenuDock.Right or BubbleMenuDock.TopRight or BubbleMenuDock.BottomRight:
                x = width;
                break;
        }

        switch (dock)
        {
            case BubbleMenuDock.Top or BubbleMenuDock.TopLeft or BubbleMenuDock.TopRight:
                y = 0d;
                break;
            case BubbleMenuDock.Bottom or BubbleMenuDock.BottomLeft or BubbleMenuDock.BottomRight:
                y = height;
                break;
        }

        return (x, y, dock);
    }

    /// <summary>中心点是否完全贴边（决定是否只露半圆/四分圆）。</summary>
    public static bool IsFlush(
        BubbleMenuDock dock, double centerX, double centerY, double width, double height,
        double tolerance = BubbleMenuLimits.FlushTolerance) => dock switch
    {
        BubbleMenuDock.Left => centerX <= tolerance,
        BubbleMenuDock.Right => centerX >= width - tolerance,
        BubbleMenuDock.Top => centerY <= tolerance,
        BubbleMenuDock.Bottom => centerY >= height - tolerance,
        BubbleMenuDock.TopLeft => centerX <= tolerance && centerY <= tolerance,
        BubbleMenuDock.TopRight => centerX >= width - tolerance && centerY <= tolerance,
        BubbleMenuDock.BottomLeft => centerX <= tolerance && centerY >= height - tolerance,
        BubbleMenuDock.BottomRight => centerX >= width - tolerance && centerY >= height - tolerance,
        _ => false
    };

    /// <summary>
    /// 溢出气泡展开方向：贴边时沿边展开（上/下 或 左/右），四角在两可选方向里取空间更大的一侧，
    /// 居中默认向下。
    /// </summary>
    public static BubbleMenuSpillDirection ChooseSpill(
        BubbleMenuDock dock, double centerX, double centerY, double width, double height)
    {
        var up = Math.Max(0d, centerY);
        var down = Math.Max(0d, height - centerY);
        var left = Math.Max(0d, centerX);
        var right = Math.Max(0d, width - centerX);

        return dock switch
        {
            BubbleMenuDock.Right or BubbleMenuDock.Left => down >= up
                ? BubbleMenuSpillDirection.Down
                : BubbleMenuSpillDirection.Up,
            BubbleMenuDock.Top or BubbleMenuDock.Bottom => right >= left
                ? BubbleMenuSpillDirection.Right
                : BubbleMenuSpillDirection.Left,
            BubbleMenuDock.TopLeft => down >= right ? BubbleMenuSpillDirection.Down : BubbleMenuSpillDirection.Right,
            BubbleMenuDock.TopRight => down >= left ? BubbleMenuSpillDirection.Down : BubbleMenuSpillDirection.Left,
            BubbleMenuDock.BottomLeft => up >= right ? BubbleMenuSpillDirection.Up : BubbleMenuSpillDirection.Right,
            BubbleMenuDock.BottomRight => up >= left ? BubbleMenuSpillDirection.Up : BubbleMenuSpillDirection.Left,
            _ => down >= up ? BubbleMenuSpillDirection.Down : BubbleMenuSpillDirection.Up
        };
    }

    /// <summary>溢出方向是否落在槽位序列的末端（末端放「更多」，向前展开）。</summary>
    public static bool SpillAtTail(BubbleMenuSpillDirection direction) =>
        direction is BubbleMenuSpillDirection.Down or BubbleMenuSpillDirection.Right;

    /// <summary>溢出方向单位向量（屏幕坐标系）。</summary>
    public static BubblePoint SpillVector(BubbleMenuSpillDirection direction) => direction switch
    {
        BubbleMenuSpillDirection.Up => new BubblePoint(0, -1),
        BubbleMenuSpillDirection.Down => new BubblePoint(0, 1),
        BubbleMenuSpillDirection.Left => new BubblePoint(-1, 0),
        _ => new BubblePoint(1, 0)
    };

    /// <summary>环扇形轮廓点（外弧正向 + 内弧逆向），供各端构造 Path 几何。</summary>
    public static BubblePoint[] SectorContour(
        BubblePoint center, double innerRadius, double outerRadius,
        double startAngle, double sweepAngle, double maxSegmentAngle = 12d)
    {
        if (outerRadius <= 0 || sweepAngle <= 0)
            return Array.Empty<BubblePoint>();

        innerRadius = Math.Clamp(innerRadius, 0d, outerRadius);
        sweepAngle = Math.Clamp(sweepAngle, 0.01d, 359.99d);
        var segments = Math.Max(2, (int)Math.Ceiling(sweepAngle / Math.Max(4d, maxSegmentAngle)));

        var points = new List<BubblePoint>(segments * 2 + 2);
        for (var i = 0; i <= segments; i++)
        {
            var a = startAngle + sweepAngle * i / segments;
            points.Add(BubblePoint.Polar(center, a, outerRadius));
        }

        for (var i = segments; i >= 0; i--)
        {
            var a = startAngle + sweepAngle * i / segments;
            points.Add(BubblePoint.Polar(center, a, innerRadius));
        }

        return points.ToArray();
    }

    /// <summary>扇区之间留缝隙后的实际起止角。</summary>
    public static (double Start, double Sweep) InsetSector(
        double startAngle, double sweepAngle, double gapDegrees)
    {
        var gap = Math.Clamp(gapDegrees, 0d, sweepAngle * 0.8d);
        return (startAngle + gap / 2d, Math.Max(0.01d, sweepAngle - gap));
    }
}
