using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>按钮组分隔符（| / —）。前/后间距默认 4，可分别修改。</summary>
public sealed class ButtonGroupSeparator : Panel
{
    public static readonly StyledProperty<double> SpacingBeforeProperty =
        AvaloniaProperty.Register<ButtonGroupSeparator, double>(
            nameof(SpacingBefore), ButtonGroupChrome.DefaultSeparatorSpacing);

    public static readonly StyledProperty<double> SpacingAfterProperty =
        AvaloniaProperty.Register<ButtonGroupSeparator, double>(
            nameof(SpacingAfter), ButtonGroupChrome.DefaultSeparatorSpacing);

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<ButtonGroupSeparator, Orientation>(
            nameof(Orientation), Orientation.Vertical);

    public static readonly StyledProperty<IBrush?> LineBrushProperty =
        AvaloniaProperty.Register<ButtonGroupSeparator, IBrush?>(nameof(LineBrush));

    public static readonly StyledProperty<double> LineThicknessProperty =
        AvaloniaProperty.Register<ButtonGroupSeparator, double>(nameof(LineThickness), 1);

    public static readonly StyledProperty<double> LineLengthProperty =
        AvaloniaProperty.Register<ButtonGroupSeparator, double>(nameof(LineLength), 16);

    private readonly Rectangle _line = new() { IsHitTestVisible = false };

    public ButtonGroupSeparator()
    {
        Focusable = false;
        Children.Add(_line);
        AttachedToVisualTree += (_, _) =>
        {
            _line.Fill = LineBrush
                         ?? (this.TryGetResource("ControlStrokeBrush", ActualThemeVariant, out var v) && v is IBrush b
                             ? b
                             : Brushes.Gray);
        };
    }

    public double SpacingBefore
    {
        get => GetValue(SpacingBeforeProperty);
        set => SetValue(SpacingBeforeProperty, value);
    }

    public double SpacingAfter
    {
        get => GetValue(SpacingAfterProperty);
        set => SetValue(SpacingAfterProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public IBrush? LineBrush
    {
        get => GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    public double LineThickness
    {
        get => GetValue(LineThicknessProperty);
        set => SetValue(LineThicknessProperty, value);
    }

    public double LineLength
    {
        get => GetValue(LineLengthProperty);
        set => SetValue(LineLengthProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LineBrushProperty && change.NewValue is IBrush brush)
            _line.Fill = brush;
        if (change.Property == SpacingBeforeProperty ||
            change.Property == SpacingAfterProperty ||
            change.Property == OrientationProperty ||
            change.Property == LineThicknessProperty ||
            change.Property == LineLengthProperty)
            InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var thickness = Math.Max(0, LineThickness);
        var length = Math.Max(0, LineLength);
        if (Orientation == Orientation.Vertical)
        {
            _line.Measure(new Size(thickness, length));
            var h = double.IsInfinity(availableSize.Height) ? length : availableSize.Height;
            return new Size(SpacingBefore + thickness + SpacingAfter, Math.Max(length, h));
        }

        _line.Measure(new Size(length, thickness));
        var w = double.IsInfinity(availableSize.Width) ? length : availableSize.Width;
        return new Size(Math.Max(length, w), SpacingBefore + thickness + SpacingAfter);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var thickness = Math.Max(0, LineThickness);
        if (Orientation == Orientation.Vertical)
        {
            var lineHeight = Math.Min(LineLength, finalSize.Height);
            var y = (finalSize.Height - lineHeight) / 2;
            _line.Arrange(new Rect(SpacingBefore, y, thickness, lineHeight));
        }
        else
        {
            var lineWidth = Math.Min(LineLength, finalSize.Width);
            var x = (finalSize.Width - lineWidth) / 2;
            _line.Arrange(new Rect(x, SpacingBefore, lineWidth, thickness));
        }

        return finalSize;
    }
}
