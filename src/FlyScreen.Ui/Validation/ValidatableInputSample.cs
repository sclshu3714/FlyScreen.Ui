namespace FlyScreen.Ui.Validation;

/// <summary>Gallery / 文档：根据当前校验属性生成可复制的 XAML 属性片段与对象初始化器。</summary>
public static class ValidatableInputSample
{
    public static string XamlAttributes(
        bool enabled,
        InputValidationKind kind,
        string? format,
        string? pattern,
        string? messageTemplate,
        bool allowEmpty = true)
    {
        if (!enabled)
            return "IsValidationEnabled=\"False\"";

        var parts = new List<string>
        {
            "IsValidationEnabled=\"True\"",
            $"ValidationKind=\"{kind}\""
        };
        if (kind == InputValidationKind.Regex && !string.IsNullOrWhiteSpace(pattern))
            parts.Add($"ValidationPattern=\"{Escape(pattern)}\"");
        if ((kind is InputValidationKind.Date or InputValidationKind.Time or InputValidationKind.Phone)
            && !string.IsNullOrWhiteSpace(format))
            parts.Add($"ValidationFormat=\"{Escape(format)}\"");
        if (!string.IsNullOrWhiteSpace(messageTemplate) &&
            messageTemplate != InputValidation.DefaultMessageTemplate)
            parts.Add($"ValidationMessageTemplate=\"{Escape(messageTemplate)}\"");
        if (!allowEmpty)
            parts.Add("AllowEmpty=\"False\"");
        // 单行空格拼接，便于嵌入 Gallery 示例的多行开标签中直接复制
        return string.Join(" ", parts);
    }

    public static string CsharpInitializer(
        bool enabled,
        InputValidationKind kind,
        string? format,
        string? pattern,
        string? messageTemplate,
        bool allowEmpty = true,
        int indent = 18)
    {
        var pad = new string(' ', indent);
        if (!enabled)
            return $"{pad}IsValidationEnabled = false";

        var lines = new List<string>
        {
            $"{pad}IsValidationEnabled = true",
            $"{pad}ValidationKind = InputValidationKind.{kind}"
        };
        if (kind == InputValidationKind.Regex && !string.IsNullOrWhiteSpace(pattern))
            lines.Add($"{pad}ValidationPattern = \"{EscapeCs(pattern)}\"");
        if ((kind is InputValidationKind.Date or InputValidationKind.Time or InputValidationKind.Phone)
            && !string.IsNullOrWhiteSpace(format))
            lines.Add($"{pad}ValidationFormat = \"{EscapeCs(format)}\"");
        if (!string.IsNullOrWhiteSpace(messageTemplate) &&
            messageTemplate != InputValidation.DefaultMessageTemplate)
            lines.Add($"{pad}ValidationMessageTemplate = \"{EscapeCs(messageTemplate)}\"");
        if (!allowEmpty)
            lines.Add($"{pad}AllowEmpty = false");
        return string.Join(",\n", lines);
    }

    private static string Escape(string s) =>
        s.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal);

    private static string EscapeCs(string s) =>
        s.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}