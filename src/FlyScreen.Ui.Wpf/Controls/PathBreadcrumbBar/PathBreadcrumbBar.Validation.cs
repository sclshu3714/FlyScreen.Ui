using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Controls;

public partial class PathBreadcrumbBar : IValidatableInput
{
  private Brush? _defaultAddressBorderBrush;

  public static readonly DependencyProperty IsValidationEnabledProperty =
      DependencyProperty.Register(nameof(IsValidationEnabled), typeof(bool), typeof(PathBreadcrumbBar),
          new PropertyMetadata(false));

  public static readonly DependencyProperty ValidationKindProperty =
      DependencyProperty.Register(nameof(ValidationKind), typeof(InputValidationKind), typeof(PathBreadcrumbBar),
          new PropertyMetadata(InputValidationKind.Regex));

  public static readonly DependencyProperty ValidationFormatProperty =
      DependencyProperty.Register(nameof(ValidationFormat), typeof(string), typeof(PathBreadcrumbBar),
          new PropertyMetadata(null));

  public static readonly DependencyProperty ValidationPatternProperty =
      DependencyProperty.Register(nameof(ValidationPattern), typeof(string), typeof(PathBreadcrumbBar),
          new PropertyMetadata(null));

  public static readonly DependencyProperty ValidationMessageTemplateProperty =
      DependencyProperty.Register(nameof(ValidationMessageTemplate), typeof(string), typeof(PathBreadcrumbBar),
          new PropertyMetadata(InputValidation.DefaultMessageTemplate));

  public static readonly DependencyProperty AllowEmptyProperty =
      DependencyProperty.Register(nameof(AllowEmpty), typeof(bool), typeof(PathBreadcrumbBar),
          new PropertyMetadata(true));

  public static readonly DependencyProperty HasValidationErrorProperty =
      DependencyProperty.Register(nameof(HasValidationError), typeof(bool), typeof(PathBreadcrumbBar),
          new PropertyMetadata(false, OnHasValidationErrorChanged));

  public static readonly DependencyProperty ValidationErrorMessageProperty =
      DependencyProperty.Register(nameof(ValidationErrorMessage), typeof(string), typeof(PathBreadcrumbBar),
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

  public bool Validate() => ValidateText(_editBox?.Text);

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
    ApplyValidationChrome();
  }

  private void WireValidationEditor()
  {
    if (_editBox is null || _address is null)
      return;
    _defaultAddressBorderBrush ??= _address.BorderBrush;
    _editBox.TextChanged += (_, _) =>
    {
      if (HasValidationError)
        ClearValidationError();
    };
    ApplyValidationChrome();
  }

  private void ApplyValidationResult(InputValidationResult result)
  {
    HasValidationError = !result.IsValid;
    ValidationErrorMessage = result.ErrorMessage;
    ValidationStateChanged?.Invoke(this, EventArgs.Empty);
    ApplyValidationChrome();
  }

  private void ApplyValidationChrome()
  {
    if (_address is null)
      return;
    _defaultAddressBorderBrush ??= _address.BorderBrush;
    _address.BorderBrush = HasValidationError
        ? ValidatableInputChrome.ResolveDangerBrush(this)
        : _defaultAddressBorderBrush;
  }

  private static void OnHasValidationErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
      ((PathBreadcrumbBar)d).ApplyValidationChrome();
}