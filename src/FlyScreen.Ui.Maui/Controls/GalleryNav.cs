using System.Collections.ObjectModel;
using System.Collections.Specialized;
using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Typography;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// Gallery 左侧导航轨：可选顶部「布局按钮 + 搜索」、主列表 + 页脚；
/// 支持 Fluent/Expanded/Compact，通过 <see cref="Items"/> 动态配置。
/// </summary>
public class GalleryNav : Border
{
    public static readonly BindableProperty LayoutModeProperty =
        BindableProperty.Create(nameof(LayoutMode), typeof(UiShellNavKind), typeof(GalleryNav),
            UiShellNavKind.Fluent, propertyChanged: (b, _, _) => ((GalleryNav)b).Rebuild());

    public static readonly BindableProperty SelectedKeyProperty =
        BindableProperty.Create(nameof(SelectedKey), typeof(string), typeof(GalleryNav), "Home",
            BindingMode.TwoWay, propertyChanged: (b, _, _) => ((GalleryNav)b).ApplySelection());

    public static readonly BindableProperty PaneWidthProperty =
        BindableProperty.Create(nameof(PaneWidth), typeof(double), typeof(GalleryNav), 88d,
            BindingMode.OneWayToSource);

    public static readonly BindableProperty IsHeaderVisibleProperty =
        BindableProperty.Create(nameof(IsHeaderVisible), typeof(bool), typeof(GalleryNav), false,
            propertyChanged: (b, _, _) => ((GalleryNav)b).ApplyHeaderVisibility());

    public static readonly BindableProperty SearchTextProperty =
        BindableProperty.Create(nameof(SearchText), typeof(string), typeof(GalleryNav), string.Empty,
            BindingMode.TwoWay, propertyChanged: OnSearchTextChanged);

    public static readonly BindableProperty SearchPlaceholderProperty =
        BindableProperty.Create(nameof(SearchPlaceholder), typeof(string), typeof(GalleryNav), "搜索…",
            propertyChanged: (b, _, n) =>
            {
                var nav = (GalleryNav)b;
                var text = n as string ?? "";
                nav._searchBox.PlaceholderText = text;
                nav._popupSearchBox.PlaceholderText = text;
            });

    public static readonly BindableProperty IsSearchEnabledProperty =
        BindableProperty.Create(nameof(IsSearchEnabled), typeof(bool), typeof(GalleryNav), true,
            propertyChanged: (b, _, _) => ((GalleryNav)b).ApplyHeaderLayout());

    private readonly Border _header = new()
    {
        IsVisible = false,
        StrokeThickness = 0,
        Padding = new Thickness(8, 10, 8, 4)
    };
    private readonly Grid _headerRow = new() { ColumnSpacing = 0 };
    private readonly VerticalStackLayout _rail = new() { Spacing = 4 };
    private readonly VerticalStackLayout _footer = new() { Spacing = 4 };
    private readonly List<(Border View, BoxView Accent, SymbolIcon Icon, GalleryNavEntry Entry)> _visuals = new();

    private readonly Border _layoutButton;
    private readonly TextBox _searchBox = new()
    {
        IsIconEnabled = true,
        Icon = Symbol.Search,
        IconPlacement = IconPlacement.Left,
        // 跟 TextBox 默认壳高；勿再压成 32，Android 会裁字
        HeightRequest = OperatingSystem.IsAndroid() ? 40 : 32
    };
    private readonly Border _searchIconButton;
    private readonly Flyout _searchFlyout = new()
    {
        Placement = FlyoutPlacementMode.Bottom,
        Padding = new Thickness(8)
    };
    private readonly TextBox _popupSearchBox = new()
    {
        IsIconEnabled = true,
        Icon = Symbol.Search,
        IconPlacement = IconPlacement.Left,
        WidthRequest = 220,
        HeightRequest = OperatingSystem.IsAndroid() ? 40 : 32
    };
    private bool _suppressSearchEvent;

    public GalleryNav()
    {
        StrokeThickness = 0;
        Padding = 0;
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;

        _layoutButton = CreateIconButton(Symbol.Menu, () => CycleLayoutMode());
        _searchIconButton = CreateIconButton(Symbol.Search, OpenSearchFlyout);
        _searchIconButton.IsVisible = false;

        _searchBox.PlaceholderText = SearchPlaceholder;
        _popupSearchBox.PlaceholderText = SearchPlaceholder;
        HookSearchBox(_searchBox);
        HookSearchBox(_popupSearchBox);

        _searchFlyout.PlacementTarget = this;
        _searchFlyout.Content = _popupSearchBox;

        _header.Content = _headerRow;
        ApplyHeaderLayout();

        var root = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };
        root.Add(_header, 0, 0);
        root.Add(new ScrollView
        {
            Content = _rail,
            Padding = new Thickness(8, 12, 8, 8),
            Orientation = ScrollOrientation.Vertical
        }, 0, 1);
        root.Add(_footer, 0, 2);
        // 与 ScrollView.Padding 水平一致，避免底部项偏左
        _footer.Padding = new Thickness(8, 0, 8, 12);
        _footer.HorizontalOptions = LayoutOptions.Fill;
        _rail.HorizontalOptions = LayoutOptions.Fill;
        Content = root;

        Items.CollectionChanged += OnItemsChanged;
        ThemeService.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(() =>
        {
            ApplyChrome();
            Rebuild();
        });
        ApplyChrome();
        Rebuild();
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

    public bool IsHeaderVisible
    {
        get => (bool)GetValue(IsHeaderVisibleProperty);
        set => SetValue(IsHeaderVisibleProperty, value);
    }

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public string SearchPlaceholder
    {
        get => (string)GetValue(SearchPlaceholderProperty);
        set => SetValue(SearchPlaceholderProperty, value);
    }

    public bool IsSearchEnabled
    {
        get => (bool)GetValue(IsSearchEnabledProperty);
        set => SetValue(IsSearchEnabledProperty, value);
    }

    public event EventHandler<GalleryNavItemEventArgs>? ItemInvoked;
    public event EventHandler? LayoutModeChanged;
    public event EventHandler<GalleryNavSearchEventArgs>? SearchQueryChanged;

    public void CycleLayoutMode()
    {
        LayoutMode = GalleryNavMetrics.Cycle(LayoutMode);
        LayoutModeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSearch() => SearchText = string.Empty;

    private static void OnSearchTextChanged(BindableObject b, object oldValue, object newValue)
    {
        var nav = (GalleryNav)b;
        var text = newValue as string ?? "";
        nav.SyncSearchBoxes(text);
        if (nav._suppressSearchEvent) return;
        var trimmed = text.Trim();
        nav.RaiseSearch(trimmed, string.IsNullOrEmpty(trimmed)
            ? GalleryNavSearchTrigger.Cleared
            : GalleryNavSearchTrigger.TextChanged);
    }

    private void HookSearchBox(TextBox box)
    {
        box.TextChanged += (_, e) =>
        {
            if (_suppressSearchEvent) return;
            var text = e.NewTextValue ?? "";
            if (!string.Equals(SearchText, text, StringComparison.Ordinal))
                SearchText = text;
        };
        box.Completed += (_, _) =>
        {
            RaiseSearch((box.Text ?? "").Trim(), GalleryNavSearchTrigger.Submitted);
            _searchFlyout.IsOpen = false;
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
        SearchQueryChanged?.Invoke(this, new GalleryNavSearchEventArgs(query, trigger));

    private void ApplyHeaderVisibility()
    {
        _header.IsVisible = IsHeaderVisible;
        if (IsHeaderVisible)
            ApplyHeaderLayout();
    }

    private void OpenSearchFlyout()
    {
        if (!IsSearchEnabled) return;
        _searchFlyout.PlacementTarget = _searchIconButton.IsVisible ? _searchIconButton : this;
        SyncSearchBoxes(SearchText);
        _searchFlyout.IsOpen = true;
        Dispatcher.Dispatch(() =>
        {
            if (_searchFlyout.IsOpen)
                _popupSearchBox.Focus();
        });
    }

    private void ApplyHeaderLayout()
    {
        var mode = LayoutMode;
        var compact = mode == UiShellNavKind.Compact;
        var expanded = mode == UiShellNavKind.Expanded;
        ToolTipProperties.SetText(_layoutButton, GalleryNavMetrics.LayoutToolTip(mode));

        // 先脱离再挂载，避免 WinUI「同一元素多父节点」COMException
        DetachFromParent(_layoutButton);
        DetachFromParent(_searchBox);
        DetachFromParent(_searchIconButton);
        _headerRow.Children.Clear();
        _headerRow.ColumnDefinitions.Clear();

        // Compact：仅布局；Fluent：布局+无边框搜索钮弹层；Expanded：布局+搜索框
        _searchBox.IsVisible = IsSearchEnabled && expanded;
        _searchIconButton.IsVisible = IsSearchEnabled && !compact && !expanded;

        if (compact)
        {
            _headerRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _layoutButton.HorizontalOptions = LayoutOptions.Center;
            _layoutButton.Margin = new Thickness(0);
            _headerRow.Add(_layoutButton, 0);
            return;
        }

        _headerRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _headerRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        _layoutButton.HorizontalOptions = LayoutOptions.Start;
        _layoutButton.Margin = new Thickness(0, 0, 4, 0);
        _headerRow.Add(_layoutButton, 0);

        if (!IsSearchEnabled) return;

        if (expanded)
            _headerRow.Add(_searchBox, 1);
        else
        {
            _searchIconButton.HorizontalOptions = LayoutOptions.End;
            _headerRow.Add(_searchIconButton, 1);
        }
    }

    private static void DetachFromParent(View view)
    {
        switch (view.Parent)
        {
            case Layout layout:
                layout.Children.Remove(view);
                break;
            case Border border when ReferenceEquals(border.Content, view):
                border.Content = null;
                break;
            case ContentView contentView when ReferenceEquals(contentView.Content, view):
                contentView.Content = null;
                break;
        }
    }

    private static Border CreateIconButton(Symbol symbol, Action onTap)
    {
        var icon = new SymbolIcon(symbol) { IconSize = 16 };
        icon.HorizontalOptions = LayoutOptions.Center;
        icon.VerticalOptions = LayoutOptions.Center;
        var border = new Border
        {
            WidthRequest = 32,
            HeightRequest = 32,
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = icon
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => onTap();
        border.GestureRecognizers.Add(tap);
        return border;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void ApplyChrome()
    {
        BackgroundColor = ThemeColors.Get("Layer", Colors.White);
        Stroke = ThemeColors.Get("StrokeSecondary", Colors.LightGray);
        StrokeThickness = 0;
    }

    private void Rebuild()
    {
        PaneWidth = GalleryNavMetrics.PaneWidth(LayoutMode);
        WidthRequest = PaneWidth;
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

    private (Border Item, BoxView Accent, SymbolIcon Icon) CreateItem(GalleryNavEntry entry)
    {
        var mode = LayoutMode;
        var symbol = ResolveSymbol(entry.Icon);
        var icon = new SymbolIcon(symbol)
        {
            IconSize = mode == UiShellNavKind.Compact ? 20 : 22,
            InputTransparent = true,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = mode == UiShellNavKind.Expanded ? LayoutOptions.Start : LayoutOptions.Center
        };

        View content = mode switch
        {
            UiShellNavKind.Expanded => new HorizontalStackLayout
            {
                Spacing = 12,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Start,
                Children =
                {
                    icon,
                    new TextBlock { Text = entry.Header, VerticalOptions = LayoutOptions.Center }
                }
            },
            UiShellNavKind.Compact => icon,
            _ => new VerticalStackLayout
            {
                Spacing = 4,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    icon,
                    new TextBlock
                    {
                        Text = entry.Header,
                        FontTypography = FontTypography.Caption,
                        HorizontalOptions = LayoutOptions.Center
                    }
                }
            }
        };

        content.Margin = mode switch
        {
            UiShellNavKind.Expanded => new Thickness(12, 10),
            UiShellNavKind.Compact => new Thickness(8, 12),
            _ => new Thickness(6, 10)
        };
        content.HorizontalOptions = mode == UiShellNavKind.Expanded
            ? LayoutOptions.Start
            : LayoutOptions.Center;
        content.VerticalOptions = LayoutOptions.Center;

        var accent = new BoxView
        {
            WidthRequest = 3,
            HeightRequest = 16,
            Color = ThemeColors.Get("Accent", Colors.DodgerBlue),
            CornerRadius = 1.5,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(4, 0, 0, 0),
            IsVisible = false,
            InputTransparent = true
        };

        var grid = new Grid();
        grid.Children.Add(accent);
        grid.Children.Add(content);

        var item = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = 0,
            BackgroundColor = Colors.Transparent,
            Content = grid
        };

        var tip = entry.CyclesLayout
            ? GalleryNavMetrics.LayoutToolTip(mode)
            : entry.ToolTip ?? entry.Header;
        ToolTipProperties.SetText(item, tip);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => OnItemTapped(entry);
        item.GestureRecognizers.Add(tap);

        IconInteraction.SetTrack(item, true);
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) =>
        {
            if (!accent.IsVisible)
                item.BackgroundColor = ThemeColors.Get("ControlFillHover", Colors.Transparent);
        };
        pointer.PointerExited += (_, _) => ApplySelection();
        item.GestureRecognizers.Add(pointer);

        return (item, accent, icon);
    }

    private void OnItemTapped(GalleryNavEntry entry)
    {
        if (entry.CyclesLayout)
            CycleLayoutMode();

        if (entry.Selectable && !string.IsNullOrEmpty(entry.Key))
            SelectedKey = entry.Key;

        ItemInvoked?.Invoke(this, new GalleryNavItemEventArgs(entry));
    }

    private void ApplySelection()
    {
        var key = SelectedKey;
        var selectedBg = ThemeColors.Get("AccentLight", ThemeColors.Get("ControlFill", Colors.LightGray));
        var accentColor = ThemeColors.Get("Accent", Colors.DodgerBlue);

        foreach (var (view, accent, icon, entry) in _visuals)
        {
            var on = entry.Selectable
                && !string.IsNullOrEmpty(entry.Key)
                && string.Equals(entry.Key, key, StringComparison.Ordinal);
            view.BackgroundColor = on ? selectedBg : Colors.Transparent;
            accent.Color = accentColor;
            accent.IsVisible = on;
            IconInteraction.SetIsSelected(view, on);
        }
    }

    private static Symbol ResolveSymbol(object? icon) => icon switch
    {
        Symbol s => s,
        string name when Enum.TryParse<Symbol>(name, true, out var parsed) => parsed,
        _ => Symbol.Placeholder
    };
}
