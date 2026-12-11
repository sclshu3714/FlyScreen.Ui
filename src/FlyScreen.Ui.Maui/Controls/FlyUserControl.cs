using FlyScreen.Ui.Appearance;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 基础用户控件（MAUI 对应 ContentView）：保留布局/内容能力，并接入主题切换。
/// </summary>
public class FlyUserControl : ContentView
{
    public FlyUserControl()
    {
        FlyVisuals.TrackTheme(this, () => OnThemeChanged(ThemeService.Current));
    }

    /// <summary>主题变更时调用；派生类可刷新自绘颜色。</summary>
    protected virtual void OnThemeChanged(ApplicationTheme theme)
    {
    }
}
