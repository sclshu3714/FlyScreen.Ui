using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using FlyScreen.Ui.Notification;

namespace FlyScreen.Ui.Controls;

internal sealed class GrowlAdorner : Adorner
{
    private const double HostWidth = 340;
    private readonly UIElement _child;
    private readonly GrowlTransitionMode _mode;

    public GrowlAdorner(UIElement adorned, UIElement child, GrowlTransitionMode mode) : base(adorned)
    {
        _child = child;
        _mode = mode;
        // 命中交给 GrowlHitThroughPanel：空白穿透，卡片可点
        IsHitTestVisible = true;
        AddVisualChild(_child);
    }

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _child;

    protected override Size MeasureOverride(Size constraint) => AdornedElement.RenderSize;

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = Math.Min(HostWidth, finalSize.Width);
        double x = _mode switch
        {
            GrowlTransitionMode.Left2Right or GrowlTransitionMode.Left2RightWithFade => 0,
            GrowlTransitionMode.Bottom2Top or GrowlTransitionMode.Top2Bottom
                or GrowlTransitionMode.Bottom2TopWithFade or GrowlTransitionMode.Top2BottomWithFade
                => (finalSize.Width - width) * 0.5,
            _ => finalSize.Width - width
        };

        _child.Arrange(new Rect(x, 0, width, finalSize.Height));
        return finalSize;
    }
}