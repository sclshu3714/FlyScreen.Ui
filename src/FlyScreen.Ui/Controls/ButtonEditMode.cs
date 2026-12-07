namespace FlyScreen.Ui.Controls;

/// <summary>
/// ButtonEdit 内嵌按钮内置动作（FlyScreen 扩展；DX 本身靠 Click/Command）。
/// </summary>
public enum ButtonEditMode
{
    /// <summary>无内置动作；点按触发 CustomButtonClick / ButtonClick。</summary>
    None = 0,

    /// <summary>打开文件对话框并写回 Text。</summary>
    OpenFile = 1,

    /// <summary>打开文件夹对话框并写回 Text。</summary>
    OpenFolder = 2,

    /// <summary>清空 Text（仿 DX DeleteButtonInfo）。</summary>
    Clear = 3,

    /// <summary>自定义；点按触发 CustomButtonClick。</summary>
    Custom = 4
}
