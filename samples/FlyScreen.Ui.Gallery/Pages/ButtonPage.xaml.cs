using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Gallery.Controls;
using FlyScreen.Ui.Gallery.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Pages;

[DemoPage("Button", "基础", 10, Icon = "Add")]
public partial class ButtonPage : DemoPageBase
{
    private readonly Fui.Button _demoButton;
    private readonly Fui.TextBlock _clickLog;
    private readonly Fui.CheckBox _showIcon;
    private readonly DemoLayout _layout;
    private int _clicks;

    public ButtonPage()
    {
        InitializeComponent();
        _demoButton = new Fui.Button
        {
            Content = "Hello World",
            Appearance = ControlAppearance.Primary,
            Icon = new Fui.SymbolIcon(Symbol.Save)
        };
        _demoButton.Click += OnClick;
        _clickLog = new Fui.TextBlock
        {
            Margin = new Thickness(0, 16, 0, 0),
            FontTypography = FontTypography.Caption
        };

        _showIcon = new Fui.CheckBox { Content = "Show Icon", IsChecked = true, Margin = new Thickness(0, 8, 0, 0) };
        _showIcon.Checked += (_, _) => OnIconToggle();
        _showIcon.Unchecked += (_, _) => OnIconToggle();

        var propsFooter = new StackPanel { Children = { _showIcon } };

        _layout = DemoUi.Build(
            new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    _demoButton,
                    _clickLog,
                    DemoUi.Label("标题栏 Bracket（Bottom）", topMargin: 24),
                    BuildTitleBarMock(),
                    DemoUi.Label("八种 Bracket", topMargin: 20),
                    BuildBracketGrid()
                }
            },
            _demoButton,
            [
                ("Content", "内容"),
                ("Appearance", "外观"),
                ("Bracket", "外观"),
                ("IsEnabled", "常用"),
                ("ShowContent", "外观")
            ],
            propsFooter,
            () => SampleXaml,
            () => SampleCsharp);
        Content = _layout;
    }

    public override string SampleXaml =>
        $$"""
        <ui:Button Content="{{_demoButton.Content}}"
                   Appearance="{{_demoButton.Appearance}}"
                   Bracket="{{_demoButton.Bracket}}"
                   IsEnabled="{{_demoButton.IsEnabled}}"
                   ShowContent="{{_demoButton.ShowContent}}"
                   Icon="{ui:SymbolIcon Symbol=Save}" />
        """;

    public override string SampleCsharp =>
        $$"""
        var button = new Button
        {
            Content = "Hello World",
            Appearance = ControlAppearance.{{_demoButton.Appearance}},
            Bracket = ButtonBracketKind.{{_demoButton.Bracket}},
            ShowContent = {{(_demoButton.ShowContent ? "true" : "false")}},
            Icon = new SymbolIcon(Symbol.Save)
        };
        """;

    private static UIElement BuildTitleBarMock()
    {
        var grid = new Grid { Height = 40 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var bar = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 0, 0, 0),
            MinWidth = 360,
            Height = 40,
            Child = grid
        };

        var title = new Fui.TextBlock
        {
            Text = "FlyScreen",
            FontTypography = FontTypography.Body,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        Grid.SetColumn(title, 0);

        var caps = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top
        };

        caps.Children.Add(Caption(Symbol.WindowMinimize));
        var max = Caption(Symbol.WindowMaximize);
        var maximized = false;
        max.Click += (_, _) =>
        {
            maximized = !maximized;
            max.Icon = new Fui.SymbolIcon(maximized ? Symbol.WindowRestore : Symbol.WindowMaximize) { FontSize = 12 };
            max.ToolTip = maximized ? "还原" : "最大化";
        };
        caps.Children.Add(max);
        caps.Children.Add(Caption(Symbol.Close));
        Grid.SetColumn(caps, 1);

        grid.Children.Add(title);
        grid.Children.Add(caps);
        return bar;

        static Fui.Button Caption(Symbol symbol) => new()
        {
            Appearance = ControlAppearance.Transparent,
            Bracket = ButtonBracketKind.Bottom,
            BracketRadius = 5,
            BracketStrokeThickness = 0,
            BorderThickness = new Thickness(0),
            ShowContent = false,
            Icon = new Fui.SymbolIcon(symbol) { FontSize = 12 },
            Width = 46,
            Height = 28,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Top
        };
    }

    private static UIElement BuildBracketGrid()
    {
        var wrap = new WrapPanel();
        foreach (ButtonBracketKind kind in Enum.GetValues<ButtonBracketKind>())
        {
            if (kind == ButtonBracketKind.None)
                continue;

            var side = kind is ButtonBracketKind.Left or ButtonBracketKind.LeftFlared
                or ButtonBracketKind.Right or ButtonBracketKind.RightFlared;

            wrap.Children.Add(new StackPanel
            {
                Margin = new Thickness(8, 4, 8, 8),
                HorizontalAlignment = HorizontalAlignment.Center,
                Width = 120,
                Children =
                {
                    new Fui.Button
                    {
                        Content = kind.ToString().Replace("Flared", "*"),
                        Appearance = ControlAppearance.Transparent,
                        Bracket = kind,
                        BracketRadius = side ? 12 : 8,
                        BracketFlare = side ? 10 : 12,
                        Width = side ? 112 : 108,
                        Height = side ? 64 : 40,
                        Padding = new Thickness(8, 4, 8, 4),
                        FontSize = 11,
                        HorizontalAlignment = HorizontalAlignment.Center
                    },
                    new Fui.TextBlock
                    {
                        Text = kind.ToString(),
                        FontTypography = FontTypography.Caption,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 4, 0, 0)
                    }
                }
            });
        }

        return wrap;
    }

    private void OnIconToggle()
    {
        _demoButton.Icon = _showIcon.IsChecked == true ? new Fui.SymbolIcon(Symbol.Save) : null;
    }

    private void OnClick(object sender, RoutedEventArgs e)
    {
        _clicks++;
        _clickLog.Text = $"Clicked {_clicks}";
    }
}