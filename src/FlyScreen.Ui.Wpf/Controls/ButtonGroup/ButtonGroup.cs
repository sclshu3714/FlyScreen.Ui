using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using FlyScreen.Ui.Appearance;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 按钮组（对标 HandyControl ButtonGroup）。
/// Layout/Orientation 切换时重建 ItemsPanel；组内按钮宽度（纵向必齐，Uniform/Stack 均齐宽）。
/// <c>ButtonGroup.BeginGroup</c> 等同前置分隔（不修改 Items）。
/// </summary>
public class ButtonGroup : ItemsControl
{
    private bool _refreshQueued;
    private string? _panelKey;
    private readonly List<Rect> _beginGroupLines = new();

    static ButtonGroup()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ButtonGroup),
            new FrameworkPropertyMetadata(typeof(ButtonGroup)));
    }

    public ButtonGroup()
    {
        Focusable = false;
        Loaded += (_, _) => QueueRefresh();
        ItemContainerGenerator.StatusChanged += (_, _) =>
        {
            if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
                QueueRefresh();
        };
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure, OnChromeChanged));

    public static readonly DependencyProperty LayoutProperty =
        DependencyProperty.Register(nameof(Layout), typeof(ButtonGroupLayout), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(ButtonGroupLayout.Stack, FrameworkPropertyMetadataOptions.AffectsMeasure, OnChromeChanged));

    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnChromeChanged));

    public static readonly DependencyProperty ItemCornerRadiusProperty =
        DependencyProperty.Register(nameof(ItemCornerRadius), typeof(double), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(ButtonGroupChrome.DefaultItemCornerRadius, OnChromeChanged));

    public static readonly DependencyProperty DefaultSeparatorSpacingBeforeProperty =
        DependencyProperty.Register(nameof(DefaultSeparatorSpacingBefore), typeof(double), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(ButtonGroupChrome.DefaultSeparatorSpacing, OnChromeChanged));

    public static readonly DependencyProperty DefaultSeparatorSpacingAfterProperty =
        DependencyProperty.Register(nameof(DefaultSeparatorSpacingAfter), typeof(double), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(ButtonGroupChrome.DefaultSeparatorSpacing, OnChromeChanged));

    public static readonly DependencyProperty SeparatorLineThicknessProperty =
        DependencyProperty.Register(nameof(SeparatorLineThickness), typeof(double), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(1d, OnChromeChanged));

    public static readonly DependencyProperty BeginGroupProperty =
        DependencyProperty.RegisterAttached(
            "BeginGroup", typeof(bool), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(false, OnBeginGroupChanged));

    public static void SetBeginGroup(DependencyObject element, bool value) =>
        element.SetValue(BeginGroupProperty, value);

    public static bool GetBeginGroup(DependencyObject element) =>
        (bool)element.GetValue(BeginGroupProperty);

    public static readonly DependencyProperty ItemCornerRadiusValueProperty =
        DependencyProperty.RegisterAttached(
            "ItemCornerRadiusValue", typeof(CornerRadius), typeof(ButtonGroup),
            new FrameworkPropertyMetadata(new CornerRadius(0)));

    public static void SetItemCornerRadiusValue(DependencyObject element, CornerRadius value) =>
        element.SetValue(ItemCornerRadiusValueProperty, value);

    public static CornerRadius GetItemCornerRadiusValue(DependencyObject element) =>
        (CornerRadius)element.GetValue(ItemCornerRadiusValueProperty);

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public ButtonGroupLayout Layout
    {
        get => (ButtonGroupLayout)GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double ItemCornerRadius
    {
        get => (double)GetValue(ItemCornerRadiusProperty);
        set => SetValue(ItemCornerRadiusProperty, value);
    }

    public double DefaultSeparatorSpacingBefore
    {
        get => (double)GetValue(DefaultSeparatorSpacingBeforeProperty);
        set => SetValue(DefaultSeparatorSpacingBeforeProperty, value);
    }

    public double DefaultSeparatorSpacingAfter
    {
        get => (double)GetValue(DefaultSeparatorSpacingAfterProperty);
        set => SetValue(DefaultSeparatorSpacingAfterProperty, value);
    }

    public double SeparatorLineThickness
    {
        get => (double)GetValue(SeparatorLineThicknessProperty);
        set => SetValue(SeparatorLineThicknessProperty, value);
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
        => item is ButtonBase or ButtonGroupSeparator;

    protected override DependencyObject GetContainerForItemOverride()
        => new Button { Appearance = ControlAppearance.Secondary };

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ButtonBase button && item is not ButtonBase && button.Content is null)
            button.Content = item;
        QueueRefresh();
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);
        QueueRefresh();
    }

    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (HasExplicitOrBeginGroupBreak() && Layout == ButtonGroupLayout.Uniform)
            SetCurrentValue(LayoutProperty, ButtonGroupLayout.Stack);
        _panelKey = null;
        QueueRefresh();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (_beginGroupLines.Count == 0)
            return;
        var brush = TryFindResource("ControlStrokeBrush") as Brush
                    ?? new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
        foreach (var rect in _beginGroupLines)
            dc.DrawRectangle(brush, null, rect);
    }

    private void QueueRefresh()
    {
        if (_refreshQueued)
            return;
        _refreshQueued = true;
        Dispatcher.BeginInvoke(() =>
        {
            _refreshQueued = false;
            if (ItemContainerGenerator.Status == GeneratorStatus.GeneratingContainers)
            {
                QueueRefresh();
                return;
            }

            RefreshItemChrome();
        }, System.Windows.Threading.DispatcherPriority.ContextIdle);
    }

    private bool HasExplicitOrBeginGroupBreak()
    {
        var buttonIndex = 0;
        for (var i = 0; i < Items.Count; i++)
        {
            if (Items[i] is ButtonGroupSeparator)
                return true;
            if (Items[i] is ButtonBase btn)
            {
                if (buttonIndex > 0 && GetBeginGroup(btn))
                    return true;
                buttonIndex++;
            }
        }

        return false;
    }

    private ButtonGroupLayout EffectiveLayout =>
        HasExplicitOrBeginGroupBreak() ? ButtonGroupLayout.Stack : Layout;

    private void EnsureItemsPanel()
    {
        var layout = EffectiveLayout;
        var horizontal = Orientation == Orientation.Horizontal;
        var key = $"{layout}:{Orientation}";
        if (key == _panelKey)
            return;

        _panelKey = key;
        // 每次新建模板实例，避免多组共用同一 ItemsPanelTemplate
        ItemsPanel = CreateItemsPanel(layout, horizontal);
    }

    private void RefreshItemChrome()
    {
        EnsureItemsPanel();

        var slots = CollectSlots();
        var horizontal = Orientation == Orientation.Horizontal;
        var layout = EffectiveLayout;
        var spacing = Math.Max(0, Spacing);
        var radius = Math.Max(0, ItemCornerRadius);
        var lineOrientation = horizontal ? Orientation.Vertical : Orientation.Horizontal;
        var allowCollapse = layout == ButtonGroupLayout.Stack;
        _beginGroupLines.Clear();

        var buttons = new List<ButtonBase>();

        foreach (var slot in slots)
        {
            if (slot.Kind == SlotKind.ExplicitSeparator && slot.Element is ButtonGroupSeparator sep)
            {
                sep.Orientation = lineOrientation;
                sep.HorizontalAlignment = horizontal ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
                sep.VerticalAlignment = horizontal ? VerticalAlignment.Stretch : VerticalAlignment.Center;
            }
        }

        var segmentStart = 0;
        while (segmentStart < slots.Count)
        {
            while (segmentStart < slots.Count && slots[segmentStart].Kind != SlotKind.Button)
                segmentStart++;
            if (segmentStart >= slots.Count)
                break;

            var segmentEnd = segmentStart;
            while (segmentEnd < slots.Count && slots[segmentEnd].Kind == SlotKind.Button)
                segmentEnd++;

            var segmentCount = segmentEnd - segmentStart;
            var brokenBefore = segmentStart > 0 && IsBreak(slots[segmentStart - 1].Kind);
            var brokenAfter = segmentEnd < slots.Count && IsBreak(slots[segmentEnd].Kind);

            for (var i = 0; i < segmentCount; i++)
            {
                var slot = slots[segmentStart + i];
                if (slot.Element is not ButtonBase button)
                    continue;

                buttons.Add(button);

                var forceFull = (i == 0 && brokenBefore) || (i == segmentCount - 1 && brokenAfter);
                var corners = ButtonGroupChrome.ResolveCorners(
                    horizontal, i, segmentCount, spacing, radius, forceFull);
                ApplyCornerRadius(button, corners);

                var (l, t, r, b) = ButtonGroupChrome.ResolveItemMargin(
                    horizontal, i, spacing, allowCollapse);
                if (slot.BeginGroupBreak)
                {
                    var before = Math.Max(0, DefaultSeparatorSpacingBefore);
                    var after = Math.Max(0, DefaultSeparatorSpacingAfter);
                    var line = Math.Max(0, SeparatorLineThickness);
                    if (horizontal)
                        l += before + line + after;
                    else
                        t += before + line + after;
                }

                button.Margin = new Thickness(l, t, r, b);
                button.ClearValue(WidthProperty);
                button.ClearValue(HeightProperty);

                if (layout == ButtonGroupLayout.Uniform)
                {
                    // 填满等分格子 → 同宽同高
                    button.HorizontalAlignment = HorizontalAlignment.Stretch;
                    button.VerticalAlignment = VerticalAlignment.Stretch;
                }
                else if (horizontal)
                {
                    button.HorizontalAlignment = HorizontalAlignment.Left;
                    button.VerticalAlignment = VerticalAlignment.Stretch;
                }
                else
                {
                    button.HorizontalAlignment = HorizontalAlignment.Stretch;
                    button.VerticalAlignment = VerticalAlignment.Top;
                }
            }

            segmentStart = segmentEnd;
        }

        // Uniform 靠 Stretch 填满格子等宽；Stack 按最大内容宽齐宽（避免 Width 与 Uniform 抢布局）
        if (layout == ButtonGroupLayout.Stack)
            EqualizeButtonWidths(buttons);

        Dispatcher.BeginInvoke(UpdateBeginGroupLines, System.Windows.Threading.DispatcherPriority.Loaded);
        InvalidateVisual();
    }

    /// <summary>Stack 组内按钮齐宽：取最大期望宽度写入 Width。</summary>
    private static void EqualizeButtonWidths(List<ButtonBase> buttons)
    {
        if (buttons.Count <= 1)
            return;

        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        double maxContentWidth = 0;
        foreach (var button in buttons)
        {
            button.ClearValue(WidthProperty);
            button.Measure(infinite);
            var contentW = Math.Max(0, button.DesiredSize.Width - button.Margin.Left - button.Margin.Right);
            maxContentWidth = Math.Max(maxContentWidth, contentW);
        }

        if (maxContentWidth <= 0)
            return;

        foreach (var button in buttons)
            button.Width = maxContentWidth;
    }

    private void UpdateBeginGroupLines()
    {
        _beginGroupLines.Clear();
        var horizontal = Orientation == Orientation.Horizontal;
        var after = Math.Max(0, DefaultSeparatorSpacingAfter);
        var line = Math.Max(0, SeparatorLineThickness);

        var buttonIndex = 0;
        for (var i = 0; i < Items.Count; i++)
        {
            if (Items[i] is not ButtonBase)
                continue;

            var button = ItemContainerGenerator.ContainerFromIndex(i) as ButtonBase
                         ?? Items[i] as ButtonBase;
            if (button is null)
            {
                buttonIndex++;
                continue;
            }

            var need = buttonIndex > 0 && GetBeginGroup(button)
                       && !(i > 0 && Items[i - 1] is ButtonGroupSeparator);
            if (need && button.IsVisible && button.ActualHeight > 0 && button.ActualWidth > 0)
            {
                try
                {
                    var origin = button.TranslatePoint(new Point(0, 0), this);
                    if (horizontal)
                    {
                        var x = origin.X - after - line;
                        var y = origin.Y + Math.Max(0, (button.ActualHeight - 16) / 2);
                        _beginGroupLines.Add(new Rect(x, y, line, Math.Min(16, button.ActualHeight)));
                    }
                    else
                    {
                        var y = origin.Y - after - line;
                        var x = origin.X + Math.Max(0, (button.ActualWidth - 16) / 2);
                        _beginGroupLines.Add(new Rect(x, y, Math.Min(16, button.ActualWidth), line));
                    }
                }
                catch
                {
                    // ignore
                }
            }

            buttonIndex++;
        }

        InvalidateVisual();
    }

    private List<Slot> CollectSlots()
    {
        var list = new List<Slot>();
        var buttonIndex = 0;
        for (var i = 0; i < Items.Count; i++)
        {
            var raw = Items[i];
            var element = ItemContainerGenerator.ContainerFromIndex(i) as DependencyObject
                          ?? raw as DependencyObject;
            if (element is null)
                continue;
            if (element is UIElement { Visibility: not Visibility.Visible })
                continue;

            if (raw is ButtonGroupSeparator || element is ButtonGroupSeparator)
            {
                list.Add(new Slot(SlotKind.ExplicitSeparator,
                    element as ButtonGroupSeparator ?? (DependencyObject)raw!, false));
                continue;
            }

            if (raw is not ButtonBase && element is not ButtonBase)
                continue;

            var button = element as ButtonBase ?? (ButtonBase)raw!;
            var beginBreak = false;
            if (buttonIndex > 0 && GetBeginGroup(button))
            {
                var prevExplicit = list.Count > 0 && list[^1].Kind == SlotKind.ExplicitSeparator;
                if (!prevExplicit)
                {
                    list.Add(new Slot(SlotKind.VirtualSeparator, button, true));
                    beginBreak = true;
                }
            }

            list.Add(new Slot(SlotKind.Button, button, beginBreak));
            buttonIndex++;
        }

        return list;
    }

    private static bool IsBreak(SlotKind kind) =>
        kind is SlotKind.ExplicitSeparator or SlotKind.VirtualSeparator;

    private static void ApplyCornerRadius(ButtonBase button, ButtonGroupCornerRadii corners)
    {
        var value = new CornerRadius(
            corners.TopLeft, corners.TopRight, corners.BottomRight, corners.BottomLeft);

        if (button is Button fui)
        {
            fui.CornerRadius = value;
            return;
        }

        SetItemCornerRadiusValue(button, value);
    }

    private static void OnChromeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ButtonGroup group)
            return;
        if (e.Property == OrientationProperty || e.Property == LayoutProperty)
            group._panelKey = null;
        group.QueueRefresh();
    }

    private static void OnBeginGroupChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var group = ItemsControlFromItemContainer(d) as ButtonGroup
                    ?? (d as FrameworkElement)?.Parent as ButtonGroup
                    ?? FindParentGroup(d);
        group?.QueueRefresh();
    }

    private static ButtonGroup? FindParentGroup(DependencyObject d)
    {
        for (var p = VisualTreeHelper.GetParent(d); p is not null; p = VisualTreeHelper.GetParent(p))
        {
            if (p is ButtonGroup g)
                return g;
        }

        return null;
    }

    private static ItemsPanelTemplate CreateItemsPanel(ButtonGroupLayout layout, bool horizontal)
    {
        if (layout == ButtonGroupLayout.Uniform)
        {
            var factory = new FrameworkElementFactory(typeof(UniformGrid));
            if (horizontal)
                factory.SetValue(UniformGrid.RowsProperty, 1);
            else
                factory.SetValue(UniformGrid.ColumnsProperty, 1);
            factory.SetValue(UIElement.FocusableProperty, false);
            return new ItemsPanelTemplate(factory);
        }

        var stack = new FrameworkElementFactory(typeof(StackPanel));
        stack.SetValue(StackPanel.OrientationProperty,
            horizontal ? Orientation.Horizontal : Orientation.Vertical);
        stack.SetValue(UIElement.FocusableProperty, false);
        return new ItemsPanelTemplate(stack);
    }

    private enum SlotKind { Button, ExplicitSeparator, VirtualSeparator }

    private readonly record struct Slot(SlotKind Kind, DependencyObject Element, bool BeginGroupBreak);
}
