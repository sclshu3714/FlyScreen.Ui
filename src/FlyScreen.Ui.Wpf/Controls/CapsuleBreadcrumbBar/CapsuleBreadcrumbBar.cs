using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 胶囊段面包屑导航：胶囊芯片 + 可配置分隔符，激活态强调色。
/// 点击可点击段只切换激活焦点（类似步骤条），不移除其它胶囊。
/// </summary>
[TemplatePart(Name = "PART_Host", Type = typeof(Panel))]
public class CapsuleBreadcrumbBar : Control
{
    private Panel? _host;
    private bool _suppressRebuild;

    static CapsuleBreadcrumbBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CapsuleBreadcrumbBar),
            new FrameworkPropertyMetadata(typeof(CapsuleBreadcrumbBar)));
    }

    public CapsuleBreadcrumbBar()
    {
        Items = new ObservableCollection<CapsuleBreadcrumbSegment>();
        Items.CollectionChanged += OnItemsChanged;
    }

    public ObservableCollection<CapsuleBreadcrumbSegment> Items { get; }

    #region 外观属性

    /// <summary>分隔符样式；None 时不画分隔符，改用 <see cref="ItemSpacing"/> 作为胶囊间隔。</summary>
    public static readonly DependencyProperty SeparatorProperty = DependencyProperty.Register(
        nameof(Separator), typeof(CapsuleSeparatorStyle), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleSeparatorStyle.Right, OnVisualChanged));

    /// <summary>自定义分隔文本（<see cref="CapsuleSeparatorStyle.Custom"/> 时生效）。</summary>
    public static readonly DependencyProperty SeparatorTextProperty = DependencyProperty.Register(
        nameof(SeparatorText), typeof(string), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(null, OnVisualChanged));

    /// <summary>胶囊与分隔符之间的间距（单侧）。</summary>
    public static readonly DependencyProperty SeparatorSpacingProperty = DependencyProperty.Register(
        nameof(SeparatorSpacing), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleBreadcrumbLayout.DefaultSeparatorSpacing, OnVisualChanged));

    /// <summary>无分隔符时胶囊之间的间距。</summary>
    public static readonly DependencyProperty ItemSpacingProperty = DependencyProperty.Register(
        nameof(ItemSpacing), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleBreadcrumbLayout.DefaultItemSpacing, OnVisualChanged));

    /// <summary>胶囊外形：圆角胶囊 / 平行四边形。</summary>
    public static readonly DependencyProperty ChipShapeProperty = DependencyProperty.Register(
        nameof(ChipShape), typeof(CapsuleChipShape), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleChipShape.Capsule, OnVisualChanged));

    /// <summary>平行四边形水平斜量（像素）。</summary>
    public static readonly DependencyProperty ChipSkewProperty = DependencyProperty.Register(
        nameof(ChipSkew), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleBreadcrumbLayout.DefaultChipSkew, OnVisualChanged));

    /// <summary>胶囊固定宽度；0 表示按内容自适应。</summary>
    public static readonly DependencyProperty ChipWidthProperty = DependencyProperty.Register(
        nameof(ChipWidth), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(0d, OnVisualChanged));

    /// <summary>胶囊最小宽度按「字数」换算（0 表示关闭）；内容更长时仍按自然宽度撑开。</summary>
    public static readonly DependencyProperty ChipWidthCharsProperty = DependencyProperty.Register(
        nameof(ChipWidthChars), typeof(int), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(0, OnVisualChanged));

    /// <summary>未激活胶囊是否显示描边；false 时默认态只有文字。</summary>
    public static readonly DependencyProperty ShowIdleStrokeProperty = DependencyProperty.Register(
        nameof(ShowIdleStroke), typeof(bool), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(true, OnVisualChanged));

    /// <summary>胶囊内边距。</summary>
    public static readonly DependencyProperty ChipPaddingProperty = DependencyProperty.Register(
        nameof(ChipPadding), typeof(Thickness), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(new Thickness(12, 5, 12, 5), OnVisualChanged));

    /// <summary>胶囊背景图片（可选，铺满胶囊内部）。</summary>
    public static readonly DependencyProperty ChipBackgroundImageProperty = DependencyProperty.Register(
        nameof(ChipBackgroundImage), typeof(ImageSource), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(null, OnVisualChanged));

    /// <summary>胶囊圆角半径（圆角外形时生效）。</summary>
    public static readonly DependencyProperty ChipCornerRadiusProperty = DependencyProperty.Register(
        nameof(ChipCornerRadius), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleBreadcrumbLayout.DefaultCornerRadius, OnVisualChanged));

    /// <summary>最左胶囊的左边缘样式；null 时沿用 <see cref="ChipShape"/>。</summary>
    public static readonly DependencyProperty FirstEdgeStyleProperty = DependencyProperty.Register(
        nameof(FirstEdgeStyle), typeof(CapsuleEdgeStyle?), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(null, OnVisualChanged));

    /// <summary>最右胶囊的右边缘样式；null 时沿用 <see cref="ChipShape"/>。</summary>
    public static readonly DependencyProperty LastEdgeStyleProperty = DependencyProperty.Register(
        nameof(LastEdgeStyle), typeof(CapsuleEdgeStyle?), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(null, OnVisualChanged));

    /// <summary>激活胶囊底部是否显示标识短线。</summary>
    public static readonly DependencyProperty ShowActiveIndicatorProperty = DependencyProperty.Register(
        nameof(ShowActiveIndicator), typeof(bool), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(false, OnVisualChanged));

    /// <summary>激活标识短线粗细。</summary>
    public static readonly DependencyProperty ActiveIndicatorThicknessProperty = DependencyProperty.Register(
        nameof(ActiveIndicatorThickness), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleBreadcrumbLayout.DefaultActiveIndicatorThickness, OnVisualChanged));

    /// <summary>激活标识短线宽度；0 表示取胶囊宽度的 40%。</summary>
    public static readonly DependencyProperty ActiveIndicatorWidthProperty = DependencyProperty.Register(
        nameof(ActiveIndicatorWidth), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(0d, OnVisualChanged));

    /// <summary>激活标识短线画刷；null 表示使用强调色。</summary>
    public static readonly DependencyProperty ActiveIndicatorBrushProperty = DependencyProperty.Register(
        nameof(ActiveIndicatorBrush), typeof(Brush), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(null, OnVisualChanged));

    /// <summary>激活标识短线距胶囊底边的距离（即与文字的视觉间距）；调大时胶囊整体变高，不裁内容。</summary>
    public static readonly DependencyProperty ActiveIndicatorGapProperty = DependencyProperty.Register(
        nameof(ActiveIndicatorGap), typeof(double), typeof(CapsuleBreadcrumbBar),
        new FrameworkPropertyMetadata(CapsuleBreadcrumbLayout.DefaultActiveIndicatorGap, OnVisualChanged));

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

    public Brush? ActiveIndicatorBrush
    {
        get => (Brush?)GetValue(ActiveIndicatorBrushProperty);
        set => SetValue(ActiveIndicatorBrushProperty, value);
    }

    public double ActiveIndicatorGap
    {
        get => (double)GetValue(ActiveIndicatorGapProperty);
        set => SetValue(ActiveIndicatorGapProperty, value);
    }

    #endregion

    public static readonly RoutedEvent SegmentClickedEvent =
        EventManager.RegisterRoutedEvent(nameof(SegmentClicked), RoutingStrategy.Bubble,
            typeof(EventHandler<CapsuleBreadcrumbSegmentEventArgs>), typeof(CapsuleBreadcrumbBar));

    public static readonly RoutedEvent SegmentCloseClickedEvent =
        EventManager.RegisterRoutedEvent(nameof(SegmentCloseClicked), RoutingStrategy.Bubble,
            typeof(EventHandler<CapsuleBreadcrumbSegmentEventArgs>), typeof(CapsuleBreadcrumbBar));

    public event EventHandler<CapsuleBreadcrumbSegmentEventArgs> SegmentClicked
    {
        add => AddHandler(SegmentClickedEvent, value);
        remove => RemoveHandler(SegmentClickedEvent, value);
    }

    public event EventHandler<CapsuleBreadcrumbSegmentEventArgs> SegmentCloseClicked
    {
        add => AddHandler(SegmentCloseClickedEvent, value);
        remove => RemoveHandler(SegmentCloseClickedEvent, value);
    }

    /// <summary>批量替换项（对齐旧 <c>FlyBreadcrumbBar.SetItems</c>）。</summary>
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

    /// <summary>切换激活胶囊（步骤焦点）；保留全部项，不截断。</summary>
    public void NavigateTo(CapsuleBreadcrumbSegment segment)
    {
        if (!Items.Contains(segment)) return;
        if (segment.IsActive) return;

        foreach (var item in Items)
            item.IsActive = ReferenceEquals(item, segment);
        Rebuild();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _host = GetTemplateChild("PART_Host") as Panel;
        Rebuild();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_suppressRebuild) return;
        Rebuild();
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((CapsuleBreadcrumbBar)d).Rebuild();

    private void Rebuild()
    {
        if (_host is null) return;
        _host.Children.Clear();

        var withSeparator = Separator != CapsuleSeparatorStyle.None;
        for (var i = 0; i < Items.Count; i++)
        {
            if (i > 0 && withSeparator)
                _host.Children.Add(CreateSeparator());
            _host.Children.Add(CreateChip(Items[i], i, Items.Count, withSeparator,
                i > 0 && !withSeparator ? ItemSpacing : 0d));
        }
    }

    private FrameworkElement CreateSeparator()
    {
        var text = CapsuleBreadcrumbLayout.ResolveSeparatorText(Separator, SeparatorText);
        return new TextBlock
        {
            Text = text,
            FontSize = 11,
            Margin = new Thickness(SeparatorSpacing, 0, SeparatorSpacing, 0),
            Opacity = 0.75,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            Foreground = TryBrush("TextSecondaryBrush", Colors.Gray)
        };
    }

    private FrameworkElement CreateChip(CapsuleBreadcrumbSegment seg, int index, int count,
        bool withSeparator, double leftGap = 0d)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            // 内容层被 ChipWidthChars 撑宽时必须整体居中，否则文字偏在左侧（垂直已由 Center 居中）。
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var label = new TextBlock
        {
            Text = seg.Title,
            FontSize = 13,
            FontWeight = seg.IsActive ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = seg.IsActive
                ? TryBrush("AccentBrush", Color.FromRgb(0x25, 0x63, 0xEB))
                : TryBrush("TextPrimaryBrush", Color.FromRgb(0x11, 0x18, 0x27)),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = seg.ShowClose ? new Thickness(0, 0, 4, 0) : new Thickness(0)
        };
        row.Children.Add(label);

        var activeBg = TryBrush("AccentLightBrush", Color.FromRgb(0xDB, 0xEA, 0xFE));
        var hoverBg = TryBrush("ControlFillHoverBrush", Color.FromRgb(0xEF, 0xF6, 0xFF));
        var accent = TryBrush("AccentBrush", Color.FromRgb(0x25, 0x63, 0xEB));
        var idleStroke = TryBrush("ControlStrokeBrush", Color.FromRgb(0xD1, 0xD5, 0xDB));

        var pad = ChipPadding;
        var rightPad = seg.ShowClose ? 6d : pad.Right;

        var (leftEdge, rightEdge) = CapsuleBreadcrumbLayout.ResolveChipEdges(
            index, count, withSeparator, ItemSpacing, ChipShape, FirstEdgeStyle, LastEdgeStyle);

        var skew = leftEdge == CapsuleEdgeStyle.Skew || rightEdge == CapsuleEdgeStyle.Skew
            ? Math.Max(0d, ChipSkew)
            : 0d;

        // 胶囊主体的自然高度（背景、文字、描边都在这一层内，永远不随 ActiveIndicatorGap 变化）。
        var naturalH = Math.Max(28d, pad.Top + pad.Bottom + 19d);
        // 需要底部标识线的模式：线画在胶囊主体下方的预留空间里，
        // 间隔 = ActiveIndicatorGap，线厚 = ActiveIndicatorThickness，文字位置始终不变。
        var indicatorT = Math.Max(1d, ActiveIndicatorThickness);
        var indicatorGap = Math.Max(0d, ActiveIndicatorGap);
        var hasIndicator = ShowActiveIndicator || CapsuleBreadcrumbLayout.IsBorderless(ChipShape);
        var chipH = hasIndicator ? naturalH + indicatorGap + indicatorT : naturalH;

        var contentPad = new Thickness(
            pad.Left + (leftEdge == CapsuleEdgeStyle.Skew ? skew * 0.5 : 0d),
            pad.Top,
            rightPad + (rightEdge == CapsuleEdgeStyle.Skew ? skew * 0.5 : 0d),
            pad.Bottom);

        var chip = new Grid
        {
            MinHeight = naturalH,
            // 固定统一高度：激活项是半粗体，不固定时逐个胶囊高度会差 2~3px，贴合时更明显。
            Height = chipH,
            Margin = new Thickness(leftGap, 0, 0, 0),
            Cursor = seg.IsClickable ? Cursors.Hand : Cursors.Arrow,
            Tag = seg,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (ChipWidth > 0)
            chip.Width = ChipWidth;

        // 背景层：圆角胶囊用 Border，平行四边形用 Path（同一套填充/描边语义）。
        // 背景图作为画刷铺进背景层，圆角 / 斜角自然裁剪，不需要额外的 Image 视图。
        Action<Brush?, Brush?> paint;
        Path? shape = null;

        Brush? Wrap(Brush? color) =>
            ChipBackgroundImage is null ? color : new ImageBrush(ChipBackgroundImage) { Stretch = Stretch.Fill };

        // 无边框模式：不画外形 / 描边 / 激活底色，只留文字；悬停给一层很浅的圆角底。
        var borderless = CapsuleBreadcrumbLayout.IsBorderless(ChipShape);

        if (borderless)
        {
            var sheet = new Border
            {
                CornerRadius = new CornerRadius(Math.Max(0d, ChipCornerRadius)),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                SnapsToDevicePixels = true,
                VerticalAlignment = VerticalAlignment.Top,
                Height = naturalH
            };
            chip.Children.Add(sheet);
            paint = (bg, _) => sheet.Background = bg ?? Brushes.Transparent;
        }
        else if (skew > 0d)
        {
            shape = new Path
            {
                StrokeThickness = 1,
                SnapsToDevicePixels = true,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false
            };
            chip.Children.Add(shape);
            paint = (bg, stroke) =>
            {
                shape.Fill = Wrap(bg);
                shape.Stroke = stroke;
            };
        }
        else
        {
            // 四角半径按左右边缘样式分别计算：零间距贴合时内侧为直角。
            var (tl, tr, br, bl) = CapsuleBreadcrumbLayout.ResolveCornerRadii(leftEdge, rightEdge, ChipCornerRadius);
            var shell = new Border
            {
                CornerRadius = new CornerRadius(tl, tr, br, bl),
                BorderThickness = new Thickness(1),
                SnapsToDevicePixels = true,
                VerticalAlignment = VerticalAlignment.Top,
                Height = naturalH
            };
            chip.Children.Add(shell);
            paint = (bg, stroke) =>
            {
                shell.Background = Wrap(bg);
                shell.BorderBrush = stroke;
            };
        }

        var content = new Border
        {
            Padding = contentPad,
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center,
            // 文字固定在胶囊主体内居中，绝不随底部标识空间增长而下移。
            VerticalAlignment = VerticalAlignment.Top,
            Height = naturalH,
            Child = row
        };
        // 最小宽度落在内容层：形状/描边按 content 实测尺寸生成，加在外壳上会与形状错位。
        if (ChipWidth <= 0 && ChipWidthChars > 0)
            content.MinWidth = CapsuleBreadcrumbLayout.ResolveChipMinWidth(ChipWidthChars, pad.Left, rightPad);
        chip.Children.Add(content);

        Rectangle? indicator = null;
        if ((ShowActiveIndicator || CapsuleBreadcrumbLayout.IsBorderless(ChipShape)) && seg.IsActive)
        {
            indicator = new Rectangle
            {
                Height = indicatorT,
                Width = ActiveIndicatorWidth > 0 ? ActiveIndicatorWidth : 24d,
                Fill = ActiveIndicatorBrush ?? accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                // 线贴在预留区最底：线顶与胶囊主体底边相隔 ActiveIndicatorGap。
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false
            };
            chip.Children.Add(indicator);
        }

        if (shape is not null || indicator is not null)
        {
            // 几何按内容实际尺寸算：chip 在水平布局里可能被拉伸，不能直接用 chip.ActualWidth。
            var lastW = -1d;
            var lastH = -1d;

            void SyncShape()
            {
                // content 的 Padding 已计入其 ActualWidth/ActualHeight，不能再补 contentPad，否则宽度双计、形状溢出错位。
                var w = ChipWidth > 0 ? chip.ActualWidth : content.ActualWidth;
                var h = content.ActualHeight;
                if (w <= 0 || h <= 0)
                    return;

                if (indicator is not null && ActiveIndicatorWidth <= 0)
                    // 无边框模式没有外形界定宽度，短线取整块宽（与按钮同宽），否则取 40%。
                    indicator.Width = borderless ? w : Math.Max(8d, w * 0.4d);

                if (shape is null) return;
                if (Math.Abs(w - lastW) < 0.1 && Math.Abs(h - lastH) < 0.1)
                    return;

                lastW = w;
                lastH = h;
                shape.Width = w;
                shape.Height = h;

                var pts = CapsuleBreadcrumbLayout.BuildChipPolygon(
                    w, h, leftEdge, rightEdge, ChipCornerRadius, skew);
                var geo = new StreamGeometry();
                using (var ctx = geo.Open())
                {
                    ctx.BeginFigure(new Point(pts[0].X, pts[0].Y), true, true);
                    for (var k = 1; k < pts.Count; k++)
                        ctx.LineTo(new Point(pts[k].X, pts[k].Y), true, false);
                }
                geo.Freeze();
                shape.Data = geo;
            }

            content.SizeChanged += (_, _) => SyncShape();
            chip.SizeChanged += (_, _) => SyncShape();
            chip.LayoutUpdated += (_, _) => SyncShape();
        }

        // 贴合（无分隔符 + 间距 0）时激活块不画强调色描边：整条保持一体，只靠底色 + 底部标识线区分。
        var glued = !withSeparator && ItemSpacing <= 0.01d;
        var idleEdge = ShowIdleStroke ? idleStroke : Brushes.Transparent;
        void PaintActive()
        {
            // 无边框：激活只靠文字强调色 + 底部短线，不填充底色。
            if (borderless) { paint(null, null); return; }
            paint(activeBg, glued ? idleStroke : accent);
        }

        void PaintIdle()
        {
            if (borderless) { paint(null, null); return; }
            paint(Brushes.Transparent, idleEdge);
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
                FontSize = 10,
                Foreground = TryBrush("TextSecondaryBrush", Colors.Gray),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            var close = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(4),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Child = closeIcon,
                Tag = "crumb-close",
                ToolTip = "关闭",
                VerticalAlignment = VerticalAlignment.Center
            };
            close.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                RaiseEvent(new CapsuleBreadcrumbSegmentEventArgs(SegmentCloseClickedEvent, this, seg));
            };
            close.MouseEnter += (_, _) =>
            {
                close.Background = activeBg;
                closeIcon.Foreground = accent;
            };
            close.MouseLeave += (_, _) =>
            {
                close.Background = Brushes.Transparent;
                closeIcon.Foreground = TryBrush("TextSecondaryBrush", Colors.Gray);
            };
            row.Children.Add(close);
        }

        if (seg.IsClickable)
        {
            chip.MouseLeftButtonUp += (_, e) =>
            {
                if (IsCloseHit(e.OriginalSource as DependencyObject))
                    return;
                if (!seg.IsActive)
                    NavigateTo(seg);
                RaiseEvent(new CapsuleBreadcrumbSegmentEventArgs(SegmentClickedEvent, this, seg));
                e.Handled = true;
            };
            chip.MouseEnter += (_, _) =>
            {
                if (seg.IsActive) return;
                PaintHover();
            };
            chip.MouseLeave += (_, _) =>
            {
                if (seg.IsActive)
                    PaintActive();
                else
                    PaintIdle();
            };
        }

        return chip;
    }

    private static bool IsCloseHit(DependencyObject? d)
    {
        while (d is not null)
        {
            if (d is FrameworkElement { Tag: "crumb-close" })
                return true;
            d = VisualTreeHelper.GetParent(d);
        }
        return false;
    }

    private Brush TryBrush(string key, Color fallback)
    {
        if (TryFindResource(key) is Brush b)
            return b;
        return new SolidColorBrush(fallback);
    }
}

public sealed class CapsuleBreadcrumbSegmentEventArgs : RoutedEventArgs
{
    public CapsuleBreadcrumbSegmentEventArgs(RoutedEvent routedEvent, object source, CapsuleBreadcrumbSegment segment)
        : base(routedEvent, source) => Segment = segment;

    public CapsuleBreadcrumbSegment Segment { get; }
}
