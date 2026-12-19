using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AvaPoint = Avalonia.Point;
using AvaRect = Avalonia.Rect;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 设备屏幕置顶宿主：无边框、逐像素透明、Topmost 的顶层窗口，承载气泡菜单。
/// 位置与工作区均以 DIP 表示；光标位置取物理像素，由调用方按缩放换算。
/// </summary>
internal sealed class BubbleMenuScreenHost
{
    private readonly Border _shell = new() { Background = Brushes.Transparent };
    private Control? _originalParentContent;
    private Panel? _originalPanel;
    private int _originalIndex;

    public Window? Window { get; private set; }

    public bool IsOpen => Window is not null;

    /// <summary>窗口左上角（DIP）。</summary>
    public AvaPoint Position { get; private set; }

    /// <summary>屏幕工作区（DIP）。</summary>
    public AvaRect WorkArea { get; private set; }

    public PixelPoint CursorPosition => OperatingSystem.IsWindows() && GetCursorPos(out var p)
        ? new PixelPoint(p.X, p.Y)
        : default;

    public void Resize(double footprint)
    {
        if (Window is null)
            return;

        Window.Width = footprint;
        Window.Height = footprint;
    }

    public void Show(BubbleMenu menu, PixelPoint screenTopLeft)
    {
        if (Window is not null)
            return;

        var screens = TopLevel.GetTopLevel(menu)?.Screens;
        var screen = screens is null
            ? null
            : screens.ScreenFromPoint(screenTopLeft) ?? screens.Primary;

        var scaling = screen?.Scaling ?? 1d;
        var area = screen?.WorkingArea ?? new PixelRect(0, 0, 1920, 1080);
        WorkArea = new AvaRect(
            area.X / scaling, area.Y / scaling, area.Width / scaling, area.Height / scaling);
        Position = new AvaPoint(screenTopLeft.X / scaling, screenTopLeft.Y / scaling);

        Detach(menu);

        var window = new Window
        {
            SystemDecorations = SystemDecorations.None,
            CanResize = false,
            ShowInTaskbar = false,
            Topmost = true,
            Background = Brushes.Transparent,
            TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent },
            Content = _shell,
            SizeToContent = SizeToContent.Manual,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Position = screenTopLeft
        };
        window.Width = menu.Footprint;
        window.Height = menu.Footprint;
        _shell.Child = menu;
        Window = window;
        window.Show();
    }

    public void MoveTo(AvaPoint dipPosition)
    {
        if (Window is null)
            return;

        Position = dipPosition;
        var scaling = Window.RenderScaling <= 0 ? 1d : Window.RenderScaling;
        Window.Position = new PixelPoint(
            (int)Math.Round(dipPosition.X * scaling),
            (int)Math.Round(dipPosition.Y * scaling));
    }

    public void Close()
    {
        if (Window is null)
            return;

        var window = Window;
        Window = null;
        _shell.Child = null;
        window.Close();
        Restore();
    }

    private void Detach(BubbleMenu menu)
    {
        _originalPanel = null;
        _originalParentContent = null;

        switch (menu.Parent)
        {
            case Panel panel:
                _originalPanel = panel;
                _originalIndex = panel.Children.IndexOf(menu);
                panel.Children.Remove(menu);
                break;
            case ContentControl content:
                _originalParentContent = content.Content as Control;
                content.Content = null;
                break;
            case Decorator decorator:
                decorator.Child = null;
                break;
        }
    }

    private void Restore()
    {
        var menu = _shell.Child;
        _shell.Child = null;
        if (menu is null)
        {
            _originalPanel = null;
            _originalParentContent = null;
            return;
        }

        if (_originalPanel is { } panel)
        {
            var index = Math.Clamp(_originalIndex, 0, panel.Children.Count);
            panel.Children.Insert(index, menu);
        }
        else if (_originalParentContent is ContentControl content)
        {
            content.Content = menu;
        }

        _originalPanel = null;
        _originalParentContent = null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);
}

