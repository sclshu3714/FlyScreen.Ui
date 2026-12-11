using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Themes;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// Gallery 左侧导航轨：可选顶部「布局按钮 + 搜索」、主列表 + 页脚；
/// 支持 Fluent/Expanded/Compact，通过 <see cref="Items"/> 动态配置。
/// </summary>
public class GalleryNav : Border
{
    public static readonly DependencyProperty LayoutModeProperty =
        DependencyProperty.Register(nameof(LayoutMode), typeof(UiShellNavKind), typeof(GalleryNav),
            new FrameworkPropertyMetadata(UiShellNavKind.Fluent, OnLayoutChanged));

    public static readonly DependencyProperty SelectedKeyProperty =
        DependencyProperty.Register(nameof(SelectedKey), typeof(string), typeof(GalleryNav),
            new FrameworkPropertyMetadata("Home", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedChanged));

    public static readonly DependencyProperty PaneWidthProperty =
        DependencyProperty.Register(nameof(PaneWidth), typeof(double), typeof(GalleryNav),
            new FrameworkPropertyMetadata(88d));

    public static readonly DependencyProperty IsHeaderVisibleProperty =
        DependencyProperty.Register(nameof(IsHeaderVisible), typeof(bool), typeof(GalleryNav),
            new FrameworkPropertyMetadata(false, OnHeaderVisibilityChanged));

    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(nameof(SearchText), typeof(string), typeof(GalleryNav),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSearchTextChanged));

    public static readonly DependencyProperty SearchPlaceholderProperty =
        DependencyProperty.Register(nameof(SearchPlaceholder), typeof(string), typeof(GalleryNav),
            new FrameworkPropertyMetadata("搜索…", OnSearchPlaceholderChanged));

    public static readonly DependencyProperty IsSearchEnabledProperty =
        DependencyProperty.Register(nameof(IsSearchEnabled), typeof(bool), typeof(GalleryNav),
            new FrameworkPropertyMetadata(true, OnSearchEnabledChanged));

    public static readonly RoutedEvent ItemInvokedEvent = EventManager.RegisterRoutedEvent(
        nameof(ItemInvoked), RoutingStrategy.Bubble, typeof(EventHandler<GalleryNavItemRoutedEventArgs>), typeof(GalleryNav));

    public static readonly RoutedEvent LayoutModeChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(LayoutModeChanged), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(GalleryNav));

    public static readonly RoutedEvent SearchQueryChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(SearchQueryChanged), RoutingStrategy.Bubble, typeof(EventHandler<GalleryNavSearchRoutedEventArgs>), typeof(GalleryNav));

    private readonly Border _header = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _headerRow = new();
    private readonly StackPanel _rail = new();
    private readonly StackPanel _footer = new();
    private readonly List<(Border View, Border Accent, SymbolIcon Icon, GalleryNavEntry Entry)> _visuals = new();

    private readonly Fui.Button _layoutButton = new()
    {
        Appearance = ControlAppearance.Transparent,
        ShowContent = false,
        MinWidth = 32,
        MinHeight = 32,
        Padding = new Thickness(4),
        Focusable = false
    };
    private readonly Fui.TextBox _searchBox = new()
    {
        IsIconEnabled = true,
        Icon = Symbol.Search,
        IconPlacement = IconPlacement.Left,
        MinHeight = 32,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly Fui.Button _searchIconButton = new()
    {
        Appearance = ControlAppearance.Transparent,
        ShowContent = false,
        MinWidth = 32,
        MinHeight = 32,
        Padding = new Thickness(4),
        Focusable = false,
        Visibility = Visibility.Collapsed,
        Icon = new SymbolIcon(Symbol.Search) { FontSize = 16 }
    };
    private readonly Popup _searchPopup = new()
    {
        AllowsTransparency = true,
        StaysOpen = false,
        Placement = PlacementMode.Bottom
    };
    private readonly Fui.TextBox _popupSearchBox = new()
    {
        IsIconEnabled = true,
        Icon = Symbol.Search,
        IconPlacement = IconPlacement.Left,
        Width = 220,
        MinHeight = 32
    };
    private bool _suppressSearchEvent;

    public GalleryNav()
    {
        BorderThickness = new Thickness(0, 0, 1, 0);
        SnapsToDevicePixels = true;
        Focusable = false;
        FocusVisualStyle = null;

        _layoutButton.Icon = new SymbolIcon(Symbol.Menu) { FontSize = 16 };
        _layoutButton.Click += (_, _) => CycleLayoutMode();
        _searchIconButton.Click += (_, _) => OpenSearchPopup();

        _searchBox.PlaceholderText = SearchPlaceholder;
        _popupSearchBox.PlaceholderText = SearchPlaceholder;
        HookSearchBox(_searchBox);
        HookSearchBox(_popupSearchBox);

        var popupChrome = new Border
        {
            Background = TryFindResource("PopupBackgroundBrush") as Brush ?? Brushes.White,
            BorderBrush = TryFindResource("StrokePrimaryBrush") as Brush ?? Brushes.Gray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 4, 0, 0),
            Child = _popupSearchBox
        };
        ThemeAssist.SetIsFlyout(popupChrome, true);
        _searchPopup.Child = popupChrome;
        _searchPopup.PlacementTarget = _searchIconButton;
        PopupAssist.SetAutoDismiss(_searchPopup, true);

        _header.Child = _headerRow;
        BuildHeaderContent();

        var dock = new DockPanel { Focusable = false, FocusVisualStyle = null };
        DockPanel.SetDock(_header, Dock.Top);
        DockPanel.SetDock(_footer, Dock.Bottom);
        _header.Focusable = false;
        _header.FocusVisualStyle = null;
        _footer.Focusable = false;
        _footer.FocusVisualStyle = null;
        // 与主轨同一水平边距，避免底部项整体偏左
        _footer.Margin = new Thickness(8, 0, 8, 12);
        _footer.HorizontalAlignment = HorizontalAlignment.Stretch;
        _rail.Focusable = false;
        _rail.FocusVisualStyle = null;
        _rail.Margin = new Thickness(0);
        dock.Children.Add(_header);
        dock.Children.Add(_footer);
        dock.Children.Add(new ScrollViewer
        {
            Focusable = false,
            FocusVisualStyle = null,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(8, 12, 8, 8),
            Content = _rail
        });
        Child = dock;

        Items.CollectionChanged += (_, _) => Rebuild();
        ThemeService.Changed += (_, _) => Dispatcher.Invoke(() =>
        {
            ApplyChrome();
            Rebuild();
        });
        Loaded += (_, _) =>
        {
            ApplyChrome();
            Rebuild();
        };
    }

    public ObservableCollection<GalleryNavEntry> Items { get; } = new();

    public UiShellNavKind LayoutMode
    {
        get => (UiShellNavKind)GetValue(LayoutModeProperty);
        set => SetValue(LayoutModeProperty, value);
    }

    public string? SelectedKey
    {
        get => (string?)GetValue(SelectedKeyProperty);
        set => SetValue(SelectedKeyProperty, value);
    }

    public double PaneWidth
    {
        get => (double)GetValue(PaneWidthProperty);
        private set => SetValue(PaneWidthProperty, value);
    }

    /// <summary>是否显示顶部「布局按钮 + 搜索」行。</summary>
    public bool IsHeaderVisible
    {
        get => (bool)GetValue(IsHeaderVisibleProperty);
        set => SetValue(IsHeaderVisibleProperty, value);
    }

    /// <summary>搜索框文本（双向）。</summary>
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    /// <summary>搜索框占位符。</summary>
    public string SearchPlaceholder
    {
        get => (string)GetValue(SearchPlaceholderProperty);
        set => SetValue(SearchPlaceholderProperty, value);
    }

    /// <summary>是否启用搜索（仍可显示布局按钮）。</summary>
    public bool IsSearchEnabled
    {
        get => (bool)GetValue(IsSearchEnabledProperty);
        set => SetValue(IsSearchEnabledProperty, value);
    }

    public event EventHandler<GalleryNavItemRoutedEventArgs> ItemInvoked
    {
        add => AddHandler(ItemInvokedEvent, value);
        remove => RemoveHandler(ItemInvokedEvent, value);
    }

    public event RoutedEventHandler LayoutModeChanged
    {
        add => AddHandler(LayoutModeChangedEvent, value);
        remove => RemoveHandler(LayoutModeChangedEvent, value);
    }

    /// <summary>搜索查询变更（输入 / 提交 / 清空），供业务过滤功能与内容。</summary>
    public event EventHandler<GalleryNavSearchRoutedEventArgs> SearchQueryChanged
    {
        add => AddHandler(SearchQueryChangedEvent, value);
        remove => RemoveHandler(SearchQueryChangedEvent, value);
    }

    public void CycleLayoutMode()
    {
        LayoutMode = GalleryNavMetrics.Cycle(LayoutMode);
        RaiseEvent(new RoutedEventArgs(LayoutModeChangedEvent, this));
    }

    /// <summary>清空搜索并触发 Cleared。</summary>
    public void ClearSearch() => SearchText = string.Empty;

    private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((GalleryNav)d).Rebuild();

    private static void OnSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((GalleryNav)d).ApplySelection();

    private static void OnHeaderVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((GalleryNav)d).ApplyHeaderVisibility();

    private static void OnSearchPlaceholderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var nav = (GalleryNav)d;
        var text = (string)e.NewValue!;
        nav._searchBox.PlaceholderText = text;
        nav._popupSearchBox.PlaceholderText = text;
    }

    private static void OnSearchEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((GalleryNav)d).ApplyHeaderLayout();

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var nav = (GalleryNav)d;
        var text = (string?)e.NewValue ?? "";
        nav.SyncSearchBoxes(text);
        if (nav._suppressSearchEvent) return;

        var trimmed = text.Trim();
        var trigger = string.IsNullOrEmpty(trimmed)
            ? GalleryNavSearchTrigger.Cleared
            : GalleryNavSearchTrigger.TextChanged;
        nav.RaiseSearch(trimmed, trigger);
    }

    private void HookSearchBox(Fui.TextBox box)
    {
        box.TextChanged += (_, _) =>
        {
            if (_suppressSearchEvent) return;
            if (!string.Equals(SearchText, box.Text, StringComparison.Ordinal))
                SetCurrentValue(SearchTextProperty, box.Text ?? "");
        };
        box.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            RaiseSearch((box.Text ?? "").Trim(), GalleryNavSearchTrigger.Submitted);
            _searchPopup.IsOpen = false;
            e.Handled = true;
        };
    }

    private void SyncSearchBoxes(string text)
    {
        _suppressSearchEvent = true;
        try
        {
            if (_searchBox.Text != text) _searchBox.Text = text;
            if (_popupSearchBox.Text != text) _popupSearchBox.Text = text;
        }
        finally
        {
            _suppressSearchEvent = false;
        }
    }

    private void RaiseSearch(string query, GalleryNavSearchTrigger trigger) =>
        RaiseEvent(new GalleryNavSearchRoutedEventArgs(SearchQueryChangedEvent, this, query, trigger));

    private void BuildHeaderContent()
    {
        _header.Padding = new Thickness(8, 10, 8, 4);
        ApplyHeaderLayout();
    }

    private void ApplyHeaderVisibility()
    {
        _header.Visibility = IsHeaderVisible ? Visibility.Visible : Visibility.Collapsed;
        if (IsHeaderVisible)
            ApplyHeaderLayout();
    }

    private void OpenSearchPopup()
    {
        if (!IsSearchEnabled) return;
        _searchPopup.PlacementTarget = _searchIconButton.IsVisible
            ? _searchIconButton
            : (UIElement)_header;
        SyncSearchBoxes(SearchText);
        _searchPopup.IsOpen = true;
        Dispatcher.BeginInvoke(() =>
        {
            if (_searchPopup.IsOpen)
                _popupSearchBox.Focus();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void ApplyHeaderLayout()
    {
        var mode = LayoutMode;
        var compact = mode == UiShellNavKind.Compact;
        var expanded = mode == UiShellNavKind.Expanded;
        _layoutButton.ToolTip = GalleryNavMetrics.LayoutToolTip(mode);

        _headerRow.Children.Clear();
        _headerRow.ColumnDefinitions.Clear();

        // Compact：仅布局；Fluent：布局+无边框搜索钮弹层；Expanded：布局+搜索框
        _searchBox.Visibility = IsSearchEnabled && expanded ? Visibility.Visible : Visibility.Collapsed;
        _searchIconButton.Visibility = IsSearchEnabled && !compact && !expanded
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (compact)
        {
            _headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _layoutButton.HorizontalAlignment = HorizontalAlignment.Center;
            _layoutButton.Margin = new Thickness(0);
            Grid.SetColumn(_layoutButton, 0);
            _headerRow.Children.Add(_layoutButton);
            return;
        }

        _headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _layoutButton.HorizontalAlignment = HorizontalAlignment.Left;
        _layoutButton.Margin = new Thickness(0, 0, 4, 0);
        Grid.SetColumn(_layoutButton, 0);
        _headerRow.Children.Add(_layoutButton);

        if (!IsSearchEnabled) return;

        if (expanded)
        {
            Grid.SetColumn(_searchBox, 1);
            _headerRow.Children.Add(_searchBox);
        }
        else
        {
            _searchIconButton.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(_searchIconButton, 1);
            _headerRow.Children.Add(_searchIconButton);
        }
    }

    private void ApplyChrome()
    {
        Background = TryFindResource("LayerBrush") as Brush ?? Brushes.White;
        BorderBrush = TryFindResource("StrokeSecondaryBrush") as Brush ?? Brushes.LightGray;
        if (_searchPopup.Child is Border chrome)
        {
            chrome.Background = TryFindResource("PopupBackgroundBrush") as Brush ?? Brushes.White;
            chrome.BorderBrush = TryFindResource("StrokePrimaryBrush") as Brush ?? Brushes.Gray;
        }
    }

    /// <summary>壁纸模式可由宿主覆盖背景（ARGB Layer）。</summary>
    public void SetChromeBackground(Brush brush) => Background = brush;

    private void Rebuild()
    {
        PaneWidth = GalleryNavMetrics.PaneWidth(LayoutMode);
        Width = PaneWidth;
        ApplyHeaderVisibility();
        ApplyHeaderLayout();

        _rail.Children.Clear();
        _footer.Children.Clear();
        _visuals.Clear();

        foreach (var entry in Items)
        {
            var (view, accent, icon) = CreateItem(entry);
            _visuals.Add((view, accent, icon, entry));
            if (entry.IsFooter)
                _footer.Children.Add(view);
            else
                _rail.Children.Add(view);
        }

        ApplySelection();
    }

    private (Border Item, Border Accent, SymbolIcon Icon) CreateItem(GalleryNavEntry entry)
    {
        var mode = LayoutMode;
        var symbol = ResolveSymbol(entry.Icon);
        var iconEl = new SymbolIcon
        {
            Symbol = symbol,
            FontSize = mode == UiShellNavKind.Compact ? 20 : 22,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = mode == UiShellNavKind.Expanded
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Center
        };

        FrameworkElement content = mode switch
        {
            UiShellNavKind.Expanded => new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    iconEl,
                    new Fui.TextBlock
                    {
                        Text = entry.Header,
                        FontTypography = FontTypography.Body,
                        Margin = new Thickness(12, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            },
            UiShellNavKind.Compact => iconEl,
            _ => new StackPanel
            {
                Children =
                {
                    iconEl,
                    new Fui.TextBlock
                    {
                        Text = entry.Header,
                        FontTypography = FontTypography.Caption,
                        Margin = new Thickness(0, 4, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Center
                    }
                }
            }
        };

        content.Margin = mode switch
        {
            UiShellNavKind.Expanded => new Thickness(12, 10, 12, 10),
            UiShellNavKind.Compact => new Thickness(8, 12, 8, 12),
            _ => new Thickness(6, 10, 6, 10)
        };
        content.HorizontalAlignment = mode == UiShellNavKind.Expanded
            ? HorizontalAlignment.Left
            : HorizontalAlignment.Center;
        content.VerticalAlignment = VerticalAlignment.Center;

        var accent = new Border
        {
            Width = 3,
            Height = 16,
            CornerRadius = new CornerRadius(1.5),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0),
            Background = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue,
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false
        };

        var grid = new Grid();
        grid.Children.Add(accent);
        grid.Children.Add(content);

        var item = new Border
        {
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 2, 0, 2),
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            Focusable = false,
            FocusVisualStyle = null,
            Child = grid,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ToolTip = entry.CyclesLayout
                ? GalleryNavMetrics.LayoutToolTip(mode)
                : entry.ToolTip ?? entry.Header
        };

        IconInteraction.SetTrack(item, true);
        item.MouseEnter += (_, _) =>
        {
            if (accent.Visibility != Visibility.Visible)
                item.Background = TryFindResource("ControlFillHoverBrush") as Brush ?? Brushes.Transparent;
        };
        item.MouseLeave += (_, _) => ApplySelection();
        item.MouseLeftButtonUp += (_, e) =>
        {
            OnItemTapped(entry);
            e.Handled = true;
        };

        return (item, accent, iconEl);
    }

    private void OnItemTapped(GalleryNavEntry entry)
    {
        if (entry.CyclesLayout)
            CycleLayoutMode();

        if (entry.Selectable && !string.IsNullOrEmpty(entry.Key))
            SelectedKey = entry.Key;

        RaiseEvent(new GalleryNavItemRoutedEventArgs(ItemInvokedEvent, this, entry));
    }

    private void ApplySelection()
    {
        var key = SelectedKey;
        var selectedBg = TryFindResource("AccentLightBrush") as Brush
                         ?? TryFindResource("ControlFillBrush") as Brush
                         ?? Brushes.Transparent;
        var accentBrush = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;

        foreach (var (view, accent, icon, entry) in _visuals)
        {
            var on = entry.Selectable
                && !string.IsNullOrEmpty(entry.Key)
                && string.Equals(entry.Key, key, StringComparison.Ordinal);
            view.Background = on ? selectedBg : Brushes.Transparent;
            accent.Background = accentBrush;
            accent.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            IconInteraction.SetIsSelected(view, on);
            if (!view.IsMouseOver)
                IconInteraction.SyncLeave(view);
        }
    }

    private static Symbol ResolveSymbol(object? icon) => icon switch
    {
        Symbol s => s,
        string name when Enum.TryParse(name, true, out Symbol parsed) => parsed,
        _ => Symbol.Placeholder
    };
}

/// <summary>WPF 路由事件参数。</summary>
public sealed class GalleryNavItemRoutedEventArgs : RoutedEventArgs
{
    public GalleryNavItemRoutedEventArgs(RoutedEvent routedEvent, object source, GalleryNavEntry entry)
        : base(routedEvent, source) => Entry = entry;

    public GalleryNavEntry Entry { get; }
}

/// <summary>WPF 搜索路由事件参数。</summary>
public sealed class GalleryNavSearchRoutedEventArgs : RoutedEventArgs
{
    public GalleryNavSearchRoutedEventArgs(
        RoutedEvent routedEvent,
        object source,
        string query,
        GalleryNavSearchTrigger trigger)
        : base(routedEvent, source)
    {
        Query = query;
        Trigger = trigger;
    }

    public string Query { get; }
    public GalleryNavSearchTrigger Trigger { get; }
    public bool IsEmpty => string.IsNullOrEmpty(Query);
}
