using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Notification;

namespace FlyScreen.Ui.Gallery.Windows;

public partial class GrowlDemoWindow : FluentWindow
{
    private const string Token = "GrowlDemoToken";

    public GrowlDemoWindow()
    {
        InitializeComponent();
        BtnInfo.Click += (_, _) => Growl.Info("Token 面板消息", Token);
        BtnAsk.Click += (_, _) => Growl.Ask("Token 询问：是否继续？", _ => true, Token);
        BtnClear.Click += (_, _) => Growl.Clear(Token);
    }
}
