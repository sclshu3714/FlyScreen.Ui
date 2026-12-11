using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 将宿主的默认 / 悬停 / 按下 / 选中同步到后代 <see cref="SymbolIcon"/>。
/// </summary>
public static class IconInteraction
{
    public static readonly AttachedProperty<bool> TrackProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("Track", typeof(IconInteraction));

    public static readonly AttachedProperty<bool> IsSelectedProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsSelected", typeof(IconInteraction));

    private static readonly AttachedProperty<HostHandlers?> HandlersProperty =
        AvaloniaProperty.RegisterAttached<Control, HostHandlers?>("Handlers", typeof(IconInteraction));

    static IconInteraction()
    {
        TrackProperty.Changed.AddClassHandler<Control>(OnTrackChanged);
        IsSelectedProperty.Changed.AddClassHandler<Control>(OnIsSelectedChanged);
    }

    public static bool GetTrack(AvaloniaObject element) => element.GetValue(TrackProperty);

    public static void SetTrack(AvaloniaObject element, bool value) => element.SetValue(TrackProperty, value);

    public static bool GetIsSelected(AvaloniaObject element) => element.GetValue(IsSelectedProperty);

    public static void SetIsSelected(AvaloniaObject element, bool value) =>
        element.SetValue(IsSelectedProperty, value);

    public static void Sync(Control host) =>
        SyncIcons(host, host.IsPointerOver, pressed: false, ResolveSelected(host));

    public static void SyncLeave(Control host) =>
        SyncIcons(host, hovered: false, pressed: false, selected: ResolveSelected(host));

    internal static bool IsInteractiveAncestor(Control node) =>
        GetTrack(node)
        || node is Button
        || node is ToggleButton
        || node is MenuItem
        || node is ListBoxItem
        || node is TreeViewItem
        || node is TabItem
        || node is ComboBoxItem;

    internal static bool ResolveSelected(Control host) =>
        GetIsSelected(host)
        || host switch
        {
            ListBoxItem item => item.IsSelected,
            TreeViewItem item => item.IsSelected,
            TabItem item => item.IsSelected,
            ComboBoxItem item => item.IsSelected,
            _ => host.GetType().GetProperty("IsSelected")?.GetValue(host) is true
        };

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
        icon.RefreshInteractionVisual();
    }

    private static void OnTrackChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is true)
            HostHandlers.Detach(host);
        if (e.GetNewValue<bool>())
            HostHandlers.Attach(host);
    }

    private static void OnIsSelectedChanged(Control host, AvaloniaPropertyChangedEventArgs e) =>
        Sync(host);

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

        private void OnEnter(object? sender, PointerEventArgs e)
        {
            _pressed = false;
            Sync();
        }

        private void OnLeave(object? sender, PointerEventArgs e)
        {
            _pressed = false;
            SyncLeave(_host);
        }

        private void OnDown(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(_host).Properties.IsLeftButtonPressed)
                return;
            _pressed = true;
            SyncIcons(_host, true, true, ResolveSelected(_host));
        }

        private void OnUp(object? sender, PointerReleasedEventArgs e)
        {
            _pressed = false;
            Sync();
        }

        private void Sync() =>
            SyncIcons(_host, _host.IsPointerOver, _pressed, ResolveSelected(_host));
    }
}
