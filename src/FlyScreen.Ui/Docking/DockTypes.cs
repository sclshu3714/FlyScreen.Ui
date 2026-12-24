namespace FlyScreen.Ui.Docking;

/// <summary>停靠位置：四边停靠带 + 中心文档区。</summary>
public enum DockSide
{
    Left,
    Top,
    Right,
    Bottom,
    Center
}

/// <summary>停靠模式。</summary>
public enum DockPaneMode
{
    /// <summary>固定停靠：贴在主窗口边缘，随主窗口一起缩放。</summary>
    Docked,

    /// <summary>浮动：独立顶层窗口，可移到主窗口外或另一块显示器。</summary>
    Float,

    /// <summary>自动隐藏：收起为侧边标签，悬停展开（VS 图钉效果）。</summary>
    AutoHide,

    /// <summary>标签组：多个面板叠在同一区域，切换标签。</summary>
    Tabbed,

    /// <summary>文档区：中心多标签文档区域（类似 VS 编辑器）。</summary>
    Document
}

/// <summary>停靠布局的公共尺寸常量（三端一致）。</summary>
public static class DockLayoutDefaults
{
    /// <summary>面板标题栏高度。</summary>
    public const double PaneHeaderHeight = 30d;

    /// <summary>自动隐藏后侧边标签条厚度。</summary>
    public const double AutoHideStrip = 26d;

    /// <summary>面板默认厚度（左右为宽、上下为高）。</summary>
    public const double DefaultSize = 280d;

    /// <summary>停靠带最小厚度。</summary>
    public const double MinSize = 120d;
}
