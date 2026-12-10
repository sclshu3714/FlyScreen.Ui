using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Adaptive;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using FlyScreen.Ui.Theme;
using FlyScreen.Ui.Typography;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// Gallery 左侧导航轨：主列表 + 页脚，支持 Fluent/Expanded/Compact，
/// 通过 <see cref="Items"/> 动态添加配置。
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

    private readonly StackPanel _rail = new() { Spacing = 4, Margin = new Thickness(8, 12, 8, 8) };
    private readonly StackPanel _footer = new() { Spacing = 4, Margin = new Thickness(8, 0, 8, 12) };
    private readonly List<(NavVisual Visual, GalleryNavEntry Entry)> _visuals = new();

    public GalleryNav()
    {
        ClipToBounds = false;
        BorderThickness = new Thickness(0, 0, 1, 0);
        var dock = new DockPanel { ClipToBounds = false };
        DockPanel.SetDock(_footer, Dock.Bottom);
        dock.Children.Add(_footer);
        dock.Children.Add(new ScrollViewer
        {
            Content = _rail,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            ClipToBounds = false
        });
        Child = dock;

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

    public event EventHandler<GalleryNavItemEventArgs>? ItemInvoked;
    public event EventHandler? LayoutModeChanged;

    public void CycleLayoutMode()
    {
        LayoutMode = GalleryNavMetrics.Cycle(LayoutMode);
        LayoutModeChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LayoutModeProperty)
            Rebuild();
        else if (change.Property == SelectedKeyProperty)
            ApplySelection();
    }

    private void ApplyChrome()
    {
        Background = ThemeBrush("LayerBrush") ?? Brushes.White;
        BorderBrush = ThemeBrush("StrokeSecondaryBrush") ?? Brushes.LightGray;
    }

    private void Rebuild()
    {
        PaneWidth = GalleryNavMetrics.PaneWidth(LayoutMode);
        Width = PaneWidth;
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
            Foreground = ThemeBrush("TextPrimaryBrush") ?? Brushes.Black,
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

        var visual = new NavVisual(content, mode);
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
        private bool _selected;
        private bool _hover;

        public NavVisual(Control content, UiShellNavKind layout)
        {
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
            HorizontalAlignment = HorizontalAlignment.Stretch;
            Cursor = new Cursor(StandardCursorType.Hand);
            Background = Brushes.Transparent;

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
