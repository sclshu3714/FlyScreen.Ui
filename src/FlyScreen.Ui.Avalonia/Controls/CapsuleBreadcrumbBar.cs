using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Navigation;

namespace FlyScreen.Ui.Avalonia.Controls;

public sealed class CapsuleBreadcrumbSegmentEventArgs : EventArgs
{
    public CapsuleBreadcrumbSegmentEventArgs(CapsuleBreadcrumbSegment segment) => Segment = segment;
    public CapsuleBreadcrumbSegment Segment { get; }
}

/// <summary>
/// 胶囊段面包屑（对标 WPF）：胶囊芯片 + Chevron 分隔；激活态 AccentLight / Accent；可 ShowClose。
/// 点击可点击段只切换激活焦点（类似步骤条），不移除其它胶囊。
/// </summary>
public class CapsuleBreadcrumbBar : StackPanel
{
    private bool _suppressRebuild;

    public ObservableCollection<CapsuleBreadcrumbSegment> Items { get; } = new();
    public event EventHandler<CapsuleBreadcrumbSegmentEventArgs>? SegmentClicked;
    public event EventHandler<CapsuleBreadcrumbSegmentEventArgs>? SegmentCloseClicked;

    #region 外观属性

    /// <summary>分隔符样式；None 时不画分隔符，改用 <see cref="ItemSpacing"/> 作为胶囊间隔。</summary>
    public static readonly StyledProperty<CapsuleSeparatorStyle> SeparatorProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, CapsuleSeparatorStyle>(
            nameof(Separator), CapsuleSeparatorStyle.Right);

    /// <summary>自定义分隔文本（<see cref="CapsuleSeparatorStyle.Custom"/> 时生效）。</summary>
    public static readonly StyledProperty<string?> SeparatorTextProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, string?>(nameof(SeparatorText));

    /// <summary>胶囊与分隔符之间的间距（单侧）。</summary>
    public static readonly StyledProperty<double> SeparatorSpacingProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(
            nameof(SeparatorSpacing), CapsuleBreadcrumbLayout.DefaultSeparatorSpacing);

    /// <summary>无分隔符时胶囊之间的间距。</summary>
    public static readonly StyledProperty<double> ItemSpacingProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(
            nameof(ItemSpacing), CapsuleBreadcrumbLayout.DefaultItemSpacing);

    /// <summary>胶囊外形：圆角胶囊 / 平行四边形。</summary>
    public static readonly StyledProperty<CapsuleChipShape> ChipShapeProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, CapsuleChipShape>(
            nameof(ChipShape), CapsuleChipShape.Capsule);

    /// <summary>平行四边形水平斜量（像素）。</summary>
    public static readonly StyledProperty<double> ChipSkewProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(
            nameof(ChipSkew), CapsuleBreadcrumbLayout.DefaultChipSkew);

    /// <summary>胶囊固定宽度；0 表示按内容自适应。</summary>
    public static readonly StyledProperty<double> ChipWidthProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(nameof(ChipWidth));

    /// <summary>胶囊最小宽度按「字数」换算（0 表示关闭）；内容更长时仍按自然宽度撑开。</summary>
    public static readonly StyledProperty<int> ChipWidthCharsProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, int>(nameof(ChipWidthChars));

    /// <summary>未激活胶囊是否显示描边；false 时默认态只有文字。</summary>
    public static readonly StyledProperty<bool> ShowIdleStrokeProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, bool>(nameof(ShowIdleStroke), true);

    /// <summary>胶囊内边距。</summary>
    public static readonly StyledProperty<Thickness> ChipPaddingProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, Thickness>(
            nameof(ChipPadding), new Thickness(12, 5, 12, 5));

    /// <summary>胶囊背景图片（可选，铺满胶囊内部）。</summary>
    public static readonly StyledProperty<IImage?> ChipBackgroundImageProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, IImage?>(nameof(ChipBackgroundImage));

    /// <summary>胶囊圆角半径（圆角外形时生效）。</summary>
    public static readonly StyledProperty<double> ChipCornerRadiusProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(
            nameof(ChipCornerRadius), CapsuleBreadcrumbLayout.DefaultCornerRadius);

    /// <summary>最左胶囊的左边缘样式；null 时沿用 <see cref="ChipShape"/>。</summary>
    public static readonly StyledProperty<CapsuleEdgeStyle?> FirstEdgeStyleProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, CapsuleEdgeStyle?>(nameof(FirstEdgeStyle));

    /// <summary>最右胶囊的右边缘样式；null 时沿用 <see cref="ChipShape"/>。</summary>
    public static readonly StyledProperty<CapsuleEdgeStyle?> LastEdgeStyleProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, CapsuleEdgeStyle?>(nameof(LastEdgeStyle));

    /// <summary>激活胶囊底部是否显示标识短线。</summary>
    public static readonly StyledProperty<bool> ShowActiveIndicatorProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, bool>(nameof(ShowActiveIndicator));

    /// <summary>激活标识短线粗细。</summary>
    public static readonly StyledProperty<double> ActiveIndicatorThicknessProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(
            nameof(ActiveIndicatorThickness), CapsuleBreadcrumbLayout.DefaultActiveIndicatorThickness);

    /// <summary>激活标识短线宽度；0 表示取胶囊宽度的 40%。</summary>
    public static readonly StyledProperty<double> ActiveIndicatorWidthProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(nameof(ActiveIndicatorWidth));

    /// <summary>激活标识短线画刷；null 表示使用强调色。</summary>
    public static readonly StyledProperty<IBrush?> ActiveIndicatorBrushProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, IBrush?>(nameof(ActiveIndicatorBrush));

    /// <summary>激活标识短线距胶囊底边的距离（即与文字的视觉间距）；调大时胶囊整体变高，不裁内容。</summary>
    public static readonly StyledProperty<double> ActiveIndicatorGapProperty =
        AvaloniaProperty.Register<CapsuleBreadcrumbBar, double>(
            nameof(ActiveIndicatorGap), CapsuleBreadcrumbLayout.DefaultActiveIndicatorGap);

    public CapsuleSeparatorStyle Separator
    {
        get => GetValue(SeparatorProperty);
        set => SetValue(SeparatorProperty, value);
    }

    public string? SeparatorText
    {
        get => GetValue(SeparatorTextProperty);
        set => SetValue(SeparatorTextProperty, value);
    }

    public double SeparatorSpacing
    {
        get => GetValue(SeparatorSpacingProperty);
        set => SetValue(SeparatorSpacingProperty, value);
    }

    public double ItemSpacing
    {
        get => GetValue(ItemSpacingProperty);
        set => SetValue(ItemSpacingProperty, value);
    }

    public CapsuleChipShape ChipShape
    {
        get => GetValue(ChipShapeProperty);
        set => SetValue(ChipShapeProperty, value);
    }

    public double ChipSkew
    {
        get => GetValue(ChipSkewProperty);
        set => SetValue(ChipSkewProperty, value);
    }

    public double ChipWidth
    {
        get => GetValue(ChipWidthProperty);
        set => SetValue(ChipWidthProperty, value);
    }

    public int ChipWidthChars
    {
        get => GetValue(ChipWidthCharsProperty);
        set => SetValue(ChipWidthCharsProperty, value);
    }

    public bool ShowIdleStroke
    {
        get => GetValue(ShowIdleStrokeProperty);
        set => SetValue(ShowIdleStrokeProperty, value);
    }

    public Thickness ChipPadding
    {
        get => GetValue(ChipPaddingProperty);
        set => SetValue(ChipPaddingProperty, value);
    }

    public IImage? ChipBackgroundImage
    {
        get => GetValue(ChipBackgroundImageProperty);
        set => SetValue(ChipBackgroundImageProperty, value);
    }

    public double ChipCornerRadius
    {
        get => GetValue(ChipCornerRadiusProperty);
        set => SetValue(ChipCornerRadiusProperty, value);
    }

    public CapsuleEdgeStyle? FirstEdgeStyle
    {
        get => GetValue(FirstEdgeStyleProperty);
        set => SetValue(FirstEdgeStyleProperty, value);
    }

    public CapsuleEdgeStyle? LastEdgeStyle
    {
        get => GetValue(LastEdgeStyleProperty);
        set => SetValue(LastEdgeStyleProperty, value);
    }

    public bool ShowActiveIndicator
    {
        get => GetValue(ShowActiveIndicatorProperty);
        set => SetValue(ShowActiveIndicatorProperty, value);
    }

    public double ActiveIndicatorThickness
    {
        get => GetValue(ActiveIndicatorThicknessProperty);
        set => SetValue(ActiveIndicatorThicknessProperty, value);
    }

    public double ActiveIndicatorWidth
    {
        get => GetValue(ActiveIndicatorWidthProperty);
        set => SetValue(ActiveIndicatorWidthProperty, value);
    }

    public IBrush? ActiveIndicatorBrush
    {
        get => GetValue(ActiveIndicatorBrushProperty);
        set => SetValue(ActiveIndicatorBrushProperty, value);
    }

    public double ActiveIndicatorGap
    {
        get => GetValue(ActiveIndicatorGapProperty);
        set => SetValue(ActiveIndicatorGapProperty, value);
    }

    static CapsuleBreadcrumbBar()
    {
        SeparatorProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        SeparatorTextProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        SeparatorSpacingProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ItemSpacingProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ChipShapeProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ChipSkewProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ChipWidthProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ChipWidthCharsProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ShowIdleStrokeProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ChipPaddingProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ChipBackgroundImageProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ChipCornerRadiusProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        FirstEdgeStyleProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        LastEdgeStyleProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ShowActiveIndicatorProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ActiveIndicatorThicknessProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ActiveIndicatorWidthProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ActiveIndicatorBrushProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
        ActiveIndicatorGapProperty.Changed.AddClassHandler<CapsuleBreadcrumbBar>((m, _) => m.Rebuild());
    }

    #endregion

    public CapsuleBreadcrumbBar()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 0;
        VerticalAlignment = VerticalAlignment.Center;
        Items.CollectionChanged += OnItemsChanged;
        AttachedToVisualTree += (_, _) =>
        {
            ThemeService.Changed += OnThemeChanged;
            Rebuild();
        };
        DetachedFromVisualTree += (_, _) => ThemeService.Changed -= OnThemeChanged;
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

    private void OnThemeChanged(object? sender, Appearance.ApplicationTheme theme) => Rebuild();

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

    private Control CreateSeparator() =>
        new global::Avalonia.Controls.TextBlock
        {
            Text = CapsuleBreadcrumbLayout.ResolveSeparatorText(Separator, SeparatorText),
            FontSize = 11,
            Margin = new Thickness(SeparatorSpacing, 0, SeparatorSpacing, 0),
            Opacity = 0.75,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            Foreground = Brush("TextSecondaryBrush") ?? Brushes.Gray
        };

    private Control CreateChip(CapsuleBreadcrumbSegment seg, int index, int count,
        bool withSeparator, double leftGap = 0d)
    {
        var label = new global::Avalonia.Controls.TextBlock
        {
            Text = seg.Title,
            FontSize = 13,
            FontWeight = seg.IsActive ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = seg.IsActive
                ? Brush("AccentBrush") ?? Brushes.DodgerBlue
                : Brush("TextPrimaryBrush") ?? Brushes.Black,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = seg.ShowClose ? new Thickness(0, 0, 4, 0) : new Thickness(0),
            IsHitTestVisible = false
        };

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 0,
            // 内容层被 ChipWidthChars 撑宽时必须整体居中，否则文字偏在左侧。
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { label }
        };

        var activeBg = Brush("AccentLightBrush") ?? new SolidColorBrush(Color.Parse("#DBEAFE"));
        var hoverBg = Brush("ControlFillHoverBrush") ?? Brushes.Transparent;
        var accent = Brush("AccentBrush") ?? Brushes.DodgerBlue;
        var idleStroke = Brush("ControlStrokeBrush") ?? new SolidColorBrush(Color.Parse("#D1D5DB"));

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

        // chip 外壳保持 Border（ListRowChrome 悬停标记要求），形状/图片/内容都放在内层 Grid。
        var inner = new Grid();
        var chip = new Border
        {
            MinHeight = naturalH,
            // 固定统一高度：激活项是半粗体，不固定时逐个胶囊高度会差 2~3px，贴合时更明显。
            Height = chipH,
            Margin = new Thickness(leftGap, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = seg.IsClickable ? new Cursor(StandardCursorType.Hand) : Cursor.Default,
            Padding = new Thickness(0),
            Child = inner
        };
        if (ChipWidth > 0)
            chip.Width = ChipWidth;

        // 背景图作为画刷铺进背景层：圆角 / 斜角自然裁剪，不需要额外的 Image 视图。
        Action<IBrush?, IBrush?> paint;
        global::Avalonia.Controls.Shapes.Path? shape = null;

        IBrush? Wrap(IBrush? color)
        {
            if (ChipBackgroundImage is IImageBrushSource src)
                return new ImageBrush(src) { Stretch = Stretch.Fill };
            return color;
        }

        // 无边框模式：不画外形 / 描边 / 激活底色，只留文字；悬停给一层很浅的圆角底。
        var borderless = CapsuleBreadcrumbLayout.IsBorderless(ChipShape);

        if (borderless)
        {
            var sheet = new Border
            {
                CornerRadius = new CornerRadius(Math.Max(0d, ChipCornerRadius)),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Top,
                Height = naturalH
            };
            inner.Children.Add(sheet);
            paint = (bg, _) => sheet.Background = bg ?? Brushes.Transparent;
        }
        else if (skew > 0d)
        {
            shape = new global::Avalonia.Controls.Shapes.Path
            {
                StrokeThickness = 1,
                // 不缩放：Data 已按 content 实际尺寸生成，Stretch 非 None 时会被拉伸/居中导致错位。
                Stretch = Stretch.None,
                // 左上对齐：首帧 DesiredSize 为 0 时，Center 对齐会把形状整体下移半个 chip 高。
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false
            };
            inner.Children.Add(shape);
            var path = shape;
            paint = (bg, stroke) =>
            {
                path.Fill = Wrap(bg);
                path.Stroke = stroke;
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
                VerticalAlignment = VerticalAlignment.Top,
                Height = naturalH
            };
            inner.Children.Add(shell);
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
        inner.Children.Add(content);

        global::Avalonia.Controls.Shapes.Rectangle? indicator = null;
        if ((ShowActiveIndicator || CapsuleBreadcrumbLayout.IsBorderless(ChipShape)) && seg.IsActive)
        {
            indicator = new global::Avalonia.Controls.Shapes.Rectangle
            {
                Height = indicatorT,
                Width = ActiveIndicatorWidth > 0 ? ActiveIndicatorWidth : 24d,
                Fill = ActiveIndicatorBrush ?? accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                // 线贴在预留区最底：线顶与胶囊主体底边相隔 ActiveIndicatorGap。
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false
            };
            inner.Children.Add(indicator);
        }

        if (shape is not null || indicator is not null)
        {
            // 几何按内容实际尺寸算：chip 可能被父容器拉伸，不能直接用 inner.Bounds。
            var lastW = -1d;
            var lastH = -1d;

            void SyncShape()
            {
                // content 的 Padding 已计入其 Bounds，不能再补 contentPad，否则宽度双计、形状溢出错位。
                var w = ChipWidth > 0 ? inner.Bounds.Width : content.Bounds.Width;
                var h = content.Bounds.Height;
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
                        w, h, leftEdge, rightEdge, ChipCornerRadius, skew)
                    .Select(p => new Point(p.X, p.Y))
                    .ToList();
                shape.Data = new PolylineGeometry(pts, true);
            }

            content.SizeChanged += (_, _) => SyncShape();
            inner.SizeChanged += (_, _) => SyncShape();
            // SizeChanged 可能在首帧布局完成前就结束（订阅晚于首次布局），补一条 LayoutUpdated 兜底。
            inner.LayoutUpdated += (_, _) => SyncShape();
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
            var closeIcon = new SymbolIcon
            {
                Symbol = Symbol.Close,
                IconSize = 10,
                Foreground = Brush("TextSecondaryBrush") ?? Brushes.Gray,
                IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var close = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(4),
                Background = Brushes.Transparent,
                Cursor = new Cursor(StandardCursorType.Hand),
                VerticalAlignment = VerticalAlignment.Center,
                Child = closeIcon
            };
            ToolTip.SetTip(close, "关闭");
            ListRowChrome.WireHover(close, () =>
            {
                var hovered = ListRowChrome.GetIsHovered(close);
                close.Background = hovered
                    ? Brush("AccentLightBrush") ?? new SolidColorBrush(Color.Parse("#DBEAFE"))
                    : Brushes.Transparent;
                closeIcon.Foreground = hovered
                    ? Brush("AccentBrush") ?? Brushes.DodgerBlue
                    : Brush("TextSecondaryBrush") ?? Brushes.Gray;
            });
            close.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(close).Properties.IsLeftButtonPressed) return;
                SegmentCloseClicked?.Invoke(this, new CapsuleBreadcrumbSegmentEventArgs(seg));
                e.Handled = true;
            };
            row.Children.Add(close);
        }

        if (seg.IsClickable)
        {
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
            chip.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(chip).Properties.IsLeftButtonPressed) return;
                if (e.Source is Visual v && IsCloseHit(v)) return;
                if (!seg.IsActive)
                    NavigateTo(seg);
                SegmentClicked?.Invoke(this, new CapsuleBreadcrumbSegmentEventArgs(seg));
                e.Handled = true;
            };
        }

        return chip;
    }

    private static bool IsCloseHit(Visual? visual)
    {
        while (visual is not null)
        {
            if (visual is Border { Child: SymbolIcon { Symbol: Symbol.Close } })
                return true;
            visual = visual.GetVisualParent();
        }
        return false;
    }

    private IBrush? Brush(string key)
    {
        if (global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var v) == true
            && v is IBrush b)
            return b;
        return null;
    }
}
