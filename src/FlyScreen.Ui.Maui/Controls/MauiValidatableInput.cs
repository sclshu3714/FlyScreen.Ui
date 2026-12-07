using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>MAUI 校验属性与逻辑的共享片段（各控件 partial 调用）。</summary>
internal static class MauiValidatableInput
{
    internal static bool RunValidate(
        bool enabled,
        string? text,
        InputValidationKind kind,
        string? format,
        string? pattern,
        string? messageTemplate,
        bool allowEmpty,
        Action<bool, string?> apply,
        Action clear)
    {
        if (!enabled)
        {
            clear();
            return true;
        }

        var result = InputValidation.Evaluate(new InputValidationRequest(
            text, kind, format, pattern, messageTemplate, allowEmpty));
        apply(!result.IsValid, result.ErrorMessage);
        return result.IsValid;
    }

    internal static void WireEntry(
        Entry entry,
        Func<bool> hasError,
        Action clear,
        Func<bool> isEnabled,
        Func<bool> validate)
    {
        entry.TextChanged += (_, _) =>
        {
            if (hasError())
                clear();
        };
        entry.Completed += (_, _) =>
        {
            if (isEnabled())
                _ = validate();
        };
        entry.Unfocused += (_, _) =>
        {
            if (isEnabled())
                entry.Dispatcher.Dispatch(() => _ = validate());
        };
    }
}