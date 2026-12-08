#if WINDOWS
using Microsoft.Maui.Controls.Handlers.Items;

namespace FlyScreen.Ui.Gallery.Maui;

/// <summary>
/// 关闭 WinUI CollectionView 多选时的平台复选框，改由 ListView/DataGrid 行内自绘，
/// 以便与表头全选列对齐且行背景覆盖选择列。
/// </summary>
internal static class CollectionViewSelectionChrome
{
    public static void Register()
    {
        CollectionViewHandler.Mapper.AppendToMapping(
            "FlyHideWinMultiSelectCheckBox",
            (handler, _) =>
            {
                if (handler.PlatformView is not null)
                    handler.PlatformView.IsMultiSelectCheckBoxEnabled = false;
            });
    }
}
#endif
