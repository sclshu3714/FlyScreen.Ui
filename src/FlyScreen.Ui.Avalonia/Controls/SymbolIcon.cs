using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using FlyScreen.Ui.Icons;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// Avalonia SymbolIcon。<see cref="IconCode"/>（含用户注入）优先于 <see cref="Symbol"/>。
/// 未设置三态色时跟随主题 Icon / IconHover / IconActive。
/// </summary>
public class SymbolIcon : Control
{
    public static readonly StyledProperty<Symbol> SymbolProperty =
        AvaloniaProperty.Register<SymbolIcon, Symbol>(nameof(Symbol), Symbol.Empty);

    public static readonly StyledProperty<string?> IconCodeProperty =
        AvaloniaProperty.Register<SymbolIcon, string?>(nameof(IconCode));

    public static readonly StyledProperty<double> IconSizeProperty =
        AvaloniaProperty.Register<SymbolIcon, double>(nameof(IconSize), 16);

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<SymbolIcon>();

    public static readonly StyledProperty<IBrush?> HoverForegroundProperty =
        AvaloniaProperty.Register<SymbolIcon, IBrush?>(nameof(HoverForeground));

    public static readonly StyledProperty<IBrush?> ActiveForegroundProperty =
        AvaloniaProperty.Register<SymbolIcon, IBrush?>(nameof(ActiveForeground));

    /// <summary>父容器（导航项/按钮）悬停时置 true，与自身指针悬停合并。</summary>
    public static readonly StyledProperty<bool> IsContainerHoveredProperty =
        AvaloniaProperty.Register<SymbolIcon, bool>(nameof(IsContainerHovered));

    /// <summary>父容器按下时置 true，与自身按下合并。</summary>
    public static readonly StyledProperty<bool> IsContainerPressedProperty =
        AvaloniaProperty.Register<SymbolIcon, bool>(nameof(IsContainerPressed));

    /// <summary>选中态：静止时使用激活色（如导航选中项）。</summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<SymbolIcon, bool>(nameof(IsSelected));

    private Geometry? _geometry;
    private bool _hovered;
    private bool _pressed;
    private Control? _interactionHost;
    private bool _hostPressed;

    public SymbolIcon()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        Width = IconSize;
        Height = IconSize;
        MinWidth = IconSize;
        MinHeight = IconSize;
        ClipToBounds = true;
        PropertyChanged += OnPropChanged;
        AttachedToVisualTree += (_, _) =>
        {
            IconCatalog.Changed -= OnCatalogChanged;
            IconCatalog.Changed += OnCatalogChanged;
            AttachInteractionHost();
            UpdateGeometry();
            InvalidateVisual();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            DetachInteractionHost();
            IconCatalog.Changed -= OnCatalogChanged;
        };
        UpdateGeometry();
    }

    public Symbol Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    /// <summary>图标码；非空时优先于 <see cref="Symbol"/>（支持 <see cref="IconCatalog.Register"/> 注入）。</summary>
    public string? IconCode
    {
        get => GetValue(IconCodeProperty);
        set => SetValue(IconCodeProperty, value);
    }

    public double IconSize
    {
        get => GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>悬停色；为空时回退默认色或主题 IconHover。</summary>
    public IBrush? HoverForeground
    {
        get => GetValue(HoverForegroundProperty);
        set => SetValue(HoverForegroundProperty, value);
    }

    /// <summary>按下/激活色；为空时回退悬停色或主题 IconActive。</summary>
    public IBrush? ActiveForeground
    {
        get => GetValue(ActiveForegroundProperty);
        set => SetValue(ActiveForegroundProperty, value);
    }

    public bool IsContainerHovered
    {
        get => GetValue(IsContainerHoveredProperty);
        set => SetValue(IsContainerHoveredProperty, value);
    }

    public bool IsContainerPressed
    {
        get => GetValue(IsContainerPressedProperty);
        set => SetValue(IsContainerPressedProperty, value);
    }

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    private bool HasForegroundOverride =>
        IsSet(ForegroundProperty) && Foreground is not null;

    private bool HasAnyCustomColor =>
        HasForegroundOverride || HoverForeground is not null || ActiveForeground is not null;

    private void OnCatalogChanged()
    {
        UpdateGeometry();
        InvalidateVisual();
    }

    private void OnPropChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == SymbolProperty || e.Property == IconCodeProperty)
        {
            UpdateGeometry();
            InvalidateVisual();
        }
        else if (e.Property == IconSizeProperty)
        {
            Width = IconSize;
            Height = IconSize;
            MinWidth = IconSize;
            MinHeight = IconSize;
            InvalidateMeasure();
            InvalidateVisual();
        }
        else if (e.Property == ForegroundProperty ||
                 e.Property == HoverForegroundProperty ||
                 e.Property == ActiveForegroundProperty ||
                 e.Property == IsContainerHoveredProperty ||
                 e.Property == IsContainerPressedProperty ||
                 e.Property == IsSelectedProperty)
        {
            InvalidateVisual();
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _hovered = true;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hovered = false;
        _pressed = false;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pressed = true;
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _pressed = false;
        InvalidateVisual();
    }

    internal void RefreshInteractionVisual() => InvalidateVisual();

    private void AttachInteractionHost()
    {
        DetachInteractionHost();
        _interactionHost = FindInteractionHost();
        // Track 宿主由 IconInteraction 单一驱动
        if (_interactionHost is null || IconInteraction.GetTrack(_interactionHost))
            return;

        _interactionHost.PointerEntered += OnHostPointer;
        _interactionHost.PointerExited += OnHostPointerLeave;
        _interactionHost.PointerPressed += OnHostPointerPressed;
        _interactionHost.PointerReleased += OnHostPointerReleased;
        SyncFromInteractionHost();
    }

    private void DetachInteractionHost()
    {
        if (_interactionHost is null)
            return;

        _interactionHost.PointerEntered -= OnHostPointer;
        _interactionHost.PointerExited -= OnHostPointerLeave;
        _interactionHost.PointerPressed -= OnHostPointerPressed;
        _interactionHost.PointerReleased -= OnHostPointerReleased;
        _interactionHost = null;
        _hostPressed = false;
        IsContainerHovered = false;
        IsContainerPressed = false;
    }

    private void OnHostPointer(object? sender, PointerEventArgs e) => SyncFromInteractionHost();

    private void OnHostPointerLeave(object? sender, PointerEventArgs e)
    {
        _hostPressed = false;
        IsContainerHovered = false;
        IsContainerPressed = false;
        IsSelected = _interactionHost is not null && IconInteraction.ResolveSelected(_interactionHost);
        InvalidateVisual();
    }

    private void OnHostPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_interactionHost is not null &&
            e.GetCurrentPoint(_interactionHost).Properties.IsLeftButtonPressed)
            _hostPressed = true;
        SyncFromInteractionHost();
    }

    private void OnHostPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _hostPressed = false;
        SyncFromInteractionHost();
    }

    private void SyncFromInteractionHost()
    {
        if (_interactionHost is null)
            return;

        IsContainerHovered = _interactionHost.IsPointerOver;
        IsContainerPressed = _hostPressed;
        IsSelected = IconInteraction.ResolveSelected(_interactionHost);
        InvalidateVisual();
    }

    private Control? FindInteractionHost()
    {
        foreach (var ancestor in this.GetVisualAncestors().OfType<Control>())
        {
            if (ancestor is SymbolIcon)
                continue;
            if (IconInteraction.IsInteractiveAncestor(ancestor))
                return ancestor;
        }

        return null;
    }

    private void UpdateGeometry()
    {
        var data = ResolvePath();
        _geometry = string.IsNullOrEmpty(data) ? null : Geometry.Parse(data);
    }

    private string ResolvePath()
    {
        if (!string.IsNullOrWhiteSpace(IconCode) && IconCatalog.TryGetPath(IconCode, out var fromCode))
            return fromCode;
        return SymbolGlyph.GetPath(Symbol);
    }

    private IBrush ResolveBrush()
    {
        var themeIcon = ThemeBrush("IconBrush") ?? Brushes.Gray;
        var themeHover = ThemeBrush("IconHoverBrush") ?? themeIcon;
        var themeActive = ThemeBrush("IconActiveBrush") ?? themeHover;

        var pressed = IsContainerPressed || _pressed;
        var hovered = IsContainerHovered || _hovered;
        var selected = IsSelected;

        if (!HasAnyCustomColor)
        {
            if (pressed) return themeActive;
            if (hovered) return themeHover;
            if (selected) return themeActive;
            return themeIcon;
        }

        var def = HasForegroundOverride ? Foreground! : themeIcon;
        if (pressed) return ActiveForeground ?? HoverForeground ?? def;
        if (hovered) return HoverForeground ?? def;
        if (selected) return ActiveForeground ?? def;
        return def;
    }

    private static IBrush? ThemeBrush(string key)
    {
        if (AvaApp.Current?.TryGetResource(key, AvaApp.Current.ActualThemeVariant, out var res) == true &&
            res is IBrush brush)
            return brush;
        return null;
    }

    public override void Render(DrawingContext context)
    {
        if (_geometry is null)
            return;

        const double slot = 24.0;
        var size = IconSize;
        if (size <= 0)
            return;

        var scale = size / slot;
        var matrix = Matrix.CreateScale(scale, scale);
        var brush = ResolveBrush();
        using (context.PushTransform(matrix))
            context.DrawGeometry(brush, null, _geometry);
    }
}
