using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Docking;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Maui;
using FlyScreen.Ui.Typography;
using FlyScreen.Ui.PropertyGrid;
using FlyScreen.Ui.Validation;
using System.Reflection;
using Microsoft.Maui.Controls.Shapes;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Demo;

/// <summary>对标 WPF Gallery DemoLayout：中心预览 + 右属性面板 + 底部 XAML/C# 面板，三者由 DockLayout 停靠。</summary>
internal sealed class DemoLayout : ContentView
{
    private readonly Func<string> _xaml;
    private readonly Func<string> _csharp;
    private readonly Editor _code;
    private readonly Fui.Button _xamlTab;
    private readonly Fui.Button _csharpTab;
    private readonly Fui.DockLayout _dock;
    private readonly Fui.DockPane _propertiesPane;
    private readonly Fui.DockPane _codePane;
    private bool _showCsharp;

    public DemoLayout(View preview, View properties, Func<string> xaml, Func<string> csharp, bool scrollPreview = true)
    {
        _xaml = xaml;
        _csharp = csharp;

        // 可拖拽的预览（如 BubbleMenu）不能套 ScrollView：Windows 下 ScrollViewer 会
        // 捕获指针，后续 PointerMoved 不再下发到控件，拖拽表现为完全无响应。
        View previewHost = scrollPreview
            ? new ScrollView
            {
                Orientation = ScrollOrientation.Both,
                Content = new ContentView { Padding = 24, Content = preview }
            }
            : new ContentView { Padding = 24, Content = preview };

        var previewCard = DemoUi.Surface(previewHost);
        previewCard.MinimumHeightRequest = 160;
        previewCard.Margin = new Thickness(6);

        var propsGrid = new Grid { Padding = new Thickness(16, 8, 16, 12), RowSpacing = 8 };
        propsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        propsGrid.Add(new ScrollView { Content = properties }, 0, 0);

        _dock = new Fui.DockLayout
        {
            CenterTitle = "预览",
            CenterContent = previewCard,
            Padding = new Thickness(20, 0, 20, 16)
        };

        _propertiesPane = new Fui.DockPane
        {
            Title = "属性",
            Side = DockSide.Right,
            Size = 300,
            IsActive = true,
            CanClose = false,
            // 只保留 propsGrid 内层的 ScrollView：再套一层滚动视图会让内层拿到无限高度，
            // 属性内容就会画出面板卡片之外（卡片不裁剪子元素）。
            Content = propsGrid
        };
        _dock.AddPane(_propertiesPane);

        _xamlTab = Tab("XAML", () => _showCsharp = false);
        _csharpTab = Tab("C#", () => _showCsharp = true);
        _code = new Editor
        {
            IsReadOnly = true,
            // 勿用未注册的系统字体名（如 Consolas）：unpackaged Win 会去找 Assets/Fonts/*.ttf 并抛相对 URI 异常
            FontFamily = "OpenSansRegular",
            FontSize = 13,
            BackgroundColor = Colors.Transparent,
            TextColor = ThemeColors.Get("TextPrimary", Colors.Black)
        };
        var codeGrid = new Grid { Padding = new Thickness(12, 8), RowSpacing = 6 };
        codeGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        codeGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        codeGrid.Add(new HorizontalStackLayout { Spacing = 4, Children = { _xamlTab, _csharpTab } }, 0, 0);
        codeGrid.Add(_code, 0, 1);

        _codePane = new Fui.DockPane
        {
            Title = "示例代码",
            Side = DockSide.Bottom,
            Size = 190,
            IsActive = true,
            CanClose = false,
            Content = codeGrid
        };
        _dock.AddPane(_codePane);

        Content = _dock;

        RefreshCode();
    }

    public void RefreshCode()
    {
        _xamlTab.Appearance = _showCsharp ? ControlAppearance.Transparent : ControlAppearance.Secondary;
        _csharpTab.Appearance = _showCsharp ? ControlAppearance.Secondary : ControlAppearance.Transparent;
        try
        {
            _code.Text = (_showCsharp ? _csharp : _xaml)().Trim();
        }
        catch (Exception ex)
        {
            _code.Text = ex.Message;
        }
    }

    private Fui.Button Tab(string text, Action select)
    {
        var tab = new Fui.Button { Text = text, Padding = new Thickness(12, 4), MinimumHeightRequest = 28 };
        tab.Clicked += (_, _) =>
        {
            select();
            RefreshCode();
        };
        return tab;
    }
}

/// <summary>演示页常用构件：标签 / 说明 / 属性编辑器 / 卡片表面。</summary>
internal static class DemoUi
{
    public const string FluentIconFont = "Segoe Fluent Icons";

    private static readonly HashSet<string> TrackedProperties =
    [
        "IsChecked", "IsToggled", "Text", "SelectedItem", "SelectedIndex", "Value", "IsOpen", "IsExpanded",
        "State", "IsPaneOpen", "Date", "Time", "SelectedDate", "SelectedTime", "IsEnabled", "Password",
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
        LineBreakMode = LineBreakMode.WordWrap,
        Margin = new Thickness(0, top, 0, 0)
    };

    public static Fui.TextBlock Body(string text, double top = 0) => new()
    {
        Text = text,
        LineBreakMode = LineBreakMode.WordWrap,
        Margin = new Thickness(0, top, 0, 0)
    };

    public static Fui.SymbolIcon Icon(Symbol symbol, double size = 16) => new(symbol) { IconSize = size };

    /// <summary>Fui.Button / ToolBarItem 的 Icon 仅渲染 ImageSource，用 Segoe Fluent Icons 字形生成。</summary>
    public static FontImageSource Glyph(string glyph, Color? color = null, double size = 16) => new()
    {
        Glyph = glyph,
        FontFamily = FluentIconFont,
        Size = size,
        Color = color ?? ThemeColors.Get("TextPrimary", Colors.Black)
    };

    /// <summary>主题卡片表面（CardBackground + StrokeSecondary，圆角 12）。</summary>
    public static Border Surface(View child, double radius = 12) => new()
    {
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = radius },
        BackgroundColor = ThemeColors.Get("CardBackground", Colors.White),
        Stroke = ThemeColors.Get("StrokeSecondary", Colors.LightGray),
        Content = child
    };

    /// <summary>属性勾选与控件 bool / bool? 属性双向同步。</summary>
    public static View BoundCheck(string label, BindableObject target, BindableProperty property, double top = 8)
    {
        var syncing = false;
        var chk = new Fui.CheckBox { IsChecked = target.GetValue(property) is true };
        chk.CheckedChanged += (_, e) =>
        {
            if (syncing) return;
            syncing = true;
            target.SetValue(property, e.Value);
            syncing = false;
        };
        target.PropertyChanged += (_, e) =>
        {
            if (syncing || e.PropertyName != property.PropertyName) return;
            syncing = true;
            chk.IsChecked = target.GetValue(property) is true;
            syncing = false;
        };
        return CheckRow(chk, label, top);
    }

    public static View Check(string label, bool initial, Action<bool> changed, double top = 8)
    {
        var chk = new Fui.CheckBox { IsChecked = initial };
        chk.CheckedChanged += (_, e) => changed(e.Value);
        return CheckRow(chk, label, top);
    }

    public static Fui.ComboBox EnumPicker<T>(T selected, Action<T> changed, double width = 220) where T : struct, Enum
    {
        var picker = new Fui.ComboBox
        {
            ItemsSource = Enum.GetValues<T>().ToList(),
            SelectedItem = selected,
            WidthRequest = width,
            HorizontalOptions = LayoutOptions.Start
        };
        picker.SelectedIndexChanged += (_, _) =>
        {
            if (picker.SelectedItem is T value)
                changed(value);
        };
        return picker;
    }

    public static Fui.TextBox TextEditor(string initial, Action<string> changed, double width = 220)
    {
        var box = new Fui.TextBox { Text = initial, WidthRequest = width, HorizontalOptions = LayoutOptions.Start };
        box.TextChanged += (_, e) => changed(e.NewTextValue ?? string.Empty);
        return box;
    }

    public static Fui.NumberBox NumberEditor(double value, double min, double max, Action<double> changed,
        double step = 1, double width = 160)
    {
        var box = new Fui.NumberBox
        {
            Value = value,
            Minimum = min,
            Maximum = max,
            SmallChange = step,
            WidthRequest = width,
            HorizontalOptions = LayoutOptions.Start
        };
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is double v)
                changed(v);
        };
        return box;
    }

    public static VerticalStackLayout Stack(params View[] children)
    {
        var stack = new VerticalStackLayout { HorizontalOptions = LayoutOptions.Center };
        foreach (var child in children)
        {
            if (!child.IsSet(View.HorizontalOptionsProperty))
                child.HorizontalOptions = LayoutOptions.Center;
            stack.Children.Add(child);
        }
        return stack;
    }

    public static HorizontalStackLayout Row(double spacing, params View[] children)
    {
        var row = new HorizontalStackLayout { Spacing = spacing };
        foreach (var child in children)
        {
            if (!child.IsSet(View.VerticalOptionsProperty))
                child.VerticalOptions = LayoutOptions.Center;
            row.Children.Add(child);
        }
        return row;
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

    public static DemoLayout Build(View preview, Fui.PropertyGrid grid, Func<string> xaml, Func<string> csharp,
        View? footer = null, bool scrollPreview = true)
    {
        View props = footer is null
            ? grid
            : new VerticalStackLayout { Children = { grid, footer } };
        if (!preview.IsSet(View.HorizontalOptionsProperty))
            preview.HorizontalOptions = LayoutOptions.Center;
        if (!preview.IsSet(View.VerticalOptionsProperty))
            preview.VerticalOptions = LayoutOptions.Center;
        var layout = new DemoLayout(preview, props, xaml, csharp, scrollPreview);
        grid.PropertyValueChanged += (_, _) => layout.RefreshCode();
        Hook(preview, layout);
        if (footer is not null)
            Hook(footer, layout);
        return layout;
    }

    public static DemoLayout Build(View preview, object target, (string name, string category)[] defs, View? footer,
        Func<string> xaml, Func<string> csharp, bool scrollPreview = true) =>
        Build(preview, Props(target, defs), xaml, csharp, footer, scrollPreview);

    /// <summary>组装演示页；预览默认居中，预览 / 属性区交互后自动刷新示例代码。</summary>
    public static DemoLayout Build(View preview, View properties, Func<string> xaml, Func<string> csharp)
    {
        if (!preview.IsSet(View.HorizontalOptionsProperty))
            preview.HorizontalOptions = LayoutOptions.Center;
        if (!preview.IsSet(View.VerticalOptionsProperty))
            preview.VerticalOptions = LayoutOptions.Center;
        var layout = new DemoLayout(preview, properties, xaml, csharp);
        Hook(preview, layout);
        if (properties is Fui.PropertyGrid grid)
            grid.PropertyValueChanged += (_, _) => layout.RefreshCode();
        Hook(properties, layout);
        return layout;
    }

    public static DemoLayout Build(View preview, string hint, Func<string> xaml, Func<string> csharp) =>
        Build(preview, Hint(hint), xaml, csharp);

    private static View CheckRow(Fui.CheckBox chk, string label, double top)
    {
        chk.VerticalOptions = LayoutOptions.Center;
        var text = new Fui.TextBlock { Text = label, VerticalOptions = LayoutOptions.Center };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => chk.IsChecked = !chk.IsChecked;
        text.GestureRecognizers.Add(tap);
        return new HorizontalStackLayout { Spacing = 2, Margin = new Thickness(0, top, 0, 0), Children = { chk, text } };
    }

    private static void Hook(Element element, DemoLayout layout)
    {
        element.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is not null && TrackedProperties.Contains(e.PropertyName))
                layout.RefreshCode();
        };
        IEnumerable<IView> children = element switch
        {
            Layout l => l.Children,
            ContentView { Content: { } c } => [c],
            Border { Content: { } c } => [c],
            ScrollView { Content: { } c } => [c],
            _ => []
        };
        foreach (var child in children.OfType<Element>().ToList())
            Hook(child, layout);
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

    private static BindableProperty ValidationProp(Type host, string name) =>
        (BindableProperty)host.GetField($"{name}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)!
            .GetValue(null)!;

    /// <summary>PropertyGrid 下方的校验说明、提交与错误提示。</summary>
    public static View ValidationFooter(IValidatableInput input, bool showFormatEditor = false)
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
            Text = "提交表单",
            Appearance = ControlAppearance.Primary,
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 8, 0, 0)
        };
        submit.Clicked += (_, _) =>
            err.Text = group.ValidateAll() ? "校验通过，可提交" : (input.ValidationErrorMessage ?? "校验失败，已阻止提交");

        return Stack(
            Hint("启用校验可选基础类型、Phone 或 Regex；选 Regex 须输入表达式。ValidateAll 拦截提交。", 8),
            submit,
            err);
    }
}
