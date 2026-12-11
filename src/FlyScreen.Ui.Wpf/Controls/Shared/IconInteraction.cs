using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 将宿主控件的悬停/按下/选中同步到后代 <see cref="SymbolIcon"/>。
/// 对 <see cref="ButtonBase"/> / MenuItem / 列表项等，<see cref="SymbolIcon"/> 会自动识别祖先；
/// 其它容器（TextBox、SideNavItem 等）请 <c>IconInteraction.SetTrack(host, true)</c>。
/// </summary>
public static class IconInteraction
{
    public static readonly DependencyProperty TrackProperty =
        DependencyProperty.RegisterAttached(
            "Track",
            typeof(bool),
            typeof(IconInteraction),
            new PropertyMetadata(false, OnTrackChanged));

    public static bool GetTrack(DependencyObject element) =>
        (bool)element.GetValue(TrackProperty);

    public static void SetTrack(DependencyObject element, bool value) =>
        element.SetValue(TrackProperty, value);

    private static readonly DependencyProperty HandlersProperty =
        DependencyProperty.RegisterAttached(
            "Handlers",
            typeof(HostHandlers),
            typeof(IconInteraction));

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

    /// <summary>立即把宿主状态推到后代图标（选中变更等场景）。</summary>
    public static void Sync(UIElement host) =>
        SyncIcons(host, host.IsMouseOver, IsHostPressed(host), TryGetSelected(host));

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
        {
            Apply(direct, hovered, pressed, selected);
        }

        Walk(host, hovered, pressed, selected, 0);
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

    private static void Apply(SymbolIcon icon, bool hovered, bool pressed, bool selected)
    {
        icon.IsContainerHovered = hovered;
        icon.IsContainerPressed = pressed;
        icon.IsSelected = selected;
    }

    private static bool IsHostPressed(UIElement host) =>
        host switch
        {
            ButtonBase button => button.IsPressed,
            _ => host.IsMouseOver && Mouse.LeftButton == MouseButtonState.Pressed
        };

    private static bool TryGetSelected(DependencyObject host)
    {
        switch (host)
        {
            case ListBoxItem item:
                return item.IsSelected;
            case TreeViewItem item:
                return item.IsSelected;
            case TabItem item:
                return item.IsSelected;
            case System.Windows.Controls.ComboBoxItem item:
                return item.IsSelected;
            case System.Windows.Controls.MenuItem { IsCheckable: true } menu:
                return menu.IsChecked == true;
        }

        var prop = host.GetType().GetProperty("IsSelected");
        return prop?.PropertyType == typeof(bool) && prop.GetValue(host) is true;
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

        private void OnEnter(object sender, MouseEventArgs e) => Sync();

        private void OnLeave(object sender, MouseEventArgs e)
        {
            _pressed = false;
            SyncIcons(_host, false, false, TryGetSelected(_host));
        }

        private void OnDown(object sender, MouseButtonEventArgs e)
        {
            _pressed = true;
            Sync();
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

        private void Sync() =>
            SyncIcons(_host, _host.IsMouseOver, _pressed || IsHostPressed(_host), TryGetSelected(_host));
    }
}
