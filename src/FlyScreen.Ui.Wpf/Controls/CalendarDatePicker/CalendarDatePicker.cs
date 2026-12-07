using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Controls;

/// <summary>日历日期选择器：可编辑文本 + 日历钮 + 可选输入错误反馈。</summary>
[TemplatePart(Name = "PART_CalendarButton", Type = typeof(System.Windows.Controls.Button))]
[TemplatePart(Name = "PART_CalendarPopup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_Calendar", Type = typeof(System.Windows.Controls.Calendar))]
[TemplatePart(Name = "PART_DisplayTextBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Root", Type = typeof(Border))]
public class CalendarDatePicker : System.Windows.Controls.Control, IValidatableInput
{
    private System.Windows.Controls.Calendar? _calendar;
    private TextBox? _displayTextBox;
    private Border? _root;
    private Brush? _defaultBorderBrush;
    private bool _syncingDate;
    private bool _syncingText;
    private bool _ignoreCalendarSelection;

    static CalendarDatePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarDatePicker),
            new FrameworkPropertyMetadata(typeof(CalendarDatePicker)));
    }

    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(nameof(SelectedDate), typeof(DateTime?), typeof(CalendarDatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedDateChanged));

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(CalendarDatePicker),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsCalendarOpenProperty =
        DependencyProperty.Register(nameof(IsCalendarOpen), typeof(bool), typeof(CalendarDatePicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsCalendarOpenChanged));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(CalendarDatePicker),
            new PropertyMetadata(new CornerRadius(6)));

    public static readonly DependencyProperty FormatProperty =
        DependencyProperty.Register(nameof(Format), typeof(string), typeof(CalendarDatePicker),
            new PropertyMetadata(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern,
                (_, __) => { /* refreshed via SelectedDate */ }));

    public static readonly DependencyProperty IsValidationEnabledProperty =
        DependencyProperty.Register(nameof(IsValidationEnabled), typeof(bool), typeof(CalendarDatePicker),
            new PropertyMetadata(false));

    public static readonly DependencyProperty ValidationFormatProperty =
        DependencyProperty.Register(nameof(ValidationFormat), typeof(string), typeof(CalendarDatePicker),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ValidationKindProperty =
        DependencyProperty.Register(nameof(ValidationKind), typeof(InputValidationKind), typeof(CalendarDatePicker),
            new PropertyMetadata(InputValidationKind.Date));

    public static readonly DependencyProperty ValidationPatternProperty =
        DependencyProperty.Register(nameof(ValidationPattern), typeof(string), typeof(CalendarDatePicker),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ValidationMessageTemplateProperty =
        DependencyProperty.Register(nameof(ValidationMessageTemplate), typeof(string), typeof(CalendarDatePicker),
            new PropertyMetadata(InputValidation.DefaultMessageTemplate));

    public static readonly DependencyProperty AllowEmptyProperty =
        DependencyProperty.Register(nameof(AllowEmpty), typeof(bool), typeof(CalendarDatePicker),
            new PropertyMetadata(true));

    public static readonly DependencyProperty HasValidationErrorProperty =
        DependencyProperty.Register(nameof(HasValidationError), typeof(bool), typeof(CalendarDatePicker),
            new PropertyMetadata(false, OnHasValidationErrorChanged));

    public static readonly DependencyProperty ValidationErrorMessageProperty =
        DependencyProperty.Register(nameof(ValidationErrorMessage), typeof(string), typeof(CalendarDatePicker),
            new PropertyMetadata(null));

    public event EventHandler? ValidationStateChanged;

    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public bool IsCalendarOpen
    {
        get => (bool)GetValue(IsCalendarOpenProperty);
        set => SetValue(IsCalendarOpenProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public string Format
    {
        get => (string)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    public bool IsValidationEnabled
    {
        get => (bool)GetValue(IsValidationEnabledProperty);
        set => SetValue(IsValidationEnabledProperty, value);
    }

    public string? ValidationFormat
    {
        get => (string?)GetValue(ValidationFormatProperty) ?? Format;
        set => SetValue(ValidationFormatProperty, value);
    }

    public InputValidationKind ValidationKind
    {
        get => (InputValidationKind)GetValue(ValidationKindProperty);
        set => SetValue(ValidationKindProperty, value);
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

        var text = _displayTextBox?.Text;
        var result = InputValidation.Evaluate(new InputValidationRequest(
            text, ValidationKind, ValidationFormat ?? Format, ValidationPattern,
            ValidationMessageTemplate, AllowEmpty));
        ApplyValidationResult(result);
        if (result.IsValid && ValidationKind is InputValidationKind.Date or InputValidationKind.None)
            ApplyParsed(text, ValidationFormat ?? Format);
        return result.IsValid;
    }

    public void ClearValidationError()
    {
        if (!HasValidationError && ValidationErrorMessage is null)
            return;
        HasValidationError = false;
        ValidationErrorMessage = null;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyErrorChrome();
    }

    public override void OnApplyTemplate()
    {
        if (_calendar is not null)
            _calendar.SelectedDatesChanged -= OnCalendarSelectedDatesChanged;
        if (GetTemplateChild("PART_CalendarButton") is System.Windows.Controls.Button oldBtn)
            oldBtn.Click -= OnCalendarButtonClick;
        UnhookTextBox();

        base.OnApplyTemplate();

        _root = GetTemplateChild("PART_Root") as Border;
        _defaultBorderBrush = _root?.BorderBrush ?? BorderBrush;
        _calendar = GetTemplateChild("PART_Calendar") as System.Windows.Controls.Calendar;
        _displayTextBox = GetTemplateChild("PART_DisplayTextBox") as TextBox;

        if (_calendar is not null)
        {
            _calendar.SelectedDatesChanged += OnCalendarSelectedDatesChanged;
            SyncCalendarFromSelectedDate();
        }

        if (GetTemplateChild("PART_CalendarButton") is System.Windows.Controls.Button btn)
            btn.Click += OnCalendarButtonClick;

        HookTextBox();
        UpdateDisplayText();
        ApplyErrorChrome();
    }

    private void HookTextBox()
    {
        if (_displayTextBox is null) return;
        _displayTextBox.LostKeyboardFocus += OnDisplayLostFocus;
        _displayTextBox.PreviewKeyDown += OnDisplayPreviewKeyDown;
        _displayTextBox.TextChanged += OnDisplayTextChanged;
    }

    private void UnhookTextBox()
    {
        if (_displayTextBox is null) return;
        _displayTextBox.LostKeyboardFocus -= OnDisplayLostFocus;
        _displayTextBox.PreviewKeyDown -= OnDisplayPreviewKeyDown;
        _displayTextBox.TextChanged -= OnDisplayTextChanged;
    }

    private void OnDisplayTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingText) return;
        if (HasValidationError)
            ClearValidationError();
    }

    private void OnDisplayPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        CommitText();
        e.Handled = true;
    }

    private void OnDisplayLostFocus(object sender, KeyboardFocusChangedEventArgs e) => CommitText();

    private void CommitText()
    {
        var text = _displayTextBox?.Text?.Trim() ?? "";
        var format = ValidationFormat ?? Format;
        if (string.IsNullOrEmpty(text))
        {
            if (IsValidationEnabled && !AllowEmpty)
            {
                ApplyValidationResult(InputValidationResult.Fail(
                    InputValidation.FormatMessage(ValidationMessageTemplate, text, format)));
                return;
            }

            ClearValidationError();
            SetCurrentValue(SelectedDateProperty, null);
            return;
        }

        if (InputValidation.TryParseDate(text, format, out var date))
        {
            ClearValidationError();
            SetCurrentValue(SelectedDateProperty, date.Date);
            UpdateDisplayText();
            return;
        }

        if (IsValidationEnabled)
        {
            ApplyValidationResult(InputValidation.Evaluate(new InputValidationRequest(
                text, ValidationKind, ValidationFormat ?? Format, ValidationPattern,
                ValidationMessageTemplate, AllowEmpty)));
        }
    }

    private void ApplyParsed(string? text, string? format)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            SetCurrentValue(SelectedDateProperty, null);
            return;
        }

        if (InputValidation.TryParseDate(text, format, out var date))
            SetCurrentValue(SelectedDateProperty, date.Date);
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyErrorChrome();
    }

    private void ApplyErrorChrome()
    {
        if (_root is null) return;
        if (HasValidationError)
        {
            _root.BorderBrush = TryFindResource("DangerBrush") as Brush
                                ?? TryFindResource("Danger") as Brush
                                ?? Brushes.Red;
        }
        else
        {
            _root.BorderBrush = BorderBrush ?? _defaultBorderBrush;
        }
    }

    private static void OnHasValidationErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((CalendarDatePicker)d).ApplyErrorChrome();

    private void OnCalendarButtonClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (IsCalendarOpen)
        {
            SetCurrentValue(IsCalendarOpenProperty, false);
            return;
        }

        _ignoreCalendarSelection = true;
        SetCurrentValue(IsCalendarOpenProperty, true);
        Dispatcher.BeginInvoke(() => _ignoreCalendarSelection = false, DispatcherPriority.Loaded);
    }

    private static void OnIsCalendarOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not CalendarDatePicker picker || e.NewValue is not true)
            return;
        picker._ignoreCalendarSelection = true;
        picker.SyncCalendarFromSelectedDate();
        picker.Dispatcher.BeginInvoke(() => picker._ignoreCalendarSelection = false, DispatcherPriority.Loaded);
    }

    private void OnCalendarSelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncingDate || _ignoreCalendarSelection || !IsCalendarOpen)
            return;
        if (e.AddedItems.Count == 0)
            return;
        if (_calendar?.SelectedDate is not DateTime date)
            return;

        ClearValidationError();
        _syncingDate = true;
        try
        {
            SetCurrentValue(SelectedDateProperty, date.Date);
        }
        finally
        {
            _syncingDate = false;
        }

        UpdateDisplayText();
        SetCurrentValue(IsCalendarOpenProperty, false);
    }

    private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not CalendarDatePicker picker)
            return;
        picker.SyncCalendarFromSelectedDate();
        picker.UpdateDisplayText();
    }

    private void SyncCalendarFromSelectedDate()
    {
        if (_calendar is null)
            return;
        var date = SelectedDate;
        if (_calendar.SelectedDate == date)
            return;

        _syncingDate = true;
        try
        {
            _calendar.SelectedDate = date;
            if (date is { } d)
                _calendar.DisplayDate = d;
        }
        finally
        {
            _syncingDate = false;
        }
    }

    private void UpdateDisplayText()
    {
        if (_displayTextBox is null)
            return;
        _syncingText = true;
        try
        {
            _displayTextBox.Text = SelectedDate is { } date
                ? date.ToString(Format, CultureInfo.CurrentCulture)
                : string.Empty;
        }
        finally
        {
            _syncingText = false;
        }
    }
}
