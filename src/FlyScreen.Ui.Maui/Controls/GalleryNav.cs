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
/// Gallery 左侧导航轨：主列表 + 页脚，支持 Fluent/Expanded/Compact，
/// 通过 <see cref="Items"/> 动态添加配置。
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

    private readonly VerticalStackLayout _rail = new() { Spacing = 4 };
    private readonly VerticalStackLayout _footer = new() { Spacing = 4 };
    private readonly List<(Border View, BoxView Accent, GalleryNavEntry Entry)> _visuals = new();

    public GalleryNav()
    {
        StrokeThickness = 0;
        Padding = 0;
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;

        var root = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        root.Add(new ScrollView
        {
            Content = _rail,
            Padding = new Thickness(8, 12, 8, 8),
            Orientation = ScrollOrientation.Vertical
        }, 0, 0);
        root.Add(_footer, 0, 1);
        _footer.Padding = new Thickness(8, 0, 8, 12);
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

    /// <summary>导航条目；可随时 Add/Clear/Insert。</summary>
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

    /// <summary>由 LayoutMode 推导，便于宿主绑定列宽。</summary>
    public double PaneWidth
    {
        get => (double)GetValue(PaneWidthProperty);
        private set => SetValue(PaneWidthProperty, value);
    }

    public event EventHandler<GalleryNavItemEventArgs>? ItemInvoked;
    public event EventHandler? LayoutModeChanged;

    public void CycleLayoutMode()
    {
        LayoutMode = GalleryNavMetrics.Cycle(LayoutMode);
        LayoutModeChanged?.Invoke(this, EventArgs.Empty);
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
        _rail.Children.Clear();
        _footer.Children.Clear();
        _visuals.Clear();

        foreach (var entry in Items)
        {
            var (view, accent) = CreateItem(entry);
            _visuals.Add((view, accent, entry));
            if (entry.IsFooter)
                _footer.Children.Add(view);
            else
                _rail.Children.Add(view);
        }

        ApplySelection();
    }

    private (Border Item, BoxView Accent) CreateItem(GalleryNavEntry entry)
    {
        var mode = LayoutMode;
        var symbol = ResolveSymbol(entry.Icon);
        var icon = new SymbolIcon(symbol)
        {
            IconSize = mode == UiShellNavKind.Compact ? 20 : 22,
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

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) =>
        {
            if (!accent.IsVisible)
                item.BackgroundColor = ThemeColors.Get("ControlFillHover", Colors.Transparent);
        };
        pointer.PointerExited += (_, _) => ApplySelection();
        item.GestureRecognizers.Add(pointer);

        return (item, accent);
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

        foreach (var (view, accent, entry) in _visuals)
        {
            var on = entry.Selectable
                && !string.IsNullOrEmpty(entry.Key)
                && string.Equals(entry.Key, key, StringComparison.Ordinal);
            view.BackgroundColor = on ? selectedBg : Colors.Transparent;
            accent.Color = accentColor;
            accent.IsVisible = on;
        }
    }

    private static Symbol ResolveSymbol(object? icon) => icon switch
    {
        Symbol s => s,
        string name when Enum.TryParse<Symbol>(name, true, out var parsed) => parsed,
        _ => Symbol.Placeholder
    };
}
