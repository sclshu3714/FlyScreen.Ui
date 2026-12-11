using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Icons;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// Avalonia SymbolIcon。<see cref="IconCode"/>（含用户注入）优先于 <see cref="Symbol"/>。
/// 未设置 Foreground 时跟随主题 Icon / IconHover / IconActive。
/// </summary>
public class SymbolIcon : Control
{
    public static readonly StyledProperty<Symbol> SymbolProperty =
        AvaloniaProperty.Register<SymbolIcon, Symbol>(nameof(Symbol), Symbol.Empty);

    public static readonly StyledProperty<string?> IconCodeProperty =
        AvaloniaProperty.Register<SymbolIcon, string?>(nameof(IconCode));

    public static readonly StyledProperty<double> IconSizeProperty =
        AvaloniaProperty.Register<SymbolIcon, double>(nameof(IconSize), 16);

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<SymbolIcon>();

    private Geometry? _geometry;
    private bool _hovered;
    private bool _pressed;

    public SymbolIcon()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        Width = IconSize;
        Height = IconSize;
        MinWidth = IconSize;
        MinHeight = IconSize;
        ClipToBounds = true;
        PropertyChanged += OnPropChanged;
        AttachedToVisualTree += (_, _) =>
        {
            IconCatalog.Changed -= OnCatalogChanged;
            IconCatalog.Changed += OnCatalogChanged;
            UpdateGeometry();
            InvalidateVisual();
        };
        DetachedFromVisualTree += (_, _) => IconCatalog.Changed -= OnCatalogChanged;
        UpdateGeometry();
    }

    public Symbol Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    /// <summary>图标码；非空时优先于 <see cref="Symbol"/>（支持 <see cref="IconCatalog.Register"/> 注入）。</summary>
    public string? IconCode
    {
        get => GetValue(IconCodeProperty);
        set => SetValue(IconCodeProperty, value);
    }

    public double IconSize
    {
        get => GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    private bool HasForegroundOverride =>
        IsSet(ForegroundProperty) && Foreground is not null;

    private void OnCatalogChanged()
    {
        UpdateGeometry();
        InvalidateVisual();
    }

    private void OnPropChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == SymbolProperty || e.Property == IconCodeProperty)
        {
            UpdateGeometry();
            InvalidateVisual();
        }
        else if (e.Property == IconSizeProperty)
        {
            Width = IconSize;
            Height = IconSize;
            MinWidth = IconSize;
            MinHeight = IconSize;
            InvalidateMeasure();
            InvalidateVisual();
        }
        else if (e.Property == ForegroundProperty)
        {
            InvalidateVisual();
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _hovered = true;
        if (!HasForegroundOverride)
            InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hovered = false;
        _pressed = false;
        if (!HasForegroundOverride)
            InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pressed = true;
            if (!HasForegroundOverride)
                InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _pressed = false;
        if (!HasForegroundOverride)
            InvalidateVisual();
    }

    private void UpdateGeometry()
    {
        var data = ResolvePath();
        _geometry = string.IsNullOrEmpty(data) ? null : Geometry.Parse(data);
    }

    private string ResolvePath()
    {
        if (!string.IsNullOrWhiteSpace(IconCode) && IconCatalog.TryGetPath(IconCode, out var fromCode))
            return fromCode;
        return SymbolGlyph.GetPath(Symbol);
    }

    private IBrush ResolveBrush()
    {
        if (HasForegroundOverride)
            return Foreground!;

        var key = _pressed ? "IconActiveBrush" : _hovered ? "IconHoverBrush" : "IconBrush";
        if (AvaApp.Current?.TryGetResource(key, ActualThemeVariant, out var res) == true &&
            res is IBrush brush)
            return brush;

        return Brushes.Gray;
    }

    public override void Render(DrawingContext context)
    {
        if (_geometry is null)
            return;

        const double slot = 24.0;
        var size = IconSize;
        if (size <= 0)
            return;

        var scale = size / slot;
        var matrix = Matrix.CreateScale(scale, scale);
        var brush = ResolveBrush();
        using (context.PushTransform(matrix))
            context.DrawGeometry(brush, null, _geometry);
    }
}
