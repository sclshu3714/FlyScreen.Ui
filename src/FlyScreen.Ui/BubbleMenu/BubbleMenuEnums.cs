namespace FlyScreen.Ui.BubbleMenu;

/// <summary>气泡菜单外观：环形扇区分割 / 独立气泡散列。</summary>
public enum BubbleMenuStyle
{
    /// <summary>外圈按径向缝隙切成扇形块（手绘稿左侧）。</summary>
    RingSegment,

    /// <summary>外圈为一个个独立圆形气泡（手绘稿右侧）。</summary>
    Detached
}

/// <summary>气泡贴边方位。<see cref="None"/> 为自由/居中，展开整圆 360°。</summary>
public enum BubbleMenuDock
{
    None,
    Left,
    Top,
    Right,
    Bottom,
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight
}

/// <summary>气泡位置模式。</summary>
public enum BubbleMenuPositionMode
{
    /// <summary>位置固定，不响应拖拽。</summary>
    Fixed,

    /// <summary>在宿主控件内拖拽，吸附宿主四边四角。</summary>
    DragInControl,

    /// <summary>应用内置顶拖拽，吸附窗口（应用）四边四角。</summary>
    DragInApp,

    /// <summary>设备屏幕（电脑/手机）置顶拖拽，吸附屏幕工作区四边四角。</summary>
    DragOnScreen
}

/// <summary>溢出气泡（更多）的展开方向。</summary>
public enum BubbleMenuSpillDirection
{
    Up,
    Down,
    Left,
    Right
}

/// <summary>气泡菜单主气泡尺寸约束。</summary>
public static class BubbleMenuLimits
{
    /// <summary>二级气泡上限。</summary>
    public const int MaxItems = 30;

    /// <summary>吸附阈值（中心距边 &lt;= 该值视为贴边）。</summary>
    public const double SnapDistance = 24;

    /// <summary>判定「完全贴边」的容差。</summary>
    public const double FlushTolerance = 2;

    /// <summary>「更多」展开后每条（列/行）最多容纳的气泡数，超出后换道。</summary>
    public const int SpillPerLane = 6;
}
