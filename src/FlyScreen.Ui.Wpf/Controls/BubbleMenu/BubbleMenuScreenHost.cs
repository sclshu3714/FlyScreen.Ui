using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 气泡菜单「设备屏幕置顶」宿主：无边框、逐像素透明、置顶的独立窗口，
/// 把 <see cref="BubbleMenu"/> 从原父级摘下放进该窗口，可拖到桌面任意位置、压在其它应用之上。
/// 关闭时还原到原父级与原位置。
/// </summary>
public sealed class BubbleMenuScreenHost
{
    private Window? _window;
    private BubbleMenu? _menu;
    private Panel? _originalParent;
    private int _originalIndex = -1;
    private double _originalLeft;
    private double _originalTop;

    public bool IsOpen => _window is not null;

    public Window? Window => _window;

    /// <summary>屏幕工作区（已避开任务栏），吸附以它为边界。</summary>
    public Rect WorkArea => SystemParameters.WorkArea;

    public Point Position => _window is null ? new Point(0, 0) : new Point(_window.Left, _window.Top);

    /// <summary>弹出到屏幕。返回是否成功。</summary>
    public bool Show(BubbleMenu menu, Point screenTopLeft)
    {
        if (_window is not null)
        {
            if (!ReferenceEquals(_menu, menu))
            {
                Close();
                return Show(menu, screenTopLeft);
            }

            MoveTo(screenTopLeft);
            return true;
        }

        _menu = menu;
        DetachFromParent(menu);

        var win = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            Topmost = true,
            ShowInTaskbar = false,
            SizeToContent = SizeToContent.Manual,
            Width = menu.Footprint,
            Height = menu.Footprint,
            Left = screenTopLeft.X,
            Top = screenTopLeft.Y,
            Content = menu,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        win.Closed += OnWindowClosed;

        _window = win;
        win.Show();
        return true;
    }

    public void MoveTo(Point screenTopLeft)
    {
        if (_window is null)
            return;

        _window.Left = screenTopLeft.X;
        _window.Top = screenTopLeft.Y;
    }

    public void Resize(double footprint)
    {
        if (_window is null)
            return;

        _window.Width = footprint;
        _window.Height = footprint;
    }

    public void Close()
    {
        var win = _window;
        _window = null;
        if (win is not null)
        {
            win.Closed -= OnWindowClosed;
            win.Content = null;
            try { win.Close(); } catch { /* 已关闭 */ }
        }

        RestoreToParent();
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        if (_window is not null)
            Close();
    }

    private void DetachFromParent(BubbleMenu menu)
    {
        _originalParent = null;
        _originalIndex = -1;

        if (menu.Parent is not Panel panel)
            return;

        _originalParent = panel;
        _originalIndex = panel.Children.IndexOf(menu);
        _originalLeft = Canvas.GetLeft(menu);
        _originalTop = Canvas.GetTop(menu);
        panel.Children.Remove(menu);
    }

    private void RestoreToParent()
    {
        var menu = _menu;
        _menu = null;
        if (menu is null)
            return;

        var panel = _originalParent;
        _originalParent = null;
        if (panel is null)
            return;

        if (!panel.Children.Contains(menu))
        {
            var index = Math.Clamp(_originalIndex, 0, panel.Children.Count);
            panel.Children.Insert(index, menu);
        }

        if (!double.IsNaN(_originalLeft))
            Canvas.SetLeft(menu, _originalLeft);
        if (!double.IsNaN(_originalTop))
            Canvas.SetTop(menu, _originalTop);
    }
}
