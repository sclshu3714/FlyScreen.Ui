using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using FlyScreen.Ui.BubbleMenu;
using FlyScreen.Ui.Icons;
using AvaPoint = Avalonia.Point;
using AvaRect = Avalonia.Rect;
using AvaSize = Avalonia.Size;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 气泡菜单：圆形主气泡 + 外圈二级气泡（1..30）。点击主气泡展开/收起；
/// 支持固定、控件内拖拽、应用内置顶拖拽、设备屏幕置顶拖拽四种位置模式；
/// 贴边时只开 180°（四边）或 90°（四角），完全贴边按方位裁成半圆/四分圆；
/// 二级气泡过多时以「更多」收集溢出项。
/// </summary>
public class BubbleMenu : Canvas
{
    public static readonly StyledProperty<BubbleMenuStyle> MenuStyleProperty =
        AvaloniaProperty.Register<BubbleMenu, BubbleMenuStyle>(nameof(MenuStyle));

    public static readonly StyledProperty<BubbleMenuPositionMode> PositionModeProperty =
        AvaloniaProperty.Register<BubbleMenu, BubbleMenuPositionMode>(nameof(PositionMode),
            BubbleMenuPositionMode.DragInControl);

    public static readonly StyledProperty<BubbleMenuDock> DockProperty =
        AvaloniaProperty.Register<BubbleMenu, BubbleMenuDock>(nameof(Dock));

    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<BubbleMenu, bool>(nameof(IsExpanded));

    public static readonly StyledProperty<bool> IsSpillOpenProperty =
        AvaloniaProperty.Register<BubbleMenu, bool>(nameof(IsSpillOpen));

    public static readonly StyledProperty<Symbol> MainIconProperty =
        AvaloniaProperty.Register<BubbleMenu, Symbol>(nameof(MainIcon), Symbol.Menu);

    public static readonly StyledProperty<string?> MainToolTipProperty =
        AvaloniaProperty.Register<BubbleMenu, string?>(nameof(MainToolTip));

    public static readonly StyledProperty<double> MainDiameterProperty =
        AvaloniaProperty.Register<BubbleMenu, double>(nameof(MainDiameter), 58d);

    public static readonly StyledProperty<double> ItemDiameterProperty =
        AvaloniaProperty.Register<BubbleMenu, double>(nameof(ItemDiameter), 42d);

    public static readonly StyledProperty<double> RingRadiusProperty =
        AvaloniaProperty.Register<BubbleMenu, double>(nameof(RingRadius), 104d);

    public static readonly StyledProperty<double> SegmentGapDegreesProperty =
        AvaloniaProperty.Register<BubbleMenu, double>(nameof(SegmentGapDegrees), 3d);

    /// <summary>是否显示中间主气泡；关闭后只剩圆环 / 扇区（触屏场景配合长按使用）。</summary>
    public static readonly StyledProperty<bool> ShowMainButtonProperty =
        AvaloniaProperty.Register<BubbleMenu, bool>(nameof(ShowMainButton), true);

    private const double ItemGap = 6d;
    private const double IconGapRatio = 0.44d;
    private const double DragThreshold = 4d;

    private readonly BubbleMenuBubble _main;
    private readonly Border _mainShell;
    private readonly List<BubbleMenuBubble> _itemViews = new();
    private readonly List<BubbleMenuItem> _overflow = new();
    private readonly BubbleMenuScreenHost _screenHost = new();

    private BubbleMenuBubble? _moreView;
    private Popup? _spillPopup;
    private readonly List<BubbleMenuBubble> _spillViews = new();

    private BubbleMenuDock _effectiveDock = BubbleMenuDock.None;
    private BubbleMenuSpillDirection _spillDirection = BubbleMenuSpillDirection.Up;

    private bool _dragging;
    private bool _pressed;
    private bool _suppressClick;
    private AvaPoint _pressPoint;
    private AvaPoint _dragOrigin;

    private AvaPoint _screenWindowStart;
    private PixelPoint _screenCursorStart;

    static BubbleMenu()
    {
        MenuStyleProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.Rebuild());
        DockProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.Rebuild());
        IsExpandedProperty.Changed.AddClassHandler<BubbleMenu>((m, e) => m.OnExpandedChanged((bool)e.NewValue!));
        IsSpillOpenProperty.Changed.AddClassHandler<BubbleMenu>((m, e) => m.OnSpillOpenChanged((bool)e.NewValue!));
        PositionModeProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.OnPositionModeChanged());
        MainIconProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.ApplyMain());
        MainDiameterProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.Rebuild());
        ItemDiameterProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.Rebuild());
        RingRadiusProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.Rebuild());
        SegmentGapDegreesProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.Rebuild());
        ShowMainButtonProperty.Changed.AddClassHandler<BubbleMenu>((m, _) => m.Rebuild());
    }

    public BubbleMenu()
    {
        ClipToBounds = false;
        Background = null;

        _main = new BubbleMenuBubble { IsPrimary = true };
        _main.PointerPressed += OnMainPressed;
        _main.PointerMoved += OnMainMoved;
        _main.PointerReleased += OnMainReleased;
        _main.PointerCaptureLost += OnMainCaptureLost;

        // 主气泡投影壳（Avalonia 需靠 Border.BoxShadow 出阴影，控件自身 Render 不带模糊）
        _mainShell = new Border { Child = _main, Background = Brushes.Transparent };
        Children.Add(_mainShell);

        Items.CollectionChanged += (_, _) => Rebuild();
        AttachedToVisualTree += (_, _) => Rebuild();
    }

    #region 属性与事件

    public BubbleMenuStyle MenuStyle
    {
        get => GetValue(MenuStyleProperty);
        set => SetValue(MenuStyleProperty, value);
    }

    public BubbleMenuPositionMode PositionMode
    {
        get => GetValue(PositionModeProperty);
        set => SetValue(PositionModeProperty, value);
    }

    /// <summary>固定贴边方位；<see cref="BubbleMenuDock.None"/> 时按位置自动判定。</summary>
    public BubbleMenuDock Dock
    {
        get => GetValue(DockProperty);
        set => SetValue(DockProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool IsSpillOpen
    {
        get => GetValue(IsSpillOpenProperty);
        set => SetValue(IsSpillOpenProperty, value);
    }

    public Symbol MainIcon
    {
        get => GetValue(MainIconProperty);
        set => SetValue(MainIconProperty, value);
    }

    public string? MainToolTip
    {
        get => GetValue(MainToolTipProperty);
        set => SetValue(MainToolTipProperty, value);
    }

    public double MainDiameter
    {
        get => GetValue(MainDiameterProperty);
        set => SetValue(MainDiameterProperty, value);
    }

    public double ItemDiameter
    {
        get => GetValue(ItemDiameterProperty);
        set => SetValue(ItemDiameterProperty, value);
    }

    public double RingRadius
    {
        get => GetValue(RingRadiusProperty);
        set => SetValue(RingRadiusProperty, value);
    }

    public double SegmentGapDegrees
    {
        get => GetValue(SegmentGapDegreesProperty);
        set => SetValue(SegmentGapDegreesProperty, value);
    }

    /// <summary>是否显示中间主气泡。</summary>
    public bool ShowMainButton
    {
        get => GetValue(ShowMainButtonProperty);
        set => SetValue(ShowMainButtonProperty, value);
    }

    public System.Collections.ObjectModel.ObservableCollection<BubbleMenuItem> Items { get; } = new();

    public event EventHandler<BubbleMenuItem>? ItemInvoked;

    public event EventHandler? ExpandedChanged;

    public event EventHandler<BubbleMenuDock>? DockChanged;

    public double Footprint => (RingRadius + ItemDiameter / 2d + 10d) * 2d;

    public BubbleMenuDock EffectiveDock => _effectiveDock;

    #endregion

    #region 布局

    public void Rebuild()
    {
        var footprint = Footprint;
        Width = footprint;
        Height = footprint;

        RemoveItemViews();
        CloseSpill();
        ApplyMain();

        var host = GetHostSize();
        var offset = GetOffset();
        var centerHost = new AvaPoint(offset.X + footprint / 2d, offset.Y + footprint / 2d);
        var dock = Dock != BubbleMenuDock.None
            ? Dock
            : host.Width > 0 && host.Height > 0
                ? BubbleMenuLayout.DetermineDock(centerHost.X, centerHost.Y, host.Width, host.Height)
                : BubbleMenuDock.None;

        var dockChanged = dock != _effectiveDock;
        _effectiveDock = dock;
        UpdateClip(dock);
        if (dockChanged)
            DockChanged?.Invoke(this, dock);

        if (!IsExpanded)
            return;

        var items = Items.Where(i => i.IsVisible).Take(BubbleMenuLimits.MaxItems).ToList();
        if (items.Count == 0)
            return;

        var span = BubbleMenuLayout.ArcSpan(dock);
        var capacity = BubbleMenuLayout.Capacity(span, RingRadius, ItemDiameter, ItemGap);
        var (slots, _, showMore) = BubbleMenuLayout.Partition(items.Count, capacity);
        var totalSlots = slots + (showMore ? 1 : 0);
        var cells = BubbleMenuLayout.SlotCells(dock, totalSlots);
        if (cells.Length == 0)
            return;

        _spillDirection = BubbleMenuLayout.ChooseSpill(dock, centerHost.X, centerHost.Y, host.Width, host.Height);
        var moreAtTail = BubbleMenuLayout.SpillAtTail(_spillDirection);
        var moreIndex = showMore ? (moreAtTail ? totalSlots - 1 : 0) : -1;

        var center = new AvaPoint(footprint / 2d, footprint / 2d);
        var itemIndex = 0;
        for (var i = 0; i < totalSlots; i++)
        {
            var (angle, cell) = cells[i];
            if (i == moreIndex)
            {
                AddMoreView(angle, cell, center, i, totalSlots);
                continue;
            }

            if (itemIndex >= slots)
                break;

            AddItemView(items[itemIndex++], angle, cell, center, i, totalSlots);
        }

        _overflow.Clear();
        if (showMore)
            _overflow.AddRange(items.Skip(slots));

        if (IsSpillOpen)
            OpenSpill();
    }

    private void ApplyMain()
    {
        var center = Footprint / 2d;
        var d = MainDiameter;
        _main.Width = d;
        _main.Height = d;
        _main.Shape = new EllipseGeometry(new AvaRect(0, 0, d, d));
        _main.Symbol = MainIcon;
        _main.SymbolSize = d * 0.46d;
        _main.IconLeft = (d - _main.SymbolSize) / 2d;
        _main.IconTop = (d - _main.SymbolSize) / 2d;
        _main.RotateIcon = IsExpanded;

        _mainShell.Width = d;
        _mainShell.Height = d;
        _mainShell.CornerRadius = new CornerRadius(d / 2d);
        _mainShell.BoxShadow = BoxShadows.Parse("0 3 16 0 #38000000");
        SetLeft(_mainShell, center - d / 2d);
        SetTop(_mainShell, center - d / 2d);
        _mainShell.SetValue(Panel.ZIndexProperty, 1000);
        _mainShell.IsVisible = ShowMainButton;
        ToolTip.SetTip(_mainShell, MainToolTip);
    }

    private void AddItemView(BubbleMenuItem item, double angle, double slotWidth, AvaPoint center, int index, int count)
    {
        var (geometry, iconTopLeft) = BuildItemGeometry(angle, slotWidth, center, index, count);
        var view = CreateItemView(geometry, iconTopLeft, item.Icon);
        view.IsEnabled = item.IsEnabled;
        view.Opacity = item.IsEnabled ? 1d : 0.45d;
        view.IconBrush = item.IconBrush;
        view.Tag = item;
        ToolTip.SetTip(view, item.ToolTip);
        view.PointerReleased += OnItemReleased;

        AddView(view);
        _itemViews.Add(view);
    }

    private void AddMoreView(double angle, double slotWidth, AvaPoint center, int index, int count)
    {
        var (geometry, iconTopLeft) = BuildItemGeometry(angle, slotWidth, center, index, count);
        var view = CreateItemView(geometry, iconTopLeft, Symbol.More);
        view.IsMore = true;
        view.Tag = null;
        ToolTip.SetTip(view, "更多");
        view.PointerReleased += OnMoreReleased;

        AddView(view);
        _itemViews.Add(view);
        _moreView = view;
    }

    private (Geometry Geometry, AvaPoint IconTopLeft) BuildItemGeometry(
        double angle, double slotWidth, AvaPoint center, int index, int count)
    {
        var iconSize = ItemDiameter * IconGapRatio;
        var ringCenter = new BubblePoint(center.X, center.Y);

        if (MenuStyle == BubbleMenuStyle.RingSegment)
        {
            var (start, sweep) = BubbleMenuLayout.InsetCell(
                angle - slotWidth / 2d, slotWidth, SegmentGapDegrees, index, count);
            var contour = BubbleMenuLayout.SectorContour(
                ringCenter,
                RingRadius - ItemDiameter / 2d,
                RingRadius + ItemDiameter / 2d,
                start,
                sweep);

            var mid = BubblePoint.Polar(ringCenter, angle, RingRadius);
            return (BuildPolygon(contour), new AvaPoint(mid.X - iconSize / 2d, mid.Y - iconSize / 2d));
        }

        var spot = BubblePoint.Polar(ringCenter, angle, RingRadius);
        var radius = ItemDiameter / 2d;
        return (new EllipseGeometry(new AvaRect(spot.X - radius, spot.Y - radius, radius * 2d, radius * 2d)),
            new AvaPoint(spot.X - iconSize / 2d, spot.Y - iconSize / 2d));
    }

    private BubbleMenuBubble CreateItemView(Geometry geometry, AvaPoint iconTopLeft, Symbol symbol) =>
        new()
        {
            Width = Footprint,
            Height = Footprint,
            Shape = geometry,
            IconLeft = iconTopLeft.X,
            IconTop = iconTopLeft.Y,
            SymbolSize = ItemDiameter * IconGapRatio,
            Symbol = symbol
        };

    private void AddView(BubbleMenuBubble view)
    {
        view.SetValue(Panel.ZIndexProperty, 10);
        Children.Add(view);
    }

    private void RemoveItemViews()
    {
        foreach (var view in _itemViews)
        {
            view.PointerReleased -= OnItemReleased;
            view.PointerReleased -= OnMoreReleased;
            Children.Remove(view);
        }

        _itemViews.Clear();
        _moreView = null;
    }

    private void UpdateClip(BubbleMenuDock dock)
    {
        var f = Footprint;
        var half = f / 2d;
        Clip = dock switch
        {
            BubbleMenuDock.None => null,
            BubbleMenuDock.Left => new RectangleGeometry(new AvaRect(half, 0, half, f)),
            BubbleMenuDock.Right => new RectangleGeometry(new AvaRect(0, 0, half, f)),
            BubbleMenuDock.Top => new RectangleGeometry(new AvaRect(0, half, f, half)),
            BubbleMenuDock.Bottom => new RectangleGeometry(new AvaRect(0, 0, f, half)),
            BubbleMenuDock.TopLeft => new RectangleGeometry(new AvaRect(half, half, half, half)),
            BubbleMenuDock.TopRight => new RectangleGeometry(new AvaRect(0, half, half, half)),
            BubbleMenuDock.BottomLeft => new RectangleGeometry(new AvaRect(half, 0, half, half)),
            _ => new RectangleGeometry(new AvaRect(0, 0, half, half))
        };
    }

    private static Geometry BuildPolygon(IReadOnlyList<BubblePoint> points)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new AvaPoint(points[0].X, points[0].Y), true);
            for (var i = 1; i < points.Count; i++)
                ctx.LineTo(new AvaPoint(points[i].X, points[i].Y));
            ctx.EndFigure(true);
        }

        return geometry;
    }

    #endregion

    #region 溢出「更多」

    private void OnSpillOpenChanged(bool open)
    {
        if (open)
            OpenSpill();
        else
            CloseSpill();
    }

    private void OpenSpill()
    {
        if (_moreView is null || _overflow.Count == 0)
            return;

        var gap = 6d;
        var step = ItemDiameter + gap;
        var laneCap = step * BubbleMenuLimits.SpillPerLane;
        var vertical = _spillDirection is BubbleMenuSpillDirection.Up or BubbleMenuSpillDirection.Down;
        var panel = new WrapPanel
        {
            Orientation = vertical ? global::Avalonia.Layout.Orientation.Vertical
                : global::Avalonia.Layout.Orientation.Horizontal,
            ItemWidth = ItemDiameter + gap,
            ItemHeight = ItemDiameter + gap,
            MaxHeight = vertical ? laneCap : double.PositiveInfinity,
            MaxWidth = vertical ? double.PositiveInfinity : laneCap
        };

        foreach (var item in _overflow)
        {
            var bubble = new BubbleMenuBubble
            {
                Width = ItemDiameter,
                Height = ItemDiameter,
                Shape = new EllipseGeometry(new AvaRect(0, 0, ItemDiameter, ItemDiameter)),
                Symbol = item.Icon,
                SymbolSize = ItemDiameter * IconGapRatio,
                IconLeft = (ItemDiameter - ItemDiameter * IconGapRatio) / 2d,
                IconTop = (ItemDiameter - ItemDiameter * IconGapRatio) / 2d,
                IconBrush = item.IconBrush,
                IsEnabled = item.IsEnabled,
                Tag = item
            };
            ToolTip.SetTip(bubble, item.ToolTip);
            bubble.PointerReleased += OnItemReleased;
            _spillViews.Add(bubble);
            panel.Children.Add(bubble);
        }

        var placement = _spillDirection switch
        {
            BubbleMenuSpillDirection.Up => PlacementMode.Top,
            BubbleMenuSpillDirection.Down => PlacementMode.Bottom,
            BubbleMenuSpillDirection.Left => PlacementMode.Left,
            _ => PlacementMode.Right
        };

        _spillPopup = new Popup
        {
            PlacementTarget = _moreView,
            Placement = placement,
            HorizontalOffset = 6,
            VerticalOffset = 6,
            IsLightDismissEnabled = true,
            Child = panel
        };
        _spillPopup.Closed += (_, _) =>
        {
            if (IsSpillOpen)
                SetCurrentValue(IsSpillOpenProperty, false);
        };
        _spillPopup.Open();
    }

    private void CloseSpill()
    {
        if (_spillPopup is null)
            return;

        var popup = _spillPopup;
        _spillPopup = null;
        popup.IsOpen = false;
        popup.Child = null;
        foreach (var view in _spillViews)
            view.PointerReleased -= OnItemReleased;
        _spillViews.Clear();
    }

    private void SetSpillOpen(bool open)
    {
        if (IsSpillOpen != open)
            SetCurrentValue(IsSpillOpenProperty, open);

        if (!open)
            CloseSpill();
    }

    #endregion

    #region 点击与拖拽

    private void OnItemReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender is not BubbleMenuBubble { Tag: BubbleMenuItem item })
            return;

        e.Handled = true;
        ItemInvoked?.Invoke(this, item);
        SetSpillOpen(false);
    }

    private void OnMoreReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Handled = true;
        SetCurrentValue(IsSpillOpenProperty, !IsSpillOpen);
    }

    private void OnMainPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
        _suppressClick = false;
        if (PositionMode == BubbleMenuPositionMode.Fixed)
            return;

        _pressed = true;
        _dragging = false;
        _pressPoint = e.GetPosition(GetHostElement() ?? this);
        _dragOrigin = GetOffset();
        e.Pointer.Capture(_main);
    }

    private void OnMainMoved(object? sender, PointerEventArgs e)
    {
        if (!_pressed || PositionMode == BubbleMenuPositionMode.Fixed)
            return;

        if (!_dragging)
        {
            var current = e.GetPosition(GetHostElement() ?? this);
            var dx = current.X - _pressPoint.X;
            var dy = current.Y - _pressPoint.Y;
            if (Math.Sqrt(dx * dx + dy * dy) < DragThreshold)
                return;

            BeginDrag();
            _dragging = true;
        }

        UpdateDrag(e);
    }

    private void OnMainReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Handled = true;

        var wasDragging = _dragging;
        _dragging = false;
        _pressed = false;
        e.Pointer.Capture(null);

        if (!wasDragging)
        {
            if (!_suppressClick)
                SetCurrentValue(IsExpandedProperty, !IsExpanded);
            return;
        }

        FinishDrag();
    }

    private void OnMainCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _pressed = false;
        if (!_dragging)
            return;

        _dragging = false;
        FinishDrag();
    }

    private void BeginDrag()
    {
        _suppressClick = true;
        SetSpillOpen(false);

        if (PositionMode != BubbleMenuPositionMode.DragOnScreen)
            return;

        var topLeft = GetScreenTopLeft();
        _screenHost.Resize(Footprint);
        _screenHost.Show(this, topLeft);
        _screenWindowStart = _screenHost.Position;
        _screenCursorStart = _screenHost.CursorPosition;
    }

    private void UpdateDrag(PointerEventArgs e)
    {
        if (PositionMode == BubbleMenuPositionMode.DragOnScreen && _screenHost.IsOpen)
        {
            var scale = this.GetVisualRoot()?.RenderScaling ?? 1d;
            var cursor = _screenHost.CursorPosition;
            var dx = (cursor.X - _screenCursorStart.X) / scale;
            var dy = (cursor.Y - _screenCursorStart.Y) / scale;
            _screenHost.MoveTo(new AvaPoint(_screenWindowStart.X + dx, _screenWindowStart.Y + dy));

            var workArea = _screenHost.WorkArea;
            var center = GetScreenCenterRelative(workArea);
            var dock = Dock != BubbleMenuDock.None
                ? Dock
                : BubbleMenuLayout.DetermineDock(center.X, center.Y, workArea.Width, workArea.Height);

            if (dock != _effectiveDock)
            {
                _effectiveDock = dock;
                Rebuild();
            }

            return;
        }

        var host = GetHostElement();
        if (host is null)
            return;

        var point = e.GetPosition(host);
        DragTo(new AvaPoint(
            _dragOrigin.X + (point.X - _pressPoint.X),
            _dragOrigin.Y + (point.Y - _pressPoint.Y)));
    }

    private void DragTo(AvaPoint target)
    {
        var host = GetHostSize();
        if (host.Width <= 0 || host.Height <= 0)
            return;

        var footprint = Footprint;
        var centerX = Math.Clamp(target.X + footprint / 2d, 0d, host.Width);
        var centerY = Math.Clamp(target.Y + footprint / 2d, 0d, host.Height);
        ApplyOffset(new AvaPoint(centerX - footprint / 2d, centerY - footprint / 2d));

        var dock = Dock != BubbleMenuDock.None
            ? Dock
            : BubbleMenuLayout.DetermineDock(centerX, centerY, host.Width, host.Height);

        if (dock != _effectiveDock)
        {
            _effectiveDock = dock;
            Rebuild();
        }
    }

    private void FinishDrag()
    {
        var footprint = Footprint;

        if (PositionMode == BubbleMenuPositionMode.DragOnScreen && _screenHost.IsOpen)
        {
            var workArea = _screenHost.WorkArea;
            var center = GetScreenCenterRelative(workArea);
            var (sx, sy, dock) = BubbleMenuLayout.SnapCenter(
                center.X, center.Y, workArea.Width, workArea.Height);

            _screenHost.MoveTo(new AvaPoint(
                workArea.Left + sx - footprint / 2d,
                workArea.Top + sy - footprint / 2d));

            _effectiveDock = Dock != BubbleMenuDock.None ? Dock : dock;
            Rebuild();
            DockChanged?.Invoke(this, _effectiveDock);
            return;
        }

        if (PositionMode == BubbleMenuPositionMode.DragInApp && TopLevel.GetTopLevel(this) is Window appWindow)
            appWindow.Activate();

        var host = GetHostSize();
        if (host.Width <= 0 || host.Height <= 0)
            return;

        var offset = GetOffset();
        var (cx, cy, snapDock) = BubbleMenuLayout.SnapCenter(
            offset.X + footprint / 2d, offset.Y + footprint / 2d, host.Width, host.Height);

        ApplyOffset(new AvaPoint(cx - footprint / 2d, cy - footprint / 2d));
        _effectiveDock = Dock != BubbleMenuDock.None ? Dock : snapDock;
        Rebuild();
        DockChanged?.Invoke(this, _effectiveDock);
    }

    private AvaPoint GetScreenCenterRelative(AvaRect workArea) => new(
        _screenHost.Position.X + Footprint / 2d - workArea.Left,
        _screenHost.Position.Y + Footprint / 2d - workArea.Top);

    #endregion

    #region 宿主

    private void OnExpandedChanged(bool expanded)
    {
        Rebuild();
        ExpandedChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnPositionModeChanged()
    {
        if (PositionMode != BubbleMenuPositionMode.DragOnScreen)
            _screenHost.Close();

        SetSpillOpen(false);
        Rebuild();
    }

    private Control? GetHostElement()
    {
        if (_screenHost.IsOpen)
            return null;

        return Parent as Control ?? TopLevel.GetTopLevel(this)?.Content as Control;
    }

    private AvaSize GetHostSize()
    {
        if (_screenHost.IsOpen)
        {
            var area = _screenHost.WorkArea;
            return new AvaSize(area.Width, area.Height);
        }

        var host = GetHostElement();
        if (host is null || host.Bounds.Width <= 0 || host.Bounds.Height <= 0)
            return default;

        return host.Bounds.Size;
    }

    private AvaPoint GetOffset()
    {
        if (_screenHost.IsOpen)
            return default;

        if (Parent is Canvas)
            return new AvaPoint(GetLeft(this), GetTop(this));

        return RenderTransform is TranslateTransform translate
            ? new AvaPoint(translate.X, translate.Y)
            : default;
    }

    private void ApplyOffset(AvaPoint offset)
    {
        if (_screenHost.IsOpen)
            return;

        if (Parent is Canvas)
        {
            SetLeft(this, offset.X);
            SetTop(this, offset.Y);
        }
        else
        {
            RenderTransformOrigin = RelativePoint.TopLeft;
            RenderTransform = new TranslateTransform(offset.X, offset.Y);
        }
    }

    private PixelPoint GetScreenTopLeft() =>
        TopLevel.GetTopLevel(this) is { } top
            ? top.PointToScreen(this.TranslatePoint(default, top) ?? default)
            : default;

    #endregion
}


