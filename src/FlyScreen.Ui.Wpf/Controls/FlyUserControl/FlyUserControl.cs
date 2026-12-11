using System.Windows;
using System.Windows.Controls;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Themes;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 基础 UserControl：保留 WPF <see cref="UserControl"/> 全部能力，并接入主题切换回调与默认前景色。
/// </summary>
public class FlyUserControl : UserControl
{
    static FlyUserControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(FlyUserControl),
            new FrameworkPropertyMetadata(typeof(FlyUserControl)));
    }

    public FlyUserControl()
    {
        // 未本地设置时跟随主题文字色；背景由宿主/页面决定，避免强制铺底
        if (ReadLocalValue(ForegroundProperty) == DependencyProperty.UnsetValue)
            SetResourceReference(ForegroundProperty, "TextPrimaryBrush");

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ThemeService.Changed -= OnThemeServiceChanged;
        ThemeService.Changed += OnThemeServiceChanged;
        OnThemeChanged(ThemeService.Current);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) =>
        ThemeService.Changed -= OnThemeServiceChanged;

    private void OnThemeServiceChanged(object? sender, ApplicationTheme theme) =>
        OnThemeChanged(theme);

    /// <summary>主题变更时调用；派生类可刷新自绘/缓存刷。</summary>
    protected virtual void OnThemeChanged(ApplicationTheme theme)
    {
    }
}
