using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Typography;
using System.ComponentModel;
using Fui = FlyScreen.Ui.Avalonia.Controls;

namespace FlyScreen.Ui.Gallery.Avalonia.Pages;

/// <summary>「基础」分类，对标 WPF ButtonPage + SimpleDemoPages。</summary>
internal static class BasicDemos
{
    public static Control Button()
    {
        var demo = new Fui.Button
        {
            Content = "Hello World",
            Appearance = ControlAppearance.Primary,
            Icon = DemoUi.Icon(Symbol.Save)
        };
        var log = DemoUi.Hint("", 16);
        log.HorizontalAlignment = HorizontalAlignment.Center;
        var clicks = 0;
        demo.Click += (_, _) => log.Text = $"Clicked {++clicks}";

        return DemoUi.Build(
            DemoUi.Stack(demo, log),
            demo,
            [
                ("Content", "内容"),
                ("Appearance", "外观"),
                ("IsEnabled", "常用"),
                ("ShowContent", "外观")
            ],
            DemoUi.Check("Show Icon", true, on => demo.Icon = on ? DemoUi.Icon(Symbol.Save) : null),
            () => $$"""
                    <ui:Button Content="{{demo.Content}}"
                               Appearance="{{demo.Appearance}}"
                               IsEnabled="{{demo.IsEnabled}}"
                               ShowContent="{{demo.ShowContent}}"
                               Icon="{ui:SymbolIcon Symbol=Save}" />
                    """,
            () => $$"""
                    var button = new Button
                    {
                        Content = "Hello World",
                        Appearance = ControlAppearance.{{demo.Appearance}},
                        ShowContent = {{(demo.ShowContent ? "true" : "false")}},
                        Icon = new SymbolIcon { Symbol = Symbol.Save }
                    };
                    """);
    }

    public static Control TextBlock()
    {
        var block = new Fui.TextBlock { Text = "FlyScreen.Ui Typography", FontTypography = FontTypography.Subtitle };
        return DemoUi.Build(
            block,
            block,
            [("FontTypography", "字体")],
            null,
            () => $"""<ui:TextBlock Text="FlyScreen.Ui Typography" FontTypography="{block.FontTypography}" />""",
            () => """var block = new TextBlock { Text = "...", FontTypography = FontTypography.Subtitle };""");
    }

    public static Control TextBox()
    {
        var box = new Fui.TextBox
        {
            Width = 280,
            PlaceholderText = "Type here...",
            Icon = Symbol.Search,
            IsIconEnabled = true,
            IconPlacement = Fui.IconPlacement.Left
        };
        var iconPick = DemoUi.EnumCombo(Symbol.Search, s => box.Icon = s);
        return DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("IsEnabled", "常用"),
                ("Text", "常用"),
                ("IsIconEnabled", "图标"),
                ("IconPlacement", "图标")
            ],
            DemoUi.Stack(
                DemoUi.Hint("IsIconEnabled 启停；下方可从 Symbol 图标库动态切换；IconPlacement 左/右。"),
                iconPick),
            () =>
            {
                var symbol = box.Icon is Symbol s ? s : Symbol.Search;
                return $$"""
                       <ui:TextBox PlaceholderText="{{box.PlaceholderText}}"
                                   IsIconEnabled="{{box.IsIconEnabled}}"
                                   Icon="{x:Static icons:Symbol.{{symbol}}}"
                                   IconPlacement="{{box.IconPlacement}}" />
                       """;
            },
            () =>
            {
                var symbol = box.Icon is Symbol s ? s : Symbol.Search;
                return $$"""
                      var box = new TextBox
                      {
                          PlaceholderText = "Type here...",
                          IsIconEnabled = {{box.IsIconEnabled.ToString().ToLowerInvariant()}},
                          Icon = Symbol.{{symbol}},
                          IconPlacement = IconPlacement.{{box.IconPlacement}}
                      };
                      """;
            });
    }

    public static Control PasswordBox()
    {
        var box = new Fui.PasswordBox { Width = 280, PlaceholderText = "Password" };
        return DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("RevealButtonEnabled", "常用"),
                ("IsPasswordRevealed", "常用")
            ],
            null,
            () => $$"""
                    <ui:PasswordBox PlaceholderText="{{box.PlaceholderText}}"
                                    RevealButtonEnabled="{{box.RevealButtonEnabled}}" />
                    """,
            () => """
                  var box = new PasswordBox
                  {
                      PlaceholderText = "Password",
                      RevealButtonEnabled = true
                  };
                  """);
    }

    public static Control NumberBox()
    {
        var box = new Fui.NumberBox
        {
            Width = 200,
            Value = 10,
            Minimum = 0,
            Maximum = 100,
            FormatString = "0.0"
        };
        return DemoUi.Build(
            box,
            box,
            [
                ("Value", "数值"),
                ("Minimum", "数值"),
                ("Maximum", "数值"),
                ("FormatString", "数值"),
                ("SpinButtonVisible", "数值")
            ],
            null,
            () => $"""<ui:NumberBox Value="{box.Value}" Minimum="0" Maximum="100" FormatString="0.0" />""",
            () => """var box = new NumberBox { Value = 10, Minimum = 0, Maximum = 100, FormatString = "0.0" };""");
    }

    public static Control Slider()
    {
        var slider = new Fui.Slider
        {
            Width = 320,
            Minimum = 0,
            Maximum = 100,
            Value = 40
        };
        var valueLabel = DemoUi.Label(slider.Value.ToString("0"));
        slider.ValueChanged += (_, _) => valueLabel.Text = slider.Value.ToString("0");

        var disabled = new Fui.Slider
        {
            Width = 320,
            Minimum = 0,
            Maximum = 100,
            Value = 3,
            IsEnabled = false
        };

        var tick = new Fui.Slider
        {
            Width = 320,
            Minimum = 0,
            Maximum = 100,
            Value = 10,
            TickFrequency = 5,
            TickPlacement = TickPlacement.TopLeft
        };

        var tipTop = new Fui.Slider
        {
            Width = 320,
            Maximum = 100,
            Value = 60,
            TickFrequency = 10,
            TickPlacement = TickPlacement.BottomRight
        };
        Fui.SliderTip.SetIsVisible(tipTop, true);
        Fui.SliderTip.SetPlacement(tipTop, SliderPlacement.Top);

        var tipBottom = new Fui.Slider
        {
            Width = 320,
            Maximum = 100,
            Value = 5
        };
        Fui.SliderTip.SetIsVisible(tipBottom, true);
        Fui.SliderTip.SetPlacement(tipBottom, SliderPlacement.Bottom);

        var vertical = new Fui.Slider
        {
            Height = 160,
            Value = 35,
            Orientation = Orientation.Vertical
        };

        return DemoUi.Build(
            DemoUi.Stack(
                DemoUi.Label("亮度"), slider, valueLabel,
                DemoUi.Label("禁用", 12), disabled,
                DemoUi.Label("刻度", 12), tick,
                DemoUi.Label("气泡（上方）", 12), tipTop,
                DemoUi.Label("气泡（下方）", 12), tipBottom,
                DemoUi.Label("竖向", 12), vertical),
            slider,
            [
                ("Value", "数值"),
                ("Minimum", "数值"),
                ("Maximum", "数值")
            ],
            null,
            () => """<ui:Slider Minimum="0" Maximum="100" Value="40" Width="320" />""",
            () => """var slider = new Slider { Minimum = 0, Maximum = 100, Value = 40 };""");
    }

    public static Control ToggleSwitch()
    {
        var toggle = new Fui.ToggleSwitch { Content = "Wi-Fi", IsChecked = true };
        return DemoUi.Build(
            toggle,
            toggle,
            [("IsChecked", "状态"), ("Content", "内容")],
            null,
            () => $"""<ui:ToggleSwitch Content="Wi-Fi" IsChecked="{toggle.IsChecked}" />""",
            () => """var toggle = new ToggleSwitch { Content = "Wi-Fi", IsChecked = true };""");
    }

    public static Control HyperlinkButton()
    {
        var link = new Fui.HyperlinkButton
        {
            Content = "Open documentation",
            NavigateUri = new Uri("https://github.com/lepoco/wpfui")
        };
        return DemoUi.Build(
            link,
            DemoUi.Hint("Click opens NavigateUri"),
            () => """
                  <ui:HyperlinkButton Content="Open documentation"
                                      NavigateUri="https://github.com/lepoco/wpfui" />
                  """,
            () => """
                  var link = new HyperlinkButton {
                      Content = "Open documentation",
                      NavigateUri = new Uri("https://github.com/lepoco/wpfui")
                  };
                  """);
    }

    public static Control ToolBar()
    {
        var bar = new Fui.ToolBar
        {
            Width = 420,
            DisplayMode = Fui.ToolBarDisplayMode.Auto,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        void Add(string header, Symbol symbol, Fui.ToolBarItemDock dock) =>
            bar.Items.Add(new Fui.ToolBarItem { Header = header, Icon = DemoUi.Icon(symbol), Dock = dock });
        Add("主页", Symbol.Home, Fui.ToolBarItemDock.Left);
        Add("搜索", Symbol.Search, Fui.ToolBarItemDock.Left);
        Add("新建", Symbol.Add, Fui.ToolBarItemDock.Left);
        Add("保存", Symbol.Save, Fui.ToolBarItemDock.Left);
        Add("设置", Symbol.Settings, Fui.ToolBarItemDock.Right);
        Add("更多设置", Symbol.More, Fui.ToolBarItemDock.Right);

        return DemoUi.Build(
            bar,
            bar,
            [("DisplayMode", "布局"), ("Width", "布局")],
            DemoUi.Hint("Auto：很宽时图标+文字；显示不全时隐藏文字只留图标；图标仍不全时加入「更多」（菜单内图标+文字）。"),
            () => """
                  <ui:ToolBar DisplayMode="Auto">
                    <ui:ToolBarItem Header="主页" Dock="Left" Icon="{ui:SymbolIcon Symbol=Home}"/>
                    <ui:ToolBarItem Header="设置" Dock="Right" Icon="{ui:SymbolIcon Symbol=Settings}"/>
                  </ui:ToolBar>
                  """,
            () => """
                  var bar = new ToolBar { DisplayMode = ToolBarDisplayMode.Auto };
                  bar.Items.Add(new ToolBarItem { Header = "主页", Dock = ToolBarItemDock.Left, Icon = new SymbolIcon { Symbol = Symbol.Home } });
                  """);
    }

    public static Control CheckBox()
    {
        var box = new Fui.CheckBox { Content = "Enable feature", IsChecked = true };
        return DemoUi.Build(
            box,
            box,
            [("IsChecked", "状态"), ("Content", "内容")],
            null,
            () => $"""<ui:CheckBox Content="Enable feature" IsChecked="{box.IsChecked}" />""",
            () => """var box = new CheckBox { Content = "Enable feature", IsChecked = true };""");
    }

    public static Control DropDownButton()
    {
        var log = DemoUi.Hint("", 12);
        var btn = new Fui.DropDownButton { Content = "操作", Appearance = ControlAppearance.Secondary };
        btn.Flyout = Menu(log, ("复制", Symbol.Copy), ("粘贴", Symbol.Paste));
        return DemoUi.Build(
            DemoUi.Stack(btn, log),
            btn,
            [("IsDropDownOpen", "状态"), ("Content", "内容"), ("Appearance", "外观")],
            DemoUi.Hint("Flyout = ContextMenu"),
            () => """
                  <ui:DropDownButton Content="操作">
                    <ui:DropDownButton.Flyout>
                      <ContextMenu>...</ContextMenu>
                    </ui:DropDownButton.Flyout>
                  </ui:DropDownButton>
                  """,
            () => """var btn = new DropDownButton { Content = "操作", Flyout = menu };""");
    }

    public static Control SplitButton()
    {
        var log = DemoUi.Hint("点击主区触发主操作；点右侧展开菜单。", 12);
        var btn = new Fui.SplitButton { Content = "保存", CornerRadius = new CornerRadius(6, 0, 0, 6) };
        btn.Flyout = Menu(log, ("另存为…", Symbol.Save), ("导出…", Symbol.Share));
        btn.Click += (_, _) => log.Text = "主按钮：保存";
        var arrow = new Fui.Button
        {
            Icon = DemoUi.Icon(Symbol.ChevronDown, 12),
            Padding = new Thickness(8, 6),
            CornerRadius = new CornerRadius(0, 6, 6, 0),
            Margin = new Thickness(1, 0, 0, 0)
        };
        arrow.Click += (_, _) => btn.ToggleDropDown();

        return DemoUi.Build(
            DemoUi.Stack(DemoUi.Row(0, btn, arrow), log),
            DemoUi.Stack(DemoUi.Hint("主按钮点击 + 右侧下拉（需设置 Flyout）")),
            () => """
                  <ui:SplitButton Content="保存">
                    <ui:SplitButton.Flyout>
                      <ContextMenu>
                        <MenuItem Header="另存为…"/>
                        <MenuItem Header="导出…"/>
                      </ContextMenu>
                    </ui:SplitButton.Flyout>
                  </ui:SplitButton>
                  """,
            () => """
                  var btn = new SplitButton { Content = "保存" };
                  btn.Flyout = new ContextMenu { Items = { new MenuItem { Header = "另存为…" } } };
                  btn.ToggleDropDown();
                  """);
    }

    public static Control ComboBox()
    {
        var plain = new System.Collections.ObjectModel.ObservableCollection<string>(
            ["Primary", "Secondary", "Success", "Danger"]);
        var combo = new Fui.ComboBox { Width = 220 };
        var status = DemoUi.Hint("可选 Icon（Symbol）：列表与选中态共用");

        void LoadIcons()
        {
            combo.ItemsSource = null;
            combo.Items.Clear();
            foreach (var (text, symbol) in new[]
                     {
                         ("Primary", Symbol.Home), ("Secondary", Symbol.Settings),
                         ("Success", Symbol.Check), ("Danger", Symbol.Warning)
                     })
            {
                combo.Items.Add(new Fui.ComboBoxItem
                {
                    Icon = symbol,
                    Content = DemoUi.Row(8, DemoUi.Icon(symbol), new Fui.TextBlock { Text = text })
                });
            }
            combo.SelectedIndex = Math.Min(1, combo.ItemCount - 1);
        }

        LoadIcons();
        combo.ItemDeleting += (_, e) =>
            status.Text = $"ItemDeleting: {e.Item} (Index={e.Index})";
        combo.ItemDeleted += (_, e) =>
            status.Text = $"已删除: {e.Item}";

        var showIcons = DemoUi.Check("Show Icons", true, on =>
        {
            if (on)
            {
                LoadIcons();
                return;
            }
            combo.Items.Clear();
            combo.ItemsSource = plain;
            combo.SelectedIndex = plain.Count > 0 ? Math.Min(1, plain.Count - 1) : -1;
        });
        var showDelete = DemoUi.Check("Show Delete Button", false, on =>
            combo.IsDeleteButtonVisible = on);

        return DemoUi.Build(
            combo,
            combo,
            [("SelectedIndex", "选择"), ("IsDeleteButtonVisible", "显示删除")],
            DemoUi.Stack(status, showIcons, showDelete),
            () => combo.IsDeleteButtonVisible
                ? """
                  <ui:ComboBox IsDeleteButtonVisible="True">
                    <ui:ComboBoxItem Content="Primary" Icon="{x:Static icons:Symbol.Home}"/>
                  </ui:ComboBox>
                  """
                : showIcons.IsChecked == true
                    ? """
                      <ui:ComboBox>
                        <ui:ComboBoxItem Content="Primary" Icon="{x:Static icons:Symbol.Home}"/>
                        <ui:ComboBoxItem Content="Secondary" Icon="{x:Static icons:Symbol.Settings}"/>
                      </ui:ComboBox>
                      """
                    : """<ui:ComboBox ItemsSource="{Binding Items}" SelectedIndex="0"/>""",
            () => combo.IsDeleteButtonVisible
                ? """
                  combo.IsDeleteButtonVisible = true;
                  combo.ItemDeleting += (s, e) => { /* 业务；e.Cancel = true 可取消 */ };
                  """
                : showIcons.IsChecked == true
                    ? """var item = new ComboBoxItem { Content = "Primary", Icon = Symbol.Home };"""
                    : """var combo = new ComboBox { ItemsSource = items, SelectedIndex = 0 };""");
    }

    public static Control Anchor()
    {
        var anchor = new Fui.Anchor { Content = "打开文档", NavigateUri = new Uri("https://example.com") };
        return DemoUi.Build(
            anchor,
            DemoUi.Hint("NavigateUri 超链接"),
            () => """<ui:Anchor Content="打开文档" NavigateUri="https://example.com"/>""",
            () => """var a = new Anchor { Content = "打开文档", NavigateUri = new Uri("https://example.com") };""");
    }

    public static Control AutoSuggestBox()
    {
        var box = new Fui.AutoSuggestBox
        {
            Width = 280,
            PlaceholderText = "搜索控件…",
            Icon = DemoUi.Icon(Symbol.Search),
            IconPlacement = Fui.IconPlacement.Right,
            ItemsSource = new[] { "Button", "ProgressBar", "NavigationView", "DataGrid", "TreeView" }
        };
        var log = DemoUi.Hint("", 8);
        box.SuggestionChosen += (_, e) => log.Text = $"Chosen: {e.SelectedItem}";
        box.QuerySubmitted += (_, e) => log.Text = $"Query: {e.QueryText}";

        return DemoUi.Build(
            box,
            box,
            [("PlaceholderText", "常用"), ("IconPlacement", "外观")],
            DemoUi.Stack(
                DemoUi.Hint("输入过滤建议；放大镜可通过 IconPlacement 放左/右。"),
                log),
            () => $$"""
                    <ui:AutoSuggestBox PlaceholderText="搜索…"
                                       Icon="{ui:SymbolIcon Search}"
                                       IconPlacement="{{box.IconPlacement}}"
                                       ItemsSource="{Binding}"/>
                    """,
            () => """
                  var box = new AutoSuggestBox
                  {
                      PlaceholderText = "搜索…",
                      Icon = new SymbolIcon { Symbol = Symbol.Search },
                      IconPlacement = IconPlacement.Right,
                      ItemsSource = items
                  };
                  """);
    }

    public static Control CalendarDatePicker()
    {
        var picker = new Fui.CalendarDatePicker { Width = 220, SelectedDate = DateTime.Today, PlaceholderText = "选择日期" };
        return DemoUi.Build(
            picker,
            picker,
            [("SelectedDate", "日期"), ("PlaceholderText", "日期"), ("Format", "日期")],
            DemoUi.Hint("SelectedDate"),
            () => $"""<ui:CalendarDatePicker SelectedDate="{picker.SelectedDate:yyyy-MM-dd}"/>""",
            () => """var picker = new CalendarDatePicker { SelectedDate = DateTime.Today };""");
    }

    public static Control TimePicker()
    {
        var picker = new Fui.TimePicker
        {
            SelectedTime = DateTime.Now.TimeOfDay,
            ClockIdentifier = Fui.TimePicker.Clock24Hour
        };
        return DemoUi.Build(
            picker,
            picker,
            [("SelectedTime", "时间"), ("ClockIdentifier", "时间")],
            DemoUi.Hint("SelectedTime / ClockIdentifier"),
            () => $"""<ui:TimePicker ClockIdentifier="{picker.ClockIdentifier}"/>""",
            () => """var picker = new TimePicker { SelectedTime = TimeSpan.FromHours(14) };""");
    }

    public static Control ColorPicker()
    {
        var picker = new Fui.ColorPicker
        {
            Width = 220,
            SelectedColor = Color.Parse("#2563EB")
        };
        return DemoUi.Build(
            picker,
            picker,
            [("SelectedColor", "颜色"), ("IsAlphaEnabled", "颜色"), ("PlaceholderText", "颜色")],
            DemoUi.Hint("色块 + 十六进制；下拉可调 HSV / 透明度 / 主题与常用预设。"),
            () => $"""<ui:ColorPicker SelectedColor="{picker.DisplayText}" IsAlphaEnabled="{picker.IsAlphaEnabled}"/>""",
            () => $$"""var picker = new ColorPicker { SelectedColor = Color.Parse("{{picker.DisplayText}}") };""");
    }

    public static Control RichTextBox()
    {
        var box = new Fui.RichTextBox { Width = 320, Height = 120, PlaceholderText = "输入富文本…" };
        return DemoUi.Build(
            box,
            box,
            [("PlaceholderText", "常用")],
            DemoUi.Hint("PlaceholderText"),
            () => $"""<ui:RichTextBox PlaceholderText="{box.PlaceholderText}"/>""",
            () => """var box = new RichTextBox { PlaceholderText = "输入富文本…" };""");
    }

    public static Control ButtonEdit()
    {
        var edit = new Fui.ButtonEdit
        {
            Width = 360,
            NullText = "搜索或选择路径…",
            IsTextEditable = true,
            AllowDefaultButton = true
        };
        edit.AddButton(new Fui.ButtonEditItem { GlyphKind = ButtonEditGlyphKind.Search, Mode = ButtonEditMode.None });
        return DemoUi.Build(
            edit,
            edit,
            [
                ("NullText", "常用"),
                ("IsTextEditable", "常用"),
                ("AllowDefaultButton", "常用"),
                ("IsReadOnly", "常用")
            ],
            DemoUi.Hint("尾钮 OpenFile / Custom 等见 WPF Gallery ButtonEdit 完整示例。"),
            () => """<ui:ButtonEdit NullText="搜索或选择路径…"/>""",
            () => """var edit = new ButtonEdit { NullText = "…" }; edit.AddButton(new ButtonEditItem { GlyphKind = ButtonEditGlyphKind.Search });""");
    }

    public static Control SegmentedControl()
    {
        var seg = new Fui.SegmentedControl { SelectedIndex = 1 };
        seg.Items.Add(new Fui.SegmentedControlItem { Content = "1×4" });
        seg.Items.Add(new Fui.SegmentedControlItem { Content = "2×2" });
        seg.Items.Add(new Fui.SegmentedControlItem { Content = "列表" });
        return DemoUi.Build(
            seg,
            seg,
            [("SelectedIndex", "选择")],
            DemoUi.Hint("对标 SegBtn / SegBtnActive（SoftPrimary 选中）。"),
            () => """
                  <ui:SegmentedControl SelectedIndex="1">
                    <ui:SegmentedControlItem Content="1×4"/>
                  </ui:SegmentedControl>
                  """,
            () => """
                  var seg = new SegmentedControl { SelectedIndex = 0 };
                  seg.Items.Add(new SegmentedControlItem { Content = "A" });
                  """);
    }

    public static Control ButtonGroup()
    {
        static Fui.Button TextBtn(string text) => new()
        {
            Content = text,
            Appearance = ControlAppearance.Secondary,
            Height = 32,
            Padding = new Thickness(12, 0)
        };
        static Fui.Button IconTextBtn(string text, Symbol symbol) => new()
        {
            Content = text,
            Icon = DemoUi.Icon(symbol),
            Appearance = ControlAppearance.Secondary,
            Height = 32,
            Padding = new Thickness(12, 0)
        };
        static Fui.Button IconBtn(Symbol symbol) => new()
        {
            ShowContent = false,
            Icon = DemoUi.Icon(symbol),
            Appearance = ControlAppearance.Secondary,
            MinWidth = 36,
            Height = 32,
            Padding = new Thickness(8, 0)
        };

        var interactive = new Fui.ButtonGroup
        {
            Spacing = 0,
            Layout = FlyScreen.Ui.Controls.ButtonGroupLayout.Stack
        };
        interactive.Items.Add(IconTextBtn("打开", Symbol.Home));
        interactive.Items.Add(IconTextBtn("保存", Symbol.Save));
        interactive.Items.Add(TextBtn("仅文字"));
        interactive.Items.Add(IconBtn(Symbol.Settings));
        interactive.Items.Add(IconBtn(Symbol.More));

        var spaced = new Fui.ButtonGroup { Spacing = 8 };
        spaced.Items.Add(TextBtn("按钮"));
        spaced.Items.Add(TextBtn("按钮"));
        spaced.Items.Add(TextBtn("按钮"));

        var withSep = new Fui.ButtonGroup { Spacing = 0, Layout = FlyScreen.Ui.Controls.ButtonGroupLayout.Stack };
        withSep.Items.Add(TextBtn("编辑"));
        withSep.Items.Add(TextBtn("复制"));
        withSep.Items.Add(new Fui.ButtonGroupSeparator());
        withSep.Items.Add(TextBtn("删除"));

        var beginGroup = new Fui.ButtonGroup { Spacing = 0, Layout = FlyScreen.Ui.Controls.ButtonGroupLayout.Stack };
        beginGroup.Items.Add(TextBtn("加粗"));
        beginGroup.Items.Add(TextBtn("斜体"));
        var underline = TextBtn("下划线");
        Fui.ButtonGroup.SetBeginGroup(underline, true);
        beginGroup.Items.Add(underline);

        var vertical = new Fui.ButtonGroup
        {
            Orientation = Orientation.Vertical,
            Spacing = 0
        };
        vertical.Items.Add(TextBtn("上"));
        vertical.Items.Add(TextBtn("中"));
        vertical.Items.Add(TextBtn("下"));

        var preview = new StackPanel
        {
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                DemoUi.Label("交互组（改右侧 Spacing / Orientation）"),
                interactive,
                DemoUi.Label("Spacing = 8（全圆角）"),
                spaced,
                DemoUi.Label("显式 Separator（两侧默认 4）"),
                withSep,
                DemoUi.Label("BeginGroup=true"),
                beginGroup,
                DemoUi.Label("纵向 Spacing = 0"),
                vertical
            }
        };

        return DemoUi.Build(
            preview,
            interactive,
            [
                ("Spacing", "布局"),
                ("Orientation", "布局"),
                ("Layout", "布局"),
                ("ItemCornerRadius", "外观"),
                ("DefaultSeparatorSpacingBefore", "分隔"),
                ("DefaultSeparatorSpacingAfter", "分隔")
            ],
            DemoUi.Hint("Separator / BeginGroup 切段；段内 Spacing=0 时内接直角，仅段外沿圆角。"),
            () => $$"""
                  <ui:ButtonGroup Spacing="{{interactive.Spacing}}">
                    <ui:Button Content="编辑"/>
                    <ui:ButtonGroupSeparator/>
                    <ui:Button Content="删除" ui:ButtonGroup.BeginGroup="True"/>
                  </ui:ButtonGroup>
                  """,
            () => $$"""
                  var group = new ButtonGroup { Spacing = {{interactive.Spacing}} };
                  group.Items.Add(new Button { Content = "编辑" });
                  group.Items.Add(new ButtonGroupSeparator());
                  var del = new Button { Content = "删除" };
                  ButtonGroup.SetBeginGroup(del, true);
                  group.Items.Add(del);
                  """);
    }

    public static Control PropertyGrid()
    {
        var sample = new PropertyGridDemoModel();
        var options = new PropertyGridDemoOptions();
        var grid = new Fui.PropertyGrid
        {
            SelectedObject = sample,
            Width = 500,
            MinHeight = 420,
            VerticalAlignment = VerticalAlignment.Top,
            MinTitleWidth = 120,
            MaxTitleWidth = 200,
            ShowSortButton = true
        };

        options.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(PropertyGridDemoOptions.ShowSortButton):
                    grid.ShowSortButton = options.ShowSortButton;
                    break;
                case nameof(PropertyGridDemoOptions.MinTitleWidth):
                    grid.MinTitleWidth = options.MinTitleWidth;
                    break;
                case nameof(PropertyGridDemoOptions.MaxTitleWidth):
                    grid.MaxTitleWidth = options.MaxTitleWidth;
                    break;
                case nameof(PropertyGridDemoOptions.ViewMode):
                    grid.ViewMode = options.ViewMode;
                    break;
            }
        };

        var mirror = new StackPanel { Width = 500, Margin = new Thickness(0, 16, 0, 0) };
        mirror.Children.Add(Mirror(sample, "String", () => sample.String ?? ""));
        mirror.Children.Add(Mirror(sample, "Enum", () => sample.Enum.ToString()));
        mirror.Children.Add(Mirror(sample, "Integer", () => sample.Integer.ToString()));
        mirror.Children.Add(Mirror(sample, "Boolean", () => sample.Boolean.ToString()));
        mirror.Children.Add(Mirror(sample, "HorizontalAlignment", () => sample.HorizontalAlignment.ToString()));
        mirror.Children.Add(Mirror(sample, "VerticalAlignment", () => sample.VerticalAlignment.ToString()));
        mirror.Children.Add(Mirror(sample, "ImageSource", () => sample.ImageSource?.ToString() ?? ""));

        var preview = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { grid, mirror }
        };

        return DemoUi.Build(
            preview,
            DemoUi.Props(options,
                (nameof(PropertyGridDemoOptions.ShowSortButton), "工具栏"),
                (nameof(PropertyGridDemoOptions.ViewMode), "工具栏"),
                (nameof(PropertyGridDemoOptions.MinTitleWidth), "布局"),
                (nameof(PropertyGridDemoOptions.MaxTitleWidth), "布局")),
            () => """
                  <ui:PropertyGrid SelectedObject="{Binding DemoModel}"
                                   MinTitleWidth="120" MaxTitleWidth="200"
                                   ShowSortButton="True"/>
                  """,
            () => $$"""
                  var model = new PropertyGridDemoModel
                  {
                      String = "{{sample.String}}",
                      Integer = {{sample.Integer}},
                      Boolean = {{sample.Boolean.ToString().ToLowerInvariant()}},
                      Enum = Gender.{{sample.Enum}},
                      HorizontalAlignment = HorizontalAlignment.{{sample.HorizontalAlignment}},
                      VerticalAlignment = VerticalAlignment.{{sample.VerticalAlignment}}
                  };
                  var grid = new PropertyGrid { SelectedObject = model, Width = 500 };
                  """);
    }

    private static Control Mirror(INotifyPropertyChanged source, string title, Func<string> value)
    {
        var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var label = new Fui.TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center };
        var box = new Fui.TextBox { Text = value(), IsReadOnly = true, Height = 32 };
        source.PropertyChanged += (_, _) =>
        {
            var t = value();
            if (box.Text != t) box.Text = t;
        };
        Grid.SetColumn(label, 0);
        Grid.SetColumn(box, 1);
        row.Children.Add(label);
        row.Children.Add(box);
        return row;
    }

    private sealed class PropertyGridDemoOptions : INotifyPropertyChanged
    {
        private bool _showSortButton = true;
        private double _minTitleWidth = 120;
        private double _maxTitleWidth = 200;
        private PropertyGridViewMode _viewMode = PropertyGridViewMode.Categorized;

        public bool ShowSortButton
        {
            get => _showSortButton;
            set { _showSortButton = value; OnChanged(nameof(ShowSortButton)); }
        }

        public PropertyGridViewMode ViewMode
        {
            get => _viewMode;
            set { _viewMode = value; OnChanged(nameof(ViewMode)); }
        }

        public double MinTitleWidth
        {
            get => _minTitleWidth;
            set { _minTitleWidth = value; OnChanged(nameof(MinTitleWidth)); }
        }

        public double MaxTitleWidth
        {
            get => _maxTitleWidth;
            set { _maxTitleWidth = value; OnChanged(nameof(MaxTitleWidth)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private sealed class PropertyGridDemoModel : INotifyPropertyChanged
    {
        private string _string = "TestString";
        private int _integer = 98;
        private bool _boolean = true;
        private Gender _enum = Gender.Female;
        private HorizontalAlignment _horizontalAlignment = HorizontalAlignment.Left;
        private VerticalAlignment _verticalAlignment = VerticalAlignment.Stretch;
        private global::Avalonia.Media.Imaging.Bitmap? _imageSource;

        [Category("Category1")]
        public string String
        {
            get => _string;
            set { _string = value; OnChanged(); }
        }

        [Category("Category1")]
        public Gender Enum
        {
            get => _enum;
            set { _enum = value; OnChanged(); }
        }

        [Category("杂项")]
        public int Integer
        {
            get => _integer;
            set { _integer = value; OnChanged(); }
        }

        [Category("杂项")]
        public bool Boolean
        {
            get => _boolean;
            set { _boolean = value; OnChanged(); }
        }

        [Category("杂项")]
        public HorizontalAlignment HorizontalAlignment
        {
            get => _horizontalAlignment;
            set { _horizontalAlignment = value; OnChanged(); }
        }

        [Category("杂项")]
        public VerticalAlignment VerticalAlignment
        {
            get => _verticalAlignment;
            set { _verticalAlignment = value; OnChanged(); }
        }

        [Category("杂项")]
        public global::Avalonia.Media.Imaging.Bitmap? ImageSource
        {
            get => _imageSource;
            set { _imageSource = value; OnChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private enum Gender
    {
        Male,
        Female
    }

    private static ContextMenu Menu(Fui.TextBlock log, params (string Header, Symbol Icon)[] items)
    {
        var menu = new ContextMenu();
        foreach (var (header, icon) in items)
        {
            var item = new MenuItem { Header = header, Icon = DemoUi.Icon(icon) };
            item.Click += (_, _) => log.Text = $"菜单：{header}";
            menu.Items.Add(item);
        }
        return menu;
    }
}
