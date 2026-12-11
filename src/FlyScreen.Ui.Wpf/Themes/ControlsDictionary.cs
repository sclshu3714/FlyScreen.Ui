using System.Windows;
using FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Themes;

/// <summary>控件样式字典入口，对标 WPF-UI ControlsDictionary。</summary>
public sealed class ControlsDictionary : ResourceDictionary
{
    public ControlsDictionary()
    {
        FocusAssist.Install();
        Source = new Uri(
            "pack://application:,,,/FlyScreen.Ui.Wpf;component/Themes/Controls.xaml",
            UriKind.Absolute);
    }
}
