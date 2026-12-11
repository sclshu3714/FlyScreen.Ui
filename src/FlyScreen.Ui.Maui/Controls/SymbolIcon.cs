using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;
using MauiPath = Microsoft.Maui.Controls.Shapes.Path;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 基于 Path 的符号图标。<see cref="IconCode"/>（含用户注入）优先于 <see cref="Symbol"/>。
/// <see cref="Foreground"/> 为空时跟随主题 Icon / IconHover / IconActive。
/// </summary>
public class SymbolIcon : ContentView
{
    public static readonly BindableProperty SymbolProperty =
        BindableProperty.Create(nameof(Symbol), typeof(Symbol), typeof(SymbolIcon), Symbol.Empty,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateData());

    public static readonly BindableProperty IconCodeProperty =
        BindableProperty.Create(nameof(IconCode), typeof(string), typeof(SymbolIcon), null,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateData());

    public static readonly BindableProperty IconSizeProperty =
        BindableProperty.Create(nameof(IconSize), typeof(double), typeof(SymbolIcon), 16d,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateSize());

    public static readonly BindableProperty ForegroundProperty =
        BindableProperty.Create(nameof(Foreground), typeof(Color), typeof(SymbolIcon),
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateFill());

    private readonly MauiPath _path = new() { Aspect = Stretch.Uniform };
    private bool _hovered;
    private bool _pressed;

    public SymbolIcon()
    {
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
        Content = _path;
        UpdateSize();
        FlyVisuals.TrackTheme(this, UpdateFill);
        IconCatalog.Changed += OnCatalogChanged;

        var enter = new PointerGestureRecognizer();
        enter.PointerEntered += (_, _) =>
        {
            _hovered = true;
            UpdateFill();
        };
        enter.PointerExited += (_, _) =>
        {
            _hovered = false;
            _pressed = false;
            UpdateFill();
        };
        enter.PointerPressed += (_, _) =>
        {
            _pressed = true;
            UpdateFill();
        };
        enter.PointerReleased += (_, _) =>
        {
            _pressed = false;
            UpdateFill();
        };
        GestureRecognizers.Add(enter);
        Unloaded += (_, _) => IconCatalog.Changed -= OnCatalogChanged;
    }

    public SymbolIcon(Symbol symbol) : this() => Symbol = symbol;

    public SymbolIcon(string iconCode) : this() => IconCode = iconCode;

    public Symbol Symbol
    {
        get => (Symbol)GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    /// <summary>图标码；非空时优先于 <see cref="Symbol"/>。</summary>
    public string? IconCode
    {
        get => (string?)GetValue(IconCodeProperty);
        set => SetValue(IconCodeProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public Color? Foreground
    {
        get => (Color?)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    private void OnCatalogChanged() => MainThread.BeginInvokeOnMainThread(UpdateData);

    private void UpdateData()
    {
        var data = ResolvePath();
        _path.Data = string.IsNullOrEmpty(data)
            ? null
            : (Geometry?)new PathGeometryConverter().ConvertFromInvariantString(data);
    }

    private string ResolvePath()
    {
        if (!string.IsNullOrWhiteSpace(IconCode) && IconCatalog.TryGetPath(IconCode, out var fromCode))
            return fromCode;
        return SymbolGlyph.GetPath(Symbol);
    }

    private void UpdateSize()
    {
        WidthRequest = IconSize;
        HeightRequest = IconSize;
        _path.WidthRequest = IconSize;
        _path.HeightRequest = IconSize;
    }

    private void UpdateFill()
    {
        if (Foreground is { } local)
        {
            _path.Fill = local;
            return;
        }

        var key = _pressed ? "IconActive" : _hovered ? "IconHover" : "Icon";
        _path.Fill = ThemeColors.Get(key, ThemeColors.Get("TextSecondary", Colors.Gray));
    }
}
