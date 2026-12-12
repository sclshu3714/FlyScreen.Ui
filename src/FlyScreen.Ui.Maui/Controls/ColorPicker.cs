using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>颜色选择器：色块 + 十六进制 + Flyout HSV / 透明度 / 预设。</summary>
public class ColorPicker : Border
{
    public static readonly BindableProperty SelectedColorProperty =
        BindableProperty.Create(nameof(SelectedColor), typeof(Color), typeof(ColorPicker), null,
            BindingMode.TwoWay, propertyChanged: (b, _, _) => ((ColorPicker)b).OnSelectedColorChanged());

    public static readonly BindableProperty IsAlphaEnabledProperty =
        BindableProperty.Create(nameof(IsAlphaEnabled), typeof(bool), typeof(ColorPicker), false,
            propertyChanged: (b, _, _) => ((ColorPicker)b).OnAlphaEnabledChanged());

    public static readonly BindableProperty IsDropDownOpenProperty =
        BindableProperty.Create(nameof(IsDropDownOpen), typeof(bool), typeof(ColorPicker), false,
            BindingMode.TwoWay, propertyChanged: (b, _, n) => ((ColorPicker)b).OnDropDownOpenChanged((bool)n));

    public static readonly BindableProperty PlaceholderTextProperty =
        BindableProperty.Create(nameof(PlaceholderText), typeof(string), typeof(ColorPicker), "#RRGGBB",
            propertyChanged: (b, _, n) => ((ColorPicker)b)._entry.Placeholder = n as string ?? "");

    public static readonly BindableProperty DisplayTextProperty =
        BindableProperty.Create(nameof(DisplayText), typeof(string), typeof(ColorPicker), string.Empty);

    public static readonly BindableProperty CornerRadiusProperty =
        BindableProperty.Create(nameof(CornerRadius), typeof(CornerRadius), typeof(ColorPicker),
            new CornerRadius(6), propertyChanged: (b, _, n) =>
                ((ColorPicker)b).StrokeShape = new RoundRectangle { CornerRadius = (CornerRadius)n });

    private readonly BoxView _swatch = new()
    {
        WidthRequest = 18,
        HeightRequest = 18,
        CornerRadius = 4,
        VerticalOptions = LayoutOptions.Center
    };
    private readonly BoxView _preview = new()
    {
        HeightRequest = 36,
        CornerRadius = 6
    };
    private readonly Entry _entry;
    private readonly Border _chevronButton;
    private readonly Slider _hue = new() { Minimum = 0, Maximum = 359 };
    private readonly Slider _saturation = new() { Minimum = 0, Maximum = 100 };
    private readonly Slider _value = new() { Minimum = 0, Maximum = 100 };
    private readonly Slider _alpha = new() { Minimum = 0, Maximum = 255 };
    private readonly VerticalStackLayout _alphaRow = new() { Spacing = 4 };
    private readonly FlexLayout _presets = new()
    {
        Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
        Direction = Microsoft.Maui.Layouts.FlexDirection.Row
    };
    private readonly Flyout _flyout = new()
    {
        Placement = FlyoutPlacementMode.Bottom,
        Padding = new Thickness(12)
    };
    private bool _syncing;
    private bool _hovered;
    private bool _sliderDragging;

    public ColorPicker()
    {
        HeightRequest = 32;
        MinimumHeightRequest = 32;
        MinimumWidthRequest = 160;
        Padding = new Thickness(6, 0, 4, 0);
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6) };

        _entry = FlyInput.Configure(new Entry
        {
            Placeholder = PlaceholderText,
            ReturnType = ReturnType.Done,
            FontSize = 13
        });
        _entry.StyleClass = ["FlyBare"];
        FlyInputChrome.StripNativeChrome(_entry);
        _entry.Completed += (_, _) => CommitText();
        _entry.Unfocused += (_, _) => CommitText();

        var chevron = new SymbolIcon(Symbol.ChevronDown) { IconSize = 14 };
        _chevronButton = new Border
        {
            WidthRequest = 28,
            HeightRequest = 28,
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            VerticalOptions = LayoutOptions.Center,
            Content = chevron
        };
        chevron.HorizontalOptions = LayoutOptions.Center;
        chevron.VerticalOptions = LayoutOptions.Center;
        var chevronTap = new TapGestureRecognizer();
        chevronTap.Tapped += (_, _) => IsDropDownOpen = !IsDropDownOpen;
        _chevronButton.GestureRecognizers.Add(chevronTap);

        _hue.ValueChanged += OnSliderChanged;
        _saturation.ValueChanged += OnSliderChanged;
        _value.ValueChanged += OnSliderChanged;
        _alpha.ValueChanged += OnSliderChanged;

        _hue.TrackTransparent = true;
        var hueTrack = new BoxView
        {
            HeightRequest = 8,
            CornerRadius = 4,
            VerticalOptions = LayoutOptions.Center,
            Background = CreateHueBrush()
        };
        var hueRow = new Grid
        {
            Children = { hueTrack, _hue }
        };

        _alphaRow.Add(MakeLabel("透明度"));
        _alphaRow.Add(_alpha);
        _alphaRow.IsVisible = false;

        var flyoutBody = new VerticalStackLayout
        {
            Spacing = 6,
            WidthRequest = 260,
            Children =
            {
                _preview,
                MakeLabel("色相"),
                hueRow,
                MakeLabel("饱和度"),
                _saturation,
                MakeLabel("亮度"),
                _value,
                _alphaRow,
                MakeLabel("预设"),
                _presets
            }
        };
        _flyout.PlacementTarget = this;
        _flyout.Content = flyoutBody;
        _flyout.Closed += (_, _) =>
        {
            if (IsDropDownOpen)
                IsDropDownOpen = false;
        };

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 0
        };
        var swatchHost = new Border
        {
            WidthRequest = 18,
            HeightRequest = 18,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 8, 0),
            Content = _swatch
        };
        row.Add(swatchHost, 0);
        row.Add(_entry, 1);
        row.Add(_chevronButton, 2);
        Content = row;

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => ApplyChrome(hovered: true);
        pointer.PointerExited += (_, _) => ApplyChrome(hovered: false);
        GestureRecognizers.Add(pointer);

        ThemeService.Changed += (_, _) =>
        {
            ApplyTheme();
            BuildPresets();
        };
        ApplyTheme();
        BuildPresets();
        SyncFromSelectedColor();
        UpdateDisplay();
    }

    public Color? SelectedColor
    {
        get => (Color?)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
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

    private void OnSelectedColorChanged()
    {
        if (!_sliderDragging) SyncFromSelectedColor();
        UpdateDisplay();
    }

    private void OnAlphaEnabledChanged()
    {
        _alphaRow.IsVisible = IsAlphaEnabled;
        UpdateDisplay();
        if (SelectedColor is { } c && !IsAlphaEnabled && c.Alpha < 1f)
            SelectedColor = Color.FromRgba(c.Red, c.Green, c.Blue, 1f);
    }

    private void OnDropDownOpenChanged(bool open) => _flyout.IsOpen = open;

    private void OnSliderChanged(object? sender, ValueChangedEventArgs e)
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
        ColorMath.HsvToRgb(_hue.Value, _saturation.Value / 100d, _value.Value / 100d, out var r, out var g, out var b);
        var a = IsAlphaEnabled ? (byte)Math.Round(_alpha.Value) : (byte)255;
        SelectedColor = Color.FromRgba(r, g, b, a);
        UpdateDisplay();
    }

    private void CommitText()
    {
        var text = _entry.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(text))
        {
            SelectedColor = null;
            SyncFromSelectedColor();
            UpdateDisplay();
            return;
        }

        if (!ColorMath.TryParseHex(text, out var a, out var r, out var g, out var b))
            return;

        if (!IsAlphaEnabled)
            a = 255;

        SelectedColor = Color.FromRgba(r, g, b, a);
        SyncFromSelectedColor();
        UpdateDisplay();
    }

    private void SyncFromSelectedColor()
    {
        _syncing = true;
        try
        {
            var color = SelectedColor ?? Colors.Transparent;
            var r = (byte)Math.Round(color.Red * 255);
            var g = (byte)Math.Round(color.Green * 255);
            var b = (byte)Math.Round(color.Blue * 255);
            var a = (byte)Math.Round(color.Alpha * 255);
            ColorMath.RgbToHsv(r, g, b, out var h, out var s, out var v);
            _hue.Value = h;
            _saturation.Value = s * 100d;
            _value.Value = v * 100d;
            _alpha.Value = a;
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
            var r = (byte)Math.Round(c.Red * 255);
            var g = (byte)Math.Round(c.Green * 255);
            var b = (byte)Math.Round(c.Blue * 255);
            var a = (byte)Math.Round(c.Alpha * 255);
            DisplayText = ColorMath.ToHex(a, r, g, b, IsAlphaEnabled);
            _swatch.Color = c;
            _preview.Color = c;
        }
        else
        {
            DisplayText = string.Empty;
            _swatch.Color = Colors.Transparent;
            _preview.Color = Colors.Transparent;
        }

        if (_entry.Text != DisplayText)
            _entry.Text = DisplayText;
    }

    private void BuildPresets()
    {
        _presets.Children.Clear();
        var stroke = ThemeColors.Get("ControlStroke", Colors.Gray);

        void Add(string tip, Color color)
        {
            var chip = new Border
            {
                WidthRequest = 22,
                HeightRequest = 22,
                StrokeThickness = 1,
                Stroke = stroke,
                StrokeShape = new RoundRectangle { CornerRadius = 4 },
                BackgroundColor = color,
                Margin = new Thickness(0, 0, 6, 6)
            };
            SemanticProperties.SetDescription(chip, tip);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                SelectedColor = color;
                SyncFromSelectedColor();
                UpdateDisplay();
            };
            chip.GestureRecognizers.Add(tap);
            _presets.Children.Add(chip);
        }

        foreach (var key in new[] { "Accent", "Icon", "IconHover", "IconActive", "Danger", "Success", "Warning" })
            Add(key, ThemeColors.Get(key, Colors.Gray));

        foreach (var (name, hex) in ColorMath.CommonPresets)
        {
            if (ColorMath.TryParseHex(hex, out var a, out var r, out var g, out var b))
                Add(name, Color.FromRgba(r, g, b, a));
        }
    }

    private void ApplyTheme()
    {
        BackgroundColor = ThemeColors.Get("ControlFill", Colors.White);
        Stroke = ThemeColors.Get("ControlStroke", Colors.Gray);
        if (Content is Grid grid && grid.Children.Count > 0 && grid.Children[0] is Border swatchHost)
            swatchHost.Stroke = Stroke;
        ApplyChrome(_hovered);
    }

    private void ApplyChrome(bool hovered)
    {
        _hovered = hovered;
        Stroke = ThemeColors.Get(hovered ? "Accent" : "ControlStroke", Colors.Gray);
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        FontSize = 11,
        TextColor = ThemeColors.Get("TextSecondary", Colors.Gray)
    };

    private static LinearGradientBrush CreateHueBrush() => new()
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(1, 0),
        GradientStops =
        {
            new GradientStop(Color.FromArgb("#FFFF0000"), 0f),
            new GradientStop(Color.FromArgb("#FFFFFF00"), 0.17f),
            new GradientStop(Color.FromArgb("#FF00FF00"), 0.33f),
            new GradientStop(Color.FromArgb("#FF00FFFF"), 0.5f),
            new GradientStop(Color.FromArgb("#FF0000FF"), 0.67f),
            new GradientStop(Color.FromArgb("#FFFF00FF"), 0.83f),
            new GradientStop(Color.FromArgb("#FFFF0000"), 1f)
        }
    };
}
