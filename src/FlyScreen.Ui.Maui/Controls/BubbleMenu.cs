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

    public static readonly BindableProperty ShowMainButtonProperty = BindableProperty.Create(
        nameof(ShowMainButton), typeof(bool), typeof(BubbleMenu), true,
        propertyChanged: (b, _, _) => ((BubbleMenu)b).Rebuild());

    public static readonly BindableProperty LongPressDurationProperty = BindableProperty.Create(
        nameof(LongPressDuration), typeof(double), typeof(BubbleMenu), 500d);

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
    private HitTarget _hoverTarget;
    private HitTarget _pressTarget;
    private int _hoverIndex = -1;
    private int _pressIndex = -1;
    private bool _dragging;
    private bool _panMoved;
    /// <summary>拖动期间屏蔽贴边推导（不裁切、整圈完整），松手后恢复。</summary>
    private bool _suppressDock;
    private bool _positioned;
    private double _offsetX;
    private double _offsetY;
    private Point _pressPoint;
    private double _dragBaseX;
    private double _dragBaseY;
    private double _dragBaseTx;
    private double _dragBaseTy;
    private double _pressParentX;
    private double _pressParentY;
    private bool _appDrag;
    private bool _pointerDown;

    private IDispatcherTimer? _longPressTimer;
    private Point _longPressPoint;
    private bool _longPressOnEmpty;
    private bool _longPressed;

    private BubbleMenuDock _effectiveDock;
    private BubbleMenuSpillDirection _spillDirection = BubbleMenuSpillDirection.Down;

    public BubbleMenu()
    {
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;
        // 不裁切：拖动时气泡环可以压出控件边界而不被切掉；
        // 贴边后的半圆/四分圆由 Canvas.ClipRectangle 与 _body.Clip 完成。
        IsClippedToBounds = false;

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
        // 桌面端鼠标悬停：GraphicsView 自带 hover 事件，和触摸交互走同一套命中逻辑。
        _surface.StartHoverInteraction += (_, e) => OnHoverMove(e);
        _surface.MoveHoverInteraction += (_, e) => OnHoverMove(e);
        _surface.EndHoverInteraction += (_, _) =>
        {
            if (!_pointerDown)
                SetHover((HitTarget.None, -1));
        };
        _surface.CancelInteraction += (_, _) =>
        {
            _dragging = false;
            _panMoved = false;
            CancelLongPress();
        };

        // 桌面端鼠标：GraphicsView 的原生画布不一定把 PointerMoved 透给交互事件，
        // 再挂一套指针手势，保证真实鼠标可以拖动（手机端仍走下面的触摸交互）。
        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += OnPointerPressed;
        pointer.PointerMoved += OnPointerMoved;
        pointer.PointerReleased += OnPointerReleased;
        pointer.PointerExited += OnPointerExited;
        pointer.PointerEntered += (_, e) =>
        {
            var pos = e.GetPosition(_surface);
            if (pos is not null && !_pointerDown)
                SetHover(ResolveHit(pos.Value.X, pos.Value.Y));
        };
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

    /// <summary>
    /// 是否显示中间的主气泡按钮。手机 / 触屏场景常设为 false：界面上不出现常驻气泡，
    /// 靠长按（<see cref="LongPressDuration"/>）就地弹出整圈菜单。
    /// </summary>
    public bool ShowMainButton
    {
        get => (bool)GetValue(ShowMainButtonProperty);
        set => SetValue(ShowMainButtonProperty, value);
    }

    /// <summary>长按触发毫秒数；≤0 关闭长按弹菜单。</summary>
    public double LongPressDuration
    {
        get => (double)GetValue(LongPressDurationProperty);
        set => SetValue(LongPressDurationProperty, value);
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
            : _suppressDock
                ? BubbleMenuDock.None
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

        // 拖动时这个方法每帧都会执行：宽高没变就不要重复赋值，否则每帧白跑一次 measure/invalidate。
        if (Math.Abs(_body.WidthRequest - Width) > 0.01d)
            _body.WidthRequest = Width;
        if (Math.Abs(_body.HeightRequest - Height) > 0.01d)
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

        // 图标的裁切必须自己算：Clip 在 Windows 上不裁 AbsoluteLayout 的子视图，
        // 被裁掉的扇区图标会浮在控件外层，所以每帧按可见区域直接隐藏。
        UpdateIconVisibility();
    }

    /// <summary>图标可见性跟随可见区域（控件边界 ∩ 贴边后的半圆/四分圆）。</summary>
    private void UpdateIconVisibility()
    {
        for (var i = 0; i < _iconViews.Count && i < _slots.Count; i++)
        {
            var slot = _slots[i];
            // 用 Opacity 隐藏，不用 IsVisible：IsVisible 变化会让 AbsoluteLayout 重新 measure/arrange，
            // 拖动中每跨一个图标边界就抖一次布局（表现为拖动时突然卡一下）。
            _iconViews[i].Opacity = SpotVisible(slot.Spot)
                ? (slot.Item is { IsEnabled: false } ? 0.45d : 1d)
                : 0d;
        }
    }

    /// <summary>图标中心是否落在可见区域内。</summary>
    private bool SpotVisible(BubblePoint spot)
    {
        var x = _offsetX + spot.X;
        var y = _offsetY + spot.Y;
        var half = ItemDiameter / 2d;

        // 画布画不到控件之外：越界的图标必须一起消失，否则会浮在别的控件上层。
        if (Width > 0 && Height > 0 &&
            (x < -half || y < -half || x > Width + half || y > Height + half))
            return false;

        if (_effectiveDock == BubbleMenuDock.None)
            return true;

        var clip = GetClipInControl();
        return x >= clip.Left - half && x <= clip.Right + half
            && y >= clip.Top - half && y <= clip.Bottom + half;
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
        var cells = BubbleMenuLayout.SlotCells(dock, totalSlots);
        if (cells.Length == 0)
            return;

        _spillDirection = BubbleMenuLayout.ChooseSpill(dock, centerX, centerY, host.Width, host.Height);
        var moreAtTail = BubbleMenuLayout.SpillAtTail(_spillDirection);
        var moreIndex = showMore ? (moreAtTail ? totalSlots - 1 : 0) : -1;

        var itemIndex = 0;
        for (var i = 0; i < totalSlots; i++)
        {
            var (angle, cell) = cells[i];
            var (start, sweep) = BubbleMenuLayout.InsetCell(angle - cell / 2d, cell, SegmentGapDegrees, i, totalSlots);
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
        // 隐藏主气泡：图标视图一起隐掉（IsVisible 而不是 Opacity，避免透明区域仍参与命中/布局观感）。
        _mainIcon.IsVisible = ShowMainButton;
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
                Opacity = !SpotVisible(slot.Spot) ? 0d : slot.Item is { IsEnabled: false } ? 0.45d : 1d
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
        var hit = ResolveHit(p.Value.X, p.Value.Y);
        SetHover(hit);
        SetPress(hit);
        BeginDrag(p.Value);
        StartLongPress(p.Value, hit.Target == HitTarget.None);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var p = e.GetPosition(_surface);
        if (p is null)
            return;

        if (!_pointerDown)
        {
            // 桌面端悬停：未按键时用指针位置驱动 hover 高亮。
            SetHover(ResolveHit(p.Value.X, p.Value.Y));
            return;
        }

        UpdateDrag(p.Value);
    }

    private void OnPointerReleased(object? sender, PointerEventArgs e)
    {
        if (!_pointerDown)
            return;

        _pointerDown = false;
        ClearPress();
        var p = e.GetPosition(_surface);
        EndDrag(p ?? new Point(_pressPoint.X, _pressPoint.Y));
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        if (_pointerDown)
            return;

        SetHover((HitTarget.None, -1));
    }

    private void OnHoverMove(TouchEventArgs e)
    {
        if (_pointerDown || e.Touches.Length == 0)
            return;

        SetHover(ResolveHit(e.Touches[0].X, e.Touches[0].Y));
    }

    /// <summary>统一定位：溢出气泡优先，其次主气泡 / 圆环扇区。</summary>
    private (HitTarget Target, int Index) ResolveHit(double x, double y)
    {
        var spill = HitSpill(x, y);
        if (IsSpillOpen && spill >= 0)
            return (HitTarget.Spill, spill);

        var index = -1;
        var target = HitTest(x - _offsetX, y - _offsetY, ref index);
        return (target, index);
    }

    private void SetHover((HitTarget Target, int Index) hit)
    {
        if (_hoverTarget == hit.Target && _hoverIndex == hit.Index)
            return;

        _hoverTarget = hit.Target;
        _hoverIndex = hit.Index;
        ApplyIconTint();
        _surface.Invalidate();
    }

    private void SetPress((HitTarget Target, int Index) hit)
    {
        _pressTarget = hit.Target;
        _pressIndex = hit.Index;
        ApplyIconTint();
        _surface.Invalidate();
    }

    private void ClearPress()
    {
        if (_pressTarget == HitTarget.None && _pressIndex < 0)
            return;

        _pressTarget = HitTarget.None;
        _pressIndex = -1;
        ApplyIconTint();
        _surface.Invalidate();
    }

    /// <summary>悬停 / 按下时把对应图标染成主色，移开后还原。</summary>
    private void ApplyIconTint()
    {
        var normal = Res("IconBrush", "#374151");
        var accent = Res("AccentBrush", "#2563EB");

        for (var i = 0; i < _iconViews.Count; i++)
        {
            var hot = (_hoverTarget == HitTarget.Item && _hoverIndex == i) ||
                      (_pressTarget == HitTarget.Item && _pressIndex == i);
            if (_iconViews[i] is SymbolIcon symbol)
                symbol.Foreground = hot ? accent : normal;
        }

        for (var i = 0; i < _spillViews.Count; i++)
        {
            var hot = (_hoverTarget == HitTarget.Spill && _hoverIndex == i) ||
                      (_pressTarget == HitTarget.Spill && _pressIndex == i);
            _spillViews[i].Foreground = hot ? accent : normal;
        }

        _mainIcon.Foreground = Colors.White;
        _mainIcon.Opacity = _hoverTarget == HitTarget.Main || _pressTarget == HitTarget.Main ? 1d : 0.95d;
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        if (_pointerDown)
            return;

        var p = e.Touches.Length > 0 ? e.Touches[0] : default;
        // 触摸没有 hover，按下即给按下态反馈。
        var hit = ResolveHit(p.X, p.Y);
        SetPress(hit);
        BeginDrag(new Point(p.X, p.Y));
        StartLongPress(new Point(p.X, p.Y), hit.Target == HitTarget.None);
    }

    private void BeginDrag(Point point)    {
        _pressPoint = point;
        _dragBaseX = _offsetX;
        _dragBaseY = _offsetY;
        _dragBaseTx = TranslationX;
        _dragBaseTy = TranslationY;
        _pressParentX = point.X + TranslationX;
        _pressParentY = point.Y + TranslationY;
        _appDrag = PositionMode is BubbleMenuPositionMode.DragInApp or BubbleMenuPositionMode.DragOnScreen;
        _panMoved = false;
        _dragging = false;
        _longPressed = false;
    }

    #region 长按

    /// <summary>
    /// 按下开始时启动长按计时。只有按在空白处（命中 None）才参与长按，
    /// 避免与"按住主气泡/扇区"的拖动、点击互相抢占。
    /// </summary>
    private void StartLongPress(Point point, bool onEmpty)
    {
        if (LongPressDuration <= 0 || !onEmpty)
            return;

        var dispatcher = Dispatcher ?? Application.Current?.Dispatcher;
        if (dispatcher is null)
            return;

        if (_longPressTimer is null)
        {
            _longPressTimer = dispatcher.CreateTimer();
            _longPressTimer.IsRepeating = false;
            _longPressTimer.Tick += (_, _) => OnLongPressElapsed();
        }

        _longPressPoint = point;
        _longPressOnEmpty = true;
        _longPressTimer.Stop();
        _longPressTimer.Interval = TimeSpan.FromMilliseconds(LongPressDuration);
        _longPressTimer.Start();
    }

    private void CancelLongPress()
    {
        _longPressOnEmpty = false;
        _longPressTimer?.Stop();
    }

    private void OnLongPressElapsed()
    {
        _longPressTimer?.Stop();

        // 期间已经移动（拖动）或不再满足空白条件：当作普通操作。
        if (!_longPressOnEmpty || _panMoved || _dragging)
            return;

        _longPressOnEmpty = false;
        _longPressed = true;
        ClearPress();

        if (IsExpanded)
        {
            IsExpanded = false;
            return;
        }

        // 就地展开：环心落在长按点（收敛在控件内），再交给贴边推导决定半圆 / 四分圆。
        var half = Footprint / 2d;
        _positioned = true;
        _offsetX = Math.Clamp(_longPressPoint.X - half, -half, Math.Max(-half, Width - half));
        _offsetY = Math.Clamp(_longPressPoint.Y - half, -half, Math.Max(-half, Height - half));
        IsExpanded = true;
    }

    #endregion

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
            CancelLongPress();
            if (IsSpillOpen)
                SetSpillOpen(false);
        }

        if (_appDrag)
        {
            // 程序内 / 屏幕内拖拽：整控件在宿主里平移（父容器不能裁切），
            // 坐标换算到父级空间，避免控件一动、局部坐标反向补偿导致“只挪几像素”。
            ClearDockForDrag();
            MoveInHost(point);
            return;
        }

        ClearDockForDrag();
        var half = Footprint / 2d;
        _offsetX = Math.Clamp(_dragBaseX + dx, -half, Width - half);
        _offsetY = Math.Clamp(_dragBaseY + dy, -half, Height - half);
        ApplyOffset();
        _surface.Invalidate();
    }

    /// <summary>拖动过程中取消贴边裁切，整圈气泡完整可见；松手时再自动吸附贴边。</summary>
    private void ClearDockForDrag()
    {
        if (Dock != BubbleMenuDock.None || _suppressDock)
            return;

        _suppressDock = true;

        // 已经是整圈（未贴边、无裁剪）：Rebuild 会销毁并重建全部图标视图、再重排一次布局，
        // 结果与当前画面完全一致，只换来拖动开始那一下卡顿，所以直接跳过。
        if (_effectiveDock == BubbleMenuDock.None)
            return;

        Rebuild();
        _surface.Invalidate();
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        if (_pointerDown)
            return;

        ClearPress();
        var p = e.Touches.Length > 0 ? e.Touches[0] : new PointF((float)(_mainCenter.X + _offsetX), (float)(_mainCenter.Y + _offsetY));
        EndDrag(new Point(p.X, p.Y));
    }

    private void EndDrag(Point point)
    {
        CancelLongPress();

        var dragged = _panMoved;
        _dragging = false;
        _panMoved = false;

        // 长按已经接管本次按下：抬手不再算作点击（否则会立刻把刚弹出的菜单又收起来）。
        if (_longPressed)
        {
            _longPressed = false;
            _suppressDock = false;
            // 长按弹出后继续拖着走：照常按松手位置吸附。
            if (dragged)
                FinishDrag();
            return;
        }

        if (dragged)
        {
            // 松手：恢复贴边推导，靠近边/角就自动吸附。
            _suppressDock = false;

            // 程序内 / 屏幕内拖拽：整控件在宿主里平移，松手时靠近边/角则自动吸附贴边。
            if (_appDrag)
            {
                SnapInHost();
                return;
            }

            FinishDrag();
            return;
        }

        _suppressDock = false;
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

        // 没有常驻主气泡（手机 / 触屏）：展开状态下点空白即收起。
        if (target == HitTarget.None && IsExpanded && !ShowMainButton)
        {
            IsExpanded = false;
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

        // 吸附阈值取主气泡环半径：松手时气泡环只要挨着/越过边线就贴上去。
        var snap = Math.Max(BubbleMenuLimits.SnapDistance, RingRadius);
        var (centerX, centerY) = GetCenterInHost();
        var (x, y, _) = BubbleMenuLayout.SnapCenter(centerX, centerY, host.Width, host.Height, snap);

        _offsetX = x - Footprint / 2d;
        _offsetY = y - Footprint / 2d;
        ApplyOffset();

        Rebuild();
    }

    /// <summary>
    /// 整控件平移松手时的吸附：主气泡圆心靠近页面边/角时，
    /// 把圆心精确贴到该边/角（同时把圆心摆到控件自身的对应边，好让控件内的半圆/四分圆裁切生效）。
    /// </summary>
    private void SnapInHost()
    {
        var (hostW, hostH) = GetHostExtent();
        if (hostW <= 0 || hostH <= 0)
        {
            Rebuild();
            return;
        }

        var half = Footprint / 2d;
        var origin = OriginInHost();
        var centerX = origin.X + _offsetX + half;
        var centerY = origin.Y + _offsetY + half;

        var snap = Math.Max(BubbleMenuLimits.SnapDistance, RingRadius);
        var (targetX, targetY, dock) = BubbleMenuLayout.SnapCenter(centerX, centerY, hostW, hostH, snap);
        if (dock == BubbleMenuDock.None)
        {
            Rebuild();
            return;
        }

        // 圆心摆到控件自己的边/角，再整体平移使该边/角与页面边/角重合。
        var (boxX, boxY) = dock switch
        {
            BubbleMenuDock.Left => (0d, Height / 2d),
            BubbleMenuDock.Right => (Width, Height / 2d),
            BubbleMenuDock.Top => (Width / 2d, 0d),
            BubbleMenuDock.Bottom => (Width / 2d, Height),
            BubbleMenuDock.TopLeft => (0d, 0d),
            BubbleMenuDock.TopRight => (Width, 0d),
            BubbleMenuDock.BottomLeft => (0d, Height),
            BubbleMenuDock.BottomRight => (Width, Height),
            _ => (Width / 2d, Height / 2d)
        };

        _offsetX = boxX - half;
        _offsetY = boxY - half;
        ApplyOffset();

        var moved = OriginInHost();
        TranslationX += targetX - (moved.X + _offsetX + half);
        TranslationY += targetY - (moved.Y + _offsetY + half);

        Rebuild();
    }

    /// <summary>把整个控件在宿主（页面/窗口）里平移，用于 DragInApp / DragOnScreen。</summary>
    private void MoveInHost(Point point)
    {
        var dx = point.X + TranslationX - _pressParentX;
        var dy = point.Y + TranslationY - _pressParentY;

        var (hostW, hostH) = GetHostExtent();
        var origin = OriginInHost();
        var baseX = origin.X - TranslationX;
        var baseY = origin.Y - TranslationY;

        // 允许圆心一直拖到宿主边界（贴边后由控件自身裁切成半圆/四分圆）。
        var halfW = Width / 2d;
        var halfH = Height / 2d;
        var minX = -baseX - halfW;
        var maxX = Math.Max(minX, hostW - baseX - halfW);
        var minY = -baseY - halfH;
        var maxY = Math.Max(minY, hostH - baseY - halfH);

        TranslationX = Math.Clamp(_dragBaseTx + dx, minX, maxX);
        TranslationY = Math.Clamp(_dragBaseTy + dy, minY, maxY);
    }

    /// <summary>控件左上角在宿主坐标系里的位置（含各级父容器的布局位移与平移）。</summary>
    private Point OriginInHost()
    {
        double x = 0;
        double y = 0;
        Element? element = this;
        while (element is not null)
        {
            if (element is VisualElement visual)
            {
                x += visual.X + visual.TranslationX;
                y += visual.Y + visual.TranslationY;
            }

            element = element.Parent;
        }

        return new Point(x, y);
    }

    /// <summary>可拖拽范围：优先用所在页面尺寸，取不到再退回窗口尺寸。</summary>
    private (double W, double H) GetHostExtent()
    {
        Element? element = this;
        while (element is not null)
        {
            if (element is Page page && page.Width > 0 && page.Height > 0)
                return (page.Width, page.Height);

            element = element.Parent;
        }

        var window = Application.Current?.Windows.FirstOrDefault();
        if (window is not null && window.Width > 0 && window.Height > 0)
            return (window.Width, window.Height);

        return (Width, Height);
    }

    private HitTarget HitTest(double x, double y, ref int index)
    {
        var point = new BubblePoint(x, y);
        if (ShowMainButton && point.DistanceTo(_mainCenter) <= MainDiameter / 2d)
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
        var step = ItemDiameter + 8d;
        var iconSize = ItemDiameter * 0.44d;

        // 溢出气泡就地画在本控件内（MAUI 没有窗口级 Popup，浮层宿主在 Gallery 这类
        // 嵌套页面里不可靠）。排布方式：贴着「更多」气泡，在它同一角度的外侧续一圈，
        // 先往角度正负两侧交替铺，铺满一圈再往外加一圈。这样既紧邻「更多」，
        // 又只在主圆环之外，不会压住主气泡或主圆环；贴边/贴角时只在露出的一段
        // 角度里铺，放不下就往下一圈去，气泡永远落在可见区域内。
        var center = new BubblePoint(_offsetX + _mainCenter.X, _offsetY + _mainCenter.Y);
        var moreAt = new BubblePoint(_offsetX + _moreSpot.X, _offsetY + _moreSpot.Y);
        var moreAngle = Math.Atan2(moreAt.Y - center.Y, moreAt.X - center.X) * 180d / Math.PI;
        var (arcStart, arcSweep) = VisibleArc(_effectiveDock);

        var margin = radius + 2d;
        var limitX = Math.Max(margin, Width - margin);
        var limitY = Math.Max(margin, Height - margin);

        var centers = new List<BubblePoint>(_overflow.Count);
        var rings = Math.Max(1, (int)Math.Ceiling(Math.Min(Width, Height) / (2d * step)));

        for (var band = 1; band <= rings && centers.Count < _overflow.Count; band++)
        {
            var bandRadius = RingRadius + step * band;
            var delta = step / bandRadius * 180d / Math.PI;
            var reach = (int)Math.Ceiling(arcSweep / delta) + 1;
            var placedOnBand = 0;

            for (var j = 0; j <= reach && centers.Count < _overflow.Count; j++)
            {
                var angles = j == 0 ? new[] { 0d } : new[] { (double)j, -(double)j };
                foreach (var offset in angles)
                {
                    if (centers.Count >= _overflow.Count)
                        break;

                    var angle = moreAngle + offset * delta;
                    if (!InArc(angle, arcStart, arcSweep))
                        continue;

                    var rad = angle * Math.PI / 180d;
                    var point = new BubblePoint(
                        center.X + Math.Cos(rad) * bandRadius,
                        center.Y + Math.Sin(rad) * bandRadius);

                    if (point.X < margin || point.X > limitX ||
                        point.Y < margin || point.Y > limitY)
                        continue;

                    centers.Add(point);
                    placedOnBand++;
                }
            }

            if (placedOnBand == 0 && band > 1)
                break;
        }

        // 极端情况（控件太窄、半径上限被压死）退化为沿「更多」外侧紧贴铺开。
        var dir = BubbleMenuLayout.SpillVector(_spillDirection);
        while (centers.Count < _overflow.Count)
        {
            var index = centers.Count + 1;
            centers.Add(new BubblePoint(
                Math.Clamp(moreAt.X + dir.X * step * index, margin, limitX),
                Math.Clamp(moreAt.Y + dir.Y * step * index, margin, limitY)));
        }

        for (var i = 0; i < _overflow.Count; i++)
        {
            var item = _overflow[i];
            var cx = centers[i].X;
            var cy = centers[i].Y;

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

    /// <summary>贴边后仍然露在控件里的角度范围（屏幕坐标系，Y 向下，0° 指向右）。</summary>
    private static (double Start, double Sweep) VisibleArc(BubbleMenuDock dock) => dock switch
    {
        BubbleMenuDock.Left => (-90d, 180d),
        BubbleMenuDock.Right => (90d, 180d),
        BubbleMenuDock.Top => (0d, 180d),
        BubbleMenuDock.Bottom => (180d, 180d),
        BubbleMenuDock.TopLeft => (0d, 90d),
        BubbleMenuDock.TopRight => (90d, 90d),
        BubbleMenuDock.BottomRight => (180d, 90d),
        BubbleMenuDock.BottomLeft => (270d, 90d),
        _ => (0d, 360d)
    };

    private static bool InArc(double angle, double start, double sweep)
    {
        if (sweep >= 359.9)
            return true;

        var delta = (angle - start) % 360d;
        if (delta < 0)
            delta += 360d;
        return delta <= sweep;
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
                var hovered = _hoverTarget == HitTarget.Item && _hoverIndex == i;
                var pressed = _pressTarget == HitTarget.Item && _pressIndex == i;
                var active = hovered || pressed || slot.IsMore;
                canvas.FillColor = pressed ? accent : active ? accentLight : card;
                canvas.StrokeColor = active ? accent : stroke;
                canvas.StrokeSize = hovered || pressed ? 1.5f : 1f;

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

        if (ShowMainButton)
        {
            var mainRadius = MainDiameter / 2d;
            var mainHover = _hoverTarget == HitTarget.Main;
            var mainPress = _pressTarget == HitTarget.Main;
            canvas.FillColor = mainPress
                ? accent.AddLuminosity(-0.08f)
                : mainHover ? accent.AddLuminosity(0.06f) : accent;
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
        }

        canvas.RestoreState();

        // 溢出气泡：画在控件坐标系里，压在圆环之上。
        if (IsSpillOpen && _spillCenters.Count > 0)
        {
            var r = ItemDiameter / 2d;
            for (var i = 0; i < _spillCenters.Count; i++)
            {
                var c = _spillCenters[i];
                var hovered = _hoverTarget == HitTarget.Spill && _hoverIndex == i;
                var pressed = _pressTarget == HitTarget.Spill && _pressIndex == i;
                canvas.FillColor = pressed ? accent : hovered ? accentLight : card;
                canvas.StrokeColor = hovered || pressed ? accent : stroke;
                canvas.StrokeSize = hovered || pressed ? 1.5f : 1f;
                canvas.FillEllipse((float)(c.X - r), (float)(c.Y - r), (float)ItemDiameter, (float)ItemDiameter);
                canvas.DrawEllipse((float)(c.X - r), (float)(c.Y - r), (float)ItemDiameter, (float)ItemDiameter);
            }
        }
    }

    /// <summary>把主气泡贴到宿主（控件自身所占区域）的指定边 / 角；<see cref="BubbleMenuDock.None"/> 为居中。</summary>
    public void DockTo(BubbleMenuDock dock)
    {
        var w = Width > 0 ? Width : Footprint;
        var h = Height > 0 ? Height : Footprint;
        var (x, y) = dock switch
        {
            BubbleMenuDock.Left => (0d, h / 2d),
            BubbleMenuDock.Right => (w, h / 2d),
            BubbleMenuDock.Top => (w / 2d, 0d),
            BubbleMenuDock.Bottom => (w / 2d, h),
            BubbleMenuDock.TopLeft => (0d, 0d),
            BubbleMenuDock.TopRight => (w, 0d),
            BubbleMenuDock.BottomLeft => (0d, h),
            BubbleMenuDock.BottomRight => (w, h),
            _ => (w / 2d, h / 2d)
        };

        PlaceAt(x, y);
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
        Item,
        Spill
    }

    private sealed record Slot(BubbleMenuItem? Item, bool IsMore, double Angle, double Start, double Sweep, BubblePoint Spot);

    #endregion
}


