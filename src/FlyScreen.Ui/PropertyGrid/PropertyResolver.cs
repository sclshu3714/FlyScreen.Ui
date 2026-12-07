using System.ComponentModel;

namespace FlyScreen.Ui.PropertyGrid;

/// <summary>
/// 属性解析器（对标 HandyControl PropertyResolver）：分类/显示名/描述/只读/默认值/编辑器种类。
/// 可继承替换 <see cref="PropertyGrid"/> 上的 Resolver。
/// </summary>
public class PropertyResolver
{
    public virtual string ResolveCategory(PropertyDescriptor descriptor)
    {
        var cat = descriptor.Category;
        return string.IsNullOrWhiteSpace(cat) || cat == "Misc" || cat == "杂项"
            ? "杂项"
            : cat;
    }

    public virtual string ResolveDisplayName(PropertyDescriptor descriptor)
    {
        var name = descriptor.DisplayName;
        return string.IsNullOrWhiteSpace(name) ? descriptor.Name : name;
    }

    public virtual string? ResolveDescription(PropertyDescriptor descriptor)
    {
        var d = descriptor.Description;
        return string.IsNullOrWhiteSpace(d) ? null : d;
    }

    public virtual bool ResolveIsBrowsable(PropertyDescriptor descriptor) => descriptor.IsBrowsable;

    public virtual bool ResolveIsReadOnly(PropertyDescriptor descriptor) => descriptor.IsReadOnly;

    public virtual object? ResolveDefaultValue(PropertyDescriptor descriptor)
    {
        foreach (Attribute attr in descriptor.Attributes)
        {
            if (attr is DefaultValueAttribute dv)
                return dv.Value;
        }

        return null;
    }

    public virtual PropertyEditorKind ResolveEditorKind(PropertyDescriptor descriptor)
    {
        var editorAttr = descriptor.Attributes.OfType<EditorAttribute>().FirstOrDefault();
        if (editorAttr is not null && !string.IsNullOrWhiteSpace(editorAttr.EditorTypeName))
        {
            // 自定义编辑器由平台 CreateCustomEditor 处理；此处仍给 Auto 以便回退
            return PropertyEditorKind.Auto;
        }

        return ResolveEditorKind(descriptor.PropertyType);
    }

    public virtual PropertyEditorKind ResolveEditorKind(Type propertyType)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        if (type == typeof(bool))
            return PropertyEditorKind.Boolean;
        if (type.IsEnum)
            return IsAlignmentEnum(type) ? PropertyEditorKind.Alignment : PropertyEditorKind.Enum;
        if (type == typeof(string) || type == typeof(object))
            // object：Content/Tag 等常以字符串编辑（Button.Content 等）
            return PropertyEditorKind.String;
        if (type == typeof(DateTime) || type == typeof(DateTimeOffset) || type.Name == "DateOnly")
            return PropertyEditorKind.DateTime;
        if (type == typeof(TimeSpan) || type.Name == "TimeOnly")
            return PropertyEditorKind.Time;
        if (IsNumeric(type))
            return PropertyEditorKind.Number;
        if (type.Name is "ImageSource" or "BitmapImage" or "BitmapSource" or "Bitmap")
            return PropertyEditorKind.Image;
        if (type == typeof(Uri) || type.Name is "Thickness" or "CornerRadius")
            return PropertyEditorKind.String;

        // 未知类型：只读展示（对标 HC ReadOnlyTextPropertyEditor）
        return PropertyEditorKind.ReadOnly;
    }

    public virtual Type? ResolveCustomEditorType(PropertyDescriptor descriptor)
    {
        var editorAttr = descriptor.Attributes.OfType<EditorAttribute>().FirstOrDefault();
        if (editorAttr is null || string.IsNullOrWhiteSpace(editorAttr.EditorTypeName))
            return null;
        try
        {
            return Type.GetType(editorAttr.EditorTypeName, throwOnError: false);
        }
        catch
        {
            return null;
        }
    }

    public virtual (double Minimum, double Maximum) ResolveNumberRange(Type propertyType)
    {
        var t = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        if (t == typeof(sbyte)) return (sbyte.MinValue, sbyte.MaxValue);
        if (t == typeof(byte)) return (byte.MinValue, byte.MaxValue);
        if (t == typeof(short)) return (short.MinValue, short.MaxValue);
        if (t == typeof(ushort)) return (ushort.MinValue, ushort.MaxValue);
        if (t == typeof(int)) return (int.MinValue, int.MaxValue);
        if (t == typeof(uint)) return (uint.MinValue, uint.MaxValue);
        if (t == typeof(long)) return (long.MinValue, long.MaxValue);
        if (t == typeof(ulong)) return (ulong.MinValue, ulong.MaxValue);
        if (t == typeof(float)) return (float.MinValue, float.MaxValue);
        // decimal 超出 double 精确范围时用宽松边界，编辑器用 double
        if (t == typeof(decimal)) return (-1e28, 1e28);
        return (double.MinValue, double.MaxValue);
    }

    public virtual IReadOnlyList<PropertyDefinition> CreateDefinitions(object target)
    {
        var list = new List<PropertyDefinition>();
        foreach (PropertyDescriptor pd in TypeDescriptor.GetProperties(target))
        {
            if (!ResolveIsBrowsable(pd))
                continue;
            if (pd.IsReadOnly && pd.PropertyType.IsClass && pd.PropertyType != typeof(string)
                && pd.PropertyType.Name is not ("ImageSource" or "BitmapImage" or "BitmapSource" or "Uri" or "Thickness" or "CornerRadius"))
            {
                // 复杂只读引用仍展示为只读行
            }

            var kind = ResolveEditorKind(pd);
            if (kind == PropertyEditorKind.Auto)
                kind = ResolveEditorKind(pd.PropertyType);

            var (min, max) = kind == PropertyEditorKind.Number
                ? ResolveNumberRange(pd.PropertyType)
                : (double.MinValue, double.MaxValue);

            list.Add(new PropertyDefinition(pd.Name, ResolveCategory(pd), ResolveDisplayName(pd), kind)
            {
                IsReadOnly = ResolveIsReadOnly(pd),
                Description = ResolveDescription(pd),
                DefaultValue = ResolveDefaultValue(pd),
                NumberMinimum = min,
                NumberMaximum = max,
                CustomEditorTypeName = pd.Attributes.OfType<EditorAttribute>().FirstOrDefault()?.EditorTypeName
            });
        }

        return list;
    }

    public static bool IsAlignmentEnum(Type type) =>
        type.Name is "HorizontalAlignment" or "VerticalAlignment" or "TextAlignment" or "Dock" or "IconPlacement";

    public static bool IsNumeric(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t == typeof(sbyte) || t == typeof(byte) || t == typeof(short) || t == typeof(ushort)
               || t == typeof(int) || t == typeof(uint) || t == typeof(long) || t == typeof(ulong)
               || t == typeof(float) || t == typeof(double) || t == typeof(decimal);
    }

}
