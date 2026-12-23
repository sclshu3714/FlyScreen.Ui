using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using FlyScreen.Ui.BubbleMenu;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 气泡菜单：一个圆形主气泡，外圈最多 <see cref="BubbleMenuLimits.MaxItems"/> 个二级气泡。
/// <para>两种外观：<see cref="BubbleMenuStyle.RingSegment"/>（外圈切成扇形块）、
/// <see cref="BubbleMenuStyle.Detached"/>（独立圆形气泡散列）。</para>
/// <para>贴边：四边只开 180°、四角只开 90°；完全贴边时按方位裁切为半圆 / 四分圆。</para>
/// <para>溢出：单层放不下时预留一个槽位给「更多」，点击后沿边向上/下（或四角横/纵）展开溢出气泡。</para>
/// </summary>
public class BubbleMenu : Canvas
{
    private static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(150);
    private const double DragThreshold = 4d;
    private const double ItemGap = 6d;
    private const double IconGapRatio = 0.44d;

    public static readonly DependencyProperty MenuStyleProperty = DependencyProperty.Register(
        nameof(MenuStyle), typeof(BubbleMenuStyle), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(BubbleMenuStyle.RingSegment, OnVisualChanged));

    public static readonly DependencyProperty PositionModeProperty = DependencyProperty.Register(
        nameof(PositionMode), typeof(BubbleMenuPositionMode), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(BubbleMenuPositionMode.DragInControl, OnPositionModeChanged));

    public static readonly DependencyProperty DockProperty = DependencyProperty.Register(
        nameof(Dock), typeof(BubbleMenuDock), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(BubbleMenuDock.None, OnVisualChanged));

    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnExpandedChanged));

    public static readonly DependencyProperty IsSpillOpenProperty = DependencyProperty.Register(
        nameof(IsSpillOpen), typeof(bool), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(false, OnSpillOpenChanged));

    public static readonly DependencyProperty MainIconProperty = DependencyProperty.Register(
        nameof(MainIcon), typeof(Symbol), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(Symbol.Add, OnVisualChanged));

    public static readonly DependencyProperty MainToolTipProperty = DependencyProperty.Register(
        nameof(MainToolTip), typeof(string), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty MainDiameterProperty = DependencyProperty.Register(
        nameof(MainDiameter), typeof(double), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(58d, OnVisualChanged));

    public static readonly DependencyProperty ItemDiameterProperty = DependencyProperty.Register(
        nameof(ItemDiameter), typeof(double), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(42d, OnVisualChanged));

    public static readonly DependencyProperty RingRadiusProperty = DependencyProperty.Register(
        nameof(RingRadius), typeof(double), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(104d, OnVisualChanged));

    public static readonly DependencyProperty SegmentGapDegreesProperty = DependencyProperty.Register(
        nameof(SegmentGapDegrees), typeof(double), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(3d, OnVisualChanged));

    /// <summary>是否显示中间主气泡；关闭后只剩圆环 / 扇区（触屏场景配合长按使用）。</summary>
    public static readonly DependencyProperty ShowMainButtonProperty = DependencyProperty.Register(
        nameof(ShowMainButton), typeof(bool), typeof(BubbleMenu),
        new FrameworkPropertyMetadata(true, OnVisualChanged));

    private readonly ObservableCollection<BubbleMenuItem> _items = new();
    private readonly Button _mainButton;
    private readonly SymbolIcon _mainIcon;
    private readonly List<BubbleMenuItemView> _itemViews = new();
    private readonly List<BubbleMenuItem> _overflow = new();
    private readonly BubbleMenuScreenHost _screenHost = new();
    private readonly List<BubbleMenuItemView> _spillViews = new();

    private Popup? _spillPopup;
    private BubbleMenuItemView? _moreView;
    private Point _moreCenter;
    private BubbleMenuDock _effectiveDock;
    private BubbleMenuSpillDirection _spillDirection = BubbleMenuSpillDirection.Down;

    private bool _dragging;
    private bool _suppressClick;
    private Point _pressPoint;
    private Point _dragOrigin;
    private Point _screenCursorStart;
    private Point _screenWindowStart;
    private double _screenDpi = 1d;

    public BubbleMenu()
    {
        ClipToBounds = false;
        Background = null;

        _mainIcon = new SymbolIcon
        {
            Symbol = MainIcon,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        _mainButton = new Button
        {
            Content = _mainIcon,
            Focusable = false,
            Cursor = Cursors.Hand,
            BorderThickness = new Thickness(0)
        };
        _mainButton.Click += OnMainClick;
        _mainButton.PreviewMouseLeftButtonDown += OnMainPreviewDown;
        _mainButton.PreviewMouseMove += OnMainPreviewMove;
        _mainButton.PreviewMouseLeftButtonUp += OnMainPreviewUp;

        Children.Add(_mainButton);

        _items.CollectionChanged += OnItemsChanged;
        Loaded += (_, _) => Rebuild();
    }

    /// <summary>宿主尺寸变化时重算贴边（自动模式），保证窗口缩放后方位正确。</summary>
    protected override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);

        if (oldParent is FrameworkElement oldHost)
            oldHost.SizeChanged -= OnHostSizeChanged;

        if (Parent is FrameworkElement newHost)
        {
            newHost.SizeChanged += OnHostSizeChanged;
            if (!_dragging)
                Rebuild();
        }
    }

    private void OnHostSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_dragging && Dock == BubbleMenuDock.None)
            Rebuild();
    }

    /// <summary>二级气泡集合（最多 <see cref="BubbleMenuLimits.MaxItems"/> 个参与布局）。</summary>
    public ObservableCollection<BubbleMenuItem> Items => _items;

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

    public string? MainToolTip
    {
        get => (string?)GetValue(MainToolTipProperty);
        set => SetValue(MainToolTipProperty, value);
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

    /// <summary>是否显示中间主气泡。</summary>
    public bool ShowMainButton
    {
        get => (bool)GetValue(ShowMainButtonProperty);
        set => SetValue(ShowMainButtonProperty, value);
    }

    /// <summary>控件自身占位边长（以主气泡为圆心、容纳整圈气泡）。</summary>
    public double Footprint => (RingRadius + ItemDiameter / 2d + 10d) * 2d;

    /// <summary>当前生效的贴边方位。</summary>
    public BubbleMenuDock EffectiveDock => _effectiveDock;

    /// <summary>重新排布（外部改了条目属性后可手动调用）。</summary>
    public void Rebuild()
    {
        var footprint = Footprint;
        Width = footprint;
        Height = footprint;

        RemoveItemViews();
        SetSpillOpen(false);

        ApplyMainButton(footprint);

        var host = GetHostSize();
        var offset = GetOffset();
        var centerHost = new Point(offset.X + footprint / 2d, offset.Y + footprint / 2d);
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

        _spillDirection = BubbleMenuLayout.ChooseSpill(dock, centerHost.X, centerHost.Y, host.Width, host.Height);
        var moreAtTail = BubbleMenuLayout.SpillAtTail(_spillDirection);
        var moreIndex = showMore ? (moreAtTail ? totalSlots - 1 : 0) : -1;

        var center = new Point(footprint / 2d, footprint / 2d);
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

    #region 布局

    private void ApplyMainButton(double footprint)
    {
        var center = footprint / 2d;

        if (TryFindResource("BubbleMenuMainButtonStyle") is Style mainStyle)
            _mainButton.Style = mainStyle;

        _mainButton.Width = MainDiameter;
        _mainButton.Height = MainDiameter;
        _mainButton.Visibility = ShowMainButton ? Visibility.Visible : Visibility.Collapsed;
        _mainButton.Background = TryBrush("AccentBrush", Color.FromRgb(0x25, 0x63, 0xEB));
        _mainButton.BorderBrush = TryBrush("TextOnAccentBrush", Colors.White);
        ToolTipService.SetToolTip(_mainButton, MainToolTip);

        _mainIcon.Symbol = MainIcon;
        _mainIcon.FontSize = MainDiameter * 0.46d;
        _mainIcon.Foreground = TryBrush("TextOnAccentBrush", Colors.White);
        _mainIcon.RenderTransform = new RotateTransform(IsExpanded ? 45d : 0d);

        SetZIndex(_mainButton, 1000);
        SetLeft(_mainButton, center - MainDiameter / 2d);
        SetTop(_mainButton, center - MainDiameter / 2d);
    }

    private void AddItemView(BubbleMenuItem item, double angle, double slotWidth, Point center, int index, int count)
    {
        var (geometry, iconTopLeft) = BuildItemGeometry(angle, slotWidth, center, index, count);
        var view = CreateItemView(geometry, iconTopLeft, item.Icon);
        view.IsEnabled = item.IsEnabled;
        view.ToolTip = item.ToolTip;
        view.Tag = item;
        if (item.IconBrush is { } brush)
            view.Foreground = brush;
        view.Click += OnItemClick;

        AddView(view);
        _itemViews.Add(view);
    }

    private void AddMoreView(double angle, double slotWidth, Point center, int index, int count)
    {
        var (geometry, iconTopLeft) = BuildItemGeometry(angle, slotWidth, center, index, count);
        var view = CreateItemView(geometry, iconTopLeft, Symbol.More);
        view.IsMore = true;
        view.ToolTip = BubbleMenuLimits.MaxItems > 0 ? "更多" : null;
        view.Click += OnMoreClick;

        AddView(view);
        _itemViews.Add(view);
        _moreView = view;

        var spot = BubblePoint.Polar(new BubblePoint(center.X, center.Y), angle, RingRadius);
        _moreCenter = new Point(spot.X, spot.Y);
    }

    private (Geometry Geometry, Point IconTopLeft) BuildItemGeometry(
        double angle, double slotWidth, Point center, int index, int count)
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
            return (BuildPolygon(contour), new Point(mid.X - iconSize / 2d, mid.Y - iconSize / 2d));
        }

        var spot = BubblePoint.Polar(ringCenter, angle, RingRadius);
        var radius = ItemDiameter / 2d;
        var circle = new EllipseGeometry(new Point(spot.X, spot.Y), radius, radius);
        circle.Freeze();
        return (circle, new Point(spot.X - iconSize / 2d, spot.Y - iconSize / 2d));
    }

    private BubbleMenuItemView CreateItemView(Geometry geometry, Point iconTopLeft, Symbol iconValue)
    {
        var view = new BubbleMenuItemView
        {
            Width = Footprint,
            Height = Footprint,
            ShapeGeometry = geometry,
            IconX = iconTopLeft.X,
            IconY = iconTopLeft.Y,
            IconSize = ItemDiameter * IconGapRatio,
            Symbol = iconValue,
            Cursor = Cursors.Hand,
            Opacity = 0d
        };

        if (TryFindResource("BubbleMenuItemButtonStyle") is Style itemStyle)
            view.Style = itemStyle;

        return view;
    }

    private void AddView(BubbleMenuItemView view)
    {
        SetZIndex(view, 10);
        Children.Add(view);
        view.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0d, 1d, FadeDuration) { EasingFunction = new QuadraticEase() });
    }

    private void RemoveItemViews()
    {
        foreach (var view in _itemViews)
        {
            view.Click -= OnItemClick;
            view.Click -= OnMoreClick;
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
            BubbleMenuDock.Left => new RectangleGeometry(new Rect(half, 0, half, f)),
            BubbleMenuDock.Right => new RectangleGeometry(new Rect(0, 0, half, f)),
            BubbleMenuDock.Top => new RectangleGeometry(new Rect(0, half, f, half)),
            BubbleMenuDock.Bottom => new RectangleGeometry(new Rect(0, 0, f, half)),
            BubbleMenuDock.TopLeft => new RectangleGeometry(new Rect(half, half, half, half)),
            BubbleMenuDock.TopRight => new RectangleGeometry(new Rect(0, half, half, half)),
            BubbleMenuDock.BottomLeft => new RectangleGeometry(new Rect(half, 0, half, half)),
            _ => new RectangleGeometry(new Rect(0, 0, half, half))
        };
    }

    private static Geometry BuildPolygon(BubblePoint[] points)
    {
        if (points.Length < 3)
            return Geometry.Empty;

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(points[0].X, points[0].Y), true, true);
            var rest = new List<Point>(points.Length - 1);
            for (var i = 1; i < points.Length; i++)
                rest.Add(new Point(points[i].X, points[i].Y));
            context.PolyLineTo(rest, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    #endregion

    #region 溢出「更多」

    private void OnMoreClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        IsSpillOpen = !IsSpillOpen;
    }

    private void OpenSpill()
    {
        if (_moreView is null || _overflow.Count == 0)
            return;

        var radius = ItemDiameter / 2d;
        var step = ItemDiameter + 10d;
        var vector = BubbleMenuLayout.SpillVector(_spillDirection);
        var lane = new Vector(-vector.Y, vector.X);
        var perLane = BubbleMenuLimits.SpillPerLane;

        var centers = new List<Point>(_overflow.Count);
        for (var i = 0; i < _overflow.Count; i++)
        {
            var laneIndex = i / perLane;
            var slot = i % perLane;
            var x = vector.X * step * (slot + 1) + lane.X * step * laneIndex;
            var y = vector.Y * step * (slot + 1) + lane.Y * step * laneIndex;
            centers.Add(new Point(x, y));
        }

        var minX = centers.Min(p => p.X) - radius;
        var minY = centers.Min(p => p.Y) - radius;
        var maxX = centers.Max(p => p.X) + radius;
        var maxY = centers.Max(p => p.Y) + radius;

        var canvas = new Canvas
        {
            Width = maxX - minX,
            Height = maxY - minY,
            Background = Brushes.Transparent
        };

        foreach (var (item, i) in _overflow.Select((v, i) => (v, i)))
        {
            var circle = new EllipseGeometry(new Point(radius, radius), radius, radius);
            circle.Freeze();

            var view = CreateItemView(circle, new Point(radius - ItemDiameter * IconGapRatio / 2d,
                radius - ItemDiameter * IconGapRatio / 2d), item.Icon);
            view.Width = ItemDiameter;
            view.Height = ItemDiameter;
            view.IsEnabled = item.IsEnabled;
            view.ToolTip = item.ToolTip;
            view.Tag = item;
            if (item.IconBrush is { } brush)
                view.Foreground = brush;
            view.Click += OnItemClick;
            view.Opacity = 1d;

            SetLeft(view, centers[i].X - radius - minX);
            SetTop(view, centers[i].Y - radius - minY);
            canvas.Children.Add(view);
            _spillViews.Add(view);
        }

        _spillPopup = new Popup
        {
            PlacementTarget = _moreView,
            Placement = PlacementMode.Relative,
            HorizontalOffset = radius + minX,
            VerticalOffset = radius + minY,
            StaysOpen = false,
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade,
            Child = canvas
        };
        _spillPopup.Closed += (_, _) =>
        {
            if (IsSpillOpen)
                SetCurrentValue(IsSpillOpenProperty, false);
        };
        _spillPopup.IsOpen = true;
    }

    private void CloseSpill()
    {
        if (_spillPopup is null)
            return;

        var popup = _spillPopup;
        _spillPopup = null;
        popup.IsOpen = false;
        foreach (var view in _spillViews)
            view.Click -= OnItemClick;
        _spillViews.Clear();
        popup.Child = null;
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

    private void OnItemClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is BubbleMenuItemView { Tag: BubbleMenuItem item })
            ItemInvoked?.Invoke(this, item);
    }

    private void OnMainClick(object sender, RoutedEventArgs e)
    {
        if (_suppressClick)
        {
            _suppressClick = false;
            return;
        }

        IsExpanded = !IsExpanded;
    }

    private void OnMainPreviewDown(object sender, MouseButtonEventArgs e)
    {
        if (PositionMode == BubbleMenuPositionMode.Fixed || e.ChangedButton != MouseButton.Left)
            return;

        _dragging = false;
        _suppressClick = false;
        _pressPoint = e.GetPosition(GetHostElement() ?? this);
        _dragOrigin = GetOffset();
        _mainButton.CaptureMouse();
        e.Handled = true;
    }

    private void OnMainPreviewMove(object sender, MouseEventArgs e)
    {
        if (PositionMode == BubbleMenuPositionMode.Fixed || !_mainButton.IsMouseCaptured)
            return;

        if (!_dragging)
        {
            var current = e.GetPosition(GetHostElement() ?? this);
            if ((current - _pressPoint).Length < DragThreshold)
                return;

            BeginDrag();
            _dragging = true;
        }

        UpdateDrag(e);
    }

    private void OnMainPreviewUp(object sender, MouseButtonEventArgs e)
    {
        if (!_mainButton.IsMouseCaptured)
            return;

        _mainButton.ReleaseMouseCapture();
        e.Handled = true;

        if (!_dragging)
        {
            IsExpanded = !IsExpanded;
            return;
        }

        _dragging = false;
        FinishDrag();
    }

    private void BeginDrag()
    {
        _suppressClick = true;
        SetSpillOpen(false);

        if (PositionMode != BubbleMenuPositionMode.DragOnScreen)
            return;

        var screenTopLeft = PointToScreen(new Point(0, 0));
        _screenHost.Resize(Footprint);
        _screenHost.Show(this, screenTopLeft);
        // 重新挂到浮窗后可视树断开过一次，鼠标捕获会失效，需要在新窗口里重新捕获
        _mainButton.CaptureMouse();
        _screenWindowStart = _screenHost.Position;
        _screenCursorStart = GetCursorPoint();
        _screenDpi = VisualTreeHelper.GetDpi(_mainButton).DpiScaleX;
    }

    private void UpdateDrag(MouseEventArgs e)
    {
        if (PositionMode == BubbleMenuPositionMode.DragOnScreen && _screenHost.IsOpen)
        {
            var cursor = GetCursorPoint();
            var dx = (cursor.X - _screenCursorStart.X) / _screenDpi;
            var dy = (cursor.Y - _screenCursorStart.Y) / _screenDpi;
            _screenHost.MoveTo(new Point(_screenWindowStart.X + dx, _screenWindowStart.Y + dy));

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
        var target = new Point(
            _dragOrigin.X + (point.X - _pressPoint.X),
            _dragOrigin.Y + (point.Y - _pressPoint.Y));

        DragTo(target);
    }

    private void DragTo(Point target)
    {
        var host = GetHostSize();
        if (host.Width <= 0 || host.Height <= 0)
            return;

        var footprint = Footprint;
        var centerX = Math.Clamp(target.X + footprint / 2d, 0d, host.Width);
        var centerY = Math.Clamp(target.Y + footprint / 2d, 0d, host.Height);
        ApplyOffset(new Point(centerX - footprint / 2d, centerY - footprint / 2d));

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

            _screenHost.MoveTo(new Point(
                workArea.Left + sx - footprint / 2d,
                workArea.Top + sy - footprint / 2d));

            _effectiveDock = Dock != BubbleMenuDock.None ? Dock : dock;
            Rebuild();
            DockChanged?.Invoke(this, _effectiveDock);
            return;
        }

        var host = GetHostSize();
        if (host.Width <= 0 || host.Height <= 0)
            return;

        var offset = GetOffset();
        var (cx, cy, snapDock) = BubbleMenuLayout.SnapCenter(
            offset.X + footprint / 2d, offset.Y + footprint / 2d, host.Width, host.Height);

        ApplyOffset(new Point(cx - footprint / 2d, cy - footprint / 2d));
        _effectiveDock = Dock != BubbleMenuDock.None ? Dock : snapDock;
        Rebuild();
        DockChanged?.Invoke(this, _effectiveDock);
    }

    private Point GetScreenCenterRelative(Rect workArea)
    {
        var position = _screenHost.Position;
        return new Point(
            position.X + Footprint / 2d - workArea.Left,
            position.Y + Footprint / 2d - workArea.Top);
    }

    #endregion

    #region 宿主

    private FrameworkElement? GetHostElement()
    {
        if (_screenHost.IsOpen)
            return null;

        return Parent as FrameworkElement ?? Window.GetWindow(this)?.Content as FrameworkElement;
    }

    private Size GetHostSize()
    {
        if (_screenHost.IsOpen)
        {
            var area = _screenHost.WorkArea;
            return new Size(area.Width, area.Height);
        }

        var host = GetHostElement();
        if (host is null || host.ActualWidth <= 0 || host.ActualHeight <= 0)
            return Size.Empty;

        return new Size(host.ActualWidth, host.ActualHeight);
    }

    private Point GetOffset()
    {
        if (_screenHost.IsOpen)
            return new Point(0, 0);

        if (Parent is Canvas)
        {
            var left = GetLeft(this);
            var top = GetTop(this);
            return new Point(double.IsNaN(left) ? 0 : left, double.IsNaN(top) ? 0 : top);
        }

        return RenderTransform is TranslateTransform translate
            ? new Point(translate.X, translate.Y)
            : new Point(0, 0);
    }

    private void ApplyOffset(Point offset)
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
            RenderTransformOrigin = new Point(0, 0);
            RenderTransform = new TranslateTransform(offset.X, offset.Y);
        }
    }

    private void OnPositionModeChanged()
    {
        if (PositionMode != BubbleMenuPositionMode.DragOnScreen)
            _screenHost.Close();

        SetSpillOpen(false);
        Rebuild();
    }

    #endregion

    #region 属性回调

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((BubbleMenu)d).Rebuild();

    private static void OnExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menu = (BubbleMenu)d;
        menu.Rebuild();
        menu.ExpandedChanged?.Invoke(menu, EventArgs.Empty);
    }

    private static void OnSpillOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menu = (BubbleMenu)d;
        if (!(bool)e.NewValue)
            menu.CloseSpill();
        else
            menu.OpenSpill();
    }

    private static void OnPositionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((BubbleMenu)d).OnPositionModeChanged();

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    #endregion

    private Brush TryBrush(string key, Color fallback) =>
        TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);

    private static Point GetCursorPoint() =>
        GetCursorPos(out var point) ? new Point(point.X, point.Y) : new Point(0, 0);
}
