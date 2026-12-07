namespace FlyScreen.Ui.Controls;

/// <summary>
/// 内嵌按钮字形（仿 DevExpress ButtonInfo.GlyphKind，不引入 DX）。
/// <see cref="None"/> 时使用 <c>Content</c> 文本/对象。
/// </summary>
public enum ButtonEditGlyphKind
{
    None = 0,
    Ellipsis = 1,
    DropDown = 2,
    Search = 3,
    Plus = 4,
    Minus = 5,
    Clear = 6,
    Edit = 7
}
