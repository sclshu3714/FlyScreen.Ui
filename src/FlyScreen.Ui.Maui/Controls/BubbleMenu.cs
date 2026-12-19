using System.Collections.ObjectModel;
using System.Collections.Specialized;
using FlyScreen.Ui.BubbleMenu;
using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>气泡菜单里的一个二级气泡。</summary>
public sealed class BubbleMenuItem
{
    public string? Id { get; set; }

    /// <summary>图标。</summary>
    public Symbol Icon { get; set; } = Symbol.Add;

    public string? ToolTip { get; set; }

    /// <summary>宿主自定义数据。</summary>
    public object? Tag { get; set; }

    public bool IsEnabled { get; set; } = true;

    public bool IsVisible { get; set; } = true;
}

/// <summary>
/// 气泡菜单：一个圆形主气泡，外圈最多 <see cref="BubbleMenuLimits.MaxItems"/> 个二级气泡。
/// <para>两种外观：<see cref="BubbleMenuStyle.RingSegment"/>（外圈切成扇形块）、
/// <see cref="BubbleMenuStyle.Detached"/>（独立圆形气泡散列）。</para>
/// <para>贴边：四边只开 180°、四角只开 90°；完全贴边时按方位裁切为半圆 / 四分圆。</para>
/// <para>溢出：单层放不下时预留一个槽位给「更多」，点击后沿边向上/下（或四角横/纵）展开溢出气泡。</para>
/// <para>位置：<see cref="BubbleMenuPositionMode.Fixed"/> 固定；其余三种可拖拽 —— MAUI 没有跨进程置顶窗口，
/// <see cref="BubbleMenuPositionMode.DragInApp"/> / <see cref="BubbleMenuPositionMode.DragOnScreen"/> 通过
/// <see cref="DockHost"/> 指定贴边基准（默认父容器），把控件放进页面级 AbsoluteLayout 即等价于「页内最上层」。</para>
/// </summary>
public class BubbleMenu : Grid
{
    private const double DragThreshold = 4d;
    private const double ItemGap = 6d;
    private const double IconGapRatio = 0.44d;

    public static readonly BindableProperty MenuStyleProperty = BindableProperty.Create(
        nameof(MenuStyle), typeof(BubbleMenuStyle), typeof(BubbleMenu), BubbleMenuStyle.RingSegment,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).Rebuild());

    public static readonly BindableProperty PositionModeProperty = BindableProperty.Create(
        nameof(PositionMode), typeof(BubbleMenuPositionMode), typeof(BubbleMenu),
        BubbleMenuPositionMode.DragInControl);

    public static readonly BindableProperty DockProperty = BindableProperty.Create(
        nameof(Dock), typeof(BubbleMenuDock), typeof(BubbleMenu), BubbleMenuDock.None,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).Rebuild());

    public static readonly BindableProperty IsExpandedProperty = BindableProperty.Create(
        nameof(IsExpanded), typeof(bool), typeof(BubbleMenu), false, BindingMode.TwoWay,
        propertyChanged: OnExpandedChanged);

    public static readonly BindableProperty IsSpillOpenProperty = BindableProperty.Create(
        nameof(IsSpillOpen), typeof(bool), typeof(BubbleMenu), false, BindingMode.TwoWay,
        propertyChanged: OnSpillOpenChanged);

    public static readonly BindableProperty MainIconProperty = BindableProperty.Create(
        nameof(MainIcon), typeof(Symbol), typeof(BubbleMenu), Symbol.Menu,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).ApplyMainIcon());

    public static readonly BindableProperty MainDiameterProperty = BindableProperty.Create(
        nameof(MainDiameter), typeof(double), typeof(BubbleMenu), 58d,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).Rebuild());

    public static readonly BindableProperty ItemDiameterProperty = BindableProperty.Create(
        nameof(ItemDiameter), typeof(double), typeof(BubbleMenu), 42d,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).Rebuild());

    public static readonly BindableProperty RingRadiusProperty = BindableProperty.Create(
        nameof(RingRadius), typeof(double), typeof(BubbleMenu), 104d,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).Rebuild());

    public static readonly BindableProperty SegmentGapDegreesProperty = BindableProperty.Create(
        nameof(SegmentGapDegrees), typeof(double), typeof(BubbleMenu), 3d,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).Rebuild());

    private readonly ObservableCollection<BubbleMenuItem> _items = new();
    private readonly GraphicsView _surface;
    private readonly AbsoluteLayout _body;
    private readonly SymbolIcon _mainIcon;
    private readonly List<Slot> _slots = new();
    private readonly List<View> _iconViews = new();
    private readonly List<BubbleMenuItem> _overflow = new();

    private readonly List<BubbleMenuItem> _spillItems = new();
    private readonly List<BubblePoint> _spillCenters = new();
    private readonly List<SymbolIcon> _spillViews = new();
    private BubblePoint _mainCenter;
    private BubblePoint _moreSpot;
    private int _pressedIndex = -1;
    private bool _dragging;
    private bool _panMoved;
    private bool _positioned;
    private double _offsetX;
    private double _offsetY;
    private Point _pressPoint;
    private double _dragBaseX;
    private double _dragBaseY;
    private bool _pointerDown;

    private BubbleMenuDock _effectiveDock;
    private BubbleMenuSpillDirection _spillDirection = BubbleMenuSpillDirection.Down;

    public BubbleMenu()
    {
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;
        IsClippedToBounds = true;

        // 画布铺满控件且永不移动：拖拽只改内部偏移量 _offsetX/_offsetY，
        // 因此 GraphicsView 的交互坐标始终稳定（不会像平移视图那样被反向补偿），
        // 桌面鼠标与手机触摸走同一套 StartInteraction/DragInteraction。
        _surface = new GraphicsView
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            Drawable = new SurfaceDrawable(this)
        };
        _surface.StartInteraction += OnStartInteraction;
        _surface.DragInteraction += OnDragInteraction;
        _surface.EndInteraction += OnEndInteraction;
        _surface.CancelInteraction += (_, _) =>
        {
            _dragging = false;
            _panMoved = false;
        };

        // 桌面端鼠标：GraphicsView 的原生画布不一定把 PointerMoved 透给交互事件，
        // 再挂一套指针手势，保证真实鼠标可以拖动（手机端仍走下面的触摸交互）。
        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += OnPointerPressed;
        pointer.PointerMoved += OnPointerMoved;
        pointer.PointerReleased += OnPointerReleased;
        _surface.GestureRecognizers.Add(pointer);
        this.Add(_surface, 0, 0);

        // 绝对定位容器：子图标按精确坐标摆放（Grid+Margin 在越界时会重新排布）。
        _body = new AbsoluteLayout
        {
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            InputTransparent = true
        };
        this.Add(_body, 0, 0);

        _mainIcon = new SymbolIcon(Symbol.Menu)
        {
            InputTransparent = true,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start
        };
        _body.Children.Add(_mainIcon);

        _items.CollectionChanged += OnItemsChanged;
        Loaded += (_, _) => Rebuild();
        SizeChanged += (_, _) =>
        {
            if (!_dragging && Dock == BubbleMenuDock.None)
                Rebuild();
        };
    }

    /// <summary>二级气泡集合（最多 <see cref="BubbleMenuLimits.MaxItems"/> 个参与布局）。</summary>
    public ObservableCollection<BubbleMenuItem> Items => _items;

    /// <summary>贴边 / 边界基准；为空时用父容器。</summary>
    public VisualElement? DockHost { get; set; }

    /// <summary>某个二级气泡被点击。</summary>
    public event EventHandler<BubbleMenuItem>? ItemInvoked;

    /// <summary>展开 / 收起状态变化。</summary>
    public event EventHandler? ExpandedChanged;

    /// <summary>贴边方位变化（拖拽吸附后）。</summary>
    public event EventHandler<BubbleMenuDock>? DockChanged;

    public BubbleMenuStyle MenuStyle
    {
        get => (BubbleMenuStyle)GetValue(MenuStyleProperty);
        set => SetValue(MenuStyleProperty, value);
    }

    public BubbleMenuPositionMode PositionMode
    {
        get => (BubbleMenuPositionMode)GetValue(PositionModeProperty);
        set => SetValue(PositionModeProperty, value);
    }

    /// <summary>显式指定贴边方位；<see cref="BubbleMenuDock.None"/> 时按当前位置自动推导。</summary>
    public BubbleMenuDock Dock
    {
        get => (BubbleMenuDock)GetValue(DockProperty);
        set => SetValue(DockProperty, value);
    }

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool IsSpillOpen
    {
        get => (bool)GetValue(IsSpillOpenProperty);
        set => SetValue(IsSpillOpenProperty, value);
    }

    public Symbol MainIcon
    {
        get => (Symbol)GetValue(MainIconProperty);
        set => SetValue(MainIconProperty, value);
    }

    public double MainDiameter
    {
        get => (double)GetValue(MainDiameterProperty);
        set => SetValue(MainDiameterProperty, value);
    }

    public double ItemDiameter
    {
        get => (double)GetValue(ItemDiameterProperty);
        set => SetValue(ItemDiameterProperty, value);
    }

    public double RingRadius
    {
        get => (double)GetValue(RingRadiusProperty);
        set => SetValue(RingRadiusProperty, value);
    }

    /// <summary>扇区之间的角度缝隙。</summary>
    public double SegmentGapDegrees
    {
        get => (double)GetValue(SegmentGapDegreesProperty);
        set => SetValue(SegmentGapDegreesProperty, value);
    }

    /// <summary>控件自身占位边长（以主气泡为圆心、容纳整圈气泡）。</summary>
    public double Footprint => (RingRadius + ItemDiameter / 2d + 10d) * 2d;

    /// <summary>当前生效的贴边方位。</summary>
    public BubbleMenuDock EffectiveDock => _effectiveDock;

    private static void OnExpandedChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var menu = (BubbleMenu)bindable;
        if (!(bool)newValue)
            menu.SetSpillOpen(false);
        menu.ApplyMainIcon();
        menu.Rebuild();
        menu.ExpandedChanged?.Invoke(menu, EventArgs.Empty);
    }

    private static void OnSpillOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var menu = (BubbleMenu)bindable;
        if ((bool)newValue)
            menu.OpenSpill();
        else
            menu.CloseSpill();
    }

    /// <summary>重新排布（外部改了条目属性后可手动调用）。</summary>
    public void Rebuild()
    {
        var footprint = Footprint;
        _body.WidthRequest = Width > 0 ? Width : footprint;
        _body.HeightRequest = Height > 0 ? Height : footprint;

        RemoveIconViews();
        SetSpillOpen(false);

        _mainCenter = new BubblePoint(footprint / 2d, footprint / 2d);

        if (!_positioned && Width > 0 && Height > 0)
        {
            _positioned = true;
            _offsetX = (Width - footprint) / 2d;
            _offsetY = (Height - footprint) / 2d;
        }

        ApplyOffset();
        ApplyMainIcon();

        var host = GetHostSize();
        var (centerX, centerY) = GetCenterInHost();
        var dock = Dock != BubbleMenuDock.None
            ? Dock
            : host.Width > 0 && host.Height > 0
                ? BubbleMenuLayout.DetermineDock(centerX, centerY, host.Width, host.Height)
                : BubbleMenuDock.None;

        var dockChanged = dock != _effectiveDock;
        _effectiveDock = dock;
        UpdateClip(dock);
        if (dockChanged)
            DockChanged?.Invoke(this, dock);

        _slots.Clear();
        _overflow.Clear();

        if (IsExpanded)
            BuildSlots(dock, host, centerX, centerY);

        _surface.Invalidate();
    }

    private void ApplyOffset()
    {
        // 图标容器不整体平移（平移会让 AbsoluteLayout 子元素的绝对坐标在部分平台上错位），
        // 改为把偏移量逐个叠加到子元素坐标上，与画布 Draw 的坐标系保持一致。
        PositionChildren();
    }

    /// <summary>按当前偏移重排主图标与二级图标（控件坐标系）。</summary>
    private void PositionChildren()
    {
        if (Width <= 0 || Height <= 0)
            return;

        _body.WidthRequest = Width;
        _body.HeightRequest = Height;

        var mainSize = MainDiameter * 0.46d;
        AbsoluteLayout.SetLayoutBounds(_mainIcon,
            new Rect(_offsetX + _mainCenter.X - mainSize / 2d, _offsetY + _mainCenter.Y - mainSize / 2d, mainSize, mainSize));

        var size = ItemDiameter * IconGapRatio;
        for (var i = 0; i < _iconViews.Count && i < _slots.Count; i++)
        {
            var spot = _slots[i].Spot;
            AbsoluteLayout.SetLayoutBounds(_iconViews[i],
                new Rect(_offsetX + spot.X - size / 2d, _offsetY + spot.Y - size / 2d, size, size));
        }
    }

    private void BuildSlots(BubbleMenuDock dock, (double Width, double Height) host, double centerX, double centerY)
    {
        var items = _items.Where(i => i.IsVisible).Take(BubbleMenuLimits.MaxItems).ToList();
        if (items.Count == 0)
            return;

        var span = BubbleMenuLayout.ArcSpan(dock);
        var capacity = BubbleMenuLayout.Capacity(span, RingRadius, ItemDiameter, ItemGap);
        var (slots, overflow, showMore) = BubbleMenuLayout.Partition(items.Count, capacity);
        var totalSlots = slots + (showMore ? 1 : 0);
        var angles = BubbleMenuLayout.SlotAngles(dock, totalSlots);
        if (angles.Length == 0)
            return;

        var slotWidth = span >= 359.5
            ? 360d / totalSlots
            : totalSlots > 1
                ? (span - span * 0.06d * 2d) / (totalSlots - 1)
                : span;

        _spillDirection = BubbleMenuLayout.ChooseSpill(dock, centerX, centerY, host.Width, host.Height);
        var moreAtTail = BubbleMenuLayout.SpillAtTail(_spillDirection);
        var moreIndex = showMore ? (moreAtTail ? totalSlots - 1 : 0) : -1;

        var itemIndex = 0;
        for (var i = 0; i < totalSlots; i++)
        {
            var angle = angles[i];
            var (start, sweep) = BubbleMenuLayout.InsetSector(angle - slotWidth / 2d, slotWidth, SegmentGapDegrees);
            var spot = BubblePoint.Polar(_mainCenter, angle, RingRadius);

            if (i == moreIndex)
            {
                _moreSpot = spot;
                _slots.Add(new Slot(null, true, angle, start, sweep, spot));
                continue;
            }

            if (itemIndex >= slots)
                break;

            _slots.Add(new Slot(items[itemIndex++], false, angle, start, sweep, spot));
        }

        if (showMore)
            _overflow.AddRange(items.Skip(slots));

        AddIconViews();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void ApplyMainIcon()
    {
        var diameter = MainDiameter;
        var size = diameter * 0.46d;
        _mainIcon.Symbol = MainIcon;
        _mainIcon.IconSize = size;
        _mainIcon.Foreground = Res("TextOnAccentBrush", "#FFFFFF");
        _mainIcon.WidthRequest = size;
        _mainIcon.HeightRequest = size;
        _mainIcon.Rotation = IsExpanded ? 45d : 0d;
        AbsoluteLayout.SetLayoutBounds(_mainIcon,
            new Rect(_offsetX + _mainCenter.X - size / 2d, _offsetY + _mainCenter.Y - size / 2d, size, size));
        AbsoluteLayout.SetLayoutFlags(_mainIcon, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.None);
    }

    private void AddIconViews()
    {
        var size = ItemDiameter * IconGapRatio;

        foreach (var slot in _slots)
        {
            var icon = new SymbolIcon(slot.IsMore ? Symbol.More : slot.Item!.Icon)
            {
                IconSize = size,
                WidthRequest = size,
                HeightRequest = size,
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Start,
                Foreground = slot.IsMore
                    ? Res("AccentBrush", "#2563EB")
                    : Res("IconBrush", "#374151"),
                Opacity = slot.Item is { IsEnabled: false } ? 0.45d : 1d
            };
            AbsoluteLayout.SetLayoutBounds(icon, new Rect(_offsetX + slot.Spot.X - size / 2d, _offsetY + slot.Spot.Y - size / 2d, size, size));
            AbsoluteLayout.SetLayoutFlags(icon, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.None);
            _body.Children.Add(icon);
            _iconViews.Add(icon);
        }
    }

    private void RemoveIconViews()
    {
        foreach (var view in _iconViews)
            _body.Children.Remove(view);
        _iconViews.Clear();
    }

    private void UpdateClip(BubbleMenuDock dock)
    {
        _body.Clip = dock == BubbleMenuDock.None ? null : new RectangleGeometry(GetClipInControl());
    }

    /// <summary>控件坐标系下的可见矩形（贴边后只留朝向内部的一半 / 四分之一）。</summary>
    private Rect GetClipInControl()
    {
        var half = Footprint / 2d;
        var cx = _offsetX + half;
        var cy = _offsetY + half;
        var w = Width;
        var h = Height;
        if (w <= 0 || h <= 0)
            return new Rect(0, 0, Math.Max(w, 0), Math.Max(h, 0));

        return _effectiveDock switch
        {
            BubbleMenuDock.Left => new Rect(Math.Max(cx, 0), 0, Math.Max(w - cx, 0), h),
            BubbleMenuDock.Right => new Rect(0, 0, Math.Max(cx, 0), h),
            BubbleMenuDock.Top => new Rect(0, Math.Max(cy, 0), w, Math.Max(h - cy, 0)),
            BubbleMenuDock.Bottom => new Rect(0, 0, w, Math.Max(cy, 0)),
            BubbleMenuDock.TopLeft => new Rect(Math.Max(cx, 0), Math.Max(cy, 0), Math.Max(w - cx, 0), Math.Max(h - cy, 0)),
            BubbleMenuDock.TopRight => new Rect(0, Math.Max(cy, 0), Math.Max(cx, 0), Math.Max(h - cy, 0)),
            BubbleMenuDock.BottomLeft => new Rect(Math.Max(cx, 0), 0, Math.Max(w - cx, 0), Math.Max(cy, 0)),
            BubbleMenuDock.BottomRight => new Rect(0, 0, Math.Max(cx, 0), Math.Max(cy, 0)),
            _ => new Rect(0, 0, w, h)
        };
    }

    #region 触摸

    private void OnPointerPressed(object? sender, PointerEventArgs e)
    {
        var p = e.GetPosition(_surface);
        if (p is null)
            return;

        _pointerDown = true;
        BeginDrag(p.Value);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_pointerDown)
            return;

        var p = e.GetPosition(_surface);
        if (p is not null)
            UpdateDrag(p.Value);
    }

    private void OnPointerReleased(object? sender, PointerEventArgs e)
    {
        if (!_pointerDown)
            return;

        _pointerDown = false;
        var p = e.GetPosition(_surface);
        EndDrag(p ?? new Point(_pressPoint.X, _pressPoint.Y));
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        if (_pointerDown)
            return;

        var p = e.Touches.Length > 0 ? e.Touches[0] : default;
        BeginDrag(new Point(p.X, p.Y));
    }

    private void BeginDrag(Point point)
    {
        _pressPoint = point;
        _dragBaseX = _offsetX;
        _dragBaseY = _offsetY;
        _panMoved = false;
        _dragging = false;
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        if (_pointerDown || PositionMode == BubbleMenuPositionMode.Fixed || e.Touches.Length == 0)
            return;

        UpdateDrag(new Point(e.Touches[0].X, e.Touches[0].Y));
    }

    private void UpdateDrag(Point point)
    {
        if (PositionMode == BubbleMenuPositionMode.Fixed)
            return;

        var dx = point.X - _pressPoint.X;
        var dy = point.Y - _pressPoint.Y;

        if (!_panMoved)
        {
            if (Math.Abs(dx) < DragThreshold && Math.Abs(dy) < DragThreshold)
                return;

            _panMoved = true;
            _dragging = true;
            if (IsSpillOpen)
                SetSpillOpen(false);
        }

        var half = Footprint / 2d;
        _offsetX = Math.Clamp(_dragBaseX + dx, -half, Width - half);
        _offsetY = Math.Clamp(_dragBaseY + dy, -half, Height - half);
        ApplyOffset();
        _surface.Invalidate();
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        if (_pointerDown)
            return;

        var p = e.Touches.Length > 0 ? e.Touches[0] : new PointF((float)(_mainCenter.X + _offsetX), (float)(_mainCenter.Y + _offsetY));
        EndDrag(new Point(p.X, p.Y));
    }

    private void EndDrag(Point point)
    {
        var dragged = _panMoved;
        _dragging = false;
        _panMoved = false;

        if (dragged)
        {
            FinishDrag();
            return;
        }

        HandleTap(point.X, point.Y);
    }

    private void HandleTap(double x, double y)
    {
        // 溢出面板优先命中：点中回收的气泡就触发，点空白收起。
        var spillIndex = HitSpill(x, y);
        if (IsSpillOpen && spillIndex >= 0 && spillIndex < _spillItems.Count)
        {
            var spillItem = _spillItems[spillIndex];
            IsSpillOpen = false;
            if (spillItem.IsEnabled)
                ItemInvoked?.Invoke(this, spillItem);
            return;
        }

        var index = -1;
        var target = HitTest(x - _offsetX, y - _offsetY, ref index);
        if (IsSpillOpen && target == HitTarget.None)
        {
            IsSpillOpen = false;
            return;
        }

        if (target == HitTarget.Main)
        {
            if (IsSpillOpen)
                SetSpillOpen(false);
            IsExpanded = !IsExpanded;
            return;
        }

        if (target != HitTarget.Item || index < 0 || index >= _slots.Count)
            return;

        var slot = _slots[index];
        if (slot.IsMore)
            IsSpillOpen = !IsSpillOpen;
        else if (slot.Item is { IsEnabled: true })
            ItemInvoked?.Invoke(this, slot.Item);
    }

    private void FinishDrag()
    {
        var host = GetHostSize();
        if (host.Width <= 0 || host.Height <= 0)
        {
            Rebuild();
            return;
        }

        var (centerX, centerY) = GetCenterInHost();
        var (x, y, _) = BubbleMenuLayout.SnapCenter(centerX, centerY, host.Width, host.Height);

        _offsetX = x - Footprint / 2d;
        _offsetY = y - Footprint / 2d;
        ApplyOffset();

        Rebuild();
    }

    private HitTarget HitTest(double x, double y, ref int index)
    {
        var point = new BubblePoint(x, y);
        if (point.DistanceTo(_mainCenter) <= MainDiameter / 2d)
            return HitTarget.Main;

        if (!IsExpanded)
            return HitTarget.None;

        for (var i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (MenuStyle == BubbleMenuStyle.Detached)
            {
                if (point.DistanceTo(slot.Spot) <= ItemDiameter / 2d)
                {
                    index = i;
                    return HitTarget.Item;
                }

                continue;
            }

            var dx = x - _mainCenter.X;
            var dy = y - _mainCenter.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < RingRadius - ItemDiameter / 2d || distance > RingRadius + ItemDiameter / 2d)
                continue;

            var angle = Math.Atan2(dy, dx) * 180d / Math.PI;
            if (AngleWithin(angle, slot.Start, slot.Sweep))
            {
                index = i;
                return HitTarget.Item;
            }
        }

        return HitTarget.None;
    }

    private static bool AngleWithin(double angle, double start, double sweep)
    {
        var normalized = Normalize(angle);
        var offset = Normalize(normalized - Normalize(start));
        return offset <= sweep;
    }

    private static double Normalize(double angle)
    {
        var value = angle % 360d;
        return value < 0 ? value + 360d : value;
    }

    #endregion

    #region 宿主与溢出

    private (double Width, double Height) GetHostSize() => (Width, Height);

    private (double X, double Y) GetCenterInHost()
    {
        var half = Footprint / 2d;
        return (_offsetX + half, _offsetY + half);
    }

    private void SetSpillOpen(bool open)
    {
        if (IsSpillOpen != open)
            SetValue(IsSpillOpenProperty, open);
        else if (!open)
            CloseSpill();
    }

    private void OpenSpill()
    {
        if (_overflow.Count == 0 || Width <= 0 || Height <= 0)
            return;

        CloseSpill();

        var radius = ItemDiameter / 2d;
        var step = ItemDiameter + 10d;
        var vector = BubbleMenuLayout.SpillVector(_spillDirection);
        var lane = new BubblePoint(-vector.Y, vector.X);
        var perLane = BubbleMenuLimits.SpillPerLane;
        var iconSize = ItemDiameter * 0.44d;

        // 溢出气泡就地画在本控件内（MAUI 没有窗口级 Popup，浮层宿主在 Gallery 这类
        // 嵌套页面里不可靠），坐标统一用控件坐标系，并按控件范围收敛。
        var baseX = _offsetX + _moreSpot.X + vector.X * RingRadius * 0.6d;
        var baseY = _offsetY + _moreSpot.Y + vector.Y * RingRadius * 0.6d;
        var minEdge = radius + 6;
        var maxX = Math.Max(minEdge, Width - minEdge);
        var maxY = Math.Max(minEdge, Height - minEdge);

        for (var i = 0; i < _overflow.Count; i++)
        {
            var item = _overflow[i];
            var laneIndex = i / perLane;
            var slot = i % perLane;
            var cx = Math.Clamp(baseX + vector.X * step * (slot + 1) + lane.X * step * laneIndex, minEdge, maxX);
            var cy = Math.Clamp(baseY + vector.Y * step * (slot + 1) + lane.Y * step * laneIndex, minEdge, maxY);

            _spillItems.Add(item);
            _spillCenters.Add(new BubblePoint(cx, cy));

            var icon = new SymbolIcon(item.Icon)
            {
                IconSize = iconSize,
                WidthRequest = iconSize,
                HeightRequest = iconSize,
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Start,
                Foreground = Res("IconBrush", "#374151"),
                Opacity = item.IsEnabled ? 1d : 0.45d
            };
            AbsoluteLayout.SetLayoutBounds(icon, new Rect(cx - iconSize / 2d, cy - iconSize / 2d, iconSize, iconSize));
            AbsoluteLayout.SetLayoutFlags(icon, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.None);
            _body.Children.Add(icon);
            _spillViews.Add(icon);
        }

        _surface.Invalidate();
    }

    private void CloseSpill()
    {
        if (_spillViews.Count == 0 && _spillItems.Count == 0)
            return;

        foreach (var view in _spillViews)
            _body.Children.Remove(view);
        _spillViews.Clear();
        _spillItems.Clear();
        _spillCenters.Clear();
        _surface.Invalidate();
    }

    /// <summary>命中溢出面板里的某个二级气泡，返回下标；未命中返回 -1。</summary>
    private int HitSpill(double x, double y)
    {
        if (!IsSpillOpen)
            return -1;

        var radius = ItemDiameter / 2d + 2d;
        var point = new BubblePoint(x, y);
        for (var i = 0; i < _spillCenters.Count; i++)
        {
            if (point.DistanceTo(_spillCenters[i]) <= radius)
                return i;
        }

        return -1;
    }

    #endregion

    #region 绘制

    private void Draw(ICanvas canvas)
    {
        var accent = Res("AccentBrush", "#2563EB");
        var accentLight = Res("AccentLightBrush", "#DBEAFE");
        var card = Res("CardBackgroundBrush", "#FFFFFF");
        var stroke = Res("StrokePrimaryBrush", "#D1D5DB");

        canvas.SaveState();

        // 贴边裁切：只保留朝向容器内部的一半 / 四分之一，超出部分一律不画。
        if (_effectiveDock != BubbleMenuDock.None)
        {
            var clip = GetClipInControl();
            canvas.ClipRectangle((float)clip.Left, (float)clip.Top, (float)clip.Width, (float)clip.Height);
        }

        canvas.Translate((float)_offsetX, (float)_offsetY);

        if (IsExpanded)
        {
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                var active = slot.IsMore || i == _pressedIndex;
                canvas.FillColor = active ? accentLight : card;
                canvas.StrokeColor = active ? accent : stroke;
                canvas.StrokeSize = 1f;

                if (MenuStyle == BubbleMenuStyle.RingSegment)
                {
                    var contour = BubbleMenuLayout.SectorContour(
                        _mainCenter,
                        RingRadius - ItemDiameter / 2d,
                        RingRadius + ItemDiameter / 2d,
                        slot.Start,
                        slot.Sweep);
                    if (contour.Length < 3)
                        continue;

                    var path = new PathF();
                    path.MoveTo((float)contour[0].X, (float)contour[0].Y);
                    for (var k = 1; k < contour.Length; k++)
                        path.LineTo((float)contour[k].X, (float)contour[k].Y);
                    path.Close();

                    canvas.FillPath(path);
                    canvas.DrawPath(path);
                }
                else
                {
                    var r = ItemDiameter / 2d;
                    canvas.FillEllipse((float)(slot.Spot.X - r), (float)(slot.Spot.Y - r), (float)(r * 2), (float)(r * 2));
                    canvas.DrawEllipse((float)(slot.Spot.X - r), (float)(slot.Spot.Y - r), (float)(r * 2), (float)(r * 2));
                }
            }
        }

        var mainRadius = MainDiameter / 2d;
        canvas.FillColor = accent;
        canvas.FillEllipse(
            (float)(_mainCenter.X - mainRadius),
            (float)(_mainCenter.Y - mainRadius),
            (float)MainDiameter,
            (float)MainDiameter);



        canvas.StrokeColor = accentLight.WithAlpha(0.55f);
        canvas.StrokeSize = 1f;
        canvas.DrawEllipse(
            (float)(_mainCenter.X - mainRadius),
            (float)(_mainCenter.Y - mainRadius),
            (float)MainDiameter,
            (float)MainDiameter);

        canvas.RestoreState();

        // 溢出气泡：画在控件坐标系里，压在圆环之上。
        if (IsSpillOpen && _spillCenters.Count > 0)
        {
            var r = ItemDiameter / 2d;
            for (var i = 0; i < _spillCenters.Count; i++)
            {
                var c = _spillCenters[i];
                canvas.FillColor = card;
                canvas.StrokeColor = stroke;
                canvas.StrokeSize = 1f;
                canvas.FillEllipse((float)(c.X - r), (float)(c.Y - r), (float)ItemDiameter, (float)ItemDiameter);
                canvas.DrawEllipse((float)(c.X - r), (float)(c.Y - r), (float)ItemDiameter, (float)ItemDiameter);
            }
        }
    }

    /// <summary>把主气泡定位到控件坐标系中的指定圆心（会按边界收敛并重新推导贴边方位）。</summary>
    public void PlaceAt(double centerX, double centerY)
    {
        var half = Footprint / 2d;
        _positioned = true;
        _offsetX = Math.Clamp(centerX - half, -half, Math.Max(-half, Width - half));
        _offsetY = Math.Clamp(centerY - half, -half, Math.Max(-half, Height - half));
        ApplyOffset();
        Rebuild();
    }

    private static Color Res(string key, string fallback)
    {
        var value = fallback.StartsWith('#') ? Microsoft.Maui.Graphics.Color.FromArgb(fallback) : Colors.Gray;
        return ThemeColors.Get(key, value);
    }

    private sealed class SurfaceDrawable(BubbleMenu owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect) => owner.Draw(canvas);
    }

    private enum HitTarget
    {
        None,
        Main,
        Item
    }

    private sealed record Slot(BubbleMenuItem? Item, bool IsMore, double Angle, double Start, double Sweep, BubblePoint Spot);

    #endregion
}


