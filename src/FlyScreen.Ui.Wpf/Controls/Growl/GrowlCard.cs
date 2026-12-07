using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Notification;
using FlyScreen.Ui.Typography;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 单条消息卡片（代码构建视觉树，主题刷走 DynamicResource）。
/// </summary>
public sealed class GrowlCard : Border
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _ticks;
    private readonly int _waitTime;
    private readonly bool _staysOpen;
    private readonly Func<bool, bool>? _beforeClose;
    private readonly Button _closeBtn;
    private bool _closing;

    public GrowlCard(GrowlInfo info)
    {
        _waitTime = Math.Max(2, info.WaitTime);
        _staysOpen = info.StaysOpen;
        _beforeClose = info.ActionBeforeClose;

        Width = 320;
        MaxWidth = 320;
        Margin = new Thickness(10, 10, 10, 0);
        Padding = new Thickness(0);
        CornerRadius = new CornerRadius(8);
        SnapsToDevicePixels = true;
        BorderThickness = new Thickness(1);
        SetResourceReference(BackgroundProperty, "CardBackgroundBrush");
        SetResourceReference(BorderBrushProperty, "StrokeSecondaryBrush");
        Effect = new DropShadowEffect
        {
            BlurRadius = 16,
            ShadowDepth = 2,
            Opacity = 0.28,
            Color = Colors.Black
        };

        var accentKey = GrowlAppearance.BrushKeyFor(info.Type);

        _closeBtn = new Button
        {
            Appearance = ControlAppearance.Transparent,
            Width = 28,
            Height = 28,
            MinWidth = 0,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Top,
            Visibility = Visibility.Collapsed,
            Icon = new SymbolIcon(Symbol.Close) { FontSize = 12 },
            ShowContent = false
        };
        _closeBtn.Click += (_, _) => RequestClose(false);

        // Segoe Fluent Icons：与 HandyControl 信息/成功/警告/错误/询问字形一致
        var icon = new System.Windows.Controls.TextBlock
        {
            Text = GlyphFor(info.Type),
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = 20,
            Margin = new Thickness(0, 2, 12, 0),
            VerticalAlignment = VerticalAlignment.Top,
            Width = 24,
            TextAlignment = TextAlignment.Center
        };
        icon.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, accentKey);

        var message = new TextBlock
        {
            Text = info.Message,
            FontTypography = FontTypography.Body,
            TextWrapping = TextWrapping.Wrap
        };
        message.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "TextPrimaryBrush");

        var time = new TextBlock
        {
            Text = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"),
            FontTypography = FontTypography.Caption,
            Margin = new Thickness(0, 4, 0, 0),
            Visibility = info.ShowDateTime ? Visibility.Visible : Visibility.Collapsed
        };
        time.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "TextSecondaryBrush");

        var body = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(message);
        body.Children.Add(time);

        var top = new Grid { Margin = new Thickness(14, 12, 8, 12) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(icon, 0);
        Grid.SetColumn(body, 1);
        Grid.SetColumn(_closeBtn, 2);
        top.Children.Add(icon);
        top.Children.Add(body);
        top.Children.Add(_closeBtn);

        var askPanel = new Grid
        {
            Height = 40,
            Visibility = info.Type == GrowlInfoType.Ask ? Visibility.Visible : Visibility.Collapsed
        };
        askPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        askPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var cancel = MakeAskButton(info.CancelStr, "DangerBrush", () => RequestClose(false));
        var confirm = MakeAskButton(info.ConfirmStr, "AccentBrush", () => RequestClose(true));
        Grid.SetColumn(cancel, 0);
        Grid.SetColumn(confirm, 1);
        askPanel.Children.Add(cancel);
        askPanel.Children.Add(confirm);

        var root = new DockPanel();
        DockPanel.SetDock(askPanel, Dock.Bottom);
        root.Children.Add(askPanel);
        root.Children.Add(top);
        Child = root;

        MouseEnter += (_, _) =>
        {
            if (info.ShowCloseButton)
                _closeBtn.Visibility = Visibility.Visible;
            _ticks = 0;
        };
        MouseLeave += (_, _) => _closeBtn.Visibility = Visibility.Collapsed;

        _timer.Tick += (_, _) =>
        {
            if (IsMouseOver)
            {
                _ticks = 0;
                return;
            }

            _ticks++;
            if (_ticks >= _waitTime)
                RequestClose(true);
        };

        if (!_staysOpen)
            _timer.Start();

        Loaded += (_, _) => PlayEnter();
    }

    public event EventHandler? Closed;

    private void RequestClose(bool confirmed)
    {
        if (_closing) return;
        if (_beforeClose?.Invoke(confirmed) == false)
            return;
        _closing = true;
        _timer.Stop();
        PlayExit(() =>
        {
            if (Parent is Panel panel)
                panel.Children.Remove(this);
            Closed?.Invoke(this, EventArgs.Empty);
        });
    }

    internal void ForceClose()
    {
        _closing = true;
        _timer.Stop();
        if (Parent is Panel panel)
            panel.Children.Remove(this);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void PlayEnter()
    {
        var host = Window.GetWindow(this);
        var mode = Growl.GetTransitionMode(host ?? (DependencyObject?)Application.Current?.MainWindow
            ?? this);
        var tx = new TranslateTransform();
        RenderTransform = tx;
        double fromX = 0, fromY = 0;
        switch (mode)
        {
            case GrowlTransitionMode.Right2Left:
            case GrowlTransitionMode.Right2LeftWithFade:
                fromX = 40; break;
            case GrowlTransitionMode.Left2Right:
            case GrowlTransitionMode.Left2RightWithFade:
                fromX = -40; break;
            case GrowlTransitionMode.Top2Bottom:
            case GrowlTransitionMode.Top2BottomWithFade:
                fromY = -40; break;
            case GrowlTransitionMode.Bottom2Top:
            case GrowlTransitionMode.Bottom2TopWithFade:
                fromY = 40; break;
        }

        var fade = mode.ToString().Contains("Fade", StringComparison.Ordinal) || mode == GrowlTransitionMode.Fade;
        Opacity = fade ? 0 : 1;
        tx.X = fromX;
        tx.Y = fromY;

        var duration = TimeSpan.FromMilliseconds(280);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        tx.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(fromX, 0, duration) { EasingFunction = ease });
        tx.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(fromY, 0, duration) { EasingFunction = ease });
        if (fade)
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration));
    }

    private void PlayExit(Action done)
    {
        var anim = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(180));
        anim.Completed += (_, _) => done();
        BeginAnimation(OpacityProperty, anim);
    }

    private static Button MakeAskButton(string text, string brushKey, Action click)
    {
        var label = new TextBlock
        {
            Text = text,
            FontTypography = FontTypography.BodyStrong,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        label.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, brushKey);

        var btn = new Button
        {
            Appearance = ControlAppearance.Transparent,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = 40,
            MinWidth = 0,
            Padding = new Thickness(0),
            Content = label
        };
        btn.Click += (_, _) => click();
        return btn;
    }

    private static string GlyphFor(GrowlInfoType type) => type switch
    {
        GrowlInfoType.Success => "\uE73E", // CheckMark
        GrowlInfoType.Warning => "\uE7BA", // Warning
        GrowlInfoType.Error => "\uEA39",   // ErrorBadge
        GrowlInfoType.Fatal => "\uEA39",
        GrowlInfoType.Ask => "\uE9CE",     // StatusCircleQuestionMark
        _ => "\uE946"                      // Info
    };
}
