using FlyScreen.Ui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>按钮组分隔符（| / —）。前/后间距默认 4，可分别修改。</summary>
public sealed class ButtonGroupSeparator : ContentView
{
    public static readonly BindableProperty SpacingBeforeProperty =
        BindableProperty.Create(nameof(SpacingBefore), typeof(double), typeof(ButtonGroupSeparator),
            ButtonGroupChrome.DefaultSeparatorSpacing, propertyChanged: OnLayoutChanged);

    public static readonly BindableProperty SpacingAfterProperty =
        BindableProperty.Create(nameof(SpacingAfter), typeof(double), typeof(ButtonGroupSeparator),
            ButtonGroupChrome.DefaultSeparatorSpacing, propertyChanged: OnLayoutChanged);

    public static readonly BindableProperty OrientationProperty =
        BindableProperty.Create(nameof(Orientation), typeof(StackOrientation), typeof(ButtonGroupSeparator),
            StackOrientation.Vertical, propertyChanged: OnLayoutChanged);

    public static readonly BindableProperty LineThicknessProperty =
        BindableProperty.Create(nameof(LineThickness), typeof(double), typeof(ButtonGroupSeparator), 1d,
            propertyChanged: OnLayoutChanged);

    public static readonly BindableProperty LineLengthProperty =
        BindableProperty.Create(nameof(LineLength), typeof(double), typeof(ButtonGroupSeparator), 16d,
            propertyChanged: OnLayoutChanged);

    public static readonly BindableProperty LineColorProperty =
        BindableProperty.Create(nameof(LineColor), typeof(Color), typeof(ButtonGroupSeparator), Colors.Gray,
            propertyChanged: OnLayoutChanged);

    private readonly BoxView _line = new();

    public ButtonGroupSeparator()
    {
        InputTransparent = true;
        Content = _line;
        Loaded += (_, _) => Rebuild();
    }

    public double SpacingBefore
    {
        get => (double)GetValue(SpacingBeforeProperty);
        set => SetValue(SpacingBeforeProperty, value);
    }

    public double SpacingAfter
    {
        get => (double)GetValue(SpacingAfterProperty);
        set => SetValue(SpacingAfterProperty, value);
    }

    public StackOrientation Orientation
    {
        get => (StackOrientation)GetValue(OrientationProperty);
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

    public Color LineColor
    {
        get => (Color)GetValue(LineColorProperty);
        set => SetValue(LineColorProperty, value);
    }

    private void Rebuild()
    {
        _line.Color = LineColor;
        if (Orientation == StackOrientation.Vertical)
        {
            // 横向按钮组中的竖线 |
            Padding = new Thickness(SpacingBefore, 0, SpacingAfter, 0);
            _line.WidthRequest = LineThickness;
            _line.HeightRequest = LineLength;
            _line.VerticalOptions = LayoutOptions.Center;
            _line.HorizontalOptions = LayoutOptions.Center;
            MinimumWidthRequest = SpacingBefore + LineThickness + SpacingAfter;
        }
        else
        {
            Padding = new Thickness(0, SpacingBefore, 0, SpacingAfter);
            _line.WidthRequest = LineLength;
            _line.HeightRequest = LineThickness;
            _line.VerticalOptions = LayoutOptions.Center;
            _line.HorizontalOptions = LayoutOptions.Center;
            MinimumHeightRequest = SpacingBefore + LineThickness + SpacingAfter;
        }
    }

    private static void OnLayoutChanged(BindableObject b, object o, object n)
    {
        if (b is ButtonGroupSeparator sep)
            sep.Rebuild();
    }
}
