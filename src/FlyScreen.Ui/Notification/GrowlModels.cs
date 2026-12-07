namespace FlyScreen.Ui.Notification;

/// <summary>消息类型（对标 HandyControl InfoType）。</summary>
public enum GrowlInfoType
{
    Success = 0,
    Info = 1,
    Warning = 2,
    Error = 3,
    Fatal = 4,
    Ask = 5
}

/// <summary>进出场过渡（对标 HandyControl TransitionMode）。</summary>
public enum GrowlTransitionMode
{
    Right2Left = 0,
    Left2Right = 1,
    Bottom2Top = 2,
    Top2Bottom = 3,
    Right2LeftWithFade = 4,
    Left2RightWithFade = 5,
    Bottom2TopWithFade = 6,
    Top2BottomWithFade = 7,
    Fade = 8
}

/// <summary>面板追加方向。</summary>
public enum GrowlShowMode
{
    Append = 0,
    Prepend = 1
}

/// <summary>桌面浮层窗口动画（对标 HandyControl ShowAnimation / Notification）。</summary>
public enum NotificationShowAnimation
{
    None = 0,
    HorizontalMove = 1,
    VerticalMove = 2,
    Fade = 3
}

/// <summary>Growl 显示参数（对标 HandyControl GrowlInfo）。</summary>
public sealed class GrowlInfo
{
    public string Message { get; set; } = string.Empty;
    public string? Title { get; set; }
    public bool ShowDateTime { get; set; } = true;
    public int WaitTime { get; set; } = 6;
    public string CancelStr { get; set; } = "取消";
    public string ConfirmStr { get; set; } = "确定";
    /// <summary>关闭前回调；参数为是否确认；返回 false 可阻止关闭。</summary>
    public Func<bool, bool>? ActionBeforeClose { get; set; }
    public bool StaysOpen { get; set; }
    public bool IsCustom { get; set; }
    public GrowlInfoType Type { get; set; }
    public bool ShowCloseButton { get; set; } = true;
    /// <summary>绑定到带 Token 的宿主面板；空则用默认窗口面板。</summary>
    public string? Token { get; set; }
}

/// <summary>按类型补全默认行为（Error/Fatal/Ask 常驻等）。</summary>
public static class GrowlInfoDefaults
{
    public static void Apply(GrowlInfo info, GrowlInfoType type)
    {
        info.Type = type;
        if (info.IsCustom) return;
        switch (type)
        {
            case GrowlInfoType.Error:
                info.StaysOpen = true;
                break;
            case GrowlInfoType.Fatal:
                info.StaysOpen = true;
                info.ShowCloseButton = false;
                break;
            case GrowlInfoType.Ask:
                info.StaysOpen = true;
                info.ShowCloseButton = false;
                break;
        }
    }
}
