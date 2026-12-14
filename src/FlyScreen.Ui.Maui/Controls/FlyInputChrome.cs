using System.Linq.Expressions;
using System.Reflection;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 剥掉平台 Entry 自带边框/底色，供一体壳控件（ButtonEdit 等）内嵌，避免并排堆叠感。
/// 使用反射，保持 net8.0 单 TFM。
/// </summary>
internal static class FlyInputChrome
{
    public static void StripNativeChrome(Entry entry)
    {
        void Apply()
        {
            var view = entry.Handler?.PlatformView;
            if (view is null) return;

            var type = view.GetType();
            // WinUI TextBox
            TrySetThickness(type, view, "BorderThickness", 0, 0, 0, 0);
            TrySet(type, view, "BorderBrush", null);
            TrySet(type, view, "Background", null);
            TrySet(type, view, "Padding", CreateThickness(type, 0, 0, 0, 0));
            TrySetDouble(type, view, "MinHeight", 0);
            // Android EditText：剥底色；铺满壳高后 CENTER_VERTICAL 才生效（否则 wrap 贴顶）
            TryInvoke(type, view, "SetBackground", [null!]);
            TryInvoke(type, view, "SetBackgroundColor", [0]);
            TrySet(type, view, "IncludeFontPadding", true);
            // CENTER_VERTICAL | START
            TryInvoke(type, view, "SetGravity", [0x00800013]);
            TryInvoke(type, view, "SetPadding", [0, 0, 0, 0]);
            TryInvoke(type, view, "SetMinHeight", [0]);
            TryInvoke(type, view, "SetMinimumHeight", [0]);
            TrySetLayoutMatchParent(view);
        }

        entry.HandlerChanged += (_, _) =>
        {
            Apply();
            // WinUI Loaded 是 RoutedEventHandler，须按真实签名挂接
            if (entry.Handler?.PlatformView is { } pv)
                TryHookLoadedOnce(pv, Apply);
            Apply();
        };

        if (entry.Handler is not null)
            Apply();
    }

    private static void TryHookLoadedOnce(object platformView, Action apply)
    {
        var loaded = platformView.GetType().GetEvent("Loaded");
        if (loaded?.EventHandlerType is null) return;

        try
        {
            var invoke = loaded.EventHandlerType.GetMethod("Invoke");
            if (invoke is null) return;
            var ps = invoke.GetParameters();
            if (ps.Length != 2) return;

            var box = new Delegate?[1];
            var sender = Expression.Parameter(ps[0].ParameterType, "sender");
            var args = Expression.Parameter(ps[1].ParameterType, "args");
            var applyCall = Expression.Invoke(Expression.Constant(apply));
            var removeCall = Expression.Call(
                Expression.Constant(loaded),
                typeof(EventInfo).GetMethod(nameof(EventInfo.RemoveEventHandler))!,
                Expression.Constant(platformView),
                Expression.Convert(
                    Expression.ArrayIndex(Expression.Constant(box), Expression.Constant(0)),
                    typeof(Delegate)));
            var body = Expression.Block(applyCall, removeCall);
            box[0] = Expression.Lambda(loaded.EventHandlerType, body, sender, args).Compile();
            loaded.AddEventHandler(platformView, box[0]);
        }
        catch
        {
            /* 平台事件签名差异忽略 */
        }
    }

    private static void TrySet(Type type, object target, string name, object? value)
    {
        var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        if (prop?.CanWrite != true) return;
        try { prop.SetValue(target, value); }
        catch { /* 平台差异忽略 */ }
    }

    private static void TrySetDouble(Type type, object target, string name, double value)
    {
        var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        if (prop?.CanWrite != true) return;
        try
        {
            if (prop.PropertyType == typeof(double))
                prop.SetValue(target, value);
            else if (prop.PropertyType == typeof(float))
                prop.SetValue(target, (float)value);
        }
        catch { /* ignore */ }
    }

    private static void TrySetThickness(Type type, object target, string name, double l, double t, double r, double b)
    {
        var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        if (prop?.CanWrite != true) return;
        var thickness = CreateThickness(prop.PropertyType, l, t, r, b);
        if (thickness is null) return;
        try { prop.SetValue(target, thickness); }
        catch { /* ignore */ }
    }

    private static object? CreateThickness(Type hostOrThicknessType, double l, double t, double r, double b)
    {
        var thicknessType = hostOrThicknessType.Name == "Thickness"
            ? hostOrThicknessType
            : hostOrThicknessType.Assembly.GetType("Microsoft.UI.Xaml.Thickness")
              ?? hostOrThicknessType.GetProperty("BorderThickness")?.PropertyType;
        if (thicknessType is null) return null;
        try
        {
            return Activator.CreateInstance(thicknessType, l, t, r, b);
        }
        catch
        {
            try
            {
                var obj = Activator.CreateInstance(thicknessType);
                thicknessType.GetProperty("Left")?.SetValue(obj, l);
                thicknessType.GetProperty("Top")?.SetValue(obj, t);
                thicknessType.GetProperty("Right")?.SetValue(obj, r);
                thicknessType.GetProperty("Bottom")?.SetValue(obj, b);
                return obj;
            }
            catch { return null; }
        }
    }

    private static void TryInvoke(Type type, object target, string name, object?[] args)
    {
        foreach (var m in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (m.Name != name) continue;
            var ps = m.GetParameters();
            if (ps.Length != args.Length) continue;
            try { m.Invoke(target, args); return; }
            catch { /* ignore */ }
        }
    }

    /// <summary>Android ViewGroup.LayoutParams.MATCH_PARENT = -1。</summary>
    private static void TrySetLayoutMatchParent(object view)
    {
        try
        {
            var lpProp = view.GetType().GetProperty("LayoutParameters", BindingFlags.Instance | BindingFlags.Public);
            if (lpProp is null) return;
            var lp = lpProp.GetValue(view);
            if (lp is null)
            {
                var lpType = view.GetType().Assembly.GetType("Android.Views.ViewGroup+LayoutParams")
                    ?? Type.GetType("Android.Views.ViewGroup+LayoutParams, Mono.Android");
                if (lpType is null) return;
                lp = Activator.CreateInstance(lpType, -1, -1);
                lpProp.SetValue(view, lp);
                return;
            }

            lp.GetType().GetProperty("Width")?.SetValue(lp, -1);
            lp.GetType().GetProperty("Height")?.SetValue(lp, -1);
            lpProp.SetValue(view, lp);
        }
        catch
        {
            /* 非 Android 忽略 */
        }
    }
}
