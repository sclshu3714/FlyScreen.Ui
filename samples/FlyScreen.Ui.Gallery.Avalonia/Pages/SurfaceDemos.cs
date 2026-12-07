using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Avalonia.Controls;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Gallery.Avalonia.Pages;

/// <summary>「表面」分类：Card / CardControl / CardAction / CardExpander / CardColor / ToolCard。</summary>
internal static class SurfaceDemos
{
    public static Control Card()
    {
        var card = new Fui.Card
        {
            Width = 360,
            Content = DemoUi.Body("Card content"),
            Footer = DemoUi.Hint("Footer")
        };
        return DemoUi.Build(
            card,
            DemoUi.Hint("Content + Footer"),
            () => """
                  <ui:Card>
                    <TextBlock Text="Card content"/>
                    <ui:Card.Footer>
                      <TextBlock Text="Footer"/>
                    </ui:Card.Footer>
                  </ui:Card>
                  """,
            () => """var card = new Card { Content = "Card content", Footer = "Footer" };""");
    }

    public static Control CardControl()
    {
        var status = new Fui.TextBlock
        {
            Text = "已开启",
            FontTypography = FontTypography.Caption,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0)
        };
        var toggle = new Fui.ToggleSwitch { IsChecked = true, VerticalAlignment = VerticalAlignment.Center };
        toggle.PropertyChanged += (_, e) =>
        {
            if (e.Property == Fui.ToggleSwitch.IsCheckedProperty)
                status.Text = toggle.IsChecked == true ? "已开启" : "已关闭";
        };

        var card = new Fui.CardControl
        {
            Width = 420,
            Icon = DemoUi.Icon(Symbol.Message, 20),
            Header = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new Fui.TextBlock { Text = "通知", FontTypography = FontTypography.BodyStrong },
                    new Fui.TextBlock
                    {
                        Text = "接收推送与系统提醒",
                        FontTypography = FontTypography.Caption,
                        Margin = new Thickness(0, 2, 0, 0)
                    }
                }
            },
            Content = DemoUi.Row(0, status, toggle)
        };

        return DemoUi.Build(
            card,
            DemoUi.Stack(
                DemoUi.Hint("用途：设置页一行条目。左侧图标+标题，右侧放开关/按钮等。"),
                DemoUi.Hint("切换开关可看到右侧状态文案变化。", 8)),
            () => """
                  <ui:CardControl Header="通知" Icon="{ui:SymbolIcon Symbol=Message}">
                    <ui:ToggleSwitch/>
                  </ui:CardControl>
                  """,
            () => """
                  var card = new CardControl
                  {
                      Header = "通知",
                      Icon = new SymbolIcon { Symbol = Symbol.Message },
                      Content = new ToggleSwitch()
                  };
                  """);
    }

    public static Control CardAction()
    {
        var log = DemoUi.Hint("", 12);
        var action = new Fui.CardAction
        {
            Width = 360,
            Content = DemoUi.Body("Open settings"),
            Icon = DemoUi.Icon(Symbol.Settings)
        };
        action.Click += (_, _) => log.Text = "CardAction clicked";
        return DemoUi.Build(
            DemoUi.Stack(action, log),
            action,
            [("IsChevronVisible", "外观"), ("Content", "内容")],
            null,
            () => $$"""<ui:CardAction Icon="{ui:SymbolIcon Symbol=Settings}" Content="Open settings" IsChevronVisible="{{action.IsChevronVisible}}"/>""",
            () => """var action = new CardAction { Content = "Open settings" };""");
    }

    public static Control CardExpander()
    {
        var expander = new Fui.CardExpander
        {
            Width = 400,
            Header = new Fui.TextBlock { Text = "高级选项", FontTypography = FontTypography.BodyStrong },
            Icon = DemoUi.Icon(Symbol.Settings, 18),
            Content = DemoUi.Body("展开后显示的详细内容。"),
            IsExpanded = true
        };
        return DemoUi.Build(
            expander,
            expander,
            [("IsExpanded", "状态"), ("Header", "内容")],
            DemoUi.Hint("可折叠卡片：点击标题展开/收起；属性与控件双向联动。"),
            () => $$"""
                    <ui:CardExpander Header="高级选项" IsExpanded="{{expander.IsExpanded}}"
                                     Icon="{ui:SymbolIcon Symbol=Settings}">
                      <ui:TextBlock Text="展开后显示的详细内容。"/>
                    </ui:CardExpander>
                    """,
            () => """
                  var exp = new CardExpander
                  {
                      Header = "高级选项",
                      IsExpanded = true
                  };
                  """);
    }

    public static Control CardColor()
    {
        var card = new Fui.CardColor
        {
            Width = 180,
            Color = Color.FromRgb(0x25, 0x63, 0xEB),
            Title = "Accent",
            Subtitle = "#2563EB"
        };
        return DemoUi.Build(
            card,
            card,
            [("Title", "内容"), ("Subtitle", "内容"), ("Color", "外观")],
            DemoUi.Hint("Color / Title / Subtitle"),
            () => $"""<ui:CardColor Title="{card.Title}" Subtitle="{card.Subtitle}" Color="{card.Subtitle}"/>""",
            () => """var card = new CardColor { Title = "Accent", Color = Colors.DodgerBlue };""");
    }

    public static Control ToolCard()
    {
        var card = new Fui.ToolCard
        {
            Width = 280,
            Title = "视频墙",
            Subtitle = "已安装 · 运行中",
            Icon = DemoUi.Icon(Symbol.Play, 18),
            IsProgressVisible = true,
            Progress = 42,
            ProgressStyle = ToolCardProgressStyle.Bar
        };
        if (AvaApp.Current?.TryGetResource("ToolCardRunningBg", AvaApp.Current.ActualThemeVariant, out var brush) == true
            && brush is IBrush status)
            card.StatusBrush = status;
        else
            card.StatusBrush = new SolidColorBrush(Color.Parse("#1E3A5F"));

        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem { Header = "打开" });
        menu.Items.Add(new MenuItem { Header = "停止" });
        menu.Items.Add(new MenuItem { Header = "卸载" });
        card.MoreMenu = menu;

        return DemoUi.Build(
            card,
            card,
            [
                ("Title", "内容"),
                ("Subtitle", "内容"),
                ("Progress", "进度"),
                ("ProgressStyle", "进度"),
                ("IsProgressVisible", "进度")
            ],
            DemoUi.Stack(
                DemoUi.Hint("更多按钮弹出菜单；进度 Bar / Background / Border 三端对齐。"),
                DemoUi.Hint("副标题 / 进度可在属性表编辑。", 8)),
            () => $"""
                   <ui:ToolCard Title="视频墙" Progress="{card.Progress:0}"
                                IsProgressVisible="{card.IsProgressVisible}"
                                ProgressStyle="{card.ProgressStyle}"/>
                   """,
            () => $$"""
                   var card = new ToolCard {
                     Title = "视频墙",
                     ProgressStyle = ToolCardProgressStyle.{{card.ProgressStyle}},
                     MoreMenu = menu
                   };
                   """);
    }
}
