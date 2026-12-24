using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Docking;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Microsoft.Maui.Controls.Shapes;
using FuiButton = FlyScreen.Ui.Maui.Controls.Button;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// VS 风格停靠容器（MAUI）：环绕中心内容提供四条停靠带与中心文档区，
/// 每个 <see cref="DockPane"/> 支持 Docked / Float / AutoHide / Tabbed / Document 五种形态。
/// 行为与 WPF / Avalonia 端 DockLayout 对齐：停靠带填满交叉格、拖拽由布局自身实现、
/// 图标取自图标库、自动隐藏在侧边条上展开为浮层。
/// </summary>
public class DockLayout : Grid
{
    private readonly List<DockPane> _panes = new();
    private readonly List<DockPane> _closedPanes = new();
    private Grid? _overlay;
    private DockPane? _openAutoHide;
    private DockPane? _activeDocument;
    private IDispatcherTimer? _closeTimer;
    private View? _centerContent;

    public DockLayout()
    {
        BackgroundColor = Colors.Transparent;
        Panes = _panes.AsReadOnly();
        ClosedPanes = _closedPanes.AsReadOnly();
        FlyVisuals.TrackTheme(this, () => { if (_panes.Count > 0 || _centerContent is not null) Rebuild(); });
    }

    /// <summary>所有面板（按添加顺序）。</summary>
    public IReadOnlyList<DockPane> Panes { get; }

    /// <summary>已关闭的面板，可通过 <see cref="RestorePane"/> 重新显示。</summary>
    public IReadOnlyList<DockPane> ClosedPanes { get; }

    /// <summary>中心主内容（预览区等）。存在文档面板时作为文档区的第一个标签。</summary>
    public View? CenterContent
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
    public double PaneCornerRadius { get; set; } = 8;

    /// <summary>面板容器外边距。</summary>
    public Thickness PaneMargin { get; set; } = new Thickness(6);

    /// <summary>是否允许拖动停靠带与中心之间的分隔条调整尺寸（DockLayout 自身能力，不依赖任何 Splitter 控件）。</summary>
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

    /// <summary>浮动为独立顶层窗口（桌面端可拖出主窗口、移到其它显示器）。</summary>
    public void Float(DockPane pane)
    {
        if (!pane.CanFloat) return;
        if (pane.FloatWindow is not null)
        {
            pane.FloatWindow.Page?.Focus();
            return;
        }

        // 移动端没有多窗口能力：退化为自动隐藏，仍可从侧边条展开。
        if (DeviceInfo.Platform != DevicePlatform.WinUI)
        {
            SetMode(pane, DockPaneMode.AutoHide);
            return;
        }

        DetachContent(pane);
        var previousMode = pane.Mode == DockPaneMode.Float ? DockPaneMode.Docked : pane.Mode;

        var shell = BuildPaneShell(pane, floating: true);
        var page = new ContentPage
        {
            BackgroundColor = ThemeColors.Get("Layer", Colors.White),
            Content = shell
        };

        var win = new Window(page)
        {
            Title = pane.Title,
            Width = Math.Max(280, pane.Size),
            Height = 380
        };

        pane.FloatWindow = win;
        pane.Mode = DockPaneMode.Float;
        win.Destroying += (_, _) =>
        {
            pane.FloatWindow = null;
            if (pane.Mode == DockPaneMode.Float) pane.Mode = previousMode;
            Rebuild();
        };

        Rebuild();

        var app = Application.Current;
        if (app is null) return;
        app.OpenWindow(win);

        // 浮窗从原停靠位置附近出现，便于拖出主窗口或移到另一块显示器
        if (Window is { } host)
        {
            var offsetX = pane.Side == DockSide.Left ? 40 : Math.Max(40, host.Width - win.Width - 80);
            var offsetY = pane.Side == DockSide.Bottom ? Math.Max(60, host.Height - win.Height - 140) : 90;
            win.X = (host.X < 0 ? 0 : host.X) + offsetX;
            win.Y = (host.Y < 0 ? 0 : host.Y) + offsetY;
        }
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

        var surface = new Grid { BackgroundColor = Colors.Transparent };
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

        _overlay = new Grid { BackgroundColor = Colors.Transparent, IsVisible = false };
        _overlay.ZIndex = 50;
        Children.Add(_overlay);
    }

    // ---------- 布局构建 ----------

    private static double BandThickness(IReadOnlyList<DockPane> panes) =>
        panes.Count == 0 ? 0d : Math.Max(DockLayoutDefaults.MinSize, panes.Max(p => p.Size));

    private static void Place(Grid grid, View child, int row, int column, int rowSpan = 1, int columnSpan = 1)
    {
        Grid.SetRow(child, row);
        Grid.SetColumn(child, column);
        if (rowSpan > 1) Grid.SetRowSpan(child, rowSpan);
        if (columnSpan > 1) Grid.SetColumnSpan(child, columnSpan);
        grid.Add(child);
    }

    /// <summary>在停靠带与中心之间插入可拖动的透明热区，拖拽结束后把尺寸写回面板。</summary>
    /// <remarks>
    /// 热区用 GraphicsView 承担：它在各平台按下时都会捕获指针（触摸与鼠标都支持），
    /// 指针拖出 8px 缝隙后依然能连续收到 DragInteraction，不需要任何平台特定代码。
    /// 不绘制任何内容 —— 没有分隔线，拖的就是面板卡片边框本身（与 VS 一致）。
    /// </remarks>
    private void AddSplitter(Grid surface, int row, int column, bool vertical, DockSide side,
        IReadOnlyList<DockPane> panes, int rowSpan = 1)
    {
        if (!CanResize) return;

        var handle = new GraphicsView
        {
            Drawable = EmptyDrawable.Instance,
            BackgroundColor = Colors.Transparent,
            WidthRequest = vertical ? 8 : -1,
            HeightRequest = vertical ? -1 : 8,
            HorizontalOptions = vertical
                ? (side == DockSide.Right ? LayoutOptions.Start : LayoutOptions.End)
                : LayoutOptions.Fill,
            VerticalOptions = vertical
                ? LayoutOptions.Fill
                : (side == DockSide.Bottom ? LayoutOptions.Start : LayoutOptions.End)
        };

        // 右 / 下停靠：指针朝向面板移动（坐标增大）＝面板变窄；左 / 上则相反。
        var sign = side is DockSide.Right or DockSide.Bottom ? -1d : 1d;
        var origin = 0d;
        var originReady = false;

        // 热区只有 8px，指针一旦拖出缝隙，GraphicsView 的本地坐标会被裁到边界上（永远停在 0 或 8），
        // 因此按下后把热区临时铺满整个停靠区：此后本地坐标即停靠区坐标，位移可以真实累计。
        void Expand()
        {
            Grid.SetRow(handle, 0);
            Grid.SetColumn(handle, 0);
            Grid.SetRowSpan(handle, 5);
            Grid.SetColumnSpan(handle, 5);
            handle.WidthRequest = -1;
            handle.HeightRequest = -1;
            handle.HorizontalOptions = LayoutOptions.Fill;
            handle.VerticalOptions = LayoutOptions.Fill;
            handle.ZIndex = 60;
        }

        void Collapse()
        {
            Grid.SetRow(handle, row);
            Grid.SetColumn(handle, column);
            Grid.SetRowSpan(handle, rowSpan);
            Grid.SetColumnSpan(handle, 1);
            handle.WidthRequest = vertical ? 8 : -1;
            handle.HeightRequest = vertical ? -1 : 8;
            handle.HorizontalOptions = vertical
                ? (side == DockSide.Right ? LayoutOptions.Start : LayoutOptions.End)
                : LayoutOptions.Fill;
            handle.VerticalOptions = vertical
                ? LayoutOptions.Fill
                : (side == DockSide.Bottom ? LayoutOptions.Start : LayoutOptions.End);
            handle.ZIndex = 0;
        }

        handle.StartInteraction += (_, _) =>
        {
            BeginSplitterDrag(surface, row, column, vertical, side, panes);
            originReady = false;
            Expand();
        };
        handle.DragInteraction += (_, e) =>
        {
            if (!_dragging || e.Touches.Length == 0) return;
            // 等铺满生效（此时本地坐标＝停靠区坐标）
            if (vertical ? handle.Width < 40 : handle.Height < 40) return;
            var position = vertical ? e.Touches[0].X : e.Touches[0].Y;
            if (!originReady)
            {
                origin = position;
                originReady = true;
                return;
            }
            ApplySplitterSize(_dragStart + (position - origin) * sign);
        };
        handle.EndInteraction += (_, _) =>
        {
            Collapse();
            EndSplitterDrag();
        };
        handle.CancelInteraction += (_, _) =>
        {
            Collapse();
            EndSplitterDrag();
        };

        Place(surface, handle, row, column, rowSpan: rowSpan);
    }

    /// <summary>透明可绘制对象：热区只负责命中，不绘制任何内容（表单不留分隔线）。</summary>
    private sealed class EmptyDrawable : IDrawable
    {
        public static readonly EmptyDrawable Instance = new();

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            // 有意留空。
        }
    }

    /// <summary>开始拖动分隔条。</summary>
    private void BeginSplitterDrag(Grid surface, int row, int column, bool vertical, DockSide side,
        IReadOnlyList<DockPane> panes)
    {
        _dragSurface = surface;
        _dragRow = row;
        _dragColumn = column;
        _dragVertical = vertical;
        _dragSide = side;
        _dragPanes = panes;
        _dragStart = SplitterLiveSize(surface, row, column, vertical);
        if (_dragStart <= 0)
            _dragStart = panes.Count > 0 ? Math.Max(MinPaneSize, panes.Max(p => p.Size)) : MinPaneSize;
        _dragLiveSize = 0;
        _dragging = true;
    }

    private void ApplySplitterSize(double size)
    {
        if (_dragSurface is null) return;
        size = Math.Max(MinPaneSize, size);
        if (_dragVertical) _dragSurface.ColumnDefinitions[_dragColumn].Width = new GridLength(size);
        else _dragSurface.RowDefinitions[_dragRow].Height = new GridLength(size);
        _dragLiveSize = size;
    }

    /// <summary>结束拖动：把最终尺寸写回面板，不触发重建。</summary>
    private void EndSplitterDrag()
    {
        if (!_dragging) return;
        _dragging = false;
        if (_dragLiveSize > 0 && _dragPanes is not null)
            foreach (var pane in _dragPanes) pane.Size = Math.Max(MinPaneSize, _dragLiveSize);
        _dragLiveSize = 0;
        _dragSurface = null;
        _dragPanes = null;
    }

    /// <summary>取停靠带当前实际尺寸（列宽 / 行高）；星号或自动尺寸时返回 0。</summary>
    private static double SplitterLiveSize(Grid surface, int row, int column, bool vertical)
    {
        var length = vertical ? surface.ColumnDefinitions[column].Width : surface.RowDefinitions[row].Height;
        return length.IsAbsolute ? length.Value : 0;
    }

    private Grid? _dragSurface;
    private bool _dragging;
    private bool _dragVertical;
    private int _dragRow;
    private int _dragColumn;
    private double _dragStart;
    private double _dragOrigin;
    private double _dragLiveSize;
    private DockSide _dragSide;
    private IReadOnlyList<DockPane>? _dragPanes;

    private View BuildCenter(IReadOnlyList<DockPane> documents)
    {
        if (documents.Count == 0)
            return _centerContent ?? new Grid { BackgroundColor = Colors.Transparent };

        var root = new Grid { RowSpacing = 0 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var strip = new Grid { BackgroundColor = Colors.Transparent };
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tabs = new HorizontalStackLayout { Spacing = 0 };
        tabs.Add(BuildTabItem(CenterTitle, _activeDocument is null, () =>
        {
            _activeDocument = null;
            Rebuild();
        }));
        foreach (var document in documents)
        {
            var captured = document;
            tabs.Add(BuildTabItem(document.Title, ReferenceEquals(_activeDocument, document), () =>
            {
                _activeDocument = captured;
                Rebuild();
            }));
        }
        strip.Add(tabs);

        var active = _activeDocument;
        if (active is not null)
        {
            var actions = new HorizontalStackLayout
            {
                Spacing = 0,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            foreach (var action in BuildPaneActions(active, floating: false)) actions.Add(action);
            Grid.SetColumn(actions, 1);
            strip.Add(actions);
        }
        Grid.SetRow(strip, 0);
        root.Add(strip);

        var presenter = new ContentView { Content = active?.Content ?? _centerContent };
        Grid.SetRow(presenter, 1);
        root.Add(presenter);
        return root;
    }

    private View BuildBand(IReadOnlyList<DockPane> panes)
    {
        var active = panes.FirstOrDefault(p => p.IsActive) ?? panes[0];
        foreach (var pane in panes) pane.IsActive = ReferenceEquals(pane, active);

        var body = panes.Count == 1
            ? BuildPaneHost(active, floating: false)
            : BuildTabGroup(panes, active);

        return new Border
        {
            Content = body,
            Margin = PaneMargin,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = PaneCornerRadius },
            BackgroundColor = ThemeColors.Get("CardBackground", Colors.White),
            Stroke = ThemeColors.Get("StrokeSecondary", Colors.LightGray),
            // 停靠带必须填满它占的交叉格（含跨行跨列），否则面板下方会露出空白背景。
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
    }

    private View BuildTabGroup(IReadOnlyList<DockPane> panes, DockPane active)
    {
        var root = new Grid { RowSpacing = 0 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var strip = new Grid { BackgroundColor = Colors.Transparent };
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        strip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tabs = new HorizontalStackLayout { Spacing = 0 };
        foreach (var pane in panes)
        {
            var captured = pane;
            tabs.Add(BuildTabItem(pane.Title, ReferenceEquals(pane, active), () =>
            {
                foreach (var p in panes) p.IsActive = ReferenceEquals(p, captured);
                Rebuild();
            }));
        }
        strip.Add(tabs);

        var actions = new HorizontalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        foreach (var action in BuildPaneActions(active, floating: false)) actions.Add(action);
        Grid.SetColumn(actions, 1);
        strip.Add(actions);

        Grid.SetRow(strip, 0);
        root.Add(strip);

        var presenter = new ContentView { Content = active.Content };
        Grid.SetRow(presenter, 1);
        root.Add(presenter);
        return root;
    }

    private View BuildPaneHost(DockPane pane, bool floating)
    {
        var root = new Grid { RowSpacing = 0 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = BuildPaneHeader(pane, floating);
        Grid.SetRow(header, 0);
        root.Add(header);

        var presenter = new ContentView
        {
            Content = pane.Content,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        Grid.SetRow(presenter, 1);
        root.Add(presenter);
        return root;
    }

    private View BuildPaneShell(DockPane pane, bool floating)
    {
        return new Border
        {
            Content = BuildPaneHost(pane, floating),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            BackgroundColor = ThemeColors.Get("CardBackground", Colors.White),
            Stroke = ThemeColors.Get("StrokePrimary", Colors.Gray)
        };
    }

    private View BuildPaneHeader(DockPane pane, bool floating)
    {
        var header = new Grid
        {
            HeightRequest = DockLayoutDefaults.PaneHeaderHeight,
            BackgroundColor = Colors.Transparent
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var title = new Label
        {
            Text = pane.Title,
            FontSize = 12.5,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            Margin = new Thickness(12, 0, 6, 0),
            TextColor = ThemeColors.Get("TextPrimary", Colors.Black)
        };
        header.Add(title);

        var actions = new HorizontalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 4, 0)
        };
        foreach (var action in BuildPaneActions(pane, floating)) actions.Add(action);
        Grid.SetColumn(actions, 1);
        header.Add(actions);

        // 双击标题栏 = 浮动 / 停靠；浮动窗拖动标题栏 = 移动窗口
        var headerTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        headerTap.Tapped += (_, _) =>
        {
            if (floating) Dock(pane);
            else Float(pane);
        };
        header.GestureRecognizers.Add(headerTap);

        if (floating)
        {
            var drag = new PanGestureRecognizer();
            var startX = 0d;
            var startY = 0d;
            drag.PanUpdated += (_, e) =>
            {
                var win = pane.FloatWindow;
                if (win is null) return;
                switch (e.StatusType)
                {
                    case GestureStatus.Started:
                        startX = win.X;
                        startY = win.Y;
                        break;
                    case GestureStatus.Running:
                        win.X = startX + e.TotalX;
                        win.Y = startY + e.TotalY;
                        break;
                }
            };
            header.GestureRecognizers.Add(drag);
        }

        var shell = new Border
        {
            Content = header,
            BackgroundColor = Colors.Transparent,
            StrokeThickness = 0,
            Padding = new Thickness(0)
        };
        return new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                shell,
                new BoxView
                {
                    HeightRequest = 1,
                    Color = ThemeColors.Get("StrokeSecondary", Colors.LightGray)
                }
            }
        };
    }

    private IEnumerable<View> BuildPaneActions(DockPane pane, bool floating)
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

    private View MoreButton(DockPane pane)
    {
        var button = MakeIconButton(IconCodes.More, "停靠选项", null);
        button.Clicked += async (_, _) =>
        {
            var page = GetParentPage();
            if (page is null) return;
            var choice = await page.DisplayActionSheet(pane.Title, "取消", null,
                "停靠到左侧", "停靠到右侧", "停靠到顶部", "停靠到底部",
                "并入当前停靠带的标签组", "浮动为独立窗口", "自动隐藏", "移入中心文档区");
            switch (choice)
            {
                case "停靠到左侧": SetMode(pane, DockPaneMode.Docked, DockSide.Left); break;
                case "停靠到右侧": SetMode(pane, DockPaneMode.Docked, DockSide.Right); break;
                case "停靠到顶部": SetMode(pane, DockPaneMode.Docked, DockSide.Top); break;
                case "停靠到底部": SetMode(pane, DockPaneMode.Docked, DockSide.Bottom); break;
                case "并入当前停靠带的标签组":
                    var sameSide = _panes.FirstOrDefault(p =>
                        !ReferenceEquals(p, pane) &&
                        p.Mode is DockPaneMode.Docked or DockPaneMode.Tabbed &&
                        p.Side == pane.Side);
                    pane.Mode = DockPaneMode.Tabbed;
                    pane.IsActive = true;
                    if (sameSide is not null) sameSide.IsActive = false;
                    Rebuild();
                    break;
                case "浮动为独立窗口": Float(pane); break;
                case "自动隐藏": SetMode(pane, DockPaneMode.AutoHide); break;
                case "移入中心文档区": SetMode(pane, DockPaneMode.Document); break;
            }
        };
        return button;
    }

    private View BuildTabItem(string title, bool active, Action onSelect)
    {
        var text = new Label
        {
            Text = title,
            FontSize = 12,
            VerticalOptions = LayoutOptions.Center,
            TextColor = ThemeColors.Get(active ? "TextPrimary" : "TextSecondary", Colors.Gray)
        };

        var tab = new Border
        {
            Content = text,
            Padding = new Thickness(11, 0, 11, 0),
            HeightRequest = DockLayoutDefaults.PaneHeaderHeight,
            BackgroundColor = Colors.Transparent,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 0 }
        };
        // 激活标签用底部 2px 强调线
        var bar = new BoxView
        {
            HeightRequest = 2,
            Color = active ? ThemeColors.Get("Accent", Colors.DodgerBlue) : Colors.Transparent,
            VerticalOptions = LayoutOptions.End
        };
        var stack = new Grid { BackgroundColor = Colors.Transparent };
        stack.Add(tab);
        stack.Add(bar);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => onSelect();
        stack.GestureRecognizers.Add(tap);
        return stack;
    }

    private View BuildAutoHideStrip(DockSide side, IReadOnlyList<DockPane> panes)
    {
        var vertical = side is DockSide.Left or DockSide.Right;
        Layout panel = vertical
            ? new VerticalStackLayout { Spacing = 0 }
            : new HorizontalStackLayout { Spacing = 0 };

        foreach (var pane in panes)
        {
            var text = new Label
            {
                Text = pane.Title,
                FontSize = 11.5,
                LineBreakMode = vertical ? LineBreakMode.CharacterWrap : LineBreakMode.TailTruncation,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
                TextColor = ThemeColors.Get("TextSecondary", Colors.Gray)
            };
            if (vertical) text.WidthRequest = 18;

            var strip = new Border
            {
                Content = text,
                BackgroundColor = Colors.Transparent,
                StrokeThickness = 0,
                Padding = new Thickness(vertical ? 3 : 6, vertical ? 4 : 3, vertical ? 3 : 6, vertical ? 4 : 3),
                MinimumWidthRequest = vertical ? 0 : 96,
                MinimumHeightRequest = vertical ? 56 : 0
            };
            var captured = pane;
            // 桌面端：指针移入竖排标题即展开（Pointer 挂在文字上，避免与点击手势互相吞掉）
            var pointer = new PointerGestureRecognizer();
            pointer.PointerEntered += (_, _) => OpenAutoHide(captured);
            text.GestureRecognizers.Add(pointer);
            // 触摸 / 点击也可展开（移动端没有悬停）
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (ReferenceEquals(_openAutoHide, captured)) CloseAutoHide();
                else OpenAutoHide(captured);
            };
            strip.GestureRecognizers.Add(tap);
            text.GestureRecognizers.Add(tap);
            panel.Add(strip);
        }

        var host = new Border
        {
            Content = panel,
            BackgroundColor = ThemeColors.Get("Layer", Colors.White),
            StrokeThickness = 0,
            WidthRequest = vertical ? DockLayoutDefaults.AutoHideStrip : -1,
            HeightRequest = vertical ? -1 : DockLayoutDefaults.AutoHideStrip
        };
        return host;
    }

    private View IconButton(string iconCode, string tip, Action onClick, double rotate = 0) =>
        MakeIconButton(iconCode, tip, onClick, rotate);

    private FuiButton MakeIconButton(string iconCode, string tip, Action? onClick, double rotate = 0)
    {
        var icon = new SymbolIcon
        {
            IconCode = iconCode,
            IconSize = 14,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        if (Math.Abs(rotate) > 0.01) icon.Rotation = rotate;

        var button = new FuiButton
        {
            Icon = icon,
            ShowContent = false,
            WidthRequest = 24,
            HeightRequest = 24,
            MinimumWidthRequest = 24,
            MinimumHeightRequest = 24,
            Padding = new Thickness(0),
            Margin = new Thickness(1, 0),
            BackgroundColor = Colors.Transparent,
            Appearance = ControlAppearance.Transparent,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        if (onClick is not null) button.Clicked += (_, _) => onClick();
        SemanticProperties.SetHint(button, tip);
        SemanticProperties.SetDescription(button, tip);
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
        var size = Math.Max(DockLayoutDefaults.MinSize, pane.Size);
        if (pane.Side is DockSide.Left or DockSide.Right)
        {
            shell.WidthRequest = size;
            shell.HorizontalOptions = pane.Side == DockSide.Left ? LayoutOptions.Start : LayoutOptions.End;
            shell.VerticalOptions = LayoutOptions.Fill;
        }
        else
        {
            shell.HeightRequest = size;
            shell.VerticalOptions = pane.Side == DockSide.Top ? LayoutOptions.Start : LayoutOptions.End;
            shell.HorizontalOptions = LayoutOptions.Fill;
        }

        var layer = new Grid { BackgroundColor = Colors.Transparent };
        layer.Add(shell);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => _closeTimer?.Stop();
        pointer.PointerExited += (_, _) => ScheduleClose();
        shell.GestureRecognizers.Add(pointer);

        _overlay.Children.Clear();
        _overlay.Add(layer);
        _overlay.IsVisible = true;
    }

    private void ScheduleClose()
    {
        _closeTimer ??= Dispatcher.CreateTimer();
        _closeTimer.Interval = TimeSpan.FromMilliseconds(260);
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
        if (pane.Content is { } element) Detach(element);
    }

    private static void Detach(View element)
    {
        switch (element.Parent)
        {
            case ScrollView scroll:
                scroll.Content = null;
                return;
            case ContentView view:
                view.Content = null;
                return;
            case Border border:
                border.Content = null;
                return;
            case ContentPage page:
                page.Content = null;
                return;
            case Layout layout:
                layout.Remove(element);
                return;
        }
    }

    private void CloseFloatWindow(DockPane pane)
    {
        var window = pane.FloatWindow;
        if (window is null) return;
        pane.FloatWindow = null;
        Application.Current?.CloseWindow(window);
    }

    private Page? GetParentPage()
    {
        Element? current = this;
        while (current is not null)
        {
            if (current is Page page) return page;
            current = current.Parent;
        }
        return null;
    }
}
