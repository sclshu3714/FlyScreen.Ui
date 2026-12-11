namespace FlyScreen.Ui.Icons;

/// <summary>
/// 应用侧图标包入口：在启动时把业务图标注入 <see cref="IconCatalog"/>，
/// 之后与内建图标一样通过 <c>SymbolIcon.IconCode</c> / <c>IconCatalog.GetPath</c> 使用。
/// </summary>
/// <example>
/// <code>
/// // App 启动、Theme 初始化之前：
/// IconPack.Register(
///     ("icon.app.logo", "M12,2L..."),
///     ("icon.app.widget", "M4,4H..."));
///
/// // 使用（与 Symbol 同一控件）：
/// new SymbolIcon { IconCode = "icon.app.logo" };
/// </code>
/// </example>
public static class IconPack
{
    /// <summary>批量注册 <c>(code, pathData)</c>。</summary>
    public static void Register(params (string Code, string PathData)[] icons)
    {
        ArgumentNullException.ThrowIfNull(icons);
        IconCatalog.Register(icons.Select(i => new KeyValuePair<string, string>(i.Code, i.PathData)));
    }

    /// <summary>注册单个图标。</summary>
    public static void Register(string code, string pathData, bool overwrite = false) =>
        IconCatalog.Register(code, pathData, overwrite);

    /// <summary>注册别名。</summary>
    public static void RegisterAlias(string alias, string code) =>
        IconCatalog.RegisterAlias(alias, code);
}
