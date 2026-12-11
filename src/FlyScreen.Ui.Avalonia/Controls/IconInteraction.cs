using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 将宿主悬停/按下/选中同步到后代 <see cref="SymbolIcon"/>。
/// 按钮/菜单/列表项由 <see cref="SymbolIcon"/> 自动识别；其它容器请 <c>SetTrack(host, true)</c>。
/// </summary>
public static class IconInteraction
{
    public static readonly AttachedProperty<bool> TrackProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("Track", typeof(IconInteraction));

    private static readonly AttachedProperty<HostHandlers?> HandlersProperty =
        AvaloniaProperty.RegisterAttached<Control, HostHandlers?>("Handlers", typeof(IconInteraction));

    static IconInteraction()
    {
        TrackProperty.Changed.AddClassHandler<Control>(OnTrackChanged);
    }

    public static bool GetTrack(AvaloniaObject element) => element.GetValue(TrackProperty);

    public static void SetTrack(AvaloniaObject element, bool value) => element.SetValue(TrackProperty, value);

    internal static bool IsInteractiveAncestor(Control node) =>
        GetTrack(node)
        || node is Button
        || node is ToggleButton
        || node is MenuItem
        || node is ListBoxItem
        || node is TreeViewItem
        || node is TabItem
        || node is ComboBoxItem;

    internal static void SyncIcons(Control host, bool hovered, bool pressed, bool selected)
    {
        if (host is IIconControl { Icon: SymbolIcon direct })
            Apply(direct, hovered, pressed, selected);

        foreach (var icon in host.GetVisualDescendants().OfType<SymbolIcon>())
            Apply(icon, hovered, pressed, selected);
    }

    private static void Apply(SymbolIcon icon, bool hovered, bool pressed, bool selected)
    {
        icon.IsContainerHovered = hovered;
        icon.IsContainerPressed = pressed;
        icon.IsSelected = selected;
    }

    private static bool TryGetSelected(Control host) =>
        host switch
        {
            ListBoxItem item => item.IsSelected,
            TreeViewItem item => item.IsSelected,
            TabItem item => item.IsSelected,
            ComboBoxItem item => item.IsSelected,
            _ => host.GetType().GetProperty("IsSelected")?.GetValue(host) is true
        };

    private static void OnTrackChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is true)
            HostHandlers.Detach(host);
        if (e.GetNewValue<bool>())
            HostHandlers.Attach(host);
    }

    private sealed class HostHandlers
    {
        private readonly Control _host;
        private bool _pressed;

        private HostHandlers(Control host) => _host = host;

        public static void Attach(Control host)
        {
            Detach(host);
            var state = new HostHandlers(host);
            host.SetValue(HandlersProperty, state);
            host.PointerEntered += state.OnEnter;
            host.PointerExited += state.OnLeave;
            host.PointerPressed += state.OnDown;
            host.PointerReleased += state.OnUp;
            host.AttachedToVisualTree += state.OnAttached;
            if (host.IsAttachedToVisualTree())
                state.Sync();
        }

        public static void Detach(Control host)
        {
            if (host.GetValue(HandlersProperty) is not HostHandlers state)
                return;
            host.PointerEntered -= state.OnEnter;
            host.PointerExited -= state.OnLeave;
            host.PointerPressed -= state.OnDown;
            host.PointerReleased -= state.OnUp;
            host.AttachedToVisualTree -= state.OnAttached;
            host.ClearValue(HandlersProperty);
        }

        private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Sync();

        private void OnEnter(object? sender, PointerEventArgs e) => Sync();

        private void OnLeave(object? sender, PointerEventArgs e)
        {
            _pressed = false;
            SyncIcons(_host, false, false, TryGetSelected(_host));
        }

        private void OnDown(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(_host).Properties.IsLeftButtonPressed)
                return;
            _pressed = true;
            Sync();
        }

        private void OnUp(object? sender, PointerReleasedEventArgs e)
        {
            _pressed = false;
            Sync();
        }

        private void Sync() =>
            SyncIcons(_host, _host.IsPointerOver, _pressed, TryGetSelected(_host));
    }
}
