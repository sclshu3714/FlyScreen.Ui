namespace FlyScreen.Ui.Navigation;

/// <summary>路径文本 ↔ 面包屑段。</summary>
public static class PathBreadcrumbPath
{
    public static IReadOnlyList<PathBreadcrumbItem> Parse(string? text)
    {
        var normalized = (text ?? "/").Replace('\\', '/').Trim();
        if (normalized is "/" or "" or "\\")
            return Array.Empty<PathBreadcrumbItem>();

        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var items = new List<PathBreadcrumbItem>(parts.Length);
        string? parent = null;
        foreach (var part in parts)
        {
            var item = new PathBreadcrumbItem { Id = part, Title = part, ParentId = parent };
            items.Add(item);
            parent = part;
        }

        return items;
    }

    public static string Build(IReadOnlyList<PathBreadcrumbItem> items)
    {
        var parts = items
            .Where(i => i.Id is not null || (i.Title is not "/" and not "\\"))
            .Where(i => !(i.Id is null && (i.Title == "/" || i.Title == "\\")))
            .Select(i => i.Title)
            .ToList();
        return parts.Count == 0 ? "/" : "/" + string.Join("/", parts);
    }
}
