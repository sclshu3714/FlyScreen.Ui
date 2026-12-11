using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Themes;

namespace FlyScreen.Ui.Controls;

/// <summary>图标元素基类，对标 WPF-UI IconElement。</summary>
public abstract class IconElement : Control
{
}

/// <summary>
/// 基于 Path 的符号图标。可用 <see cref="Symbol"/>（内建）或 <see cref="IconCode"/>（含用户注入的图标码）。
/// <see cref="IconCode"/> 优先；未设时回退 <see cref="Symbol"/>。
/// 颜色：未设 <see cref="Foreground"/> / <see cref="HoverForeground"/> / <see cref="ActiveForeground"/>
/// 时跟随主题 Icon / IconHover / IconActive；任一本地设置后按自定义三态解析。
/// </summary>
public class SymbolIcon : IconElement
{
    static SymbolIcon()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(SymbolIcon),
            new FrameworkPropertyMetadata(typeof(SymbolIcon)));
    }

    public SymbolIcon()
    {
        Loaded += (_, _) =>
        {
            IconCatalog.Changed -= OnCatalogChanged;
            IconCatalog.Changed += OnCatalogChanged;
            ThemeService.Changed -= OnThemeChanged;
            ThemeService.Changed += OnThemeChanged;
            AttachInteractionHost();
            RefreshGeometry();
            RefreshEffectiveForeground();
        };
        Unloaded += (_, _) =>
        {
            DetachInteractionHost();
            IconCatalog.Changed -= OnCatalogChanged;
            ThemeService.Changed -= OnThemeChanged;
        };
    }

    public SymbolIcon(Symbol symbol) : this() => Symbol = symbol;

    public SymbolIcon(string iconCode) : this() => IconCode = iconCode;

    public static readonly DependencyProperty SymbolProperty =
        DependencyProperty.Register(nameof(Symbol), typeof(Symbol), typeof(SymbolIcon),
            new PropertyMetadata(Symbol.Empty, OnGeometrySourceChanged));

    public static readonly DependencyProperty IconCodeProperty =
        DependencyProperty.Register(nameof(IconCode), typeof(string), typeof(SymbolIcon),
            new PropertyMetadata(null, OnGeometrySourceChanged));

    public static readonly DependencyProperty FilledProperty =
        DependencyProperty.Register(nameof(Filled), typeof(bool), typeof(SymbolIcon),
            new PropertyMetadata(false));

    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(Geometry), typeof(SymbolIcon),
            new PropertyMetadata(null));

    public static readonly DependencyProperty HoverForegroundProperty =
        DependencyProperty.Register(nameof(HoverForeground), typeof(Brush), typeof(SymbolIcon),
            new PropertyMetadata(null, OnForegroundStateChanged));

    public static readonly DependencyProperty ActiveForegroundProperty =
        DependencyProperty.Register(nameof(ActiveForeground), typeof(Brush), typeof(SymbolIcon),
            new PropertyMetadata(null, OnForegroundStateChanged));

    /// <summary>父容器（导航项/按钮）悬停时置 true，与自身指针悬停合并。</summary>
    public static readonly DependencyProperty IsContainerHoveredProperty =
        DependencyProperty.Register(nameof(IsContainerHovered), typeof(bool), typeof(SymbolIcon),
            new PropertyMetadata(false, OnForegroundStateChanged));

    /// <summary>父容器按下时置 true，与自身按下合并。</summary>
    public static readonly DependencyProperty IsContainerPressedProperty =
        DependencyProperty.Register(nameof(IsContainerPressed), typeof(bool), typeof(SymbolIcon),
            new PropertyMetadata(false, OnForegroundStateChanged));

    /// <summary>选中态：静止时使用激活色（如导航选中项）。</summary>
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(SymbolIcon),
            new PropertyMetadata(false, OnForegroundStateChanged));

    private static readonly DependencyPropertyKey EffectiveForegroundPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(EffectiveForeground), typeof(Brush), typeof(SymbolIcon),
            new PropertyMetadata(Brushes.Gray));

    public static readonly DependencyProperty EffectiveForegroundProperty =
        EffectiveForegroundPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsPressedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsPressed), typeof(bool), typeof(SymbolIcon),
            new FrameworkPropertyMetadata(false, OnForegroundStateChanged));

    public static readonly DependencyProperty IsPressedProperty =
        IsPressedPropertyKey.DependencyProperty;

    private UIElement? _interactionHost;
    private DependencyPropertyDescriptor? _hostMouseOverDesc;
    private DependencyPropertyDescriptor? _hostPressedDesc;
    private DependencyPropertyDescriptor? _hostSelectedDesc;

    /// <summary>内建符号；当 <see cref="IconCode"/> 为空时生效。</summary>
    public Symbol Symbol
    {
        get => (Symbol)GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    /// <summary>
    /// 图标码（内建如 <c>icon.add</c>，或用户通过 <see cref="IconCatalog.Register"/> 注入的码）。
    /// 非空时优先于 <see cref="Symbol"/>。
    /// </summary>
    public string? IconCode
    {
        get => (string?)GetValue(IconCodeProperty);
        set => SetValue(IconCodeProperty, value);
    }

    public bool Filled
    {
        get => (bool)GetValue(FilledProperty);
        set => SetValue(FilledProperty, value);
    }

    public Geometry? Data
    {
        get => (Geometry?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>悬停色；为空时回退默认色或主题 IconHover。</summary>
    public Brush? HoverForeground
    {
        get => (Brush?)GetValue(HoverForegroundProperty);
        set => SetValue(HoverForegroundProperty, value);
    }

    /// <summary>按下/激活色；为空时回退悬停色或主题 IconActive。</summary>
    public Brush? ActiveForeground
    {
        get => (Brush?)GetValue(ActiveForegroundProperty);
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

    /// <summary>当前实际绘制色（含悬停/激活解析）。</summary>
    public Brush EffectiveForeground => (Brush)GetValue(EffectiveForegroundProperty);

    public bool IsPressed => (bool)GetValue(IsPressedProperty);

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsMouseOverProperty || e.Property == ForegroundProperty)
            RefreshEffectiveForeground();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        CaptureMouse();
        SetValue(IsPressedPropertyKey, true);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (IsMouseCaptured)
            ReleaseMouseCapture();
        SetValue(IsPressedPropertyKey, false);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        SetValue(IsPressedPropertyKey, false);
    }

    private void OnCatalogChanged() => Dispatcher.Invoke(() =>
    {
        RefreshGeometry();
        RefreshEffectiveForeground();
    });

    private void OnThemeChanged(object? sender, ApplicationTheme e) =>
        Dispatcher.Invoke(RefreshEffectiveForeground);

    private static void OnGeometrySourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SymbolIcon icon)
            icon.RefreshGeometry();
    }

    private static void OnForegroundStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SymbolIcon icon)
            icon.RefreshEffectiveForeground();
    }

    private void RefreshGeometry()
    {
        var path = ResolvePath();
        Data = string.IsNullOrEmpty(path) ? null : Geometry.Parse(path);
    }

    private string ResolvePath()
    {
        if (!string.IsNullOrWhiteSpace(IconCode) && IconCatalog.TryGetPath(IconCode, out var fromCode))
            return fromCode;
        return SymbolGlyph.GetPath(Symbol);
    }

    private void RefreshEffectiveForeground()
    {
        SetValue(EffectiveForegroundPropertyKey, ResolveBrush());
    }

    /// <summary>供 <see cref="IconInteraction"/> 在推送容器态后强制刷新。</summary>
    internal void RefreshInteractionVisual() => RefreshEffectiveForeground();

    private void AttachInteractionHost()
    {
        DetachInteractionHost();
        _interactionHost = FindInteractionHost();
        // Track 宿主由 IconInteraction 单一驱动，避免双重订阅导致离开后悬停态残留
        if (_interactionHost is null || IconInteraction.GetTrack(_interactionHost))
            return;

        _interactionHost.MouseEnter += OnHostEnter;
        _interactionHost.MouseLeave += OnHostLeave;
        _interactionHost.PreviewMouseLeftButtonDown += OnHostDown;
        _interactionHost.PreviewMouseLeftButtonUp += OnHostUp;

        _hostMouseOverDesc = DependencyPropertyDescriptor.FromProperty(
            UIElement.IsMouseOverProperty, typeof(UIElement));
        _hostMouseOverDesc?.AddValueChanged(_interactionHost, OnHostPointer);

        if (_interactionHost is ButtonBase)
        {
            _hostPressedDesc = DependencyPropertyDescriptor.FromProperty(
                ButtonBase.IsPressedProperty, typeof(ButtonBase));
            _hostPressedDesc?.AddValueChanged(_interactionHost, OnHostPointer);
        }

        _hostSelectedDesc = ResolveSelectedDescriptor(_interactionHost);
        _hostSelectedDesc?.AddValueChanged(_interactionHost, OnHostPointer);

        SyncFromInteractionHost();
    }

    private static DependencyPropertyDescriptor? ResolveSelectedDescriptor(UIElement host) =>
        host switch
        {
            ListBoxItem => DependencyPropertyDescriptor.FromProperty(
                ListBoxItem.IsSelectedProperty, typeof(ListBoxItem)),
            TreeViewItem => DependencyPropertyDescriptor.FromProperty(
                TreeViewItem.IsSelectedProperty, typeof(TreeViewItem)),
            TabItem => DependencyPropertyDescriptor.FromProperty(
                TabItem.IsSelectedProperty, typeof(TabItem)),
            System.Windows.Controls.ComboBoxItem => DependencyPropertyDescriptor.FromProperty(
                System.Windows.Controls.ComboBoxItem.IsSelectedProperty,
                typeof(System.Windows.Controls.ComboBoxItem)),
            SideNavItem => DependencyPropertyDescriptor.FromProperty(
                SideNavItem.IsSelectedProperty, typeof(SideNavItem)),
            _ => DependencyPropertyDescriptor.FromName(
                "IsSelected", host.GetType(), host.GetType())
        };

    private void DetachInteractionHost()
    {
        if (_interactionHost is null)
            return;

        _interactionHost.MouseEnter -= OnHostEnter;
        _interactionHost.MouseLeave -= OnHostLeave;
        _interactionHost.PreviewMouseLeftButtonDown -= OnHostDown;
        _interactionHost.PreviewMouseLeftButtonUp -= OnHostUp;
        _hostMouseOverDesc?.RemoveValueChanged(_interactionHost, OnHostPointer);
        _hostPressedDesc?.RemoveValueChanged(_interactionHost, OnHostPointer);
        _hostSelectedDesc?.RemoveValueChanged(_interactionHost, OnHostPointer);
        _hostMouseOverDesc = null;
        _hostPressedDesc = null;
        _hostSelectedDesc = null;
        _interactionHost = null;
        IsContainerHovered = false;
        IsContainerPressed = false;
    }

    private void OnHostEnter(object sender, MouseEventArgs e) => SyncFromInteractionHost();

    private void OnHostLeave(object sender, MouseEventArgs e)
    {
        IsContainerHovered = false;
        IsContainerPressed = false;
        IsSelected = _interactionHost is not null && IconInteraction.ResolveSelected(_interactionHost);
        RefreshEffectiveForeground();
    }

    private void OnHostDown(object sender, MouseButtonEventArgs e)
    {
        IsContainerPressed = true;
        RefreshEffectiveForeground();
    }

    private void OnHostUp(object sender, MouseButtonEventArgs e)
    {
        IsContainerPressed = false;
        SyncFromInteractionHost();
    }

    private void OnHostPointer(object? sender, EventArgs e) => SyncFromInteractionHost();

    private void SyncFromInteractionHost()
    {
        if (_interactionHost is null)
            return;

        var hovered = _interactionHost.IsMouseOver;
        var pressed = _interactionHost is ButtonBase button
            ? button.IsPressed
            : hovered && Mouse.LeftButton == MouseButtonState.Pressed;

        IsContainerHovered = hovered;
        IsContainerPressed = pressed;
        IsSelected = IconInteraction.ResolveSelected(_interactionHost);
        RefreshEffectiveForeground();
    }

    private UIElement? FindInteractionHost()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            current = VisualTreeHelper.GetParent(current)
                      ?? LogicalTreeHelper.GetParent(current);
            if (current is null or Window)
                break;
            if (current is SymbolIcon)
                continue;
            if (current is UIElement host && IconInteraction.IsInteractiveAncestor(current))
                return host;
        }

        return null;
    }

    private Brush ResolveBrush()
    {
        var themeIcon = TryFindResource("IconBrush") as Brush ?? Brushes.Gray;
        var themeHover = TryFindResource("IconHoverBrush") as Brush ?? themeIcon;
        var themeActive = TryFindResource("IconActiveBrush") as Brush ?? themeHover;

        // 样式默认 Foreground 不算自定义；仅本地显式设置才走自定义三态
        var fgSource = DependencyPropertyHelper.GetValueSource(this, ForegroundProperty);
        var hasLocalFg = fgSource.BaseValueSource == BaseValueSource.Local;
        var hoverBrush = HoverForeground;
        var activeBrush = ActiveForeground;
        var anyCustom = hasLocalFg || hoverBrush is not null || activeBrush is not null;

        var pressed = IsContainerPressed || IsPressed;
        var hovered = IsContainerHovered || IsMouseOver;
        var selected = IsSelected;

        if (!anyCustom)
        {
            if (pressed) return themeActive;
            if (hovered) return themeHover;
            if (selected) return themeActive;
            return themeIcon;
        }

        var def = hasLocalFg ? Foreground : themeIcon;
        if (pressed) return activeBrush ?? hoverBrush ?? def;
        if (hovered) return hoverBrush ?? def;
        if (selected) return activeBrush ?? def;
        return def;
    }
}

/// <summary>
/// Markup：<c>Icon="{ui:SymbolIcon Home}"</c> 或 <c>Icon="{ui:SymbolIcon IconCode=icon.app.logo}"</c>。
/// </summary>
public sealed class SymbolIconExtension : System.Windows.Markup.MarkupExtension
{
    public SymbolIconExtension() { }

    public SymbolIconExtension(Symbol symbol) => Symbol = symbol;

    public SymbolIconExtension(string iconCode) => IconCode = iconCode;

    public Symbol Symbol { get; set; }

    public string? IconCode { get; set; }

    public double FontSize { get; set; } = 16;

    public Brush? Foreground { get; set; }

    public Brush? HoverForeground { get; set; }

    public Brush? ActiveForeground { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var icon = new SymbolIcon { FontSize = FontSize };
        if (!string.IsNullOrWhiteSpace(IconCode))
            icon.IconCode = IconCode;
        else
            icon.Symbol = Symbol;
        if (Foreground is not null)
            icon.Foreground = Foreground;
        if (HoverForeground is not null)
            icon.HoverForeground = HoverForeground;
        if (ActiveForeground is not null)
            icon.ActiveForeground = ActiveForeground;
        return icon;
    }
}
