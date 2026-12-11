using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 将宿主的默认 / 悬停 / 按下 / 选中同步到后代 <see cref="SymbolIcon"/>。
/// </summary>
public static class IconInteraction
{
    public static readonly BindableProperty TrackProperty =
        BindableProperty.CreateAttached(
            "Track",
            typeof(bool),
            typeof(IconInteraction),
            false,
            propertyChanged: OnTrackChanged);

    public static readonly BindableProperty IsSelectedProperty =
        BindableProperty.CreateAttached(
            "IsSelected",
            typeof(bool),
            typeof(IconInteraction),
            false,
            propertyChanged: OnIsSelectedChanged);

    private static readonly BindableProperty HandlersProperty =
        BindableProperty.CreateAttached(
            "Handlers",
            typeof(HostHandlers),
            typeof(IconInteraction),
            null);

    public static bool GetTrack(BindableObject element) =>
        (bool)element.GetValue(TrackProperty);

    public static void SetTrack(BindableObject element, bool value) =>
        element.SetValue(TrackProperty, value);

    public static bool GetIsSelected(BindableObject element) =>
        (bool)element.GetValue(IsSelectedProperty);

    public static void SetIsSelected(BindableObject element, bool value) =>
        element.SetValue(IsSelectedProperty, value);

    public static void Sync(VisualElement host)
    {
        if (host.GetValue(HandlersProperty) is HostHandlers handlers)
            handlers.SyncFromHost();
        else
            SyncIcons(host, false, false, ResolveSelected(host));
    }

    public static void SyncLeave(VisualElement host) =>
        SyncIcons(host, hovered: false, pressed: false, selected: ResolveSelected(host));

    internal static bool IsInteractiveAncestor(Element node) =>
        GetTrack(node)
        || node is Button
        || node is Microsoft.Maui.Controls.Button;

    internal static bool ResolveSelected(BindableObject host) =>
        GetIsSelected(host)
        || host.GetType().GetProperty("IsSelected")?.GetValue(host) is true;

    internal static void SyncIcons(VisualElement host, bool hovered, bool pressed, bool selected)
    {
        if (host is IIconControl { Icon: SymbolIcon direct })
            Apply(direct, hovered, pressed, selected);

        foreach (var icon in EnumerateSymbolIcons(host))
            Apply(icon, hovered, pressed, selected);
    }

    private static void Apply(SymbolIcon icon, bool hovered, bool pressed, bool selected)
    {
        icon.IsContainerHovered = hovered;
        icon.IsContainerPressed = pressed;
        icon.IsSelected = selected;
        icon.RefreshInteractionVisual();
    }

    private static IEnumerable<SymbolIcon> EnumerateSymbolIcons(Element root)
    {
        if (root is SymbolIcon self)
        {
            yield return self;
            yield break;
        }

        if (root is not IVisualTreeElement tree)
            yield break;

        foreach (var child in tree.GetVisualChildren())
        {
            if (child is not Element element)
                continue;
            foreach (var icon in EnumerateSymbolIcons(element))
                yield return icon;
        }
    }

    private static void OnTrackChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement host)
            return;

        if (oldValue is true && host.GetValue(HandlersProperty) is HostHandlers old)
        {
            old.Detach();
            host.ClearValue(HandlersProperty);
        }

        if (newValue is true)
        {
            var handlers = new HostHandlers(host);
            host.SetValue(HandlersProperty, handlers);
            handlers.Attach();
        }
    }

    private static void OnIsSelectedChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is VisualElement host)
            Sync(host);
    }

    private sealed class HostHandlers
    {
        private readonly VisualElement _host;
        private readonly PointerGestureRecognizer _pointer = new();
        private bool _hovered;
        private bool _pressed;

        public HostHandlers(VisualElement host) => _host = host;

        public void Attach()
        {
            _pointer.PointerEntered += OnEnter;
            _pointer.PointerExited += OnLeave;
            _pointer.PointerPressed += OnDown;
            _pointer.PointerReleased += OnUp;
            if (_host is View view && !view.GestureRecognizers.Contains(_pointer))
                view.GestureRecognizers.Add(_pointer);
            _host.Loaded += OnLoaded;
            if (_host.IsLoaded)
                SyncFromHost();
        }

        public void Detach()
        {
            _pointer.PointerEntered -= OnEnter;
            _pointer.PointerExited -= OnLeave;
            _pointer.PointerPressed -= OnDown;
            _pointer.PointerReleased -= OnUp;
            if (_host is View view)
                view.GestureRecognizers.Remove(_pointer);
            _host.Loaded -= OnLoaded;
        }

        public void SyncFromHost() =>
            SyncIcons(_host, _hovered, _pressed, ResolveSelected(_host));

        private void OnLoaded(object? sender, EventArgs e) => SyncFromHost();

        private void OnEnter(object? sender, PointerEventArgs e)
        {
            _hovered = true;
            _pressed = false;
            SyncFromHost();
        }

        private void OnLeave(object? sender, PointerEventArgs e)
        {
            _hovered = false;
            _pressed = false;
            SyncLeave(_host);
        }

        private void OnDown(object? sender, PointerEventArgs e)
        {
            _pressed = true;
            SyncIcons(_host, true, true, ResolveSelected(_host));
        }

        private void OnUp(object? sender, PointerEventArgs e)
        {
            _pressed = false;
            SyncFromHost();
        }
    }
}
