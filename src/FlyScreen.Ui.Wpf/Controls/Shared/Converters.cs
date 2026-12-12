using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using FlyScreen.Ui.Contracts;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Controls;

public sealed class NullToVisibilityConverter : IValueConverter
{
    public static NullToVisibilityConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class StringNullOrEmptyToVisibilityConverter : IValueConverter
{
    public static StringNullOrEmptyToVisibilityConverter Instance { get; } = new(collapseWhenEmpty: true);
    public static StringNullOrEmptyToVisibilityConverter InverseInstance { get; } = new(collapseWhenEmpty: false);

    private readonly bool _collapseWhenEmpty;

    private StringNullOrEmptyToVisibilityConverter(bool collapseWhenEmpty) =>
        _collapseWhenEmpty = collapseWhenEmpty;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var empty = value is null || (value is string s && string.IsNullOrWhiteSpace(s));
        var collapse = _collapseWhenEmpty ? empty : !empty;
        return collapse ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>供 XAML {x:Static BooleanToVisibilityConverter} 使用。</summary>
public static class BooleanToVisibilityConverter
{
    public static System.Windows.Controls.BooleanToVisibilityConverter Instance { get; } = new();
}

/// <summary>对标 HandyControl TreeViewItemMarginConverter：按层级缩进。</summary>
public sealed class TreeViewItemMarginConverter : IValueConverter
{
    public static TreeViewItemMarginConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var left = 0.0;
        DependencyObject? element = value as DependencyObject;
        while (element is not null and not System.Windows.Controls.TreeView)
        {
            element = VisualTreeHelper.GetParent(element) ?? LogicalTreeHelper.GetParent(element);
            if (element is System.Windows.Controls.TreeViewItem)
                left += 19.0;
        }

        return new Thickness(left, 0, 0, 0);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>下拉项展示文本：优先 Content / Text / Name / Title / Label，否则原值（ToString）。</summary>
public sealed class ComboBoxItemTextConverter : IValueConverter
{
    public static ComboBoxItemTextConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null)
            return null;
        if (value is string s)
            return s;
        if (value is System.Windows.Controls.ContentControl cc)
            return cc.Content;

        var type = value.GetType();
        foreach (var name in new[] { "Content", "Text", "Name", "Title", "Label", "DisplayName" })
        {
            var prop = type.GetProperty(name);
            if (prop?.CanRead == true && prop.GetIndexParameters().Length == 0)
            {
                var v = prop.GetValue(value);
                if (v is not null)
                    return v;
            }
        }

        return value;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// 从数据项安全取出 Icon（IIconControl / 反射 Icon 属性），无则 null。
/// 用于 ItemsSource 为枚举等无 Icon 类型时避免 {Binding Icon} 报错。
/// </summary>
public sealed class ItemIconConverter : IValueConverter
{
    public static ItemIconConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || value == DependencyProperty.UnsetValue)
            return null;
        if (value is IIconControl iconControl)
            return iconControl.Icon;
        // ComboBoxItem 等已是容器时 SelectedItem 即为自身
        var prop = value.GetType().GetProperty("Icon");
        if (prop?.CanRead == true && prop.GetIndexParameters().Length == 0)
            return prop.GetValue(value);
        return null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>将 object Icon 转为 <see cref="Symbol"/>，供模板内 SymbolIcon 绑定（避免 Converter 里 new UIElement）。</summary>
public sealed class ObjectToSymbolConverter : IValueConverter
{
    public static ObjectToSymbolConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is Symbol symbol)
            return symbol;
        if (value is SymbolIcon { Symbol: var fromIcon, IconCode: null or "" })
            return fromIcon;
        if (value is SymbolIcon { IconCode: not null and not "" })
            return Symbol.Empty;
        // 整项传入时尝试取 Icon
        var icon = ItemIconConverter.Instance.Convert(value, targetType, parameter, culture);
        if (!ReferenceEquals(icon, value))
            return Convert(icon, targetType, parameter, culture);

        return Symbol.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// 将 object Icon 转为图标码字符串，供模板内 <see cref="SymbolIcon.IconCode"/> 绑定。
/// 支持直接 string 码、或带 IconCode 的 SymbolIcon。
/// </summary>
public sealed class ObjectToIconCodeConverter : IValueConverter
{
    public static ObjectToIconCodeConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string code && IconCatalog.TryGetPath(code, out _))
            return code;
        if (value is SymbolIcon { IconCode: { Length: > 0 } iconCode })
            return iconCode;

        var icon = ItemIconConverter.Instance.Convert(value, targetType, parameter, culture);
        if (!ReferenceEquals(icon, value) && icon is not null)
            return Convert(icon, targetType, parameter, culture);

        return null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Icon 是否显示：null / Symbol.Empty 折叠。可绑 Icon 值，也可绑整项（经 ItemIconConverter）。</summary>
public sealed class IconVisibilityConverter : IValueConverter
{
    public static IconVisibilityConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        // 绑定失败 / 无 Icon：必须 Collapsed，否则固定宽高会继续占位
        if (value is null ||
            value == DependencyProperty.UnsetValue ||
            value == Binding.DoNothing)
            return Visibility.Collapsed;

        // 整项（枚举 / POCO / IIconControl）：先抽 Icon
        if (value is not Symbol && value is not SymbolIcon && value is not UIElement && value is not string)
        {
            var extracted = ItemIconConverter.Instance.Convert(value, typeof(object), parameter, culture);
            if (extracted is null)
                return Visibility.Collapsed;
            value = extracted;
        }

        if (value is string code)
            return IconCatalog.TryGetPath(code, out _) ? Visibility.Visible : Visibility.Collapsed;
        if (value is Symbol symbol)
            return symbol == Symbol.Empty ? Visibility.Collapsed : Visibility.Visible;
        if (value is SymbolIcon si)
        {
            if (!string.IsNullOrWhiteSpace(si.IconCode) && IconCatalog.TryGetPath(si.IconCode, out _))
                return Visibility.Visible;
            return si.Symbol == Symbol.Empty ? Visibility.Collapsed : Visibility.Visible;
        }
        if (value is UIElement)
            return Visibility.Visible;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>ListBox/ListView SelectionMode 非 Single 时显示选择复选框。</summary>
public sealed class MultiSelectToVisibilityConverter : IValueConverter
{
    public static MultiSelectToVisibilityConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is SelectionMode.Multiple or SelectionMode.Extended
            ? Visibility.Visible
            : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// 选择复选框可见性：多选 且 ShowSelectionCheckBox=true 才显示。
/// 值顺序：SelectionMode、ShowSelectionCheckBox。
/// </summary>
public sealed class SelectionCheckVisibilityConverter : IMultiValueConverter
{
    public static SelectionCheckVisibilityConverter Instance { get; } = new();

    public object Convert(object[]? values, Type targetType, object? parameter, CultureInfo culture)
    {
        var multi = values is { Length: > 0 } &&
                    values[0] is SelectionMode.Multiple or SelectionMode.Extended;
        var show = values is not { Length: > 1 } || values[1] is not false;
        return multi && show ? Visibility.Visible : Visibility.Collapsed;
    }

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
