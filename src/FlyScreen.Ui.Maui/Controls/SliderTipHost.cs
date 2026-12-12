using FlyScreen.Ui.Controls;
using System.Globalization;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 滑块数值气泡宿主：在 <see cref="Slider"/> 之上叠加数值 Label（参照 HC TipElement）。
/// MAUI 原生 Slider 不支持内嵌子元素，故由本复合控件承载气泡。
/// </summary>
public class SliderTipHost : ContentView
{
    private readonly Slider _slider;
    private readonly Label _tip;

    public static readonly BindableProperty ValueProperty =
        BindableProperty.Create(nameof(Value), typeof(double), typeof(SliderTipHost), 0.0, BindingMode.TwoWay,
            propertyChanged: (b, _, n) => ((SliderTipHost)b).SyncSlider((double)n));

    public static readonly BindableProperty MinimumProperty =
        BindableProperty.Create(nameof(Minimum), typeof(double), typeof(SliderTipHost), 0.0,
            propertyChanged: (b, _, n) => ((SliderTipHost)b)._slider.Minimum = (double)n);

    public static readonly BindableProperty MaximumProperty =
        BindableProperty.Create(nameof(Maximum), typeof(double), typeof(SliderTipHost), 100.0,
            propertyChanged: (b, _, n) => ((SliderTipHost)b)._slider.Maximum = (double)n);

    public static readonly BindableProperty TipPlacementProperty =
        BindableProperty.Create(nameof(TipPlacement), typeof(SliderPlacement), typeof(SliderTipHost), SliderPlacement.Top,
            propertyChanged: (b, _, _) => ((SliderTipHost)b).RefreshTipLayout());

    public static readonly BindableProperty TipStringFormatProperty =
        BindableProperty.Create(nameof(TipStringFormat), typeof(string), typeof(SliderTipHost), "#0",
            propertyChanged: (b, _, _) => ((SliderTipHost)b).RefreshTipText());

    public static readonly BindableProperty IsTipVisibleProperty =
        BindableProperty.Create(nameof(IsTipVisible), typeof(bool), typeof(SliderTipHost), true);

    public event EventHandler? ValueChanged;

    public SliderTipHost()
    {
        _slider = new Slider
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            HeightRequest = 16,
            Minimum = 0,
            Maximum = 100,
            Value = 0
        };
        _slider.ValueChanged += OnSliderValueChanged;

        _tip = new Label
        {
            IsVisible = false,
            Opacity = 0,
            FontSize = 12,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            Padding = new Thickness(6, 2),
            TextColor = ThemeColors.Get("TextPrimary", Colors.Black),
            BackgroundColor = ThemeColors.Get("CardBackground", Colors.White),
            ZIndex = 1,
            WidthRequest = 44,
            HeightRequest = 22
        };

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => ShowTip();
        pointer.PointerExited += (_, _) => HideTip();
        _slider.GestureRecognizers.Add(pointer);

        var root = new Grid
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            HeightRequest = 28
        };
        root.Children.Add(_slider);
        root.Children.Add(_tip);
        Content = root;

        FlyVisuals.TrackTheme(this, ApplyColors);
        RefreshTipLayout();
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public SliderPlacement TipPlacement
    {
        get => (SliderPlacement)GetValue(TipPlacementProperty);
        set => SetValue(TipPlacementProperty, value);
    }

    public string TipStringFormat
    {
        get => (string)GetValue(TipStringFormatProperty);
        set => SetValue(TipStringFormatProperty, value);
    }

    public bool IsTipVisible
    {
        get => (bool)GetValue(IsTipVisibleProperty);
        set => SetValue(IsTipVisibleProperty, value);
    }

    private void OnSliderValueChanged(object? sender, ValueChangedEventArgs e)
    {
        SetValue(ValueProperty, _slider.Value);
        RefreshTipText();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncSlider(double value)
    {
        if (Math.Abs(_slider.Value - value) > double.Epsilon)
        {
            _slider.Value = value;
        }
        RefreshTipText();
    }

    private void ShowTip()
    {
        if (!IsTipVisible)
        {
            return;
        }

        RefreshTipText();
        RefreshTipLayout();
        _tip.IsVisible = true;
        _tip.Opacity = 1;
    }

    private void HideTip()
    {
        _tip.Opacity = 0;
        _tip.IsVisible = false;
    }

    private void RefreshTipText()
    {
        var format = string.IsNullOrEmpty(TipStringFormat) ? "#0" : TipStringFormat;
        _tip.Text = Value.ToString(format, CultureInfo.InvariantCulture);
    }

    private void RefreshTipLayout()
    {
        switch (TipPlacement)
        {
            case SliderPlacement.Left:
                _tip.HorizontalOptions = LayoutOptions.Start;
                _tip.VerticalOptions = LayoutOptions.Center;
                _tip.Margin = new Thickness(0, 0, 18, 0);
                break;
            case SliderPlacement.Right:
                _tip.HorizontalOptions = LayoutOptions.End;
                _tip.VerticalOptions = LayoutOptions.Center;
                _tip.Margin = new Thickness(18, 0, 0, 0);
                break;
            case SliderPlacement.Bottom:
                _tip.HorizontalOptions = LayoutOptions.Center;
                _tip.VerticalOptions = LayoutOptions.End;
                _tip.Margin = new Thickness(0, 18, 0, 0);
                break;
            default:
                _tip.HorizontalOptions = LayoutOptions.Center;
                _tip.VerticalOptions = LayoutOptions.Start;
                _tip.Margin = new Thickness(0, 0, 0, 18);
                break;
        }
    }

    private void ApplyColors()
    {
        _tip.TextColor = ThemeColors.Get("TextPrimary", Colors.Black);
        _tip.BackgroundColor = ThemeColors.Get("CardBackground", Colors.White);
    }
}
