using System.Collections.ObjectModel;
using System.Collections.Specialized;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

public sealed class CapsuleBreadcrumbSegmentEventArgs : EventArgs
{
    public CapsuleBreadcrumbSegmentEventArgs(CapsuleBreadcrumbSegment segment) => Segment = segment;
    public CapsuleBreadcrumbSegment Segment { get; }
}

/// <summary>
/// 胶囊段面包屑（对标 WPF）：胶囊芯片 + Chevron 分隔；激活态 AccentLight / Accent；可 ShowClose。
/// 点击可点击段只切换激活焦点（类似步骤条），不移除其它胶囊。
/// </summary>
public class CapsuleBreadcrumbBar : HorizontalStackLayout
{
    private bool _suppressRebuild;

    public ObservableCollection<CapsuleBreadcrumbSegment> Items { get; } = new();
    public event EventHandler<CapsuleBreadcrumbSegmentEventArgs>? SegmentClicked;
    public event EventHandler<CapsuleBreadcrumbSegmentEventArgs>? SegmentCloseClicked;

    #region 外观属性

    /// <summary>分隔符样式；None 时不画分隔符，改用 <see cref="ItemSpacing"/> 作为胶囊间隔。</summary>
    public static readonly BindableProperty SeparatorProperty = BindableProperty.Create(
        nameof(Separator), typeof(CapsuleSeparatorStyle), typeof(CapsuleBreadcrumbBar),
        CapsuleSeparatorStyle.Right, propertyChanged: OnVisualChanged);

    /// <summary>自定义分隔文本（<see cref="CapsuleSeparatorStyle.Custom"/> 时生效）。</summary>
    public static readonly BindableProperty SeparatorTextProperty = BindableProperty.Create(
        nameof(SeparatorText), typeof(string), typeof(CapsuleBreadcrumbBar), null,
        propertyChanged: OnVisualChanged);

    /// <summary>胶囊与分隔符之间的间距（单侧）。</summary>
    public static readonly BindableProperty SeparatorSpacingProperty = BindableProperty.Create(
        nameof(SeparatorSpacing), typeof(double), typeof(CapsuleBreadcrumbBar),
        CapsuleBreadcrumbLayout.DefaultSeparatorSpacing, propertyChanged: OnVisualChanged);

    /// <summary>无分隔符时胶囊之间的间距。</summary>
    public static readonly BindableProperty ItemSpacingProperty = BindableProperty.Create(
        nameof(ItemSpacing), typeof(double), typeof(CapsuleBreadcrumbBar),
        CapsuleBreadcrumbLayout.DefaultItemSpacing, propertyChanged: OnVisualChanged);

    /// <summary>胶囊外形：圆角胶囊 / 平行四边形。</summary>
    public static readonly BindableProperty ChipShapeProperty = BindableProperty.Create(
        nameof(ChipShape), typeof(CapsuleChipShape), typeof(CapsuleBreadcrumbBar),
        CapsuleChipShape.Capsule, propertyChanged: OnVisualChanged);

    /// <summary>平行四边形水平斜量（像素）。</summary>
    public static readonly BindableProperty ChipSkewProperty = BindableProperty.Create(
        nameof(ChipSkew), typeof(double), typeof(CapsuleBreadcrumbBar),
        CapsuleBreadcrumbLayout.DefaultChipSkew, propertyChanged: OnVisualChanged);

    /// <summary>胶囊固定宽度；0 表示按内容自适应。</summary>
    public static readonly BindableProperty ChipWidthProperty = BindableProperty.Create(
        nameof(ChipWidth), typeof(double), typeof(CapsuleBreadcrumbBar), 0d,
        propertyChanged: OnVisualChanged);

    /// <summary>胶囊最小宽度按「字数」换算（0 表示关闭）；内容更长时仍按自然宽度撑开。</summary>
    public static readonly BindableProperty ChipWidthCharsProperty = BindableProperty.Create(
        nameof(ChipWidthChars), typeof(int), typeof(CapsuleBreadcrumbBar), 0,
        propertyChanged: OnVisualChanged);

    /// <summary>未激活胶囊是否显示描边；false 时默认态只有文字。</summary>
    public static readonly BindableProperty ShowIdleStrokeProperty = BindableProperty.Create(
        nameof(ShowIdleStroke), typeof(bool), typeof(CapsuleBreadcrumbBar), true,
        propertyChanged: OnVisualChanged);

    /// <summary>胶囊内边距。</summary>
    public static readonly BindableProperty ChipPaddingProperty = BindableProperty.Create(
        nameof(ChipPadding), typeof(Thickness), typeof(CapsuleBreadcrumbBar), new Thickness(12, 5, 12, 5),
        propertyChanged: OnVisualChanged);

    /// <summary>胶囊背景图片（可选，铺满胶囊内部）。</summary>
    public static readonly BindableProperty ChipBackgroundImageProperty = BindableProperty.Create(
        nameof(ChipBackgroundImage), typeof(ImageSource), typeof(CapsuleBreadcrumbBar), null,
        propertyChanged: OnVisualChanged);

    /// <summary>胶囊圆角半径（圆角外形时生效）。</summary>
    public static readonly BindableProperty ChipCornerRadiusProperty = BindableProperty.Create(
        nameof(ChipCornerRadius), typeof(double), typeof(CapsuleBreadcrumbBar),
        CapsuleBreadcrumbLayout.DefaultCornerRadius, propertyChanged: OnVisualChanged);

    /// <summary>最左胶囊的左边缘样式；null 时沿用 <see cref="ChipShape"/>。</summary>
    public static readonly BindableProperty FirstEdgeStyleProperty = BindableProperty.Create(
        nameof(FirstEdgeStyle), typeof(CapsuleEdgeStyle?), typeof(CapsuleBreadcrumbBar), null,
        propertyChanged: OnVisualChanged);

    /// <summary>最右胶囊的右边缘样式；null 时沿用 <see cref="ChipShape"/>。</summary>
    public static readonly BindableProperty LastEdgeStyleProperty = BindableProperty.Create(
        nameof(LastEdgeStyle), typeof(CapsuleEdgeStyle?), typeof(CapsuleBreadcrumbBar), null,
        propertyChanged: OnVisualChanged);

    /// <summary>激活胶囊底部是否显示标识短线。</summary>
    public static readonly BindableProperty ShowActiveIndicatorProperty = BindableProperty.Create(
        nameof(ShowActiveIndicator), typeof(bool), typeof(CapsuleBreadcrumbBar), false,
        propertyChanged: OnVisualChanged);

    /// <summary>激活标识短线粗细。</summary>
    public static readonly BindableProperty ActiveIndicatorThicknessProperty = BindableProperty.Create(
        nameof(ActiveIndicatorThickness), typeof(double), typeof(CapsuleBreadcrumbBar),
        CapsuleBreadcrumbLayout.DefaultActiveIndicatorThickness, propertyChanged: OnVisualChanged);

    /// <summary>激活标识短线宽度；0 表示取胶囊宽度的 40%。</summary>
    public static readonly BindableProperty ActiveIndicatorWidthProperty = BindableProperty.Create(
        nameof(ActiveIndicatorWidth), typeof(double), typeof(CapsuleBreadcrumbBar), 0d,
        propertyChanged: OnVisualChanged);

    /// <summary>激活标识短线颜色；null 表示使用强调色。</summary>
    public static readonly BindableProperty ActiveIndicatorColorProperty = BindableProperty.Create(
        nameof(ActiveIndicatorColor), typeof(Color), typeof(CapsuleBreadcrumbBar), null,
        propertyChanged: OnVisualChanged);

    /// <summary>激活标识短线距胶囊底边的距离（即与文字的视觉间距）；调大时胶囊整体变高，不裁内容。</summary>
    public static readonly BindableProperty ActiveIndicatorGapProperty = BindableProperty.Create(
        nameof(ActiveIndicatorGap), typeof(double), typeof(CapsuleBreadcrumbBar),
        CapsuleBreadcrumbLayout.DefaultActiveIndicatorGap, propertyChanged: OnVisualChanged);

    public CapsuleSeparatorStyle Separator
    {
        get => (CapsuleSeparatorStyle)GetValue(SeparatorProperty);
        set => SetValue(SeparatorProperty, value);
    }

    public string? SeparatorText
    {
        get => (string?)GetValue(SeparatorTextProperty);
        set => SetValue(SeparatorTextProperty, value);
    }

    public double SeparatorSpacing
    {
        get => (double)GetValue(SeparatorSpacingProperty);
        set => SetValue(SeparatorSpacingProperty, value);
    }

    public double ItemSpacing
    {
        get => (double)GetValue(ItemSpacingProperty);
        set => SetValue(ItemSpacingProperty, value);
    }

    public CapsuleChipShape ChipShape
    {
        get => (CapsuleChipShape)GetValue(ChipShapeProperty);
        set => SetValue(ChipShapeProperty, value);
    }

    public double ChipSkew
    {
        get => (double)GetValue(ChipSkewProperty);
        set => SetValue(ChipSkewProperty, value);
    }

    public double ChipWidth
    {
        get => (double)GetValue(ChipWidthProperty);
        set => SetValue(ChipWidthProperty, value);
    }

    public int ChipWidthChars
    {
        get => (int)GetValue(ChipWidthCharsProperty);
        set => SetValue(ChipWidthCharsProperty, value);
    }

    public bool ShowIdleStroke
    {
        get => (bool)GetValue(ShowIdleStrokeProperty);
        set => SetValue(ShowIdleStrokeProperty, value);
    }

    public Thickness ChipPadding
    {
        get => (Thickness)GetValue(ChipPaddingProperty);
        set => SetValue(ChipPaddingProperty, value);
    }

    public ImageSource? ChipBackgroundImage
    {
        get => (ImageSource?)GetValue(ChipBackgroundImageProperty);
        set => SetValue(ChipBackgroundImageProperty, value);
    }

    public double ChipCornerRadius
    {
        get => (double)GetValue(ChipCornerRadiusProperty);
        set => SetValue(ChipCornerRadiusProperty, value);
    }

    public CapsuleEdgeStyle? FirstEdgeStyle
    {
        get => (CapsuleEdgeStyle?)GetValue(FirstEdgeStyleProperty);
        set => SetValue(FirstEdgeStyleProperty, value);
    }

    public CapsuleEdgeStyle? LastEdgeStyle
    {
        get => (CapsuleEdgeStyle?)GetValue(LastEdgeStyleProperty);
        set => SetValue(LastEdgeStyleProperty, value);
    }

    public bool ShowActiveIndicator
    {
        get => (bool)GetValue(ShowActiveIndicatorProperty);
        set => SetValue(ShowActiveIndicatorProperty, value);
    }

    public double ActiveIndicatorThickness
    {
        get => (double)GetValue(ActiveIndicatorThicknessProperty);
        set => SetValue(ActiveIndicatorThicknessProperty, value);
    }

    public double ActiveIndicatorWidth
    {
        get => (double)GetValue(ActiveIndicatorWidthProperty);
        set => SetValue(ActiveIndicatorWidthProperty, value);
    }

    public Color? ActiveIndicatorColor
    {
        get => (Color?)GetValue(ActiveIndicatorColorProperty);
        set => SetValue(ActiveIndicatorColorProperty, value);
    }

    public double ActiveIndicatorGap
    {
        get => (double)GetValue(ActiveIndicatorGapProperty);
        set => SetValue(ActiveIndicatorGapProperty, value);
    }

    private static void OnVisualChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((CapsuleBreadcrumbBar)bindable).Rebuild();

    #endregion

    public CapsuleBreadcrumbBar()
    {
        Spacing = 0;
        VerticalOptions = LayoutOptions.Center;
        Items.CollectionChanged += OnItemsChanged;
        ThemeService.Changed += (_, _) => Rebuild();
    }

    public void SetItems(IEnumerable<CapsuleBreadcrumbSegment> items)
    {
        _suppressRebuild = true;
        try
        {
            Items.Clear();
            foreach (var item in items)
                Items.Add(item);
        }
        finally
        {
            _suppressRebuild = false;
            Rebuild();
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_suppressRebuild) return;
        Rebuild();
    }

    private void Rebuild()
    {
        Children.Clear();
        var withSeparator = Separator != CapsuleSeparatorStyle.None;
        for (var i = 0; i < Items.Count; i++)
        {
            if (i > 0 && withSeparator)
                Children.Add(CreateSeparator());
            Children.Add(CreateChip(Items[i], i, Items.Count, withSeparator,
                i > 0 && !withSeparator ? ItemSpacing : 0d));
        }
    }

    /// <summary>切换激活胶囊（步骤焦点）；保留全部项，不截断。</summary>
    public void NavigateTo(CapsuleBreadcrumbSegment segment)
    {
        if (!Items.Contains(segment)) return;
        if (segment.IsActive) return;

        foreach (var item in Items)
            item.IsActive = ReferenceEquals(item, segment);
        Rebuild();
    }

    private View CreateSeparator() =>
        new Label
        {
            Text = CapsuleBreadcrumbLayout.ResolveSeparatorText(Separator, SeparatorText),
            FontSize = 11,
            Margin = new Thickness(SeparatorSpacing, 0),
            Opacity = 0.75,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
            TextColor = ThemeColors.Get("TextSecondary", Colors.Gray)
        };

    private View CreateChip(CapsuleBreadcrumbSegment seg, int index, int count, bool withSeparator,
        double leftGap = 0d)
    {
        var label = new Label
        {
            Text = seg.Title,
            FontSize = 13,
            FontAttributes = seg.IsActive ? FontAttributes.Bold : FontAttributes.None,
            TextColor = seg.IsActive
                ? ThemeColors.Get("Accent", Colors.DodgerBlue)
                : ThemeColors.Get("TextPrimary", Colors.Black),
            VerticalTextAlignment = TextAlignment.Center,
            Margin = seg.ShowClose ? new Thickness(0, 0, 4, 0) : new Thickness(0),
            InputTransparent = true
        };

        var row = new HorizontalStackLayout
        {
            Spacing = 0,
            // 内容层被 ChipWidthChars 撑宽时必须整体居中，否则文字偏在左侧。
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { label }
        };

        // 外壳保持 Border（ListRowChrome 悬停标记要求），形状 / 图片 / 内容放在内层 Grid。
        var inner = new Grid();
        var chip = new Border
        {
            MinimumHeightRequest = 28,
            StrokeThickness = 0,
            // 显式给透明描边：MAUI 的 Border 在 Stroke 为 null 时，平台层会退回默认主题描边，
            // 画出一圈矩形（平行四边形模式尤其明显，看起来像「胶囊外面还有一层外框」）。
            Stroke = Brush.Transparent,
            // 形状裁剪：背景图铺满时也不越出圆角。
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            BackgroundColor = Colors.Transparent,
            Margin = new Thickness(leftGap, 0, 0, 0),
            VerticalOptions = LayoutOptions.Center,
            Content = inner
        };
        if (ChipWidth > 0)
            chip.WidthRequest = ChipWidth;

        var pad = ChipPadding;
        var rightPad = seg.ShowClose ? 6 : pad.Right;

        // 固定统一高度：激活项是粗体，不固定时逐个胶囊高度会差 2~3px，零间距贴合时更明显。
        // 胶囊主体的自然高度恒定；需要标识线时在其下方预留 Gap + 线厚 的空间，
        // 文字位置始终不变，Gap 调大只增加文字与线的间隔，不压字、不裁剪。
        var naturalH = Math.Max(28d, pad.Top + pad.Bottom + 19d);
        var indicatorT = Math.Max(1d, ActiveIndicatorThickness);
        var indicatorGap = Math.Max(0d, ActiveIndicatorGap);
        var hasIndicator = ShowActiveIndicator || CapsuleBreadcrumbLayout.IsBorderless(ChipShape);
        var chipH = hasIndicator ? naturalH + indicatorGap + indicatorT : naturalH;
        chip.MinimumHeightRequest = naturalH;
        chip.HeightRequest = chipH;

        var (leftEdge, rightEdge) = CapsuleBreadcrumbLayout.ResolveChipEdges(
            index, count, withSeparator, ItemSpacing, ChipShape, FirstEdgeStyle, LastEdgeStyle);

        var skew = leftEdge == CapsuleEdgeStyle.Skew || rightEdge == CapsuleEdgeStyle.Skew
            ? Math.Max(0d, ChipSkew)
            : 0d;
        var contentPad = new Thickness(
            pad.Left + (leftEdge == CapsuleEdgeStyle.Skew ? skew * 0.5 : 0d),
            pad.Top,
            rightPad + (rightEdge == CapsuleEdgeStyle.Skew ? skew * 0.5 : 0d),
            pad.Bottom);

        var activeBg = ThemeColors.Get("AccentLight", Color.FromArgb("#DBEAFE"));
        var hoverBg = ThemeColors.Get("ControlFillHover", Color.FromArgb("#0A000000"));
        var accent = ThemeColors.Get("Accent", Colors.DodgerBlue);
        var idleStroke = ThemeColors.Get("ControlStroke", Color.FromArgb("#D1D5DB"));

        // 背景图作为独立层铺在背景色之上。
        Action<Color?, Color?> paint;
        Polygon? shape = null;
        Image? backdrop = null;

        Brush? Wrap(Color? color) => color is null ? null : new SolidColorBrush(color);

        var radius = Math.Max(0d, ChipCornerRadius);

        // 无边框模式：不画外形 / 描边 / 激活底色，只留文字；悬停给一层很浅的圆角底。
        var borderless = CapsuleBreadcrumbLayout.IsBorderless(ChipShape);

        if (borderless)
        {
            // 外壳不再按圆角裁剪，避免把悬停底色裁成胶囊形。
            chip.StrokeShape = null;
            var sheet = new Border
            {
                StrokeThickness = 0,
                Stroke = Brush.Transparent,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(Math.Max(0d, ChipCornerRadius)) },
                BackgroundColor = Colors.Transparent,
                VerticalOptions = LayoutOptions.Start,
                HeightRequest = naturalH
            };
            inner.Children.Add(sheet);
            paint = (fill, _) => sheet.BackgroundColor = fill ?? Colors.Transparent;
        }
        else if (skew > 0d)
        {
            // 存在斜切边：外壳 Border 的圆角矩形会把尖角裁平，撤掉 StrokeShape，外形交给 Polygon。
            chip.StrokeShape = null;

            shape = new Polygon
            {
                StrokeThickness = 1,
                Fill = Brush.Transparent,
                Stroke = Brush.Transparent,
                VerticalOptions = LayoutOptions.Start
            };
            inner.Children.Add(shape);
            paint = (fill, stroke) =>
            {
                shape.Fill = Wrap(fill) ?? Brush.Transparent;
                shape.Stroke = Wrap(stroke) ?? Brush.Transparent;
            };
        }
        else
        {
            // 无斜切：原生圆角矩形，四角半径按左右边缘样式分别计算（零间距贴合时内侧为直角）。
            var (tl, tr, br, bl) = CapsuleBreadcrumbLayout.ResolveCornerRadii(leftEdge, rightEdge, radius);
            // 外壳也要按同半径裁剪：背景图铺满时不能溢到圆角外，且内侧直角不能被旧圆角裁掉。
            chip.StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(tl, tr, br, bl) };
            var border = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(tl, tr, br, bl) },
                StrokeThickness = 1,
                BackgroundColor = Colors.Transparent,
                Stroke = Brush.Transparent,
                VerticalOptions = LayoutOptions.Start,
                HeightRequest = naturalH
            };
            inner.Children.Add(border);
            paint = (fill, stroke) =>
            {
                border.Background = Wrap(fill);
                border.Stroke = Wrap(stroke) ?? Brush.Transparent;
            };
        }

        if (ChipBackgroundImage is not null)
        {
            backdrop = new Image
            {
                Source = ChipBackgroundImage,
                Aspect = Aspect.Fill,
                VerticalOptions = LayoutOptions.Start,
                InputTransparent = true
            };
            inner.Children.Add(backdrop);
        }

        var content = new Border
        {
            Padding = contentPad,
            BackgroundColor = Colors.Transparent,
            // 同 chip：显式透明描边，避免平台退回默认主题描边画出矩形。
            StrokeThickness = 0,
            Stroke = Brush.Transparent,
            HorizontalOptions = LayoutOptions.Center,
            // 文字固定在胶囊主体内居中，绝不随底部标识空间增长而下移。
            VerticalOptions = LayoutOptions.Start,
            HeightRequest = naturalH,
            Content = row
        };
        // 最小宽度落在内容层：形状/描边按 content 实测尺寸生成，加在外壳上会与形状错位。
        if (ChipWidth <= 0 && ChipWidthChars > 0)
            content.MinimumWidthRequest =
                CapsuleBreadcrumbLayout.ResolveChipMinWidth(ChipWidthChars, pad.Left, rightPad);
        inner.Children.Add(content);

        BoxView? indicator = null;
        if ((ShowActiveIndicator || CapsuleBreadcrumbLayout.IsBorderless(ChipShape)) && seg.IsActive)
        {
            indicator = new BoxView
            {
                Color = ActiveIndicatorColor ?? accent,
                HeightRequest = indicatorT,
                WidthRequest = ActiveIndicatorWidth > 0 ? ActiveIndicatorWidth : 24,
                HorizontalOptions = LayoutOptions.Center,
                // 线贴在预留区最底：线顶与胶囊主体底边相隔 ActiveIndicatorGap。
                VerticalOptions = LayoutOptions.End,
                InputTransparent = true
            };
            inner.Children.Add(indicator);
        }

        if (shape is not null || indicator is not null)
        {
            // 几何按内容实际尺寸算：chip 可能被父容器拉伸，不能直接用 inner.Width。
            var lastW = -1d;
            var lastH = -1d;

            void SyncShape()
            {
                // content 的 Padding 已计入其 Width/Height，不能再补 contentPad，否则宽度双计、形状溢出错位。
                var w = ChipWidth > 0 ? inner.Width : content.Width;
                var h = content.Height;
                if (w <= 0 || h <= 0)
                    return;

                if (indicator is not null && ActiveIndicatorWidth <= 0)
                    // 无边框模式没有外形界定宽度，短线取整块宽（与按钮同宽），否则取 40%。
                    indicator.WidthRequest = borderless ? w : Math.Max(8d, w * 0.4d);

                if (shape is null) return;
                if (Math.Abs(w - lastW) < 0.1 && Math.Abs(h - lastH) < 0.1)
                    return;

                lastW = w;
                lastH = h;

                var pts = new PointCollection();
                var list = new List<Point>();
                // 内缩 0.5px：描边以点为中心，若点落在元素边界上会被平台裁掉一半，四条边看起来时有时无。
                foreach (var (x, y) in CapsuleBreadcrumbLayout.BuildChipPolygon(
                             w - 1, h - 1, leftEdge, rightEdge, radius, skew))
                {
                    var p = new Point(x + 0.5, y + 0.5);
                    pts.Add(p);
                    list.Add(p);
                }
                shape.Points = pts;
                if (backdrop is not null)
                {
                    backdrop.WidthRequest = w;
                    backdrop.HeightRequest = h;
                    backdrop.Clip = ToGeometry(list);
                }
            }

            content.SizeChanged += (_, _) => SyncShape();
            inner.SizeChanged += (_, _) => SyncShape();
        }

        // 贴合（无分隔符 + 间距 0）时激活块不画强调色描边：整条保持一体，只靠底色 + 底部标识线区分。
        var glued = !withSeparator && ItemSpacing <= 0.01d;
        Color? idleEdge = ShowIdleStroke ? idleStroke : null;
        void PaintActive()
        {
            // 无边框：激活只靠文字强调色 + 底部短线，不填充底色。
            if (borderless) { paint(null, null); return; }
            paint(activeBg, glued ? idleStroke : accent);
        }

        void PaintIdle()
        {
            if (borderless) { paint(null, null); return; }
            paint(null, idleEdge);
        }

        void PaintHover()
        {
            if (borderless) { paint(hoverBg, null); return; }
            paint(hoverBg, idleEdge);
        }

        if (seg.IsActive)
            PaintActive();
        else
            PaintIdle();

        if (seg.ShowClose)
        {
            var closeIcon = new SymbolIcon(Symbol.Close)
            {
                IconSize = 10,
                Foreground = ThemeColors.Get("TextSecondary", Colors.Gray),
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            var close = new Border
            {
                WidthRequest = 18,
                HeightRequest = 18,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 4 },
                BackgroundColor = Colors.Transparent,
                VerticalOptions = LayoutOptions.Center,
                Content = closeIcon
            };
            var closeTap = new TapGestureRecognizer();
            closeTap.Tapped += (_, _) =>
                SegmentCloseClicked?.Invoke(this, new CapsuleBreadcrumbSegmentEventArgs(seg));
            close.GestureRecognizers.Add(closeTap);
            ListRowChrome.WireHover(close, () =>
            {
                var hovered = ListRowChrome.GetIsHovered(close);
                close.BackgroundColor = hovered
                    ? ThemeColors.Get("AccentLight", Color.FromArgb("#DBEAFE"))
                    : Colors.Transparent;
                closeIcon.Foreground = hovered
                    ? ThemeColors.Get("Accent", Colors.DodgerBlue)
                    : ThemeColors.Get("TextSecondary", Colors.Gray);
            });
            ToolTipProperties.SetText(close, "关闭");
            row.Children.Add(close);
        }

        if (seg.IsClickable)
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (!seg.IsActive)
                    NavigateTo(seg);
                SegmentClicked?.Invoke(this, new CapsuleBreadcrumbSegmentEventArgs(seg));
            };
            chip.GestureRecognizers.Add(tap);
            ListRowChrome.WireHover(chip, () =>
            {
                if (seg.IsActive)
                {
                    PaintActive();
                    return;
                }
                if (ListRowChrome.GetIsHovered(chip))
                    PaintHover();
                else
                    PaintIdle();
            });
        }

        return chip;
    }

    /// <summary>把多边形顶点转成可用于 <c>Image.Clip</c> 的几何。</summary>
    private static Geometry ToGeometry(IReadOnlyList<Point> points)
    {
        var figure = new PathFigure
        {
            StartPoint = points[0],
            IsClosed = true,
            IsFilled = true
        };
        for (var i = 1; i < points.Count; i++)
            figure.Segments.Add(new LineSegment { Point = points[i] });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
