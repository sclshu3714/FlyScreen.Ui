using System;
using System.Windows;
using System.Windows.Controls;

namespace FlyScreen.Ui.Controls;

/// <summary>可逆序纵排的 StackPanel（Bottom2Top 时新项贴底）。</summary>
public sealed class ReversibleStackPanel : StackPanel
{
    public static readonly DependencyProperty ReverseOrderProperty =
        DependencyProperty.Register(nameof(ReverseOrder), typeof(bool), typeof(ReversibleStackPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));

    public bool ReverseOrder
    {
        get => (bool)GetValue(ReverseOrderProperty);
        set => SetValue(ReverseOrderProperty, value);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (!ReverseOrder || Orientation != Orientation.Vertical)
            return base.ArrangeOverride(arrangeSize);

        var y = arrangeSize.Height;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
                continue;
            var h = child.DesiredSize.Height;
            y -= h;
            child.Arrange(new Rect(0, y, Math.Max(arrangeSize.Width, child.DesiredSize.Width), h));
        }

        return arrangeSize;
    }
}