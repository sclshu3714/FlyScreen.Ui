using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 按钮组分隔符（| / —）。前/后间距默认 4，可分别修改；分隔两侧按钮强制全圆角。
/// </summary>
[TemplatePart(Name = "PART_Root", Type = typeof(Border))]
[TemplatePart(Name = "PART_Line", Type = typeof(System.Windows.Shapes.Rectangle))]
public class ButtonGroupSeparator : Control
{
    private Border? _root;
    private System.Windows.Shapes.Rectangle? _line;

    static ButtonGroupSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ButtonGroupSeparator),
            new FrameworkPropertyMetadata(typeof(ButtonGroupSeparator)));
    }

    public ButtonGroupSeparator()
    {
        Focusable = false;
    }

    public static readonly DependencyProperty SpacingBeforeProperty =
        DependencyProperty.Register(nameof(SpacingBefore), typeof(double), typeof(ButtonGroupSeparator),
            new FrameworkPropertyMetadata(ButtonGroupChrome.DefaultSeparatorSpacing,
                FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutChanged));

    public static readonly DependencyProperty SpacingAfterProperty =
        DependencyProperty.Register(nameof(SpacingAfter), typeof(double), typeof(ButtonGroupSeparator),
            new FrameworkPropertyMetadata(ButtonGroupChrome.DefaultSeparatorSpacing,
                FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutChanged));

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(ButtonGroupSeparator),
            new FrameworkPropertyMetadata(Orientation.Vertical,
                FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutChanged));

    public static readonly DependencyProperty LineThicknessProperty =
        DependencyProperty.Register(nameof(LineThickness), typeof(double), typeof(ButtonGroupSeparator),
            new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutChanged));

    public static readonly DependencyProperty LineLengthProperty =
        DependencyProperty.Register(nameof(LineLength), typeof(double), typeof(ButtonGroupSeparator),
            new FrameworkPropertyMetadata(16d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutChanged));

    public static readonly DependencyProperty LineBrushProperty =
        DependencyProperty.Register(nameof(LineBrush), typeof(Brush), typeof(ButtonGroupSeparator),
            new PropertyMetadata(null, OnLayoutChanged));

    /// <summary>分隔符前侧间距（横向组=左，纵向组=上），默认 4。</summary>
    public double SpacingBefore
    {
        get => (double)GetValue(SpacingBeforeProperty);
        set => SetValue(SpacingBeforeProperty, value);
    }

    /// <summary>分隔符后侧间距（横向组=右，纵向组=下），默认 4。</summary>
    public double SpacingAfter
    {
        get => (double)GetValue(SpacingAfterProperty);
        set => SetValue(SpacingAfterProperty, value);
    }

    /// <summary>线条方向：横向按钮组用 Vertical（|），纵向按钮组用 Horizontal（—）。</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public double LineThickness
    {
        get => (double)GetValue(LineThicknessProperty);
        set => SetValue(LineThicknessProperty, value);
    }

    public double LineLength
    {
        get => (double)GetValue(LineLengthProperty);
        set => SetValue(LineLengthProperty, value);
    }

    public Brush? LineBrush
    {
        get => (Brush?)GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild("PART_Root") as Border;
        _line = GetTemplateChild("PART_Line") as System.Windows.Shapes.Rectangle;
        ApplyChrome();
    }

    private void ApplyChrome()
    {
        if (_root is null || _line is null)
            return;

        var before = Math.Max(0, SpacingBefore);
        var after = Math.Max(0, SpacingAfter);
        var thickness = Math.Max(0, LineThickness);
        var length = Math.Max(0, LineLength);

        if (Orientation == Orientation.Vertical)
        {
            // | 竖线：左右留白
            _root.Padding = new Thickness(before, 0, after, 0);
            _line.Width = thickness;
            _line.Height = length;
        }
        else
        {
            // — 横线：上下留白
            _root.Padding = new Thickness(0, before, 0, after);
            _line.Width = length;
            _line.Height = thickness;
        }

        _line.Fill = LineBrush
                     ?? TryFindResource("ControlStrokeBrush") as Brush
                     ?? new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
    }

    private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ButtonGroupSeparator sep)
            sep.ApplyChrome();
    }
}
