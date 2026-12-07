using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Notification;
using MauiButton = Microsoft.Maui.Controls.Button;
using MauiGrid = Microsoft.Maui.Controls.Grid;
using MauiLabel = Microsoft.Maui.Controls.Label;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>消息通知（对标 HandyControl Growl）。</summary>
public static class Growl
{
    private const int MinWaitTime = 2;
    private const string OverlayToken = "FlyScreen.Ui.GrowlGlobal";
    private static readonly Dictionary<string, Layout> TokenHosts = new(StringComparer.Ordinal);
    private static Layout? _defaultHost;
    private static Grid? _globalOverlay;
    private static GrowlTransitionMode _transitionMode = GrowlTransitionMode.Right2Left;

    public static readonly BindableProperty GrowlParentProperty =
        BindableProperty.CreateAttached("GrowlParent", typeof(bool), typeof(Growl), false,
            propertyChanged: (b, _, v) =>
            {
                if (v is true && b is Layout layout)
                    RegisterHost(layout, null);
            });

    public static readonly BindableProperty TokenProperty =
        BindableProperty.CreateAttached("Token", typeof(string), typeof(Growl), null,
            propertyChanged: (b, o, n) =>
            {
                if (b is not Layout layout) return;
                if (o is string oldKey && !string.IsNullOrEmpty(oldKey))
                    TokenHosts.Remove(oldKey);
                if (n is string newKey && !string.IsNullOrEmpty(newKey))
                    TokenHosts[newKey] = layout;
            });

    public static readonly BindableProperty ShowModeProperty =
        BindableProperty.CreateAttached("ShowMode", typeof(GrowlShowMode), typeof(Growl), GrowlShowMode.Append,
            defaultValueCreator: _ => GrowlShowMode.Append);

    public static readonly BindableProperty TransitionModeProperty =
        BindableProperty.CreateAttached("TransitionMode", typeof(GrowlTransitionMode), typeof(Growl),
            GrowlTransitionMode.Right2Left, propertyChanged: (_, _, v) =>
            {
                if (v is GrowlTransitionMode mode)
                    _transitionMode = mode;
            });

    public static void SetGrowlParent(BindableObject obj, bool value) => obj.SetValue(GrowlParentProperty, value);
    public static bool GetGrowlParent(BindableObject obj) => (bool)obj.GetValue(GrowlParentProperty);
    public static void SetToken(BindableObject obj, string? value) => obj.SetValue(TokenProperty, value);
    public static string? GetToken(BindableObject obj) => (string?)obj.GetValue(TokenProperty);
    public static void SetShowMode(BindableObject obj, GrowlShowMode value) => obj.SetValue(ShowModeProperty, value);
    public static GrowlShowMode GetShowMode(BindableObject obj) => (GrowlShowMode)obj.GetValue(ShowModeProperty);
    public static void SetTransitionMode(BindableObject obj, GrowlTransitionMode value) => obj.SetValue(TransitionModeProperty, value);
    public static GrowlTransitionMode GetTransitionMode(BindableObject obj) => (GrowlTransitionMode)obj.GetValue(TransitionModeProperty);

    public static void Success(string message, string? token = null) => Success(new GrowlInfo { Message = message, Token = token });
    public static void Success(GrowlInfo info) { Apply(info, GrowlInfoType.Success); Show(info, global: false); }
    public static void SuccessGlobal(string message) => SuccessGlobal(new GrowlInfo { Message = message });
    public static void SuccessGlobal(GrowlInfo info) { Apply(info, GrowlInfoType.Success); Show(info, global: true); }

    public static void Info(string message, string? token = null) => Info(new GrowlInfo { Message = message, Token = token });
    public static void Info(GrowlInfo info) { Apply(info, GrowlInfoType.Info); Show(info, global: false); }
    public static void InfoGlobal(string message) => InfoGlobal(new GrowlInfo { Message = message });
    public static void InfoGlobal(GrowlInfo info) { Apply(info, GrowlInfoType.Info); Show(info, global: true); }

    public static void Warning(string message, string? token = null) => Warning(new GrowlInfo { Message = message, Token = token });
    public static void Warning(GrowlInfo info) { Apply(info, GrowlInfoType.Warning); Show(info, global: false); }
    public static void WarningGlobal(string message) => WarningGlobal(new GrowlInfo { Message = message });
    public static void WarningGlobal(GrowlInfo info) { Apply(info, GrowlInfoType.Warning); Show(info, global: true); }

    public static void Error(string message, string? token = null) => Error(new GrowlInfo { Message = message, Token = token });
    public static void Error(GrowlInfo info) { Apply(info, GrowlInfoType.Error); Show(info, global: false); }
    public static void ErrorGlobal(string message) => ErrorGlobal(new GrowlInfo { Message = message });
    public static void ErrorGlobal(GrowlInfo info) { Apply(info, GrowlInfoType.Error); Show(info, global: true); }

    public static void Fatal(string message, string? token = null) => Fatal(new GrowlInfo { Message = message, Token = token });
    public static void Fatal(GrowlInfo info) { Apply(info, GrowlInfoType.Fatal); Show(info, global: false); }
    public static void FatalGlobal(string message) => FatalGlobal(new GrowlInfo { Message = message });
    public static void FatalGlobal(GrowlInfo info) { Apply(info, GrowlInfoType.Fatal); Show(info, global: true); }

    public static void Ask(string message, Func<bool, bool> action, string? token = null) =>
        Ask(new GrowlInfo { Message = message, ActionBeforeClose = action, Token = token });

    public static void Ask(GrowlInfo info) { Apply(info, GrowlInfoType.Ask); Show(info, global: false); }
    public static void AskGlobal(string message, Func<bool, bool> action) =>
        AskGlobal(new GrowlInfo { Message = message, ActionBeforeClose = action });

    public static void AskGlobal(GrowlInfo info) { Apply(info, GrowlInfoType.Ask); Show(info, global: true); }

    public static void Clear(string? token = null)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!string.IsNullOrEmpty(token) && TokenHosts.TryGetValue(token, out var host))
            {
                ClearHost(host);
                return;
            }

            if (_defaultHost is not null)
                ClearHost(_defaultHost);
        });
    }

    public static void ClearGlobal() => MainThread.BeginInvokeOnMainThread(() =>
    {
        if (_globalOverlay is null) return;
        if (_globalOverlay.Children.FirstOrDefault() is Layout stack)
            ClearHost(stack);
        OverlayHost.Remove(_globalOverlay);
        _globalOverlay = null;
    });

    private static void Apply(GrowlInfo info, GrowlInfoType type) => GrowlInfoDefaults.Apply(info, type);

    private static void Show(GrowlInfo info, bool global)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var host = global ? EnsureGlobalHost() : ResolveHost(info.Token);
            if (host is null) return;
            var card = new GrowlCard(info, _transitionMode);
            if (GetShowMode(host) == GrowlShowMode.Prepend)
                host.Children.Insert(0, card);
            else
                host.Children.Add(card);
            _ = card.ShowAsync();
        });
    }

    private static Layout ResolveHost(string? token)
    {
        if (!string.IsNullOrEmpty(token) && TokenHosts.TryGetValue(token, out var tokenHost))
            return tokenHost;
        _defaultHost ??= EnsurePageHost();
        return _defaultHost;
    }

    private static Layout EnsurePageHost()
    {
        var root = OverlayHost.Resolve()
                   ?? throw new InvalidOperationException("找不到可承载 Growl 的 ContentPage。");
        var column = new VerticalStackLayout
        {
            Spacing = 10,
            WidthRequest = 320,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(10),
            InputTransparent = false
        };
        var hit = new Grid { InputTransparent = true };
        hit.Children.Add(column);
        OverlayHost.Add(root, hit);
        RegisterHost(column, null);
        return column;
    }

    private static Layout EnsureGlobalHost()
    {
        if (_globalOverlay?.Children.FirstOrDefault() is Layout existing)
            return existing;

        var stack = new VerticalStackLayout
        {
            Spacing = 10,
            WidthRequest = 320,
            HorizontalOptions = HorizontalAlignmentFor(_transitionMode),
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(10),
            InputTransparent = false
        };

        _globalOverlay = new Grid
        {
            StyleId = OverlayToken,
            InputTransparent = true,
            Children = { stack }
        };
        var root = OverlayHost.Resolve()
                   ?? throw new InvalidOperationException("找不到可承载 Growl 的全局宿主。");
        OverlayHost.Add(root, _globalOverlay);
        return stack;
    }

    private static void RegisterHost(Layout host, string? _)
    {
        _defaultHost = host;
    }

    private static void ClearHost(Layout host)
    {
        foreach (var child in host.Children.OfType<GrowlCard>().ToList())
            child.Close(false, force: true);
    }

    private static LayoutOptions HorizontalAlignmentFor(GrowlTransitionMode mode) => mode switch
    {
        GrowlTransitionMode.Left2Right or GrowlTransitionMode.Left2RightWithFade => LayoutOptions.Start,
        GrowlTransitionMode.Bottom2Top or GrowlTransitionMode.Top2Bottom
            or GrowlTransitionMode.Bottom2TopWithFade or GrowlTransitionMode.Top2BottomWithFade => LayoutOptions.Center,
        _ => LayoutOptions.End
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
        private readonly GrowlTransitionMode _mode;
        private IDispatcherTimer? _timer;
        private int _ticks;

        public GrowlCard(GrowlInfo info, GrowlTransitionMode mode)
        {
            _info = info;
            _mode = mode;
            WidthRequest = 320;
            MaximumWidthRequest = 320;
            MinimumHeightRequest = 60;
            Padding = new Thickness(12);
            StrokeThickness = 1;
            Stroke = ThemeColors.Get("StrokeSecondary", Colors.LightGray);
            BackgroundColor = ThemeColors.Get("CardBackground", ThemeColors.Get("PopupBackground", Colors.White));
            Shadow = new Shadow { Brush = Colors.Black, Opacity = 0.12f, Radius = 12, Offset = new Point(0, 2) };

            var symbol = SymbolFor(info.Type);
            var iconColor = ThemeColors.Get(GrowlAppearance.BrushKeyFor(info.Type), Colors.DodgerBlue);
            var icon = new SymbolIcon { Symbol = symbol, IconSize = 22, Foreground = iconColor, VerticalOptions = LayoutOptions.Start };

            var message = new MauiLabel { Text = info.Message, LineBreakMode = LineBreakMode.WordWrap };
            message.SetDynamicResource(MauiLabel.TextColorProperty, "TextPrimary");

            var time = new MauiLabel
            {
                Text = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"),
                FontSize = 11,
                IsVisible = info.ShowDateTime,
                Margin = new Thickness(0, 4, 0, 0)
            };
            time.SetDynamicResource(MauiLabel.TextColorProperty, "TextSecondary");

            Border? close = null;
            if (info.ShowCloseButton)
            {
                close = FlyVisuals.CreateIconButton(Symbol.Close, () => Close(false), out var closeGlyph);
                closeGlyph.IconSize = 12;
            }

            var textCol = new VerticalStackLayout { Spacing = 0, Children = { message, time } };
            var body = new MauiGrid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            body.Add(icon, 0, 0);
            body.Add(textCol, 1, 0);
            if (close is not null)
                body.Add(close, 2, 0);

            var askRow = new MauiGrid { IsVisible = info.Type == GrowlInfoType.Ask, HeightRequest = 36, ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition() } };
            if (info.Type == GrowlInfoType.Ask)
            {
                var cancel = new MauiButton { Text = info.CancelStr, BackgroundColor = Colors.Transparent };
                cancel.Clicked += (_, _) => Close(false);
                var ok = new MauiButton { Text = info.ConfirmStr, BackgroundColor = Colors.Transparent };
                ok.Clicked += (_, _) => Close(true);
                askRow.Add(cancel, 0, 0);
                askRow.Add(ok, 1, 0);
            }

            Content = new VerticalStackLayout { Spacing = 8, Children = { body, askRow } };
            Opacity = 0;
            TranslationX = InitialOffsetX();
        }

        public async Task ShowAsync()
        {
            await RunTransition(open: true);
            if (!_info.StaysOpen)
                StartTimer();
        }

        public void Close(bool confirmed, bool force = false)
        {
            if (!force && _info.ActionBeforeClose?.Invoke(confirmed) == false)
                return;
            _timer?.Stop();
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await RunTransition(open: false);
                if (Parent is Layout layout)
                    layout.Children.Remove(this);
                if (_globalOverlay?.Children.FirstOrDefault() is Layout stack && stack.Children.Count == 0)
                    ClearGlobal();
            });
        }

        private void StartTimer()
        {
            var dispatcher = Dispatcher ?? Application.Current?.Dispatcher;
            if (dispatcher is null) return;
            _timer = dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.IsRepeating = true;
            _timer.Tick += (_, _) =>
            {
                _ticks++;
                if (_ticks >= Math.Max(_info.WaitTime, MinWaitTime))
                    Close(true, force: true);
            };
            _timer.Start();
        }

        private double InitialOffsetX() => _mode switch
        {
            GrowlTransitionMode.Left2Right or GrowlTransitionMode.Left2RightWithFade => -320,
            _ => 320
        };

        private async Task RunTransition(bool open)
        {
            var duration = 200u;
            if (_mode is GrowlTransitionMode.Fade or GrowlTransitionMode.Right2LeftWithFade
                or GrowlTransitionMode.Left2RightWithFade or GrowlTransitionMode.Bottom2TopWithFade
                or GrowlTransitionMode.Top2BottomWithFade)
                await this.FadeTo(open ? 1 : 0, duration);

            if (_mode is not GrowlTransitionMode.Fade)
                await this.TranslateTo(open ? 0 : InitialOffsetX(), 0, duration);
            else if (open)
                Opacity = 1;
        }
    }
}