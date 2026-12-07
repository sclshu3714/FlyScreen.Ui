using System.ComponentModel;
using System.Reflection;

namespace FlyScreen.Ui.PropertyGrid;

/// <summary>属性表视图模式。</summary>
public enum PropertyGridViewMode
{
    Categorized = 0,
    Alphabetical = 1
}

/// <summary>内置编辑器类型（Auto 时由 <see cref="PropertyResolver"/> 推断）。</summary>
public enum PropertyEditorKind
{
    Auto = 0,
    String = 1,
    Boolean = 2,
    Number = 3,
    Enum = 4,
    Alignment = 5,
    Image = 6,
    ReadOnly = 7,
    DateTime = 8,
    /// <summary>时间（TimeSpan / TimeOnly），对标 HC TimePropertyEditor。</summary>
    Time = 9
}

/// <summary>显式属性定义（Gallery / 业务白名单；亦可由 Resolver 从 TypeDescriptor 生成）。</summary>
public sealed class PropertyDefinition
{
    public PropertyDefinition(string propertyName, string? category = null, string? displayName = null,
        PropertyEditorKind editor = PropertyEditorKind.Auto)
    {
        PropertyName = propertyName;
        Category = string.IsNullOrWhiteSpace(category) ? "杂项" : category;
        DisplayName = displayName;
        Editor = editor;
    }

    public string PropertyName { get; }
    public string Category { get; set; }
    public string? DisplayName { get; set; }
    public PropertyEditorKind Editor { get; set; }
    public bool IsReadOnly { get; set; }
    public string? Description { get; set; }
    public object? DefaultValue { get; set; }
    public double NumberMinimum { get; set; } = double.MinValue;
    public double NumberMaximum { get; set; } = double.MaxValue;
    /// <summary>EditorAttribute.EditorTypeName；平台侧可实例化为自定义编辑器。</summary>
    public string? CustomEditorTypeName { get; set; }
}

/// <summary>运行时一行属性（绑定到目标对象）。</summary>
public sealed class PropertyEntry : INotifyPropertyChanged
{
    private object? _value;
    private bool _suppress;

    public PropertyEntry(object target, PropertyInfo property, PropertyDefinition definition, PropertyEditorKind resolvedKind)
    {
        Target = target;
        Property = property;
        Definition = definition;
        EditorKind = resolvedKind == PropertyEditorKind.Auto
            ? new PropertyResolver().ResolveEditorKind(property.PropertyType)
            : resolvedKind;
        _value = Read();
    }

    public object Target { get; }
    public PropertyInfo Property { get; }
    public PropertyDefinition Definition { get; }
    public PropertyEditorKind EditorKind { get; }
    public string Name => Property.Name;
    public string DisplayName => Definition.DisplayName ?? Property.Name;
    public string Category => Definition.Category;
    public string? Description => Definition.Description;
    public object? DefaultValue => Definition.DefaultValue;
    public string PropertyTypeName => $"{PropertyType.Namespace}.{PropertyType.Name}";
    public bool IsReadOnly => Definition.IsReadOnly || !Property.CanWrite;
    public Type PropertyType => Nullable.GetUnderlyingType(Property.PropertyType) ?? Property.PropertyType;
    public double NumberMinimum => Definition.NumberMinimum;
    public double NumberMaximum => Definition.NumberMaximum;
    public string? CustomEditorTypeName => Definition.CustomEditorTypeName;

    public object? Value
    {
        get => _value;
        set
        {
            if (_suppress) return;
            if (Equals(_value, value)) return;
            if (!TryWrite(value)) return;
            _value = Read();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? ValueChanged;

    public void RefreshFromTarget()
    {
        _suppress = true;
        try
        {
            var next = Read();
            if (Equals(_value, next)) return;
            _value = next;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
        finally
        {
            _suppress = false;
        }
    }

    private object? Read()
    {
        try { return Property.GetValue(Target); }
        catch { return null; }
    }

    private bool TryWrite(object? value)
    {
        if (IsReadOnly) return false;
        try
        {
            var converted = ConvertTo(value, Property.PropertyType);
            Property.SetValue(Target, converted);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static object? ConvertTo(object? value, Type targetType)
    {
        var underlying = Nullable.GetUnderlyingType(targetType);
        if (value is null)
            return underlying is not null || !targetType.IsValueType ? null : Activator.CreateInstance(targetType);

        var type = underlying ?? targetType;
        if (type.IsInstanceOfType(value))
            return value;
        // object / 接口：原样写入（Content 等）
        if (type == typeof(object) || type.IsInterface && type.IsAssignableFrom(value.GetType()))
            return value;
        if (type.IsEnum)
        {
            if (value is string s)
                return Enum.Parse(type, s, ignoreCase: true);
            return Enum.ToObject(type, value);
        }

        if (type == typeof(string))
            return Convert.ToString(value);
        if (type == typeof(bool) || type == typeof(bool?))
            return value is bool b ? b : bool.TryParse(Convert.ToString(value), out var pb) && pb;
        if (type == typeof(int) || type == typeof(int?))
            return value is IConvertible ? Convert.ToInt32(value) : 0;
        if (type == typeof(double) || type == typeof(double?))
            return value is IConvertible ? Convert.ToDouble(value) : 0d;
        if (type == typeof(float) || type == typeof(float?))
            return value is IConvertible ? Convert.ToSingle(value) : 0f;
        if (type == typeof(long) || type == typeof(long?))
            return value is IConvertible ? Convert.ToInt64(value) : 0L;
        if (type == typeof(decimal) || type == typeof(decimal?))
            return value is IConvertible ? Convert.ToDecimal(value) : 0m;
        if (type == typeof(DateTime) || type == typeof(DateTime?))
        {
            if (value is DateTime dt) return dt;
            if (value is DateTimeOffset dto) return dto.DateTime;
            if (DateTime.TryParse(Convert.ToString(value), out var parsed)) return parsed;
            return DateTime.Today;
        }
        if (type == typeof(DateTimeOffset) || type == typeof(DateTimeOffset?))
        {
            if (value is DateTimeOffset dto) return dto;
            if (value is DateTime dt) return new DateTimeOffset(dt);
            if (DateTimeOffset.TryParse(Convert.ToString(value), out var parsed)) return parsed;
            return DateTimeOffset.Now;
        }
        if (type == typeof(TimeSpan) || type == typeof(TimeSpan?))
        {
            if (value is TimeSpan ts) return ts;
            if (value is DateTime dt) return dt.TimeOfDay;
            if (TimeSpan.TryParse(Convert.ToString(value), out var parsed)) return parsed;
            return TimeSpan.Zero;
        }

        // Thickness / CornerRadius：尽量用 TypeConverter
        var converter = TypeDescriptor.GetConverter(type);
        if (converter.CanConvertFrom(value.GetType()))
            return converter.ConvertFrom(value);
        if (value is string text && converter.CanConvertFrom(typeof(string)))
            return converter.ConvertFromInvariantString(text);

        return Convert.ChangeType(value, type);
    }
}

/// <summary>从对象生成属性条目（TypeDescriptor + Resolver，对标 HC）。</summary>
public static class PropertyGridReflector
{
    public static IReadOnlyList<PropertyEntry> CreateEntries(
        object? target,
        IEnumerable<PropertyDefinition>? definitions = null,
        PropertyResolver? resolver = null)
    {
        if (target is null)
            return Array.Empty<PropertyEntry>();

        resolver ??= new PropertyResolver();
        var type = target.GetType();
        List<PropertyDefinition> defs;
        if (definitions is null || !definitions.Any())
        {
            defs = resolver.CreateDefinitions(target).ToList();
        }
        else
        {
            defs = definitions.ToList();
            foreach (var def in defs)
                EnrichDefinition(def, type, resolver);
        }

        var list = new List<PropertyEntry>();
        foreach (var def in defs)
        {
            // 优先取最派生声明，避免 new Layout 等隐藏基类属性时 AmbiguousMatchException
            var prop = FindProperty(type, def.PropertyName);
            if (prop is null || !prop.CanRead || prop.GetIndexParameters().Length > 0)
                continue;

            var kind = def.Editor == PropertyEditorKind.Auto
                ? resolver.ResolveEditorKind(prop.PropertyType)
                : def.Editor;
            // Content 等 object：可写时强制文本编辑，避免落到 ReadOnly
            if (prop.CanWrite && prop.PropertyType == typeof(object) &&
                kind is PropertyEditorKind.Auto or PropertyEditorKind.ReadOnly)
                kind = PropertyEditorKind.String;
            if (kind == PropertyEditorKind.Number &&
                (def.NumberMinimum == double.MinValue && def.NumberMaximum == double.MaxValue))
            {
                var (min, max) = resolver.ResolveNumberRange(prop.PropertyType);
                def.NumberMinimum = min;
                def.NumberMaximum = max;
            }

            list.Add(new PropertyEntry(target, prop, def, kind));
        }

        return list;
    }

    private static void EnrichDefinition(PropertyDefinition def, Type type, PropertyResolver resolver)
    {
        var prop = FindProperty(type, def.PropertyName);
        if (prop is null) return;

        var pd = TypeDescriptor.GetProperties(type)[prop.Name];
        if (pd is null) return;

        if (string.IsNullOrWhiteSpace(def.DisplayName) || def.DisplayName == def.PropertyName)
            def.DisplayName = resolver.ResolveDisplayName(pd);
        if (string.IsNullOrWhiteSpace(def.Description))
            def.Description = resolver.ResolveDescription(pd);
        if (def.DefaultValue is null)
            def.DefaultValue = resolver.ResolveDefaultValue(pd);
        if (string.IsNullOrWhiteSpace(def.CustomEditorTypeName))
            def.CustomEditorTypeName = pd.Attributes.OfType<EditorAttribute>().FirstOrDefault()?.EditorTypeName;
        if (def.IsReadOnly == false && resolver.ResolveIsReadOnly(pd))
            def.IsReadOnly = true;
    }

    /// <summary>
    /// 自派生类型向基类查找属性；遇到 <c>new</c> 隐藏同名属性时取最派生声明，避免 AmbiguousMatchException。
    /// </summary>
    private static PropertyInfo? FindProperty(Type type, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        const BindingFlags flags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly | BindingFlags.IgnoreCase;

        for (var t = type; t is not null; t = t.BaseType)
        {
            PropertyInfo? found = null;
            foreach (var prop in t.GetProperties(flags))
            {
                if (!string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (prop.GetIndexParameters().Length > 0)
                    continue;
                found = prop;
                break;
            }

            if (found is not null)
                return found;
        }

        return null;
    }

    /// <summary>兼容旧调用。</summary>
    public static PropertyEditorKind ResolveEditor(PropertyEditorKind requested, Type propertyType) =>
        requested != PropertyEditorKind.Auto
            ? requested
            : new PropertyResolver().ResolveEditorKind(propertyType);

    public static bool IsAlignmentEnum(Type type) => PropertyResolver.IsAlignmentEnum(type);
}
