using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Controls;

/// <summary>气泡菜单中的一个二级气泡（数据模型）。</summary>
public sealed class BubbleMenuItem
{
    public BubbleMenuItem()
    {
    }

    public BubbleMenuItem(Symbol icon, string? toolTip = null)
    {
        Icon = icon;
        ToolTip = toolTip;
    }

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
    public Brush? IconBrush { get; set; }
}

/// <summary>
/// 气泡项视图：整块 footprint 大小的命中层，真实形状由 <see cref="ShapeGeometry"/> 决定，
/// 扇区之间的缝隙因此不参与命中。图标按 <see cref="IconX"/>/<see cref="IconY"/> 平移到扇区中心。
/// </summary>
public class BubbleMenuItemView : Button
{
    public static readonly DependencyProperty ShapeGeometryProperty =
        DependencyProperty.Register(nameof(ShapeGeometry), typeof(Geometry), typeof(BubbleMenuItemView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IconXProperty =
        DependencyProperty.Register(nameof(IconX), typeof(double), typeof(BubbleMenuItemView),
            new FrameworkPropertyMetadata(0d));

    public static readonly DependencyProperty IconYProperty =
        DependencyProperty.Register(nameof(IconY), typeof(double), typeof(BubbleMenuItemView),
            new FrameworkPropertyMetadata(0d));

    public static readonly DependencyProperty IconSizeProperty =
        DependencyProperty.Register(nameof(IconSize), typeof(double), typeof(BubbleMenuItemView),
            new FrameworkPropertyMetadata(16d, OnIconVisualChanged));

    public static readonly DependencyProperty SymbolProperty =
        DependencyProperty.Register(nameof(Symbol), typeof(Symbol), typeof(BubbleMenuItemView),
            new FrameworkPropertyMetadata(Symbol.Ellipsis, OnIconVisualChanged));

    public static readonly DependencyProperty IsMoreProperty =
        DependencyProperty.Register(nameof(IsMore), typeof(bool), typeof(BubbleMenuItemView),
            new FrameworkPropertyMetadata(false));

    private readonly SymbolIcon _icon = new() { FontSize = 16 };

    public BubbleMenuItemView()
    {
        Focusable = false;
        IsTabStop = false;
        Content = _icon;
    }

    public Geometry? ShapeGeometry
    {
        get => (Geometry?)GetValue(ShapeGeometryProperty);
        set => SetValue(ShapeGeometryProperty, value);
    }

    public double IconX
    {
        get => (double)GetValue(IconXProperty);
        set => SetValue(IconXProperty, value);
    }

    public double IconY
    {
        get => (double)GetValue(IconYProperty);
        set => SetValue(IconYProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public Symbol Symbol
    {
        get => (Symbol)GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public bool IsMore
    {
        get => (bool)GetValue(IsMoreProperty);
        set => SetValue(IsMoreProperty, value);
    }

    private static void OnIconVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not BubbleMenuItemView view)
            return;

        view._icon.Symbol = view.Symbol;
        view._icon.FontSize = view.IconSize;
    }
}
