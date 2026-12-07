using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Maui.Controls;

public partial class TextBox : IValidatableInput
{
    public static readonly BindableProperty IsValidationEnabledProperty =
        BindableProperty.Create(nameof(IsValidationEnabled), typeof(bool), typeof(TextBox), false);

    public static readonly BindableProperty ValidationKindProperty =
        BindableProperty.Create(nameof(ValidationKind), typeof(InputValidationKind), typeof(TextBox),
            InputValidationKind.None);

    public static readonly BindableProperty ValidationFormatProperty =
        BindableProperty.Create(nameof(ValidationFormat), typeof(string), typeof(TextBox), null);

    public static readonly BindableProperty ValidationPatternProperty =
        BindableProperty.Create(nameof(ValidationPattern), typeof(string), typeof(TextBox), null);

    public static readonly BindableProperty ValidationMessageTemplateProperty =
        BindableProperty.Create(nameof(ValidationMessageTemplate), typeof(string), typeof(TextBox),
            InputValidation.DefaultMessageTemplate);

    public static readonly BindableProperty AllowEmptyProperty =
        BindableProperty.Create(nameof(AllowEmpty), typeof(bool), typeof(TextBox), true);

    public static readonly BindableProperty HasValidationErrorProperty =
        BindableProperty.Create(nameof(HasValidationError), typeof(bool), typeof(TextBox), false,
            propertyChanged: (b, _, _) => ((TextBox)b).ApplyTheme());

    public static readonly BindableProperty ValidationErrorMessageProperty =
        BindableProperty.Create(nameof(ValidationErrorMessage), typeof(string), typeof(TextBox), null);

    public event EventHandler? ValidationStateChanged;

    public bool IsValidationEnabled
    {
        get => (bool)GetValue(IsValidationEnabledProperty);
        set => SetValue(IsValidationEnabledProperty, value);
    }

    public InputValidationKind ValidationKind
    {
        get => (InputValidationKind)GetValue(ValidationKindProperty);
        set => SetValue(ValidationKindProperty, value);
    }

    public string? ValidationFormat
    {
        get => (string?)GetValue(ValidationFormatProperty);
        set => SetValue(ValidationFormatProperty, value);
    }

    public string? ValidationPattern
    {
        get => (string?)GetValue(ValidationPatternProperty);
        set => SetValue(ValidationPatternProperty, value);
    }

    public string? ValidationMessageTemplate
    {
        get => (string?)GetValue(ValidationMessageTemplateProperty);
        set => SetValue(ValidationMessageTemplateProperty, value);
    }

    public bool AllowEmpty
    {
        get => (bool)GetValue(AllowEmptyProperty);
        set => SetValue(AllowEmptyProperty, value);
    }

    public bool HasValidationError
    {
        get => (bool)GetValue(HasValidationErrorProperty);
        private set => SetValue(HasValidationErrorProperty, value);
    }

    public string? ValidationErrorMessage
    {
        get => (string?)GetValue(ValidationErrorMessageProperty);
        private set => SetValue(ValidationErrorMessageProperty, value);
    }

    public bool Validate()
    {
        if (!IsValidationEnabled)
        {
            ClearValidationError();
            return true;
        }

        var result = InputValidation.Evaluate(BuildRequest(GetValidationText()));
        ApplyValidationResult(result);
        return result.IsValid;
    }

    public void ClearValidationError()
    {
        if (!HasValidationError && ValidationErrorMessage is null) return;
        HasValidationError = false;
        ValidationErrorMessage = null;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    protected virtual string? GetValidationText() => Text;

    protected void WireValidationInput()
    {
        _entry.TextChanged += (_, _) =>
        {
            if (HasValidationError)
                ClearValidationError();
        };
        _entry.Completed += (_, _) =>
        {
            if (IsValidationEnabled)
                Validate();
        };
        _entry.Unfocused += (_, _) =>
        {
            if (IsValidationEnabled)
                Dispatcher.Dispatch(() => Validate());
        };
    }

    private InputValidationRequest BuildRequest(string? text) => new(
        text, ValidationKind, ValidationFormat, ValidationPattern,
        ValidationMessageTemplate, AllowEmpty);

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }
}
