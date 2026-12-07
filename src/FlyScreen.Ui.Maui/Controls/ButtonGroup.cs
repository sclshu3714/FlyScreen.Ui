using System.Collections.ObjectModel;
using System.Collections.Specialized;
using FlyScreen.Ui.Controls;
using Microsoft.Maui.Controls.Shapes;
using CoreLayout = FlyScreen.Ui.Controls.ButtonGroupLayout;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 按钮组。子项可为 <see cref="Button"/> / <see cref="ButtonGroupSeparator"/>；
/// 附加属性 <c>ButtonGroup.BeginGroup</c> 等同于在该按钮前插入分隔符。
/// </summary>
public sealed class ButtonGroup : ContentView
{
    public static readonly BindableProperty OrientationProperty =
        BindableProperty.Create(nameof(Orientation), typeof(StackOrientation), typeof(ButtonGroup),
            StackOrientation.Horizontal, propertyChanged: OnChromeChanged);

    public static readonly BindableProperty LayoutProperty =
        BindableProperty.Create(nameof(Layout), typeof(CoreLayout), typeof(ButtonGroup),
            CoreLayout.Uniform, propertyChanged: OnChromeChanged);

    public static readonly BindableProperty SpacingProperty =
        BindableProperty.Create(nameof(Spacing), typeof(double), typeof(ButtonGroup), 0d,
            propertyChanged: OnChromeChanged);

    public static readonly BindableProperty ItemCornerRadiusProperty =
        BindableProperty.Create(nameof(ItemCornerRadius), typeof(double), typeof(ButtonGroup),
            ButtonGroupChrome.DefaultItemCornerRadius, propertyChanged: OnChromeChanged);

    public static readonly BindableProperty DefaultSeparatorSpacingBeforeProperty =
        BindableProperty.Create(nameof(DefaultSeparatorSpacingBefore), typeof(double), typeof(ButtonGroup),
            ButtonGroupChrome.DefaultSeparatorSpacing, propertyChanged: OnChromeChanged);

    public static readonly BindableProperty DefaultSeparatorSpacingAfterProperty =
        BindableProperty.Create(nameof(DefaultSeparatorSpacingAfter), typeof(double), typeof(ButtonGroup),
            ButtonGroupChrome.DefaultSeparatorSpacing, propertyChanged: OnChromeChanged);

    public static readonly BindableProperty ItemsProperty =
        BindableProperty.Create(nameof(Items), typeof(ObservableCollection<View>), typeof(ButtonGroup),
            defaultValueCreator: _ => new ObservableCollection<View>(),
            propertyChanged: OnItemsChanged);

    public static readonly BindableProperty BeginGroupProperty =
        BindableProperty.CreateAttached("BeginGroup", typeof(bool), typeof(ButtonGroup), false,
            propertyChanged: OnBeginGroupChanged);

    public static void SetBeginGroup(BindableObject element, bool value) =>
        element.SetValue(BeginGroupProperty, value);

    public static bool GetBeginGroup(BindableObject element) =>
        (bool)element.GetValue(BeginGroupProperty);

    private Layout? _host;
    private ObservableCollection<View>? _hooked;

    public ButtonGroup()
    {
        Hook(Items);
        Loaded += (_, _) => Rebuild();
    }

    public StackOrientation Orientation
    {
        get => (StackOrientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public new CoreLayout Layout
    {
        get => (CoreLayout)GetValue(LayoutProperty);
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

    public ObservableCollection<View> Items
    {
        get => (ObservableCollection<View>)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    private void Hook(ObservableCollection<View>? items)
    {
        if (_hooked != null)
            _hooked.CollectionChanged -= OnCollectionChanged;
        _hooked = items;
        if (_hooked != null)
            _hooked.CollectionChanged += OnCollectionChanged;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        var horizontal = Orientation == StackOrientation.Horizontal;
        var hasBreak = HasBreak();
        var layout = hasBreak ? CoreLayout.Stack : Layout;
        var slots = CollectSlots();
        _host = CreateHost(horizontal, layout, Math.Max(1, slots.Count));
        Content = _host;

        var lineOrientation = horizontal ? StackOrientation.Vertical : StackOrientation.Horizontal;
        var spacing = Math.Max(0, Spacing);
        var radius = Math.Max(0, ItemCornerRadius);
        var allowCollapse = layout == CoreLayout.Stack;
        var buttons = new List<Button>();

        for (var index = 0; index < slots.Count; index++)
        {
            var slot = slots[index];
            View visual = slot.Kind == SlotKind.Separator ? slot.Separator! : slot.Button!;
            if (visual is ButtonGroupSeparator sep)
                sep.Orientation = lineOrientation;

            if (visual.Parent is Layout parent)
                parent.Children.Remove(visual);

            if (_host is Grid grid)
            {
                if (horizontal)
                    Grid.SetColumn(visual, index);
                else
                    Grid.SetRow(visual, index);
                grid.Children.Add(visual);
            }
            else if (_host is StackBase stack)
            {
                stack.Children.Add(visual);
            }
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
                    corners.TopLeft, corners.TopRight, corners.BottomLeft, corners.BottomRight);
                button.StrokeShape = new RoundRectangle { CornerRadius = button.CornerRadius };

                var (l, t, r, b) = ButtonGroupChrome.ResolveItemMargin(
                    horizontal, i, spacing, allowCollapse);
                button.Margin = new Thickness(l, t, r, b);
                button.ClearValue(WidthRequestProperty);

                if (layout == CoreLayout.Uniform)
                {
                    button.HorizontalOptions = LayoutOptions.Fill;
                    button.VerticalOptions = LayoutOptions.Fill;
                }
                else if (horizontal)
                {
                    button.HorizontalOptions = LayoutOptions.Start;
                    button.VerticalOptions = LayoutOptions.Fill;
                }
                else
                {
                    button.HorizontalOptions = LayoutOptions.Fill;
                    button.VerticalOptions = LayoutOptions.Start;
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
            button.ClearValue(WidthRequestProperty);
            var w = button.Measure(double.PositiveInfinity, double.PositiveInfinity).Request.Width;
            maxW = Math.Max(maxW, Math.Max(0, w - button.Margin.Left - button.Margin.Right));
        }

        if (maxW <= 0)
            return;
        foreach (var button in buttons)
            button.WidthRequest = maxW;
    }

    private bool HasBreak()
    {
        var buttonIndex = 0;
        foreach (var item in Items.Where(v => v.IsVisible))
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
        foreach (var item in Items.Where(v => v.IsVisible))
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
                    list.Add(new Slot(SlotKind.Separator, null, new ButtonGroupSeparator
                    {
                        SpacingBefore = DefaultSeparatorSpacingBefore,
                        SpacingAfter = DefaultSeparatorSpacingAfter
                    }));
                }
            }

            list.Add(new Slot(SlotKind.Button, button, null));
            buttonIndex++;
        }

        return list;
    }

    private static Layout CreateHost(bool horizontal, CoreLayout layout, int count)
    {
        if (layout == CoreLayout.Uniform)
        {
            var grid = new Grid { ColumnSpacing = 0, RowSpacing = 0 };
            if (horizontal)
            {
                for (var i = 0; i < count; i++)
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            else
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                for (var i = 0; i < count; i++)
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            return grid;
        }

        return horizontal
            ? new HorizontalStackLayout { Spacing = 0 }
            : new VerticalStackLayout { Spacing = 0 };
    }

    private static void OnChromeChanged(BindableObject b, object o, object n)
    {
        if (b is ButtonGroup group) group.Rebuild();
    }

    private static void OnItemsChanged(BindableObject b, object o, object n)
    {
        if (b is not ButtonGroup group) return;
        group.Hook(n as ObservableCollection<View>);
        group.Rebuild();
    }

    private static void OnBeginGroupChanged(BindableObject b, object o, object n)
    {
        if (b is Element el)
        {
            for (var p = el.Parent; p is not null; p = p.Parent)
            {
                if (p is ButtonGroup group)
                {
                    group.Rebuild();
                    return;
                }
            }
        }
    }

    private enum SlotKind { Button, Separator }

    private readonly record struct Slot(SlotKind Kind, Button? Button, ButtonGroupSeparator? Separator);
}
