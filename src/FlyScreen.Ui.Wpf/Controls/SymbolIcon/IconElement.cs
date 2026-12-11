using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Controls;

/// <summary>图标元素基类，对标 WPF-UI IconElement。</summary>
public abstract class IconElement : Control
{
}

/// <summary>
/// 基于 Path 的符号图标。可用 <see cref="Symbol"/>（内建）或 <see cref="IconCode"/>（含用户注入的图标码）。
/// <see cref="IconCode"/> 优先；未设时回退 <see cref="Symbol"/>。
/// 未本地设置 Foreground 时跟随主题 Icon / IconHover / IconActive。
/// </summary>
public class SymbolIcon : IconElement
{
    static SymbolIcon()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(SymbolIcon),
            new FrameworkPropertyMetadata(typeof(SymbolIcon)));
    }

    public SymbolIcon()
    {
        Loaded += (_, _) =>
        {
            IconCatalog.Changed -= OnCatalogChanged;
            IconCatalog.Changed += OnCatalogChanged;
        };
        Unloaded += (_, _) => IconCatalog.Changed -= OnCatalogChanged;
    }

    public SymbolIcon(Symbol symbol) : this() => Symbol = symbol;

    public SymbolIcon(string iconCode) : this() => IconCode = iconCode;

    public static readonly DependencyProperty SymbolProperty =
        DependencyProperty.Register(nameof(Symbol), typeof(Symbol), typeof(SymbolIcon),
            new PropertyMetadata(Symbol.Empty, OnGeometrySourceChanged));

    public static readonly DependencyProperty IconCodeProperty =
        DependencyProperty.Register(nameof(IconCode), typeof(string), typeof(SymbolIcon),
            new PropertyMetadata(null, OnGeometrySourceChanged));

    public static readonly DependencyProperty FilledProperty =
        DependencyProperty.Register(nameof(Filled), typeof(bool), typeof(SymbolIcon),
            new PropertyMetadata(false));

    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(Geometry), typeof(SymbolIcon),
            new PropertyMetadata(null));

    private static readonly DependencyPropertyKey IsPressedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsPressed), typeof(bool), typeof(SymbolIcon),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty IsPressedProperty =
        IsPressedPropertyKey.DependencyProperty;

    /// <summary>内建符号；当 <see cref="IconCode"/> 为空时生效。</summary>
    public Symbol Symbol
    {
        get => (Symbol)GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    /// <summary>
    /// 图标码（内建如 <c>icon.add</c>，或用户通过 <see cref="IconCatalog.Register"/> 注入的码）。
    /// 非空时优先于 <see cref="Symbol"/>。
    /// </summary>
    public string? IconCode
    {
        get => (string?)GetValue(IconCodeProperty);
        set => SetValue(IconCodeProperty, value);
    }

    public bool Filled
    {
        get => (bool)GetValue(FilledProperty);
        set => SetValue(FilledProperty, value);
    }

    public Geometry? Data
    {
        get => (Geometry?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public bool IsPressed => (bool)GetValue(IsPressedProperty);

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        CaptureMouse();
        SetValue(IsPressedPropertyKey, true);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (IsMouseCaptured)
            ReleaseMouseCapture();
        SetValue(IsPressedPropertyKey, false);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        SetValue(IsPressedPropertyKey, false);
    }

    private void OnCatalogChanged() => Dispatcher.Invoke(RefreshGeometry);

    private static void OnGeometrySourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SymbolIcon icon)
            icon.RefreshGeometry();
    }

    private void RefreshGeometry()
    {
        var path = ResolvePath();
        Data = string.IsNullOrEmpty(path) ? null : Geometry.Parse(path);
    }

    private string ResolvePath()
    {
        if (!string.IsNullOrWhiteSpace(IconCode) && IconCatalog.TryGetPath(IconCode, out var fromCode))
            return fromCode;
        return SymbolGlyph.GetPath(Symbol);
    }
}

/// <summary>
/// Markup：<c>Icon="{ui:SymbolIcon Home}"</c> 或 <c>Icon="{ui:SymbolIcon IconCode=icon.app.logo}"</c>。
/// </summary>
public sealed class SymbolIconExtension : System.Windows.Markup.MarkupExtension
{
    public SymbolIconExtension() { }

    public SymbolIconExtension(Symbol symbol) => Symbol = symbol;

    public SymbolIconExtension(string iconCode) => IconCode = iconCode;

    public Symbol Symbol { get; set; }

    public string? IconCode { get; set; }

    public double FontSize { get; set; } = 16;

    public Brush? Foreground { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var icon = new SymbolIcon { FontSize = FontSize };
        if (!string.IsNullOrWhiteSpace(IconCode))
            icon.IconCode = IconCode;
        else
            icon.Symbol = Symbol;
        if (Foreground is not null)
            icon.Foreground = Foreground;
        return icon;
    }
}
