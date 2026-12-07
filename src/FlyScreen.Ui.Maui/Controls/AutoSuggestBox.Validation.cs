using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Maui.Controls;

public partial class AutoSuggestBox : IValidatableInput
{
    public static readonly BindableProperty IsValidationEnabledProperty =
        BindableProperty.Create(nameof(IsValidationEnabled), typeof(bool), typeof(AutoSuggestBox), false,
            propertyChanged: SyncValidationToEntry);

    public static readonly BindableProperty ValidationKindProperty =
        BindableProperty.Create(nameof(ValidationKind), typeof(InputValidationKind), typeof(AutoSuggestBox),
            InputValidationKind.None, propertyChanged: SyncValidationToEntry);

    public static readonly BindableProperty ValidationFormatProperty =
        BindableProperty.Create(nameof(ValidationFormat), typeof(string), typeof(AutoSuggestBox), null,
            propertyChanged: SyncValidationToEntry);

    public static readonly BindableProperty ValidationPatternProperty =
        BindableProperty.Create(nameof(ValidationPattern), typeof(string), typeof(AutoSuggestBox), null,
            propertyChanged: SyncValidationToEntry);

    public static readonly BindableProperty ValidationMessageTemplateProperty =
        BindableProperty.Create(nameof(ValidationMessageTemplate), typeof(string), typeof(AutoSuggestBox),
            InputValidation.DefaultMessageTemplate, propertyChanged: SyncValidationToEntry);

    public static readonly BindableProperty AllowEmptyProperty =
        BindableProperty.Create(nameof(AllowEmpty), typeof(bool), typeof(AutoSuggestBox), true,
            propertyChanged: SyncValidationToEntry);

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

    public bool HasValidationError => _entry.HasValidationError;

    public string? ValidationErrorMessage => _entry.ValidationErrorMessage;

    public bool Validate() { PushValidationToEntry(); return _entry.Validate(); }

    public void ClearValidationError() => _entry.ClearValidationError();

    partial void InitializeValidation()
    {
        _entry.ValidationStateChanged += (_, _) => ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        PushValidationToEntry();
    }

    private static void SyncValidationToEntry(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is AutoSuggestBox box)
            box.PushValidationToEntry();
    }

    private void PushValidationToEntry()
    {
        _entry.IsValidationEnabled = IsValidationEnabled;
        _entry.ValidationKind = ValidationKind;
        _entry.ValidationFormat = ValidationFormat;
        _entry.ValidationPattern = ValidationPattern;
        _entry.ValidationMessageTemplate = ValidationMessageTemplate;
        _entry.AllowEmpty = AllowEmpty;
    }
}