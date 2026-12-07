using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Animation;
using FlyScreen.Ui.Notification;

namespace FlyScreen.Ui.Controls;

/// <summary>桌面级单条浮窗通知（对标 HandyControl Notification）。</summary>
public sealed class Notification : Window
{
    private const int DefaultWaitSeconds = 6;
    private int _tickCount;
    private System.Windows.Threading.DispatcherTimer? _timerClose;
    private NotificationShowAnimation _showAnimation;
    private bool _shouldClose;

    public Notification()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ShowInTaskbar = false;
        Topmost = true;
        Background = System.Windows.Media.Brushes.Transparent;
    }

    public static Notification Show(object content, NotificationShowAnimation showAnimation = NotificationShowAnimation.None,
        bool staysOpen = false, int waitSeconds = DefaultWaitSeconds)
    {
        var notification = new Notification
        {
            Content = content,
            Opacity = 0,
            _showAnimation = showAnimation
        };
        notification.Show();

        var area = SystemParameters.WorkArea;
        notification.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var leftMax = area.Right - notification.DesiredSize.Width;
        var topMax = area.Bottom - notification.DesiredSize.Height;

        switch (showAnimation)
        {
            case NotificationShowAnimation.HorizontalMove:
                notification.Opacity = 1;
                notification.Left = area.Right;
                notification.Top = topMax;
                notification.BeginAnimation(LeftProperty, CreateAnim(leftMax));
                break;
            case NotificationShowAnimation.VerticalMove:
                notification.Opacity = 1;
                notification.Left = leftMax;
                notification.Top = area.Bottom;
                notification.BeginAnimation(TopProperty, CreateAnim(topMax));
                break;
            case NotificationShowAnimation.Fade:
                notification.Left = leftMax;
                notification.Top = topMax;
                notification.BeginAnimation(OpacityProperty, CreateAnim(1));
                break;
            default:
                notification.Opacity = 1;
                notification.Left = leftMax;
                notification.Top = topMax;
                break;
        }

        if (!staysOpen)
            notification.StartTimer(waitSeconds);
        return notification;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_shouldClose)
            return;

        var area = SystemParameters.WorkArea;
        switch (_showAnimation)
        {
            case NotificationShowAnimation.HorizontalMove:
            {
                var h = CreateAnim(area.Right);
                h.Completed += (_, _) =>
                {
                    _shouldClose = true;
                    Close();
                };
                BeginAnimation(LeftProperty, h);
                e.Cancel = true;
                break;
            }
            case NotificationShowAnimation.VerticalMove:
            {
                var v = CreateAnim(area.Bottom);
                v.Completed += (_, _) =>
                {
                    _shouldClose = true;
                    Close();
                };
                BeginAnimation(TopProperty, v);
                e.Cancel = true;
                break;
            }
            case NotificationShowAnimation.Fade:
            {
                var f = CreateAnim(0);
                f.Completed += (_, _) =>
                {
                    _shouldClose = true;
                    Close();
                };
                BeginAnimation(OpacityProperty, f);
                e.Cancel = true;
                break;
            }
        }
    }

    private void StartTimer(int waitSeconds)
    {
        _timerClose = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timerClose.Tick += (_, _) =>
        {
            if (IsMouseOver)
            {
                _tickCount = 0;
                return;
            }

            _tickCount++;
            if (_tickCount >= waitSeconds)
            {
                _shouldClose = true;
                Close();
            }
        };
        _timerClose.Start();
    }

    private static DoubleAnimation CreateAnim(double to) => new(to, new Duration(TimeSpan.FromMilliseconds(200)))
    {
        EasingFunction = new PowerEase { EasingMode = EasingMode.EaseInOut }
    };
}