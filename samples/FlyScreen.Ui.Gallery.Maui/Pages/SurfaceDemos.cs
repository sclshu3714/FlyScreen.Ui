using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Pages;

/// <summary>「表面」分类：Card / CardControl / CardAction / CardExpander / CardColor / ToolCard。</summary>
internal static class SurfaceDemos
{
    public static View Card()
    {
        var card = new Fui.Card
        {
            WidthRequest = 360,
            Content = DemoUi.Body("Card content"),
            Footer = DemoUi.Hint("Footer")
        };
        return DemoUi.Build(
            card,
            "Content + Footer",
            () => """
                  <ui:Card>
                    <ui:TextBlock Text="Card content"/>
                    <ui:Card.Footer>
                      <ui:TextBlock Text="Footer"/>
                    </ui:Card.Footer>
                  </ui:Card>
                  """,
            () => """var card = new Card { Content = new TextBlock { Text = "Card content" }, Footer = "Footer" };""");
    }

    public static View CardControl()
    {
        var status = new Fui.TextBlock
        {
            Text = "已开启",
            FontTypography = FontTypography.Caption,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 12, 0)
        };
        var toggle = new Fui.ToggleSwitch { IsChecked = true, VerticalOptions = LayoutOptions.Center };
        toggle.Toggled += (_, e) => status.Text = e.Value ? "已开启" : "已关闭";

        var card = new Fui.CardControl
        {
            WidthRequest = 420,
            Icon = DemoUi.Icon(Symbol.Message, 20),
            Header = DemoUi.Stack(
                new Fui.TextBlock { Text = "通知", FontTypography = FontTypography.BodyStrong },
                new Fui.TextBlock { Text = "接收推送与系统提醒", FontTypography = FontTypography.Caption, Margin = new Thickness(0, 2, 0, 0) }),
            Content = DemoUi.Row(0, status, toggle)
        };

        return DemoUi.Build(
            card,
            DemoUi.Stack(
                DemoUi.Hint("用途：设置页一行条目。左侧图标+标题，右侧放开关/按钮等。"),
                DemoUi.Hint("切换开关可看到右侧状态文案变化。", 8)),
            () => """
                  <ui:CardControl Header="通知" Icon="{x:Static icons:Symbol.Message}">
                    <ui:ToggleSwitch/>
                  </ui:CardControl>
                  """,
            () => """
                  var card = new CardControl
                  {
                      Header = "通知",
                      Icon = Symbol.Message,
                      Content = new ToggleSwitch()
                  };
                  """);
    }

    public static View CardAction()
    {
        var log = DemoUi.Hint("", 12);
        var action = new Fui.CardAction
        {
            WidthRequest = 360,
            Text = "Open settings",
            Icon = Symbol.Settings
        };
        action.Clicked += (_, _) => log.Text = "CardAction clicked";
        return DemoUi.Build(
            DemoUi.Stack(action, log),
            action,
            [("IsChevronVisible", "外观"), ("Text", "内容")],
            null,
            () => $$"""<ui:CardAction Icon="{x:Static icons:Symbol.Settings}" Text="Open settings" IsChevronVisible="{{action.IsChevronVisible}}"/>""",
            () => """var action = new CardAction { Text = "Open settings", Icon = Symbol.Settings };""");
    }

    public static View CardExpander()
    {
        var expander = new Fui.CardExpander
        {
            WidthRequest = 400,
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
                                     Icon="{x:Static icons:Symbol.Settings}">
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

    public static View CardColor()
    {
        var card = new Fui.CardColor
        {
            WidthRequest = 180,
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

    public static View ToolCard()
    {
        var card = new Fui.ToolCard
        {
            WidthRequest = 280,
            Title = "视频墙",
            Subtitle = "已安装 · 运行中",
            Icon = DemoUi.Icon(Symbol.Play, 18),
            StatusBrush = ThemeColors.Get("ToolCardRunningBg", Color.FromArgb("#1E3A5F")),
            IsProgressVisible = true,
            Progress = 42,
            ProgressStyle = ToolCardProgressStyle.Bar
        };

        var menu = new VerticalStackLayout { Spacing = 4, Padding = 8 };
        foreach (var title in new[] { "打开", "停止", "卸载" })
        {
            var item = new Fui.Button
            {
                Text = title,
                Appearance = ControlAppearance.Transparent,
                HorizontalOptions = LayoutOptions.Fill
            };
            item.Clicked += (_, _) =>
            {
                if (card.MoreMenu is { } flyout)
                    flyout.IsOpen = false;
            };
            menu.Children.Add(item);
        }

        card.MoreMenu = new Fui.Flyout
        {
            Placement = Fui.FlyoutPlacementMode.Bottom,
            Content = DemoUi.Surface(menu)
        };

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
                     MoreMenu = flyout
                   };
                   """);
    }
}
