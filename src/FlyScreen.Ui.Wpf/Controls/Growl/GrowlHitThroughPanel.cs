using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 铺满宿主：子元素按自身 DesiredSize 与对齐方式排布；空白区域点击穿透。
/// </summary>
public sealed class GrowlHitThroughPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var childConstraint = new Size(
            double.IsInfinity(availableSize.Width) ? double.PositiveInfinity : availableSize.Width,
            double.PositiveInfinity);

        foreach (UIElement child in InternalChildren)
            child.Measure(childConstraint);

        return new Size(
            double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in InternalChildren)
        {
            var fe = child as FrameworkElement;
            var width = Math.Min(Math.Max(child.DesiredSize.Width, fe?.Width ?? 0), finalSize.Width);
            if (width <= 0)
                width = Math.Min(340, finalSize.Width);
            var height = Math.Min(child.DesiredSize.Height, finalSize.Height);
            if (height < 0) height = 0;

            var ha = fe?.HorizontalAlignment ?? HorizontalAlignment.Center;
            var va = fe?.VerticalAlignment ?? VerticalAlignment.Top;

            var x = ha switch
            {
                HorizontalAlignment.Left => 0,
                HorizontalAlignment.Right => finalSize.Width - width,
                _ => (finalSize.Width - width) * 0.5
            };
            var y = va switch
            {
                VerticalAlignment.Bottom => finalSize.Height - height,
                VerticalAlignment.Center => (finalSize.Height - height) * 0.5,
                _ => 0
            };

            child.Arrange(new Rect(x, y, width, height));
        }

        return finalSize;
    }

    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
    {
        var point = hitTestParameters.HitPoint;
        for (var i = InternalChildren.Count - 1; i >= 0; i--)
        {
            if (InternalChildren[i] is not UIElement child || !child.IsVisible)
                continue;

            var transform = child.TransformToAncestor(this);
            var local = transform.Inverse?.Transform(point) ?? point;
            if (child.InputHitTest(local) is not null)
                return new PointHitTestResult(child, local);
        }

        return null;
    }
}
