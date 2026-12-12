using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>颜色选择器：色块 + 十六进制 + 下拉 HSV / 透明度 / 预设。</summary>
public class ColorPicker : Border
{
    public static readonly StyledProperty<Color?> SelectedColorProperty =
        AvaloniaProperty.Register<ColorPicker, Color?>(nameof(SelectedColor), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsAlphaEnabledProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsAlphaEnabled));

    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<ColorPicker, bool>(nameof(IsDropDownOpen), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> PlaceholderTextProperty =
        AvaloniaProperty.Register<ColorPicker, string>(nameof(PlaceholderText), "#RRGGBB");

    public static readonly DirectProperty<ColorPicker, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<ColorPicker, string>(nameof(DisplayText), o => o.DisplayText);

    public static readonly DirectProperty<ColorPicker, IBrush> SelectedBrushProperty =
        AvaloniaProperty.RegisterDirect<ColorPicker, IBrush>(nameof(SelectedBrush), o => o.SelectedBrush);

    private readonly Border _swatch = new()
    {
        Width = 18,
        Height = 18,
        CornerRadius = new CornerRadius(4),
        BorderThickness = new Thickness(1),
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, 8, 0)
    };
    private readonly Border _preview = new()
    {
        Height = 36,
        CornerRadius = new CornerRadius(6),
        BorderThickness = new Thickness(1),
        Margin = new Thickness(0, 0, 0, 10)
    };
    private readonly global::Avalonia.Controls.TextBox _box;
    private readonly Popup _popup;
    private readonly Slider _hue = new() { Minimum = 0, Maximum = 359 };
    private readonly Slider _saturation = new() { Minimum = 0, Maximum = 100 };
    private readonly Slider _value = new() { Minimum = 0, Maximum = 100 };
    private readonly Slider _alpha = new() { Minimum = 0, Maximum = 255 };
    private readonly StackPanel _alphaRow = new();
    private readonly WrapPanel _presets = new();
    private bool _syncing;
    private bool _sliderDragging;
    private string _displayText = string.Empty;
    private IBrush _selectedBrush = Brushes.Transparent;

    public ColorPicker()
    {
        MinHeight = 32;
        Height = 32;
        MinWidth = 160;
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(1);
        Padding = new Thickness(6, 0, 4, 0);

        _box = new global::Avalonia.Controls.TextBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            MinHeight = 0,
            Watermark = PlaceholderText
        };
        try { _box.Theme = FlyBareTextBox.CreateTheme(); } catch { /* optional */ }
        _box.LostFocus += (_, _) => CommitText();
        _box.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            CommitText();
            e.Handled = true;
        };

        var iconBtn = new Border
        {
            Width = 28,
            Height = 28,
            Padding = new Thickness(4),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(4),
            Child = new SymbolIcon { Symbol = Symbol.ChevronDown, IconSize = 14 }
        };
        iconBtn.PointerReleased += (_, _) => IsDropDownOpen = !IsDropDownOpen;

        _hue.Background = CreateHueBrush();
        _hue.SelectionBrush = Brushes.Transparent;
        _hue.PropertyChanged += OnSliderPropertyChanged;
        _saturation.PropertyChanged += OnSliderPropertyChanged;
        _value.PropertyChanged += OnSliderPropertyChanged;
        _alpha.PropertyChanged += OnSliderPropertyChanged;

        _alphaRow.Children.Add(MakeLabel("透明度"));
        _alphaRow.Children.Add(_alpha);
        _alphaRow.IsVisible = false;

        var flyoutBody = new StackPanel
        {
            Spacing = 0,
            Children =
            {
                _preview,
                MakeLabel("色相"),
                _hue,
                MakeLabel("饱和度"),
                _saturation,
                MakeLabel("亮度"),
                _value,
                _alphaRow,
                MakeLabel("预设"),
                _presets
            }
        };
        var flyout = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 4, 0, 0),
            Width = 260,
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.Parse("#D1D5DB")),
            Child = flyoutBody
        };
        _popup = new Popup
        {
            Placement = PlacementMode.Bottom,
            PlacementTarget = this,
            IsLightDismissEnabled = true,
            Child = flyout
        };
        _popup.Bind(Popup.IsOpenProperty, this.GetObservable(IsDropDownOpenProperty));

        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        row.Children.Add(_swatch);
        Grid.SetColumn(_box, 1);
        row.Children.Add(_box);
        Grid.SetColumn(iconBtn, 2);
        row.Children.Add(iconBtn);

        var root = new Panel();
        root.Children.Add(row);
        root.Children.Add(_popup);
        Child = root;

        FlyTheme.Track(this, ApplyTheme);
        ApplyTheme();
        BuildPresets();
        SyncFromSelectedColor();
        RefreshText();
    }

    public Color? SelectedColor
    {
        get => GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public bool IsAlphaEnabled
    {
        get => GetValue(IsAlphaEnabledProperty);
        set => SetValue(IsAlphaEnabledProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public string DisplayText
    {
        get => _displayText;
        private set => SetAndRaise(DisplayTextProperty, ref _displayText, value);
    }

    public IBrush SelectedBrush
    {
        get => _selectedBrush;
        private set => SetAndRaise(SelectedBrushProperty, ref _selectedBrush, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedColorProperty)
        {
            if (!_sliderDragging) SyncFromSelectedColor();
            RefreshText();
        }
        else if (change.Property == IsAlphaEnabledProperty)
        {
            _alphaRow.IsVisible = IsAlphaEnabled;
            RefreshText();
            if (SelectedColor is { } c && !IsAlphaEnabled && c.A != 255)
                SelectedColor = Color.FromArgb(255, c.R, c.G, c.B);
        }
        else if (change.Property == PlaceholderTextProperty)
        {
            _box.Watermark = PlaceholderText;
        }
    }

    private void OnSliderPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_syncing || e.Property != RangeBase.ValueProperty) return;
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
        SelectedColor = Color.FromArgb(a, r, g, b);
        RefreshText();
    }

    private void CommitText()
    {
        var text = _box.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(text))
        {
            SelectedColor = null;
            SyncFromSelectedColor();
            RefreshText();
            return;
        }

        if (!ColorMath.TryParseHex(text, out var a, out var r, out var g, out var b))
            return;

        if (!IsAlphaEnabled)
            a = 255;

        SelectedColor = Color.FromArgb(a, r, g, b);
        SyncFromSelectedColor();
        RefreshText();
    }

    private void SyncFromSelectedColor()
    {
        _syncing = true;
        try
        {
            var color = SelectedColor ?? Colors.Transparent;
            ColorMath.RgbToHsv(color.R, color.G, color.B, out var h, out var s, out var v);
            _hue.Value = h;
            _saturation.Value = s * 100d;
            _value.Value = v * 100d;
            _alpha.Value = color.A;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void RefreshText()
    {
        if (SelectedColor is { } c)
        {
            DisplayText = ColorMath.ToHex(c.A, c.R, c.G, c.B, IsAlphaEnabled);
            SelectedBrush = new SolidColorBrush(c);
            _swatch.Background = SelectedBrush;
            _preview.Background = SelectedBrush;
        }
        else
        {
            DisplayText = string.Empty;
            SelectedBrush = Brushes.Transparent;
            _swatch.Background = Brushes.Transparent;
            _preview.Background = Brushes.Transparent;
        }

        if (_box.Text != DisplayText)
            _box.Text = DisplayText;
    }

    private void BuildPresets()
    {
        _presets.Children.Clear();
        var stroke = TryBrush("ControlStrokeBrush") ?? Brushes.Gray;

        void Add(string tip, Color color)
        {
            var border = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                BorderBrush = stroke,
                Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 6, 6),
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            ToolTip.SetTip(border, tip);
            border.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(border).Properties.IsLeftButtonPressed) return;
                SelectedColor = color;
                SyncFromSelectedColor();
                RefreshText();
                e.Handled = true;
            };
            _presets.Children.Add(border);
        }

        foreach (var key in new[] { "Accent", "Icon", "IconHover", "IconActive", "Danger", "Success", "Warning" })
        {
            if (TryColor(key) is { } themeColor)
                Add(key, themeColor);
        }

        foreach (var (name, hex) in ColorMath.CommonPresets)
        {
            if (ColorMath.TryParseHex(hex, out var a, out var r, out var g, out var b2))
                Add(name, Color.FromArgb(a, r, g, b2));
        }
    }

    private void ApplyTheme()
    {
        Background = TryBrush("ControlFillBrush") ?? new SolidColorBrush(Colors.White);
        BorderBrush = TryBrush("ControlStrokeBrush") ?? new SolidColorBrush(Color.Parse("#D1D5DB"));
        _swatch.BorderBrush = BorderBrush;
        _preview.BorderBrush = BorderBrush;
        if (_popup.Child is Border flyout)
        {
            flyout.Background = TryBrush("PopupBackgroundBrush") ?? TryBrush("ControlFillBrush") ?? new SolidColorBrush(Colors.White);
            flyout.BorderBrush = TryBrush("ControlStrokeBrush") ?? new SolidColorBrush(Color.Parse("#D1D5DB"));
        }

        BuildPresets();
    }

    private IBrush? TryBrush(string key)
    {
        if (TryGetResource(key, ActualThemeVariant, out var v) && v is IBrush brush) return brush;
        if (global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var app) == true
            && app is IBrush appBrush) return appBrush;
        return null;
    }

    private Color? TryColor(string key)
    {
        if (TryGetResource($"{key}Brush", ActualThemeVariant, out var brush) && brush is SolidColorBrush scb)
            return scb.Color;
        if (TryGetResource(key, ActualThemeVariant, out var raw) && raw is SolidColorBrush rawBrush)
            return rawBrush.Color;
        if (TryGetResource(key, ActualThemeVariant, out var colorObj) && colorObj is Color c)
            return c;
        return null;
    }

    private static TextBlock MakeLabel(string text) => new()
    {
        Text = text,
        FontSize = 11,
        Margin = new Thickness(0, 0, 0, 4),
        Opacity = 0.75
    };

    private static IBrush CreateHueBrush() => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.Parse("#FFFF0000"), 0),
            new GradientStop(Color.Parse("#FFFFFF00"), 0.17),
            new GradientStop(Color.Parse("#FF00FF00"), 0.33),
            new GradientStop(Color.Parse("#FF00FFFF"), 0.5),
            new GradientStop(Color.Parse("#FF0000FF"), 0.67),
            new GradientStop(Color.Parse("#FFFF00FF"), 0.83),
            new GradientStop(Color.Parse("#FFFF0000"), 1)
        }
    };
}
