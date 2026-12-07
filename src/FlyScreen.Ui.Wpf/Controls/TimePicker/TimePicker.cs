using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Controls;

/// <summary>时间选择器：可编辑文本 + 时钟钮 + 可选输入错误反馈。</summary>
[TemplatePart(Name = "PART_Button", Type = typeof(System.Windows.Controls.Button))]
[TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_Hour", Type = typeof(ComboBox))]
[TemplatePart(Name = "PART_Minute", Type = typeof(ComboBox))]
[TemplatePart(Name = "PART_Period", Type = typeof(ComboBox))]
[TemplatePart(Name = "PART_DisplayTextBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Root", Type = typeof(Border))]
public class TimePicker : System.Windows.Controls.Control, IValidatableInput
{
    public const string Clock12Hour = "12HourClock";
    public const string Clock24Hour = "24HourClock";

    private System.Windows.Controls.Button? _button;
    private ComboBox? _hour;
    private ComboBox? _minute;
    private ComboBox? _period;
    private TextBox? _displayTextBox;
    private Border? _root;
    private Brush? _defaultBorderBrush;
    private bool _syncing;
    private bool _syncingText;

    static TimePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TimePicker),
            new FrameworkPropertyMetadata(typeof(TimePicker)));
    }

    public static readonly DependencyProperty SelectedTimeProperty =
        DependencyProperty.Register(nameof(SelectedTime), typeof(TimeSpan?), typeof(TimePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedTimeChanged));

    public static readonly DependencyProperty ClockIdentifierProperty =
        DependencyProperty.Register(nameof(ClockIdentifier), typeof(string), typeof(TimePicker),
            new PropertyMetadata(Clock24Hour, OnClockIdentifierChanged));

    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool), typeof(TimePicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(TimePicker),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(nameof(DisplayText), typeof(string), typeof(TimePicker),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(TimePicker),
            new PropertyMetadata(new CornerRadius(6)));

    public static readonly DependencyProperty FormatProperty =
        DependencyProperty.Register(nameof(Format), typeof(string), typeof(TimePicker),
            new PropertyMetadata(null));

    public static readonly DependencyProperty IsValidationEnabledProperty =
        DependencyProperty.Register(nameof(IsValidationEnabled), typeof(bool), typeof(TimePicker),
            new PropertyMetadata(false));

    public static readonly DependencyProperty ValidationFormatProperty =
        DependencyProperty.Register(nameof(ValidationFormat), typeof(string), typeof(TimePicker),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ValidationKindProperty =
        DependencyProperty.Register(nameof(ValidationKind), typeof(InputValidationKind), typeof(TimePicker),
            new PropertyMetadata(InputValidationKind.Time));

    public static readonly DependencyProperty ValidationPatternProperty =
        DependencyProperty.Register(nameof(ValidationPattern), typeof(string), typeof(TimePicker),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ValidationMessageTemplateProperty =
        DependencyProperty.Register(nameof(ValidationMessageTemplate), typeof(string), typeof(TimePicker),
            new PropertyMetadata(InputValidation.DefaultMessageTemplate));

    public static readonly DependencyProperty AllowEmptyProperty =
        DependencyProperty.Register(nameof(AllowEmpty), typeof(bool), typeof(TimePicker),
            new PropertyMetadata(true));

    public static readonly DependencyProperty HasValidationErrorProperty =
        DependencyProperty.Register(nameof(HasValidationError), typeof(bool), typeof(TimePicker),
            new PropertyMetadata(false, OnHasValidationErrorChanged));

    public static readonly DependencyProperty ValidationErrorMessageProperty =
        DependencyProperty.Register(nameof(ValidationErrorMessage), typeof(string), typeof(TimePicker),
            new PropertyMetadata(null));

    public event EventHandler? ValidationStateChanged;

    public TimeSpan? SelectedTime
    {
        get => (TimeSpan?)GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    public string ClockIdentifier
    {
        get => (string)GetValue(ClockIdentifierProperty);
        set => SetValue(ClockIdentifierProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public string DisplayText
    {
        get => (string)GetValue(DisplayTextProperty);
        private set => SetValue(DisplayTextProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public string Format
    {
        get => (string?)GetValue(FormatProperty) ?? (Is12Hour ? "h:mm tt" : "HH:mm");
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
        if (result.IsValid && ValidationKind is InputValidationKind.Time or InputValidationKind.None)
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
        if (_button is not null)
            _button.Click -= OnButtonClick;
        DetachCombo(_hour);
        DetachCombo(_minute);
        DetachCombo(_period);
        UnhookTextBox();

        base.OnApplyTemplate();

        _root = GetTemplateChild("PART_Root") as Border;
        _defaultBorderBrush = _root?.BorderBrush ?? BorderBrush;
        _button = GetTemplateChild("PART_Button") as System.Windows.Controls.Button;
        _hour = GetTemplateChild("PART_Hour") as ComboBox;
        _minute = GetTemplateChild("PART_Minute") as ComboBox;
        _period = GetTemplateChild("PART_Period") as ComboBox;
        _displayTextBox = GetTemplateChild("PART_DisplayTextBox") as TextBox;

        if (_button is not null)
            _button.Click += OnButtonClick;

        PopulateCombos();
        AttachCombo(_hour);
        AttachCombo(_minute);
        AttachCombo(_period);
        HookTextBox();
        SyncCombosFromTime();
        UpdateDisplay();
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

    private void OnDisplayLostFocus(object sender, KeyboardFocusChangedEventArgs e) => CommitText();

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
            SetCurrentValue(SelectedTimeProperty, null);
            UpdateDisplay();
            return;
        }

        if (InputValidation.TryParseTime(text, format, out var time))
        {
            ClearValidationError();
            SetCurrentValue(SelectedTimeProperty, time);
            SyncCombosFromTime();
            UpdateDisplay();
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
            SetCurrentValue(SelectedTimeProperty, null);
            return;
        }

        if (InputValidation.TryParseTime(text, format, out var time))
            SetCurrentValue(SelectedTimeProperty, time);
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
        _root.BorderBrush = HasValidationError
            ? TryFindResource("DangerBrush") as Brush ?? TryFindResource("Danger") as Brush ?? Brushes.Red
            : BorderBrush ?? _defaultBorderBrush;
    }

    private static void OnHasValidationErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TimePicker)d).ApplyErrorChrome();

    private void OnButtonClick(object sender, RoutedEventArgs e) =>
        IsDropDownOpen = !IsDropDownOpen;

    private void AttachCombo(ComboBox? box)
    {
        if (box is not null)
            box.SelectionChanged += OnComboChanged;
    }

    private void DetachCombo(ComboBox? box)
    {
        if (box is not null)
            box.SelectionChanged -= OnComboChanged;
    }

    private void PopulateCombos()
    {
        if (_hour is not null)
        {
            _hour.Items.Clear();
            if (Is12Hour)
            {
                for (var h = 1; h <= 12; h++)
                    _hour.Items.Add(h.ToString("00", CultureInfo.InvariantCulture));
            }
            else
            {
                for (var h = 0; h < 24; h++)
                    _hour.Items.Add(h.ToString("00", CultureInfo.InvariantCulture));
            }
        }

        if (_minute is not null)
        {
            _minute.Items.Clear();
            for (var m = 0; m < 60; m++)
                _minute.Items.Add(m.ToString("00", CultureInfo.InvariantCulture));
        }

        if (_period is not null)
        {
            if (Is12Hour)
            {
                _period.Visibility = Visibility.Visible;
                _period.Items.Clear();
                _period.Items.Add("AM");
                _period.Items.Add("PM");
            }
            else
            {
                _period.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void OnComboChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || _hour?.SelectedItem is null || _minute?.SelectedItem is null)
            return;
        if (!int.TryParse(_hour.SelectedItem.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var hour))
            return;
        if (!int.TryParse(_minute.SelectedItem.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var minute))
            return;

        var hour24 = hour;
        if (Is12Hour)
        {
            var period = _period?.SelectedItem?.ToString() ?? "AM";
            hour24 = hour % 12;
            if (string.Equals(period, "PM", StringComparison.OrdinalIgnoreCase))
                hour24 += 12;
        }

        ClearValidationError();
        SelectedTime = new TimeSpan(hour24, minute, 0);
        UpdateDisplay();
    }

    private static void OnSelectedTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePicker picker)
        {
            picker.SyncCombosFromTime();
            picker.UpdateDisplay();
        }
    }

    private static void OnClockIdentifierChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimePicker picker)
        {
            picker.PopulateCombos();
            picker.SyncCombosFromTime();
            picker.UpdateDisplay();
        }
    }

    private void SyncCombosFromTime()
    {
        if (_hour is null || _minute is null)
            return;

        _syncing = true;
        var time = SelectedTime ?? TimeSpan.Zero;
        if (Is12Hour)
        {
            var hour24 = time.Hours;
            var period = hour24 >= 12 ? "PM" : "AM";
            var hour12 = hour24 % 12;
            if (hour12 == 0)
                hour12 = 12;
            _hour.SelectedItem = hour12.ToString("00", CultureInfo.InvariantCulture);
            if (_period is not null)
                _period.SelectedItem = period;
        }
        else
        {
            _hour.SelectedItem = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        }

        _minute.SelectedItem = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
        _syncing = false;
    }

    private void UpdateDisplay()
    {
        DisplayText = SelectedTime is { } t
            ? DateTime.Today.Add(t).ToString(Format, CultureInfo.CurrentCulture)
            : string.Empty;

        if (_displayTextBox is null) return;
        _syncingText = true;
        try
        {
            _displayTextBox.Text = DisplayText;
        }
        finally
        {
            _syncingText = false;
        }
    }

    private bool Is12Hour =>
        string.Equals(ClockIdentifier, Clock12Hour, StringComparison.OrdinalIgnoreCase);
}
