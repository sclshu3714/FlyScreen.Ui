using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Notification;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>消息通知（对标 HandyControl Growl）。</summary>
public sealed class Growl
{
    private Growl() { }
    private const int MinWaitTime = 2;
    private static readonly Dictionary<string, Panel> TokenHosts = new(StringComparer.Ordinal);
    private static Panel? _defaultHost;
    private static Grid? _globalOverlay;
    private static GrowlTransitionMode _transitionMode = GrowlTransitionMode.Right2Left;

    public static readonly AttachedProperty<bool> GrowlParentProperty =
        AvaloniaProperty.RegisterAttached<Growl, Control, bool>("GrowlParent");

    public static readonly AttachedProperty<string?> TokenProperty =
        AvaloniaProperty.RegisterAttached<Growl, Control, string?>("Token");

    public static readonly AttachedProperty<GrowlShowMode> ShowModeProperty =
        AvaloniaProperty.RegisterAttached<Growl, Control, GrowlShowMode>("ShowMode");

    public static readonly AttachedProperty<GrowlTransitionMode> TransitionModeProperty =
        AvaloniaProperty.RegisterAttached<Growl, Control, GrowlTransitionMode>("TransitionMode");

    public static void SetGrowlParent(AvaloniaObject obj, bool value)
    {
        obj.SetValue(GrowlParentProperty, value);
        if (value && obj is Panel panel)
            _defaultHost = panel;
    }
    public static bool GetGrowlParent(AvaloniaObject obj) => obj.GetValue(GrowlParentProperty);
    public static void SetToken(AvaloniaObject obj, string? value)
    {
        if (obj is Panel panel)
        {
            foreach (var pair in TokenHosts.Where(p => ReferenceEquals(p.Value, panel)).Select(p => p.Key).ToList())
                TokenHosts.Remove(pair);
            if (!string.IsNullOrEmpty(value))
                TokenHosts[value] = panel;
        }

        obj.SetValue(TokenProperty, value);
    }
    public static string? GetToken(AvaloniaObject obj) => obj.GetValue(TokenProperty);
    public static void SetShowMode(AvaloniaObject obj, GrowlShowMode value) => obj.SetValue(ShowModeProperty, value);
    public static GrowlShowMode GetShowMode(AvaloniaObject obj) => obj.GetValue(ShowModeProperty);
    public static void SetTransitionMode(AvaloniaObject obj, GrowlTransitionMode value)
    {
        obj.SetValue(TransitionModeProperty, value);
        _transitionMode = value;
    }
    public static GrowlTransitionMode GetTransitionMode(AvaloniaObject obj) => obj.GetValue(TransitionModeProperty);

    public static void Success(string message, string? token = null) => Success(new GrowlInfo { Message = message, Token = token });
    public static void Success(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Success); Show(info, false); }
    public static void SuccessGlobal(string message) => SuccessGlobal(new GrowlInfo { Message = message });
    public static void SuccessGlobal(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Success); Show(info, true); }

    public static void Info(string message, string? token = null) => Info(new GrowlInfo { Message = message, Token = token });
    public static void Info(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Info); Show(info, false); }
    public static void InfoGlobal(string message) => InfoGlobal(new GrowlInfo { Message = message });
    public static void InfoGlobal(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Info); Show(info, true); }

    public static void Warning(string message, string? token = null) => Warning(new GrowlInfo { Message = message, Token = token });
    public static void Warning(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Warning); Show(info, false); }
    public static void WarningGlobal(string message) => WarningGlobal(new GrowlInfo { Message = message });
    public static void WarningGlobal(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Warning); Show(info, true); }

    public static void Error(string message, string? token = null) => Error(new GrowlInfo { Message = message, Token = token });
    public static void Error(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Error); Show(info, false); }
    public static void ErrorGlobal(string message) => ErrorGlobal(new GrowlInfo { Message = message });
    public static void ErrorGlobal(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Error); Show(info, true); }

    public static void Fatal(string message, string? token = null) => Fatal(new GrowlInfo { Message = message, Token = token });
    public static void Fatal(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Fatal); Show(info, false); }
    public static void FatalGlobal(string message) => FatalGlobal(new GrowlInfo { Message = message });
    public static void FatalGlobal(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Fatal); Show(info, true); }

    public static void Ask(string message, Func<bool, bool> action, string? token = null) =>
        Ask(new GrowlInfo { Message = message, ActionBeforeClose = action, Token = token });

    public static void Ask(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Ask); Show(info, false); }
    public static void AskGlobal(string message, Func<bool, bool> action) =>
        AskGlobal(new GrowlInfo { Message = message, ActionBeforeClose = action });

    public static void AskGlobal(GrowlInfo info) { GrowlInfoDefaults.Apply(info, GrowlInfoType.Ask); Show(info, true); }

    public static void Clear(string? token = null) => Dispatcher.UIThread.Post(() =>
    {
        if (!string.IsNullOrEmpty(token) && TokenHosts.TryGetValue(token, out var host))
        {
            ClearHost(host);
            return;
        }

        if (_defaultHost is not null)
            ClearHost(_defaultHost);
    });

    public static void ClearGlobal() => Dispatcher.UIThread.Post(() =>
    {
        if (_globalOverlay is null) return;
        if (_globalOverlay.Children.FirstOrDefault() is Panel stack)
            ClearHost(stack);
        if (_globalOverlay.Parent is Panel parent)
            parent.Children.Remove(_globalOverlay);
        _globalOverlay = null;
    });

    private static void Show(GrowlInfo info, bool global) => Dispatcher.UIThread.Post(() =>
    {
        var host = global ? EnsureGlobalHost() : ResolveHost(info.Token);
        if (host is null) return;
        var card = new GrowlCard(info);
        if (GetShowMode(host) == GrowlShowMode.Prepend)
            host.Children.Insert(0, card);
        else
            host.Children.Add(card);
        card.Show();
    });

    private static Panel ResolveHost(string? token)
    {
        if (!string.IsNullOrEmpty(token) && TokenHosts.TryGetValue(token, out var tokenHost))
            return tokenHost;
        _defaultHost ??= EnsurePageHost();
        return _defaultHost;
    }

    private static Panel EnsurePageHost()
    {
        var root = FindOverlayRoot() ?? throw new InvalidOperationException("找不到可承载 Growl 的窗口根。");
        var column = new StackPanel
        {
            Spacing = 10,
            Width = 320,
            HorizontalAlignment = HorizontalAlignmentFor(_transitionMode),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(10)
        };
        var hit = new Grid { IsHitTestVisible = false };
        hit.Children.Add(column);
        root.Children.Add(hit);
        _defaultHost = column;
        return column;
    }

    private static Panel EnsureGlobalHost()
    {
        if (_globalOverlay?.Children.FirstOrDefault() is Panel existing)
            return existing;

        var stack = new StackPanel
        {
            Spacing = 10,
            Width = 320,
            HorizontalAlignment = HorizontalAlignmentFor(_transitionMode),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(10)
        };
        _globalOverlay = new Grid { IsHitTestVisible = false, Children = { stack } };
        var root = FindOverlayRoot() ?? throw new InvalidOperationException("找不到可承载 Growl 的全局宿主。");
        root.Children.Add(_globalOverlay);
        return stack;
    }

    private static Grid? FindOverlayRoot()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        if (desktop.MainWindow?.Content is not Control content)
            return null;

        if (content is Grid { Tag: "FlyScreen.Ui.GrowlWrap" } existing)
            return existing;

        var original = content;
        var wrapper = new Grid { Tag = "FlyScreen.Ui.GrowlWrap" };
        if (desktop.MainWindow is { } window)
            window.Content = wrapper;
        wrapper.Children.Add(original);
        return wrapper;
    }

    private static void ClearHost(Panel host)
    {
        foreach (var child in host.Children.OfType<GrowlCard>().ToList())
            child.Close(true, force: true);
    }

    private static HorizontalAlignment HorizontalAlignmentFor(GrowlTransitionMode mode) => mode switch
    {
        GrowlTransitionMode.Left2Right or GrowlTransitionMode.Left2RightWithFade => HorizontalAlignment.Left,
        GrowlTransitionMode.Bottom2Top or GrowlTransitionMode.Top2Bottom
            or GrowlTransitionMode.Bottom2TopWithFade or GrowlTransitionMode.Top2BottomWithFade => HorizontalAlignment.Center,
        _ => HorizontalAlignment.Right
    };

    private static Symbol SymbolFor(GrowlInfoType type) => type switch
    {
        GrowlInfoType.Success => Symbol.Success,
        GrowlInfoType.Info => Symbol.Info,
        GrowlInfoType.Warning => Symbol.Warning,
        GrowlInfoType.Error => Symbol.Error,
        GrowlInfoType.Fatal => Symbol.Error,
        GrowlInfoType.Ask => Symbol.Help,
        _ => Symbol.Info
    };

    private sealed class GrowlCard : Border
    {
        private readonly GrowlInfo _info;
        private DispatcherTimer? _timer;
        private int _ticks;

        public GrowlCard(GrowlInfo info)
        {
            _info = info;
            Width = 320;
            MinHeight = 60;
            Padding = new Thickness(12);
            CornerRadius = new CornerRadius(8);
            BorderThickness = new Thickness(1);
            Background = BrushFromResource("CardBackgroundBrush", "PopupBackgroundBrush");
            BorderBrush = BrushFromResource("StrokeSecondaryBrush", "StrokePrimaryBrush");

            var icon = new SymbolIcon
            {
                Symbol = SymbolFor(info.Type),
                IconSize = 22,
                Foreground = BrushFromResource(GrowlAppearance.BrushKeyFor(info.Type), "AccentBrush")
            };

            var message = new TextBlock { Text = info.Message, TextWrapping = TextWrapping.Wrap };
            var time = new TextBlock
            {
                Text = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"),
                IsVisible = info.ShowDateTime,
                Margin = new Thickness(0, 4, 0, 0),
                FontSize = 11,
                Foreground = BrushFromResource("TextSecondaryBrush", "TextPrimaryBrush")
            };

            var body = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                Children =
                {
                    icon,
                    new StackPanel { Children = { message, time } },
                }
            };
            Grid.SetColumn(icon, 0);
            Grid.SetColumn(body.Children[1], 1);

            if (info.ShowCloseButton)
            {
                var close = new Button
                {
                    Content = new SymbolIcon { Symbol = Symbol.Close, IconSize = 12 },
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Width = 28,
                    Height = 28,
                    IsVisible = false
                };
                close.Click += (_, _) => Close(false);
                PointerEntered += (_, _) => close.IsVisible = true;
                PointerExited += (_, _) => close.IsVisible = false;
                body.Children.Add(close);
                Grid.SetColumn(close, 2);
            }

            var ask = new Grid
            {
                IsVisible = info.Type == GrowlInfoType.Ask,
                Height = 36,
                ColumnDefinitions = new ColumnDefinitions("*,*")
            };
            if (info.Type == GrowlInfoType.Ask)
            {
                var cancel = new Button { Content = info.CancelStr, Background = Brushes.Transparent };
                cancel.Click += (_, _) => Close(false);
                var ok = new Button { Content = info.ConfirmStr, Background = Brushes.Transparent };
                ok.Click += (_, _) => Close(true);
                ask.Children.Add(cancel);
                ask.Children.Add(ok);
                Grid.SetColumn(ok, 1);
            }

            Child = new StackPanel { Spacing = 8, Children = { body, ask } };
            Opacity = 0;
        }

        public void Show()
        {
            Opacity = 1;
            if (!_info.StaysOpen)
                StartTimer();
        }

        public void Close(bool confirmed, bool force = false)
        {
            if (!force && _info.ActionBeforeClose?.Invoke(confirmed) == false)
                return;
            _timer?.Stop();
            if (Parent is Panel panel)
                panel.Children.Remove(this);
            if (_globalOverlay?.Children.FirstOrDefault() is Panel stack && stack.Children.Count == 0)
                ClearGlobal();
        }

        private void StartTimer()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, _) =>
            {
                _ticks++;
                if (_ticks >= Math.Max(_info.WaitTime, MinWaitTime))
                    Close(true, force: true);
            };
            _timer.Start();
        }

        private static IBrush BrushFromResource(string primary, string fallback)
        {
            if (Application.Current?.TryGetResource(primary, out var brush) == true && brush is IBrush b)
                return b;
            if (Application.Current?.TryGetResource(fallback, out brush) == true && brush is IBrush f)
                return f;
            return Brushes.Gray;
        }
    }
}