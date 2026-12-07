using System.Windows;
using System.Windows.Controls;
using FlyScreen.Ui.Bootstrap;
using FlyScreen.Ui.Typography;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Pages;

public sealed class HelpPage : Page
{
    public HelpPage()
    {
        Background = System.Windows.Media.Brushes.Transparent;
        var panel = new StackPanel { MaxWidth = 860 };
        panel.Children.Add(Body(
            "FlyScreen.Ui Gallery 演示跨平台控件库。新项目请按下方「启用」步骤，将完整片段复制到对应文件即可引入控件、主题样式与图标库。"));
        panel.Children.Add(Heading("导航"));
        panel.Children.Add(Body("左侧图标轨按分类浏览；首页 Dashboard 展示热门控件；顶部可搜索。Shell →「启用」可切换各步骤并复制代码。"));
        panel.Children.Add(Heading("主题"));
        panel.Children.Add(Body("标题栏「壁纸」选择背景图并切到 Wallpaper；「主题」在浅色 / 深色 / 背景图之间循环。"));

        panel.Children.Add(Heading("WPF 启用（完整可复制）"));
        panel.Children.Add(Body("引用 FlyScreen.Ui.Wpf 会传递引入 FlyScreen.Ui 与 FlyScreen.Ui.Icons。按顺序粘贴："));
        foreach (var snip in LibraryBootstrapSamples.ForWpf)
            AppendSnippet(panel, snip.Title, snip.Content);

        panel.Children.Add(Heading("对标"));
        panel.Children.Add(Body("完整控件对标进度见仓库 docs/wpfui-parity.md。"));

        Content = new ScrollViewer
        {
            Padding = new Thickness(24),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = panel
        };
    }

    private static void AppendSnippet(Panel panel, string title, string code)
    {
        panel.Children.Add(new Fui.TextBlock
        {
            Text = title,
            FontTypography = FontTypography.BodyStrong,
            Margin = new Thickness(0, 8, 0, 6)
        });
        panel.Children.Add(new Fui.TextBox
        {
            Text = code.Trim(),
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            MinHeight = 120,
            MaxHeight = 360,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 16)
        });
    }

    private static Fui.TextBlock Heading(string text) => new()
    {
        Text = text,
        FontTypography = FontTypography.Subtitle,
        Margin = new Thickness(0, 8, 0, 8)
    };

    private static Fui.TextBlock Body(string text) => new()
    {
        Text = text,
        FontTypography = FontTypography.Body,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 0, 0, 12)
    };
}
