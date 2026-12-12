using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Typography;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// Gallery 左侧导航轨：可选顶部「布局按钮 + 搜索」、主列表 + 页脚；
/// 支持 Fluent/Expanded/Compact，通过 <see cref="Items"/> 动态配置。
/// </summary>
public class GalleryNav : Border
{
    public static readonly StyledProperty<UiShellNavKind> LayoutModeProperty =
        AvaloniaProperty.Register<GalleryNav, UiShellNavKind>(nameof(LayoutMode), UiShellNavKind.Fluent);

    public static readonly StyledProperty<string?> SelectedKeyProperty =
        AvaloniaProperty.Register<GalleryNav, string?>(nameof(SelectedKey), "Home",
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<double> PaneWidthProperty =
        AvaloniaProperty.Register<GalleryNav, double>(nameof(PaneWidth), 88);

    public static readonly StyledProperty<bool> IsHeaderVisibleProperty =
        AvaloniaProperty.Register<GalleryNav, bool>(nameof(IsHeaderVisible));

    public static readonly StyledProperty<string> SearchTextProperty =
        AvaloniaProperty.Register<GalleryNav, string>(nameof(SearchText), string.Empty,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<string> SearchPlaceholderProperty =
        AvaloniaProperty.Register<GalleryNav, string>(nameof(SearchPlaceholder), "搜索…");

    public static readonly StyledProperty<bool> IsSearchEnabledProperty =
        AvaloniaProperty.Register<GalleryNav, bool>(nameof(IsSearchEnabled), true);

    private readonly Border _header = new() { IsVisible = false, Padding = new Thickness(8, 10, 8, 4) };
    private readonly Grid _headerRow = new();
    // 主轨 / 页脚共用水平边距，保证 Expanded 下图标文字左右对齐
    private readonly StackPanel _rail = new()
    {
        Spacing = 4,
        Margin = new Thickness(8, 12, 8, 8),
        HorizontalAlignment = HorizontalAlignment.Stretch
    };
    private readonly StackPanel _footer = new()
    {
        Spacing = 4,
        Margin = new Thickness(8, 0, 8, 12),
        HorizontalAlignment = HorizontalAlignment.Stretch
    };
    private readonly List<(NavVisual Visual, GalleryNavEntry Entry)> _visuals = new();

    private readonly Button _layoutButton = new()
    {
        Width = 32,
        Height = 32,
        Padding = new Thickness(4),
        Appearance = ControlAppearance.Transparent,
        ShowContent = false,
        Icon = Symbol.Menu
    };
    private readonly TextBox _searchBox = new()
    {
        IsIconEnabled = true,
        Icon = Symbol.Search,
        IconPlacement = IconPlacement.Left,
        MinHeight = 32,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly Button _searchIconButton = new()
    {
        Width = 32,
        Height = 32,
        Padding = new Thickness(4),
        IsVisible = false,
        Appearance = ControlAppearance.Transparent,
        ShowContent = false,
        Icon = Symbol.Search
    };
    private readonly Popup _searchPopup = new()
    {
        Placement = PlacementMode.Bottom,
        IsLightDismissEnabled = true
    };
    private readonly TextBox _popupSearchBox = new()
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
        ClipToBounds = false;
        BorderThickness = new Thickness(0, 0, 1, 0);
        Focusable = false;

        _layoutButton.Click += (_, _) => CycleLayoutMode();
        _searchIconButton.Click += (_, _) => OpenSearchPopup();

        _searchBox.PlaceholderText = SearchPlaceholder;
        _popupSearchBox.PlaceholderText = SearchPlaceholder;
        HookSearchBox(_searchBox);
        HookSearchBox(_popupSearchBox);

        var popupChrome = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 4, 0, 0),
            Child = _popupSearchBox
        };
        _searchPopup.Child = popupChrome;
        _searchPopup.PlacementTarget = _searchIconButton;

        _header.Child = _headerRow;
        ApplyHeaderLayout();

        var dock = new DockPanel { ClipToBounds = false, Focusable = false };
        DockPanel.SetDock(_header, Dock.Top);
        DockPanel.SetDock(_footer, Dock.Bottom);
        _header.Focusable = false;
        _footer.Focusable = false;
        _rail.Focusable = false;
        dock.Children.Add(_header);
        dock.Children.Add(_footer);
        dock.Children.Add(new ScrollViewer
        {
            Content = _rail,
            Focusable = false,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            ClipToBounds = false
        });
        var root = new Panel { ClipToBounds = false, Focusable = false };
        root.Children.Add(dock);
        root.Children.Add(_searchPopup);
        Child = root;

        Items.CollectionChanged += (_, _) => Rebuild();
        FlyTheme.Track(this, () =>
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
        get => GetValue(LayoutModeProperty);
        set => SetValue(LayoutModeProperty, value);
    }

    public string? SelectedKey
    {
        get => GetValue(SelectedKeyProperty);
        set => SetValue(SelectedKeyProperty, value);
    }

    public double PaneWidth
    {
        get => GetValue(PaneWidthProperty);
        private set => SetValue(PaneWidthProperty, value);
    }

    public bool IsHeaderVisible
    {
        get => GetValue(IsHeaderVisibleProperty);
        set => SetValue(IsHeaderVisibleProperty, value);
    }

    public string SearchText
    {
        get => GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public string SearchPlaceholder
    {
        get => GetValue(SearchPlaceholderProperty);
        set => SetValue(SearchPlaceholderProperty, value);
    }

    public bool IsSearchEnabled
    {
        get => GetValue(IsSearchEnabledProperty);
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

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LayoutModeProperty)
            Rebuild();
        else if (change.Property == SelectedKeyProperty)
            ApplySelection();
        else if (change.Property == IsHeaderVisibleProperty)
            ApplyHeaderVisibility();
        else if (change.Property == SearchPlaceholderProperty)
        {
            _searchBox.PlaceholderText = SearchPlaceholder;
            _popupSearchBox.PlaceholderText = SearchPlaceholder;
        }
        else if (change.Property == IsSearchEnabledProperty)
            ApplyHeaderLayout();
        else if (change.Property == SearchTextProperty && !_suppressSearchEvent)
        {
            SyncSearchBoxes(SearchText);
            var trimmed = (SearchText ?? "").Trim();
            RaiseSearch(trimmed, string.IsNullOrEmpty(trimmed)
                ? GalleryNavSearchTrigger.Cleared
                : GalleryNavSearchTrigger.TextChanged);
        }
    }

    private void HookSearchBox(TextBox box)
    {
        box.TextChanged += (_, _) =>
        {
            if (_suppressSearchEvent) return;
            if (!string.Equals(SearchText, box.Text, StringComparison.Ordinal))
                SearchText = box.Text ?? "";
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
        SearchQueryChanged?.Invoke(this, new GalleryNavSearchEventArgs(query, trigger));

    private void ApplyHeaderVisibility()
    {
        _header.IsVisible = IsHeaderVisible;
        if (IsHeaderVisible)
            ApplyHeaderLayout();
    }

    private void OpenSearchPopup()
    {
        if (!IsSearchEnabled) return;
        _searchPopup.PlacementTarget = _searchIconButton.IsVisible ? _searchIconButton : this;
        SyncSearchBoxes(SearchText);
        _searchPopup.IsOpen = true;
        _popupSearchBox.Focus();
    }

    private void ApplyHeaderLayout()
    {
        var mode = LayoutMode;
        var compact = mode == UiShellNavKind.Compact;
        var expanded = mode == UiShellNavKind.Expanded;
        ToolTip.SetTip(_layoutButton, GalleryNavMetrics.LayoutToolTip(mode));

        _headerRow.Children.Clear();
        _headerRow.ColumnDefinitions.Clear();

        // Compact：仅布局；Fluent：布局+无边框搜索钮弹层；Expanded：布局+搜索框
        _searchBox.IsVisible = IsSearchEnabled && expanded;
        _searchIconButton.IsVisible = IsSearchEnabled && !compact && !expanded;

        if (compact)
        {
            _headerRow.ColumnDefinitions = new ColumnDefinitions("*");
            _layoutButton.HorizontalAlignment = HorizontalAlignment.Center;
            _layoutButton.Margin = new Thickness(0);
            Grid.SetColumn(_layoutButton, 0);
            _headerRow.Children.Add(_layoutButton);
            return;
        }

        _headerRow.ColumnDefinitions = new ColumnDefinitions("Auto,*");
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
        Background = ThemeBrush("LayerBrush") ?? Brushes.White;
        BorderBrush = ThemeBrush("StrokeSecondaryBrush") ?? Brushes.LightGray;
        if (_searchPopup.Child is Border chrome)
        {
            chrome.Background = ThemeBrush("PopupBackgroundBrush") ?? Brushes.White;
            chrome.BorderBrush = ThemeBrush("StrokePrimaryBrush") ?? Brushes.Gray;
        }
    }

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
            var visual = CreateItem(entry);
            _visuals.Add((visual, entry));
            if (entry.IsFooter)
                _footer.Children.Add(visual);
            else
                _rail.Children.Add(visual);
        }

        ApplySelection();
    }

    private NavVisual CreateItem(GalleryNavEntry entry)
    {
        var mode = LayoutMode;
        var symbol = ResolveSymbol(entry.Icon);
        var iconEl = new SymbolIcon
        {
            Symbol = symbol,
            IconSize = mode == UiShellNavKind.Compact ? 20 : 22,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        Control content = mode switch
        {
            UiShellNavKind.Expanded => new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Children =
                {
                    iconEl,
                    new TextBlock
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
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    iconEl,
                    new TextBlock
                    {
                        Text = entry.Header,
                        FontTypography = FontTypography.Caption,
                        Margin = new Thickness(0, 4, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextAlignment = TextAlignment.Center
                    }
                }
            }
        };

        var visual = new NavVisual(content, iconEl, mode);
        ToolTip.SetTip(visual, entry.CyclesLayout
            ? GalleryNavMetrics.LayoutToolTip(mode)
            : entry.ToolTip ?? entry.Header);
        visual.Clicked += () => OnItemTapped(entry);
        return visual;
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
        foreach (var (visual, entry) in _visuals)
        {
            visual.IsSelected = entry.Selectable
                && !string.IsNullOrEmpty(entry.Key)
                && string.Equals(entry.Key, key, StringComparison.Ordinal);
        }
    }

    private static Symbol ResolveSymbol(object? icon) => icon switch
    {
        Symbol s => s,
        string name when Enum.TryParse<Symbol>(name, true, out var parsed) => parsed,
        _ => Symbol.Placeholder
    };

    private static IBrush? ThemeBrush(string key)
    {
        if (AvaApp.Current?.TryGetResource(key, AvaApp.Current.ActualThemeVariant, out var v) == true
            && v is IBrush b)
            return b;
        return null;
    }

    private sealed class NavVisual : Border
    {
        private readonly Border _accent;
        private readonly SymbolIcon _icon;
        private bool _selected;
        private bool _hover;

        public NavVisual(Control content, SymbolIcon icon, UiShellNavKind layout)
        {
            _icon = icon;
            content.Margin = layout switch
            {
                UiShellNavKind.Expanded => new Thickness(12, 10),
                UiShellNavKind.Compact => new Thickness(8, 12),
                _ => new Thickness(6, 10)
            };
            content.HorizontalAlignment = layout == UiShellNavKind.Expanded
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Center;
            content.VerticalAlignment = VerticalAlignment.Center;

            _accent = new Border
            {
                Width = 3,
                Height = 16,
                CornerRadius = new CornerRadius(1.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0),
                IsVisible = false,
                IsHitTestVisible = false
            };

            Child = new Grid { Children = { _accent, content } };
            CornerRadius = new CornerRadius(10);
            Margin = new Thickness(0, 2);
            Padding = new Thickness(0);
            ClipToBounds = false;
            Focusable = false;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            Cursor = new Cursor(StandardCursorType.Hand);
            Background = Brushes.Transparent;

            IconInteraction.SetTrack(this, true);
            PointerEntered += (_, _) => { _hover = true; ApplyChrome(); };
            PointerExited += (_, _) => { _hover = false; ApplyChrome(); };
            PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
                Clicked?.Invoke();
                e.Handled = true;
            };
        }

        public bool IsSelected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                ApplyChrome();
            }
        }

        public Action? Clicked { get; set; }

        private void ApplyChrome()
        {
            IconInteraction.SetIsSelected(this, _selected);
            if (!_hover)
            {
                _icon.IsContainerHovered = false;
                _icon.IsContainerPressed = false;
                _icon.IsSelected = _selected;
                _icon.RefreshInteractionVisual();
            }

            if (_selected)
            {
                Background = ThemeBrush("AccentLightBrush") ?? ThemeBrush("ControlFillHoverBrush") ?? Brushes.Transparent;
                _accent.Background = ThemeBrush("AccentBrush") ?? Brushes.DodgerBlue;
                _accent.IsVisible = true;
                return;
            }

            _accent.IsVisible = false;
            Background = _hover
                ? ThemeBrush("ControlFillHoverBrush") ?? Brushes.Transparent
                : Brushes.Transparent;
        }
    }
}
