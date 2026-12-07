using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Maui.Controls;

public partial class PathBreadcrumbBar : IValidatableInput
{
    public static readonly BindableProperty IsValidationEnabledProperty =
        BindableProperty.Create(nameof(IsValidationEnabled), typeof(bool), typeof(PathBreadcrumbBar), false);

    public static readonly BindableProperty ValidationKindProperty =
        BindableProperty.Create(nameof(ValidationKind), typeof(InputValidationKind), typeof(PathBreadcrumbBar),
            InputValidationKind.Regex);

    public static readonly BindableProperty ValidationFormatProperty =
        BindableProperty.Create(nameof(ValidationFormat), typeof(string), typeof(PathBreadcrumbBar), null);

    public static readonly BindableProperty ValidationPatternProperty =
        BindableProperty.Create(nameof(ValidationPattern), typeof(string), typeof(PathBreadcrumbBar), null);

    public static readonly BindableProperty ValidationMessageTemplateProperty =
        BindableProperty.Create(nameof(ValidationMessageTemplate), typeof(string), typeof(PathBreadcrumbBar),
            InputValidation.DefaultMessageTemplate);

    public static readonly BindableProperty AllowEmptyProperty =
        BindableProperty.Create(nameof(AllowEmpty), typeof(bool), typeof(PathBreadcrumbBar), true);

    public static readonly BindableProperty HasValidationErrorProperty =
        BindableProperty.Create(nameof(HasValidationError), typeof(bool), typeof(PathBreadcrumbBar), false,
            propertyChanged: (b, _, _) => ((PathBreadcrumbBar)b).ApplyChrome());

    public static readonly BindableProperty ValidationErrorMessageProperty =
        BindableProperty.Create(nameof(ValidationErrorMessage), typeof(string), typeof(PathBreadcrumbBar), null);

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

    public bool Validate() => ValidateText(_editor.Text);

    public bool ValidateText(string? text) =>
        MauiValidatableInput.RunValidate(IsValidationEnabled, text, ValidationKind, ValidationFormat,
            ValidationPattern, ValidationMessageTemplate, AllowEmpty,
            (err, msg) =>
            {
                HasValidationError = err;
                ValidationErrorMessage = msg;
                ValidationStateChanged?.Invoke(this, EventArgs.Empty);
                ApplyChrome();
            }, ClearValidationError);

    public void ClearValidationError()
    {
        if (!HasValidationError && ValidationErrorMessage is null) return;
        HasValidationError = false;
        ValidationErrorMessage = null;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyChrome();
    }

    partial void InitializeValidation()
    {
        _editor.TextChanged += (_, _) =>
        {
            if (HasValidationError)
                ClearValidationError();
        };
    }

}