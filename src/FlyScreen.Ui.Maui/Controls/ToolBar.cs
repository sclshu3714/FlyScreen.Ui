using System.Collections.ObjectModel;
using System.Collections.Specialized;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

public enum ToolBarDisplayMode
{
    IconAndText,
    IconOnly,
    Auto
}

public enum ToolBarItemDock
{
    Left,
    Right
}

/// <summary>工具条项：图标、文字、命令和左右停靠 API 与 WPF 对齐。</summary>
public class ToolBarItem : Button
{
    public static readonly BindableProperty HeaderProperty =
        BindableProperty.Create(nameof(Header), typeof(object), typeof(ToolBarItem), null,
            propertyChanged: OnHeaderChanged);

    private static void OnHeaderChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var item = (ToolBarItem)bindable;
        item.Text = newValue?.ToString() ?? string.Empty;
        for (var p = item.Parent; p is not null; p = p.Parent)
        {
            if (p is ToolBar bar)
            {
                bar.InvalidateAdaptiveLayout();
                break;
            }
        }
    }

    public static readonly BindableProperty DockProperty =
        BindableProperty.Create(nameof(Dock), typeof(ToolBarItemDock), typeof(ToolBarItem),
            ToolBarItemDock.Left);

    public static readonly BindableProperty IsInOverflowProperty =
        BindableProperty.Create(nameof(IsInOverflow), typeof(bool), typeof(ToolBarItem), false);

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public ToolBarItemDock Dock
    {
        get => (ToolBarItemDock)GetValue(DockProperty);
        set => SetValue(DockProperty, value);
    }

    public bool IsInOverflow
    {
        get => (bool)GetValue(IsInOverflowProperty);
        internal set => SetValue(IsInOverflowProperty, value);
    }

    internal bool CanCollapseToIcon => Icon is not null;
}

/// <summary>
/// 支持左右停靠、图标模式和自动溢出的 MAUI 工具条。
/// Auto：图文 → 仅图标 → 仍不够则挤入「更多」（永远最右）。
/// </summary>
[ContentProperty(nameof(Items))]
public class ToolBar : Grid
{
    private const double ItemSpacing = 4;
    private const double MoreSlotWidth = 36;

    public static readonly BindableProperty DisplayModeProperty =
        BindableProperty.Create(nameof(DisplayMode), typeof(ToolBarDisplayMode), typeof(ToolBar),
            ToolBarDisplayMode.Auto, propertyChanged: OnLayoutPropertyChanged);

    public static readonly BindableProperty ButtonAppearanceProperty =
        BindableProperty.Create(nameof(ButtonAppearance), typeof(ControlAppearance), typeof(ToolBar),
            ControlAppearance.Transparent, propertyChanged: OnLayoutPropertyChanged);

    public static readonly BindableProperty IsOverflowOpenProperty =
        BindableProperty.Create(nameof(IsOverflowOpen), typeof(bool), typeof(ToolBar), false,
            BindingMode.TwoWay, propertyChanged: OnOverflowOpenChanged);

    public static readonly BindableProperty HasOverflowProperty =
        BindableProperty.Create(nameof(HasOverflow), typeof(bool), typeof(ToolBar), false);

    public static readonly BindableProperty DockProperty =
        BindableProperty.CreateAttached("Dock", typeof(ToolBarItemDock), typeof(ToolBar),
            ToolBarItemDock.Left);

    private readonly HorizontalStackLayout _left = new() { Spacing = ItemSpacing };
    private readonly HorizontalStackLayout _right = new() { Spacing = ItemSpacing, HorizontalOptions = LayoutOptions.End };
    private readonly VerticalStackLayout _overflow = new()
    {
        Spacing = 2,
        Padding = 0,
        HorizontalOptions = LayoutOptions.Start
    };
    private readonly Border _more = new()
    {
        WidthRequest = 32,
        HeightRequest = 32,
        Margin = new Thickness(4, 0, 0, 0),
        StrokeThickness = 0,
        IsVisible = false,
        HorizontalOptions = LayoutOptions.End,
        VerticalOptions = LayoutOptions.Center,
        StrokeShape = new RoundRectangle { CornerRadius = 6 },
        BackgroundColor = Colors.Transparent
    };
    private readonly SymbolIcon _moreIcon = new(Symbol.ChevronDown)
    {
        IconSize = 14,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
        Rotation = -90
    };
    private readonly Flyout _overflowFlyout = new()
    {
        Placement = FlyoutPlacementMode.Bottom
    };
    private bool _relayouting;
    private bool _relayoutQueued;
    private bool _overflowSyncing;
    // 端内显式设置过 BackgroundColor（例如 BackgroundColor="Transparent"）后，主题切换不得再覆盖它
    private bool _applyingChrome;
    private bool _chromeBackgroundOverridden;
    private double _lastLayoutWidth = double.NaN;

    public ToolBar()
    {
        Items = new ObservableCollection<ToolBarItem>();
        Items.CollectionChanged += OnItemsChanged;

        // 左 | * | 右 | 更多（永远最右）；溢出菜单用 Flyout 浮层，不占布局行
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        Padding = new Thickness(8, 4);
        MinimumHeightRequest = 40;
        IsClippedToBounds = true;
        // 默认拉满父级可用宽；溢出按父级/自身槽位计算，不依赖显式 WidthRequest
        HorizontalOptions = LayoutOptions.Fill;

        _more.Content = _moreIcon;
        _overflowFlyout.PlacementTarget = _more;
        _overflowFlyout.Content = _overflow;
        _overflowFlyout.Padding = new Thickness(4);
        _overflowFlyout.Closed += (_, _) =>
        {
            if (_overflowSyncing) return;
            _overflowSyncing = true;
            IsOverflowOpen = false;
            _overflowSyncing = false;
            UpdateMoreChrome(open: false);
        };

        var morePointer = new PointerGestureRecognizer();
        morePointer.PointerEntered += (_, _) =>
        {
            if (!IsOverflowOpen)
                _more.BackgroundColor = ThemeColors.Get("ControlFillHover", Colors.Transparent);
        };
        morePointer.PointerExited += (_, _) =>
        {
            if (!IsOverflowOpen)
                _more.BackgroundColor = Colors.Transparent;
        };
        _more.GestureRecognizers.Add(morePointer);

        Children.Add(_left);
        Grid.SetColumn(_right, 2);
        Children.Add(_right);
        Grid.SetColumn(_more, 3);
        Children.Add(_more);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => ToggleOverflow();
        _more.GestureRecognizers.Add(tap);

        // 禁止在 Arrange 同步改子树：Width 变更发生在布局中，必须延迟 Relayout
        SizeChanged += (_, _) => RequestRelayout();
        ParentChanged += OnParentChanged;
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(WidthRequest) or nameof(Padding) or nameof(HorizontalOptions))
            {
                _lastLayoutWidth = double.NaN;
                RequestRelayout();
            }
            else if (e.PropertyName == nameof(BackgroundColor) && !_applyingChrome && BackgroundColor is not null)
            {
                _chromeBackgroundOverridden = true;
            }
        };
        ThemeService.Changed += (_, _) => ApplyTheme();
        ApplyTheme();
        RequestRelayout();
    }

    public ObservableCollection<ToolBarItem> Items { get; }

    public ToolBarDisplayMode DisplayMode
    {
        get => (ToolBarDisplayMode)GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }

    public ControlAppearance ButtonAppearance
    {
        get => (ControlAppearance)GetValue(ButtonAppearanceProperty);
        set => SetValue(ButtonAppearanceProperty, value);
    }

    public bool IsOverflowOpen
    {
        get => (bool)GetValue(IsOverflowOpenProperty);
        set => SetValue(IsOverflowOpenProperty, value);
    }

    public bool HasOverflow
    {
        get => (bool)GetValue(HasOverflowProperty);
        private set => SetValue(HasOverflowProperty, value);
    }

    public static void SetDock(BindableObject element, ToolBarItemDock value) =>
        element.SetValue(DockProperty, value);

    public static ToolBarItemDock GetDock(BindableObject element) =>
        (ToolBarItemDock)element.GetValue(DockProperty);

    private static void OnLayoutPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var bar = (ToolBar)bindable;
        bar._lastLayoutWidth = double.NaN;
        bar.RequestRelayout();
    }

    private static void OnOverflowOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var bar = (ToolBar)bindable;
        if (bar._overflowSyncing)
            return;

        var requested = (bool)newValue;
        var open = requested && bar.HasOverflow;
        bar._overflowSyncing = true;
        try
        {
            if (requested && !open)
            {
                bar.SetValue(IsOverflowOpenProperty, false);
                return;
            }

            bar._overflowFlyout.IsOpen = open;
            bar.UpdateMoreChrome(open);
        }
        finally
        {
            bar._overflowSyncing = false;
        }
    }

    /// <summary>
    /// 以 Flyout 的真实 IsOpen 为准翻转。
    /// 外部点击 / 系统返回关闭 Flyout 时 Closed 偶发不回调，IsOverflowOpen 会残留 true，
    /// 于是之后每次点「更多」只是把残留值翻成 false，菜单再也不弹（表现为要点很多次）。
    /// </summary>
    private void ToggleOverflow()
    {
        var open = !_overflowFlyout.IsOpen && HasOverflow;
        _overflowSyncing = true;
        try
        {
            _overflowFlyout.IsOpen = open;
        }
        finally
        {
            _overflowSyncing = false;
        }

        SetValue(IsOverflowOpenProperty, open);
        UpdateMoreChrome(open);
    }

    private void UpdateMoreChrome(bool open)
    {
        _moreIcon.Rotation = open ? 0 : -90;
        _more.BackgroundColor = open
            ? ThemeColors.Get("ControlFillHover", Colors.Transparent)
            : Colors.Transparent;
    }

    private VisualElement? _widthSourceParent;

    private void OnParentChanged(object? sender, EventArgs e)
    {
        if (_widthSourceParent is not null)
            _widthSourceParent.SizeChanged -= OnParentSizeChanged;
        _widthSourceParent = Parent as VisualElement;
        if (_widthSourceParent is not null)
            _widthSourceParent.SizeChanged += OnParentSizeChanged;
        _lastLayoutWidth = double.NaN;
        RequestRelayout();
    }

    private void OnParentSizeChanged(object? sender, EventArgs e)
    {
        _lastLayoutWidth = double.NaN;
        RequestRelayout();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (var obj in e.NewItems)
            {
                if (obj is not ToolBarItem item)
                    continue;
                // 代码新建项多为默认 Primary：跟随条级 ButtonAppearance；XAML 已设 SoftPrimary 等则保留
                if (item.Appearance == ControlAppearance.Primary
                    && ButtonAppearance != ControlAppearance.Primary)
                    item.Appearance = ButtonAppearance;
            }
        }

        _lastLayoutWidth = double.NaN;
        RequestRelayout();
    }

    /// <summary>Header/项变更后强制重算 Auto 折叠（清宽度去抖）。</summary>
    internal void InvalidateAdaptiveLayout()
    {
        _lastLayoutWidth = double.NaN;
        RequestRelayout();
    }

    /// <summary>布局周期外再改子树，避免 WinUI Arrange 中 Insert 抛 COMException。</summary>
    private void RequestRelayout()
    {
        if (_relayoutQueued)
            return;
        _relayoutQueued = true;

        var dispatcher = Dispatcher;
        if (dispatcher is null)
        {
            _relayoutQueued = false;
            Relayout();
            return;
        }

        dispatcher.Dispatch(() =>
        {
            _relayoutQueued = false;
            Relayout();
        });
    }

    private void Relayout()
    {
        if (_relayouting)
            return;

        var width = ResolveAvailableWidth();
        // SizeChanged 抖动：宽度几乎不变则跳过（模式/项变更会先清 _lastLayoutWidth）
        if (!double.IsNaN(_lastLayoutWidth) && Math.Abs(_lastLayoutWidth - width) < 0.5 && width > 0)
            return;

        _relayouting = true;
        try
        {
            foreach (var item in Items)
            {
                // 不覆盖项上已设 Appearance（如筛选 SoftPrimary）；条级外观只在入列时赋默认
                item.IsInOverflow = false;
            }

            var left = Items.Where(i => i.Dock != ToolBarItemDock.Right && GetDock(i) != ToolBarItemDock.Right).ToList();
            var right = Items.Where(i => i.Dock == ToolBarItemDock.Right || GetDock(i) == ToolBarItemDock.Right).ToList();

            if (width <= 0)
            {
                // 尚未测到宽度：先按图文全部挂主条，等 SizeChanged 再算
                ApplyShowContent(Items, iconOnly: false);
                RebuildMainHosts(left, right, includeOverflowed: true);
                _overflow.Children.Clear();
                HasOverflow = false;
                _more.IsVisible = false;
                IsOverflowOpen = false;
                ApplyTheme();
                return;
            }

            var available = Math.Max(0, width - Padding.Left - Padding.Right);

            switch (DisplayMode)
            {
                case ToolBarDisplayMode.IconOnly:
                    ApplyShowContent(Items, iconOnly: true);
                    OverflowUntilFits(left, right, available, keepIconOnly: true);
                    break;

                case ToolBarDisplayMode.IconAndText:
                    ApplyShowContent(Items, iconOnly: false);
                    OverflowUntilFits(left, right, available, keepIconOnly: false);
                    break;

                default:
                    // Auto：1) 图文 2) 藏文字 3) 仍不够→更多（主条保持仅图标）
                    ApplyShowContent(Items, iconOnly: false);
                    if (MeasureContentWidth(left, right) > available)
                    {
                        ApplyShowContent(Items, iconOnly: true);
                        if (MeasureContentWidth(left, right) > available)
                            OverflowUntilFits(left, right, available, keepIconOnly: true);
                    }
                    break;
            }

            var hasOverflow = Items.Any(i => i.IsInOverflow);
            HasOverflow = hasOverflow;
            _more.IsVisible = hasOverflow;
            if (!hasOverflow && IsOverflowOpen)
                IsOverflowOpen = false;

            RebuildMainHosts(left, right, includeOverflowed: false);
            RebuildOverflowHost();
            Grid.SetColumn(_more, 3);
            Grid.SetRow(_more, 0);

            // 溢出项数量变化后，若菜单已打开则按完整列表重算高度
            if (IsOverflowOpen && hasOverflow)
                _overflowFlyout.RefreshPanelSize();

            _lastLayoutWidth = width;
            ApplyTheme();
        }
        finally
        {
            _relayouting = false;
        }
    }

    private double ResolveAvailableWidth()
    {
        // 父级约束优先：HorizontalOptions=Start 时自身 Width≈内容宽，会导致永远「放得下」、不折叠/不进更多
        var parentW = 0d;
        if (Parent is VisualElement parent && parent.Width > 0)
        {
            parentW = parent.Width;
            if (parent is Layout layout)
                parentW = Math.Max(0, parentW - layout.Padding.Left - layout.Padding.Right);
        }

        var fills = HorizontalOptions.Alignment == LayoutAlignment.Fill || HorizontalOptions.Expands;
        if (!fills && parentW > 0)
            return parentW;

        if (Width > 0)
            return Width;
        if (WidthRequest > 0)
            return WidthRequest;
        if (parentW > 0)
            return parentW;
        return 0;
    }

    private void OverflowUntilFits(
        List<ToolBarItem> left,
        List<ToolBarItem> right,
        double available,
        bool keepIconOnly)
    {
        ApplyShowContent(Items, keepIconOnly);

        while (true)
        {
            var visibleLeft = left.Where(i => !i.IsInOverflow).ToList();
            var visibleRight = right.Where(i => !i.IsInOverflow).ToList();
            var contentWidth = MeasureContentWidth(visibleLeft, visibleRight);
            var hasOverflow = Items.Any(i => i.IsInOverflow);
            var budget = hasOverflow || contentWidth > available
                ? available - MoreSlotWidth
                : available;

            if (contentWidth <= budget)
                break;

            var victim = PickOverflowVictim(visibleLeft, visibleRight);
            if (victim is null)
                break;

            victim.IsInOverflow = true;
            ApplyShowContent(Items.Where(i => !i.IsInOverflow), keepIconOnly);
        }
    }

    private static ToolBarItem? PickOverflowVictim(List<ToolBarItem> visibleLeft, List<ToolBarItem> visibleRight)
    {
        if (visibleLeft.Count == 0 && visibleRight.Count == 0)
            return null;
        if (visibleLeft.Count == 0)
            return visibleRight[0];
        if (visibleRight.Count == 0)
            return visibleLeft[^1];
        if (visibleLeft.Count > visibleRight.Count)
            return visibleLeft[^1];
        return visibleRight[0];
    }

    private void RebuildMainHosts(
        IReadOnlyList<ToolBarItem> left,
        IReadOnlyList<ToolBarItem> right,
        bool includeOverflowed)
    {
        // 先全部卸下，再按序挂回，避免仍挂在另一宿主时 Add 触发 WinUI COM 错误
        foreach (var item in Items)
            DetachFromParent(item);

        _left.Children.Clear();
        _right.Children.Clear();

        foreach (var item in left)
        {
            if (!includeOverflowed && item.IsInOverflow)
                continue;
            _left.Children.Add(item);
        }

        foreach (var item in right)
        {
            if (!includeOverflowed && item.IsInOverflow)
                continue;
            _right.Children.Add(item);
        }
    }

    private void RebuildOverflowHost()
    {
        _overflow.Children.Clear();
        _overflow.ClearValue(HeightRequestProperty);
        var overflowItems = Items.Where(i => i.IsInOverflow).ToList();
        var menuWidth = 0d;
        foreach (var item in overflowItems)
        {
            DetachFromParent(item);
            item.ShowContent = true;
            item.HorizontalOptions = LayoutOptions.Fill;
            item.Margin = new Thickness(0, 1);
            item.Padding = new Thickness(10, 6);
            item.HeightRequest = -1;
            item.MinimumHeightRequest = 32;
            item.SetContentAlignment(LayoutOptions.Start, TextAlignment.Start);
            menuWidth = Math.Max(menuWidth, EstimateItemWidth(item, showContent: true));
            _overflow.Children.Add(item);
        }

        // 按内容收窄；高度交给 Flyout 按子项总和测量，勿写死 HeightRequest
        _overflow.WidthRequest = overflowItems.Count == 0
            ? -1
            : Math.Clamp(menuWidth, 88, 200);

        foreach (var item in Items.Where(i => !i.IsInOverflow))
        {
            item.Margin = new Thickness(0);
            item.Padding = new Thickness(12, 6);
            item.HorizontalOptions = LayoutOptions.Start;
            item.SetContentAlignment(LayoutOptions.Center, TextAlignment.Center);
        }
    }

    private static void DetachFromParent(ToolBarItem item)
    {
        if (item.Parent is not Layout parent)
            return;
        parent.Children.Remove(item);
    }

    private static void ApplyShowContent(IEnumerable<ToolBarItem> items, bool iconOnly)
    {
        foreach (var item in items)
        {
            if (item.IsInOverflow)
            {
                item.ShowContent = true;
                continue;
            }

            // iconOnly：有图标则藏文本；无图标仍显示文本
            item.ShowContent = !iconOnly || !item.CanCollapseToIcon;
        }
    }

    private static double MeasureContentWidth(IEnumerable<ToolBarItem> left, IEnumerable<ToolBarItem> right)
    {
        var items = left.Concat(right).Where(i => !i.IsInOverflow).ToList();
        if (items.Count == 0)
            return 0;

        var width = items.Sum(i => EstimateItemWidth(i, i.ShowContent));
        width += ItemSpacing * (items.Count - 1);
        return width;
    }

    /// <summary>估算项宽；略偏大，避免 Auto 误判「放得下」导致截断/叠出。</summary>
    private static double EstimateItemWidth(ToolBarItem item, bool showContent)
    {
        const double padX = 28; // Button Padding 12*2 + 描边余量
        const double iconSlot = 26; // 16 icon + spacing
        const double slack = 6;

        if (!showContent && item.CanCollapseToIcon)
            return 40 + slack;

        var text = item.Header?.ToString() ?? item.Text ?? string.Empty;
        var textW = EstimateTextWidth(text);
        var iconW = item.Icon is null ? 0 : iconSlot;
        if (!showContent)
            return Math.Max(40, padX + textW) + slack;
        return Math.Max(40, padX + iconW + textW) + slack;
    }

    private static double EstimateTextWidth(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        double w = 0;
        foreach (var c in text)
        {
            // CJK / 全角按字号略宽计；拉丁约半角——故意偏宽以提早折叠
            w += c is >= '\u2E80' and <= '\u9FFF' or >= '\uF900' and <= '\uFAFF' or >= '\uFF00'
                ? 15
                : 9;
        }
        return w;
    }

    private void ApplyTheme()
    {
        _applyingChrome = true;
        try
        {
            // 端内显式设过背景（多为 BackgroundColor="Transparent"）时保持不动，只有未设置才使用默认条带底色
            if (!_chromeBackgroundOverridden)
                BackgroundColor = ThemeColors.Get("Layer", Colors.Transparent);

            _moreIcon.Foreground = ThemeColors.Get("TextPrimary", Colors.Black);
            if (!IsOverflowOpen)
                _more.BackgroundColor = Colors.Transparent;
        }
        finally
        {
            _applyingChrome = false;
        }
    }
}
