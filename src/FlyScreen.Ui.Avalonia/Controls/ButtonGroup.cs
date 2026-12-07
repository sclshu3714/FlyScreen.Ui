using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using FlyScreen.Ui.Controls;
using CoreLayout = FlyScreen.Ui.Controls.ButtonGroupLayout;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 按钮组。子项可为 <see cref="Button"/> / <see cref="ButtonGroupSeparator"/>；
/// 附加属性 <c>ButtonGroup.BeginGroup</c> 等同于在该按钮前插入分隔符。
/// </summary>
public sealed class ButtonGroup : Border
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<ButtonGroup, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<CoreLayout> LayoutProperty =
        AvaloniaProperty.Register<ButtonGroup, CoreLayout>(nameof(Layout), CoreLayout.Uniform);

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<ButtonGroup, double>(nameof(Spacing));

    public static readonly StyledProperty<double> ItemCornerRadiusProperty =
        AvaloniaProperty.Register<ButtonGroup, double>(nameof(ItemCornerRadius), ButtonGroupChrome.DefaultItemCornerRadius);

    public static readonly StyledProperty<double> DefaultSeparatorSpacingBeforeProperty =
        AvaloniaProperty.Register<ButtonGroup, double>(
            nameof(DefaultSeparatorSpacingBefore), ButtonGroupChrome.DefaultSeparatorSpacing);

    public static readonly StyledProperty<double> DefaultSeparatorSpacingAfterProperty =
        AvaloniaProperty.Register<ButtonGroup, double>(
            nameof(DefaultSeparatorSpacingAfter), ButtonGroupChrome.DefaultSeparatorSpacing);

    public static readonly DirectProperty<ButtonGroup, AvaloniaList<Control>> ItemsProperty =
        AvaloniaProperty.RegisterDirect<ButtonGroup, AvaloniaList<Control>>(
            nameof(Items), o => o.Items, (o, v) => o.Items = v);

    public static readonly AttachedProperty<bool> BeginGroupProperty =
        AvaloniaProperty.RegisterAttached<ButtonGroup, Control, bool>("BeginGroup");

    public static void SetBeginGroup(Control element, bool value) =>
        element.SetValue(BeginGroupProperty, value);

    public static bool GetBeginGroup(Control element) =>
        element.GetValue(BeginGroupProperty);

    private Panel _host = new StackPanel { Orientation = Orientation.Horizontal };
    private AvaloniaList<Control> _items = new();

    public ButtonGroup()
    {
        Focusable = false;
        Child = _host;
        _items.CollectionChanged += OnItemsChanged;
        AttachedToVisualTree += (_, _) => Rebuild();
        BeginGroupProperty.Changed.AddClassHandler<Control>(OnBeginGroupAttachedChanged);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public CoreLayout Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double ItemCornerRadius
    {
        get => GetValue(ItemCornerRadiusProperty);
        set => SetValue(ItemCornerRadiusProperty, value);
    }

    public double DefaultSeparatorSpacingBefore
    {
        get => GetValue(DefaultSeparatorSpacingBeforeProperty);
        set => SetValue(DefaultSeparatorSpacingBeforeProperty, value);
    }

    public double DefaultSeparatorSpacingAfter
    {
        get => GetValue(DefaultSeparatorSpacingAfterProperty);
        set => SetValue(DefaultSeparatorSpacingAfterProperty, value);
    }

    public AvaloniaList<Control> Items
    {
        get => _items;
        set
        {
            if (ReferenceEquals(_items, value)) return;
            _items.CollectionChanged -= OnItemsChanged;
            _items = value ?? new AvaloniaList<Control>();
            _items.CollectionChanged += OnItemsChanged;
            RaisePropertyChanged(ItemsProperty, _items, _items);
            Rebuild();
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty ||
            change.Property == LayoutProperty ||
            change.Property == SpacingProperty ||
            change.Property == ItemCornerRadiusProperty ||
            change.Property == DefaultSeparatorSpacingBeforeProperty ||
            change.Property == DefaultSeparatorSpacingAfterProperty)
            Rebuild();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private static void OnBeginGroupAttachedChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        var group = control.GetVisualAncestors().OfType<ButtonGroup>().FirstOrDefault()
                    ?? control.Parent as ButtonGroup;
        group?.Rebuild();
    }

    private void Rebuild()
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var hasBreak = HasBreak();
        var layout = hasBreak ? CoreLayout.Stack : Layout;
        var slots = CollectSlots();
        _host = CreateHost(horizontal, layout, Math.Max(1, slots.Count));
        Child = _host;
        _host.Children.Clear();

        var lineOrientation = horizontal ? Orientation.Vertical : Orientation.Horizontal;
        var spacing = Math.Max(0, Spacing);
        var radius = Math.Max(0, ItemCornerRadius);
        var allowCollapse = layout == CoreLayout.Stack;
        var buttons = new List<Button>();

        for (var index = 0; index < slots.Count; index++)
        {
            var slot = slots[index];
            Control visual;
            if (slot.Kind == SlotKind.Separator)
            {
                visual = slot.Separator!;
                if (visual is ButtonGroupSeparator sep)
                    sep.Orientation = lineOrientation;
            }
            else
            {
                visual = slot.Button!;
            }

            if (visual.Parent is Panel parent)
                parent.Children.Remove(visual);

            if (_host is Grid grid)
            {
                if (horizontal)
                    Grid.SetColumn(visual, index);
                else
                    Grid.SetRow(visual, index);
            }

            _host.Children.Add(visual);
        }

        var segmentStart = 0;
        while (segmentStart < slots.Count)
        {
            while (segmentStart < slots.Count && slots[segmentStart].Kind != SlotKind.Button)
                segmentStart++;
            if (segmentStart >= slots.Count) break;

            var segmentEnd = segmentStart;
            while (segmentEnd < slots.Count && slots[segmentEnd].Kind == SlotKind.Button)
                segmentEnd++;

            var count = segmentEnd - segmentStart;
            var brokenBefore = segmentStart > 0 && slots[segmentStart - 1].Kind == SlotKind.Separator;
            var brokenAfter = segmentEnd < slots.Count && slots[segmentEnd].Kind == SlotKind.Separator;

            for (var i = 0; i < count; i++)
            {
                if (slots[segmentStart + i].Button is not Button button)
                    continue;

                buttons.Add(button);
                var forceFull = (i == 0 && brokenBefore) || (i == count - 1 && brokenAfter);
                var corners = ButtonGroupChrome.ResolveCorners(
                    horizontal, i, count, spacing, radius, forceFull);
                button.CornerRadius = new CornerRadius(
                    corners.TopLeft, corners.TopRight, corners.BottomRight, corners.BottomLeft);

                var (l, t, r, b) = ButtonGroupChrome.ResolveItemMargin(
                    horizontal, i, spacing, allowCollapse);
                button.Margin = new Thickness(l, t, r, b);
                button.ClearValue(WidthProperty);

                if (layout == CoreLayout.Uniform)
                {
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

        if (layout == CoreLayout.Stack)
            EqualizeButtonWidths(buttons);
    }

    private static void EqualizeButtonWidths(List<Button> buttons)
    {
        if (buttons.Count <= 1)
            return;

        double maxW = 0;
        foreach (var button in buttons)
        {
            button.ClearValue(WidthProperty);
            button.Measure(Size.Infinity);
            maxW = Math.Max(maxW, Math.Max(0, button.DesiredSize.Width - button.Margin.Left - button.Margin.Right));
        }

        if (maxW <= 0)
            return;
        foreach (var button in buttons)
            button.Width = maxW;
    }

    private bool HasBreak()
    {
        var buttonIndex = 0;
        foreach (var item in _items.Where(c => c.IsVisible))
        {
            if (item is ButtonGroupSeparator) return true;
            if (item is Button)
            {
                if (buttonIndex > 0 && GetBeginGroup(item)) return true;
                buttonIndex++;
            }
        }

        return false;
    }

    private List<Slot> CollectSlots()
    {
        var list = new List<Slot>();
        var buttonIndex = 0;
        foreach (var item in _items.Where(c => c.IsVisible))
        {
            if (item is ButtonGroupSeparator sep)
            {
                list.Add(new Slot(SlotKind.Separator, null, sep));
                continue;
            }

            if (item is not Button button)
                continue;

            if (buttonIndex > 0 && GetBeginGroup(button))
            {
                var prevSep = list.Count > 0 && list[^1].Kind == SlotKind.Separator;
                if (!prevSep)
                {
                    var implicitSep = new ButtonGroupSeparator
                    {
                        SpacingBefore = DefaultSeparatorSpacingBefore,
                        SpacingAfter = DefaultSeparatorSpacingAfter
                    };
                    list.Add(new Slot(SlotKind.Separator, null, implicitSep));
                }
            }

            list.Add(new Slot(SlotKind.Button, button, null));
            buttonIndex++;
        }

        return list;
    }

    private static Panel CreateHost(bool horizontal, CoreLayout layout, int count)
    {
        if (layout == CoreLayout.Uniform)
        {
            var grid = new Grid();
            if (horizontal)
            {
                for (var i = 0; i < count; i++)
                    grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }
            else
            {
                // 单列 Stretch → 纵向 Uniform 等宽；行按内容高度
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                for (var i = 0; i < count; i++)
                    grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }

            return grid;
        }

        return new StackPanel
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical,
            Spacing = 0
        };
    }

    private enum SlotKind { Button, Separator }

    private readonly record struct Slot(SlotKind Kind, Button? Button, ButtonGroupSeparator? Separator);
}
