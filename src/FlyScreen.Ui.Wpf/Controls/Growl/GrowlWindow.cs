using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Notification;

namespace FlyScreen.Ui.Controls;

/// <summary>置顶透明宿主窗：按内容高度显示，空白不铺满以免挡住主窗。</summary>
public sealed class GrowlWindow : Window
{
    internal Panel GrowlPanel { get; }

    internal GrowlWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowActivated = false;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        Width = 340;
        MaxWidth = 340;
        SizeToContent = SizeToContent.Height;
        Focusable = false;

        GrowlPanel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        Content = new Border
        {
            Background = Brushes.Transparent,
            Child = GrowlPanel
        };
    }

    /// <summary>Desktop/Global：定位到工作区（忽略 owner，避免误当成窗内）。</summary>
    internal void UpdateLayoutFor(GrowlTransitionMode mode, Window? owner)
    {
        _ = owner;
        Owner = null;
        var area = SystemParameters.WorkArea;
        MaxHeight = Math.Max(120, area.Height - 16);
        Top = area.Top + 8;

        var align = Growl.GetPanelHorizontalAlignment(mode);
        Left = align switch
        {
            HorizontalAlignment.Left => area.Left + 8,
            HorizontalAlignment.Center => area.Left + (area.Width - Width) * 0.5,
            _ => area.Right - Width - 8
        };

        Growl.SetTransitionMode(this, mode);
        Growl.SetTransitionMode(GrowlPanel, mode);
    }

    internal void EnsureVisible()
    {
        if (!IsVisible)
            Show();
    }

    internal void Relayout()
    {
        UpdateLayoutFor(Growl.GetTransitionMode(this), owner: null);
    }
}
