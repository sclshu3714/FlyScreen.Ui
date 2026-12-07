namespace FlyScreen.Ui.Notification;

/// <summary>各 Growl 类型默认主题刷资源键。</summary>
public static class GrowlAppearance
{
    public static string BrushKeyFor(GrowlInfoType type) => type switch
    {
        GrowlInfoType.Success => "SuccessBrush",
        GrowlInfoType.Info => "InfoBrush",
        GrowlInfoType.Warning => "CautionBrush",
        GrowlInfoType.Error => "DangerBrush",
        GrowlInfoType.Fatal => "TextPrimaryBrush",
        GrowlInfoType.Ask => "DangerBrush",
        _ => "InfoBrush"
    };
}