using Avalonia;
using Avalonia.Media;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Avalonia.Controls;

public partial class PathBreadcrumbBar : IValidatableInput
{
    public static readonly StyledProperty<bool> IsValidationEnabledProperty =
        AvaloniaProperty.Register<PathBreadcrumbBar, bool>(nameof(IsValidationEnabled));

    public static readonly StyledProperty<InputValidationKind> ValidationKindProperty =
        AvaloniaProperty.Register<PathBreadcrumbBar, InputValidationKind>(nameof(ValidationKind), InputValidationKind.Regex);

    public static readonly StyledProperty<string?> ValidationFormatProperty =
        AvaloniaProperty.Register<PathBreadcrumbBar, string?>(nameof(ValidationFormat));

    public static readonly StyledProperty<string?> ValidationPatternProperty =
        AvaloniaProperty.Register<PathBreadcrumbBar, string?>(nameof(ValidationPattern));

    public static readonly StyledProperty<string?> ValidationMessageTemplateProperty =
        AvaloniaProperty.Register<PathBreadcrumbBar, string?>(nameof(ValidationMessageTemplate),
            InputValidation.DefaultMessageTemplate);

    public static readonly StyledProperty<bool> AllowEmptyProperty =
        AvaloniaProperty.Register<PathBreadcrumbBar, bool>(nameof(AllowEmpty), true);

    public static readonly DirectProperty<PathBreadcrumbBar, bool> HasValidationErrorProperty =
        AvaloniaProperty.RegisterDirect<PathBreadcrumbBar, bool>(nameof(HasValidationError), o => o.HasValidationError);

    public static readonly DirectProperty<PathBreadcrumbBar, string?> ValidationErrorMessageProperty =
        AvaloniaProperty.RegisterDirect<PathBreadcrumbBar, string?>(nameof(ValidationErrorMessage), o => o.ValidationErrorMessage);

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

    public bool Validate() => ValidateText(_editor.Text);

    public bool ValidateText(string? text)
    {
        if (!IsValidationEnabled)
        {
            ClearValidationError();
            return true;
        }

        var result = InputValidation.Evaluate(new InputValidationRequest(
            text, ValidationKind, ValidationFormat, ValidationPattern,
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
        ApplyAddressChrome();
    }

    partial void InitializeValidation()
    {
        _editor.TextChanged += (_, _) =>
        {
            if (HasValidationError)
                ClearValidationError();
        };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == HasValidationErrorProperty)
                ApplyAddressChrome();
        };
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyAddressChrome();
    }

    private void ApplyAddressChrome()
    {
        if (HasValidationError)
            _address.BorderBrush = TryThemeBrush("DangerBrush") ?? Brushes.Red;
        else
            _address.BorderBrush = TryThemeBrush("ControlStrokeBrush") ?? TryThemeBrush("StrokePrimaryBrush") ?? Brushes.Gray;
    }

    private IBrush? TryThemeBrush(string key) => Brush(key);
}