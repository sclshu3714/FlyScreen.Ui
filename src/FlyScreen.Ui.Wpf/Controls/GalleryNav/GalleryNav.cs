using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Themes;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// Gallery 左侧导航轨：主列表 + 页脚，支持 Fluent/Expanded/Compact，
/// 通过 <see cref="Items"/> 动态添加配置。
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

    public static readonly RoutedEvent ItemInvokedEvent = EventManager.RegisterRoutedEvent(
        nameof(ItemInvoked), RoutingStrategy.Bubble, typeof(EventHandler<GalleryNavItemRoutedEventArgs>), typeof(GalleryNav));

    public static readonly RoutedEvent LayoutModeChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(LayoutModeChanged), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(GalleryNav));

    private readonly StackPanel _rail = new();
    private readonly StackPanel _footer = new();
    private readonly List<(Border View, Border Accent, GalleryNavEntry Entry)> _visuals = new();

    public GalleryNav()
    {
        BorderThickness = new Thickness(0, 0, 1, 0);
        SnapsToDevicePixels = true;

        var dock = new DockPanel();
        DockPanel.SetDock(_footer, Dock.Bottom);
        _footer.Margin = new Thickness(0, 0, 0, 12);
        dock.Children.Add(_footer);
        dock.Children.Add(new ScrollViewer
        {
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

    public void CycleLayoutMode()
    {
        LayoutMode = GalleryNavMetrics.Cycle(LayoutMode);
        RaiseEvent(new RoutedEventArgs(LayoutModeChangedEvent, this));
    }

    private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((GalleryNav)d).Rebuild();

    private static void OnSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((GalleryNav)d).ApplySelection();

    private void ApplyChrome()
    {
        Background = TryFindResource("LayerBrush") as Brush ?? Brushes.White;
        BorderBrush = TryFindResource("StrokeSecondaryBrush") as Brush ?? Brushes.LightGray;
    }

    /// <summary>壁纸模式可由宿主覆盖背景（ARGB Layer）。</summary>
    public void SetChromeBackground(Brush brush) => Background = brush;

    private void Rebuild()
    {
        PaneWidth = GalleryNavMetrics.PaneWidth(LayoutMode);
        Width = PaneWidth;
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

    private (Border Item, Border Accent) CreateItem(GalleryNavEntry entry)
    {
        var mode = LayoutMode;
        var symbol = ResolveSymbol(entry.Icon);
        var iconEl = new SymbolIcon
        {
            Symbol = symbol,
            FontSize = mode == UiShellNavKind.Compact ? 20 : 22,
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
            Child = grid,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ToolTip = entry.CyclesLayout
                ? GalleryNavMetrics.LayoutToolTip(mode)
                : entry.ToolTip ?? entry.Header
        };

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

        return (item, accent);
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

        foreach (var (view, accent, entry) in _visuals)
        {
            var on = entry.Selectable
                && !string.IsNullOrEmpty(entry.Key)
                && string.Equals(entry.Key, key, StringComparison.Ordinal);
            view.Background = on ? selectedBg : Brushes.Transparent;
            accent.Background = accentBrush;
            accent.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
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
