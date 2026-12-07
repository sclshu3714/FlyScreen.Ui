using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace FlyScreen.Ui.Validation;

/// <summary>一次校验请求。</summary>
/// <param name="Format">日期/时间格式串（Kind=Date/Time）；电话收窄模式（Kind=Phone：Any/CN/Mobile/Landline/International）。</param>
/// <param name="Pattern">正则表达式（Kind=Regex 时必填）。</param>
public readonly record struct InputValidationRequest(
    string? Text,
    InputValidationKind Kind = InputValidationKind.None,
    string? Format = null,
    string? Pattern = null,
    string? MessageTemplate = null,
    bool AllowEmpty = true,
    Func<string?, bool>? CustomValidator = null);

/// <summary>校验结果。</summary>
public readonly record struct InputValidationResult(bool IsValid, string? ErrorMessage)
{
    public static InputValidationResult Success { get; } = new(true, null);

    public static InputValidationResult Fail(string? message) => new(false, message);
}

/// <summary>共享输入校验逻辑（无 UI 依赖）。</summary>
public static class InputValidation
{
    public const string DefaultMessageTemplate = "格式不正确，期望 {format}";

    /// <summary>中国大陆手机（归一化后）：可选 +86，11 位 1[3-9]…</summary>
    private static readonly Regex CnMobileRegex = new(
        @"^(?:\+86)?1[3-9]\d{9}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>中国大陆座机（归一化后）：可选 +86，0+区号+号码，可选分机数字。</summary>
    private static readonly Regex CnLandlineRegex = new(
        @"^(?:\+86)?0\d{2,3}\d{7,8}\d{0,6}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>E.164 国际号：+ 开头，总长 8~15 位数字（含国家码）。</summary>
    private static readonly Regex E164Regex = new(
        @"^\+[1-9]\d{6,14}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex NorthAmericaLocalRegex = new(
        @"^1?\d{10}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static InputValidationResult Evaluate(InputValidationRequest request)
    {
        var text = request.Text?.Trim() ?? string.Empty;
        var hint = request.Kind switch
        {
            InputValidationKind.Regex => request.Pattern,
            InputValidationKind.Phone => PhoneFormatHint(request.Format),
            _ => request.Format
        };

        if (string.IsNullOrEmpty(text))
        {
            if (request.AllowEmpty)
                return InputValidationResult.Success;
            return InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, hint));
        }

        if (request.CustomValidator is { } custom && !custom(text))
            return InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, hint));

        return request.Kind switch
        {
            InputValidationKind.None => InputValidationResult.Success,
            InputValidationKind.Regex => EvaluateRegex(text, request),
            InputValidationKind.Date => EvaluateDate(text, request),
            InputValidationKind.Time => EvaluateTime(text, request),
            InputValidationKind.Integer => EvaluateInteger(text, request),
            InputValidationKind.Decimal => EvaluateDecimal(text, request),
            InputValidationKind.Email => EvaluateEmail(text, request),
            InputValidationKind.Phone => EvaluatePhone(text, request),
            InputValidationKind.Custom => request.CustomValidator is null
                ? InputValidationResult.Success
                : InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, hint)),
            _ => InputValidationResult.Success
        };
    }

    public static string FormatMessage(string? template, string? value, string? format)
    {
        var msg = string.IsNullOrWhiteSpace(template) ? DefaultMessageTemplate : template;
        return msg
            .Replace("{value}", value ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{format}", format ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{pattern}", format ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{0}", value ?? string.Empty, StringComparison.Ordinal)
            .Replace("{1}", format ?? string.Empty, StringComparison.Ordinal);
    }

    public static bool TryParseDate(string text, string? format, out DateTime date)
    {
        var fmt = string.IsNullOrWhiteSpace(format)
            ? CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern
            : format;
        if (DateTime.TryParseExact(text.Trim(), fmt, CultureInfo.CurrentCulture,
                DateTimeStyles.AllowWhiteSpaces, out date))
            return true;
        if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out date))
            return true;
        date = default;
        return false;
    }

    public static bool TryParseTime(string text, string? format, out TimeSpan time)
    {
        var fmt = string.IsNullOrWhiteSpace(format) ? "HH:mm" : format;
        if (DateTime.TryParseExact(text.Trim(), fmt, CultureInfo.CurrentCulture,
                DateTimeStyles.AllowWhiteSpaces, out var dt))
        {
            time = dt.TimeOfDay;
            return true;
        }

        if (DateTime.TryParseExact(text.Trim(), new[] { "h:mm tt", "hh:mm tt", "H:mm", "HH:mm", "h:mm", "hh:mm" },
                CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out dt))
        {
            time = dt.TimeOfDay;
            return true;
        }

        if (TimeSpan.TryParse(text, CultureInfo.CurrentCulture, out time))
            return true;

        time = default;
        return false;
    }

    private static InputValidationResult EvaluateRegex(string text, InputValidationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Pattern))
            return InputValidationResult.Fail("请输入正则表达式");
        try
        {
            if (Regex.IsMatch(text, request.Pattern))
                return InputValidationResult.Success;
        }
        catch (ArgumentException)
        {
            return InputValidationResult.Fail("校验正则无效");
        }

        return InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, request.Pattern));
    }

    private static InputValidationResult EvaluateDate(string text, InputValidationRequest request) =>
        TryParseDate(text, request.Format, out _)
            ? InputValidationResult.Success
            : InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, request.Format));

    private static InputValidationResult EvaluateTime(string text, InputValidationRequest request) =>
        TryParseTime(text, request.Format, out _)
            ? InputValidationResult.Success
            : InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, request.Format));

    private static InputValidationResult EvaluateInteger(string text, InputValidationRequest request) =>
        long.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out _)
            ? InputValidationResult.Success
            : InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, "整数"));

    private static InputValidationResult EvaluateDecimal(string text, InputValidationRequest request) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out _)
            ? InputValidationResult.Success
            : InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, "小数"));

    private static InputValidationResult EvaluateEmail(string text, InputValidationRequest request)
    {
        try
        {
            _ = new MailAddress(text);
            return text.Contains('@', StringComparison.Ordinal)
                ? InputValidationResult.Success
                : InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, "email"));
        }
        catch
        {
            return InputValidationResult.Fail(FormatMessage(request.MessageTemplate, text, "email"));
        }
    }

    private static InputValidationResult EvaluatePhone(string text, InputValidationRequest request)
    {
        var hint = PhoneFormatHint(request.Format);
        if (IsPhoneNumber(text, request.Format))
            return InputValidationResult.Success;
        return InputValidationResult.Fail(FormatMessage(
            request.MessageTemplate ?? "电话号码格式不正确，期望 {format}",
            text,
            hint));
    }

    /// <summary>
    /// 判断是否为合法电话。支持国内手机/座机与国际 E.164；
    /// <paramref name="format"/>：Any/空、CN、Mobile、Landline、International。
    /// </summary>
    public static bool IsPhoneNumber(string? text, string? format = null)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var mode = NormalizePhoneMode(format);
        var raw = text.Trim();
        var digits = NormalizePhoneDigits(raw);

        var mobile = IsCnMobile(digits);
        var landline = IsCnLandline(digits);
        var intl = IsInternational(raw, digits);

        return mode switch
        {
            PhoneMode.Mobile => mobile,
            PhoneMode.Landline => landline,
            PhoneMode.China => mobile || landline,
            PhoneMode.International => intl,
            _ => mobile || landline || intl
        };
    }

    private static string PhoneFormatHint(string? format) =>
        NormalizePhoneMode(format) switch
        {
            PhoneMode.Mobile => "国内手机",
            PhoneMode.Landline => "国内座机",
            PhoneMode.China => "国内手机/座机",
            PhoneMode.International => "国际电话(+国家码)",
            _ => "国内手机/座机或国际电话"
        };

    private enum PhoneMode
    {
        Any,
        China,
        Mobile,
        Landline,
        International
    }

    private static PhoneMode NormalizePhoneMode(string? format)
    {
        if (string.IsNullOrWhiteSpace(format))
            return PhoneMode.Any;
        var f = format.Trim();
        if (f.Equals("Any", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("*", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("All", StringComparison.OrdinalIgnoreCase))
            return PhoneMode.Any;
        if (f.Equals("CN", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("China", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("Domestic", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("国内", StringComparison.OrdinalIgnoreCase))
            return PhoneMode.China;
        if (f.Equals("Mobile", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("CNMobile", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("手机", StringComparison.OrdinalIgnoreCase))
            return PhoneMode.Mobile;
        if (f.Equals("Landline", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("CNLandline", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("Tel", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("座机", StringComparison.OrdinalIgnoreCase))
            return PhoneMode.Landline;
        if (f.Equals("International", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("Intl", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("E164", StringComparison.OrdinalIgnoreCase) ||
            f.Equals("国际", StringComparison.OrdinalIgnoreCase))
            return PhoneMode.International;
        return PhoneMode.Any;
    }

    /// <summary>去掉空格、横线、点、括号，保留开头的 + 与数字；0086 归一为 +86。</summary>
    private static string NormalizePhoneDigits(string text)
    {
        var sb = new System.Text.StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch is '+' or >= '0' and <= '9')
                sb.Append(ch);
        }

        var s = sb.ToString();
        if (s.StartsWith("0086", StringComparison.Ordinal))
            s = "+86" + s[4..];
        else if (s.StartsWith("86", StringComparison.Ordinal) && s.Length >= 13 && s[2] == '1')
            s = "+86" + s[2..];
        return s;
    }

    private static bool IsCnMobile(string normalized) => CnMobileRegex.IsMatch(normalized);

    private static bool IsCnLandline(string normalized) => CnLandlineRegex.IsMatch(normalized);

    private static bool IsInternational(string raw, string normalized)
    {
        if (normalized.StartsWith('+'))
            return E164Regex.IsMatch(normalized);

        // 00 + 国家码 + 号码
        if (normalized.StartsWith("00", StringComparison.Ordinal) &&
            normalized.Length is >= 10 and <= 17 &&
            normalized.All(static ch => ch is >= '0' and <= '9'))
            return true;

        // 常见北美书写：(415) 555-2671 / 415-555-2671
        if (NorthAmericaLocalRegex.IsMatch(normalized) &&
            (raw.Contains('(') || raw.Contains('-') || raw.Contains(' ')))
            return true;

        return false;
    }
}
