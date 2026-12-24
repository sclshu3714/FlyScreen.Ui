using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using FlyScreen.Ui.Docking;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// VS 风格停靠容器：环绕中心内容提供四条停靠带与中心文档区，
/// 每个 <see cref="DockPane"/> 支持 Docked / Float / AutoHide / Tabbed / Document 五种形态。
/// </summary>
public class DockLayout : Grid
{
    private readonly ObservableCollection<DockPane> _panes = new();
    private readonly List<DockPane> _closedPanes = new();
    private Grid? _overlay;
    private DockPane? _openAutoHide;
    private DockPane? _activeDocument;
    private DispatcherTimer? _closeTimer;
    private UIElement? _centerContent;

    public DockLayout()
    {
        Background = Brushes.Transparent;
        Panes = new ReadOnlyObservableCollection<DockPane>(_panes);
        ClosedPanes = _closedPanes.AsReadOnly();
    }

    /// <summary>所有面板（按添加顺序）。</summary>
    public ReadOnlyObservableCollection<DockPane> Panes { get; }

    /// <summary>已关闭的面板，可通过 <see cref="RestorePane"/> 重新显示。</summary>
    public ReadOnlyCollection<DockPane> ClosedPanes { get; }

    /// <summary>中心主内容（预览区等）。存在文档面板时作为文档区的第一个标签。</summary>
    public UIElement? CenterContent
    {
        get => _centerContent;
        set
        {
            if (ReferenceEquals(_centerContent, value)) return;
            _centerContent = value;
            Rebuild();
        }
    }

    /// <summary>中心主内容在文档区标签条上的标题。</summary>
    public string CenterTitle { get; set; } = "主视图";

    /// <summary>面板容器圆角。</summary>
    public CornerRadius PaneCornerRadius { get; set; } = new CornerRadius(8);

    /// <summary>面板容器外边距。</summary>
    public Thickness PaneMargin { get; set; } = new Thickness(6);

    /// <summary>是否允许拖动停靠带与中心之间的分隔条调整尺寸（DockLayout 自身能力，不依赖 GridSplitter）。</summary>
    public bool CanResize { get; set; } = true;

    /// <summary>拖动分隔条时停靠带允许的最小尺寸。</summary>
    public double MinPaneSize { get; set; } = DockLayoutDefaults.MinSize;

    public void AddPane(DockPane pane)
    {
        pane.Owner = this;
        if (!_panes.Contains(pane)) _panes.Add(pane);
        Rebuild();
    }

    public void RemovePane(DockPane pane)
    {
        CloseFloatWindow(pane);
        pane.Owner = null;
        _panes.Remove(pane);
        if (!_closedPanes.Contains(pane)) _closedPanes.Add(pane);
        Rebuild();
    }

    /// <summary>重新显示此前关闭的面板（默认回到原停靠边）。</summary>
    public void RestorePane(DockPane pane, DockSide? side = null)
    {
        if (_panes.Contains(pane)) return;
        _closedPanes.Remove(pane);
        pane.Owner = this;
        pane.Mode = DockPaneMode.Docked;
        if (side is not null) pane.Side = side.Value;
        else if (pane.Side == DockSide.Center) pane.Side = DockSide.Right;
        _panes.Add(pane);
        pane.IsActive = true;
        Rebuild();
    }

    /// <summary>切换面板形态。传 side 时同时改停靠边。</summary>
    public void SetMode(DockPane pane, DockPaneMode mode, DockSide? side = null)
    {
        if (side is not null) pane.Side = side.Value;
        switch (mode)
        {
            case DockPaneMode.Float:
                Float(pane);
                return;
            case DockPaneMode.Document:
                CloseFloatWindow(pane);
                pane.Mode = DockPaneMode.Document;
                pane.Side = DockSide.Center;
                pane.IsActive = true;
                _activeDocument = pane;
                Rebuild();
                return;
            default:
                CloseFloatWindow(pane);
                pane.Mode = mode;
                if (pane.Side == DockSide.Center) pane.Side = DockSide.Right;
                Rebuild();
                return;
        }
    }

    /// <summary>把浮动面板收回停靠带。</summary>
    public void Dock(DockPane pane)
    {
        CloseFloatWindow(pane);
        pane.Mode = DockPaneMode.Docked;
        if (pane.Side == DockSide.Center) pane.Side = DockSide.Right;
        Rebuild();
    }

    /// <summary>浮动为独立顶层窗口（可拖出主窗口、移到其它显示器）。</summary>
    public void Float(DockPane pane)
    {
        if (!pane.CanFloat) return;
        if (pane.FloatWindow is not null)
        {
            pane.FloatWindow.Activate();
            return;
        }

        DetachContent(pane);
        var previousMode = pane.Mode == DockPaneMode.Float ? DockPaneMode.Docked : pane.Mode;

        var win = new Window
        {
            Title = pane.Title,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.CanResizeWithGrip,
            ShowInTaskbar = true,
            Width = Math.Max(280, pane.Size),
            Height = 380,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Content = BuildPaneShell(pane, floating: true)
        };

        var owner = Window.GetWindow(this);
        if (owner is not null && !ReferenceEquals(owner, win))
        {
            win.Owner = owner;
            // 浮窗从原停靠位置附近出现，便于拖出主窗口或移到另一块显示器
            var anchor = owner.PointToScreen(new Point(0, 0));
            var scale = VisualTreeHelper.GetDpi(owner);
            var left = anchor.X / scale.DpiScaleX;
            var top = anchor.Y / scale.DpiScaleY;
            var width = owner.ActualWidth;
            var height = owner.ActualHeight;
            win.Left = pane.Side switch
            {
                DockSide.Left => left + 40,
                DockSide.Top => left + 120,
                DockSide.Bottom => left + 120,
                _ => Math.Max(left + 40, left + width - win.Width - 80)
            };
            win.Top = pane.Side switch
            {
                DockSide.Top => top + 80,
                DockSide.Left => top + 120,
                DockSide.Bottom => Math.Max(top + 60, top + height - win.Height - 140),
                _ => top + 90
            };
        }

        pane.FloatWindow = win;
        pane.Mode = DockPaneMode.Float;
        win.Closed += (_, _) =>
        {
            pane.FloatWindow = null;
            if (pane.Mode == DockPaneMode.Float) pane.Mode = previousMode;
            Rebuild();
        };

        Rebuild();
        win.Show();
    }

    /// <summary>重建整个停靠布局。内容会自动从旧宿主迁移。</summary>
    public void Rebuild()
    {
        _closeTimer?.Stop();
        _overlay = null;
        _openAutoHide = null;

        foreach (var pane in _panes.Where(p => p.Mode != DockPaneMode.Float))
            DetachContent(pane);

        if (_centerContent is FrameworkElement center) Detach(center);

        Children.Clear();

        var docked = _panes.Where(p => p.Mode is DockPaneMode.Docked or DockPaneMode.Tabbed).ToList();
        var documents = _panes.Where(p => p.Mode == DockPaneMode.Document).ToList();
        var autoHides = _panes.Where(p => p.Mode == DockPaneMode.AutoHide).ToList();

        if (_activeDocument is not null && !documents.Contains(_activeDocument)) _activeDocument = null;
        if (_activeDocument is null && documents.Count > 0) _activeDocument = documents[0];

        var left = docked.Where(p => p.Side == DockSide.Left).ToList();
        var right = docked.Where(p => p.Side == DockSide.Right).ToList();
        var top = docked.Where(p => p.Side == DockSide.Top).ToList();
        var bottom = docked.Where(p => p.Side != DockSide.Left && p.Side != DockSide.Right && p.Side != DockSide.Top).ToList();

        var leftHide = autoHides.Where(p => p.Side == DockSide.Left).ToList();
        var rightHide = autoHides.Where(p => p.Side == DockSide.Right || p.Side == DockSide.Center).ToList();
        var topHide = autoHides.Where(p => p.Side == DockSide.Top).ToList();
        var bottomHide = autoHides.Where(p => p.Side == DockSide.Bottom).ToList();

        var surface = new Grid();
        for (var i = 0; i < 5; i++)
        {
            surface.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            surface.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        surface.RowDefinitions[1].Height = new GridLength(BandThickness(top));
        surface.RowDefinitions[2].Height = new GridLength(1, GridUnitType.Star);
        surface.RowDefinitions[3].Height = new GridLength(BandThickness(bottom));
        surface.ColumnDefinitions[1].Width = new GridLength(BandThickness(left));
        surface.ColumnDefinitions[2].Width = new GridLength(1, GridUnitType.Star);
        surface.ColumnDefinitions[3].Width = new GridLength(BandThickness(right));

        Place(surface, BuildCenter(documents), 2, 2);
        if (top.Count > 0)
        {
            Place(surface, BuildBand(top), 1, 2);
            AddSplitter(surface, 1, 2, vertical: false, DockSide.Top, top);
        }
        if (bottom.Count > 0)
        {
            Place(surface, BuildBand(bottom), 3, 2);
            AddSplitter(surface, 3, 2, vertical: false, DockSide.Bottom, bottom);
        }
        // 左右停靠带贯穿上/中/下三行：底部带只占中心列，两侧带一直铺到窗口底边，
        // 避免右下 / 左下留下没有归属的空白格（VS 通用停靠行为）。
        if (left.Count > 0)
        {
            Place(surface, BuildBand(left), 1, 1, rowSpan: 3);
            AddSplitter(surface, 1, 1, vertical: true, DockSide.Left, left, rowSpan: 3);
        }
        if (right.Count > 0)
        {
            Place(surface, BuildBand(right), 1, 3, rowSpan: 3);
            AddSplitter(surface, 1, 3, vertical: true, DockSide.Right, right, rowSpan: 3);
        }
        // 顶部 / 底部自动隐藏条横跨整行（含两侧停靠带与竖条所占列），
        // 否则面板收起后底部行的右端会重新露出空白格。
        if (topHide.Count > 0) Place(surface, BuildAutoHideStrip(DockSide.Top, topHide), 0, 0, columnSpan: 5);
        if (bottomHide.Count > 0) Place(surface, BuildAutoHideStrip(DockSide.Bottom, bottomHide), 4, 0, columnSpan: 5);
        // 左右自动隐藏条同样贯穿三行，避免收起后右下 / 左下再露出空白格
        if (leftHide.Count > 0) Place(surface, BuildAutoHideStrip(DockSide.Left, leftHide), 1, 0, rowSpan: 3);
        if (rightHide.Count > 0) Place(surface, BuildAutoHideStrip(DockSide.Right, rightHide), 1, 4, rowSpan: 3);

        Children.Add(surface);

        _overlay = new Grid { Background = Brushes.Transparent, Visibility = Visibility.Collapsed };
        Panel.SetZIndex(_overlay, 50);
        Children.Add(_overlay);
    }

    // ---------- 布局构建 ----------

    private static double BandThickness(IReadOnlyList<DockPane> panes) =>
        panes.Count == 0 ? 0d : Math.Max(DockLayoutDefaults.MinSize, panes.Max(p => p.Size));

    private static void Place(Grid grid, UIElement child, int row, int column,
        int rowSpan = 1, int columnSpan = 1)
    {
        Grid.SetRow(child, row);
        Grid.SetColumn(child, column);
        if (rowSpan > 1) Grid.SetRowSpan(child, rowSpan);
        if (columnSpan > 1) Grid.SetColumnSpan(child, columnSpan);
        grid.Children.Add(child);
    }

    /// <summary>在停靠带与中心之间插入可拖动分隔条，拖动结束后把尺寸写回面板。</summary>
    private void AddSplitter(Grid surface, int row, int column, bool vertical, DockSide side,
        IReadOnlyList<DockPane> panes, int rowSpan = 1)
    {
        // 完全透明的热区：只负责命中与光标，不绘制任何分隔线；
        // 视觉上就是面板卡片边框本身可拖（与 VS 一致）。
        var handle = new Border
        {
            Background = Brushes.Transparent,
            Cursor = vertical ? Cursors.SizeWE : Cursors.SizeNS
        };

        if (vertical)
        {
            handle.Width = 8;
            handle.HorizontalAlignment = side == DockSide.Right
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Right;
            handle.Margin = side == DockSide.Right
                ? new Thickness(-4, 0, 0, 0)
                : new Thickness(0, 0, -4, 0);
        }
        else
        {
            handle.Height = 8;
            handle.VerticalAlignment = side == DockSide.Bottom
                ? VerticalAlignment.Top
                : VerticalAlignment.Bottom;
            handle.Margin = side == DockSide.Bottom
                ? new Thickness(0, -4, 0, 0)
                : new Thickness(0, 0, 0, -4);
        }

        var startSize = 0d;
        var origin = new Point();
        var dragging = false;

        void EndDrag()
        {
            if (!dragging) return;
            dragging = false;
            if (handle.IsMouseCaptured) handle.ReleaseMouseCapture();

            var size = vertical
                ? surface.ColumnDefinitions[column].ActualWidth
                : surface.RowDefinitions[row].ActualHeight;
            var clamped = Math.Max(MinPaneSize, size);
            foreach (var pane in panes) pane.Size = clamped;
            if (Math.Abs(clamped - size) > 0.5) Rebuild();
        }

        handle.MouseLeftButtonDown += (_, e) =>
        {
            if (!CanResize) return;
            startSize = vertical
                ? surface.ColumnDefinitions[column].ActualWidth
                : surface.RowDefinitions[row].ActualHeight;
            origin = e.GetPosition(surface);
            dragging = true;
            handle.CaptureMouse();
            e.Handled = true;
        };

        handle.MouseMove += (_, e) =>
        {
            if (!dragging) return;
            var point = e.GetPosition(surface);
            var delta = vertical ? point.X - origin.X : point.Y - origin.Y;
            var size = side is DockSide.Right or DockSide.Bottom
                ? startSize - delta
                : startSize + delta;
            size = Math.Max(MinPaneSize, size);

            if (vertical) surface.ColumnDefinitions[column].Width = new GridLength(size);
            else surface.RowDefinitions[row].Height = new GridLength(size);
        };

        handle.MouseLeftButtonUp += (_, e) =>
        {
            EndDrag();
            e.Handled = true;
        };

        handle.LostMouseCapture += (_, _) => EndDrag();

        Place(surface, handle, row, column, rowSpan: rowSpan);
    }

    private FrameworkElement BuildCenter(IReadOnlyList<DockPane> documents)
    {
        if (documents.Count == 0)
            return _centerContent as FrameworkElement ?? new Grid();

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var strip = new Grid();
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tabs = new StackPanel { Orientation = Orientation.Horizontal };
        tabs.Children.Add(BuildTabItem(CenterTitle, _activeDocument is null, () =>
        {
            _activeDocument = null;
            Rebuild();
        }));
        foreach (var document in documents)
        {
            var captured = document;
            tabs.Children.Add(BuildTabItem(document.Title, ReferenceEquals(_activeDocument, document), () =>
            {
                _activeDocument = captured;
                Rebuild();
            }));
        }
        strip.Children.Add(tabs);

        var active = _activeDocument;
        if (active is not null)
        {
            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            foreach (var action in BuildPaneActions(active, floating: false)) actions.Children.Add(action);
            Grid.SetColumn(actions, 1);
            strip.Children.Add(actions);
        }
        Grid.SetRow(strip, 0);
        root.Children.Add(strip);

        var presenter = new ContentControl { Content = active?.Content ?? _centerContent };
        Grid.SetRow(presenter, 1);
        root.Children.Add(presenter);
        return root;
    }

    private FrameworkElement BuildBand(IReadOnlyList<DockPane> panes)
    {
        var active = panes.FirstOrDefault(p => p.IsActive) ?? panes[0];
        foreach (var pane in panes) pane.IsActive = ReferenceEquals(pane, active);

        var body = panes.Count == 1
            ? BuildPaneHost(active, floating: false)
            : BuildTabGroup(panes, active);

        var shell = new Border
        {
            Child = body,
            Margin = PaneMargin,
            CornerRadius = PaneCornerRadius,
            BorderThickness = new Thickness(1)
        };
        shell.SetResourceReference(Border.BackgroundProperty, "CardBackgroundBrush");
        shell.SetResourceReference(Border.BorderBrushProperty, "StrokeSecondaryBrush");
        return shell;
    }

    private FrameworkElement BuildTabGroup(IReadOnlyList<DockPane> panes, DockPane active)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var strip = new Grid();
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tabs = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var pane in panes)
        {
            var captured = pane;
            tabs.Children.Add(BuildTabItem(pane.Title, ReferenceEquals(pane, active), () =>
            {
                foreach (var p in panes) p.IsActive = ReferenceEquals(p, captured);
                Rebuild();
            }));
        }
        strip.Children.Add(tabs);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        foreach (var action in BuildPaneActions(active, floating: false)) actions.Children.Add(action);
        Grid.SetColumn(actions, 1);
        strip.Children.Add(actions);

        Grid.SetRow(strip, 0);
        root.Children.Add(strip);

        var presenter = new ContentControl { Content = active.Content };
        Grid.SetRow(presenter, 1);
        root.Children.Add(presenter);
        return root;
    }

    private FrameworkElement BuildPaneHost(DockPane pane, bool floating)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = BuildPaneHeader(pane, floating);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var presenter = new ContentControl { Content = pane.Content };
        Grid.SetRow(presenter, 1);
        root.Children.Add(presenter);
        return root;
    }

    private FrameworkElement BuildPaneShell(DockPane pane, bool floating)
    {
        var shell = new Border
        {
            Child = BuildPaneHost(pane, floating),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1)
        };
        shell.SetResourceReference(Border.BackgroundProperty, "CardBackgroundBrush");
        shell.SetResourceReference(Border.BorderBrushProperty, "StrokePrimaryBrush");
        return shell;
    }

    private FrameworkElement BuildPaneHeader(DockPane pane, bool floating)
    {
        var header = new Grid
        {
            Height = DockLayoutDefaults.PaneHeaderHeight,
            Background = Brushes.Transparent
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var title = new TextBlock
        {
            Text = pane.Title,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 6, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        header.Children.Add(title);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        foreach (var action in BuildPaneActions(pane, floating)) actions.Children.Add(action);
        Grid.SetColumn(actions, 1);
        header.Children.Add(actions);

        header.ContextMenu = BuildPaneMenu(pane);
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (floating)
            {
                if (e.ClickCount == 2) Dock(pane);
                else pane.FloatWindow?.DragMove();
                e.Handled = true;
            }
            else if (e.ClickCount == 2)
            {
                Float(pane);
                e.Handled = true;
            }
        };

        var shell = new Border
        {
            Child = header,
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        shell.SetResourceReference(Border.BorderBrushProperty, "StrokeSecondaryBrush");
        return shell;
    }

    private IEnumerable<FrameworkElement> BuildPaneActions(DockPane pane, bool floating)
    {
        if (floating)
        {
            yield return IconButton(IconCodes.DockWindow, "停靠回主窗口", () => Dock(pane));
            if (pane.CanAutoHide)
                yield return IconButton(IconCodes.Pin, "自动隐藏", () => SetMode(pane, DockPaneMode.AutoHide));
            yield return MoreButton(pane);
            yield break;
        }

        if (pane.Mode == DockPaneMode.AutoHide)
        {
            // 图钉横向 = 当前处于自动隐藏；点击钉成竖直即恢复停靠
            yield return IconButton(IconCodes.Pin, "取消自动隐藏", () => Dock(pane), rotate: -90);
            if (pane.CanFloat)
                yield return IconButton(IconCodes.OpenInNew, "浮动为独立窗口", () => Float(pane));
            if (pane.CanClose)
                yield return IconButton(IconCodes.Close, "关闭面板", () => RemovePane(pane));
            yield return MoreButton(pane);
            yield break;
        }

        // 图钉竖直 = 已停靠，点击变横向即收起为自动隐藏
        if (pane.CanAutoHide)
            yield return IconButton(IconCodes.Pin, "自动隐藏", () => SetMode(pane, DockPaneMode.AutoHide));
        if (pane.CanFloat)
            yield return IconButton(IconCodes.OpenInNew, "浮动为独立窗口", () => Float(pane));
        if (pane.CanClose)
            yield return IconButton(IconCodes.Close, "关闭面板", () => RemovePane(pane));
        yield return MoreButton(pane);
    }

    private FrameworkElement MoreButton(DockPane pane)
    {
        var button = MakeIconButton(IconCodes.More, "停靠选项", null);
        button.Click += (_, _) =>
        {
            var menu = BuildPaneMenu(pane);
            menu.PlacementTarget = button;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        };
        return button;
    }

    private ContextMenu BuildPaneMenu(DockPane pane)
    {
        var menu = new ContextMenu();

        void Item(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }

        Item("停靠到左侧", () => SetMode(pane, DockPaneMode.Docked, DockSide.Left));
        Item("停靠到右侧", () => SetMode(pane, DockPaneMode.Docked, DockSide.Right));
        Item("停靠到顶部", () => SetMode(pane, DockPaneMode.Docked, DockSide.Top));
        Item("停靠到底部", () => SetMode(pane, DockPaneMode.Docked, DockSide.Bottom));
        menu.Items.Add(new Separator());
        Item("并入当前停靠带的标签组", () =>
        {
            var sameSide = _panes.FirstOrDefault(p =>
                !ReferenceEquals(p, pane) &&
                p.Mode is DockPaneMode.Docked or DockPaneMode.Tabbed &&
                p.Side == pane.Side);
            pane.Mode = DockPaneMode.Tabbed;
            pane.IsActive = true;
            if (sameSide is not null) sameSide.IsActive = false;
            Rebuild();
        });
        Item("浮动为独立窗口", () => Float(pane));
        Item("自动隐藏", () => SetMode(pane, DockPaneMode.AutoHide));
        menu.Items.Add(new Separator());
        Item("移入中心文档区", () => SetMode(pane, DockPaneMode.Document));
        return menu;
    }

    private FrameworkElement BuildTabItem(string title, bool active, Action onSelect)
    {
        var text = new TextBlock
        {
            Text = title,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, active ? "TextPrimaryBrush" : "TextSecondaryBrush");

        var tab = new Border
        {
            Child = text,
            Padding = new Thickness(11, 0, 11, 0),
            Height = DockLayoutDefaults.PaneHeaderHeight,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0, 0, 0, 2),
            BorderBrush = Brushes.Transparent,
            Cursor = Cursors.Hand
        };
        if (active) tab.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");

        tab.MouseEnter += (_, _) =>
        {
            if (!active) tab.SetResourceReference(Border.BackgroundProperty, "ControlFillBrush");
        };
        tab.MouseLeave += (_, _) =>
        {
            if (!active) tab.Background = Brushes.Transparent;
        };
        tab.MouseLeftButtonUp += (_, e) =>
        {
            onSelect();
            e.Handled = true;
        };
        return tab;
    }

    private FrameworkElement BuildAutoHideStrip(DockSide side, IReadOnlyList<DockPane> panes)
    {
        var vertical = side is DockSide.Left or DockSide.Right;
        var panel = new StackPanel { Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal };

        foreach (var pane in panes)
        {
            var text = new TextBlock
            {
                Text = pane.Title,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (vertical) text.Width = 18;
            text.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");

            var strip = new Border
            {
                Child = text,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                MinWidth = vertical ? 0 : 96,
                MinHeight = vertical ? 56 : 0,
                Margin = new Thickness(vertical ? 3 : 6, vertical ? 4 : 3, vertical ? 3 : 6, vertical ? 4 : 3)
            };
            var captured = pane;
            strip.MouseEnter += (_, _) => { OpenAutoHide(captured); };
            strip.MouseLeftButtonUp += (_, e) =>
            {
                OpenAutoHide(captured);
                e.Handled = true;
            };
            panel.Children.Add(strip);
        }

        var host = new Border { Child = panel };
        if (vertical) host.Width = DockLayoutDefaults.AutoHideStrip;
        else host.Height = DockLayoutDefaults.AutoHideStrip;
        host.SetResourceReference(Border.BackgroundProperty, "LayerBrush");
        return host;
    }

    private FrameworkElement IconButton(string iconCode, string tip, Action onClick, double rotate = 0) =>
        MakeIconButton(iconCode, tip, onClick, rotate);

    private System.Windows.Controls.Button MakeIconButton(string iconCode, string tip, Action? onClick, double rotate = 0)
    {
        var icon = new SymbolIcon
        {
            IconCode = iconCode,
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (Math.Abs(rotate) > 0.01)
        {
            icon.RenderTransformOrigin = new Point(0.5, 0.5);
            icon.RenderTransform = new RotateTransform(rotate);
        }

        var button = new System.Windows.Controls.Button
        {
            Width = 24,
            Height = 24,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Focusable = false,
            Cursor = Cursors.Hand,
            Content = icon,
            ToolTip = tip,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        if (onClick is not null) button.Click += (_, _) => onClick();
        System.Windows.Automation.AutomationProperties.SetName(button, tip);
        return button;
    }

    /// <summary>展开自动隐藏面板（等同鼠标悬停在侧边标签上）。</summary>
    public void ShowAutoHide(DockPane pane)
    {
        if (pane.Mode != DockPaneMode.AutoHide) return;
        OpenAutoHide(pane);
    }

    // ---------- 自动隐藏浮层 ----------

    private void OpenAutoHide(DockPane pane)
    {
        if (_overlay is null) return;

        _closeTimer?.Stop();
        if (_openAutoHide is not null && !ReferenceEquals(_openAutoHide, pane))
        {
            DetachContent(_openAutoHide);
            _openAutoHide.IsAutoHideOpen = false;
        }

        DetachContent(pane);
        pane.IsAutoHideOpen = true;
        _openAutoHide = pane;

        var shell = BuildPaneShell(pane, floating: false);
        shell.Margin = new Thickness(6);

        var layer = new DockPanel { LastChildFill = false };
        var size = Math.Max(DockLayoutDefaults.MinSize, pane.Size);
        switch (pane.Side)
        {
            case DockSide.Left:
                DockPanel.SetDock(shell, System.Windows.Controls.Dock.Left);
                shell.Width = size;
                break;
            case DockSide.Top:
                DockPanel.SetDock(shell, System.Windows.Controls.Dock.Top);
                shell.Height = size;
                break;
            case DockSide.Bottom:
                DockPanel.SetDock(shell, System.Windows.Controls.Dock.Bottom);
                shell.Height = size;
                break;
            default:
                DockPanel.SetDock(shell, System.Windows.Controls.Dock.Right);
                shell.Width = size;
                break;
        }
        layer.Children.Add(shell);

        shell.MouseEnter += (_, _) => _closeTimer?.Stop();
        shell.MouseLeave += (_, _) => ScheduleClose();

        _overlay.Children.Clear();
        _overlay.Children.Add(layer);
        _overlay.Visibility = Visibility.Visible;
        _overlay.MouseLeftButtonDown += (_, e) =>
        {
            if (ReferenceEquals(e.OriginalSource, _overlay)) CloseAutoHide();
        };
    }

    private void ScheduleClose()
    {
        _closeTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        _closeTimer.Tick -= OnCloseTick;
        _closeTimer.Tick += OnCloseTick;
        _closeTimer.Start();
    }

    private void OnCloseTick(object? sender, EventArgs e)
    {
        _closeTimer?.Stop();
        CloseAutoHide();
    }

    private void CloseAutoHide()
    {
        _closeTimer?.Stop();
        if (_openAutoHide is not null)
        {
            _openAutoHide.IsAutoHideOpen = false;
            DetachContent(_openAutoHide);
            _openAutoHide = null;
        }
        if (_overlay is not null)
        {
            _overlay.Children.Clear();
            _overlay.Visibility = Visibility.Collapsed;
        }
    }

    // ---------- 内容迁移 ----------

    private static void DetachContent(DockPane pane)
    {
        if (pane.Content is not FrameworkElement element) return;
        Detach(element);
    }

    private static void Detach(FrameworkElement element)
    {
        switch (element.Parent)
        {
            case ContentControl control:
                control.Content = null;
                break;
            case ContentPresenter presenter:
                presenter.Content = null;
                break;
            case Panel panel:
                panel.Children.Remove(element);
                break;
            case Decorator decorator:
                decorator.Child = null;
                break;
        }
    }

    private void CloseFloatWindow(DockPane pane)
    {
        var window = pane.FloatWindow;
        if (window is null) return;
        pane.FloatWindow = null;
        window.Content = null;
        window.Close();
    }
}




