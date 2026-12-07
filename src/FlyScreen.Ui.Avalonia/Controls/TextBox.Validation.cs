using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Avalonia.Controls;

public partial class TextBox : IValidatableInput
{
    public static readonly StyledProperty<bool> IsValidationEnabledProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(IsValidationEnabled));

    public static readonly StyledProperty<InputValidationKind> ValidationKindProperty =
        AvaloniaProperty.Register<TextBox, InputValidationKind>(nameof(ValidationKind), InputValidationKind.None);

    public static readonly StyledProperty<string?> ValidationFormatProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(ValidationFormat));

    public static readonly StyledProperty<string?> ValidationPatternProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(ValidationPattern));

    public static readonly StyledProperty<string?> ValidationMessageTemplateProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(ValidationMessageTemplate),
            InputValidation.DefaultMessageTemplate);

    public static readonly StyledProperty<bool> AllowEmptyProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(AllowEmpty), true);

    public static readonly DirectProperty<TextBox, bool> HasValidationErrorProperty =
        AvaloniaProperty.RegisterDirect<TextBox, bool>(nameof(HasValidationError), o => o.HasValidationError);

    public static readonly DirectProperty<TextBox, string?> ValidationErrorMessageProperty =
        AvaloniaProperty.RegisterDirect<TextBox, string?>(nameof(ValidationErrorMessage), o => o.ValidationErrorMessage);

    private bool _hasError;
    private string? _errorMessage;
    private bool _validationWired;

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
        if (_validationWired)
            return;
        _validationWired = true;
        TextChanged += (_, _) =>
        {
            if (HasValidationError)
                ClearValidationError();
        };
        LostFocus += (_, _) =>
        {
            if (IsValidationEnabled)
                Validate();
        };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == HasValidationErrorProperty)
                ApplyValidationChrome();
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
            GetValidationText(), ValidationKind, ValidationFormat, ValidationPattern,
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
        ApplyValidationChrome();
    }

    protected virtual string? GetValidationText() => Text;

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyValidationChrome();
    }

    private void ApplyValidationChrome()
    {
        var danger = Brush("DangerBrush", Brushes.Red);
        var stroke = Brush("ControlStrokeBrush", new SolidColorBrush(Color.Parse("#D1D5DB")));
        BorderBrush = HasValidationError ? danger : stroke;
        if (HasValidationError)
            Classes.Add("error");
        else
            Classes.Remove("error");
    }

    private IBrush Brush(string key, IBrush fallback) =>
        global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var v) == true && v is IBrush b
            ? b
            : fallback;
}