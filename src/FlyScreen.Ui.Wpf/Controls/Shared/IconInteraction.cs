using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 将宿主的默认 / 悬停 / 按下 / 选中同步到后代 <see cref="SymbolIcon"/>。
/// 按钮等可自动识别；自定义项请 <c>SetTrack(host, true)</c>，选中用 <c>SetIsSelected</c>。
/// </summary>
public static class IconInteraction
{
    public static readonly DependencyProperty TrackProperty =
        DependencyProperty.RegisterAttached(
            "Track",
            typeof(bool),
            typeof(IconInteraction),
            new PropertyMetadata(false, OnTrackChanged));

    /// <summary>宿主选中态（无原生 IsSelected 的容器，如 GalleryNav 项）。</summary>
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.RegisterAttached(
            "IsSelected",
            typeof(bool),
            typeof(IconInteraction),
            new PropertyMetadata(false, OnIsSelectedChanged));

    private static readonly DependencyProperty HandlersProperty =
        DependencyProperty.RegisterAttached(
            "Handlers",
            typeof(HostHandlers),
            typeof(IconInteraction));

    public static bool GetTrack(DependencyObject element) =>
        (bool)element.GetValue(TrackProperty);

    public static void SetTrack(DependencyObject element, bool value) =>
        element.SetValue(TrackProperty, value);

    public static bool GetIsSelected(DependencyObject element) =>
        (bool)element.GetValue(IsSelectedProperty);

    public static void SetIsSelected(DependencyObject element, bool value) =>
        element.SetValue(IsSelectedProperty, value);

    /// <summary>立即把宿主状态推到后代图标。</summary>
    public static void Sync(UIElement host)
    {
        var hovered = host.IsMouseOver;
        var pressed = hovered && IsHostPressed(host);
        SyncIcons(host, hovered, pressed, ResolveSelected(host));
    }

    /// <summary>离开宿主时强制回到默认或选中态（清除悬停/按下）。</summary>
    public static void SyncLeave(UIElement host) =>
        SyncIcons(host, hovered: false, pressed: false, selected: ResolveSelected(host));

    internal static bool IsInteractiveAncestor(DependencyObject node) =>
        GetTrack(node)
        || node is ButtonBase
        || node is System.Windows.Controls.MenuItem
        || node is ListBoxItem
        || node is TreeViewItem
        || node is TabItem
        || node is System.Windows.Controls.ComboBoxItem;

    internal static void SyncIcons(UIElement host, bool hovered, bool pressed, bool selected)
    {
        if (host is IIconControl { Icon: SymbolIcon direct })
            Apply(direct, hovered, pressed, selected);

        Walk(host, hovered, pressed, selected, 0);
    }

    internal static bool ResolveSelected(DependencyObject host)
    {
        if (GetIsSelected(host))
            return true;

        return host switch
        {
            ListBoxItem item => item.IsSelected,
            TreeViewItem item => item.IsSelected,
            TabItem item => item.IsSelected,
            System.Windows.Controls.ComboBoxItem item => item.IsSelected,
            System.Windows.Controls.MenuItem { IsCheckable: true } menu => menu.IsChecked == true,
            _ => host.GetType().GetProperty("IsSelected")?.GetValue(host) is true
        };
    }

    private static void Apply(SymbolIcon icon, bool hovered, bool pressed, bool selected)
    {
        // 始终写入，确保离开悬停时一定清掉容器态
        icon.IsContainerHovered = hovered;
        icon.IsContainerPressed = pressed;
        icon.IsSelected = selected;
        icon.RefreshInteractionVisual();
    }

    private static void Walk(DependencyObject root, bool hovered, bool pressed, bool selected, int depth)
    {
        if (depth > 12)
            return;

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is SymbolIcon icon)
                Apply(icon, hovered, pressed, selected);
            else
                Walk(child, hovered, pressed, selected, depth + 1);
        }
    }

    private static bool IsHostPressed(UIElement host) =>
        host is ButtonBase button
            ? button.IsPressed
            : Mouse.LeftButton == MouseButtonState.Pressed;

    private static void OnTrackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement host)
            return;

        if (e.OldValue is true && host.GetValue(HandlersProperty) is HostHandlers old)
        {
            old.Detach();
            host.ClearValue(HandlersProperty);
        }

        if (e.NewValue is true)
        {
            var handlers = new HostHandlers(host);
            host.SetValue(HandlersProperty, handlers);
            handlers.Attach();
        }
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UIElement host)
            Sync(host);
    }

    private sealed class HostHandlers
    {
        private readonly UIElement _host;
        private bool _pressed;

        public HostHandlers(UIElement host) => _host = host;

        public void Attach()
        {
            _host.MouseEnter += OnEnter;
            _host.MouseLeave += OnLeave;
            _host.PreviewMouseLeftButtonDown += OnDown;
            _host.PreviewMouseLeftButtonUp += OnUp;
            _host.LostMouseCapture += OnLostCapture;
            if (_host is FrameworkElement fe)
            {
                fe.Loaded += OnLoaded;
                if (fe.IsLoaded)
                    Sync();
            }
        }

        public void Detach()
        {
            _host.MouseEnter -= OnEnter;
            _host.MouseLeave -= OnLeave;
            _host.PreviewMouseLeftButtonDown -= OnDown;
            _host.PreviewMouseLeftButtonUp -= OnUp;
            _host.LostMouseCapture -= OnLostCapture;
            if (_host is FrameworkElement fe)
                fe.Loaded -= OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e) => Sync();

        private void OnEnter(object sender, MouseEventArgs e)
        {
            _pressed = false;
            Sync();
        }

        private void OnLeave(object sender, MouseEventArgs e)
        {
            _pressed = false;
            SyncLeave(_host);
        }

        private void OnDown(object sender, MouseButtonEventArgs e)
        {
            _pressed = true;
            SyncIcons(_host, true, true, ResolveSelected(_host));
        }

        private void OnUp(object sender, MouseButtonEventArgs e)
        {
            _pressed = false;
            Sync();
        }

        private void OnLostCapture(object sender, MouseEventArgs e)
        {
            _pressed = false;
            Sync();
        }

        private void Sync()
        {
            var hovered = _host.IsMouseOver;
            var pressed = _pressed || (hovered && IsHostPressed(_host));
            SyncIcons(_host, hovered, pressed, ResolveSelected(_host));
        }
    }
}
