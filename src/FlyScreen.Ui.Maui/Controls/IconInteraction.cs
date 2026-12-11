using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 将宿主悬停/按下/选中同步到后代 <see cref="SymbolIcon"/>。
/// 对 <see cref="Button"/> 等会自动识别；其它容器请 <c>SetTrack(host, true)</c>。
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

    public static bool GetTrack(BindableObject element) =>
        (bool)element.GetValue(TrackProperty);

    public static void SetTrack(BindableObject element, bool value) =>
        element.SetValue(TrackProperty, value);

    internal static bool IsInteractiveAncestor(Element node) =>
        GetTrack(node)
        || node is Button
        || node is Microsoft.Maui.Controls.Button;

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

    private static bool TryGetSelected(BindableObject host) =>
        host.GetType().GetProperty("IsSelected")?.GetValue(host) is true;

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

    private static readonly BindableProperty HandlersProperty =
        BindableProperty.CreateAttached(
            "Handlers",
            typeof(HostHandlers),
            typeof(IconInteraction),
            null);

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
                Sync();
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

        private void OnLoaded(object? sender, EventArgs e) => Sync();

        private void OnEnter(object? sender, PointerEventArgs e)
        {
            _hovered = true;
            Sync();
        }

        private void OnLeave(object? sender, PointerEventArgs e)
        {
            _hovered = false;
            _pressed = false;
            SyncIcons(_host, false, false, TryGetSelected(_host));
        }

        private void OnDown(object? sender, PointerEventArgs e)
        {
            _pressed = true;
            Sync();
        }

        private void OnUp(object? sender, PointerEventArgs e)
        {
            _pressed = false;
            Sync();
        }

        private void Sync() =>
            SyncIcons(_host, _hovered, _pressed, TryGetSelected(_host));
    }
}
