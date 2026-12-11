using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Controls;

public partial class TextBox : IValidatableInput
{
    private Brush? _defaultBorderBrush;
    private bool _validationWired;

    public static readonly DependencyProperty IsValidationEnabledProperty =
        DependencyProperty.Register(nameof(IsValidationEnabled), typeof(bool), typeof(TextBox),
            new PropertyMetadata(false));

    public static readonly DependencyProperty ValidationKindProperty =
        DependencyProperty.Register(nameof(ValidationKind), typeof(InputValidationKind), typeof(TextBox),
            new PropertyMetadata(InputValidationKind.None));

    public static readonly DependencyProperty ValidationFormatProperty =
        DependencyProperty.Register(nameof(ValidationFormat), typeof(string), typeof(TextBox),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ValidationPatternProperty =
        DependencyProperty.Register(nameof(ValidationPattern), typeof(string), typeof(TextBox),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ValidationMessageTemplateProperty =
        DependencyProperty.Register(nameof(ValidationMessageTemplate), typeof(string), typeof(TextBox),
            new PropertyMetadata(InputValidation.DefaultMessageTemplate));

    public static readonly DependencyProperty AllowEmptyProperty =
        DependencyProperty.Register(nameof(AllowEmpty), typeof(bool), typeof(TextBox),
            new PropertyMetadata(true));

    public static readonly DependencyProperty HasValidationErrorProperty =
        DependencyProperty.Register(nameof(HasValidationError), typeof(bool), typeof(TextBox),
            new PropertyMetadata(false, OnHasValidationErrorChanged));

    public static readonly DependencyProperty ValidationErrorMessageProperty =
        DependencyProperty.Register(nameof(ValidationErrorMessage), typeof(string), typeof(TextBox),
            new PropertyMetadata(null));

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

    public TextBox()
    {
        IconInteraction.SetTrack(this, true);
        Loaded += OnValidationLoaded;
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

    private void OnValidationLoaded(object sender, RoutedEventArgs e)
    {
        _defaultBorderBrush ??= BorderBrush;
        if (_validationWired)
            return;
        _validationWired = true;
        TextChanged += OnValidationTextChanged;
        LostKeyboardFocus += OnValidationLostFocus;
        ApplyValidationChrome();
    }

    private void OnValidationTextChanged(object sender, TextChangedEventArgs e)
    {
        if (HasValidationError)
            ClearValidationError();
    }

    private void OnValidationLostFocus(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e)
    {
        if (IsValidationEnabled)
            Validate();
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyValidationChrome();
    }

    private void ApplyValidationChrome() =>
        ValidatableInputChrome.ApplyBorderBrush(this, HasValidationError, ref _defaultBorderBrush);

    private static void OnHasValidationErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TextBox)d).ApplyValidationChrome();
}