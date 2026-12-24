using System;
using Avalonia.Controls;
using FlyScreen.Ui.Docking;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 可停靠面板（Avalonia）。一个面板拥有唯一的内容，可以在
/// Docked / Float / AutoHide / Tabbed / Document 五种形态之间切换。
/// </summary>
public sealed class DockPane
{
    /// <summary>唯一标识。</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>标题（标题栏、标签、侧边条上显示）。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>面板内容（Control）。切换形态时由 DockLayout 负责迁移父级。</summary>
    public object? Content { get; set; }

    /// <summary>停靠边。文档区使用 <see cref="DockSide.Center"/>。</summary>
    public DockSide Side { get; set; } = DockSide.Right;

    /// <summary>当前模式。</summary>
    public DockPaneMode Mode { get; set; } = DockPaneMode.Docked;

    /// <summary>停靠带厚度：左右为宽度、上下为高度。</summary>
    public double Size { get; set; } = DockLayoutDefaults.DefaultSize;

    /// <summary>是否允许浮动成独立窗口。</summary>
    public bool CanFloat { get; set; } = true;

    /// <summary>是否允许自动隐藏。</summary>
    public bool CanAutoHide { get; set; } = true;

    /// <summary>是否显示关闭按钮（默认不显示，面板常驻）。</summary>
    public bool CanClose { get; set; }

    /// <summary>标签组内是否为当前选中标签。</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>自动隐藏时是否处于展开状态。</summary>
    public bool IsAutoHideOpen { get; internal set; }

    /// <summary>浮动状态下承载内容的窗口。</summary>
    public Window? FloatWindow { get; internal set; }

    internal DockLayout? Owner { get; set; }
}
