using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.BubbleMenu;
using FlyScreen.Ui.Gallery.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Pages;

/// <summary>气泡菜单：圆形主气泡 + 外圈二级气泡，支持两种外观、四种位置模式与贴边裁切。</summary>
[DemoPage("BubbleMenu", "导航", 40)]
public sealed class BubbleMenuPage : DemoPageBase
{
    private static readonly (Symbol Icon, string Text)[] Palette =
    [
        (Symbol.Add, "新建"),
        (Symbol.Edit, "编辑"),
        (Symbol.Copy, "复制"),
        (Symbol.Cut, "剪切"),
        (Symbol.Paste, "粘贴"),
        (Symbol.Download, "下载"),
        (Symbol.Upload, "上传"),
        (Symbol.Refresh, "刷新"),
        (Symbol.Search, "搜索"),
        (Symbol.Scan, "扫描"),
        (Symbol.Settings, "设置"),
        (Symbol.Share, "分享"),
        (Symbol.Security, "安全"),
        (Symbol.Calendar, "日历"),
        (Symbol.Clock, "定时"),
        (Symbol.Network, "网络"),
        (Symbol.Keyboard, "快捷键"),
        (Symbol.Bolt, "快速操作"),
        (Symbol.Message, "消息"),
        (Symbol.Tools, "工具"),
        (Symbol.Info, "信息"),
        (Symbol.Check, "确认"),
        (Symbol.Close, "关闭"),
        (Symbol.Save, "保存"),
        (Symbol.Delete, "删除"),
        (Symbol.Sort, "排序"),
        (Symbol.Menu, "菜单"),
        (Symbol.Home, "主页"),
        (Symbol.Play, "播放"),
        (Symbol.Pause, "暂停")
    ];

    public BubbleMenuPage()
    {
        var stage = new Canvas
        {
            Width = 620,
            Height = 440,
            Background = Brushes.Transparent,
            ClipToBounds = true
        };
        var stageShell = new Border
        {
            Width = 620,
            Height = 440,
            Child = stage
        };

        var menu = new Fui.BubbleMenu
        {
            MainIcon = Symbol.Menu,
            MainToolTip = "更多操作",
            MenuStyle = BubbleMenuStyle.RingSegment,
            PositionMode = BubbleMenuPositionMode.DragInControl
        };

        var status = DemoUi.Hint("点击主气泡展开/收起；拖动主气泡贴边后自动裁切。");

        void SyncItems(int count)
        {
            menu.Items.Clear();
            for (var i = 0; i < count; i++)
            {
                var (icon, text) = Palette[i % Palette.Length];
                menu.Items.Add(new Fui.BubbleMenuItem
                {
                    Icon = icon,
                    ToolTip = i < Palette.Length ? text : $"{text} {i + 1}",
                    Tag = text
                });
            }
        }

        void PlaceMenu()
        {
            var size = menu.Footprint;
            Canvas.SetLeft(menu, (stage.Width - size) / 2d);
            Canvas.SetTop(menu, (stage.Height - size) / 2d);
        }

        SyncItems(8);
        stage.Children.Add(menu);
        PlaceMenu();
        menu.IsExpanded = true;

        menu.ItemInvoked += (_, item) =>
            status.Text = $"点击：{item.ToolTip ?? item.Id}";

        menu.ExpandedChanged += (_, _) =>
            status.Text = menu.IsExpanded
                ? $"已展开 · {menu.Items.Count} 项 · {menu.EffectiveDock}"
                : "已收起";

        menu.DockChanged += (_, dock) =>
            status.Text = dock == BubbleMenuDock.None
                ? "未贴边"
                : $"已吸附：{dock} · 展开范围 {BubbleMenuLayout.ArcSpan(dock):0}°";

        var footer = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        footer.Children.Add(DemoUi.Hint("项数", 0));
        var countRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        foreach (var count in new[] { 1, 6, 12, 30 })
        {
            var n = count;
            var btn = new Button
            {
                Content = n == 30 ? "30 项（溢出）" : $"{n} 项",
                Style = DemoUi.ThemeStyle("ToolButton", "Button"),
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(12, 4, 12, 4)
            };
            btn.Click += (_, _) =>
            {
                SyncItems(n);
                PlaceMenu();
                status.Text = $"已载入 {n} 项";
            };
            countRow.Children.Add(btn);
        }

        footer.Children.Add(countRow);

        var mainRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 6, 0, 0)
        };
        foreach (var show in new[] { true, false })
        {
            var flag = show;
            var btn = new Button
            {
                Content = show ? "显示主气泡" : "隐藏主气泡",
                Style = DemoUi.ThemeStyle("ToolButton", "Button"),
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(12, 4, 12, 4)
            };
            btn.Click += (_, _) =>
            {
                menu.ShowMainButton = flag;
                status.Text = flag ? "主气泡：显示" : "主气泡：隐藏（仅圆环 / 扇区）";
            };
            mainRow.Children.Add(btn);
        }

        footer.Children.Add(mainRow);
        footer.Children.Add(status);

        Content = DemoUi.Build(
            stageShell,
            DemoUi.Props(menu,
                ("MenuStyle", "外观"),
                ("PositionMode", "位置"),
                ("Dock", "位置"),
                ("IsExpanded", "状态"),
                ("ShowMainButton", "状态"),
                ("MainDiameter", "尺寸"),
                ("ItemDiameter", "尺寸"),
                ("RingRadius", "尺寸"),
                ("SegmentGapDegrees", "尺寸")),
            () => """
                  <ui:BubbleMenu MainIcon="Menu" MenuStyle="RingSegment"
                                 PositionMode="DragInControl">
                      <ui:BubbleMenuItem Icon="Add" ToolTip="新建"/>
                      <ui:BubbleMenuItem Icon="Edit" ToolTip="编辑"/>
                  </ui:BubbleMenu>
                  """,
            () => """
                  var menu = new BubbleMenu { MenuStyle = BubbleMenuStyle.RingSegment };
                  menu.Items.Add(new BubbleMenuItem { Icon = Symbol.Add, ToolTip = "新建" });
                  menu.ItemInvoked += (_, item) => Debug.WriteLine(item.ToolTip);
                  """,
            footer);
    }
}
