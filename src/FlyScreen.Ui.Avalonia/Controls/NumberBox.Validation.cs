using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Avalonia.Controls;

public partial class NumberBox : IValidatableInput
{
    public static readonly StyledProperty<bool> IsValidationEnabledProperty =
        AvaloniaProperty.Register<NumberBox, bool>(nameof(IsValidationEnabled));

    public static readonly StyledProperty<InputValidationKind> ValidationKindProperty =
        AvaloniaProperty.Register<NumberBox, InputValidationKind>(nameof(ValidationKind), InputValidationKind.Decimal);

    public static readonly StyledProperty<string?> ValidationFormatProperty =
        AvaloniaProperty.Register<NumberBox, string?>(nameof(ValidationFormat));

    public static readonly StyledProperty<string?> ValidationPatternProperty =
        AvaloniaProperty.Register<NumberBox, string?>(nameof(ValidationPattern));

    public static readonly StyledProperty<string?> ValidationMessageTemplateProperty =
        AvaloniaProperty.Register<NumberBox, string?>(nameof(ValidationMessageTemplate),
            InputValidation.DefaultMessageTemplate);

    public static readonly StyledProperty<bool> AllowEmptyProperty =
        AvaloniaProperty.Register<NumberBox, bool>(nameof(AllowEmpty), true);

    public static readonly DirectProperty<NumberBox, bool> HasValidationErrorProperty =
        AvaloniaProperty.RegisterDirect<NumberBox, bool>(nameof(HasValidationError), o => o.HasValidationError);

    public static readonly DirectProperty<NumberBox, string?> ValidationErrorMessageProperty =
        AvaloniaProperty.RegisterDirect<NumberBox, string?>(nameof(ValidationErrorMessage), o => o.ValidationErrorMessage);

    private bool _hasError;
    private string? _errorMessage;

    public event EventHandler? ValidationStateChanged;

    public bool IsValidationEnabled
    {
        get => GetValue(IsValidationEnabledProperty);
        set => SetValue(IsValidationEnabledProperty, value);
    }

    public InputValidationKind ValidationKind
    {
        get => GetValue(ValidationKindProperty);
        set => SetValue(ValidationKindProperty, value);
    }

    public string? ValidationFormat
    {
        get => GetValue(ValidationFormatProperty);
        set => SetValue(ValidationFormatProperty, value);
    }

    public string? ValidationPattern
    {
        get => GetValue(ValidationPatternProperty);
        set => SetValue(ValidationPatternProperty, value);
    }

    public string? ValidationMessageTemplate
    {
        get => GetValue(ValidationMessageTemplateProperty);
        set => SetValue(ValidationMessageTemplateProperty, value);
    }

    public bool AllowEmpty
    {
        get => GetValue(AllowEmptyProperty);
        set => SetValue(AllowEmptyProperty, value);
    }

    public bool HasValidationError
    {
        get => _hasError;
        private set => SetAndRaise(HasValidationErrorProperty, ref _hasError, value);
    }

    public string? ValidationErrorMessage
    {
        get => _errorMessage;
        private set => SetAndRaise(ValidationErrorMessageProperty, ref _errorMessage, value);
    }

    partial void InitializeValidation()
    {
        _entry.TextChanged += (_, _) =>
        {
            if (HasValidationError)
                ClearValidationError();
        };
        _entry.LostFocus += (_, _) =>
        {
            if (IsValidationEnabled)
                Validate();
        };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == HasValidationErrorProperty)
                ApplyTheme();
        };
    }

    public bool Validate()
    {
        if (!IsValidationEnabled)
        {
            ClearValidationError();
            return true;
        }

        var result = InputValidation.Evaluate(new InputValidationRequest(
            _entry.Text, ValidationKind, ValidationFormat, ValidationPattern,
            ValidationMessageTemplate, AllowEmpty));
        ApplyValidationResult(result);
        return result.IsValid;
    }

    public void ClearValidationError()
    {
        if (!HasValidationError && ValidationErrorMessage is null)
            return;
        HasValidationError = false;
        ValidationErrorMessage = null;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }
}