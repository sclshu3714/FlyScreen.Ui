using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using FlyScreen.Ui.Appearance;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 基础 UserControl：保留 Avalonia <see cref="UserControl"/> 能力，并接入主题切换。
/// </summary>
public class FlyUserControl : UserControl
{
    public FlyUserControl()
    {
        FlyTheme.Track(this, () => OnThemeChanged(ThemeService.Current));
    }

    /// <summary>主题变更时调用；派生类可刷新自绘/缓存刷。</summary>
    protected virtual void OnThemeChanged(ApplicationTheme theme)
    {
        if (IsSet(TextElement.ForegroundProperty))
            return;
        if (AvaApp.Current?.TryGetResource("TextPrimaryBrush", ActualThemeVariant, out var v) == true &&
            v is IBrush brush)
            Foreground = brush;
    }
}
