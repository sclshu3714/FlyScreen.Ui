using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Docking;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Validation;
using System.Reflection;
using Fui = FlyScreen.Ui.Avalonia.Controls;

namespace FlyScreen.Ui.Gallery.Avalonia.Demo;

/// <summary>对标 WPF Gallery DemoLayout：左预览 + 右属性 + 底部 XAML/C# 示例。</summary>
internal sealed class DemoLayout : UserControl
{
    private readonly Func<string> _xaml;
    private readonly Func<string> _csharp;
    private Fui.TextBox _code = null!;
    private Fui.Button _xamlTab = null!;
    private Fui.Button _csharpTab = null!;
    private bool _showCsharp;
    private Fui.DockPane? _propertiesPane;
    private Fui.DockPane? _codePane;

    public DemoLayout(Control preview, Control properties, Func<string> xaml, Func<string> csharp)
    {
        _xaml = xaml;
        _csharp = csharp;
        Margin = new Thickness(20, 0, 20, 16);

        // 预览为 DockLayout 的中心内容；属性 / 示例代码是两侧可停靠面板（对齐 WPF Gallery）。
        var dock = new Fui.DockLayout { CenterTitle = "预览" };

        // 预览按固有尺寸居中，禁止被父级纵向拉满（堆叠感）
        preview.HorizontalAlignment = HorizontalAlignment.Center;
        preview.VerticalAlignment = VerticalAlignment.Center;
        var previewCard = DemoUi.Surface(new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(24),
            Content = new Grid { MinHeight = 160, Children = { preview } }
        });
        previewCard.Margin = new Thickness(6);
        dock.CenterContent = previewCard;

        _propertiesPane = new Fui.DockPane
        {
            Title = "属性",
            Side = DockSide.Right,
            Size = 300,
            IsActive = true,
            CanClose = false,
            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(12, 4, 12, 12),
                Content = properties
            }
        };
        dock.AddPane(_propertiesPane);

        _codePane = new Fui.DockPane
        {
            Title = "示例代码",
            Side = DockSide.Bottom,
            Size = 190,
            IsActive = true,
            CanClose = false,
            Content = BuildCodePanel()
        };
        dock.AddPane(_codePane);

        Content = dock;
        RefreshCode();
    }

    private Control BuildCodePanel()
    {
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        var tabs = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(10, 4, 10, 6)
        };
        _xamlTab = new Fui.Button
        {
            Content = "XAML",
            Appearance = ControlAppearance.Secondary,
            Padding = new Thickness(12, 4, 12, 4),
            Margin = new Thickness(0, 0, 8, 0)
        };
        _xamlTab.Click += (_, _) => SelectTab(true);
        _csharpTab = new Fui.Button
        {
            Content = "C#",
            Appearance = ControlAppearance.Transparent,
            Padding = new Thickness(12, 4, 12, 4)
        };
        _csharpTab.Click += (_, _) => SelectTab(false);
        tabs.Children.Add(_xamlTab);
        tabs.Children.Add(_csharpTab);
        Grid.SetRow(tabs, 0);
        root.Children.Add(tabs);

        _code = new Fui.TextBox
        {
            Text = string.Empty,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"),
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            MinHeight = 100,
            Margin = new Thickness(10, 0, 10, 8)
        };
        ScrollViewer.SetVerticalScrollBarVisibility(_code, ScrollBarVisibility.Auto);
        Grid.SetRow(_code, 1);
        root.Children.Add(_code);
        return root;
    }

    private void SelectTab(bool showXaml)
    {
        _showCsharp = !showXaml;
        RefreshCode();
    }

    public void RefreshCode()
    {
        _xamlTab.Appearance = _showCsharp ? ControlAppearance.Transparent : ControlAppearance.Secondary;
        _csharpTab.Appearance = _showCsharp ? ControlAppearance.Secondary : ControlAppearance.Transparent;
        _code.Text = _showCsharp ? _csharp() : _xaml();
    }
}

/// <summary>演示页构件，对标 WPF SimpleDemoPages.DemoUi。</summary>
internal static class DemoUi
{
    private static readonly HashSet<string> TrackedProperties =
    [
        "IsChecked", "Text", "SelectedItem", "SelectedIndex", "Value", "IsOpen", "IsExpanded", "State", "IsPaneOpen",
        "IsValidationEnabled", "ValidationKind", "ValidationPattern", "ValidationFormat", "AllowEmpty",
        "PlaceholderText", "RevealButtonEnabled", "SpinButtonVisible", "ClockIdentifier", "IconPlacement"
    ];

    public static Fui.TextBlock Label(string text, double top = 0) => new()
    {
        Text = text,
        FontTypography = FontTypography.BodyStrong,
        Margin = new Thickness(0, top, 0, 4)
    };

    public static Fui.TextBlock Hint(string text, double top = 0) => new()
    {
        Text = text,
        FontTypography = FontTypography.Caption,
        TextWrapping = TextWrapping.Wrap,
        Opacity = 0.8,
        Margin = new Thickness(0, top, 0, 0)
    };

    public static Fui.TextBlock Body(string text, double top = 0) => new()
    {
        Text = text,
        FontTypography = FontTypography.Body,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, top, 0, 0)
    };

    public static Fui.SymbolIcon Icon(Symbol symbol, double size = 16) => new() { Symbol = symbol, IconSize = size };

    /// <summary>主题卡片表面（CardBackground + StrokeSecondary，圆角 12）。</summary>
    public static Border Surface(Control child, double radius = 12)
    {
        var border = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(radius),
            Child = child
        };
        border.Bind(Border.BackgroundProperty, border.GetResourceObservable("CardBackgroundBrush"));
        border.Bind(Border.BorderBrushProperty, border.GetResourceObservable("StrokeSecondaryBrush"));
        return border;
    }

    /// <summary>
    /// 控件库中部分派生控件（TabView / TabViewItem / NavigationView）未声明 StyleKeyOverride，
    /// 按类型找不到 ControlTheme 时没有模板，这里显式套用基类主题。
    /// </summary>
    public static T WithBaseTheme<T>(T control, Type baseType) where T : StyledElement
    {
        if (global::Avalonia.Application.Current?.TryFindResource(baseType, out var theme) == true && theme is ControlTheme controlTheme)
            control.Theme = controlTheme;
        return control;
    }

    /// <summary>属性勾选与控件 bool / bool? 属性双向同步。</summary>
    public static Fui.CheckBox BoundCheck(string content, AvaloniaObject target, AvaloniaProperty property, double top = 8)
    {
        var chk = new Fui.CheckBox
        {
            Content = content,
            Margin = new Thickness(0, top, 0, 0),
            IsChecked = target.GetValue(property) is true
        };
        var syncing = false;
        chk.PropertyChanged += (_, e) =>
        {
            if (e.Property != ToggleButton.IsCheckedProperty || syncing) return;
            syncing = true;
            target.SetValue(property, chk.IsChecked == true);
            syncing = false;
        };
        target.PropertyChanged += (_, e) =>
        {
            if (e.Property != property || syncing) return;
            syncing = true;
            chk.IsChecked = e.NewValue is true;
            syncing = false;
        };
        return chk;
    }

    public static Fui.CheckBox Check(string content, bool initial, Action<bool> changed, double top = 8)
    {
        var chk = new Fui.CheckBox { Content = content, IsChecked = initial, Margin = new Thickness(0, top, 0, 0) };
        chk.PropertyChanged += (_, e) =>
        {
            if (e.Property == ToggleButton.IsCheckedProperty)
                changed(chk.IsChecked == true);
        };
        return chk;
    }

    public static Fui.ComboBox EnumCombo<T>(T selected, Action<T> changed, double width = 220) where T : struct, Enum
    {
        var combo = new Fui.ComboBox { Width = width, ItemsSource = Enum.GetValues<T>(), SelectedItem = selected };
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is T value)
                changed(value);
        };
        return combo;
    }

    public static Fui.TextBox TextEditor(string initial, Action<string> changed, double width = 220)
    {
        var box = new Fui.TextBox { Text = initial, Width = width, HorizontalAlignment = HorizontalAlignment.Left };
        box.TextChanged += (_, _) => changed(box.Text ?? string.Empty);
        return box;
    }

    public static Fui.NumberBox NumberEditor(double value, double min, double max, Action<double> changed,
        double step = 1, double width = 140)
    {
        var box = new Fui.NumberBox
        {
            Width = width,
            Minimum = min,
            Maximum = max,
            SmallChange = step,
            Value = value,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } v)
                changed(v);
        };
        return box;
    }

    public static StackPanel Stack(params Control[] children)
    {
        var panel = new StackPanel();
        foreach (var child in children)
            panel.Children.Add(child);
        return panel;
    }

    public static StackPanel Row(double spacing, params Control[] children)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = spacing };
        foreach (var child in children)
            panel.Children.Add(child);
        return panel;
    }

    public static Fui.PropertyGrid Props(object target, params (string name, string category)[] items)
    {
        var grid = new Fui.PropertyGrid { SelectedObject = target };
        if (items.Length > 0)
            grid.SetDefinitions(items.Select(i => new PropertyDefinition(i.name, i.category)));
        return grid;
    }

    public static (string name, string category)[] ValidationDefs { get; } =
    [
        ("IsValidationEnabled", "校验"),
        ("ValidationKind", "校验"),
        ("ValidationPattern", "校验"),
        ("ValidationFormat", "校验"),
        ("AllowEmpty", "校验")
    ];

    public static DemoLayout Build(Control preview, Fui.PropertyGrid grid, Func<string> xaml, Func<string> csharp,
        Control? footer = null)
    {
        Control props = footer is null ? grid : Stack(grid, footer);
        var layout = new DemoLayout(preview, props, xaml, csharp);
        grid.PropertyValueChanged += (_, _) => layout.RefreshCode();
        Hook(preview, layout.RefreshCode);
        if (footer is not null)
            Hook(footer, layout.RefreshCode);
        return layout;
    }

    public static DemoLayout Build(Control preview, object target, (string name, string category)[] defs, Control? footer,
        Func<string> xaml, Func<string> csharp) =>
        Build(preview, Props(target, defs), xaml, csharp, footer);

    public static DemoLayout Build(Control preview, Control properties, Func<string> xaml, Func<string> csharp)
    {
        if (!preview.IsSet(Layoutable.HorizontalAlignmentProperty))
            preview.HorizontalAlignment = HorizontalAlignment.Center;
        if (!preview.IsSet(Layoutable.VerticalAlignmentProperty))
            preview.VerticalAlignment = VerticalAlignment.Center;

        var layout = new DemoLayout(preview, properties, xaml, csharp);
        if (properties is Fui.PropertyGrid grid)
            grid.PropertyValueChanged += (_, _) => layout.RefreshCode();
        Hook(properties, layout.RefreshCode);
        Hook(preview, layout.RefreshCode);
        return layout;
    }

    private static void Hook(Control control, Action refresh)
    {
        control.PropertyChanged += (_, e) =>
        {
            if (TrackedProperties.Contains(e.Property.Name))
                refresh();
        };

        switch (control)
        {
            case Panel panel:
                foreach (var child in panel.Children)
                    Hook(child, refresh);
                break;
            case Decorator { Child: { } child }:
                Hook(child, refresh);
                break;
            case ContentControl { Content: Control content }:
                Hook(content, refresh);
                break;
        }
    }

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

    private static AvaloniaProperty StyledProp(Control source, string name) =>
        (AvaloniaProperty)source.GetType()
            .GetField($"{name}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)!
            .GetValue(null)!;

    public static Control ValidationFooter(IValidatableInput input, bool showFormatEditor = false)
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
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0)
        };
        submit.Click += (_, _) =>
            err.Text = group.ValidateAll() ? "校验通过，可提交" : (input.ValidationErrorMessage ?? "校验失败，已阻止提交");

        return Stack(
            Hint("启用校验可选基础类型、Phone 或 Regex；选 Regex 须输入表达式。ValidateAll 拦截提交。", 8),
            submit,
            err);
    }
}

