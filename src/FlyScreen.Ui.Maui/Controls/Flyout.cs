namespace FlyScreen.Ui.Maui.Controls;

/// <summary>Flyout 相对锚点的弹出方向（对应 WPF PlacementMode 常用值）。</summary>
public enum FlyoutPlacementMode
{
    Bottom,
    Top,
    Left,
    Right
}

/// <summary>
/// 浮出层，对标 WPF Flyout（IsOpen / Placement / PlacementTarget + Opened/Closed）。
/// 自身在布局中不占位；打开时把 Content 放进当前页面覆盖层的实心面板，点击面板外关闭。
/// </summary>
public class Flyout : ContentView
{
    public static readonly BindableProperty IsOpenProperty =
        BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(Flyout), false, BindingMode.TwoWay,
            propertyChanged: (b, _, _) => ((Flyout)b).SyncOverlay());

    public static readonly BindableProperty PlacementProperty =
        BindableProperty.Create(nameof(Placement), typeof(FlyoutPlacementMode), typeof(Flyout), FlyoutPlacementMode.Bottom);

    public static readonly BindableProperty PlacementTargetProperty =
        BindableProperty.Create(nameof(PlacementTarget), typeof(VisualElement), typeof(Flyout));

    private readonly Border _panel;
    private readonly AbsoluteLayout _layer;
    private Grid? _host;
    private VisualElement? _sizedContent;

    public Flyout()
    {
        // 不在原位置渲染 Content
        ControlTemplate = new ControlTemplate(() => new Grid());

        _panel = FlyVisuals.CreateBorder(8);
        _panel.Padding = new Thickness(12);
        _panel.HorizontalOptions = LayoutOptions.Start;
        _panel.VerticalOptions = LayoutOptions.Start;
        _panel.Shadow = new Shadow { Brush = Colors.Black, Opacity = 0.15f, Radius = 12, Offset = new Point(0, 4) };
        _panel.SizeChanged += (_, _) => PositionPanel();
        // ContentView.Padding 映射到浮层面板内边距
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Padding))
                _panel.Padding = Padding;
        };
        FlyVisuals.TrackTheme(this, ApplyPanelTheme);
        // Content 子树变化（如 ToolBar 溢出项增减）时重新适配尺寸
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Content) && IsOpen)
                Dispatcher.Dispatch(RefreshPanelSize);
        };

        var dismiss = new BoxView { Color = Colors.Transparent };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => IsOpen = false;
        dismiss.GestureRecognizers.Add(tap);

        _layer = new AbsoluteLayout();
        AbsoluteLayout.SetLayoutBounds(dismiss, new Rect(0, 0, 1, 1));
        AbsoluteLayout.SetLayoutFlags(dismiss, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.All);
        _layer.Children.Add(dismiss);
        _layer.Children.Add(_panel);
        _layer.SizeChanged += (_, _) => PositionPanel();
    }

    public event EventHandler? Opened;

    public event EventHandler? Closed;

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public FlyoutPlacementMode Placement
    {
        get => (FlyoutPlacementMode)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>显式锚点；为空时锚定自身。</summary>
    public VisualElement? PlacementTarget
    {
        get => (VisualElement?)GetValue(PlacementTargetProperty);
        set => SetValue(PlacementTargetProperty, value);
    }

    public void Show() => IsOpen = true;

    public void Hide() => IsOpen = false;

    /// <summary>内容项数量/尺寸变化后刷新浮层大小（ToolBar 溢出菜单等）。</summary>
    public void RefreshPanelSize()
    {
        if (!IsOpen || _layer.Parent is null)
            return;
        FitPanelToContent();
        PositionPanel();
    }

    private void SyncOverlay()
    {
        if (IsOpen)
            Open();
        else
            Close();
    }

    private void Open()
    {
        _host ??= OverlayHost.Resolve(PlacementTarget ?? this);
        if (_host is null)
        {
            IsOpen = false;
            return;
        }

        ApplyPanelTheme();
        _panel.Padding = Padding;
        _panel.HorizontalOptions = LayoutOptions.Start;
        _panel.VerticalOptions = LayoutOptions.Start;
        _panel.BindingContext = BindingContext;
        // 先清掉旧的强制尺寸，避免沿用上一次「只够一项」的 HeightRequest
        _panel.WidthRequest = -1;
        _panel.HeightRequest = -1;
        _panel.Content = Content;
        HookContentSize(Content as VisualElement);
        OverlayHost.Add(_host, _layer);
        // 双帧：首帧挂树，次帧测完整子树高度（VerticalStackLayout 首测常偏矮）
        Dispatcher.Dispatch(() =>
        {
            FitPanelToContent();
            PositionPanel();
            Dispatcher.Dispatch(RefreshPanelSize);
        });
        Opened?.Invoke(this, EventArgs.Empty);
    }

    private void FitPanelToContent()
    {
        if (Content is not VisualElement content)
            return;

        // 取消上次锁定，否则子项变多仍被裁切
        _panel.ClearValue(WidthRequestProperty);
        _panel.ClearValue(HeightRequestProperty);

        content.Measure(double.PositiveInfinity, double.PositiveInfinity);
        var w = content.DesiredSize.Width;
        var h = content.DesiredSize.Height;

        // 若仍测成单项高度，按 VerticalStackLayout 子项估算兜底
        if (content is Layout layout && layout.Children.Count > 1 && h > 0)
        {
            var childSum = 0d;
            var visible = 0;
            foreach (var child in layout.Children.OfType<VisualElement>())
            {
                if (!child.IsVisible) continue;
                visible++;
                var ch = child.Height > 0
                    ? child.Height
                    : child.DesiredSize.Height > 0
                        ? child.DesiredSize.Height
                        : child.HeightRequest > 0
                            ? child.HeightRequest
                            : 36;
                childSum += ch;
            }

            if (layout is StackBase stack)
                childSum += Math.Max(0, visible - 1) * stack.Spacing;

            if (childSum > h + 1)
                h = childSum;
        }

        if (w > 0 && !double.IsInfinity(w) && !double.IsNaN(w))
            _panel.WidthRequest = w + Padding.Left + Padding.Right + _panel.StrokeThickness * 2;
        if (h > 0 && !double.IsInfinity(h) && !double.IsNaN(h))
            _panel.HeightRequest = h + Padding.Top + Padding.Bottom + _panel.StrokeThickness * 2;
    }

    private void HookContentSize(VisualElement? content)
    {
        if (_sizedContent is not null)
            _sizedContent.SizeChanged -= OnContentSizeChanged;
        _sizedContent = content;
        if (_sizedContent is not null)
            _sizedContent.SizeChanged += OnContentSizeChanged;
    }

    private void OnContentSizeChanged(object? sender, EventArgs e)
    {
        if (IsOpen)
            RefreshPanelSize();
    }

    private void Close()
    {
        if (_layer.Parent is null) return;
        HookContentSize(null);
        OverlayHost.Remove(_layer);
        _panel.Content = null;
        _panel.WidthRequest = -1;
        _panel.HeightRequest = -1;
        _host = null;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void PositionPanel()
    {
        if (_host is null || _layer.Parent is null) return;
        var anchor = PlacementTarget ?? this;
        var origin = OverlayHost.PositionIn(anchor, _host);
        var pw = _panel.WidthRequest > 0
            ? _panel.WidthRequest
            : _panel.Width > 0 ? _panel.Width : _panel.DesiredSize.Width;
        var ph = _panel.HeightRequest > 0
            ? _panel.HeightRequest
            : _panel.Height > 0 ? _panel.Height : _panel.DesiredSize.Height;
        const double gap = 4;

        var (x, y) = Placement switch
        {
            FlyoutPlacementMode.Top => (origin.X + anchor.Width - pw, origin.Y - ph - gap),
            FlyoutPlacementMode.Left => (origin.X - pw - gap, origin.Y),
            FlyoutPlacementMode.Right => (origin.X + anchor.Width + gap, origin.Y),
            // 下拉层右缘对齐锚点右缘：左对齐会让面板从锚点左边铺开，
            // 锚点靠右（如工具条「更多」）时视觉上离按钮很远。
            _ => (origin.X + anchor.Width - pw, origin.Y + anchor.Height + gap)
        };

        if (_layer.Width > 0)
            x = Math.Clamp(x, 0, Math.Max(0, _layer.Width - pw));
        if (_layer.Height > 0)
            y = Math.Clamp(y, 0, Math.Max(0, _layer.Height - ph));

        AbsoluteLayout.SetLayoutBounds(_panel, new Rect(x, y, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
    }

    private void ApplyPanelTheme()
    {
        _panel.BackgroundColor = ThemeColors.Get("PopupBackground", Colors.White);
        _panel.Stroke = ThemeColors.Get("StrokePrimary", Colors.LightGray);
    }
}
