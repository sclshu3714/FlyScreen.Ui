using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Appearance;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 颜色选择器：色块预览 + 可编辑十六进制 + 下拉 HSV / 透明度 / 预设色。
/// </summary>
[TemplatePart(Name = "PART_Root", Type = typeof(Border))]
[TemplatePart(Name = "PART_Swatch", Type = typeof(Border))]
[TemplatePart(Name = "PART_DisplayTextBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Button", Type = typeof(System.Windows.Controls.Button))]
[TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_Preview", Type = typeof(Border))]
[TemplatePart(Name = "PART_Hue", Type = typeof(Slider))]
[TemplatePart(Name = "PART_Saturation", Type = typeof(Slider))]
[TemplatePart(Name = "PART_Value", Type = typeof(Slider))]
[TemplatePart(Name = "PART_Alpha", Type = typeof(Slider))]
[TemplatePart(Name = "PART_AlphaRow", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_Presets", Type = typeof(Panel))]
public class ColorPicker : Control
{
    private Border? _swatch;
    private Border? _preview;
    private TextBox? _displayTextBox;
    private System.Windows.Controls.Button? _button;
    private Slider? _hue;
    private Slider? _saturation;
    private Slider? _value;
    private Slider? _alpha;
    private FrameworkElement? _alphaRow;
    private Panel? _presets;
    private bool _syncing;
    private bool _sliderDragging;

    static ColorPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ColorPicker),
            new FrameworkPropertyMetadata(typeof(ColorPicker)));
    }

    public static readonly DependencyProperty SelectedColorProperty =
        DependencyProperty.Register(nameof(SelectedColor), typeof(Color?), typeof(ColorPicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedColorChanged));

    private static readonly DependencyPropertyKey SelectedBrushPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectedBrush), typeof(Brush), typeof(ColorPicker),
            new PropertyMetadata(Brushes.Transparent));

    public static readonly DependencyProperty SelectedBrushProperty =
        SelectedBrushPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsAlphaEnabledProperty =
        DependencyProperty.Register(nameof(IsAlphaEnabled), typeof(bool), typeof(ColorPicker),
            new PropertyMetadata(false, OnIsAlphaEnabledChanged));

    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool), typeof(ColorPicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(ColorPicker),
            new PropertyMetadata("#RRGGBB"));

    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(nameof(DisplayText), typeof(string), typeof(ColorPicker),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ColorPicker),
            new PropertyMetadata(new CornerRadius(6)));

    public static readonly RoutedEvent SelectedColorChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(SelectedColorChanged), RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<Color?>), typeof(ColorPicker));

    public Color? SelectedColor
    {
        get => (Color?)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public Brush SelectedBrush
    {
        get => (Brush)GetValue(SelectedBrushProperty);
        private set => SetValue(SelectedBrushPropertyKey, value);
    }

    public bool IsAlphaEnabled
    {
        get => (bool)GetValue(IsAlphaEnabledProperty);
        set => SetValue(IsAlphaEnabledProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public string DisplayText
    {
        get => (string)GetValue(DisplayTextProperty);
        private set => SetValue(DisplayTextProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public event RoutedPropertyChangedEventHandler<Color?> SelectedColorChanged
    {
        add => AddHandler(SelectedColorChangedEvent, value);
        remove => RemoveHandler(SelectedColorChangedEvent, value);
    }

    public override void OnApplyTemplate()
    {
        if (_button is not null)
            _button.Click -= OnButtonClick;
        DetachSlider(_hue);
        DetachSlider(_saturation);
        DetachSlider(_value);
        DetachSlider(_alpha);
        UnhookTextBox();

        base.OnApplyTemplate();

        _swatch = GetTemplateChild("PART_Swatch") as Border;
        _preview = GetTemplateChild("PART_Preview") as Border;
        _displayTextBox = GetTemplateChild("PART_DisplayTextBox") as TextBox;
        _button = GetTemplateChild("PART_Button") as System.Windows.Controls.Button;
        _hue = GetTemplateChild("PART_Hue") as Slider;
        _saturation = GetTemplateChild("PART_Saturation") as Slider;
        _value = GetTemplateChild("PART_Value") as Slider;
        _alpha = GetTemplateChild("PART_Alpha") as Slider;
        _alphaRow = GetTemplateChild("PART_AlphaRow") as FrameworkElement;
        _presets = GetTemplateChild("PART_Presets") as Panel;

        if (_button is not null)
            _button.Click += OnButtonClick;

        AttachSlider(_hue);
        AttachSlider(_saturation);
        AttachSlider(_value);
        AttachSlider(_alpha);
        HookTextBox();
        BuildPresets();
        UpdateAlphaVisibility();
        SyncFromSelectedColor();
        UpdateDisplay();
    }

    private void HookTextBox()
    {
        if (_displayTextBox is null) return;
        _displayTextBox.LostKeyboardFocus += OnDisplayLostFocus;
        _displayTextBox.PreviewKeyDown += OnDisplayPreviewKeyDown;
    }

    private void UnhookTextBox()
    {
        if (_displayTextBox is null) return;
        _displayTextBox.LostKeyboardFocus -= OnDisplayLostFocus;
        _displayTextBox.PreviewKeyDown -= OnDisplayPreviewKeyDown;
    }

    private void AttachSlider(Slider? slider)
    {
        if (slider is not null)
            slider.ValueChanged += OnSliderChanged;
    }

    private void DetachSlider(Slider? slider)
    {
        if (slider is not null)
            slider.ValueChanged -= OnSliderChanged;
    }

    private void OnButtonClick(object sender, RoutedEventArgs e) =>
        IsDropDownOpen = !IsDropDownOpen;

    private void OnDisplayLostFocus(object sender, KeyboardFocusChangedEventArgs e) => CommitText();

    private void OnDisplayPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        CommitText();
        e.Handled = true;
    }

    private void CommitText()
    {
        var text = _displayTextBox?.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(text))
        {
            SetCurrentValue(SelectedColorProperty, null);
            SyncFromSelectedColor();
            UpdateDisplay();
            return;
        }

        if (!ColorMath.TryParseHex(text, out var a, out var r, out var g, out var b))
            return;

        if (!IsAlphaEnabled)
            a = 255;

        SetCurrentValue(SelectedColorProperty, Color.FromArgb(a, r, g, b));
        SyncFromSelectedColor();
        UpdateDisplay();
    }

    private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing) return;
        _sliderDragging = true;
        try
        {
            ApplyHsvFromSliders();
        }
        finally
        {
            _sliderDragging = false;
        }
    }

    private void ApplyHsvFromSliders()
    {
        if (_hue is null || _saturation is null || _value is null)
            return;

        ColorMath.HsvToRgb(_hue.Value, _saturation.Value / 100d, _value.Value / 100d, out var r, out var g, out var b);
        var a = IsAlphaEnabled && _alpha is not null ? (byte)Math.Round(_alpha.Value) : (byte)255;
        SetCurrentValue(SelectedColorProperty, Color.FromArgb(a, r, g, b));
        UpdateDisplay();
    }

    private static void OnSelectedColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ColorPicker picker) return;
        if (!picker._sliderDragging) picker.SyncFromSelectedColor();
        picker.UpdateDisplay();
        picker.RaiseEvent(new RoutedPropertyChangedEventArgs<Color?>(
            (Color?)e.OldValue, (Color?)e.NewValue, SelectedColorChangedEvent));
    }

    private static void OnIsAlphaEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ColorPicker picker) return;
        picker.UpdateAlphaVisibility();
        picker.UpdateDisplay();
        if (picker.SelectedColor is { } c && !picker.IsAlphaEnabled && c.A != 255)
            picker.SetCurrentValue(SelectedColorProperty, Color.FromArgb(255, c.R, c.G, c.B));
    }

    private void UpdateAlphaVisibility()
    {
        if (_alphaRow is not null)
            _alphaRow.Visibility = IsAlphaEnabled ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SyncFromSelectedColor()
    {
        _syncing = true;
        try
        {
            var color = SelectedColor ?? Colors.Transparent;
            ColorMath.RgbToHsv(color.R, color.G, color.B, out var h, out var s, out var v);
            if (_hue is not null) _hue.Value = h;
            if (_saturation is not null) _saturation.Value = s * 100d;
            if (_value is not null) _value.Value = v * 100d;
            if (_alpha is not null) _alpha.Value = color.A;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void UpdateDisplay()
    {
        if (SelectedColor is { } c)
        {
            DisplayText = ColorMath.ToHex(c.A, c.R, c.G, c.B, IsAlphaEnabled);
            var brush = new SolidColorBrush(c);
            brush.Freeze();
            SelectedBrush = brush;
            if (_swatch is not null) _swatch.Background = brush;
            if (_preview is not null) _preview.Background = brush;
        }
        else
        {
            DisplayText = string.Empty;
            SelectedBrush = Brushes.Transparent;
            if (_swatch is not null) _swatch.Background = Brushes.Transparent;
            if (_preview is not null) _preview.Background = Brushes.Transparent;
        }

        if (_displayTextBox is null) return;
        if (_displayTextBox.Text != DisplayText)
            _displayTextBox.Text = DisplayText;
    }

    private void BuildPresets()
    {
        if (_presets is null) return;
        _presets.Children.Clear();

        void AddSwatch(string tip, Color color)
        {
            var border = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(4),
                BorderBrush = TryFindResource("ControlStrokeBrush") as Brush ?? Brushes.Gray,
                BorderThickness = new Thickness(1),
                Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 6, 6),
                Cursor = Cursors.Hand,
                ToolTip = tip
            };
            border.MouseLeftButtonUp += (_, _) =>
            {
                SetCurrentValue(SelectedColorProperty, color);
                SyncFromSelectedColor();
                UpdateDisplay();
            };
            _presets.Children.Add(border);
        }

        foreach (var key in new[] { "Accent", "Icon", "IconHover", "IconActive", "Danger", "Success", "Warning" })
        {
            if (TryFindResource($"{key}Color") is Color themeColor)
                AddSwatch(key, themeColor);
            else if (TryFindResource($"{key}Brush") is SolidColorBrush themeBrush)
                AddSwatch(key, themeBrush.Color);
        }

        foreach (var (name, hex) in ColorMath.CommonPresets)
        {
            if (ColorMath.TryParseHex(hex, out var a, out var r, out var g, out var b))
                AddSwatch(name, Color.FromArgb(a, r, g, b));
        }
    }
}
