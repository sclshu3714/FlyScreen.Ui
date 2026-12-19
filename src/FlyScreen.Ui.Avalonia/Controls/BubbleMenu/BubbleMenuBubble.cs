using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using FlyScreen.Ui.Icons;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>气泡菜单中的一个二级气泡（数据模型）。</summary>
public sealed class BubbleMenuItem
{
    /// <summary>业务标识，点击时随 <see cref="BubbleMenu.ItemInvoked"/> 回传。</summary>
    public string? Id { get; set; }

    /// <summary>气泡图标。</summary>
    public Symbol Icon { get; set; } = Symbol.Ellipsis;

    /// <summary>悬停提示 / 溢出列表文案。</summary>
    public string? ToolTip { get; set; }

    /// <summary>业务负载。</summary>
    public object? Tag { get; set; }

    public bool IsEnabled { get; set; } = true;

    public bool IsVisible { get; set; } = true;

    /// <summary>单独指定图标色；为空时使用主题图标色。</summary>
    public IBrush? IconBrush { get; set; }
}

/// <summary>
/// 气泡视图：一次 Render 同时画形状与图标。
/// <see cref="Shape"/> 是 footprint 坐标系下的几何（扇区或圆），图标按 <see cref="IconLeft"/>/<see cref="IconTop"/> 平移。
/// </summary>
public class BubbleMenuBubble : Control
{
    public static readonly StyledProperty<Geometry?> ShapeProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, Geometry?>(nameof(Shape));

    public static readonly StyledProperty<Symbol> SymbolProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, Symbol>(nameof(Symbol), Symbol.Ellipsis);

    public static readonly StyledProperty<double> SymbolSizeProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, double>(nameof(SymbolSize), 16d);

    public static readonly StyledProperty<double> IconLeftProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, double>(nameof(IconLeft));

    public static readonly StyledProperty<double> IconTopProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, double>(nameof(IconTop));

    public static readonly StyledProperty<bool> IsMoreProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, bool>(nameof(IsMore));

    public static readonly StyledProperty<bool> IsPrimaryProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, bool>(nameof(IsPrimary));

    public static readonly StyledProperty<bool> RotateIconProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, bool>(nameof(RotateIcon));

    public static readonly StyledProperty<IBrush?> IconBrushProperty =
        AvaloniaProperty.Register<BubbleMenuBubble, IBrush?>(nameof(IconBrush));

    private Geometry? _icon;
    private bool _hovered;
    private bool _pressed;

    static BubbleMenuBubble()
    {
        AffectsRender<BubbleMenuBubble>(ShapeProperty, SymbolProperty, SymbolSizeProperty,
            IconLeftProperty, IconTopProperty, IsMoreProperty, IsPrimaryProperty, RotateIconProperty,
            IconBrushProperty);
    }

    public BubbleMenuBubble()
    {
        Focusable = false;
        Cursor = new Cursor(StandardCursorType.Hand);
        SymbolProperty.Changed.AddClassHandler<BubbleMenuBubble>((v, _) => v.RebuildIcon());
        RebuildIcon();
    }

    public Geometry? Shape
    {
        get => GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public Symbol Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public double SymbolSize
    {
        get => GetValue(SymbolSizeProperty);
        set => SetValue(SymbolSizeProperty, value);
    }

    public double IconLeft
    {
        get => GetValue(IconLeftProperty);
        set => SetValue(IconLeftProperty, value);
    }

    public double IconTop
    {
        get => GetValue(IconTopProperty);
        set => SetValue(IconTopProperty, value);
    }

    public bool IsMore
    {
        get => GetValue(IsMoreProperty);
        set => SetValue(IsMoreProperty, value);
    }

    /// <summary>主气泡（实心强调色圆 + 白图标）。</summary>
    public bool IsPrimary
    {
        get => GetValue(IsPrimaryProperty);
        set => SetValue(IsPrimaryProperty, value);
    }

    /// <summary>展开时图标旋转 45°（主气泡的加号 → 乘号观感）。</summary>
    public bool RotateIcon
    {
        get => GetValue(RotateIconProperty);
        set => SetValue(RotateIconProperty, value);
    }

    public IBrush? IconBrush
    {
        get => GetValue(IconBrushProperty);
        set => SetValue(IconBrushProperty, value);
    }

    private void RebuildIcon()
    {
        var data = SymbolGlyph.GetPath(Symbol);
        _icon = string.IsNullOrWhiteSpace(data) ? null : Geometry.Parse(data);
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _hovered = true;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hovered = false;
        _pressed = false;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pressed = true;
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _pressed = false;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var (fill, stroke, icon) = ResolveBrushes();

        if (Shape is { } shape)
            context.DrawGeometry(fill, stroke, shape);

        if (_icon is null || SymbolSize <= 0)
            return;

        var scale = SymbolSize / 24d;
        using (context.PushTransform(Matrix.CreateTranslation(IconLeft, IconTop)))
        {
            if (RotateIcon)
                using (context.PushTransform(Matrix.CreateTranslation(SymbolSize / 2d, SymbolSize / 2d)))
                using (context.PushTransform(Matrix.CreateRotation(Math.PI / 4d)))
                using (context.PushTransform(Matrix.CreateTranslation(-SymbolSize / 2d, -SymbolSize / 2d)))
                using (context.PushTransform(Matrix.CreateScale(scale, scale)))
                    context.DrawGeometry(icon, null, _icon);
            else
                using (context.PushTransform(Matrix.CreateScale(scale, scale)))
                    context.DrawGeometry(icon, null, _icon);
        }
    }

    private (IBrush? Fill, IPen? Stroke, IBrush? Icon) ResolveBrushes()
    {
        if (IsPrimary)
        {
            var baseFill = Pick(IsPrimary && _pressed || _hovered ? "AccentDarkBrush" : "AccentBrush", "#2563EB");
            return (baseFill, null, Pick("TextOnAccentBrush", "#FFFFFF"));
        }

        var iconBrush = IconBrush ?? Pick(IsMore ? "AccentBrush" : "IconBrush", IsMore ? "#2563EB" : "#4B5563");
        if (_pressed)
            return (Pick("AccentBrush", "#2563EB"), Pen("AccentBrush", "#2563EB"), Pick("TextOnAccentBrush", "#FFFFFF"));
        if (_hovered)
            return (Pick("AccentLightBrush", "#DBEAFE"), Pen("AccentBrush", "#2563EB"), Pick("AccentBrush", "#2563EB"));
        if (IsMore)
            return (Pick("AccentLightBrush", "#DBEAFE"), Pen("AccentBrush", "#2563EB"), iconBrush);
        return (Pick("CardBackgroundBrush", "#FFFFFF"), Pen("StrokePrimaryBrush", "#D1D5DB"), iconBrush);
    }

    private static IBrush Pick(string key, string fallback) =>
        ThemeBrush(key) ?? new SolidColorBrush(Color.Parse(fallback));

    private static IPen Pen(string key, string fallback) =>
        new Pen(Pick(key, fallback), 1d);

    internal static IBrush? ThemeBrush(string key)
    {
        if (AvaApp.Current?.TryGetResource(key, AvaApp.Current.ActualThemeVariant, out var res) == true &&
            res is IBrush brush)
            return brush;
        return null;
    }
}
