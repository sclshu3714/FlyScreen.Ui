using System.Windows;
using System.Windows.Controls;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Bootstrap;
using FlyScreen.Ui.Gallery.Controls;
using FlyScreen.Ui.Gallery.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Pages;

/// <summary>新项目启用：完整可复制 csproj / App / Window / 主题 / 页面片段。</summary>
[DemoPage("启用", "Shell", 5, Icon = "Play")]
public sealed class GettingStartedPage : DemoPageBase
{
    public GettingStartedPage()
    {
        var snippets = LibraryBootstrapSamples.ForWpf;
        var stepCombo = new Fui.ComboBox
        {
            Width = 260,
            ItemsSource = snippets.Select(s => s.Title).ToList(),
            SelectedIndex = 0,
            Margin = new Thickness(0, 0, 0, 8)
        };
        string Current() =>
            stepCombo.SelectedIndex is >= 0 and var i && i < snippets.Count
                ? snippets[i].Content.Trim()
                : snippets[0].Content.Trim();

        var preview = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new Fui.TextBlock
                {
                    Text = "按右侧步骤复制到新项目对应位置",
                    FontTypography = FontTypography.BodyStrong,
                    HorizontalAlignment = HorizontalAlignment.Center
                },
                new Fui.TextBlock
                {
                    Text = "引用 FlyScreen.Ui.Wpf 后即可使用全部控件、ThemesDictionary/ControlsDictionary、SymbolIcon 图标库。",
                    FontTypography = FontTypography.Caption,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 420,
                    Margin = new Thickness(0, 8, 0, 20),
                    HorizontalAlignment = HorizontalAlignment.Center
                },
                new Fui.Button
                {
                    Content = "已启用示例",
                    Appearance = ControlAppearance.Primary,
                    Icon = new Fui.SymbolIcon(Symbol.Check) { FontSize = 16 },
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            }
        };

        Content = DemoUi.Build(
            preview,
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("选择步骤后，下方代码区即为可整段复制的启用内容。"),
                    DemoUi.Label("启用步骤", 8),
                    stepCombo,
                    DemoUi.Hint("顺序：工程引用 → App.xaml 主题/控件字典 → FluentWindow → 可选 ThemeService → 页面使用 ui: 控件。", 12)
                }
            },
            Current,
            Current);
    }
}
