using System.Windows;
using System.Windows.Media;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Themes;

/// <summary>将 IconCatalog / Geo* 注册进资源字典（对标旧 WpfTheme.RegisterIcons）。</summary>
public static class IconResources
{
    private static readonly object Gate = new();
    private static WeakReference? _registered;
    private static bool _listening;

    static IconResources() => EnsureListen();

    private static void EnsureListen()
    {
        if (_listening) return;
        _listening = true;
        IconCatalog.Changed += () =>
        {
            lock (Gate)
                _registered = null;
            RegisterToApplication();
        };
    }

    public static void RegisterTo(ResourceDictionary dict)
    {
        ArgumentNullException.ThrowIfNull(dict);
        EnsureListen();

        foreach (var (code, path) in IconCatalog.AllPaths)
        {
            var g = Geometry.Parse(path);
            g.Freeze();
            dict[code] = g;
        }

        foreach (var (legacy, code) in IconCatalog.AllLegacyAliases)
        {
            if (!IconCatalog.TryGetPath(code, out var path))
                continue;
            var g = Geometry.Parse(path);
            g.Freeze();
            dict[legacy] = g;
        }

        dict["IconCodeToGeometry"] = IconCodeToGeometryConverter.Instance;
    }

    /// <summary>注册到 Application.Current.Resources（幂等；目录变更后会自动再注册）。</summary>
    public static void RegisterToApplication()
    {
        EnsureListen();
        if (Application.Current?.Resources is not { } rd)
            return;

        lock (Gate)
        {
            if (_registered?.Target as ResourceDictionary == rd)
                return;
            RegisterTo(rd);
            _registered = new WeakReference(rd);
        }
    }
}
