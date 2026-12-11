using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;
using MauiPath = Microsoft.Maui.Controls.Shapes.Path;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 基于 Path 的符号图标。<see cref="IconCode"/>（含用户注入）优先于 <see cref="Symbol"/>。
/// 未设置三态色时跟随主题 Icon / IconHover / IconActive。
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
        BindableProperty.Create(nameof(Foreground), typeof(Color), typeof(SymbolIcon), null,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateFill());

    public static readonly BindableProperty HoverForegroundProperty =
        BindableProperty.Create(nameof(HoverForeground), typeof(Color), typeof(SymbolIcon), null,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateFill());

    public static readonly BindableProperty ActiveForegroundProperty =
        BindableProperty.Create(nameof(ActiveForeground), typeof(Color), typeof(SymbolIcon), null,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateFill());

    /// <summary>父容器（导航项/按钮）悬停时置 true，与自身指针悬停合并。</summary>
    public static readonly BindableProperty IsContainerHoveredProperty =
        BindableProperty.Create(nameof(IsContainerHovered), typeof(bool), typeof(SymbolIcon), false,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateFill());

    /// <summary>父容器按下时置 true，与自身按下合并。</summary>
    public static readonly BindableProperty IsContainerPressedProperty =
        BindableProperty.Create(nameof(IsContainerPressed), typeof(bool), typeof(SymbolIcon), false,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateFill());

    /// <summary>选中态：静止时使用激活色（如导航选中项）。</summary>
    public static readonly BindableProperty IsSelectedProperty =
        BindableProperty.Create(nameof(IsSelected), typeof(bool), typeof(SymbolIcon), false,
            propertyChanged: (b, _, _) => ((SymbolIcon)b).UpdateFill());

    private readonly MauiPath _path = new() { Aspect = Stretch.Uniform };
    private bool _hovered;
    private bool _pressed;
    private VisualElement? _interactionHost;
    private PointerGestureRecognizer? _hostPointer;
    private bool _hostHovered;
    private bool _hostPressed;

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
        Loaded += (_, _) => AttachInteractionHost();
        Unloaded += (_, _) =>
        {
            DetachInteractionHost();
            IconCatalog.Changed -= OnCatalogChanged;
        };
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

    /// <summary>悬停色；为空时回退默认色或主题 IconHover。</summary>
    public Color? HoverForeground
    {
        get => (Color?)GetValue(HoverForegroundProperty);
        set => SetValue(HoverForegroundProperty, value);
    }

    /// <summary>按下/激活色；为空时回退悬停色或主题 IconActive。</summary>
    public Color? ActiveForeground
    {
        get => (Color?)GetValue(ActiveForegroundProperty);
        set => SetValue(ActiveForegroundProperty, value);
    }

    public bool IsContainerHovered
    {
        get => (bool)GetValue(IsContainerHoveredProperty);
        set => SetValue(IsContainerHoveredProperty, value);
    }

    public bool IsContainerPressed
    {
        get => (bool)GetValue(IsContainerPressedProperty);
        set => SetValue(IsContainerPressedProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    private void OnCatalogChanged() => MainThread.BeginInvokeOnMainThread(UpdateData);

    internal void RefreshInteractionVisual() => UpdateFill();

    private void AttachInteractionHost()
    {
        DetachInteractionHost();
        _interactionHost = FindInteractionHost();
        // Track 宿主由 IconInteraction 单一驱动
        if (_interactionHost is not View hostView || IconInteraction.GetTrack(_interactionHost))
            return;

        _hostPointer = new PointerGestureRecognizer();
        _hostPointer.PointerEntered += OnHostEnter;
        _hostPointer.PointerExited += OnHostLeave;
        _hostPointer.PointerPressed += OnHostDown;
        _hostPointer.PointerReleased += OnHostUp;
        if (!hostView.GestureRecognizers.Contains(_hostPointer))
            hostView.GestureRecognizers.Add(_hostPointer);
        SyncFromInteractionHost();
    }

    private void DetachInteractionHost()
    {
        if (_interactionHost is View hostView && _hostPointer is not null)
        {
            _hostPointer.PointerEntered -= OnHostEnter;
            _hostPointer.PointerExited -= OnHostLeave;
            _hostPointer.PointerPressed -= OnHostDown;
            _hostPointer.PointerReleased -= OnHostUp;
            hostView.GestureRecognizers.Remove(_hostPointer);
        }

        _hostPointer = null;
        _interactionHost = null;
        _hostHovered = false;
        _hostPressed = false;
        IsContainerHovered = false;
        IsContainerPressed = false;
    }

    private void OnHostEnter(object? sender, PointerEventArgs e)
    {
        _hostHovered = true;
        SyncFromInteractionHost();
    }

    private void OnHostLeave(object? sender, PointerEventArgs e)
    {
        _hostHovered = false;
        _hostPressed = false;
        IsContainerHovered = false;
        IsContainerPressed = false;
        IsSelected = _interactionHost is not null && IconInteraction.ResolveSelected(_interactionHost);
        UpdateFill();
    }

    private void OnHostDown(object? sender, PointerEventArgs e)
    {
        _hostPressed = true;
        SyncFromInteractionHost();
    }

    private void OnHostUp(object? sender, PointerEventArgs e)
    {
        _hostPressed = false;
        SyncFromInteractionHost();
    }

    private void SyncFromInteractionHost()
    {
        if (_interactionHost is null)
            return;

        IsContainerHovered = _hostHovered;
        IsContainerPressed = _hostPressed;
        IsSelected = IconInteraction.ResolveSelected(_interactionHost);
        UpdateFill();
    }

    private VisualElement? FindInteractionHost()
    {
        for (Element? current = Parent; current is not null; current = current.Parent)
        {
            if (current is SymbolIcon)
                continue;
            if (current is VisualElement host && IconInteraction.IsInteractiveAncestor(current))
                return host;
        }

        return null;
    }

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
        var themeIcon = ThemeColors.Get("Icon", ThemeColors.Get("TextSecondary", Colors.Gray));
        var themeHover = ThemeColors.Get("IconHover", themeIcon);
        var themeActive = ThemeColors.Get("IconActive", themeHover);

        var def = Foreground;
        var hover = HoverForeground;
        var active = ActiveForeground;
        var anyCustom = def is not null || hover is not null || active is not null;
        var pressed = IsContainerPressed || _hostPressed || _pressed;
        var hovered = IsContainerHovered || _hostHovered || _hovered;
        var selected = IsSelected;

        if (!anyCustom)
        {
            if (pressed) _path.Fill = themeActive;
            else if (hovered) _path.Fill = themeHover;
            else if (selected) _path.Fill = themeActive;
            else _path.Fill = themeIcon;
            return;
        }

        var fallback = def ?? themeIcon;
        if (pressed)
            _path.Fill = active ?? hover ?? fallback;
        else if (hovered)
            _path.Fill = hover ?? fallback;
        else if (selected)
            _path.Fill = active ?? fallback;
        else
            _path.Fill = fallback;
    }
}
