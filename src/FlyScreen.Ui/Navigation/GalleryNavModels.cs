using FlyScreen.Ui.Adaptive;

namespace FlyScreen.Ui.Navigation;

/// <summary>
/// Gallery / 主壳左侧导航轨条目。
/// 使用时向控件 <c>Items</c> 动态 <c>Add</c>；页脚项设 <see cref="IsFooter"/>。
/// </summary>
public sealed class GalleryNavEntry
{
    /// <summary>选中键（如 Home / Settings）；布局切换等可空。</summary>
    public string? Key { get; set; }

    public string Header { get; set; } = "";

    /// <summary>通常传 <c>FlyScreen.Ui.Icons.Symbol</c>。</summary>
    public object? Icon { get; set; }

    /// <summary>true → 放入底部区（设置/帮助/布局等）。</summary>
    public bool IsFooter { get; set; }

    /// <summary>false 时点击不更新 SelectedKey（如纯布局切换）。</summary>
    public bool Selectable { get; set; } = true;

    /// <summary>true：点击时循环 Fluent → Expanded → Compact。</summary>
    public bool CyclesLayout { get; set; }

    public string? ToolTip { get; set; }

    public static GalleryNavEntry Create(
        string key,
        string header,
        object? icon,
        bool footer = false) =>
        new()
        {
            Key = key,
            Header = header,
            Icon = icon,
            IsFooter = footer,
            ToolTip = header
        };

    public static GalleryNavEntry LayoutToggle(string header = "布局", object? icon = null) =>
        new()
        {
            Header = header,
            Icon = icon,
            IsFooter = true,
            Selectable = false,
            CyclesLayout = true,
            ToolTip = header
        };
}

/// <summary>导航项点击参数。</summary>
public sealed class GalleryNavItemEventArgs : EventArgs
{
    public GalleryNavItemEventArgs(GalleryNavEntry entry) => Entry = entry;

    public GalleryNavEntry Entry { get; }
}

/// <summary>GalleryNav 顶部搜索触发方式。</summary>
public enum GalleryNavSearchTrigger
{
    /// <summary>输入过程中（TextChanged）。</summary>
    TextChanged,

    /// <summary>确认搜索（Enter / Completed）。</summary>
    Submitted,

    /// <summary>查询被清空。</summary>
    Cleared
}

/// <summary>
/// 导航轨搜索业务事件参数。
/// 宿主据此过滤程序功能、控件文档等内容。
/// </summary>
public sealed class GalleryNavSearchEventArgs : EventArgs
{
    public GalleryNavSearchEventArgs(string query, GalleryNavSearchTrigger trigger)
    {
        Query = query ?? "";
        Trigger = trigger;
    }

    /// <summary>当前查询字符串（已 Trim）。</summary>
    public string Query { get; }

    public GalleryNavSearchTrigger Trigger { get; }

    public bool IsEmpty => string.IsNullOrEmpty(Query);
}

/// <summary>导航轨宽度与布局提示。</summary>
public static class GalleryNavMetrics
{
    public static double PaneWidth(UiShellNavKind mode) => mode switch
    {
        UiShellNavKind.Expanded => 200,
        UiShellNavKind.Compact => 56,
        _ => 88
    };

    public static string LayoutToolTip(UiShellNavKind mode) => mode switch
    {
        UiShellNavKind.Expanded => "当前：水平图标+文字 → 切换到仅图标",
        UiShellNavKind.Compact => "当前：仅图标 → 切换到上下布局",
        _ => "当前：上下布局 → 切换到水平图标+文字"
    };

    public static UiShellNavKind Cycle(UiShellNavKind mode) => mode switch
    {
        UiShellNavKind.Fluent => UiShellNavKind.Expanded,
        UiShellNavKind.Expanded => UiShellNavKind.Compact,
        _ => UiShellNavKind.Fluent
    };
}
