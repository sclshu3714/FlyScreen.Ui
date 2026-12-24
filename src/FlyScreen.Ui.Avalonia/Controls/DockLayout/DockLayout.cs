using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Docking;
using FlyScreen.Ui.Icons;
using FuiButton = FlyScreen.Ui.Avalonia.Controls.Button;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// VS 风格停靠容器（Avalonia）：环绕中心内容提供四条停靠带与中心文档区，
/// 每个 <see cref="DockPane"/> 支持 Docked / Float / AutoHide / Tabbed / Document 五种形态。
/// 行为与 WPF 端 DockLayout 对齐：停靠带填满交叉格、拖拽是布局自身能力、图标取自图标库。
/// </summary>
public class DockLayout : Grid
{
    private readonly ObservableCollection<DockPane> _panes = new();
    private readonly List<DockPane> _closedPanes = new();
    private Grid? _overlay;
    private DockPane? _openAutoHide;
    private DockPane? _activeDocument;
    private DispatcherTimer? _closeTimer;
    private Control? _centerContent;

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
    public Control? CenterContent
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
            SystemDecorations = SystemDecorations.BorderOnly,
            CanResize = true,
            ShowInTaskbar = true,
            Width = Math.Max(280, pane.Size),
            Height = 380,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Content = BuildPaneShell(pane, floating: true)
        };

        var owner = TopLevel.GetTopLevel(this) as Window;
        if (owner is not null)
        {
            // 浮窗从原停靠位置附近出现，便于拖出主窗口或移到另一块显示器
            var origin = owner.Position;
            var width = owner.Bounds.Width;
            var height = owner.Bounds.Height;
            var left = pane.Side switch
            {
                DockSide.Left => origin.X + 40,
                DockSide.Top => origin.X + 120,
                DockSide.Bottom => origin.X + 120,
                _ => Math.Max(origin.X + 40, origin.X + (int)width - (int)win.Width - 80)
            };
            var top = pane.Side switch
            {
                DockSide.Top => origin.Y + 80,
                DockSide.Left => origin.Y + 120,
                DockSide.Bottom => Math.Max(origin.Y + 60, origin.Y + (int)height - (int)win.Height - 140),
                _ => origin.Y + 90
            };
            win.Position = new PixelPoint(left, top);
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
        win.Show(owner);
    }

    /// <summary>重建整个停靠布局。内容会自动从旧宿主迁移。</summary>
    public void Rebuild()
    {
        _closeTimer?.Stop();
        _overlay = null;
        _openAutoHide = null;

        foreach (var pane in _panes.Where(p => p.Mode != DockPaneMode.Float))
            DetachContent(pane);

        if (_centerContent is not null) Detach(_centerContent);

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
            surface.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            surface.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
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

        _overlay = new Grid { Background = Brushes.Transparent, IsVisible = false };
        _overlay.ZIndex = 50;
        Children.Add(_overlay);
    }

    // ---------- 布局构建 ----------

    private static double BandThickness(IReadOnlyList<DockPane> panes) =>
        panes.Count == 0 ? 0d : Math.Max(DockLayoutDefaults.MinSize, panes.Max(p => p.Size));

    private static void Place(Grid grid, Control child, int row, int column,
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
            Cursor = new Cursor(vertical ? StandardCursorType.SizeWestEast : StandardCursorType.SizeNorthSouth)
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
        IPointer? captured = null;

        void EndDrag()
        {
            if (!dragging) return;
            dragging = false;
            captured?.Capture(null);
            captured = null;

            var size = vertical
                ? surface.ColumnDefinitions[column].ActualWidth
                : surface.RowDefinitions[row].ActualHeight;
            var clamped = Math.Max(MinPaneSize, size);
            foreach (var pane in panes) pane.Size = clamped;
            if (Math.Abs(clamped - size) > 0.5) Rebuild();
        }

        handle.PointerPressed += (_, e) =>
        {
            if (!CanResize) return;
            if (!e.GetCurrentPoint(handle).Properties.IsLeftButtonPressed) return;
            startSize = vertical
                ? surface.ColumnDefinitions[column].ActualWidth
                : surface.RowDefinitions[row].ActualHeight;
            origin = e.GetPosition(surface);
            dragging = true;
            captured = e.Pointer;
            e.Pointer.Capture(handle);
            e.Handled = true;
        };

        handle.PointerMoved += (_, e) =>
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
            e.Handled = true;
        };

        handle.PointerReleased += (_, e) =>
        {
            EndDrag();
            e.Handled = true;
        };

        handle.PointerCaptureLost += (_, _) => EndDrag();

        Place(surface, handle, row, column, rowSpan: rowSpan);
    }

    private Control BuildCenter(IReadOnlyList<DockPane> documents)
    {
        if (documents.Count == 0)
            return _centerContent ?? new Grid();

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        var strip = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };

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

    private Control BuildBand(IReadOnlyList<DockPane> panes)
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
        UseBrush(shell, Border.BackgroundProperty, "CardBackgroundBrush");
        UseBrush(shell, Border.BorderBrushProperty, "StrokeSecondaryBrush");
        return shell;
    }

    private Control BuildTabGroup(IReadOnlyList<DockPane> panes, DockPane active)
    {
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        var strip = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };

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

    private Control BuildPaneHost(DockPane pane, bool floating)
    {
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        var header = BuildPaneHeader(pane, floating);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var presenter = new ContentControl { Content = pane.Content };
        Grid.SetRow(presenter, 1);
        root.Children.Add(presenter);
        return root;
    }

    private Control BuildPaneShell(DockPane pane, bool floating)
    {
        var shell = new Border
        {
            Child = BuildPaneHost(pane, floating),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1)
        };
        UseBrush(shell, Border.BackgroundProperty, "CardBackgroundBrush");
        UseBrush(shell, Border.BorderBrushProperty, "StrokePrimaryBrush");
        return shell;
    }

    private Control BuildPaneHeader(DockPane pane, bool floating)
    {
        var header = new Grid
        {
            Height = DockLayoutDefaults.PaneHeaderHeight,
            Background = Brushes.Transparent,
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };

        var title = new TextBlock
        {
            Text = pane.Title,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 6, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        UseBrush(title, TextBlock.ForegroundProperty, "TextPrimaryBrush");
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
        header.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(header).Properties.IsLeftButtonPressed) return;
            if (floating)
            {
                if (e.ClickCount == 2) Dock(pane);
                else pane.FloatWindow?.BeginMoveDrag(e);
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
        UseBrush(shell, Border.BorderBrushProperty, "StrokeSecondaryBrush");
        return shell;
    }

    private IEnumerable<Control> BuildPaneActions(DockPane pane, bool floating)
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

    private Control MoreButton(DockPane pane)
    {
        var button = MakeIconButton(IconCodes.More, "停靠选项", null);
        button.Click += (_, _) =>
        {
            var menu = BuildPaneMenu(pane);
            menu.Open(button);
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

    private Control BuildTabItem(string title, bool active, Action onSelect)
    {
        var text = new TextBlock
        {
            Text = title,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        UseBrush(text, TextBlock.ForegroundProperty, active ? "TextPrimaryBrush" : "TextSecondaryBrush");

        var tab = new Border
        {
            Child = text,
            Padding = new Thickness(11, 0, 11, 0),
            Height = DockLayoutDefaults.PaneHeaderHeight,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0, 0, 0, 2),
            BorderBrush = Brushes.Transparent,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        if (active) UseBrush(tab, Border.BorderBrushProperty, "AccentBrush");

        tab.PointerEntered += (_, _) =>
        {
            if (!active) UseBrush(tab, Border.BackgroundProperty, "ControlFillBrush");
        };
        tab.PointerExited += (_, _) =>
        {
            if (!active) tab.Background = Brushes.Transparent;
        };
        tab.PointerReleased += (_, e) =>
        {
            onSelect();
            e.Handled = true;
        };
        return tab;
    }

    private Control BuildAutoHideStrip(DockSide side, IReadOnlyList<DockPane> panes)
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
            UseBrush(text, TextBlock.ForegroundProperty, "TextSecondaryBrush");

            var strip = new Border
            {
                Child = text,
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                MinWidth = vertical ? 0 : 96,
                MinHeight = vertical ? 56 : 0,
                Margin = new Thickness(vertical ? 3 : 6, vertical ? 4 : 3, vertical ? 3 : 6, vertical ? 4 : 3)
            };
            var captured = pane;
            strip.PointerEntered += (_, _) => OpenAutoHide(captured);
            strip.PointerReleased += (_, e) =>
            {
                OpenAutoHide(captured);
                e.Handled = true;
            };
            panel.Children.Add(strip);
        }

        var host = new Border { Child = panel };
        if (vertical) host.Width = DockLayoutDefaults.AutoHideStrip;
        else host.Height = DockLayoutDefaults.AutoHideStrip;
        UseBrush(host, Border.BackgroundProperty, "LayerBrush");
        return host;
    }

    private Control IconButton(string iconCode, string tip, Action onClick, double rotate = 0) =>
        MakeIconButton(iconCode, tip, onClick, rotate);

    private FuiButton MakeIconButton(string iconCode, string tip, Action? onClick, double rotate = 0)
    {
        var icon = new SymbolIcon
        {
            IconCode = iconCode,
            IconSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (Math.Abs(rotate) > 0.01)
        {
            icon.RenderTransformOrigin = RelativePoint.Center;
            icon.RenderTransform = new RotateTransform(rotate);
        }

        var button = new FuiButton
        {
            Width = 24,
            Height = 24,
            MinWidth = 24,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Focusable = false,
            Cursor = new Cursor(StandardCursorType.Hand),
            Content = icon,
            Appearance = ControlAppearance.Transparent,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        if (onClick is not null) button.Click += (_, _) => onClick();
        ToolTip.SetTip(button, tip);
        AutomationProperties.SetName(button, tip);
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
                DockPanel.SetDock(shell, global::Avalonia.Controls.Dock.Left);
                shell.Width = size;
                break;
            case DockSide.Top:
                DockPanel.SetDock(shell, global::Avalonia.Controls.Dock.Top);
                shell.Height = size;
                break;
            case DockSide.Bottom:
                DockPanel.SetDock(shell, global::Avalonia.Controls.Dock.Bottom);
                shell.Height = size;
                break;
            default:
                DockPanel.SetDock(shell, global::Avalonia.Controls.Dock.Right);
                shell.Width = size;
                break;
        }
        layer.Children.Add(shell);

        shell.PointerEntered += (_, _) => _closeTimer?.Stop();
        shell.PointerExited += (_, _) => ScheduleClose();

        _overlay.Children.Clear();
        _overlay.Children.Add(layer);
        _overlay.IsVisible = true;
        _overlay.PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, _overlay)) CloseAutoHide();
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
            _overlay.IsVisible = false;
        }
    }

    // ---------- 内容迁移 ----------

    private static void DetachContent(DockPane pane)
    {
        if (pane.Content is Control element) Detach(element);
    }

    private static void Detach(Control element)
    {
        switch (element.Parent)
        {
            case ContentControl control:
                control.Content = null;
                return;
            case ContentPresenter presenter:
                presenter.Content = null;
                return;
            case Panel panel:
                panel.Children.Remove(element);
                return;
            case Decorator decorator:
                decorator.Child = null;
                return;
        }

        // 内容可能被模板化进 ContentPresenter（Control 的模板），逻辑父级拿不到，退回可视父级处理。
        if (element.GetVisualParent() is ContentPresenter visualPresenter)
            visualPresenter.Content = null;
    }

    private void CloseFloatWindow(DockPane pane)
    {
        var window = pane.FloatWindow;
        if (window is null) return;
        pane.FloatWindow = null;
        window.Content = null;
        window.Close();
    }

    private static void UseBrush(StyledElement target, AvaloniaProperty<IBrush?> property, string resourceKey) =>
        target.Bind(property, target.GetResourceObservable(resourceKey));
}

