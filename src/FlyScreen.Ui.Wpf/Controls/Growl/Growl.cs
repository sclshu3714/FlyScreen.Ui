using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using FlyScreen.Ui.Notification;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 消息通知静态入口（对标 HandyControl Growl）。
/// 窗口内：主窗覆盖层；Desktop/Global：置顶 <see cref="GrowlWindow"/>。
/// </summary>
public static partial class Growl
{
    private const double PanelWidth = 340;
    private static GrowlWindow? _desktopHost;
    private static Panel? _registeredParent;
    private static readonly Dictionary<string, Panel> TokenPanels = new(StringComparer.Ordinal);
    private static readonly ConditionalWeakTable<Window, WindowGrowlHost> WindowHosts = new();

    public static readonly DependencyProperty GrowlParentProperty = DependencyProperty.RegisterAttached(
        "GrowlParent", typeof(bool), typeof(Growl), new PropertyMetadata(false, OnGrowlParentChanged));

    public static readonly DependencyProperty ShowModeProperty = DependencyProperty.RegisterAttached(
        "ShowMode", typeof(GrowlShowMode), typeof(Growl),
        new FrameworkPropertyMetadata(GrowlShowMode.Append, FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty TransitionModeProperty = DependencyProperty.RegisterAttached(
        "TransitionMode", typeof(GrowlTransitionMode), typeof(Growl),
        new FrameworkPropertyMetadata(GrowlTransitionMode.Top2BottomWithFade, FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty TokenProperty = DependencyProperty.RegisterAttached(
        "Token", typeof(string), typeof(Growl), new PropertyMetadata(null, OnTokenChanged));

    public static void SetGrowlParent(DependencyObject element, bool value) => element.SetValue(GrowlParentProperty, value);
    public static bool GetGrowlParent(DependencyObject element) => (bool)element.GetValue(GrowlParentProperty);
    public static void SetShowMode(DependencyObject element, GrowlShowMode value) => element.SetValue(ShowModeProperty, value);
    public static GrowlShowMode GetShowMode(DependencyObject element) => (GrowlShowMode)element.GetValue(ShowModeProperty);
    public static void SetTransitionMode(DependencyObject element, GrowlTransitionMode value) => element.SetValue(TransitionModeProperty, value);
    public static GrowlTransitionMode GetTransitionMode(DependencyObject element) => (GrowlTransitionMode)element.GetValue(TransitionModeProperty);
    public static void SetToken(DependencyObject element, string? value) => element.SetValue(TokenProperty, value);
    public static string? GetToken(DependencyObject element) => (string?)element.GetValue(TokenProperty);

    public static HorizontalAlignment GetPanelHorizontalAlignment(GrowlTransitionMode mode) => mode switch
    {
        GrowlTransitionMode.Right2Left or GrowlTransitionMode.Right2LeftWithFade => HorizontalAlignment.Right,
        GrowlTransitionMode.Left2Right or GrowlTransitionMode.Left2RightWithFade => HorizontalAlignment.Left,
        GrowlTransitionMode.Bottom2Top or GrowlTransitionMode.Bottom2TopWithFade
            or GrowlTransitionMode.Top2Bottom or GrowlTransitionMode.Top2BottomWithFade => HorizontalAlignment.Center,
        _ => HorizontalAlignment.Right
    };

    #region API

    public static void Success(string message, string? token = null) =>
        Success(new GrowlInfo { Message = message, Token = token });

    public static void Success(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Success);
        Show(info, desktop: false);
    }

    public static void SuccessGlobal(string message) => SuccessGlobal(new GrowlInfo { Message = message });
    public static void SuccessGlobal(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Success);
        Show(info, desktop: true);
    }

    public static void Info(string message, string? token = null) =>
        Info(new GrowlInfo { Message = message, Token = token });

    public static void Info(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Info);
        Show(info, desktop: false);
    }

    public static void InfoGlobal(string message) => InfoGlobal(new GrowlInfo { Message = message });
    public static void InfoGlobal(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Info);
        Show(info, desktop: true);
    }

    public static void Warning(string message, string? token = null) =>
        Warning(new GrowlInfo { Message = message, Token = token });

    public static void Warning(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Warning);
        Show(info, desktop: false);
    }

    public static void WarningGlobal(string message) => WarningGlobal(new GrowlInfo { Message = message });
    public static void WarningGlobal(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Warning);
        Show(info, desktop: true);
    }

    public static void Error(string message, string? token = null) =>
        Error(new GrowlInfo { Message = message, Token = token });

    public static void Error(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Error);
        Show(info, desktop: false);
    }

    public static void ErrorGlobal(string message) => ErrorGlobal(new GrowlInfo { Message = message });
    public static void ErrorGlobal(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Error);
        Show(info, desktop: true);
    }

    public static void Fatal(string message, string? token = null) =>
        Fatal(new GrowlInfo { Message = message, Token = token });

    public static void Fatal(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Fatal);
        Show(info, desktop: false);
    }

    public static void FatalGlobal(string message) => FatalGlobal(new GrowlInfo { Message = message });
    public static void FatalGlobal(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Fatal);
        Show(info, desktop: true);
    }

    public static void Ask(string message, Func<bool, bool> actionBeforeClose, string? token = null) =>
        Ask(new GrowlInfo { Message = message, ActionBeforeClose = actionBeforeClose, Token = token });

    public static void Ask(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Ask);
        Show(info, desktop: false);
    }

    public static void AskGlobal(string message, Func<bool, bool> actionBeforeClose) =>
        AskGlobal(new GrowlInfo { Message = message, ActionBeforeClose = actionBeforeClose });

    public static void AskGlobal(GrowlInfo info)
    {
        Prepare(info, GrowlInfoType.Ask);
        Show(info, desktop: true);
    }

    public static void Clear(string? token = null)
    {
        RunOnUi(() =>
        {
            if (!string.IsNullOrEmpty(token) && TokenPanels.TryGetValue(token!, out var panel))
            {
                ClearPanel(panel);
                return;
            }

            if (_registeredParent is not null)
            {
                ClearPanel(_registeredParent);
                return;
            }

            var owner = GetOwnerWindow();
            if (owner is not null && WindowHosts.TryGetValue(owner, out var host))
                ClearPanel(host.Stack);
        });
    }

    public static void ClearGlobal()
    {
        RunOnUi(() =>
        {
            if (_desktopHost is null) return;
            ClearPanel(_desktopHost.GrowlPanel);
            _desktopHost.Close();
            _desktopHost = null;
        });
    }

    #endregion

    private static void Prepare(GrowlInfo info, GrowlInfoType type) => GrowlInfoDefaults.Apply(info, type);

    private static void Show(GrowlInfo info, bool desktop)
    {
        RunOnUi(() =>
        {
            if (!string.IsNullOrEmpty(info.Token) && TokenPanels.TryGetValue(info.Token!, out var tokenPanel))
            {
                AddCard(tokenPanel, info);
                return;
            }

            var owner = GetOwnerWindow();
            var mode = owner is not null ? GetTransitionMode(owner) : GrowlTransitionMode.Top2BottomWithFade;
            var prepend = mode is GrowlTransitionMode.Bottom2Top or GrowlTransitionMode.Bottom2TopWithFade;

            if (desktop)
            {
                _desktopHost ??= new GrowlWindow();
                _desktopHost.UpdateLayoutFor(mode, owner: null);
                _desktopHost.EnsureVisible();
                AddCard(_desktopHost.GrowlPanel, info, prepend);
                return;
            }

            // 窗口内：优先显式 GrowlParent，否则注入主窗覆盖层（绝不走桌面窗）
            var panel = ResolveWindowPanel(owner, mode);
            AddCard(panel, info, prepend);
        });
    }

    private static Panel ResolveWindowPanel(Window? owner, GrowlTransitionMode mode)
    {
        if (_registeredParent is not null)
        {
            ApplyWindowStackLayout(_registeredParent, owner, mode);
            return _registeredParent;
        }

        if (owner is null)
        {
            // 无主窗时退回桌面，避免丢消息
            _desktopHost ??= new GrowlWindow();
            _desktopHost.UpdateLayoutFor(mode, owner: null);
            _desktopHost.EnsureVisible();
            return _desktopHost.GrowlPanel;
        }

        if (WindowHosts.TryGetValue(owner, out var existing))
        {
            ApplyWindowStackLayout(existing.Stack, owner, mode);
            return existing.Stack;
        }

        var stack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Width = PanelWidth
        };
        ApplyWindowStackLayout(stack, owner, mode);

        var overlay = new GrowlHitThroughPanel
        {
            IsHitTestVisible = true,
            Background = Brushes.Transparent
        };
        overlay.Children.Add(stack);
        Panel.SetZIndex(overlay, short.MaxValue);

        InjectOverlay(owner, overlay);
        var host = new WindowGrowlHost(overlay, stack);
        WindowHosts.Add(owner, host);
        owner.Closed += (_, _) =>
        {
            ClearPanel(stack);
            WindowHosts.Remove(owner);
        };
        return stack;
    }

    /// <summary>
    /// 顶部避开标题栏，底部避开状态栏；按 TransitionMode 贴顶或贴底。
    /// </summary>
    private static void ApplyWindowStackLayout(Panel stack, Window? owner, GrowlTransitionMode mode)
    {
        var bottom = mode is GrowlTransitionMode.Bottom2Top or GrowlTransitionMode.Bottom2TopWithFade;
        stack.HorizontalAlignment = GetPanelHorizontalAlignment(mode);
        stack.VerticalAlignment = bottom ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        SetTransitionMode(stack, mode);

        var topInset = owner is null ? 0 : MeasureTitleBarHeight(owner);
        var bottomInset = owner is null ? 0 : MeasureStatusBarHeight(owner);
        const double gap = 8;
        stack.Margin = bottom
            ? new Thickness(0, gap, 0, bottomInset + gap)
            : new Thickness(0, topInset + gap, 0, gap);
    }

    private static double MeasureTitleBarHeight(Window window)
    {
        var titleBar = FindVisualChild<TitleBar>(window);
        if (titleBar is { IsVisible: true })
        {
            var h = titleBar.ActualHeight;
            if (h <= 0) h = titleBar.Height;
            if (double.IsNaN(h) || h <= 0) h = titleBar.MinHeight;
            if (!double.IsNaN(h) && h > 0) return h;
            return 40; // TitleBar 默认样式高度
        }

        return 0;
    }

    private static double MeasureStatusBarHeight(Window window)
    {
        // 兼容 WPF StatusBar、名称 StatusBar，或 Dock=Bottom 的底栏控件
        var statusBar = FindVisualChildByName(window, "StatusBar")
                        ?? FindVisualChildByTypeName(window, "StatusBar");
        if (statusBar is { IsVisible: true })
            return EffectiveHeight(statusBar);

        // DockPanel 底部停靠的常见底栏
        var docked = FindBottomDockedChrome(window);
        return docked is null ? 0 : EffectiveHeight(docked);
    }

    private static double EffectiveHeight(FrameworkElement fe)
    {
        var h = fe.ActualHeight;
        if (h <= 0)
        {
            h = fe.Height;
            if (double.IsNaN(h) || h <= 0) h = fe.MinHeight;
        }

        return !double.IsNaN(h) && h > 0 ? h : 0;
    }

    private static FrameworkElement? FindVisualChildByTypeName(DependencyObject root, string typeName)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement fe &&
                string.Equals(fe.GetType().Name, typeName, StringComparison.Ordinal))
                return fe;
            var nested = FindVisualChildByTypeName(child, typeName);
            if (nested is not null)
                return nested;
        }

        return null;
    }

    private static FrameworkElement? FindBottomDockedChrome(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement fe &&
                DockPanel.GetDock(fe) == Dock.Bottom &&
                fe is not GrowlHitThroughPanel &&
                fe is not GrowlCard)
            {
                var h = EffectiveHeight(fe);
                // 仅把较矮的底栏当作状态栏（排除主内容）
                if (h is > 0 and <= 64)
                    return fe;
            }

            var nested = FindBottomDockedChrome(child);
            if (nested is not null)
                return nested;
        }

        return null;
    }

    private static T? FindVisualChild<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                return match;
            var nested = FindVisualChild<T>(child);
            if (nested is not null)
                return nested;
        }

        return null;
    }

    private static FrameworkElement? FindVisualChildByName(DependencyObject root, string name)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement fe &&
                string.Equals(fe.Name, name, StringComparison.OrdinalIgnoreCase))
                return fe;
            var nested = FindVisualChildByName(child, name);
            if (nested is not null)
                return nested;
        }

        return null;
    }

    private static void InjectOverlay(Window window, FrameworkElement overlay)
    {
        switch (window.Content)
        {
            case Grid grid:
                Grid.SetRow(overlay, 0);
                Grid.SetColumn(overlay, 0);
                if (grid.RowDefinitions.Count > 0)
                    Grid.SetRowSpan(overlay, Math.Max(1, grid.RowDefinitions.Count));
                if (grid.ColumnDefinitions.Count > 0)
                    Grid.SetColumnSpan(overlay, Math.Max(1, grid.ColumnDefinitions.Count));
                grid.Children.Add(overlay);
                break;

            case Panel panel:
            {
                // DockPanel / StackPanel 等：包一层 Grid，避免破坏原布局度量
                var root = new Grid();
                window.Content = null;
                root.Children.Add(panel);
                root.Children.Add(overlay);
                window.Content = root;
                break;
            }

            case UIElement content:
            {
                var root = new Grid();
                window.Content = null;
                root.Children.Add(content);
                root.Children.Add(overlay);
                window.Content = root;
                break;
            }

            default:
                window.Content = overlay;
                break;
        }
    }

    private static void AddCard(Panel panel, GrowlInfo info, bool prepend = false)
    {
        var card = new GrowlCard(info);
        card.Closed += (_, _) =>
        {
            if (ReferenceEquals(panel, _desktopHost?.GrowlPanel) && panel.Children.Count == 0)
            {
                _desktopHost?.Close();
                _desktopHost = null;
            }
        };

        if (prepend || GetShowMode(panel) == GrowlShowMode.Prepend)
            panel.Children.Insert(0, card);
        else
            panel.Children.Add(card);

        if (ReferenceEquals(panel, _desktopHost?.GrowlPanel))
            _desktopHost?.Relayout();
    }

    private static void ClearPanel(Panel panel)
    {
        foreach (var card in panel.Children.OfType<GrowlCard>().ToList())
            card.ForceClose();
        panel.Children.Clear();
    }

    private static void OnGrowlParentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Panel panel) return;
        if (e.NewValue is true)
            _registeredParent = panel;
        else if (ReferenceEquals(_registeredParent, panel))
            _registeredParent = null;
    }

    private static void OnTokenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Panel panel) return;
        if (e.OldValue is string oldToken && !string.IsNullOrEmpty(oldToken))
            TokenPanels.Remove(oldToken);
        if (e.NewValue is string newToken && !string.IsNullOrEmpty(newToken))
            TokenPanels[newToken] = panel;
    }

    private static Window? GetOwnerWindow()
    {
        var app = Application.Current;
        if (app is null) return null;
        return app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w is not GrowlWindow)
               ?? app.MainWindow
               ?? app.Windows.OfType<Window>().FirstOrDefault(w => w is not GrowlWindow);
    }

    private static void RunOnUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        if (dispatcher.CheckAccess())
            action();
        else
            dispatcher.Invoke(action);
    }

    private sealed class WindowGrowlHost
    {
        public GrowlHitThroughPanel Overlay { get; }
        public StackPanel Stack { get; }

        public WindowGrowlHost(GrowlHitThroughPanel overlay, StackPanel stack)
        {
            Overlay = overlay;
            Stack = stack;
        }
    }
}
