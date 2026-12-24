using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Gallery.Controls;
using FlyScreen.Ui.Gallery.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Validation;
using FlyScreen.Ui.Notification;
using FlyScreen.Ui.Gallery.Windows;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Pages;

internal static class DemoUi
{
    public static Brush ThemeBrush(string key, string fallbackHex)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush)
            return brush;
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex)!);
    }

    public static Style? ThemeStyle(params string[] keys)
    {
        foreach (var key in keys)
        {
            if (Application.Current?.TryFindResource(key) is Style style)
                return style;
        }
        return null;
    }

    public static Fui.TextBlock Label(string text, double topMargin = 0) => new()
    {
        Text = text,
        FontTypography = FontTypography.BodyStrong,
        Margin = new Thickness(0, topMargin, 0, 4)
    };

    public static Fui.TextBlock Hint(string text, double topMargin = 0) => new()
    {
        Text = text,
        FontTypography = FontTypography.Caption,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, topMargin, 0, 0)
    };

    public static Fui.TextBlock Body(string text, double topMargin = 0) => new()
    {
        Text = text,
        FontTypography = FontTypography.Body,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, topMargin, 0, 0)
    };

    public static Fui.ComboBox EnumCombo<T>(T selected, Action<T> changed, double width = 220) where T : struct, Enum
    {
        var combo = new Fui.ComboBox
        {
            Width = width,
            ItemsSource = Enum.GetValues(typeof(T)),
            SelectedItem = selected,
            Margin = new Thickness(0, 0, 0, 8)
        };
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is T value)
                changed(value);
        };
        return combo;
    }

    /// <summary>属性面板勾选与控件 bool/bool? 属性双向联动。</summary>
    public static Fui.CheckBox BoundCheckBox(string content, object source, string path, Thickness? margin = null)
    {
        var chk = new Fui.CheckBox { Content = content };
        if (margin is { } m)
            chk.Margin = m;
        chk.SetBinding(ToggleButton.IsCheckedProperty, new Binding(path)
        {
            Source = source,
            Mode = BindingMode.TwoWay
        });
        return chk;
    }

    /// <summary>整型属性 NumberBox（固定列计数等）。</summary>
    public static StackPanel BoundIntBox(string label, object source, string path, double min = 0, double max = 20)
    {
        var box = new Fui.NumberBox
        {
            Width = 120,
            Minimum = min,
            Maximum = max,
            SmallChange = 1
        };
        box.SetBinding(Fui.NumberBox.ValueProperty, new Binding(path)
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            Converter = IntDoubleConverter.Instance
        });
        return new StackPanel
        {
            Margin = new Thickness(0, 8, 0, 0),
            Children = { Label(label), box }
        };
    }

    private sealed class IntDoubleConverter : IValueConverter
    {
        public static readonly IntDoubleConverter Instance = new();
        public object? Convert(object? value, Type t, object? p, CultureInfo c) =>
            value is int i ? (double)i : 0d;
        public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
            value is double d ? (int)Math.Round(d) : 0;
    }

    public static Fui.PropertyGrid Props(object target, params (string name, string category)[] items)
    {
        var grid = new Fui.PropertyGrid { SelectedObject = target };
        if (items.Length > 0)
            grid.SetDefinitions(items.Select(i => new FlyScreen.Ui.PropertyGrid.PropertyDefinition(i.name, i.category)));
        return grid;
    }

    /// <summary>带显示名的属性白名单（对标 HC DisplayName）。</summary>
    public static Fui.PropertyGrid Props(object target, params (string name, string category, string displayName)[] items)
    {
        var grid = new Fui.PropertyGrid { SelectedObject = target };
        if (items.Length > 0)
            grid.SetDefinitions(items.Select(i =>
                new FlyScreen.Ui.PropertyGrid.PropertyDefinition(i.name, i.category, i.displayName)));
        return grid;
    }

    /// <summary>完整定义：显示名 + 编辑器种类 + 描述。</summary>
    public static Fui.PropertyGrid Props(object target, params FlyScreen.Ui.PropertyGrid.PropertyDefinition[] definitions)
    {
        var grid = new Fui.PropertyGrid { SelectedObject = target };
        if (definitions.Length > 0)
            grid.SetDefinitions(definitions);
        return grid;
    }

    public static DemoLayout Build(FrameworkElement preview, Fui.PropertyGrid grid, Func<string> xaml, Func<string> csharp,
        FrameworkElement? footer = null)
    {
        FrameworkElement props = footer is null
            ? grid
            : new StackPanel { Children = { grid, footer } };
        var layout = Build(preview, props, xaml, csharp);
        void Refresh(object? s, EventArgs e)
        {
            layout.SampleXaml = xaml();
            layout.SampleCsharp = csharp();
        }

        grid.AddHandler(Fui.PropertyGrid.PropertyValueChangedEvent, new RoutedEventHandler(Refresh));
        if (footer is not null)
            Hook(footer, Refresh);
        return layout;
    }

    public static DemoLayout Build(FrameworkElement preview, object target, (string name, string category)[] defs,
        FrameworkElement? footer, Func<string> xaml, Func<string> csharp) =>
        Build(preview, Props(target, defs), xaml, csharp, footer);

    public static DemoLayout Build(FrameworkElement preview, FrameworkElement props, Func<string> xaml, Func<string> csharp)
    {
        if (preview.ReadLocalValue(FrameworkElement.VerticalAlignmentProperty) == DependencyProperty.UnsetValue)
            preview.VerticalAlignment = VerticalAlignment.Center;
        if (preview.ReadLocalValue(FrameworkElement.HorizontalAlignmentProperty) == DependencyProperty.UnsetValue)
            preview.HorizontalAlignment = HorizontalAlignment.Center;

        var layout = new DemoLayout
        {
            Preview = preview,
            Properties = props,
            SampleXaml = xaml(),
            SampleCsharp = csharp()
        };

        void Refresh(object? s, EventArgs e)
        {
            layout.SampleXaml = xaml();
            layout.SampleCsharp = csharp();
        }

        if (props is Fui.PropertyGrid pg)
            pg.AddHandler(Fui.PropertyGrid.PropertyValueChangedEvent, new RoutedEventHandler(Refresh));
        if (props is Panel panel)
        {
            foreach (var child in panel.Children.OfType<FrameworkElement>())
            {
                if (child is Fui.PropertyGrid childGrid)
                    childGrid.AddHandler(Fui.PropertyGrid.PropertyValueChangedEvent, new RoutedEventHandler(Refresh));
                Hook(child, Refresh);
            }
        }

        return layout;
    }

    private static void Hook(FrameworkElement fe, EventHandler refresh)
    {
        switch (fe)
        {
            case Fui.TextBox tb:
                tb.TextChanged += (_, _) => refresh(null, EventArgs.Empty);
                break;
            case Fui.ComboBox cb:
                cb.SelectionChanged += (_, _) => refresh(null, EventArgs.Empty);
                break;
            case Fui.CheckBox chk:
                chk.Checked += (_, _) => refresh(null, EventArgs.Empty);
                chk.Unchecked += (_, _) => refresh(null, EventArgs.Empty);
                break;
            case Fui.ToggleSwitch ts:
                ts.Checked += (_, _) => refresh(null, EventArgs.Empty);
                ts.Unchecked += (_, _) => refresh(null, EventArgs.Empty);
                break;
            case Fui.NumberBox nb:
                nb.ValueChanged += (_, _) => refresh(null, EventArgs.Empty);
                break;
            case Panel p:
                foreach (var c in p.Children.OfType<FrameworkElement>())
                    Hook(c, refresh);
                break;
        }
    }

    /// <summary>校验属性片段（Gallery 示例代码与 ValidatableInputSample 对齐）。</summary>
    public static string ValidationAttrs(
        bool enabled,
        InputValidationKind kind,
        string? format,
        string? pattern,
        string? messageTemplate,
        bool allowEmpty) =>
        ValidatableInputSample.XamlAttributes(enabled, kind, format, pattern, messageTemplate, allowEmpty);

    public static string ValidationCs(
        bool enabled,
        InputValidationKind kind,
        string? format,
        string? pattern,
        string? messageTemplate,
        bool allowEmpty,
        int indent = 8) =>
        ValidatableInputSample.CsharpInitializer(enabled, kind, format, pattern, messageTemplate, allowEmpty, indent);

    public sealed class ValidationUiBundle
    {
        public required InputValidationGroup Group { get; init; }
        public required Fui.TextBlock ErrorHint { get; init; }
        public required UIElement[] Elements { get; init; }
    }

    public static (string name, string category)[] ValidationDefs { get; } =
    [
        ("IsValidationEnabled", "校验"),
        ("ValidationKind", "校验"),
        ("ValidationPattern", "校验"),
        ("ValidationFormat", "校验"),
        ("AllowEmpty", "校验")
    ];

    /// <summary>PropertyGrid 下方的校验说明、提交与错误提示。</summary>
    public static FrameworkElement ValidationFooter(IValidatableInput input, bool showFormatEditor = false)
    {
        _ = showFormatEditor;
        var err = Hint("", 8);
        void SyncErr() =>
            err.Text = input.HasValidationError ? input.ValidationErrorMessage ?? "错误" : "";
        input.ValidationStateChanged += (_, _) => SyncErr();

        var group = new InputValidationGroup();
        group.Add(input);
        var submit = new Fui.Button
        {
            Content = "提交表单",
            Appearance = ControlAppearance.Primary,
            Margin = new Thickness(0, 8, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        submit.Click += (_, _) =>
            err.Text = group.ValidateAll() ? "校验通过，可提交" : (input.ValidationErrorMessage ?? "校验失败，已阻止提交");

        return new StackPanel
        {
            Children =
            {
                Hint("启用校验可选基础类型、Phone 或 Regex；选 Regex 须输入表达式。ValidateAll 拦截提交。", 8),
                submit,
                err
            }
        };
    }

    public static ValidationUiBundle ValidationUi(IValidatableInput input, FrameworkElement source, bool showFormatEditor = false)
    {
        var footer = ValidationFooter(input, showFormatEditor);
        var group = new InputValidationGroup();
        group.Add(input);
        return new ValidationUiBundle
        {
            Group = group,
            ErrorHint = (Fui.TextBlock)((StackPanel)footer).Children[2],
            Elements = [footer]
        };
    }
}

[DemoPage("TextBox", "基础", 20)]
public sealed class TextBoxPage : DemoPageBase
{
    public TextBoxPage()
    {
        var currentSymbol = Symbol.Message;
        Brush? iconOverride = null;
        var box = new Fui.TextBox
        {
            Width = 280,
            Height = 32,
            PlaceholderText = "Type here...",
            Icon = Symbol.Message,
            IsIconEnabled = true,
            IconPlacement = Fui.IconPlacement.Left,
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Email
        };

        void ApplyIcon()
        {
            if (iconOverride is null)
                box.Icon = currentSymbol;
            else
                box.Icon = new Fui.SymbolIcon(currentSymbol) { FontSize = 16, Foreground = iconOverride };
        }

        var val = DemoUi.ValidationUi(box, box);
        var iconPick = DemoUi.EnumCombo(Symbol.Message, s =>
        {
            currentSymbol = s;
            ApplyIcon();
        });
        var colorPick = new Fui.ComboBox
        {
            Width = 220,
            Margin = new Thickness(0, 0, 0, 8),
            ItemsSource = new[] { "主题默认", "Accent", "Danger", "Success" },
            SelectedIndex = 0
        };
        colorPick.SelectionChanged += (_, _) =>
        {
            iconOverride = colorPick.SelectedIndex switch
            {
                1 => DemoUi.ThemeBrush("AccentBrush", "#2563EB"),
                2 => DemoUi.ThemeBrush("DangerBrush", "#DC2626"),
                3 => DemoUi.ThemeBrush("SuccessBrush", "#059669"),
                _ => null
            };
            ApplyIcon();
        };

        Content = DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("IsEnabled", "常用"),
                ("IsIconEnabled", "图标"),
                ("IconPlacement", "图标"),
                ..DemoUi.ValidationDefs
            ],
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("未设色时跟随主题 Icon/IconHover/IconActive；下方可覆盖为独立颜色。"),
                    iconPick,
                    colorPick,
                    (FrameworkElement)val.Elements[0]
                }
            },
            () =>
            {
                if (iconOverride is null)
                {
                    return $$"""
                           <ui:TextBox PlaceholderText="{{box.PlaceholderText}}"
                                       IsEnabled="{{box.IsEnabled}}"
                                       IsIconEnabled="{{box.IsIconEnabled}}"
                                       Icon="{x:Static icons:Symbol.{{currentSymbol}}}"
                                       IconPlacement="{{box.IconPlacement}}"
                                       {{DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}} />
                           """;
                }

                return $$"""
                       <ui:TextBox IsIconEnabled="{{box.IsIconEnabled}}" IconPlacement="{{box.IconPlacement}}">
                         <ui:TextBox.Icon>
                           <ui:SymbolIcon Symbol="{{currentSymbol}}" Foreground="{DynamicResource AccentBrush}"/>
                         </ui:TextBox.Icon>
                       </ui:TextBox>
                       """;
            },
            () =>
            {
                if (iconOverride is null)
                {
                    return $$"""
                          var box = new TextBox
                          {
                              PlaceholderText = "{{box.PlaceholderText}}",
                              IsIconEnabled = {{box.IsIconEnabled.ToString().ToLowerInvariant()}},
                              Icon = Symbol.{{currentSymbol}},
                              IconPlacement = IconPlacement.{{box.IconPlacement}}
                          };
                          """;
                }

                return $$"""
                      var box = new TextBox
                      {
                          Icon = new SymbolIcon(Symbol.{{currentSymbol}})
                          {
                              Foreground = (Brush)FindResource("AccentBrush")
                          },
                          IconPlacement = IconPlacement.{{box.IconPlacement}}
                      };
                      """;
            });
    }
}

[DemoPage("PasswordBox", "基础", 30)]
public sealed class PasswordBoxPage : DemoPageBase
{
    public PasswordBoxPage()
    {
        var box = new Fui.PasswordBox
        {
            Width = 280,
            PlaceholderText = "Password",
            RevealButtonEnabled = true,
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Regex,
            ValidationPattern = ".{6,}"
        };
        var val = DemoUi.ValidationUi(box, box);
        Content = DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("RevealButtonEnabled", "常用"),
                ..DemoUi.ValidationDefs
            ],
            (FrameworkElement)val.Elements[0],
            () => $"""
                  <ui:PasswordBox PlaceholderText="{box.PlaceholderText}"
                                  RevealButtonEnabled="{box.RevealButtonEnabled}"
                                  {DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)} />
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
}

[DemoPage("NumberBox", "基础", 40)]
public sealed class NumberBoxPage : DemoPageBase
{
    public NumberBoxPage()
    {
        var box = new Fui.NumberBox
        {
            Width = 200,
            Height = 32,
            Value = 10,
            Minimum = 0,
            Maximum = 100,
            FormatString = "0.0",
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Decimal
        };
        var numberSampleValue = (box.Value ?? 0).ToString(CultureInfo.InvariantCulture);
        var val = DemoUi.ValidationUi(box, box);
        Content = DemoUi.Build(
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
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("Minimum / Maximum 为 null 时不限制；有值则钳制 Value（属性面板清空即可关闭对应边界）。"),
                    (FrameworkElement)val.Elements[0]
                }
            },
            () => $"""
                   <ui:NumberBox Value="{box.Value}" Minimum="0" Maximum="100" FormatString="0.0"
                                 {DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)} />
                   """,
            () => $$"""
                  var box = new NumberBox
                  {
                      Value = {{numberSampleValue}},
                      Minimum = 0,
                      Maximum = 100,
                      FormatString = "0.0",
                      {{DemoUi.ValidationCs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(box);
                  if (!group.ValidateAll()) return;
                  """);
    }
}

[DemoPage("Slider", "基础", 45)]
public sealed class SliderPage : DemoPageBase
{
    public SliderPage()
    {
        var slider = new Fui.Slider
        {
            Width = 320,
            Minimum = 0,
            Maximum = 100,
            Value = 40
        };
        var valueLabel = DemoUi.Label(slider.Value.ToString("0", CultureInfo.InvariantCulture));
        slider.ValueChanged += (_, _) => valueLabel.Text = slider.Value.ToString("0", CultureInfo.InvariantCulture);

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
            TickPlacement = TickPlacement.TopLeft,
            IsSelectionRangeEnabled = true,
            SelectionStart = 10,
            SelectionEnd = 80
        };

        var tipTop = new Fui.Slider
        {
            Width = 320,
            Maximum = 100,
            Value = 60,
            TickFrequency = 10,
            TickPlacement = TickPlacement.BottomRight
        };
        Fui.SliderTip.SetVisibility(tipTop, Visibility.Visible);
        Fui.SliderTip.SetPlacement(tipTop, Fui.SliderPlacement.Top);

        var tipBottom = new Fui.Slider
        {
            Width = 320,
            Maximum = 100,
            Value = 5
        };
        Fui.SliderTip.SetVisibility(tipBottom, Visibility.Visible);
        Fui.SliderTip.SetPlacement(tipBottom, Fui.SliderPlacement.Bottom);
        Fui.SliderTip.SetStringFormat(tipBottom, "#0.00");

        var vertical = new Fui.Slider
        {
            Height = 160,
            Value = 35,
            Orientation = Orientation.Vertical
        };

        var preview = new StackPanel
        {
            Children =
            {
                DemoUi.Label("亮度"),
                slider,
                valueLabel,
                DemoUi.Label("禁用", 12),
                disabled,
                DemoUi.Label("刻度 + 选区", 12),
                tick,
                DemoUi.Label("气泡（上方）", 12),
                tipTop,
                DemoUi.Label("气泡（下方，#0.00）", 12),
                tipBottom,
                DemoUi.Label("竖向", 12),
                vertical
            }
        };

        Content = DemoUi.Build(
            preview,
            DemoUi.Props(slider,
                ("Value", "数值"),
                ("Minimum", "数值"),
                ("Maximum", "数值"),
                ("Orientation", "布局")),
            () => """
                  <ui:Slider Minimum="0" Maximum="100" Value="40" Width="320"/>
                  """,
            () => """
                  var slider = new Slider { Minimum = 0, Maximum = 100, Value = 40 };
                  """);
    }
}

[DemoPage("ToggleSwitch", "基础", 50)]
public sealed class ToggleSwitchPage : DemoPageBase
{
    public ToggleSwitchPage()
    {
        var toggle = new Fui.ToggleSwitch { Content = "Wi-Fi", IsChecked = true };
        Content = DemoUi.Build(
            toggle,
            toggle,
            [("IsChecked", "状态"), ("Content", "内容")],
            null,
            () => $"""
                   <ui:ToggleSwitch Content="Wi-Fi" IsChecked="{toggle.IsChecked}" />
                   """,
            () => """
                  var toggle = new ToggleSwitch { Content = "Wi-Fi", IsChecked = true };
                  """);
    }
}

[DemoPage("HyperlinkButton", "基础", 60)]
public sealed class HyperlinkButtonPage : DemoPageBase
{
    public HyperlinkButtonPage()
    {
        var link = new Fui.HyperlinkButton
        {
            Content = "Open documentation",
            NavigateUri = new Uri("https://github.com/lepoco/wpfui")
        };
        Content = DemoUi.Build(
            link,
            link,
            [("Content", "内容"), ("NavigateUri", "导航"), ("IsEnabled", "常用")],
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
}

[DemoPage("CheckBox", "基础", 70)]
public sealed class CheckBoxPage : DemoPageBase
{
    public CheckBoxPage()
    {
        var box = new Fui.CheckBox { Content = "Enable feature", IsChecked = true };
        Content = DemoUi.Build(
            box,
            box,
            [("IsChecked", "状态"), ("Content", "内容")],
            null,
            () => $"""
                   <ui:CheckBox Content="Enable feature" IsChecked="{box.IsChecked}" />
                   """,
            () => """
                  var box = new CheckBox { Content = "Enable feature", IsChecked = true };
                  """);
    }
}

[DemoPage("ComboBox", "基础", 80)]
public sealed class ComboBoxPage : DemoPageBase
{
    public ComboBoxPage()
    {
        var plain = new System.Collections.ObjectModel.ObservableCollection<string>
        {
            "Primary", "Secondary", "Success", "Danger"
        };
        var combo = new Fui.ComboBox { Width = 220 };
        LoadIconItems(combo);
        combo.SelectedIndex = 1;

        var status = DemoUi.Hint("可选 Icon（Symbol）：列表与选中态共用");
        combo.ItemDeleting += (_, e) =>
        {
            var text = e.Item switch
            {
                Fui.ComboBoxItem item => item.Content?.ToString(),
                _ => e.Item?.ToString()
            };
            status.Text = $"ItemDeleting: {text} (Index={e.Index})";
        };
        combo.ItemDeleted += (_, e) =>
        {
            var text = e.Item switch
            {
                Fui.ComboBoxItem item => item.Content?.ToString(),
                _ => e.Item?.ToString()
            };
            status.Text = $"已删除: {text}";
        };

        var showIcons = new Fui.CheckBox
        {
            Content = "Show Icons",
            IsChecked = true,
            Margin = new Thickness(0, 8, 0, 0)
        };
        showIcons.Checked += (_, _) =>
        {
            LoadIconItems(combo);
            combo.SelectedIndex = Math.Min(1, combo.Items.Count - 1);
        };
        showIcons.Unchecked += (_, _) =>
        {
            combo.Items.Clear();
            combo.ItemsSource = plain;
            combo.SelectedIndex = plain.Count > 0 ? Math.Min(1, plain.Count - 1) : -1;
        };

        var showDelete = new Fui.CheckBox
        {
            Content = "Show Delete Button",
            IsChecked = false,
            Margin = new Thickness(0, 8, 0, 0)
        };
        showDelete.Checked += (_, _) => combo.IsDeleteButtonVisible = true;
        showDelete.Unchecked += (_, _) => combo.IsDeleteButtonVisible = false;

        Content = DemoUi.Build(
            combo,
            combo,
            [("SelectedIndex", "选择"), ("IsDeleteButtonVisible", "显示删除")],
            new StackPanel
            {
                Children =
                {
                    status,
                    showIcons,
                    showDelete
                }
            },
            () => showDelete.IsChecked == true
                ? """
                  <ui:ComboBox IsDeleteButtonVisible="True"
                               ItemDeleting="OnItemDeleting">
                    <ui:ComboBoxItem Content="Primary" Icon="{x:Static icons:Symbol.Home}"/>
                    <ui:ComboBoxItem Content="Secondary" Icon="{x:Static icons:Symbol.Settings}"/>
                  </ui:ComboBox>
                  """
                : showIcons.IsChecked == true
                    ? """
                      <ui:ComboBox>
                        <ui:ComboBoxItem Content="Primary" Icon="{x:Static icons:Symbol.Home}"/>
                        <ui:ComboBoxItem Content="Secondary" Icon="{x:Static icons:Symbol.Settings}"/>
                      </ui:ComboBox>
                      """
                    : """
                      <ui:ComboBox ItemsSource="{Binding Items}" SelectedIndex="0"/>
                      """,
            () => showDelete.IsChecked == true
                ? """
                  combo.IsDeleteButtonVisible = true;
                  combo.ItemDeleting += (s, e) => { /* 业务；e.Cancel = true 可取消 */ };
                  """
                : showIcons.IsChecked == true
                    ? """
                      var item = new ComboBoxItem
                      {
                          Content = "Primary",
                          Icon = Symbol.Home
                      };
                      """
                    : """
                      var combo = new ComboBox { ItemsSource = items, SelectedIndex = 0 };
                      """);
    }

    private static void LoadIconItems(Fui.ComboBox combo)
    {
        combo.ItemsSource = null;
        combo.Items.Clear();
        combo.Items.Add(CreateItem("Primary", Symbol.Home));
        combo.Items.Add(CreateItem("Secondary", Symbol.Settings));
        combo.Items.Add(CreateItem("Success", Symbol.Check));
        combo.Items.Add(CreateItem("Danger", Symbol.Warning));
    }

    private static Fui.ComboBoxItem CreateItem(string content, Symbol symbol) => new()
    {
        Content = content,
        Icon = symbol
    };
}

[DemoPage("TextBlock", "基础", 15)]
public sealed class TextBlockPage : DemoPageBase
{
    public TextBlockPage()
    {
        var block = new Fui.TextBlock
        {
            Text = "FlyScreen.Ui Typography",
            FontTypography = FontTypography.Subtitle
        };
        Content = DemoUi.Build(
            block,
            block,
            [("FontTypography", "字体"), ("Text", "内容")],
            null,
            () => $"""
                   <ui:TextBlock Text="FlyScreen.Ui Typography" FontTypography="{block.FontTypography}" />
                   """,
            () => """
                  var block = new TextBlock { Text = "...", FontTypography = FontTypography.Subtitle };
                  """);
    }
}

[DemoPage("SymbolIcon", "图标", 10)]
public sealed class SymbolIconPage : DemoPageBase
{
    // 示例业务图标（24×24 path）；真实项目应在 App 启动时 IconPack.Register
    private const string DemoCustomCode = "icon.app.gallery.star";
    private const string DemoCustomPath =
        "M12,17.27L18.18,21L16.54,13.97L22,9.24L14.81,8.62L12,2L9.19,8.62L2,9.24L7.45,13.97L5.82,21L12,17.27Z";

    public SymbolIconPage()
    {
        IconPack.Register(DemoCustomCode, DemoCustomPath, overwrite: true);

        var builtIn = new Fui.SymbolIcon(Symbol.Home) { FontSize = 48 };
        var custom = new Fui.SymbolIcon { IconCode = DemoCustomCode, FontSize = 48, Margin = new Thickness(24, 0, 0, 0) };
        var preview = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { builtIn, custom }
        };

        var defaultPicker = new Fui.ColorPicker { Width = 200, PlaceholderText = "默认色" };
        var hoverPicker = new Fui.ColorPicker { Width = 200, PlaceholderText = "悬停色" };
        var activePicker = new Fui.ColorPicker { Width = 200, PlaceholderText = "激活色" };

        defaultPicker.SelectedColorChanged += (_, e) =>
        {
            if (e.NewValue is { } c)
            {
                var brush = new SolidColorBrush(c);
                builtIn.Foreground = brush;
                custom.Foreground = brush;
            }
            else
            {
                builtIn.ClearValue(Control.ForegroundProperty);
                custom.ClearValue(Control.ForegroundProperty);
            }
        };
        hoverPicker.SelectedColorChanged += (_, e) =>
        {
            var brush = e.NewValue is { } c ? new SolidColorBrush(c) : null;
            builtIn.HoverForeground = brush;
            custom.HoverForeground = brush;
        };
        activePicker.SelectedColorChanged += (_, e) =>
        {
            var brush = e.NewValue is { } c ? new SolidColorBrush(c) : null;
            builtIn.ActiveForeground = brush;
            custom.ActiveForeground = brush;
        };

        var colorPanel = new StackPanel
        {
            Margin = new Thickness(0, 8, 0, 0),
            Children =
            {
                DemoUi.Label("默认色", 0),
                defaultPicker,
                DemoUi.Label("悬停色", 8),
                hoverPicker,
                DemoUi.Label("激活色", 8),
                activePicker,
                DemoUi.Hint("悬停/按下预览图标可查看三态；清空 ColorPicker 恢复主题 Icon*。", 8)
            }
        };

        Content = DemoUi.Build(
            preview,
            custom,
            [("IconCode", "图标"), ("Symbol", "图标"), ("FontSize", "图标")],
            colorPanel,
            () => $"""
                   <ui:SymbolIcon IconCode="{DemoCustomCode}" FontSize="48"
                                  Foreground="#2563EB"
                                  HoverForeground="#F59E0B"
                                  ActiveForeground="#EF4444" />
                   """,
            () => $$"""
                  IconPack.Register("{{DemoCustomCode}}", "{{DemoCustomPath}}");
                  var icon = new SymbolIcon
                  {
                      IconCode = "{{DemoCustomCode}}",
                      FontSize = 48,
                      Foreground = Brushes.DodgerBlue,
                      HoverForeground = Brushes.Orange,
                      ActiveForeground = Brushes.Crimson
                  };
                  """);
    }
}

[DemoPage("Card", "表面", 10)]
public sealed class CardPage : DemoPageBase
{
    public CardPage()
    {
        var card = new Fui.Card
        {
            Width = 360,
            Content = DemoUi.Body("Card content"),
            Footer = DemoUi.Hint("Footer")
        };
        Content = DemoUi.Build(
            card,
            card,
            [("Width", "布局")],
            DemoUi.Hint("Content + Footer"),
            () => """
                  <ui:Card>
                    <TextBlock Text="Card content"/>
                    <ui:Card.Footer>
                      <TextBlock Text="Footer"/>
                    </ui:Card.Footer>
                  </ui:Card>
                  """,
            () => """
                  var card = new Card { Content = "Card content", Footer = "Footer" };
                  """);
    }
}

[DemoPage("CardControl", "表面", 20)]
public sealed class CardControlPage : DemoPageBase
{
    public CardControlPage()
    {
        // 设置行：左 Icon + Header，右放开关/按钮等操作控件
        var status = new Fui.TextBlock
        {
            Text = "已开启",
            FontTypography = FontTypography.Caption,
            VerticalAlignment = VerticalAlignment.Center
        };
        var toggle = new Fui.ToggleSwitch { IsChecked = true, VerticalAlignment = VerticalAlignment.Center };
        toggle.Checked += (_, _) => status.Text = "已开启";
        toggle.Unchecked += (_, _) => status.Text = "已关闭";

        var header = new StackPanel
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
        };
        status.Margin = new Thickness(0, 0, 12, 0);

        var card = new Fui.CardControl
        {
            Width = 420,
            Header = header,
            Icon = new Fui.SymbolIcon(Symbol.Message) { FontSize = 20 },
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { status, toggle }
            }
        };

        Content = DemoUi.Build(
            card,
            card,
            [("Width", "布局")],
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("用途：设置页一行条目。左侧图标+标题，右侧放开关/按钮等。"),
                    DemoUi.Hint("切换开关可看到右侧状态文案变化。", topMargin: 8)
                }
            },
            () => """
                  <ui:CardControl Header="通知" Icon="{ui:SymbolIcon Symbol=Message}">
                    <ui:ToggleSwitch/>
                  </ui:CardControl>
                  """,
            () => """
                  var card = new CardControl
                  {
                      Header = "通知",
                      Icon = new SymbolIcon(Symbol.Message),
                      Content = new ToggleSwitch()
                  };
                  """);
    }
}

[DemoPage("CardAction", "表面", 30)]
public sealed class CardActionPage : DemoPageBase
{
    public CardActionPage()
    {
        var log = DemoUi.Hint("", topMargin: 12);
        var action = new Fui.CardAction
        {
            Width = 360,
            Content = DemoUi.Body("Open settings"),
            Icon = new Fui.SymbolIcon(Symbol.Settings)
        };
        action.Click += (_, _) => log.Text = "CardAction clicked";
        Content = DemoUi.Build(
            new StackPanel { Children = { action, log } },
            action,
            [("IsChevronVisible", "外观"), ("Content", "内容")],
            null,
            () => """
                  <ui:CardAction Icon="{ui:SymbolIcon Symbol=Settings}" Content="Open settings"/>
                  """,
            () => """
                  var action = new CardAction { Content = "Open settings" };
                  """);
    }
}

[DemoPage("CardExpander", "表面", 40)]
public sealed class CardExpanderPage : DemoPageBase
{
    public CardExpanderPage()
    {
        var expander = new Fui.CardExpander
        {
            Width = 400,
            Header = new Fui.TextBlock { Text = "高级选项", FontTypography = FontTypography.BodyStrong },
            Icon = new Fui.SymbolIcon(Symbol.Settings) { FontSize = 18 },
            Content = DemoUi.Body("展开后显示的详细内容。"),
            IsExpanded = true
        };

        Content = DemoUi.Build(
            expander,
            expander,
            [("IsExpanded", "状态"), ("Header", "内容")],
            DemoUi.Hint("可折叠卡片：点击标题展开/收起；属性与控件双向联动。"),
            () => """
                  <ui:CardExpander Header="高级选项" IsExpanded="True"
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
}

[DemoPage("InfoBar", "反馈", 10)]
public sealed class InfoBarPage : DemoPageBase
{
    public InfoBarPage()
    {
        var bar = new Fui.InfoBar
        {
            Width = 480,
            Title = "Update available",
            Message = "A new version of FlyScreen.Ui is ready.",
            Severity = Fui.InfoBarSeverity.Informational,
            IsOpen = true,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        Content = DemoUi.Build(
            bar,
            bar,
            [("Severity", "外观"), ("IsOpen", "状态"), ("IsClosable", "状态"), ("Title", "内容"), ("Message", "内容")],
            null,
            () => $"""
                   <ui:InfoBar Title="{bar.Title}" Message="{bar.Message}" Severity="{bar.Severity}" />
                   """,
            () => """
                  var bar = new InfoBar { Title = "Update available", Message = "..." };
                  """);
    }
}

[DemoPage("消息通知", "反馈", 15, Icon = "Message")]
public sealed class GrowlPage : DemoPageBase
{
    public GrowlPage()
    {
        var options = new GrowlDemoOptions();

        GrowlInfo InfoOf(GrowlInfoType type, string message, Action<GrowlInfo>? configure = null)
        {
            var info = new GrowlInfo
            {
                Message = message,
                WaitTime = options.WaitTime,
                ShowDateTime = options.ShowDateTime
            };
            configure?.Invoke(info);
            return info;
        }

        void ApplyMode(GrowlTransitionMode mode)
        {
            if (Application.Current?.MainWindow is { } w)
                Fui.Growl.SetTransitionMode(w, mode);
        }

        ApplyMode(options.TransitionMode);

        var preview = new StackPanel { Width = 460, VerticalAlignment = VerticalAlignment.Top };
        preview.Children.Add(DemoUi.Label("窗口内 Window"));
        preview.Children.Add(CreateRow(
            Btn("信息", () => Fui.Growl.Info(InfoOf(GrowlInfoType.Info, "这是一条消息")), ControlAppearance.Info),
            Btn("成功", () => Fui.Growl.Success(InfoOf(GrowlInfoType.Success, "操作成功")), ControlAppearance.Success),
            Btn("警告", () => Fui.Growl.Warning(InfoOf(GrowlInfoType.Warning, "可忽略的警告", i =>
            {
                i.CancelStr = "忽略";
                i.ActionBeforeClose = c => { Fui.Growl.Info(c ? "已确认" : "已忽略"); return true; };
            })), ControlAppearance.Caution),
            Btn("错误", () => Fui.Growl.Error(InfoOf(GrowlInfoType.Error, "发生错误")), ControlAppearance.Danger),
            Btn("询问", () => Fui.Growl.Ask(InfoOf(GrowlInfoType.Ask, "检测到有新版本！是否更新？", i =>
            {
                i.ActionBeforeClose = c => { Fui.Growl.Info(c ? "确定" : "取消"); return true; };
            })), ControlAppearance.Primary),
            Btn("严重", () => Fui.Growl.Fatal(InfoOf(GrowlInfoType.Fatal, "致命错误", i => i.ShowDateTime = false))),
            Btn("清空", () => Fui.Growl.Clear(), ControlAppearance.Primary)));

        preview.Children.Add(DemoUi.Label("Desktop / Global", 16));
        preview.Children.Add(CreateRow(
            Btn("信息", () => Fui.Growl.InfoGlobal(InfoOf(GrowlInfoType.Info, "全局消息")), ControlAppearance.Info),
            Btn("成功", () => Fui.Growl.SuccessGlobal(InfoOf(GrowlInfoType.Success, "全局成功")), ControlAppearance.Success),
            Btn("警告", () => Fui.Growl.WarningGlobal(InfoOf(GrowlInfoType.Warning, "全局警告", i =>
            {
                i.CancelStr = "忽略";
                i.ActionBeforeClose = c => { Fui.Growl.InfoGlobal(c ? "已确认" : "已忽略"); return true; };
            })), ControlAppearance.Caution),
            Btn("错误", () => Fui.Growl.ErrorGlobal(InfoOf(GrowlInfoType.Error, "全局错误")), ControlAppearance.Danger),
            Btn("询问", () => Fui.Growl.AskGlobal(InfoOf(GrowlInfoType.Ask, "全局确认？", i =>
            {
                i.ActionBeforeClose = c => { Fui.Growl.InfoGlobal(c ? "确定" : "取消"); return true; };
            })), ControlAppearance.Primary),
            Btn("严重", () => Fui.Growl.FatalGlobal(InfoOf(GrowlInfoType.Fatal, "全局致命", i => i.ShowDateTime = false))),
            Btn("清空", Fui.Growl.ClearGlobal, ControlAppearance.Primary)));

        var newWindow = new Fui.Button { Content = "New Window（Token 面板）", Margin = new Thickness(0, 12, 0, 0) };
        newWindow.Click += (_, _) => new GrowlDemoWindow { Owner = Application.Current?.MainWindow }.Show();

        var notification = new Fui.Button
        {
            Content = "Notification.Show（桌面浮窗）",
            Appearance = ControlAppearance.Secondary,
            Margin = new Thickness(0, 8, 0, 0)
        };
        notification.Click += (_, _) =>
        {
            var card = new Fui.Card
            {
                Width = 280,
                Content = new Fui.TextBlock { Text = "HandyControl Notification 对标", FontTypography = FontTypography.Body }
            };
            Fui.Notification.Show(card, NotificationShowAnimation.HorizontalMove);
        };
        preview.Children.Add(newWindow);
        preview.Children.Add(notification);

        var grid = DemoUi.Props(options,
            ("TransitionMode", "动画"),
            ("WaitTime", "行为"),
            ("ShowDateTime", "外观"));
        grid.PropertyValueChanged += (_, _) => ApplyMode(options.TransitionMode);

        Content = DemoUi.Build(
            preview,
            grid,
            () => """
                  <!-- 主窗口：Growl.SetTransitionMode(Window, TransitionMode) -->
                  Growl.Info("消息");
                  Growl.InfoGlobal("桌面全局");
                  """,
            () => """
                  Growl.SetTransitionMode(this, GrowlTransitionMode.Right2LeftWithFade);
                  Growl.Success("操作成功");
                  Growl.AskGlobal("确认？", confirmed => true);
                  Growl.ClearGlobal();
                  """);
    }

    private static WrapPanel CreateRow(params Fui.Button[] buttons)
    {
        var panel = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        foreach (var b in buttons)
        {
            b.Margin = new Thickness(0, 0, 6, 6);
            panel.Children.Add(b);
        }
        return panel;
    }

    private static Fui.Button Btn(string text, Action action, ControlAppearance appearance = ControlAppearance.Secondary)
    {
        var button = new Fui.Button { Content = text, Appearance = appearance };
        button.Click += (_, _) => action();
        return button;
    }

    private sealed class GrowlDemoOptions
    {
        public GrowlTransitionMode TransitionMode { get; set; } = GrowlTransitionMode.Top2BottomWithFade;
        public int WaitTime { get; set; } = 6;
        public bool ShowDateTime { get; set; } = true;
    }
}

[DemoPage("Snackbar", "反馈", 20)]
public sealed class SnackbarPage : DemoPageBase
{
    public SnackbarPage()
    {
        var presenter = new Fui.SnackbarPresenter { Height = 80 };
        var button = new Fui.Button { Content = "Show Snackbar", Appearance = ControlAppearance.Primary };
        button.Click += async (_, _) =>
        {
            var snackbar = new Fui.Snackbar(presenter)
            {
                Title = "Saved",
                Content = "Settings written.",
                Appearance = ControlAppearance.Success,
                Timeout = TimeSpan.FromSeconds(2)
            };
            await snackbar.ShowAsync();
        };
        Content = DemoUi.Build(
            new StackPanel { Children = { button, presenter }, VerticalAlignment = VerticalAlignment.Center },
            DemoUi.Hint("Click to show temporary snackbar"),
            () => """
                  <ui:SnackbarPresenter x:Name="RootSnackbar"/>
                  <!-- code: await new Snackbar(RootSnackbar){ Title="Saved" }.ShowAsync(); -->
                  """,
            () => """
                  var snackbar = new Snackbar(presenter) { Title = "Saved", Content = "Settings written." };
                  await snackbar.ShowAsync();
                  """);
    }
}

[DemoPage("PlaybackSlider", "反馈", 28)]
public sealed class PlaybackSliderPage : DemoPageBase
{
    public PlaybackSliderPage()
    {
        var seek = new Fui.PlaybackSlider
        {
            Kind = Fui.PlaybackSliderKind.Seek,
            Width = 320,
            Value = 350
        };
        var volume = new Fui.PlaybackSlider
        {
            Kind = Fui.PlaybackSliderKind.Volume,
            Value = 70,
            Margin = new Thickness(24, 0, 0, 0)
        };
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { seek, volume }
        };
        Content = DemoUi.Build(
            row,
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("Seek：青绿色已播轨 + 白点阴影；IsMoveToPointEnabled=False。"),
                    DemoUi.Hint("Volume：竖向渐变轨。对标 VideoWall Playback*。", 8)
                }
            },
            () => """
                  <ui:PlaybackSlider Kind="Seek" Maximum="1000" Value="350"/>
                  <ui:PlaybackSlider Kind="Volume" Value="70"/>
                  """,
            () => """
                  var seek = new PlaybackSlider { Kind = PlaybackSliderKind.Seek };
                  """);
    }
}

[DemoPage("Carousel", "反馈", 29)]
public sealed class CarouselPage : DemoPageBase
{
    public CarouselPage()
    {
        var colors = new[] { "#0B3D3A", "#1D4ED8", "#7C3AED" };
        var items = colors.Select(c => new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)!),
            Child = new Fui.TextBlock
            {
                Text = "Slide",
                FontTypography = FontTypography.Subtitle,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        }).ToList();

        var carousel = new Fui.Carousel
        {
            Width = 420,
            Height = 200,
            ItemsSource = items,
            AutoPlay = true,
            ShowNavigation = true,
            NavigationMode = Fui.CarouselNavigationMode.Hover,
            FallbackContent = new Fui.TextBlock { Text = "无图片时的 Fallback", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };

        Content = DemoUi.Build(
            carousel,
            carousel,
            [("AutoPlay", "行为"), ("ShowNavigation", "行为"), ("NavigationMode", "行为")],
            DemoUi.Hint("对标 Installer 轮播 + VideoWall 箭头/圆点；Hover 显导航。", 8),
            () => """
                  <ui:Carousel AutoPlay="True" ShowNavigation="True" NavigationMode="Hover"/>
                  """,
            () => """
                  var carousel = new Carousel { AutoPlay = true, ShowNavigation = true };
                  """);
    }
}

[DemoPage("EmptyState", "反馈", 31)]
public sealed class EmptyStatePage : DemoPageBase
{
    public EmptyStatePage()
    {
        var empty = new Fui.EmptyState
        {
            Title = "暂无内容",
            Description = "添加源或刷新列表后将显示在这里。",
            Icon = new Fui.SymbolIcon(Symbol.List) { FontSize = 36, Foreground = DemoUi.ThemeBrush("Muted", "#64748B") },
            Action = new Fui.Button { Content = "添加", Appearance = ControlAppearance.Primary, Height = 34, MinWidth = 88 }
        };
        Content = DemoUi.Build(
            empty,
            empty,
            [("Title", "内容"), ("Description", "内容")],
            DemoUi.Hint("VideoWall / 列表空态共用。"),
            () => """
                  <ui:EmptyState Title="暂无内容" Description="…"/>
                  """,
            () => """
                  var empty = new EmptyState { Title = "暂无内容" };
                  """);
    }
}

[DemoPage("ToolCard", "表面", 50)]
public sealed class ToolCardPage : DemoPageBase
{
    public ToolCardPage()
    {
        var card = new Fui.ToolCard
        {
            Width = 280,
            Title = "视频墙",
            Subtitle = "已安装 · 运行中",
            StatusBrush = DemoUi.ThemeBrush("ToolCardRunningBg", "#1E3A5F"),
            Icon = new Fui.SymbolIcon(Symbol.Play) { FontSize = 18 },
            IsProgressVisible = true,
            Progress = 42,
            ProgressStyle = Fui.ToolCardProgressStyle.Bar
        };

        var moreMenu = new ContextMenu
        {
            Style = DemoUi.ThemeStyle("ToolCardContextMenu")
        };
        var itemStyle = DemoUi.ThemeStyle("ToolCardMenuItem");
        moreMenu.Items.Add(new MenuItem { Header = "打开", Style = itemStyle });
        moreMenu.Items.Add(new MenuItem { Header = "停止", Style = itemStyle });
        moreMenu.Items.Add(new MenuItem { Header = "卸载", Style = itemStyle });
        card.MoreMenu = moreMenu;

        string Xaml() => $$"""
            <ui:ToolCard Title="视频墙" Subtitle="已安装 · 运行中"
                         Progress="{{card.Progress:0}}" IsProgressVisible="True"
                         ProgressStyle="{{card.ProgressStyle}}">
              <ui:ToolCard.MoreMenu>
                <ContextMenu Style="{StaticResource ToolCardContextMenu}">
                  <MenuItem Header="打开" Style="{StaticResource ToolCardMenuItem}"/>
                </ContextMenu>
              </ui:ToolCard.MoreMenu>
            </ui:ToolCard>
            """;

        string Csharp() => $$"""
            var card = new ToolCard
            {
                Title = "视频墙",
                Progress = {{card.Progress:0}},
                ProgressStyle = ToolCardProgressStyle.{{card.ProgressStyle}},
                MoreMenu = menu
            };
            """;

        Content = DemoUi.Build(
            card,
            card,
            [
                ("Title", "内容"),
                ("Subtitle", "内容"),
                ("Progress", "进度"),
                ("ProgressStyle", "进度"),
                ("IsProgressVisible", "进度")
            ],
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("更多按钮无选中态，点击弹出 ToolCardContextMenu；进度支持 Bar / Background / Border。")
                }
            },
            Xaml,
            Csharp);
    }
}

[DemoPage("ActionToast", "反馈", 32)]
public sealed class ActionToastPage : DemoPageBase
{
    public ActionToastPage()
    {
        var toast = new Fui.ActionToast
        {
            Title = "投影请求",
            Message = "对端请求开启投屏功能。",
            IsOpen = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0)
        };
        Content = DemoUi.Build(
            toast,
            toast,
            [("IsOpen", "状态"), ("Title", "内容"), ("Message", "内容")],
            DemoUi.Hint("对标投影 FeatureToast：主/次按钮 + 可选超时。", 8),
            () => """
                  <ui:ActionToast Title="投影请求" Message="…" IsOpen="True"/>
                  """,
            () => """
                  var toast = new ActionToast { Title = "投影请求", IsOpen = true };
                  """);
    }
}

[DemoPage("ProgressRing", "反馈", 30)]
public sealed class ProgressRingPage : DemoPageBase
{
    public ProgressRingPage()
    {
        var ring = new Fui.ProgressRing { Width = 48, Height = 48, IsIndeterminate = false, Progress = 65 };
        Content = DemoUi.Build(
            ring,
            ring,
            [("IsIndeterminate", "状态"), ("Progress", "数值")],
            DemoUi.Hint("默认 Progress=65 确定弧；勾选 IsIndeterminate 看不确定动画"),
            () => """
                  <ui:ProgressRing IsIndeterminate="False" Progress="65" Width="48" Height="48"/>
                  """,
            () => """
                  var ring = new ProgressRing { IsIndeterminate = false, Progress = 65 };
                  """);
    }
}

[DemoPage("MessageBox", "反馈", 45)]
public sealed class MessageBoxPage : DemoPageBase
{
    public MessageBoxPage()
    {
        var log = DemoUi.Hint("", topMargin: 12);
        var msgOptions = new MessageBoxDemoOptions();
        var open = new Fui.Button { Content = "打开 MessageBox", Appearance = ControlAppearance.Primary };
        open.Click += async (_, _) =>
        {
            var box = new Fui.MessageBox
            {
                Title = "确认操作",
                Content = "是否保存当前更改？",
                PrimaryButtonText = "保存",
                SecondaryButtonText = "不保存",
                CloseButtonText = "取消",
                Severity = msgOptions.Severity
            };
            var result = await box.ShowDialogAsync();
            log.Text = $"Result: {result}";
        };
        Content = DemoUi.Build(
            new StackPanel { Children = { open, log }, VerticalAlignment = VerticalAlignment.Center },
            msgOptions,
            [("Severity", "对话框")],
            DemoUi.Hint("ShowDialogAsync + Primary/Secondary/Close；扩展 Severity。"),
            () => """
                  var box = new MessageBox { Title = "确认", Content = "...", PrimaryButtonText = "确定" };
                  var result = await box.ShowDialogAsync();
                  """,
            () => """
                  await MessageBox.ShowAsync("标题", "内容");
                  """);
    }
}

[DemoPage("Badge", "反馈", 50)]
public sealed class BadgePage : DemoPageBase
{
    public BadgePage()
    {
        var badge = new Fui.Badge { Content = "NEW", Appearance = ControlAppearance.Primary };
        Content = DemoUi.Build(
            badge,
            badge,
            [("Appearance", "外观"), ("Content", "内容")],
            null,
            () => """
                  <ui:Badge Appearance="Primary" Content="NEW"/>
                  """,
            () => """
                  var badge = new Badge { Content = "NEW", Appearance = ControlAppearance.Primary };
                  """);
    }
}

[DemoPage("Flyout", "反馈", 55)]
public sealed class FlyoutPage : DemoPageBase
{
    public FlyoutPage()
    {
        var flyout = new Fui.Flyout
        {
            Content = DemoUi.Body("这是 Flyout 内容，点击外部关闭。"),
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
        };
        var btn = new Fui.Button { Content = "打开 Flyout", Appearance = ControlAppearance.Secondary };
        flyout.PlacementTarget = btn;
        btn.Click += (_, _) => flyout.IsOpen = true;
        Content = DemoUi.Build(
            new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Children = { btn, flyout }
            },
            flyout,
            [("IsOpen", "状态"), ("Placement", "布局")],
            null,
            () => """
                  <ui:Button x:Name="Anchor" Content="打开"/>
                  <ui:Flyout PlacementTarget="{Binding ElementName=Anchor}" IsOpen="True">...</ui:Flyout>
                  """,
            () => """
                  flyout.PlacementTarget = button;
                  flyout.IsOpen = true;
                  """);
    }
}

[DemoPage("ThumbRate", "反馈", 60)]
public sealed class ThumbRatePage : DemoPageBase
{
    public ThumbRatePage()
    {
        var rate = new Fui.ThumbRate { State = Fui.ThumbRateState.None };
        var log = DemoUi.Hint("State: None", topMargin: 12);
        rate.StateChanged += (_, _) => log.Text = $"State: {rate.State}";
        Content = DemoUi.Build(
            new StackPanel { Children = { rate, log }, VerticalAlignment = VerticalAlignment.Center },
            DemoUi.Hint("点击切换 Liked / Disliked；再点取消。"),
            () => """
                  <ui:ThumbRate State="Liked"/>
                  """,
            () => """
                  var rate = new ThumbRate { State = ThumbRateState.None };
                  """);
    }
}

[DemoPage("RatingControl", "反馈", 65)]
public sealed class RatingControlPage : DemoPageBase
{
    public RatingControlPage()
    {
        var rating = new Fui.RatingControl { Value = 3.5, HalfStarEnabled = true };
        Content = DemoUi.Build(
            rating,
            rating,
            [("Value", "数值"), ("HalfStarEnabled", "行为"), ("IsReadOnly", "行为")],
            null,
            () => $"""
                   <ui:RatingControl Value="{rating.Value}" HalfStarEnabled="True"/>
                   """,
            () => """
                  var rating = new RatingControl { Value = 3.5, MaxRating = 5 };
                  """);
    }
}

[DemoPage("ContentDialog", "反馈", 40)]
public sealed class ContentDialogPage : DemoPageBase
{
    public ContentDialogPage()
    {
        var root = new Grid();
        var dialogHost = new Fui.ContentDialogHost();
        var resultText = DemoUi.Hint("", topMargin: 12);
        var open = new Fui.Button { Content = "Open dialog", Appearance = ControlAppearance.Danger };
        open.Click += async (_, _) =>
        {
            var dialog = new Fui.ContentDialog
            {
                Title = "Confirm delete",
                Content = DemoUi.Body("This action cannot be undone."),
                PrimaryButtonText = "Delete",
                CloseButtonText = "Cancel"
            };
            var result = await dialog.ShowAsync(dialogHost);
            resultText.Text = $"Result: {result}";
        };
        root.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { open, resultText }
        });
        root.Children.Add(dialogHost);
        Content = DemoUi.Build(
            root,
            DemoUi.Hint("ContentDialogHost.ShowAsync 隔离浮层"),
            () => """
                  <ui:ContentDialogHost x:Name="DialogHost"/>
                  """,
            () => """
                  var result = await dialog.ShowAsync(dialogHost);
                  """);
    }
}

[DemoPage("TitleBar", "Shell", 10)]
public sealed class TitleBarPage : DemoPageBase
{
    public TitleBarPage()
    {
        var bar = new Fui.TitleBar
        {
            Title = "Sample Window",
            Icon = new Fui.SymbolIcon(Symbol.Home) { FontSize = 16 },
            TitleAlignment = TitleAlignment.Left,
            Background = System.Windows.Media.Brushes.Transparent
        };
        Content = DemoUi.Build(
            new Border
            {
                BorderBrush = System.Windows.Media.Brushes.Gray,
                BorderThickness = new Thickness(1),
                Child = bar,
                Height = 48
            },
            bar,
            [
                ("Title", "标题栏"),
                ("TitleAlignment", "标题栏"),
                ("ShowMinimize", "按钮"),
                ("ShowMaximize", "按钮"),
                ("ShowClose", "按钮")
            ],
            DemoUi.Hint("LeftContent / RightContent 嵌入控件；TitleAlignment 左对齐或居中。"),
            () => $$"""
                  <ui:TitleBar Title="Sample Window" TitleAlignment="{{bar.TitleAlignment}}"
                               Icon="{ui:SymbolIcon Symbol=Home}"/>
                  """,
            () => $$"""
                  var bar = new TitleBar
                  {
                      Title = "Sample Window",
                      TitleAlignment = TitleAlignment.{{bar.TitleAlignment}},
                      LeftContent = new Button { Content = "左" },
                      RightContent = new Button { Content = "右" }
                  };
                  """);
    }
}

[DemoPage("FlyWindow", "Shell", 15)]
public sealed class FlyWindowPage : DemoPageBase
{
    public FlyWindowPage()
    {
        Content = DemoUi.Build(
            DemoUi.Body("继承 FlyWindow：内置 TitleBar + 主题；可设 TitleAlignment、LeftContent、RightContent、TitleIcon。"),
            DemoUi.Hint("FlyWindow : FluentWindow，保留无边框/壁纸/材质等窗口能力。"),
            () => """
                  <ui:FlyWindow Title="App" TitleAlignment="Center" TitleIcon="{ui:SymbolIcon Symbol=Home}">
                    <ui:FlyWindow.LeftContent>
                      <ui:Button Content="菜单"/>
                    </ui:FlyWindow.LeftContent>
                    <TextBlock Text="客户区内容" Margin="16"/>
                  </ui:FlyWindow>
                  """,
            () => """
                  public partial class MainWindow : FlyWindow
                  {
                      public MainWindow()
                      {
                          Title = "App";
                          TitleAlignment = TitleAlignment.Center;
                          TitleIcon = new SymbolIcon(Symbol.Home);
                          LeftContent = new Button { Content = "菜单" };
                          Content = new TextBlock { Text = "客户区" };
                      }
                  }
                  """);
    }
}

[DemoPage("FlyUserControl", "Shell", 18)]
public sealed class FlyUserControlPage : DemoPageBase
{
    public FlyUserControlPage()
    {
        Content = DemoUi.Build(
            DemoUi.Body("继承 FlyUserControl：等同 UserControl，并接入 ThemeService 主题回调与默认前景色。"),
            DemoUi.Hint("override OnThemeChanged 以刷新自绘颜色。"),
            () => """
                  <local:MyView />
                  """,
            () => """
                  public class MyView : FlyUserControl
                  {
                      protected override void OnThemeChanged(ApplicationTheme theme) { /* 刷新 */ }
                  }
                  """);
    }
}

[DemoPage("FluentWindow", "Shell", 20)]
public sealed class FluentWindowPage : DemoPageBase
{
    public FluentWindowPage()
    {
        var windowOpts = new FluentWindowDemoOptions();
        Content = DemoUi.Build(
            DemoUi.Body("Gallery 本身即 FluentWindow。可在独立 Window 中继承 ui:FluentWindow；带标题栏请用 FlyWindow。"),
            windowOpts,
            [("BackdropType", "窗口")],
            DemoUi.Hint("ExtendsContentIntoTitleBar + WindowBackdropType"),
            () => $"""
                  <ui:FluentWindow ExtendsContentIntoTitleBar="True" WindowBackdropType="{windowOpts.BackdropType}">
                    <ui:TitleBar Title="App"/>
                  </ui:FluentWindow>
                  """,
            () => $$"""
                  public partial class MainWindow : FluentWindow { WindowBackdropType = WindowBackdropType.{{windowOpts.BackdropType}}; }
                  """);
    }
}

[DemoPage("NavigationView", "导航", 10)]
public sealed class NavigationViewPage : DemoPageBase
{
    public NavigationViewPage()
    {
        var nav = new Fui.NavigationView
        {
            Height = 360,
            Width = 560,
            PaneTitle = "Demo",
            Content = DemoUi.Body("Select an item")
        };
        nav.MenuItems.Add(new Fui.NavigationViewItem
        {
            Content = "Home",
            Icon = new Fui.SymbolIcon(Symbol.Home)
        });
        nav.MenuItems.Add(new Fui.NavigationViewItem
        {
            Content = "Settings",
            Icon = new Fui.SymbolIcon(Symbol.Settings)
        });
        nav.SelectionChanged += (_, _) =>
        {
            if (nav.SelectedItem is Fui.NavigationViewItem item)
                nav.NavigateContent(DemoUi.Body($"Selected: {item.Content}"));
        };
        Content = DemoUi.Build(
            nav,
            nav,
            [("IsPaneOpen", "导航"), ("PaneDisplayMode", "导航"), ("PaneTitle", "导航")],
            DemoUi.Hint("切换菜单项会入栈；有历史时显示返回。PaneDisplayMode：Left/Top。"),
            () => """
                  <ui:NavigationView PaneTitle="Demo" PaneDisplayMode="Left">
                    <ui:NavigationView.MenuItems>
                      <ui:NavigationViewItem Content="Home" Icon="{ui:SymbolIcon Symbol=Home}"/>
                    </ui:NavigationView.MenuItems>
                  </ui:NavigationView>
                  """,
            () => """
                  var nav = new NavigationView { PaneTitle = "Demo" };
                  nav.NavigateContent(page);
                  nav.GoBack();
                  """);
    }
}

[DemoPage("BreadcrumbBar", "导航", 20)]
public sealed class BreadcrumbBarPage : DemoPageBase
{
    public BreadcrumbBarPage()
    {
        var bar = new Fui.BreadcrumbBar();
        bar.Items.Add(new Fui.BreadcrumbBarItem { Content = "Home" });
        bar.Items.Add(new Fui.BreadcrumbBarItem { Content = "Library" });
        bar.Items.Add(new Fui.BreadcrumbBarItem { Content = "Button" });
        var log = DemoUi.Hint("", topMargin: 12);
        bar.ItemClicked += (_, e) => log.Text = $"Clicked[{e.Index}]: {e.Item.Content}";
        Content = DemoUi.Build(
            new StackPanel { Children = { bar, log } },
            bar,
            [("MaxDisplayedItems", "布局")],
            DemoUi.Hint("ItemClicked 含 Index；可设 MaxDisplayedItems 折叠中间项"),
            () => """
                  <ui:BreadcrumbBar>
                    <ui:BreadcrumbBarItem Content="Home"/>
                    <ui:BreadcrumbBarItem Content="Library"/>
                  </ui:BreadcrumbBar>
                  """,
            () => """
                  var bar = new BreadcrumbBar();
                  bar.Items.Add(new BreadcrumbBarItem { Content = "Home" });
                  """);
    }
}

[DemoPage("CapsuleBreadcrumbBar", "导航", 22)]
public sealed class CapsuleBreadcrumbBarPage : DemoPageBase
{
    public CapsuleBreadcrumbBarPage()
    {
        var bar = new Fui.CapsuleBreadcrumbBar { HorizontalAlignment = HorizontalAlignment.Left };
        bar.SetItems(new[]
        {
            new FlyScreen.Ui.Navigation.CapsuleBreadcrumbSegment { Id = "net", Title = "网络", IsClickable = true },
            new FlyScreen.Ui.Navigation.CapsuleBreadcrumbSegment { Id = "pc", Title = "本机", IsClickable = true },
            new FlyScreen.Ui.Navigation.CapsuleBreadcrumbSegment { Id = "tools", Title = "工具", IsActive = true, ShowClose = true }
        });
        var log = DemoUi.Hint("", topMargin: 12);
        bar.SegmentClicked += (_, e) => log.Text = $"点击: {e.Segment.Title}";
        bar.SegmentCloseClicked += (_, e) =>
        {
            log.Text = $"关闭: {e.Segment.Title}";
            bar.Items.Remove(e.Segment);
        };
        // —— 外观工具条：分隔符 / 外形 / 间距 / 宽度 / 内边距 / 背景图 ——
        System.Windows.Controls.Button Tool(string text, Action act)
        {
            var btn = new System.Windows.Controls.Button
            {
                Content = text,
                Style = DemoUi.ThemeStyle("ToolButton", "Button"),
                Margin = new Thickness(0, 0, 6, 0),
                Padding = new Thickness(10, 3, 10, 3)
            };
            btn.Click += (_, _) => act();
            return btn;
        }

        var separatorRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        separatorRow.Children.Add(DemoUi.Hint("分隔符", 0));
        foreach (var (label, style) in new[]
                 {
                     ("无", FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.None),
                     ("|", FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.Bar),
                     ("·", FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.Dot),
                     ("<", FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.Left),
                     (">", FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.Right),
                     ("自定义 →", FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.Custom)
                 })
        {
            var target = style;
            separatorRow.Children.Add(Tool(label, () =>
            {
                bar.Separator = target;
                if (target == FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.Custom)
                    bar.SeparatorText = "→";
                log.Text = $"分隔符：{target}";
            }));
        }

        var shapeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        shapeRow.Children.Add(DemoUi.Hint("外形", 0));
        shapeRow.Children.Add(Tool("胶囊", () =>
        {
            bar.ChipShape = FlyScreen.Ui.Navigation.CapsuleChipShape.Capsule;
            log.Text = "外形：胶囊";
        }));
        shapeRow.Children.Add(Tool("平行四边形", () =>
        {
            bar.ChipShape = FlyScreen.Ui.Navigation.CapsuleChipShape.Parallelogram;
            log.Text = $"外形：平行四边形（斜量 {bar.ChipSkew}）";
        }));

        var spacingRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        spacingRow.Children.Add(DemoUi.Hint("间距", 0));
        foreach (var gap in new[] { 0d, 4d, 8d, 16d })
        {
            var g = gap;
            spacingRow.Children.Add(Tool(g.ToString("0"), () =>
            {
                bar.SeparatorSpacing = g;
                bar.ItemSpacing = g;
                log.Text = $"间距：{g}（分隔符单侧 / 无分隔符时胶囊之间）";
            }));
        }

        var widthRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        widthRow.Children.Add(DemoUi.Hint("宽度", 0));
        foreach (var width in new[] { 0d, 96d, 140d })
        {
            var w = width;
            widthRow.Children.Add(Tool(w <= 0 ? "自适应" : w.ToString("0"), () =>
            {
                bar.ChipWidth = w;
                log.Text = w <= 0 ? "宽度：自适应" : $"宽度：{w}";
            }));
        }

        var paddingRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        paddingRow.Children.Add(DemoUi.Hint("内边距", 0));
        paddingRow.Children.Add(Tool("12,5", () =>
        {
            bar.ChipPadding = new Thickness(12, 5, 12, 5);
            log.Text = "内边距：12,5";
        }));
        paddingRow.Children.Add(Tool("20,5", () =>
        {
            bar.ChipPadding = new Thickness(20, 5, 20, 5);
            log.Text = "内边距：20,5";
        }));
        paddingRow.Children.Add(Tool("背景图 开/关", () =>
        {
            bar.ChipBackgroundImage = bar.ChipBackgroundImage is null ? CreateChipBackdrop() : null;
            log.Text = bar.ChipBackgroundImage is null ? "背景图：关" : "背景图：开";
        }));

        var indicatorRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        indicatorRow.Children.Add(DemoUi.Hint("标识线", 0));
        indicatorRow.Children.Add(Tool("开", () => { bar.ShowActiveIndicator = true; log.Text = "激活标识线：开"; }));
        indicatorRow.Children.Add(Tool("关", () => { bar.ShowActiveIndicator = false; log.Text = "激活标识线：关"; }));

        var edgeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        edgeRow.Children.Add(DemoUi.Hint("首项", 0));
        foreach (var (label, edge) in new[]
                 {
                     ("圆角", FlyScreen.Ui.Navigation.CapsuleEdgeStyle.Round),
                     ("直角", FlyScreen.Ui.Navigation.CapsuleEdgeStyle.Flat),
                     ("斜切", FlyScreen.Ui.Navigation.CapsuleEdgeStyle.Skew)
                 })
        {
            var target = edge;
            edgeRow.Children.Add(Tool(label, () => { bar.FirstEdgeStyle = target; log.Text = $"首项：{target}"; }));
        }

        edgeRow.Children.Add(DemoUi.Hint("末项", 0));
        foreach (var (label, edge) in new[]
                 {
                     ("圆角", FlyScreen.Ui.Navigation.CapsuleEdgeStyle.Round),
                     ("直角", FlyScreen.Ui.Navigation.CapsuleEdgeStyle.Flat),
                     ("斜切", FlyScreen.Ui.Navigation.CapsuleEdgeStyle.Skew)
                 })
        {
            var target = edge;
            edgeRow.Children.Add(Tool(label, () => { bar.LastEdgeStyle = target; log.Text = $"末项：{target}"; }));
        }

        edgeRow.Children.Add(Tool("贴合分段", () =>
        {
            bar.Separator = FlyScreen.Ui.Navigation.CapsuleSeparatorStyle.None;
            bar.ItemSpacing = 0;
            bar.ChipShape = FlyScreen.Ui.Navigation.CapsuleChipShape.Parallelogram;
            bar.ShowActiveIndicator = true;
            log.Text = "贴合分段：无分隔符 + 间距 0 + 标识线";
        }));

        var tools = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        tools.Children.Add(separatorRow);
        tools.Children.Add(shapeRow);
        tools.Children.Add(spacingRow);
        tools.Children.Add(widthRow);
        tools.Children.Add(paddingRow);
        tools.Children.Add(indicatorRow);
        tools.Children.Add(edgeRow);

        Content = DemoUi.Build(
            new StackPanel { Children = { bar, tools, log }, VerticalAlignment = VerticalAlignment.Center },
            DemoUi.Hint("步骤式焦点：点击只切换激活胶囊，不移除其它项；可 ShowClose"),
            () => """
                  bar.SetItems(new[] {
                    new CapsuleBreadcrumbSegment { Id="a", Title="网络" },
                    new CapsuleBreadcrumbSegment { Id="b", Title="工具", IsActive=true, ShowClose=true }
                  });
                  """,
            () => """
                  var bar = new CapsuleBreadcrumbBar();
                  bar.SegmentClicked += (_, e) => { /* 已 NavigateTo：仅切换 IsActive */ };
                  """);
    }

    /// <summary>演示用胶囊背景图（纯代码渐变，避免依赖图片资源）。</summary>
    private static System.Windows.Media.ImageSource CreateChipBackdrop()
    {
        var brush = new System.Windows.Media.LinearGradientBrush(
            System.Windows.Media.Color.FromRgb(0xDB, 0xEA, 0xFE),
            System.Windows.Media.Color.FromRgb(0xBF, 0xD3, 0xFE),
            new System.Windows.Point(0, 0),
            new System.Windows.Point(1, 1));
        var group = new System.Windows.Media.DrawingGroup();
        group.Children.Add(new System.Windows.Media.GeometryDrawing(
            brush, null, new System.Windows.Media.RectangleGeometry(new System.Windows.Rect(0, 0, 96, 32))));
        return new System.Windows.Media.DrawingImage(group);
    }
}

[DemoPage("PathBreadcrumbBar", "导航", 24)]
public sealed class PathBreadcrumbBarPage : DemoPageBase
{
    public PathBreadcrumbBarPage()
    {
        var bar = new Fui.PathBreadcrumbBar
        {
            Width = 480,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsValidationEnabled = false,
            ValidationKind = InputValidationKind.Regex,
            ValidationPattern = @"^[\w/\\.-]+$"
        };
        bar.SetNavState(canBack: true, canForward: false, canUp: true);
        bar.SetItems(new[]
        {
            new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = null, Title = "/", ParentId = null },
            new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "docs", Title = "Documents", ParentId = null },
            new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "proj", Title = "Projects", ParentId = "docs" },
            new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "fly", Title = "FlyScreen", ParentId = "proj" },
            new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "src", Title = "src", ParentId = "fly" }
        });
        bar.SiblingProvider = parentId => parentId switch
        {
            null => new[]
            {
                new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "docs", Title = "Documents", ParentId = null },
                new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "pic", Title = "Pictures", ParentId = null }
            },
            "docs" => new[]
            {
                new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "proj", Title = "Projects", ParentId = "docs" },
                new FlyScreen.Ui.Navigation.PathBreadcrumbItem { Id = "work", Title = "Work", ParentId = "docs" }
            },
            _ => Array.Empty<FlyScreen.Ui.Navigation.PathBreadcrumbItem>()
        };

        var log = DemoUi.Hint("", topMargin: 12);
        bar.SegmentClicked += (_, e) => log.Text = $"段: {e.Item.Title} ({e.Item.Id})";
        bar.PathCommitted += (_, e) => log.Text = $"跳转到: {e.Path}";
        bar.BackClicked += (_, _) => log.Text = "后退";
        bar.RefreshClicked += (_, _) => log.Text = "刷新";

        Content = DemoUi.Build(
            new StackPanel { Children = { bar, log } },
            bar,
            DemoUi.ValidationDefs,
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("点空白进入编辑；可粘贴路径后回车跳转到对应分段。"),
                    DemoUi.ValidationFooter(bar)
                }
            },
            () => $"""
                  <ui:PathBreadcrumbBar Width="480"
                                         {DemoUi.ValidationAttrs(bar.IsValidationEnabled, bar.ValidationKind, bar.ValidationFormat, bar.ValidationPattern, bar.ValidationMessageTemplate, bar.AllowEmpty)}/>
                  <!-- PathCommitted：粘贴路径 + Enter -->
                  """,
            () => $$"""
                  var bar = new PathBreadcrumbBar
                  {
                      {{DemoUi.ValidationCs(bar.IsValidationEnabled, bar.ValidationKind, bar.ValidationFormat, bar.ValidationPattern, bar.ValidationMessageTemplate, bar.AllowEmpty, indent: 6)}}
                  };
                  bar.SetItems(items);
                  bar.PathCommitted += (_, e) => Open(e.Path);
                  var group = new InputValidationGroup();
                  group.Add(bar);
                  if (!group.ValidateAll()) return;
                  """);
    }
}

[DemoPage("SideNav", "导航", 15)]
public sealed class SideNavPage : DemoPageBase
{
    public SideNavPage()
    {
        var nav = new Fui.SideNav { Height = 360 };
        nav.Items.Add(new Fui.SideNavItem
        {
            Header = "基础",
            Icon = new Fui.SymbolIcon(Symbol.Home)
            {
                FontSize = 18,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B")!)
            }
        });
        nav.Items.Add(new Fui.SideNavItem
        {
            Header = "网络",
            Icon = new Fui.SymbolIcon(Symbol.Network)
            {
                FontSize = 18,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB")!)
            }
        });
        nav.Items.Add(new Fui.SideNavItem
        {
            Header = "设置",
            Icon = new Fui.SymbolIcon(Symbol.Settings)
            {
                FontSize = 18,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")!)
            }
        });
        nav.SelectedIndex = 0;
        var hint = DemoUi.Hint("选中：AccentLight；图标自带颜色，不被项 Foreground 洗色。");
        nav.SelectionChanged += (_, _) =>
        {
            if (nav.SelectedItem is Fui.SideNavItem item)
                hint.Text = $"Selected: {item.Header}";
        };

        Content = DemoUi.Build(
            nav,
            nav,
            [("SelectedIndex", "选择"), ("Width", "布局")],
            new StackPanel
            {
                Children =
                {
                    hint,
                    DemoUi.Hint("对标现网 NavBtn / SideNavBtn；宽 168、行高 40、圆角 8。", 8)
                }
            },
            () => """
                  <ui:SideNav>
                    <ui:SideNavItem Header="基础" Icon="{ui:SymbolIcon Home}"/>
                  </ui:SideNav>
                  """,
            () => """
                  var nav = new SideNav();
                  nav.Items.Add(new SideNavItem { Header = "基础" });
                  nav.SelectedIndex = 0;
                  """);
    }
}

[DemoPage("TabView", "导航", 30)]
public sealed class TabViewPage : DemoPageBase
{
    public TabViewPage()
    {
        var tabs = new Fui.TabView
        {
            Width = 420,
            Height = 280,
            CanAddTabs = true,
            CanReorderTabs = true
        };
        tabs.Items.Add(new Fui.TabViewItem
        {
            Header = "概况",
            Icon = new Fui.SymbolIcon(Symbol.Home) { FontSize = 14 },
            Content = DemoUi.Body("第一个页签内容。")
        });
        tabs.Items.Add(new Fui.TabViewItem
        {
            Header = "详情",
            Icon = new Fui.SymbolIcon(Symbol.List) { FontSize = 14 },
            Content = DemoUi.Body("第二个页签内容。")
        });
        tabs.Items.Add(new Fui.TabViewItem
        {
            Header = "固定",
            Icon = new Fui.SymbolIcon(Symbol.Lock) { FontSize = 14 },
            IsClosable = false,
            Content = DemoUi.Body("不可关闭的页签。")
        });
        // 额外页签用于演示溢出「更多」
        foreach (var (title, symbol) in new (string, Symbol)[]
                 {
                     ("网络", Symbol.Network),
                     ("安全", Symbol.Security),
                     ("日志", Symbol.Log),
                     ("设置", Symbol.Settings),
                     ("帮助", Symbol.Help)
                 })
        {
            tabs.Items.Add(new Fui.TabViewItem
            {
                Header = title,
                Icon = new Fui.SymbolIcon(symbol) { FontSize = 14 },
                Content = DemoUi.Body($"{title} 页签内容。")
            });
        }

        tabs.TabAdding += (_, e) =>
        {
            e.TabItem = new Fui.TabViewItem
            {
                Header = $"新建 {tabs.Items.Count + 1}",
                Icon = new Fui.SymbolIcon(Symbol.Add) { FontSize = 14 },
                Content = DemoUi.Body("通过 + 新增的页签。")
            };
        };

        Content = DemoUi.Build(
            tabs,
            tabs,
            [
                ("CanAddTabs", "页签"),
                ("CanReorderTabs", "页签"),
                ("CloseButtonOverlayMode", "页签"),
                ("CloseButtonPosition", "页签"),
                ("ActiveIndicatorPlacement", "页签")
            ],
            DemoUi.Hint("Icon 可选；过宽显示「⋯」更多，点溢出项会移到最左并激活。"),
            () => """
                  <ui:TabView CanAddTabs="True" ActiveIndicatorPlacement="Top">
                    <ui:TabViewItem Header="概况" Icon="{ui:SymbolIcon Symbol=Home}">...</ui:TabViewItem>
                    <ui:TabViewItem Header="固定" IsClosable="False">...</ui:TabViewItem>
                  </ui:TabView>
                  """,
            () => """
                  var tabs = new TabView {
                    CanAddTabs = true,
                    ActiveIndicatorPlacement = TabViewActiveIndicatorPlacement.Top
                  };
                  tabs.Items.Add(new TabViewItem {
                    Header = "概况",
                    Icon = new SymbolIcon(Symbol.Home) { FontSize = 14 }
                  });
                  """);
    }
}

[DemoPage("ListBox", "列表", 5)]
public sealed class ListBoxPage : DemoPageBase
{
    public ListBoxPage()
    {
        var names = Enumerable.Range(1, 12).Select(i => $"Item {i:00}").ToArray();

        var list = new Fui.ListBox
        {
            Width = 240,
            Height = 280,
            ItemsSource = names,
            SelectionMode = SelectionMode.Multiple
        };

        var small = new Fui.ListBox
        {
            Width = 240,
            Height = 280,
            Margin = new Thickness(16, 0, 0, 0),
            ItemsSource = names,
            SelectionMode = SelectionMode.Multiple
        };
        small.SetResourceReference(FrameworkElement.StyleProperty, "FlyListBox.Small");

        var preview = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { list, small }
        };

        DependencyPropertyDescriptor.FromProperty(Fui.ListBox.SelectionModeProperty, typeof(Fui.ListBox))
            ?.AddValueChanged(list, (_, _) => small.SelectionMode = list.SelectionMode);

        Content = DemoUi.Build(
            preview,
            list,
            [("SelectionMode", "选择")],
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("SelectionMode=Multiple/Extended 时自动显示项前复选框，与 IsSelected 联动。"),
                    DemoUi.Hint("右侧为 FlyListBox.Small；SelectionMode 同步两侧。", topMargin: 8)
                }
            },
            () => $"""
                  <ui:ListBox SelectionMode="{list.SelectionMode}"
                              Width="240" Height="280"/>
                  """,
            () => """
                  var list = new ListBox { ItemsSource = names, SelectionMode = SelectionMode.Multiple };
                  """);
    }
}

[DemoPage("ListView", "列表", 10)]
public sealed class ListViewPage : DemoPageBase
{
    public ListViewPage()
    {
        var data = Enumerable.Range(1, 20).Select(i => new
        {
            Index = i,
            Name = $"Name{i:00}",
            Remark = i % 2 == 0 ? "HandyControl style" : "Card row"
        }).ToArray();

        var list = new Fui.ListView
        {
            Width = 520,
            Height = 360,
            ItemsSource = data,
            SelectionMode = SelectionMode.Multiple,
            View = new Fui.GridView
            {
                Columns =
                {
                    new Fui.GridViewColumn { Header = "Index", DisplayMemberBinding = new Binding("Index"), Width = 80 },
                    new Fui.GridViewColumn { Header = "Name", DisplayMemberBinding = new Binding("Name"), Width = 140 },
                    new Fui.GridViewColumn { Header = "Remark", DisplayMemberBinding = new Binding("Remark"), Width = 220 }
                }
            }
        };

        var small = new Fui.ListView
        {
            Width = 520,
            Height = 180,
            Margin = new Thickness(0, 16, 0, 0),
            ItemsSource = data,
            SelectionMode = SelectionMode.Multiple,
            View = new Fui.GridView
            {
                Columns =
                {
                    new Fui.GridViewColumn { Header = "Index", DisplayMemberBinding = new Binding("Index"), Width = 80 },
                    new Fui.GridViewColumn { Header = "Name", DisplayMemberBinding = new Binding("Name"), Width = 140 },
                    new Fui.GridViewColumn { Header = "Remark", DisplayMemberBinding = new Binding("Remark"), Width = 220 }
                }
            }
        };
        small.SetResourceReference(FrameworkElement.StyleProperty, "FlyListView.Small");

        DependencyPropertyDescriptor.FromProperty(System.Windows.Controls.ListBox.SelectionModeProperty, typeof(Fui.ListView))
            ?.AddValueChanged(list, (_, _) => small.SelectionMode = list.SelectionMode);

        Content = DemoUi.Build(
            new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { list, small }
            },
            list,
            [("SelectionMode", "选择")],
            DemoUi.Hint("SelectionMode=Multiple/Extended 时行首自动显示选择复选框；下方 Small。"),
            () => $"""
                  <ui:ListView SelectionMode="{list.SelectionMode}">
                    <ui:ListView.View>
                      <ui:GridView>
                        <ui:GridViewColumn Header="Index" Width="80"/>
                      </ui:GridView>
                    </ui:ListView.View>
                  </ui:ListView>
                  """,
            () => """
                  var list = new ListView { ItemsSource = data, SelectionMode = SelectionMode.Multiple };
                  """);
    }
}

[DemoPage("GridView", "列表", 15)]
public sealed class GridViewPage : DemoPageBase
{
    public GridViewPage()
    {
        var items = Enumerable.Range(1, 24).Select(i => new
        {
            First = $"Name{i:00}",
            Last = $"Last{i:00}",
            Title = i % 2 == 0 ? "Engineer" : "Designer",
            Year = $"{1980 + (i % 40)}",
            Field = i % 3 == 0 ? "UI" : "Data"
        }).ToArray();

        var list = new Fui.ListView
        {
            Width = 560,
            Height = 360,
            ItemsSource = items,
            SelectionMode = SelectionMode.Multiple,
            View = new Fui.GridView
            {
                Columns =
                {
                    new Fui.GridViewColumn { Header = "First", DisplayMemberBinding = new Binding("First"), Width = 100 },
                    new Fui.GridViewColumn { Header = "Last", DisplayMemberBinding = new Binding("Last"), Width = 120 },
                    new Fui.GridViewColumn { Header = "Title", DisplayMemberBinding = new Binding("Title"), Width = 160 },
                    new Fui.GridViewColumn { Header = "Year", DisplayMemberBinding = new Binding("Year"), Width = 100 },
                    new Fui.GridViewColumn { Header = "Field", DisplayMemberBinding = new Binding("Field"), Width = 120 }
                }
            }
        };

        Content = DemoUi.Build(
            list,
            list,
            [("SelectionMode", "选择")],
            DemoUi.Hint("HandyControl：GridView 挂在 ListView.View；SelectionMode=Multiple 显示行首复选框。"),
            () => $"""
                  <ui:ListView SelectionMode="{list.SelectionMode}">
                    <ui:ListView.View>
                      <ui:GridView>...</ui:GridView>
                    </ui:ListView.View>
                  </ui:ListView>
                  """,
            () => """
                  var list = new ListView { ItemsSource = items, SelectionMode = SelectionMode.Multiple };
                  """);
    }
}

[DemoPage("TreeGrid", "列表", 30)]
public sealed class TreeGridPage : DemoPageBase
{
    public TreeGridPage()
    {
        var tree = new Fui.TreeGrid { Width = 680, Height = 360 };
        tree.Headers!.Add(new Fui.TreeGridHeader { Title = "类型", Group = "type", Width = 120 });
        tree.Headers.Add(new Fui.TreeGridHeader { Title = "负责人", Group = "owner", Width = 120 });
        tree.Headers.Add(new Fui.TreeGridHeader { Title = "进度", Group = "progress", Width = 100 });
        tree.Headers.Add(new Fui.TreeGridHeader { Title = "状态", Group = "status", Width = 100 });

        static System.Collections.Hashtable V(string type, string owner, string progress, string status) => new()
        {
            ["type"] = type,
            ["owner"] = owner,
            ["progress"] = progress,
            ["status"] = status
        };

        var root = new Fui.TreeGridItem
        {
            Header = "FlyScreen.Ui",
            IsExpanded = true,
            Values = V("Solution", "Team", "80%", "Active")
        };
        root.Items.Add(new Fui.TreeGridItem
        {
            Header = "Controls",
            IsExpanded = true,
            Values = V("Folder", "UI", "60%", "WIP")
        }.Also(c =>
        {
            c.Items.Add(new Fui.TreeGridItem { Header = "ListView", Values = V("Control", "A", "100%", "Done") });
            c.Items.Add(new Fui.TreeGridItem { Header = "DataGrid", Values = V("Control", "A", "100%", "Done") });
        }));
        root.Items.Add(new Fui.TreeGridItem
        {
            Header = "Themes",
            Values = V("Folder", "UI", "90%", "Active")
        }.Also(t =>
        {
            t.Items.Add(new Fui.TreeGridItem { Header = "Light", Values = V("Theme", "C", "100%", "Done") });
            t.Items.Add(new Fui.TreeGridItem { Header = "Dark", Values = V("Theme", "C", "100%", "Done") });
        }));
        tree.Items.Add(root);

        Content = DemoUi.Build(
            tree,
            DemoUi.Hint("HC 无 TreeGrid；视觉对标 HC 卡片行（圆角/项间距）。"),
            () => """
                  <ui:TreeGrid>
                    <ui:TreeGridItem Header="Root" IsExpanded="True"/>
                  </ui:TreeGrid>
                  """,
            () => """
                  var tree = new TreeGrid();
                  """);
    }
}

[DemoPage("DataGrid", "列表", 20)]
public sealed class DataGridPage : DemoPageBase
{
    public DataGridPage()
    {
        var rows = Enumerable.Range(1, 24).Select(i => new DemoRow(
            $"控件{i:00}",
            i % 2 == 0 ? "列表" : "基础",
            i % 3 == 0 ? "Data" : "Input",
            i % 4 == 0 ? "Stable" : "Preview",
            (i * 13) % 100)).ToArray();

        var grid = new Fui.DataGrid
        {
            Width = 640,
            Height = 360,
            ItemsSource = rows,
            IsReadOnly = true,
            SelectionMode = DataGridSelectionMode.Extended,
            HeadersVisibility = DataGridHeadersVisibility.Column
        };
        var gridOpts = new DataGridDemoOptions(grid);
        gridOpts.ShowRowNumber = true;

        grid.Columns.Add(new DataGridTextColumn { Header = "控件", Binding = new Binding(nameof(DemoRow.Name)), Width = 110 });
        grid.Columns.Add(new DataGridTextColumn { Header = "分类", Binding = new Binding(nameof(DemoRow.Category)), Width = 90 });
        grid.Columns.Add(new DataGridTextColumn { Header = "分组", Binding = new Binding(nameof(DemoRow.Group)), Width = 100 });
        grid.Columns.Add(new DataGridTextColumn { Header = "阶段", Binding = new Binding(nameof(DemoRow.Stage)), Width = 90 });
        grid.Columns.Add(new DataGridTextColumn { Header = "进度", Binding = new Binding(nameof(DemoRow.Score)), Width = 70 });

        Content = DemoUi.Build(
            grid,
            gridOpts,
            [("ShowRowNumber", "表格"), ("ShowSelectAllButton", "选择"), ("IsReadOnly", "表格"), ("SelectionMode", "选择")],
            DemoUi.Hint("SelectionMode 非 Single 时行首自动显示选择复选框；可用 ShowSelectAllButton 关闭。"),
            () => $"""
                  <ui:DataGrid controls:DataGridAttach.ShowRowNumber="True"
                               controls:DataGridAttach.ShowSelectAllButton="True"
                               SelectionMode="Extended"/>
                  """,
            () => """
                  DataGridAttach.SetShowRowNumber(grid, true);
                  grid.SelectionMode = DataGridSelectionMode.Extended;
                  """);
    }

    private sealed record DemoRow(string Name, string Category, string Group, string Stage, int Score);
}

[DemoPage("ProgressBar", "反馈", 25)]
public sealed class ProgressBarPage : DemoPageBase
{
    public ProgressBarPage()
    {
        var bar = new Fui.ProgressBar
        {
            Width = 280,
            Height = 8,
            Minimum = 0,
            Maximum = 100,
            Value = 65,
            IsIndeterminate = false
        };
        Content = DemoUi.Build(
            bar,
            bar,
            [("IsIndeterminate", "状态"), ("Value", "数值"), ("Minimum", "数值"), ("Maximum", "数值")],
            DemoUi.Hint($"Value={bar.Value}（确定进度）", topMargin: 8),
            () => $"""
                  <ui:ProgressBar Value="{bar.Value}" Minimum="0" Maximum="100" Width="280"/>
                  """,
            () => """
                  var bar = new ProgressBar { Value = 65, IsIndeterminate = false };
                  """);
    }
}

[DemoPage("ToolBar", "基础", 65)]
public sealed class ToolBarPage : DemoPageBase
{
    public ToolBarPage()
    {
        var bar = new Fui.ToolBar
        {
            DisplayMode = Fui.ToolBarDisplayMode.Auto,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        bar.Items.Add(new Fui.ToolBarItem { Header = "主页", Icon = new Fui.SymbolIcon(Symbol.Home), Dock = Fui.ToolBarItemDock.Left });
        bar.Items.Add(new Fui.ToolBarItem { Header = "搜索", Icon = new Fui.SymbolIcon(Symbol.Search), Dock = Fui.ToolBarItemDock.Left });
        bar.Items.Add(new Fui.ToolBarItem { Header = "新建", Icon = new Fui.SymbolIcon(Symbol.Add), Dock = Fui.ToolBarItemDock.Left });
        bar.Items.Add(new Fui.ToolBarItem { Header = "保存", Icon = new Fui.SymbolIcon(Symbol.Save), Dock = Fui.ToolBarItemDock.Left });
        bar.Items.Add(new Fui.ToolBarItem { Header = "设置", Icon = new Fui.SymbolIcon(Symbol.Settings), Dock = Fui.ToolBarItemDock.Right });
        bar.Items.Add(new Fui.ToolBarItem { Header = "更多设置", Icon = new Fui.SymbolIcon(Symbol.More), Dock = Fui.ToolBarItemDock.Right });

        Content = DemoUi.Build(
            bar,
            bar,
            [("DisplayMode", "布局"), ("Width", "布局")],
            DemoUi.Hint("默认随父级宽度自适应。Auto：很宽时图标+文字；显示不全时隐藏文字只留图标；图标仍不全时加入「更多」。可用属性面板 Width 手动收窄验证溢出。"),
            () => """
                  <ui:ToolBar DisplayMode="Auto">
                    <ui:ToolBarItem Header="主页" Dock="Left" Icon="{ui:SymbolIcon Symbol=Home}"/>
                    <ui:ToolBarItem Header="设置" Dock="Right" Icon="{ui:SymbolIcon Symbol=Settings}"/>
                  </ui:ToolBar>
                  """,
            () => """
                  var bar = new ToolBar { DisplayMode = ToolBarDisplayMode.Auto };
                  bar.Items.Add(new ToolBarItem { Header = "主页", Dock = ToolBarItemDock.Left, Icon = new SymbolIcon(Symbol.Home) });
                  """);
    }
}

[DemoPage("DropDownButton", "基础", 70)]
public sealed class DropDownButtonPage : DemoPageBase
{
    public DropDownButtonPage()
    {
        var btn = new Fui.DropDownButton { Content = "操作" };
        var menu = new ContextMenu();
        menu.Items.Add(new Fui.MenuItem { Header = "复制", Icon = new Fui.SymbolIcon(Symbol.Copy) });
        menu.Items.Add(new Fui.MenuItem { Header = "粘贴", Icon = new Fui.SymbolIcon(Symbol.Copy) });
        btn.Flyout = menu;
        Content = DemoUi.Build(
            btn,
            btn,
            [("Content", "内容"), ("Appearance", "外观")],
            DemoUi.Hint("Flyout = ContextMenu"),
            () => """
                  <ui:DropDownButton Content="操作">
                    <ui:DropDownButton.Flyout>
                      <ContextMenu>...</ContextMenu>
                    </ui:DropDownButton.Flyout>
                  </ui:DropDownButton>
                  """,
            () => """
                  var btn = new DropDownButton { Content = "操作", Flyout = menu };
                  """);
    }
}

[DemoPage("SplitButton", "基础", 75)]
public sealed class SplitButtonPage : DemoPageBase
{
    public SplitButtonPage()
    {
        var log = DemoUi.Hint("点击主区触发主操作；点右侧展开菜单。", topMargin: 0);
        var btn = new Fui.SplitButton { Content = "保存" };
        var menu = new ContextMenu();
        menu.Items.Add(new Fui.MenuItem { Header = "另存为…", Icon = new Fui.SymbolIcon(Symbol.Save) });
        menu.Items.Add(new Fui.MenuItem { Header = "导出…", Icon = new Fui.SymbolIcon(Symbol.Share) });
        btn.Flyout = menu;
        btn.Click += (_, _) => log.Text = "主按钮：保存";
        Content = DemoUi.Build(
            btn,
            btn,
            [("Content", "内容"), ("Appearance", "外观"), ("IsEnabled", "常用")],
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("主按钮点击 + 右侧下拉（需设置 Flyout）"),
                    log
                }
            },
            () => """
                  <ui:SplitButton Content="保存">
                    <ui:SplitButton.Flyout>
                      <ContextMenu>
                        <ui:MenuItem Header="另存为…"/>
                        <ui:MenuItem Header="导出…"/>
                      </ContextMenu>
                    </ui:SplitButton.Flyout>
                  </ui:SplitButton>
                  """,
            () => """
                  var btn = new SplitButton { Content = "保存" };
                  btn.Flyout = new ContextMenu
                  {
                      Items =
                      {
                          new MenuItem { Header = "另存为…" },
                          new MenuItem { Header = "导出…" }
                      }
                  };
                  """);
    }
}

[DemoPage("Anchor", "基础", 80)]
public sealed class AnchorPage : DemoPageBase
{
    public AnchorPage()
    {
        var a = new Fui.Anchor { Content = "打开文档", NavigateUri = new Uri("https://example.com") };
        Content = DemoUi.Build(
            a,
            a,
            [("Content", "内容"), ("NavigateUri", "导航")],
            DemoUi.Hint("NavigateUri 超链接"),
            () => """
                  <ui:Anchor Content="打开文档" NavigateUri="https://example.com"/>
                  """,
            () => """
                  var a = new Anchor { Content = "打开文档", NavigateUri = new Uri("https://example.com") };
                  """);
    }
}

[DemoPage("AutoSuggestBox", "基础", 85)]
public sealed class AutoSuggestBoxPage : DemoPageBase
{
    public AutoSuggestBoxPage()
    {
        var box = new Fui.AutoSuggestBox
        {
            Width = 280,
            PlaceholderText = "搜索控件…",
            Icon = new Fui.SymbolIcon(Symbol.Search),
            IconPlacement = Fui.IconPlacement.Right,
            ItemsSource = new[] { "Button", "ProgressBar", "NavigationView", "DataGrid", "TreeView" },
            IsValidationEnabled = false,
            ValidationKind = InputValidationKind.None
        };
        var log = DemoUi.Hint("", topMargin: 8);
        box.SuggestionChosen += (_, e) => log.Text = $"Chosen: {e.SelectedItem}";
        box.QuerySubmitted += (_, e) => log.Text = $"Query: {e.QueryText}";
        var suggestFooter = new StackPanel
        {
            Children =
            {
                DemoUi.Hint("输入过滤建议；放大镜可通过 IconPlacement 放左/右。"),
                DemoUi.ValidationFooter(box),
                log
            }
        };
        Content = DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ("IconPlacement", "外观"),
                ..DemoUi.ValidationDefs
            ],
            suggestFooter,
            () => $$"""
                  <ui:AutoSuggestBox PlaceholderText="{{box.PlaceholderText}}"
                                     Icon="{ui:SymbolIcon Search}"
                                     IconPlacement="{{box.IconPlacement}}"
                                     ItemsSource="{Binding}"
                                     {{DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}} />
                  """,
            () => $$"""
                  var box = new AutoSuggestBox
                  {
                      PlaceholderText = "{{box.PlaceholderText}}",
                      Icon = new SymbolIcon(Symbol.Search),
                      IconPlacement = IconPlacement.{{box.IconPlacement}},
                      ItemsSource = items,
                      {{DemoUi.ValidationCs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)}}
                  };
                  var group = new InputValidationGroup();
                  group.Add(box);
                  if (!group.ValidateAll()) return;
                  """);
    }
}

[DemoPage("CalendarDatePicker", "基础", 90)]
public sealed class CalendarDatePickerPage : DemoPageBase
{
    public CalendarDatePickerPage()
    {
        var picker = new Fui.CalendarDatePicker
        {
            Width = 220,
            SelectedDate = DateTime.Today,
            PlaceholderText = "选择日期",
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Date,
            ValidationFormat = "yyyy-MM-dd",
            ValidationMessageTemplate = "日期格式不正确，期望 {format}"
        };
        Content = DemoUi.Build(
            picker,
            picker,
            [
                ("PlaceholderText", "常用"),
                ("SelectedDate", "日期"),
                ("Format", "日期"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(picker, showFormatEditor: true),
            () => $"""
                  <ui:CalendarDatePicker SelectedDate="{picker.SelectedDate:yyyy-MM-dd}"
                                         PlaceholderText="{picker.PlaceholderText}"
                                         Format="{picker.Format}"
                                         {DemoUi.ValidationAttrs(picker.IsValidationEnabled, picker.ValidationKind, picker.ValidationFormat, picker.ValidationPattern, picker.ValidationMessageTemplate, picker.AllowEmpty)} />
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
}

[DemoPage("TimePicker", "基础", 95)]
public sealed class TimePickerPage : DemoPageBase
{
    public TimePickerPage()
    {
        var picker = new Fui.TimePicker
        {
            Width = 180,
            SelectedTime = DateTime.Now.TimeOfDay,
            ClockIdentifier = Fui.TimePicker.Clock24Hour,
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.Time,
            ValidationFormat = "HH:mm",
            ValidationMessageTemplate = "时间格式不正确，期望 {format}"
        };
        Content = DemoUi.Build(
            picker,
            picker,
            [
                ("ClockIdentifier", "时间"),
                ("SelectedTime", "时间"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(picker, showFormatEditor: true),
            () => $"""
                  <ui:TimePicker ClockIdentifier="{picker.ClockIdentifier}"
                                 {DemoUi.ValidationAttrs(picker.IsValidationEnabled, picker.ValidationKind, picker.ValidationFormat, picker.ValidationPattern, picker.ValidationMessageTemplate, picker.AllowEmpty)} />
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
}

[DemoPage("ColorPicker", "基础", 96)]
public sealed class ColorPickerPage : DemoPageBase
{
    public ColorPickerPage()
    {
        var picker = new Fui.ColorPicker
        {
            Width = 220,
            SelectedColor = (Color)ColorConverter.ConvertFromString("#2563EB")!
        };
        Content = DemoUi.Build(
            picker,
            picker,
            [
                ("SelectedColor", "颜色"),
                ("IsAlphaEnabled", "颜色"),
                ("PlaceholderText", "颜色")
            ],
            DemoUi.Hint("色块 + 十六进制；下拉可调 HSV / 透明度 / 主题与常用预设。"),
            () => $"""
                  <ui:ColorPicker SelectedColor="{picker.DisplayText}"
                                  IsAlphaEnabled="{picker.IsAlphaEnabled}" />
                  """,
            () => $$"""
                  var picker = new ColorPicker
                  {
                      SelectedColor = (Color)ColorConverter.ConvertFromString("{{picker.DisplayText}}")!,
                      IsAlphaEnabled = {{(picker.IsAlphaEnabled ? "true" : "false")}}
                  };
                  """);
    }
}

[DemoPage("RichTextBox", "基础", 100)]
public sealed class RichTextBoxPage : DemoPageBase
{
    public RichTextBoxPage()
    {
        var box = new Fui.RichTextBox
        {
            Width = 320,
            Height = 120,
            PlaceholderText = "输入富文本…",
            IsValidationEnabled = true,
            ValidationKind = InputValidationKind.None
        };
        Content = DemoUi.Build(
            box,
            box,
            [
                ("PlaceholderText", "常用"),
                ..DemoUi.ValidationDefs
            ],
            DemoUi.ValidationFooter(box),
            () => $"""
                  <ui:RichTextBox PlaceholderText="{box.PlaceholderText}"
                                  {DemoUi.ValidationAttrs(box.IsValidationEnabled, box.ValidationKind, box.ValidationFormat, box.ValidationPattern, box.ValidationMessageTemplate, box.AllowEmpty)} />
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
}

[DemoPage("InfoBadge", "反馈", 55)]
public sealed class InfoBadgePage : DemoPageBase
{
    public InfoBadgePage()
    {
        var badge = new Fui.InfoBadge { Value = "3", Severity = Fui.InfoBadgeSeverity.Critical };
        Content = DemoUi.Build(
            badge,
            badge,
            [("Severity", "外观"), ("Value", "内容")],
            DemoUi.Hint("Severity + Value"),
            () => """
                  <ui:InfoBadge Value="3" Severity="Critical"/>
                  """,
            () => """
                  var badge = new InfoBadge { Value = "3", Severity = InfoBadgeSeverity.Critical };
                  """);
    }
}

[DemoPage("CardColor", "表面", 50)]
public sealed class CardColorPage : DemoPageBase
{
    public CardColorPage()
    {
        var card = new Fui.CardColor
        {
            Width = 180,
            Color = System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB),
            Title = "Accent",
            Subtitle = "#2563EB"
        };
        Content = DemoUi.Build(
            card,
            card,
            [("Title", "内容"), ("Subtitle", "内容"), ("Color", "外观")],
            DemoUi.Hint("Color / Title / Subtitle"),
            () => """
                  <ui:CardColor Title="Accent" Subtitle="#2563EB"/>
                  """,
            () => """
                  var card = new CardColor { Title = "Accent", Color = Colors.DodgerBlue };
                  """);
    }
}

[DemoPage("TreeView", "列表", 55)]
public sealed class TreeViewPage : DemoPageBase
{
    public TreeViewPage()
    {
        var tree = new Fui.TreeView { Width = 280, Height = 280 };
        var root = new Fui.TreeViewItem { Header = "控件", Icon = new Fui.SymbolIcon(Symbol.Home), IsExpanded = true };
        root.Items.Add(new Fui.TreeViewItem { Header = "Button", Icon = new Fui.SymbolIcon(Symbol.Home) });
        root.Items.Add(new Fui.TreeViewItem { Header = "ProgressBar", Icon = new Fui.SymbolIcon(Symbol.Settings) });
        var child = new Fui.TreeViewItem { Header = "列表", IsExpanded = true };
        child.Items.Add(new Fui.TreeViewItem { Header = "ListView" });
        child.Items.Add(new Fui.TreeViewItem { Header = "DataGrid" });
        root.Items.Add(child);
        tree.Items.Add(root);

        var small = new Fui.TreeView { Width = 280, Height = 160, Margin = new Thickness(0, 16, 0, 0) };
        small.SetResourceReference(FrameworkElement.StyleProperty, "FlyTreeView.Small");
        var sRoot = new Fui.TreeViewItem { Header = "Small", IsExpanded = true };
        sRoot.Items.Add(new Fui.TreeViewItem { Header = "Item A" });
        sRoot.Items.Add(new Fui.TreeViewItem { Header = "Item B" });
        small.Items.Add(sRoot);

        Content = DemoUi.Build(
            new StackPanel { Children = { tree, small } },
            DemoUi.Hint("严格 HandyControl TreeView：层级缩进、展开箭头、Accent 选中；下方 Small。Icon 为本地扩展。"),
            () => """
                  <ui:TreeView>
                    <ui:TreeViewItem Header="控件" IsExpanded="True"/>
                  </ui:TreeView>
                  """,
            () => """
                  var tree = new TreeView();
                  """);
    }
}

[DemoPage("Arc", "其它", 10)]
public sealed class ArcPage : DemoPageBase
{
    public ArcPage()
    {
        var arc = new Fui.Arc
        {
            Width = 64,
            Height = 64,
            Stroke = System.Windows.Media.Brushes.DodgerBlue,
            StrokeThickness = 4,
            StartAngle = 0,
            EndAngle = 270,
            Fill = System.Windows.Media.Brushes.Transparent
        };
        Content = DemoUi.Build(
            arc,
            arc,
            [("StartAngle", "几何"), ("EndAngle", "几何"), ("StrokeThickness", "几何")],
            DemoUi.Hint("StartAngle / EndAngle"),
            () => """
                  <ui:Arc Width="64" Height="64" StartAngle="0" EndAngle="270" StrokeThickness="4"/>
                  """,
            () => """
                  var arc = new Arc { StartAngle = 0, EndAngle = 270 };
                  """);
    }
}

[DemoPage("FontIcon", "其它", 20)]
public sealed class FontIconPage : DemoPageBase
{
    public FontIconPage()
    {
        var icon = new Fui.FontIcon { Glyph = "\uE80F", FontSize = 28 };
        Content = DemoUi.Build(
            icon,
            icon,
            [("Glyph", "图标"), ("FontSize", "图标")],
            DemoUi.Hint("Segoe Fluent Icons Glyph"),
            () => """
                  <ui:FontIcon Glyph="&#xE80F;" FontSize="28"/>
                  """,
            () => """
                  var icon = new FontIcon { Glyph = "\\uE80F" };
                  """);
    }
}

[DemoPage("VirtualizingWrapPanel", "列表", 70)]
public sealed class VirtualizingWrapPanelPage : DemoPageBase
{
    public VirtualizingWrapPanelPage()
    {
        // 可见色块标签，方便看出换行 + 虚拟化滚动
        var palette = new[]
        {
            ("#3B82F6", "Blue"), ("#10B981", "Green"), ("#F59E0B", "Amber"),
            ("#EF4444", "Red"), ("#8B5CF6", "Violet"), ("#06B6D4", "Cyan"),
            ("#EC4899", "Pink"), ("#84CC16", "Lime")
        };
        var items = Enumerable.Range(1, 80)
            .Select(i =>
            {
                var (hex, name) = palette[(i - 1) % palette.Length];
                return new WrapDemoItem($"#{i:00}", name, hex);
            })
            .ToArray();

        // ListBox 自带 ScrollViewer，才能把 IScrollInfo 交给 VirtualizingWrapPanel
        var list = new Fui.ListBox
        {
            Width = 360,
            Height = 260,
            BorderThickness = new Thickness(0),
            Background = System.Windows.Media.Brushes.Transparent,
            ItemsSource = items
        };
        list.SetResourceReference(FrameworkElement.StyleProperty, "FlyListBox.Custom");
        list.ItemContainerStyle = CreateWrapContainerStyle();
        list.ItemTemplate = CreateWrapItemTemplate();
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);
        ScrollViewer.SetCanContentScroll(list, true);
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);

        var factory = new FrameworkElementFactory(typeof(Fui.VirtualizingWrapPanel));
        factory.SetValue(Fui.VirtualizingWrapPanel.ItemWidthProperty, 84d);
        factory.SetValue(Fui.VirtualizingWrapPanel.ItemHeightProperty, 56d);
        list.ItemsPanel = new ItemsPanelTemplate(factory);

        Content = DemoUi.Build(
            list,
            new StackPanel
            {
                Children =
                {
                    DemoUi.Hint("作 ListBox/ItemsControl 的 ItemsPanel：固定单元换行，滚动只生成可视项。"),
                    DemoUi.Hint("演示 80 个色块；滚轮可验证虚拟化。", topMargin: 8)
                }
            },
            () => """
                  <ui:ListBox Style="{StaticResource FlyListBox.Custom}"
                              ItemsSource="{Binding}" ScrollViewer.CanContentScroll="True">
                    <ui:ListBox.ItemsPanel>
                      <ItemsPanelTemplate>
                        <ui:VirtualizingWrapPanel ItemWidth="84" ItemHeight="56"/>
                      </ItemsPanelTemplate>
                    </ui:ListBox.ItemsPanel>
                  </ui:ListBox>
                  """,
            () => """
                  var list = new ListBox { ItemsSource = items };
                  list.SetResourceReference(FrameworkElement.StyleProperty, "FlyListBox.Custom");
                  list.ItemsPanel = new ItemsPanelTemplate(
                      new FrameworkElementFactory(typeof(VirtualizingWrapPanel)));
                  """);
    }

    private sealed record WrapDemoItem(string Id, string Label, string ColorHex);

    private static Style CreateWrapContainerStyle()
    {
        var style = new Style(typeof(Fui.ListBoxItem));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.MarginProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, System.Windows.Media.Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Fui.ListBoxItem))
        {
            VisualTree = CreateContainerFactory()
        }));
        return style;
    }

    private static FrameworkElementFactory CreateContainerFactory()
    {
        var root = new FrameworkElementFactory(typeof(ContentPresenter));
        root.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        root.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        return root;
    }

    private static DataTemplate CreateWrapItemTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.MarginProperty, new Thickness(4));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.PaddingProperty, new Thickness(8, 6, 8, 6));
        border.SetBinding(Border.BackgroundProperty, new Binding(nameof(WrapDemoItem.ColorHex))
        {
            Converter = HexToBrushConverter.Instance
        });

        var stack = new FrameworkElementFactory(typeof(StackPanel));
        stack.SetValue(StackPanel.VerticalAlignmentProperty, VerticalAlignment.Center);

        var id = new FrameworkElementFactory(typeof(Fui.TextBlock));
        id.SetBinding(Fui.TextBlock.TextProperty, new Binding(nameof(WrapDemoItem.Id)));
        id.SetValue(Fui.TextBlock.FontTypographyProperty, FontTypography.BodyStrong);
        id.SetValue(System.Windows.Controls.TextBlock.ForegroundProperty,
            System.Windows.Media.Brushes.White);

        var label = new FrameworkElementFactory(typeof(Fui.TextBlock));
        label.SetBinding(Fui.TextBlock.TextProperty, new Binding(nameof(WrapDemoItem.Label)));
        label.SetValue(Fui.TextBlock.FontTypographyProperty, FontTypography.Caption);
        label.SetValue(System.Windows.Controls.TextBlock.ForegroundProperty,
            new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)));

        stack.AppendChild(id);
        stack.AppendChild(label);
        border.AppendChild(stack);
        return new DataTemplate { VisualTree = border };
    }

    private sealed class HexToBrushConverter : IValueConverter
    {
        public static readonly HexToBrushConverter Instance = new();

        public object? Convert(object? value, Type t, object? p, CultureInfo c)
        {
            if (value is not string hex || hex.Length < 7)
                return System.Windows.Media.Brushes.SteelBlue;
            try
            {
                var r = System.Convert.ToByte(hex.Substring(1, 2), 16);
                var g = System.Convert.ToByte(hex.Substring(3, 2), 16);
                var b = System.Convert.ToByte(hex.Substring(5, 2), 16);
                return new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(r, g, b));
            }
            catch
            {
                return System.Windows.Media.Brushes.SteelBlue;
            }
        }

        public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
            Binding.DoNothing;
    }
}

[DemoPage("ClientAreaBorder", "Shell", 30)]
public sealed class ClientAreaBorderPage : DemoPageBase
{
    public ClientAreaBorderPage()
    {
        var border = new Fui.ClientAreaBorder
        {
            MaxWidth = 460,
            Padding = new Thickness(16),
            Child = DemoUi.Body("ClientAreaBorder 在最大化时自动补齐 WindowChrome 非客户区边距，常用于 FluentWindow 模板。")
        };
        Content = DemoUi.Build(
            border,
            border,
            [("MaximizedPadding", "边距"), ("Padding", "边距")],
            DemoUi.Hint("嵌在窗口模板 ContentPresenter 外包一层即可。"),
            () => """
                  <ui:ClientAreaBorder>
                    <ContentPresenter/>
                  </ui:ClientAreaBorder>
                  """,
            () => """
                  // 窗口最大化时 Padding 自动变为非客户区厚度
                  """);
    }
}

[DemoPage("NotifyIcon", "其它", 40)]
public sealed class NotifyIconPage : DemoPageBase
{
    public NotifyIconPage()
    {
        var tray = new Fui.NotifyIcon { TooltipText = "FlyScreen", ShowInTray = false };
        Content = DemoUi.Build(
            DemoUi.Body("NotifyIcon 使用 ShowInTray 控制托盘可见；支持 TooltipText / Menu / Click。"),
            tray,
            [("TooltipText", "托盘"), ("ShowInTray", "托盘")],
            DemoUi.Hint("演示页不默认常驻托盘，避免干扰。"),
            () => """
                  <ui:NotifyIcon TooltipText="FlyScreen" ShowInTray="True"/>
                  """,
            () => """
                  var tray = new NotifyIcon { TooltipText = "FlyScreen", ShowInTray = true };
                  """);
    }
}

[DemoPage("ImageIcon", "其它", 30)]
public sealed class ImageIconPage : DemoPageBase
{
    public ImageIconPage()
    {
        var image = new Fui.ImageIcon { Width = 32, Height = 32 };
        Content = DemoUi.Build(
            new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children =
                {
                    image,
                    new Fui.SymbolIcon(Symbol.Home) { FontSize = 32, Margin = new Thickness(16, 0, 0, 0) },
                    new Fui.FontIcon { Glyph = "\uE80F", FontSize = 28, Margin = new Thickness(16, 0, 0, 0) }
                }
            },
            image,
            [("Width", "图标"), ("Height", "图标")],
            DemoUi.Hint("ImageIcon 使用 Source；此处并列展示 Symbol/Font。"),
            () => """
                  <ui:ImageIcon Source="pack://..." FontSize="24"/>
                  """,
            () => """
                  var icon = new ImageIcon { Source = bmp };
                  """);
    }
}

[DemoPage("LoadingOverlay", "反馈", 35)]
public sealed class LoadingOverlayPage : DemoPageBase
{
    private readonly LoadingOverlayDemoOptions _options = new();

    public LoadingOverlayPage()
    {
        // 对标 HC LoadingDemo：四种加载条
        var line = new Fui.LoadingLine { Width = 360, HorizontalAlignment = HorizontalAlignment.Center };
        var lineLarge = new Fui.LoadingLine
        {
            Width = 360,
            DotDiameter = 10,
            Margin = new Thickness(0, 30, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x8B, 0x5C, 0xF6))
        };
        var circle = new Fui.LoadingCircle { HorizontalAlignment = HorizontalAlignment.Center };
        var circleLight = new Fui.LoadingCircle();
        circleLight.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "TextOnAccentBrush");
        var circleLightHost = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10),
            Margin = new Thickness(32, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = circleLight
        };
        circleLightHost.SetResourceReference(Border.BackgroundProperty, "AccentBrush");

        var indicators = new StackPanel
        {
            Width = 400,
            Margin = new Thickness(0, 0, 0, 24),
            Children =
            {
                line,
                lineLarge,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 24, 0, 0),
                    Children = { circle, circleLightHost }
                }
            }
        };

        var overlay = new Fui.LoadingOverlay
        {
            Kind = _options.Kind,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        _options.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LoadingOverlayDemoOptions.Kind))
                overlay.Kind = _options.Kind;
            if (e.PropertyName == nameof(LoadingOverlayDemoOptions.ShowScrim))
                overlay.ShowScrim = _options.ShowScrim;
        };

        var host = new Grid
        {
            Width = 360,
            Height = 180,
            Background = System.Windows.Media.Brushes.DimGray,
            Children =
            {
                new Fui.TextBlock
                {
                    Text = "内容区域",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = System.Windows.Media.Brushes.White
                },
                overlay
            }
        };
        var toggle = new Fui.Button { Content = "显示 / 隐藏", Appearance = ControlAppearance.Primary };
        toggle.Click += (_, _) =>
        {
            if (overlay.IsActive)
                overlay.Hide();
            else
                overlay.Show("加载中…");
        };

        var preview = new StackPanel
        {
            Children =
            {
                new Fui.TextBlock
                {
                    Text = "HandyControl 加载条（LoadingLine / LoadingCircle）",
                    Margin = new Thickness(0, 0, 0, 12),
                    Opacity = 0.85
                },
                indicators,
                new Fui.TextBlock
                {
                    Text = "LoadingOverlay 遮罩（Kind 可选上述样式）",
                    Margin = new Thickness(0, 0, 0, 8),
                    Opacity = 0.85
                },
                host,
                toggle.Also(b => b.Margin = new Thickness(0, 12, 0, 0))
            }
        };

        Content = DemoUi.Build(
            preview,
            DemoUi.Props(_options,
                (nameof(LoadingOverlayDemoOptions.Kind), "外观"),
                (nameof(LoadingOverlayDemoOptions.ShowScrim), "外观")),
            () => $$"""
                  <ui:LoadingLine/>
                  <ui:LoadingLine DotDiameter="10" Foreground="BlueViolet"/>
                  <ui:LoadingCircle/>
                  <Border Background="{DynamicResource AccentBrush}" CornerRadius="10" Padding="10">
                    <ui:LoadingCircle Foreground="White"/>
                  </Border>
                  <ui:LoadingOverlay Kind="{{_options.Kind}}" ShowScrim="{{_options.ShowScrim}}"/>
                  """,
            () => $$"""
                  var overlay = new LoadingOverlay { Kind = LoadingIndicatorKind.{{_options.Kind}} };
                  overlay.Show("加载中…");
                  overlay.Hide();
                  """);
    }

    private sealed class LoadingOverlayDemoOptions : System.ComponentModel.INotifyPropertyChanged
    {
        private FlyScreen.Ui.Loading.LoadingIndicatorKind _kind = FlyScreen.Ui.Loading.LoadingIndicatorKind.Circle;
        private bool _showScrim = true;

        public FlyScreen.Ui.Loading.LoadingIndicatorKind Kind
        {
            get => _kind;
            set { _kind = value; PropertyChanged?.Invoke(this, new(nameof(Kind))); }
        }

        public bool ShowScrim
        {
            get => _showScrim;
            set { _showScrim = value; PropertyChanged?.Invoke(this, new(nameof(ShowScrim))); }
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    }
}

[DemoPage("ButtonEdit", "基础", 85)]
public sealed class ButtonEditPage : DemoPageBase
{
    public ButtonEditPage()
    {
        var log = DemoUi.Hint("事件：—", 8);
        var countHint = DemoUi.Hint("当前按钮：2", 4);
        var edit = new Fui.ButtonEdit
        {
            Width = 360,
            NullText = "搜索或选择路径…",
            NullValueButtonPlacement = Fui.ButtonEditNullValuePlacement.EditBox,
            AllowDefaultButton = false,
            IsValidationEnabled = false,
            ValidationKind = InputValidationKind.None
        };

        void WireItem(Fui.ButtonEditItem item)
        {
            item.Click += (_, _) =>
            {
                var label = item.GlyphKind != Fui.ButtonEditGlyphKind.None
                    ? item.GlyphKind.ToString()
                    : item.Content?.ToString() ?? "?";
                log.Text = $"事件：{label}.Click  Mode={item.Mode}  {(item.IsLeft ? "左" : "右")}";
            };
        }

        void RefreshCount()
        {
            var left = edit.Buttons.Count(b => b.IsLeft);
            var right = edit.Buttons.Count - left;
            countHint.Text = $"当前按钮：{edit.Buttons.Count}（左 {left} / 右 {right}）";
        }

        var search = new Fui.ButtonEditItem
        {
            GlyphKind = Fui.ButtonEditGlyphKind.Search,
            IsLeft = true,
            Tip = "搜索",
            Mode = Fui.ButtonEditMode.None
        };
        WireItem(search);
        var browse = new Fui.ButtonEditItem
        {
            Content = "浏览",
            Mode = Fui.ButtonEditMode.OpenFile,
            Tip = "选择文件"
        };
        WireItem(browse);
        edit.AddButton(search);
        edit.AddButton(browse);
        edit.DefaultButtonClick += (_, _) => log.Text = "事件：DefaultButtonClick";
        edit.ButtonClick += (_, item) =>
        {
            if (string.IsNullOrEmpty(log.Text) || log.Text == "事件：—")
                log.Text = $"事件：ButtonClick ({item.Content ?? item.GlyphKind})";
        };
        RefreshCount();

        var isLeft = false;
        var glyph = Fui.ButtonEditGlyphKind.Plus;
        var mode = Fui.ButtonEditMode.None;
        var contentBox = new Fui.TextBox
        {
            Width = 220,
            Text = "自定义",
            Margin = new Thickness(0, 0, 0, 8)
        };
        var sideCombo = new Fui.ComboBox
        {
            Width = 220,
            Margin = new Thickness(0, 0, 0, 8),
            ItemsSource = new[] { "右侧", "左侧" },
            SelectedIndex = 0
        };
        sideCombo.SelectionChanged += (_, _) => isLeft = sideCombo.SelectedIndex == 1;

        var addBtn = new Fui.Button
        {
            Content = "添加按钮",
            Appearance = ControlAppearance.Primary,
            Margin = new Thickness(0, 4, 0, 0)
        };
        var removeBtn = new Fui.Button
        {
            Content = "删除末钮",
            Appearance = ControlAppearance.Secondary,
            Margin = new Thickness(0, 4, 0, 0)
        };
        var clearAllBtn = new Fui.Button
        {
            Content = "清空全部",
            Appearance = ControlAppearance.Secondary,
            Margin = new Thickness(0, 4, 0, 0)
        };

        DemoLayout? layout = null;
        string ValXaml() => DemoUi.ValidationAttrs(
            edit.IsValidationEnabled, edit.ValidationKind, edit.ValidationFormat,
            edit.ValidationPattern, edit.ValidationMessageTemplate, edit.AllowEmpty);

        string BuildXaml()
        {
            var lines = new System.Text.StringBuilder();
            lines.AppendLine(
                $"""<ui:ButtonEdit NullText="{edit.NullText}" IsTextEditable="{edit.IsTextEditable}" AllowDefaultButton="{edit.AllowDefaultButton}" {ValXaml()}>""");
            foreach (var b in edit.Buttons)
            {
                var attrs = new List<string>();
                if (b.GlyphKind != Fui.ButtonEditGlyphKind.None)
                    attrs.Add($"GlyphKind=\"{b.GlyphKind}\"");
                if (b.Content is not null && b.GlyphKind == Fui.ButtonEditGlyphKind.None)
                    attrs.Add($"Content=\"{b.Content}\"");
                else if (b.Content is string s && !string.IsNullOrWhiteSpace(s) && b.GlyphKind != Fui.ButtonEditGlyphKind.None)
                    attrs.Add($"Content=\"{s}\"");
                if (b.IsLeft) attrs.Add("IsLeft=\"True\"");
                if (b.Mode != Fui.ButtonEditMode.None) attrs.Add($"Mode=\"{b.Mode}\"");
                attrs.Add("Click=\"OnItemClick\"");
                lines.AppendLine($"  <ui:ButtonEditItem {string.Join(' ', attrs)}/>");
            }
            lines.Append("</ui:ButtonEdit>");
            return lines.ToString();
        }

        string BuildCsharp()
        {
            var lines = new System.Text.StringBuilder();
            lines.AppendLine("var edit = new ButtonEdit");
            lines.AppendLine("{");
            lines.AppendLine($"    NullText = \"{edit.NullText}\",");
            lines.AppendLine($"    IsTextEditable = {edit.IsTextEditable.ToString().ToLowerInvariant()},");
            lines.AppendLine($"    AllowDefaultButton = {edit.AllowDefaultButton.ToString().ToLowerInvariant()},");
            lines.AppendLine($"    {DemoUi.ValidationCs(edit.IsValidationEnabled, edit.ValidationKind, edit.ValidationFormat, edit.ValidationPattern, edit.ValidationMessageTemplate, edit.AllowEmpty, indent: 4)}");
            lines.AppendLine("};");
            foreach (var b in edit.Buttons)
            {
                var parts = new List<string>();
                if (b.GlyphKind != Fui.ButtonEditGlyphKind.None)
                    parts.Add($"GlyphKind = ButtonEditGlyphKind.{b.GlyphKind}");
                if (b.Content is not null)
                    parts.Add($"Content = \"{b.Content}\"");
                if (b.IsLeft) parts.Add("IsLeft = true");
                if (b.Mode != Fui.ButtonEditMode.None)
                    parts.Add($"Mode = ButtonEditMode.{b.Mode}");
                lines.AppendLine($"edit.AddButton(new ButtonEditItem {{ {string.Join(", ", parts)} }});");
            }
            lines.AppendLine("item.Click += OnItemClick; // Mode=None/Custom 时自定义");
            lines.Append("var group = new InputValidationGroup();");
            lines.AppendLine();
            lines.Append("group.Add(edit);");
            lines.AppendLine();
            lines.Append("if (!group.ValidateAll()) return;");
            return lines.ToString();
        }

        void RefreshSample()
        {
            if (layout is null) return;
            layout.SampleXaml = BuildXaml();
            layout.SampleCsharp = BuildCsharp();
        }

        addBtn.Click += (_, _) =>
        {
            var caption = contentBox.Text?.Trim() ?? "";
            var item = new Fui.ButtonEditItem
            {
                GlyphKind = glyph,
                IsLeft = isLeft,
                Mode = mode,
                Content = glyph == Fui.ButtonEditGlyphKind.None
                    ? (string.IsNullOrEmpty(caption) ? "钮" : caption)
                    : (string.IsNullOrEmpty(caption) ? null : caption),
                Tip = mode == Fui.ButtonEditMode.None ? "自定义" : mode.ToString()
            };
            WireItem(item);
            edit.AddButton(item);
            RefreshCount();
            RefreshSample();
            log.Text = $"已添加 #{edit.Buttons.Count}：{(isLeft ? "左" : "右")} {glyph}/{mode}";
        };
        removeBtn.Click += (_, _) =>
        {
            if (edit.Buttons.Count == 0) return;
            edit.RemoveButton(edit.Buttons[^1]);
            RefreshCount();
            RefreshSample();
            log.Text = "已 RemoveButton（末钮）";
        };
        clearAllBtn.Click += (_, _) =>
        {
            while (edit.Buttons.Count > 0)
                edit.RemoveButton(edit.Buttons[^1]);
            RefreshCount();
            RefreshSample();
            log.Text = "已清空全部按钮";
        };

        var editFooter = new StackPanel();
        editFooter.Children.Add(DemoUi.Hint("任意个数按钮：左右、GlyphKind/文本、Mode 预制或 Click 自定义。"));
        editFooter.Children.Add(DemoUi.Label("位置", 8));
        editFooter.Children.Add(sideCombo);
        editFooter.Children.Add(DemoUi.Label("GlyphKind（图标）"));
        editFooter.Children.Add(DemoUi.EnumCombo(glyph, v => glyph = v));
        editFooter.Children.Add(DemoUi.Label("Content 文本（GlyphKind=None 显示文字）"));
        editFooter.Children.Add(contentBox);
        editFooter.Children.Add(DemoUi.Label("Mode（预制动作；None/Custom 走 Click）"));
        editFooter.Children.Add(DemoUi.EnumCombo(mode, v => mode = v));
        editFooter.Children.Add(DemoUi.ValidationFooter(edit));
        editFooter.Children.Add(addBtn);
        editFooter.Children.Add(removeBtn);
        editFooter.Children.Add(clearAllBtn);
        editFooter.Children.Add(countHint);
        editFooter.Children.Add(log);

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
            editFooter,
            BuildXaml,
            BuildCsharp);
        Content = layout;
    }
}

[DemoPage("SegmentedControl", "基础", 90)]
public sealed class SegmentedControlPage : DemoPageBase
{
    public SegmentedControlPage()
    {
        var seg = new Fui.SegmentedControl
        {
            SelectedIndex = 1,
            Items =
            {
                new Fui.SegmentedControlItem { Content = "1×4" },
                new Fui.SegmentedControlItem { Content = "2×2" },
                new Fui.SegmentedControlItem { Content = "列表" }
            }
        };
        Content = DemoUi.Build(
            seg,
            seg,
            [("SelectedIndex", "选择")],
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
}

[DemoPage("ButtonGroup", "基础", 92)]
public sealed class ButtonGroupPage : DemoPageBase
{
    public ButtonGroupPage()
    {
        static Fui.Button TextBtn(string text) => new()
        {
            Content = text,
            Appearance = ControlAppearance.Secondary,
            Height = 32,
            Padding = new Thickness(12, 0, 12, 0)
        };

        static Fui.Button IconTextBtn(string text, Symbol symbol) => new()
        {
            Content = text,
            Icon = new Fui.SymbolIcon(symbol) { FontSize = 14 },
            Appearance = ControlAppearance.Secondary,
            Height = 32,
            Padding = new Thickness(12, 0, 12, 0)
        };

        static Fui.Button IconBtn(Symbol symbol) => new()
        {
            ShowContent = false,
            Icon = new Fui.SymbolIcon(symbol) { FontSize = 14 },
            Appearance = ControlAppearance.Secondary,
            MinWidth = 36,
            Height = 32,
            Padding = new Thickness(8, 0, 8, 0)
        };

        var interactive = new Fui.ButtonGroup
        {
            Spacing = 0,
            Layout = Fui.ButtonGroupLayout.Stack,
            Orientation = Orientation.Horizontal,
            ItemCornerRadius = 8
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

        var withSep = new Fui.ButtonGroup { Spacing = 0, Layout = Fui.ButtonGroupLayout.Stack };
        withSep.Items.Add(TextBtn("编辑"));
        withSep.Items.Add(TextBtn("复制"));
        withSep.Items.Add(new Fui.ButtonGroupSeparator()); // 默认两侧间距 4
        withSep.Items.Add(TextBtn("删除"));

        var beginGroup = new Fui.ButtonGroup { Spacing = 0, Layout = Fui.ButtonGroupLayout.Stack };
        beginGroup.Items.Add(TextBtn("加粗"));
        beginGroup.Items.Add(TextBtn("斜体"));
        var underline = TextBtn("下划线");
        Fui.ButtonGroup.SetBeginGroup(underline, true); // 等同于前置 Separator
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
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                DemoUi.Label("交互组（改右侧 Spacing / Orientation）"),
                interactive,
                DemoUi.Label("Spacing = 8（全圆角）", 16),
                spaced,
                DemoUi.Label("显式 Separator（两侧默认间距 4）", 16),
                withSep,
                DemoUi.Label("BeginGroup=true（等同前置 Separator）", 16),
                beginGroup,
                DemoUi.Label("纵向 Spacing = 0", 16),
                vertical
            }
        };

        Content = DemoUi.Build(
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
            DemoUi.Hint("Spacing=0 段内贴边直角；Spacing>0 全圆角；Separator/BeginGroup 切段。分隔间距默认 4 可改。"),
            () => $$"""
                  <ui:ButtonGroup Spacing="{{interactive.Spacing}}">
                    <ui:Button Content="编辑" Appearance="Secondary"/>
                    <ui:ButtonGroupSeparator SpacingBefore="4" SpacingAfter="4"/>
                    <ui:Button Content="删除" Appearance="Secondary"
                               ui:ButtonGroup.BeginGroup="True"/>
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
}

file sealed class DataGridDemoOptions(Fui.DataGrid grid) : INotifyPropertyChanged
{
    private bool _showRowNumber = Fui.DataGridAttach.GetShowRowNumber(grid);

    public bool ShowRowNumber
    {
        get => _showRowNumber;
        set
        {
            if (_showRowNumber == value) return;
            _showRowNumber = value;
            Fui.DataGridAttach.SetShowRowNumber(grid, value);
            OnChanged();
        }
    }

    public bool ShowSelectAllButton
    {
        get => Fui.DataGridAttach.GetShowSelectAllButton(grid);
        set
        {
            if (Fui.DataGridAttach.GetShowSelectAllButton(grid) == value) return;
            Fui.DataGridAttach.SetShowSelectAllButton(grid, value);
            OnChanged();
        }
    }

    public bool IsReadOnly
    {
        get => grid.IsReadOnly;
        set
        {
            if (grid.IsReadOnly == value) return;
            grid.IsReadOnly = value;
            OnChanged();
        }
    }

    public DataGridSelectionMode SelectionMode
    {
        get => grid.SelectionMode;
        set
        {
            if (grid.SelectionMode == value) return;
            grid.SelectionMode = value;
            OnChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

file sealed class FluentWindowDemoOptions : INotifyPropertyChanged
{
    private Fui.WindowBackdropType _backdropType = Fui.WindowBackdropType.Mica;
    public Fui.WindowBackdropType BackdropType
    {
        get => _backdropType;
        set { _backdropType = value; OnChanged(); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

file sealed class MessageBoxDemoOptions : INotifyPropertyChanged
{
    private Fui.InfoBarSeverity _severity = Fui.InfoBarSeverity.Warning;
    public Fui.InfoBarSeverity Severity
    {
        get => _severity;
        set { _severity = value; OnChanged(); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    void OnChanged([System.Runtime.CompilerServices.CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

internal static class FluentExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}

[DemoPage("滚动块", "反馈", 33)]
public sealed class MarqueeBlockPage : DemoPageBase
{
    public MarqueeBlockPage()
    {
        Fui.TextBlock Line(string text) => new() { Text = text, FontTypography = FontTypography.Body };

        var primary = new Fui.MarqueeBlock
        {
            Width = 520,
            Height = 46,
            Speed = 70,
            Gap = 40,
            Content = Line("滚动块 MarqueeBlock · 支持左右方向、边框显隐、背景色与背景图片扩展")
        };

        var reversed = new Fui.MarqueeBlock
        {
            Width = 520,
            Height = 46,
            Direction = Fui.MarqueeDirection.LeftToRight,
            Speed = 90,
            Gap = 24,
            ShowBorder = false,
            BackgroundImage = CreateBackdrop(),
            Content = Line("从左到右 · 无边框 · 背景图")
        };

        var log = DemoUi.Hint("内容宽于可视宽度才滚动；满一圈后自动接续。", 8);

        System.Windows.Controls.Button Tool(string text, Action act)
        {
            var btn = new System.Windows.Controls.Button
            {
                Content = text,
                Style = DemoUi.ThemeStyle("ToolButton", "Button"),
                Margin = new Thickness(0, 0, 6, 0),
                Padding = new Thickness(10, 3, 10, 3)
            };
            btn.Click += (_, _) => act();
            return btn;
        }

        var directionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        directionRow.Children.Add(DemoUi.Hint("方向", 0));
        directionRow.Children.Add(Tool("右→左", () =>
        {
            primary.Direction = Fui.MarqueeDirection.RightToLeft;
            log.Text = "方向：右→左（内容自右进入、向左移出）";
        }));
        directionRow.Children.Add(Tool("左→右", () =>
        {
            primary.Direction = Fui.MarqueeDirection.LeftToRight;
            log.Text = "方向：左→右（内容自左进入、向右移出）";
        }));

        var borderRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        borderRow.Children.Add(DemoUi.Hint("边框", 0));
        borderRow.Children.Add(Tool("显示", () =>
        {
            primary.ShowBorder = true;
            log.Text = "边框：显示";
        }));
        borderRow.Children.Add(Tool("隐藏", () =>
        {
            primary.ShowBorder = false;
            log.Text = "边框：隐藏";
        }));

        var backgroundRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        backgroundRow.Children.Add(DemoUi.Hint("背景", 0));
        backgroundRow.Children.Add(Tool("主题色", () =>
        {
            primary.BackgroundImage = null;
            primary.Background = (System.Windows.Media.Brush)FindResource("CardBackgroundBrush");
            log.Text = "背景：主题卡片色";
        }));
        backgroundRow.Children.Add(Tool("纯色", () =>
        {
            primary.BackgroundImage = null;
            primary.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0xEF, 0xF6, 0xFF));
            log.Text = "背景：自定义纯色 #EFF6FF";
        }));
        backgroundRow.Children.Add(Tool("背景图", () =>
        {
            primary.BackgroundImage = CreateBackdrop();
            log.Text = "背景：渐变背景图";
        }));

        var speedRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        speedRow.Children.Add(DemoUi.Hint("速度", 0));
        foreach (var speed in new[] { 40d, 70d, 120d })
        {
            var s = speed;
            speedRow.Children.Add(Tool(s.ToString("0"), () =>
            {
                primary.Speed = s;
                log.Text = $"速度：{s} px/s";
            }));
        }

        var tools = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        tools.Children.Add(directionRow);
        tools.Children.Add(borderRow);
        tools.Children.Add(backgroundRow);
        tools.Children.Add(speedRow);

        Content = DemoUi.Build(
            new StackPanel
            {
                Children = { primary, new Border { Height = 12 }, reversed, tools, log },
                VerticalAlignment = VerticalAlignment.Center
            },
            primary,
            [("Direction", "行为"), ("Speed", "行为"), ("Gap", "行为"), ("ShowBorder", "外观"), ("BackgroundImage", "外观")],
            null,
            () => """
                  <ui:MarqueeBlock Width="520" Height="46" Speed="70" Gap="40"
                                  Direction="RightToLeft" ShowBorder="True">
                    <ui:TextBlock Text="滚动块 …"/>
                  </ui:MarqueeBlock>
                  """,
            () => """
                  var marquee = new MarqueeBlock
                  {
                      Speed = 70, Gap = 40,
                      Direction = MarqueeDirection.RightToLeft,
                      ShowBorder = true,
                      Content = new TextBlock { Text = "滚动块 …" }
                  };
                  """);
    }

    /// <summary>演示用背景图（纯代码渐变，避免依赖图片资源）。</summary>
    private static System.Windows.Media.ImageSource CreateBackdrop()
    {
        var brush = new System.Windows.Media.LinearGradientBrush(
            System.Windows.Media.Color.FromRgb(0xDB, 0xEA, 0xFE),
            System.Windows.Media.Color.FromRgb(0xF5, 0xF3, 0xFF),
            new System.Windows.Point(0, 0),
            new System.Windows.Point(1, 0));
        var group = new System.Windows.Media.DrawingGroup();
        group.Children.Add(new System.Windows.Media.GeometryDrawing(
            brush, null, new System.Windows.Media.RectangleGeometry(new System.Windows.Rect(0, 0, 520, 46))));
        return new System.Windows.Media.DrawingImage(group);
    }
}

