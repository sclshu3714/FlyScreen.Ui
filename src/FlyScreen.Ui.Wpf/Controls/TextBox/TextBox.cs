using System.Windows;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 带占位符与可选嵌入图标的文本框，对标 WPF-UI TextBox。
/// 通过 <see cref="IsIconEnabled"/> 启停图标；<see cref="Icon"/> 支持 <see cref="Symbol"/> /
/// 图标码 string（含 <see cref="IconCatalog.Register"/> 注入）/ <see cref="SymbolIcon"/> / UIElement；
/// <see cref="IconPlacement"/> 控制靠左或靠右。
/// </summary>
public partial class TextBox : System.Windows.Controls.TextBox
{
    private SymbolIcon? _symbolIcon;

    static TextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TextBox),
            new FrameworkPropertyMetadata(typeof(TextBox)));
    }

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(TextBox),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(object), typeof(TextBox),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnIconRelatedChanged));

    public static readonly DependencyProperty IconPlacementProperty =
        DependencyProperty.Register(nameof(IconPlacement), typeof(IconPlacement), typeof(TextBox),
            new FrameworkPropertyMetadata(IconPlacement.Left, FrameworkPropertyMetadataOptions.AffectsArrange));

    public static readonly DependencyProperty IsIconEnabledProperty =
        DependencyProperty.Register(nameof(IsIconEnabled), typeof(bool), typeof(TextBox),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure, OnIconRelatedChanged));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(TextBox),
            new PropertyMetadata(new CornerRadius(6)));

    private static readonly DependencyPropertyKey ResolvedIconPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(ResolvedIcon), typeof(object), typeof(TextBox),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ResolvedIconProperty =
        ResolvedIconPropertyKey.DependencyProperty;

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>嵌入图标；可为 <see cref="Symbol"/>、已建好的 <see cref="SymbolIcon"/> 或其它 UIElement。</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>为 false 时不显示嵌入图标（即使已设置 <see cref="Icon"/>）。</summary>
    public bool IsIconEnabled
    {
        get => (bool)GetValue(IsIconEnabledProperty);
        set => SetValue(IsIconEnabledProperty, value);
    }

    /// <summary>图标在左侧或右侧；默认左侧。</summary>
    public IconPlacement IconPlacement
    {
        get => (IconPlacement)GetValue(IconPlacementProperty);
        set => SetValue(IconPlacementProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>模板绑定用：已解析为可展示的图标视觉（Symbol → SymbolIcon）。</summary>
    public object? ResolvedIcon => GetValue(ResolvedIconProperty);

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        RefreshResolvedIcon();
    }

    private static void OnIconRelatedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBox box)
            box.RefreshResolvedIcon();
    }

    private void RefreshResolvedIcon()
    {
        if (!IsIconEnabled)
        {
            SetValue(ResolvedIconPropertyKey, null);
            return;
        }

        var visual = Icon switch
        {
            null => null,
            Symbol.Empty => null,
            Symbol symbol => EnsureSymbolIcon(symbol: symbol),
            string code when IconCatalog.TryGetPath(code, out _) => EnsureSymbolIcon(iconCode: code),
            SymbolIcon symbolIcon => symbolIcon,
            UIElement element => element,
            _ => null
        };
        SetValue(ResolvedIconPropertyKey, visual);
    }

    private SymbolIcon EnsureSymbolIcon(Symbol? symbol = null, string? iconCode = null)
    {
        _symbolIcon ??= new SymbolIcon { FontSize = 16, IsHitTestVisible = false };
        if (!string.IsNullOrWhiteSpace(iconCode))
        {
            _symbolIcon.IconCode = iconCode;
            _symbolIcon.Symbol = Symbol.Empty;
        }
        else if (symbol is { } s)
        {
            _symbolIcon.IconCode = null;
            _symbolIcon.Symbol = s;
        }

        return _symbolIcon;
    }
}
