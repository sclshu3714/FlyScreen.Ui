using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Typography;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Validation;
using System.ComponentModel;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Pages;

/// <summary>「基础」分类，对标 WPF ButtonPage + SimpleDemoPages。</summary>
internal static class BasicDemos
{
    private const string SaveGlyph = "\uE74E";

    public static View Button()
    {
        var demo = new Fui.Button
        {
            Text = "Hello World",
            Appearance = ControlAppearance.Primary,
            Icon = DemoUi.Icon(Symbol.Save)
        };
        var showIcon = true;
        var log = DemoUi.Hint("", 16);
        log.HorizontalOptions = LayoutOptions.Center;
        var clicks = 0;
        demo.Clicked += (_, _) => log.Text = $"Clicked {++clicks}";

        return DemoUi.Build(
            DemoUi.Stack(demo, log),
            demo,
            [
                ("Text", "内容"),
                ("Appearance", "外观"),
                ("IsEnabled", "常用"),
                ("ShowContent", "外观")
            ],
            DemoUi.Check("Show Icon", true, on =>
            {
                showIcon = on;
                demo.Icon = showIcon ? DemoUi.Icon(Symbol.Save) : null;
            }),
            () => $$"""
                    <ui:Button Text="{{demo.Text}}"
                               Appearance="{{demo.Appearance}}"
                               IsEnabled="{{demo.IsEnabled}}"
                               ShowContent="{{demo.ShowContent}}"
                               Icon="{ui:SymbolIcon Symbol=Save}" />
                    """,
            () => $$"""
                    var button = new Button
                    {
                        Text = "Hello World",
                        Appearance = ControlAppearance.{{demo.Appearance}},
                        ShowContent = {{(demo.ShowContent ? "true" : "false")}},
                        Icon = new SymbolIcon(Symbol.Save)
                    };
                    """);
    }

    public static View TextBlock()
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

    public static View TextBox()
    {
        var box = new Fui.TextBox
        {
            WidthRequest = 280,
            PlaceholderText = "Type here...",
            Icon = Symbol.Search,
            IsIconEnabled = true,
            IconPlacement = Fui.IconPlacement.Left,
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Email
        };
        var iconPick = DemoUi.EnumPicker(Symbol.Search, s => box.Icon = s);
        return DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("IsEnabled", "常用"),
                ("IsIconEnabled", "图标"),
                ("IconPlacement", "图标"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.Stack(
                DemoUi.Hint("IsIconEnabled 启停；下方可从 Symbol 图标库动态切换；IconPlacement 左/右。"),
                iconPick,
                DemoUi.ValidationFooter(box)),
            () =>
            {
                var symbol = box.Icon is Symbol s ? s : Symbol.Search;
                return $$"""
                       <ui:TextBox PlaceholderText="{{box.PlaceholderText}}"
                                   IsEnabled="{{box.IsEnabled}}"
                                   IsIconEnabled="{{box.IsIconEnabled}}"
                                   Icon="{x:Static icons:Symbol.{{symbol}}}"
                                   IconPlacement="{{box.IconPlacement}}"
                                   {{DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}} />
                       """;
            },
            () =>
            {
                var symbol = box.Icon is Symbol s ? s : Symbol.Search;
                return $$"""
                      var box = new TextBox
                      {
                          PlaceholderText = "{{box.PlaceholderText}}",
                          IsEnabled = {{box.IsEnabled.ToString().ToLowerInvariant()}},
                          IsIconEnabled = {{box.IsIconEnabled.ToString().ToLowerInvariant()}},
                          Icon = Symbol.{{symbol}},
                          IconPlacement = IconPlacement.{{box.IconPlacement}},
                          {{DemoUi.ValidationCs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}}
                      };
                      var group = new InputValidationGroup();
                      group.Add(box);
                      if (!group.ValidateAll()) return;
                      """;
            });
    }

    public static View PasswordBox()
    {
        var box = new Fui.PasswordBox
        {
            WidthRequest = 280,
            PlaceholderText = "Password",
            RevealButtonEnabled = true,
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Regex,
            ValidationPattern = ".{6,}"
        };
        return DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("RevealButtonEnabled", "常用"),
                ("IsPasswordRevealed", "常用"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(box),
            () => $$"""
                    <ui:PasswordBox PlaceholderText="{{box.PlaceholderText}}"
                                    RevealButtonEnabled="{{box.RevealButtonEnabled}}"
                                    {{DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}} />
                    """,
            () => $$"""
                  var box = new PasswordBox
                  {
                      PlaceholderText = "{{box.PlaceholderText}}",
                      RevealButtonEnabled = {{box.RevealButtonEnabled.ToString().ToLowerInvariant()}},
                      {{DemoUi.ValidationCs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(box);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static View NumberBox()
    {
        var box = new Fui.NumberBox
        {
            WidthRequest = 200,
            Value = 10,
            Minimum = 0,
            Maximum = 100,
            FormatString = "0.0",
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Decimal
        };
        var numberSampleValue = (box.Value ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return DemoUi.Build(
            box,
            box,
            [
                ("Value", "数值"),
                ("Minimum", "数值"),
                ("Maximum", "数值"),
                ("FormatString", "数值"),
                ("SpinButtonVisible", "数值"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(box),
            () => $$"""
                   <ui:NumberBox Value="{{box.Value}}" Minimum="0" Maximum="100" FormatString="0.0" SpinButtonVisible="{{box.SpinButtonVisible}}"
                                 {{DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}} />
                   """,
            () => $$"""
                  var box = new NumberBox
                  {
                      Value = {{numberSampleValue}},
                      Minimum = 0,
                      Maximum = 100,
                      FormatString = "0.0",
                      SpinButtonVisible = {{box.SpinButtonVisible.ToString().ToLowerInvariant()}},
                      {{DemoUi.ValidationCs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(box);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static View Slider()
    {
        var slider = new Fui.Slider
        {
            WidthRequest = 320,
            Minimum = 0,
            Maximum = 100,
            Value = 40
        };
        var valueLabel = DemoUi.Label(slider.Value.ToString("0"));
        slider.ValueChanged += (_, _) => valueLabel.Text = slider.Value.ToString("0");

        var disabled = new Fui.Slider
        {
            WidthRequest = 320,
            Minimum = 0,
            Maximum = 100,
            Value = 3,
            IsEnabled = false
        };

        var tipTop = new Fui.SliderTipHost
        {
            WidthRequest = 320,
            Maximum = 100,
            Value = 60,
            TipPlacement = SliderPlacement.Top
        };

        var tipBottom = new Fui.SliderTipHost
        {
            WidthRequest = 320,
            Maximum = 100,
            Value = 5,
            TipPlacement = SliderPlacement.Bottom,
            TipStringFormat = "#0.00"
        };

        var vertical = new Fui.Slider
        {
            // 旋转 90° 近似竖向：原水平宽度成为视觉竖高，原高度成为视觉厚度。
            WidthRequest = 160,
            HeightRequest = 40,
            Value = 35,
            Orientation = StackOrientation.Vertical
        };

        return DemoUi.Build(
            DemoUi.Stack(
                DemoUi.Label("亮度"), slider, valueLabel,
                DemoUi.Label("禁用", 12), disabled,
                DemoUi.Label("气泡（上方）", 12), tipTop,
                DemoUi.Label("气泡（下方，#0.00）", 12), tipBottom,
                DemoUi.Label("竖向", 12), vertical),
            slider,
            [
                ("Value", "数值"),
                ("Minimum", "数值"),
                ("Maximum", "数值")
            ],
            null,
            () => """<ui:Slider Minimum="0" Maximum="100" Value="40" WidthRequest="320" />""",
            () => """var slider = new Slider { Minimum = 0, Maximum = 100, Value = 40 };""");
    }

    public static View ToggleSwitch()
    {
        var toggle = new Fui.ToggleSwitch { OnContent = "Wi-Fi", OffContent = "Wi-Fi", IsChecked = true };
        return DemoUi.Build(
            toggle,
            toggle,
            [("IsChecked", "状态"), ("OnContent", "内容"), ("OffContent", "内容")],
            null,
            () => $"""<ui:ToggleSwitch OnContent="Wi-Fi" OffContent="Wi-Fi" IsChecked="{toggle.IsChecked}" />""",
            () => """var toggle = new ToggleSwitch { OnContent = "Wi-Fi", IsChecked = true };""");
    }

    public static View HyperlinkButton()
    {
        var link = new Fui.HyperlinkButton
        {
            Text = "Open documentation",
            NavigateUri = new Uri("https://github.com/lepoco/wpfui")
        };
        return DemoUi.Build(
            link,
            "Click opens NavigateUri",
            () => """
                  <ui:HyperlinkButton Text="Open documentation"
                                      NavigateUri="https://github.com/lepoco/wpfui" />
                  """,
            () => """
                  var link = new HyperlinkButton {
                      Text = "Open documentation",
                      NavigateUri = new Uri("https://github.com/lepoco/wpfui")
                  };
                  """);
    }

    public static View ToolBar()
    {
        var bar = new Fui.ToolBar { DisplayMode = Fui.ToolBarDisplayMode.Auto, HorizontalOptions = LayoutOptions.Fill };
        void Add(string header, Symbol symbol, Fui.ToolBarItemDock dock) =>
            bar.Items.Add(new Fui.ToolBarItem { Header = header, Icon = symbol, Dock = dock });
        Add("主页", Symbol.Home, Fui.ToolBarItemDock.Left);
        Add("搜索", Symbol.Search, Fui.ToolBarItemDock.Left);
        Add("新建", Symbol.Add, Fui.ToolBarItemDock.Left);
        Add("保存", Symbol.Save, Fui.ToolBarItemDock.Left);
        Add("设置", Symbol.Settings, Fui.ToolBarItemDock.Right);
        Add("更多设置", Symbol.More, Fui.ToolBarItemDock.Right);

        return DemoUi.Build(
            bar,
            bar,
            [("DisplayMode", "布局"), ("WidthRequest", "布局")],
            DemoUi.Hint("默认随父级宽度自适应。Auto：很宽时图标+文字；显示不全时隐藏文字只留图标；图标仍不全时加入「更多」。可用属性面板 WidthRequest 手动收窄验证溢出。"),
            () => """
                  <ui:ToolBar DisplayMode="Auto">
                    <ui:ToolBarItem Header="主页" Dock="Left" Icon="{FontImageSource Glyph=&#xE80F;, FontFamily=Segoe Fluent Icons}"/>
                    <ui:ToolBarItem Header="设置" Dock="Right" Icon="{FontImageSource Glyph=&#xE713;, FontFamily=Segoe Fluent Icons}"/>
                  </ui:ToolBar>
                  """,
            () => """
                  var bar = new ToolBar { DisplayMode = ToolBarDisplayMode.Auto };
                  bar.Items.Add(new ToolBarItem { Header = "主页", Dock = ToolBarItemDock.Left, Icon = homeGlyph });
                  """);
    }

    public static View CheckBox()
    {
        var box = new Fui.CheckBox { IsChecked = true };
        var caption = new Fui.TextBlock { Text = "Enable feature" };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => box.IsChecked = !box.IsChecked;
        caption.GestureRecognizers.Add(tap);
        return DemoUi.Build(
            DemoUi.Row(2, box, caption),
            box,
            [("IsChecked", "状态")],
            null,
            () => $"""
                   <HorizontalStackLayout>
                     <ui:CheckBox IsChecked="{box.IsChecked}" />
                     <ui:TextBlock Text="Enable feature" />
                   </HorizontalStackLayout>
                   """,
            () => """var box = new CheckBox { IsChecked = true };""");
    }

    public static View DropDownButton()
    {
        var log = DemoUi.Hint("", 12);
        // 控件模板已带 ChevronDown，Text 勿再附带 ▼ / ⌄
        var btn = new Fui.DropDownButton { Text = "操作", Appearance = ControlAppearance.Secondary };
        var menu = Menu(btn, log, ("复制", "\uE8C8"), ("粘贴", "\uE77F"));
        btn.Flyout = menu;
        Wire(menu, () => btn.IsDropDownOpen, open => btn.IsDropDownOpen = open, btn, Fui.DropDownButton.IsDropDownOpenProperty);
        return DemoUi.Build(
            DemoUi.Stack(btn, log),
            btn,
            [("IsDropDownOpen", "状态"), ("Text", "内容"), ("Appearance", "外观")],
            DemoUi.Hint("Flyout = ui:Flyout 菜单"),
            () => """
                  <ui:DropDownButton Text="操作">
                    <ui:DropDownButton.Flyout>
                      <ui:Flyout>...</ui:Flyout>
                    </ui:DropDownButton.Flyout>
                  </ui:DropDownButton>
                  """,
            () => """var btn = new DropDownButton { Text = "操作", Flyout = menu };""");
    }

    public static View SplitButton()
    {
        var log = DemoUi.Hint("点击主区触发主操作；点右侧展开菜单。", 12);
        var btn = new Fui.SplitButton
        {
            Text = "保存",
            Appearance = ControlAppearance.Primary,
            HorizontalOptions = LayoutOptions.Start
        };
        var menu = Menu(btn, log, ("另存为…", SaveGlyph), ("导出…", "\uE72D"));
        btn.Flyout = menu;
        btn.Clicked += (_, _) => log.Text = "主按钮：保存";
        Wire(menu, () => btn.IsDropDownOpen, open => btn.IsDropDownOpen = open, btn, Fui.SplitButton.IsDropDownOpenProperty);

        return DemoUi.Build(
            DemoUi.Stack(btn, log),
            btn,
            [("Text", "内容"), ("Appearance", "外观"), ("IsDropDownOpen", "状态"), ("IsEnabled", "常用")],
            null,
            () => $$"""
                  <ui:SplitButton Text="{{btn.Text}}" Appearance="{{btn.Appearance}}">
                    <ui:SplitButton.Flyout>
                      <ui:Flyout>...</ui:Flyout>
                    </ui:SplitButton.Flyout>
                  </ui:SplitButton>
                  """,
            () => $$"""
                  var btn = new SplitButton
                  {
                      Text = "保存",
                      Appearance = ControlAppearance.{{btn.Appearance}},
                      Flyout = menu
                  };
                  """);
    }

    public static View ComboBox()
    {
        var plain = new System.Collections.ObjectModel.ObservableCollection<string>(
            ["Primary", "Secondary", "Success", "Danger"]);
        var withIcons = new System.Collections.ObjectModel.ObservableCollection<Fui.ComboBoxItem>
        {
            new() { Content = "Primary", Icon = Symbol.Home },
            new() { Content = "Secondary", Icon = Symbol.Settings },
            new() { Content = "Success", Icon = Symbol.Check },
            new() { Content = "Danger", Icon = Symbol.Warning }
        };
        var combo = new Fui.ComboBox { WidthRequest = 220, ItemsSource = withIcons, SelectedIndex = 1 };
        var icons = true;
        var status = DemoUi.Hint("可选 Icon（Symbol）：列表与选中态共用。");
        combo.ItemDeleting += (_, e) =>
        {
            var text = e.Item is Fui.ComboBoxItem item ? item.Content?.ToString() : e.Item?.ToString();
            status.Text = $"ItemDeleting: {text} (Index={e.Index})";
        };
        combo.ItemDeleted += (_, e) =>
        {
            var text = e.Item is Fui.ComboBoxItem item ? item.Content?.ToString() : e.Item?.ToString();
            status.Text = $"已删除: {text}";
        };

        var showIcons = DemoUi.Check("Show Icons", true, on =>
        {
            icons = on;
            combo.ItemsSource = on ? withIcons : plain;
            var count = on ? withIcons.Count : plain.Count;
            combo.SelectedIndex = count > 0 ? Math.Min(1, count - 1) : -1;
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
                  <ui:ComboBox IsDeleteButtonVisible="True"
                               ItemsSource="{Binding Items}"/>
                  """
                : icons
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
                : icons
                    ? """var item = new ComboBoxItem { Content = "Primary", Icon = Symbol.Home };"""
                    : """var combo = new ComboBox { ItemsSource = items, SelectedIndex = 0 };""");
    }

    public static View Anchor()
    {
        var anchor = new Fui.Anchor { Text = "打开文档", NavigateUri = new Uri("https://example.com") };
        return DemoUi.Build(
            anchor,
            "NavigateUri 超链接",
            () => """<ui:Anchor Text="打开文档" NavigateUri="https://example.com"/>""",
            () => """var a = new Anchor { Text = "打开文档", NavigateUri = new Uri("https://example.com") };""");
    }

    public static View AutoSuggestBox()
    {
        var box = new Fui.AutoSuggestBox
        {
            WidthRequest = 280,
            PlaceholderText = "搜索控件…",
            Icon = Symbol.Search,
            IconPlacement = Fui.IconPlacement.Right,
            ItemsSource = new[] { "Button", "ProgressBar", "NavigationView", "DataGrid", "TreeView" },
            VerticalOptions = LayoutOptions.Start,
            IsValidationEnabled = false,
            ValidationKind = InputValidationKind.None
        };
        var log = DemoUi.Hint("", 8);
        box.SuggestionChosen += (_, e) => log.Text = $"Chosen: {e.SelectedItem}";
        box.QuerySubmitted += (_, e) => log.Text = $"Query: {e.QueryText}";

        return DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("IconPlacement", "外观"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.Stack(
                DemoUi.Hint("单一输入框，图标嵌在框内左/右；建议列表为浮层，不堆第二层。"),
                DemoUi.ValidationFooter(box),
                log),
            () => $$"""
                    <ui:AutoSuggestBox PlaceholderText="{{box.PlaceholderText}}"
                                       Icon="{x:Static icons:Symbol.Search}"
                                       IconPlacement="{{box.IconPlacement}}"
                                       ItemsSource="{Binding}"
                                       {{DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}} />
                    """,
            () => $$"""
                  var box = new AutoSuggestBox
                  {
                      PlaceholderText = "{{box.PlaceholderText}}",
                      Icon = Symbol.Search,
                      IconPlacement = IconPlacement.{{box.IconPlacement}},
                      ItemsSource = items,
                      {{DemoUi.ValidationCs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(box);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static View CalendarDatePicker()
    {
        var picker = new Fui.CalendarDatePicker
        {
            WidthRequest = 220,
            SelectedDate = DateTime.Today,
            PlaceholderText = "选择日期",
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Date,
            ValidationFormat = "yyyy-MM-dd",
            ValidationMessageTemplate = "日期格式不正确，期望 {format}"
        };

        return DemoUi.Build(
            picker,
            picker,
            [
                ("PlaceholderText", "常用"),
                ("SelectedDate", "日期"),
                ("Format", "日期"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(picker, showFormatEditor: true),
            () => $$"""
                  <ui:CalendarDatePicker SelectedDate="{{picker.SelectedDate:yyyy-MM-dd}}"
                                         PlaceholderText="{{picker.PlaceholderText}}"
                                         Format="{{picker.Format}}"
                                         {{DemoUi.ValidationAttrs(picker.IsValidationEnabled, picker.ValidationKind, picker.ValidationFormat, picker.ValidationPattern, picker.ValidationMessageTemplate, picker.AllowEmpty)}} />
                  """,
            () => $$"""
                  var picker = new CalendarDatePicker
                  {
                      SelectedDate = DateTime.Today,
                      PlaceholderText = "{{picker.PlaceholderText}}",
                      Format = "{{picker.Format}}",
                      {{DemoUi.ValidationCs(picker.IsValidationEnabled, picker.ValidationKind, picker.ValidationFormat, picker.ValidationPattern, picker.ValidationMessageTemplate, picker.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(picker);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static View TimePicker()
    {
        var picker = new Fui.TimePicker
        {
            SelectedTime = DateTime.Now.TimeOfDay,
            ClockIdentifier = Fui.TimePicker.Clock24Hour,
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Time,
            ValidationFormat = "HH:mm",
            ValidationMessageTemplate = "时间格式不正确，期望 {format}"
        };
        return DemoUi.Build(
            picker,
            picker,
            [
                ("ClockIdentifier", "时间"),
                ("SelectedTime", "时间"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(picker, showFormatEditor: true),
            () => $$"""
                   <ui:TimePicker ClockIdentifier="{{picker.ClockIdentifier}}"
                                  {{DemoUi.ValidationAttrs(picker.IsValidationEnabled, picker.ValidationKind, picker.ValidationFormat, picker.ValidationPattern, picker.ValidationMessageTemplate, picker.AllowEmpty)}} />
                   """,
            () => $$"""
                  var picker = new TimePicker
                  {
                      ClockIdentifier = "{{picker.ClockIdentifier}}",
                      {{DemoUi.ValidationCs(picker.IsValidationEnabled, picker.ValidationKind, picker.ValidationFormat, picker.ValidationPattern, picker.ValidationMessageTemplate, picker.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(picker);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static View ColorPicker()
    {
        var picker = new Fui.ColorPicker
        {
            WidthRequest = 220,
            SelectedColor = Color.FromArgb("#2563EB")
        };
        return DemoUi.Build(
            picker,
            picker,
            [("SelectedColor", "颜色"), ("IsAlphaEnabled", "颜色"), ("PlaceholderText", "颜色")],
            DemoUi.Hint("色块 + 十六进制；下拉可调 HSV / 透明度 / 主题与常用预设。"),
            () => $"""<ui:ColorPicker SelectedColor="{picker.DisplayText}" IsAlphaEnabled="{picker.IsAlphaEnabled}"/>""",
            () => $$"""var picker = new ColorPicker { SelectedColor = Color.FromArgb("{{picker.DisplayText}}") };""");
    }

    public static View RichTextBox()
    {
        var box = new Fui.RichTextBox
        {
            WidthRequest = 320,
            HeightRequest = 120,
            PlaceholderText = "输入富文本…",
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.None
        };
        return DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(box),
            () => $$"""
                   <ui:RichTextBox PlaceholderText="{{box.PlaceholderText}}"
                                    {{DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}} />
                   """,
            () => $$"""
                  var box = new RichTextBox
                  {
                      PlaceholderText = "{{box.PlaceholderText}}",
                      {{DemoUi.ValidationCs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(box);
                  if (!group.ValidateAll()) return;
                  """);
    }

    public static View ButtonEdit()
    {
        var log = DemoUi.Hint("事件：—", 8);
        var countHint = DemoUi.Hint("当前按钮：3", 4);
        var edit = new Fui.ButtonEdit
        {
            WidthRequest = 360,
            NullText = "搜索或选择路径…",
            IsValidationEnabled = false,
            ValidationKind = InputValidationKind.None
        };

        void WireItem(Fui.ButtonEditItem item)
        {
            item.Click += (_, _) =>
            {
                var label = item.GlyphKind != ButtonEditGlyphKind.None
                    ? item.GlyphKind.ToString()
                    : item.Content?.ToString() ?? "?";
                log.Text = $"事件：{label}.Click  Mode={item.Mode}  {(item.IsLeft ? "左" : "右")}";
            };
        }

        void RefreshCount()
        {
            var left = edit.Buttons.Count(b => b.IsLeft);
            countHint.Text = $"当前按钮：{edit.Buttons.Count}（左 {left} / 右 {edit.Buttons.Count - left}）";
        }

        var search = new Fui.ButtonEditItem
        {
            GlyphKind = ButtonEditGlyphKind.Search,
            IsLeft = true,
            Tip = "搜索"
        };
        WireItem(search);
        var clear = new Fui.ButtonEditItem
        {
            GlyphKind = ButtonEditGlyphKind.Clear,
            Mode = ButtonEditMode.Clear,
            Tip = "清空"
        };
        WireItem(clear);
        var browse = new Fui.ButtonEditItem
        {
            Content = "浏览",
            Mode = ButtonEditMode.OpenFile,
            Tip = "选择文件"
        };
        WireItem(browse);
        edit.AddButton(search);
        edit.AddButton(clear);
        edit.AddButton(browse);
        edit.ButtonClick += (_, item) =>
        {
            if (log.Text is null or "事件：—")
                log.Text = $"事件：ButtonClick ({item.Content ?? item.GlyphKind})";
        };
        RefreshCount();

        var isLeft = false;
        var glyph = ButtonEditGlyphKind.Plus;
        var mode = ButtonEditMode.None;
        var contentBox = DemoUi.TextEditor("自定义", _ => { }, 220);
        DemoLayout? layout = null;

        string ValXaml() => DemoUi.ValidationAttrs(
            edit.IsValidationEnabled, edit.ValidationKind, edit.ValidationFormat,
            edit.ValidationPattern, edit.ValidationMessageTemplate, edit.AllowEmpty);

        string BuildXaml()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(
                $"""<ui:ButtonEdit NullText="{edit.NullText}" IsTextEditable="{edit.IsTextEditable}" AllowDefaultButton="{edit.AllowDefaultButton}" {ValXaml()}>""");
            foreach (var b in edit.Buttons)
            {
                var attrs = new List<string>();
                if (b.GlyphKind != ButtonEditGlyphKind.None)
                    attrs.Add($"GlyphKind=\"{b.GlyphKind}\"");
                if (b.Content is not null &&
                    (b.GlyphKind == ButtonEditGlyphKind.None || !string.IsNullOrWhiteSpace(b.Content.ToString())))
                    attrs.Add($"Content=\"{b.Content}\"");
                if (b.IsLeft) attrs.Add("IsLeft=\"True\"");
                if (b.Mode != ButtonEditMode.None) attrs.Add($"Mode=\"{b.Mode}\"");
                attrs.Add("Click=\"OnItemClick\"");
                sb.AppendLine($"  <ui:ButtonEditItem {string.Join(' ', attrs)}/>");
            }
            sb.Append("</ui:ButtonEdit>");
            return sb.ToString();
        }

        string BuildCsharp()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("var edit = new ButtonEdit");
            sb.AppendLine("{");
            sb.AppendLine($"    NullText = \"{edit.NullText}\",");
            sb.AppendLine($"    IsTextEditable = {edit.IsTextEditable.ToString().ToLowerInvariant()},");
            sb.AppendLine($"    AllowDefaultButton = {edit.AllowDefaultButton.ToString().ToLowerInvariant()},");
            sb.AppendLine($"    {DemoUi.ValidationCs(edit.IsValidationEnabled, edit.ValidationKind, edit.ValidationFormat, edit.ValidationPattern, edit.ValidationMessageTemplate, edit.AllowEmpty, indent: 4)}");
            sb.AppendLine("};");
            foreach (var b in edit.Buttons)
            {
                var parts = new List<string>();
                if (b.GlyphKind != ButtonEditGlyphKind.None)
                    parts.Add($"GlyphKind = ButtonEditGlyphKind.{b.GlyphKind}");
                if (b.Content is not null) parts.Add($"Content = \"{b.Content}\"");
                if (b.IsLeft) parts.Add("IsLeft = true");
                if (b.Mode != ButtonEditMode.None) parts.Add($"Mode = ButtonEditMode.{b.Mode}");
                sb.AppendLine($"edit.AddButton(new ButtonEditItem {{ {string.Join(", ", parts)} }});");
            }
            sb.AppendLine("item.Click += OnItemClick;");
            sb.AppendLine("var group = new InputValidationGroup();");
            sb.AppendLine("group.Add(edit);");
            sb.Append("if (!group.ValidateAll()) return;");
            return sb.ToString();
        }

        var sidePicker = new Fui.ComboBox
        {
            ItemsSource = new List<string> { "右侧", "左侧" },
            SelectedIndex = 0,
            WidthRequest = 220,
            HorizontalOptions = LayoutOptions.Start
        };
        sidePicker.SelectedIndexChanged += (_, _) => isLeft = sidePicker.SelectedIndex == 1;

        var addBtn = new Fui.Button
        {
            Text = "添加按钮",
            Appearance = ControlAppearance.Primary,
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 8, 0, 0)
        };
        var removeBtn = new Fui.Button
        {
            Text = "删除末钮",
            Appearance = ControlAppearance.Secondary,
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 4, 0, 0)
        };
        var clearAllBtn = new Fui.Button
        {
            Text = "清空全部",
            Appearance = ControlAppearance.Secondary,
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 4, 0, 0)
        };

        addBtn.Clicked += (_, _) =>
        {
            var caption = contentBox.Text?.Trim() ?? "";
            var item = new Fui.ButtonEditItem
            {
                GlyphKind = glyph,
                IsLeft = isLeft,
                Mode = mode,
                Content = glyph == ButtonEditGlyphKind.None
                    ? (string.IsNullOrEmpty(caption) ? "钮" : caption)
                    : (string.IsNullOrEmpty(caption) ? null : caption),
                Tip = mode == ButtonEditMode.None ? "自定义" : mode.ToString()
            };
            WireItem(item);
            edit.AddButton(item);
            RefreshCount();
            layout?.RefreshCode();
            log.Text = $"已添加 #{edit.Buttons.Count}：{(isLeft ? "左" : "右")} {glyph}/{mode}";
        };
        removeBtn.Clicked += (_, _) =>
        {
            if (edit.Buttons.Count == 0) return;
            edit.RemoveButton(edit.Buttons[^1]);
            RefreshCount();
            layout?.RefreshCode();
            log.Text = "已 RemoveButton（末钮）";
        };
        clearAllBtn.Clicked += (_, _) =>
        {
            while (edit.Buttons.Count > 0)
                edit.RemoveButton(edit.Buttons[^1]);
            RefreshCount();
            layout?.RefreshCode();
            log.Text = "已清空全部按钮";
        };

        layout = DemoUi.Build(
            edit,
            edit,
            [
                ("NullText", "常用"),
                ("IsTextEditable", "常用"),
                ("AllowDefaultButton", "常用"),
                ("IsReadOnly", "常用"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.Stack(
                DemoUi.Hint("任意个数按钮：左右、GlyphKind/文本、Mode 预制或 Click 自定义。"),
                sidePicker,
                DemoUi.Label("GlyphKind（图标）", 4),
                DemoUi.EnumPicker(glyph, v => glyph = v),
                DemoUi.Label("Content 文本（GlyphKind=None 显示文字）", 4),
                contentBox,
                DemoUi.Label("Mode（预制动作；None/Custom 走 Click）", 4),
                DemoUi.EnumPicker(mode, v => mode = v),
                DemoUi.ValidationFooter(edit),
                addBtn,
                removeBtn,
                clearAllBtn,
                countHint,
                log),
            BuildXaml,
            BuildCsharp);
        return layout;
    }

    public static View PropertyGrid()
    {
        var sample = new PropertyGridDemoModel();
        var options = new PropertyGridDemoOptions();
        var grid = new Fui.PropertyGrid
        {
            SelectedObject = sample,
            WidthRequest = 500,
            MinimumHeightRequest = 420,
            VerticalOptions = LayoutOptions.Start,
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

        var mirror = new VerticalStackLayout { WidthRequest = 500, Spacing = 0, Margin = new Thickness(0, 16, 0, 0) };
        mirror.Children.Add(Mirror(sample, "String", () => sample.String ?? ""));
        mirror.Children.Add(Mirror(sample, "Enum", () => sample.Enum.ToString()));
        mirror.Children.Add(Mirror(sample, "Integer", () => sample.Integer.ToString()));
        mirror.Children.Add(Mirror(sample, "Boolean", () => sample.Boolean.ToString()));
        mirror.Children.Add(Mirror(sample, "HorizontalAlignment", () => sample.HorizontalAlignment.ToString()));
        mirror.Children.Add(Mirror(sample, "VerticalAlignment", () => sample.VerticalAlignment.ToString()));
        mirror.Children.Add(Mirror(sample, "ImageSource", () => sample.ImageSource?.ToString() ?? ""));

        var preview = new VerticalStackLayout
        {
            HorizontalOptions = LayoutOptions.Center,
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
                      HorizontalAlignment = PropertyGridDemoModel.HorizontalAlignment.{{sample.HorizontalAlignment}},
                      VerticalAlignment = PropertyGridDemoModel.VerticalAlignment.{{sample.VerticalAlignment}}
                  };
                  var grid = new PropertyGrid { SelectedObject = model, WidthRequest = 500 };
                  """);
    }

    private static View Mirror(INotifyPropertyChanged source, string title, Func<string> value)
    {
        var row = new Grid
        {
            Margin = new Thickness(0, 0, 0, 6),
            ColumnDefinitions =
            [
                new ColumnDefinition { Width = new GridLength(168) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            ]
        };
        var label = new Fui.TextBlock { Text = title, VerticalOptions = LayoutOptions.Center };
        var box = new Fui.TextBox { Text = value(), IsEnabled = false, HeightRequest = 32 };
        source.PropertyChanged += (_, _) =>
        {
            var t = value();
            if (box.Text != t) box.Text = t;
        };
        row.Add(label, 0, 0);
        row.Add(box, 1, 0);
        return row;
    }

    public static View SegmentedControl()
    {
        var seg = new Fui.SegmentedControl { SelectedIndex = 1 };
        seg.Items.Add(new Fui.SegmentedControlItem { Text = "1×4" });
        seg.Items.Add(new Fui.SegmentedControlItem { Text = "2×2" });
        seg.Items.Add(new Fui.SegmentedControlItem { Text = "列表" });
        return DemoUi.Build(
            seg,
            DemoUi.Hint("对标现网 SegBtn / SegBtnActive（SoftPrimary 选中）。"),
            () => """
                  <ui:SegmentedControl SelectedIndex="1">
                    <ui:SegmentedControlItem Content="1×4"/>
                    <ui:SegmentedControlItem Content="2×2"/>
                  </ui:SegmentedControl>
                  """,
            () => """
                  var seg = new SegmentedControl { SelectedIndex = 0 };
                  seg.Items.Add(new SegmentedControlItem { Content = "A" });
                  """);
    }

    public static View ButtonGroup()
    {
        static Fui.Button TextBtn(string text) => new()
        {
            Text = text,
            Appearance = ControlAppearance.Secondary,
            HeightRequest = 32,
            Padding = new Thickness(12, 0)
        };
        static Fui.Button IconTextBtn(string text, Symbol symbol) => new()
        {
            Text = text,
            Icon = DemoUi.Icon(symbol),
            Appearance = ControlAppearance.Secondary,
            HeightRequest = 32,
            Padding = new Thickness(12, 0)
        };
        static Fui.Button IconBtn(Symbol symbol) => new()
        {
            ShowContent = false,
            Icon = DemoUi.Icon(symbol),
            Appearance = ControlAppearance.Secondary,
            MinimumWidthRequest = 36,
            HeightRequest = 32,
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
            Orientation = StackOrientation.Vertical,
            Spacing = 0
        };
        vertical.Items.Add(TextBtn("上"));
        vertical.Items.Add(TextBtn("中"));
        vertical.Items.Add(TextBtn("下"));

        var preview = new VerticalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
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
                    <ui:Button Text="编辑"/>
                    <ui:ButtonGroupSeparator/>
                    <ui:Button Text="删除"/>
                  </ui:ButtonGroup>
                  """,
            () => $$"""
                  var group = new ButtonGroup { Spacing = {{interactive.Spacing}} };
                  group.Items.Add(new Button { Text = "编辑" });
                  group.Items.Add(new ButtonGroupSeparator());
                  var del = new Button { Text = "删除" };
                  ButtonGroup.SetBeginGroup(del, true);
                  group.Items.Add(del);
                  """);
    }

    /// <summary>下拉菜单：ui:Flyout 承载一列透明按钮，锚定在触发按钮下方。</summary>
    private static Fui.Flyout Menu(VisualElement anchor, Fui.TextBlock log, params (string Header, string Glyph)[] items)
    {
        var flyout = new Fui.Flyout
        {
            PlacementTarget = anchor,
            Placement = Fui.FlyoutPlacementMode.Bottom,
            Padding = new Thickness(4)
        };
        var list = new VerticalStackLayout
        {
            Spacing = 2,
            HorizontalOptions = LayoutOptions.Start
        };
        foreach (var (header, glyph) in items)
        {
            var item = new Fui.Button
            {
                Text = header,
                Icon = DemoUi.Glyph(glyph),
                Appearance = ControlAppearance.Transparent,
                HorizontalOptions = LayoutOptions.Fill,
                Padding = new Thickness(10, 6)
            };
            item.SetContentAlignment(LayoutOptions.Start, TextAlignment.Start);
            item.Clicked += (_, _) =>
            {
                log.Text = $"菜单：{header}";
                flyout.IsOpen = false;
            };
            list.Children.Add(item);
        }

        // 宽度：至少与锚点同宽，否则按内容收紧（去掉原先固定 MinWidth=140）
        flyout.Opened += (_, _) =>
        {
            list.Measure(double.PositiveInfinity, double.PositiveInfinity);
            var contentW = list.DesiredSize.Width;
            var anchorW = anchor.Width > 0 ? anchor.Width : 0;
            list.WidthRequest = Math.Max(contentW, anchorW);
        };

        flyout.Content = list;
        return flyout;
    }

    /// <summary>IsDropDownOpen ↔ Flyout.IsOpen 双向同步（库内按钮只切换状态，不负责弹出）。</summary>
    private static void Wire(Fui.Flyout flyout, Func<bool> isOpen, Action<bool> setOpen, BindableObject owner, BindableProperty property)
    {
        owner.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == property.PropertyName && flyout.IsOpen != isOpen())
                flyout.IsOpen = isOpen();
        };
        flyout.Closed += (_, _) =>
        {
            if (isOpen()) setOpen(false);
        };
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

    /// <summary>对标 HandyControl PropertyGridDemoModel。</summary>
    private sealed class PropertyGridDemoModel : INotifyPropertyChanged
    {
        private string _string = "TestString";
        private int _integer = 98;
        private bool _boolean = true;
        private Gender _enum = Gender.Female;
        private HorizontalAlignment _horizontalAlignment = HorizontalAlignment.Left;
        private VerticalAlignment _verticalAlignment = VerticalAlignment.Stretch;
        private ImageSource? _imageSource;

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
        public ImageSource? ImageSource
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

    public enum HorizontalAlignment
    {
        Left,
        Center,
        Right,
        Stretch
    }

    public enum VerticalAlignment
    {
        Top,
        Center,
        Bottom,
        Stretch
    }
}
