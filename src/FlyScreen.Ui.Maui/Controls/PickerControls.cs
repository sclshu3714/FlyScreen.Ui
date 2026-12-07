using System.Globalization;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Validation;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 日期选择：一体壳 + 可编辑文本 + 右侧日历钮；可选输入错误反馈。
/// </summary>
public class CalendarDatePicker : Border, IValidatableInput
{
    public static readonly BindableProperty SelectedDateProperty =
        BindableProperty.Create(nameof(SelectedDate), typeof(DateTime?), typeof(CalendarDatePicker), null,
            BindingMode.TwoWay, propertyChanged: OnSelectedDateChanged);

    public static readonly BindableProperty PlaceholderTextProperty =
        BindableProperty.Create(nameof(PlaceholderText), typeof(string), typeof(CalendarDatePicker), string.Empty,
            propertyChanged: (b, _, n) => ((CalendarDatePicker)b)._entry.Placeholder = n as string ?? "");

    public static readonly BindableProperty IsCalendarOpenProperty =
        BindableProperty.Create(nameof(IsCalendarOpen), typeof(bool), typeof(CalendarDatePicker), false,
            BindingMode.TwoWay, propertyChanged: OnCalendarOpenChanged);

    public static readonly BindableProperty CornerRadiusProperty =
        BindableProperty.Create(nameof(CornerRadius), typeof(CornerRadius), typeof(CalendarDatePicker),
            new CornerRadius(6), propertyChanged: (b, _, n) =>
                ((CalendarDatePicker)b).StrokeShape = new RoundRectangle { CornerRadius = (CornerRadius)n });

    public static readonly BindableProperty FormatProperty =
        BindableProperty.Create(nameof(Format), typeof(string), typeof(CalendarDatePicker),
            CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern,
            propertyChanged: (b, _, _) => ((CalendarDatePicker)b).RefreshTextFromValue());

    public static readonly BindableProperty IsValidationEnabledProperty =
        BindableProperty.Create(nameof(IsValidationEnabled), typeof(bool), typeof(CalendarDatePicker), false);

    public static readonly BindableProperty ValidationFormatProperty =
        BindableProperty.Create(nameof(ValidationFormat), typeof(string), typeof(CalendarDatePicker), null);

    public static readonly BindableProperty ValidationKindProperty =
        BindableProperty.Create(nameof(ValidationKind), typeof(InputValidationKind), typeof(CalendarDatePicker),
            InputValidationKind.Date);

    public static readonly BindableProperty ValidationPatternProperty =
        BindableProperty.Create(nameof(ValidationPattern), typeof(string), typeof(CalendarDatePicker), null);

    public static readonly BindableProperty ValidationMessageTemplateProperty =
        BindableProperty.Create(nameof(ValidationMessageTemplate), typeof(string), typeof(CalendarDatePicker),
            InputValidation.DefaultMessageTemplate);

    public static readonly BindableProperty AllowEmptyProperty =
        BindableProperty.Create(nameof(AllowEmpty), typeof(bool), typeof(CalendarDatePicker), true);

    public static readonly BindableProperty HasValidationErrorProperty =
        BindableProperty.Create(nameof(HasValidationError), typeof(bool), typeof(CalendarDatePicker), false,
            propertyChanged: (b, _, _) => ((CalendarDatePicker)b).ApplyTheme());

    public static readonly BindableProperty ValidationErrorMessageProperty =
        BindableProperty.Create(nameof(ValidationErrorMessage), typeof(string), typeof(CalendarDatePicker), null);

    private readonly Entry _entry;
    private readonly SymbolIcon _calendarIcon = new(Symbol.Calendar) { IconSize = 16 };
    private readonly Border _iconButton;
    private readonly DatePicker _picker = new()
    {
        Opacity = 0.01,
        HorizontalOptions = LayoutOptions.Fill,
        VerticalOptions = LayoutOptions.Fill
    };
    private bool _syncing;
    private bool _committing;
    private bool _hovered;

    public CalendarDatePicker()
    {
        HeightRequest = 32;
        MinimumHeightRequest = 32;
        Padding = new Thickness(10, 0, 4, 0);
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6) };

        _entry = FlyInput.Configure(new Entry
        {
            Placeholder = PlaceholderText,
            ReturnType = ReturnType.Done
        });
        _entry.StyleClass = ["FlyBare"];
        FlyInputChrome.StripNativeChrome(_entry);
        _entry.TextChanged += (_, _) =>
        {
            if (_syncing) return;
            if (HasValidationError)
                ClearValidationError();
        };
        _entry.Completed += (_, _) => CommitText();
        _entry.Unfocused += (_, _) =>
        {
            if (_committing) return;
            Dispatcher.Dispatch(() =>
            {
                if (!_committing)
                    CommitText();
            });
        };

        _iconButton = new Border
        {
            WidthRequest = 28,
            HeightRequest = 28,
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            VerticalOptions = LayoutOptions.Center,
            Content = _calendarIcon
        };
        _calendarIcon.HorizontalOptions = LayoutOptions.Center;
        _calendarIcon.VerticalOptions = LayoutOptions.Center;

        var iconCell = new Grid { WidthRequest = 28, HeightRequest = 28 };
        iconCell.Add(_iconButton);
        iconCell.Add(_picker);

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        row.Add(_entry, 0);
        row.Add(iconCell, 1);
        Content = row;

        _picker.DateSelected += (_, e) =>
        {
            if (_syncing) return;
            ClearValidationError();
            SelectedDate = e.NewDate.Date;
            IsCalendarOpen = false;
        };
        _picker.Focused += (_, _) => SetValue(IsCalendarOpenProperty, true);
        _picker.Unfocused += (_, _) => SetValue(IsCalendarOpenProperty, false);

        var iconTap = new TapGestureRecognizer();
        iconTap.Tapped += (_, _) => OpenPicker();
        _iconButton.GestureRecognizers.Add(iconTap);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => ApplyChrome(hovered: true);
        pointer.PointerExited += (_, _) => ApplyChrome(hovered: false);
        GestureRecognizers.Add(pointer);

        ThemeService.Changed += (_, _) => ApplyTheme();
        ApplyTheme();
        RefreshTextFromValue();
        SyncPickerDate(SelectedDate);
    }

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

    private InputValidationRequest BuildRequest(string? text) => new(
        text, ValidationKind, ValidationFormat ?? Format, ValidationPattern,
        ValidationMessageTemplate, AllowEmpty);

    public bool Validate()
    {
        if (!IsValidationEnabled)
        {
            ClearValidationError();
            return true;
        }

        var text = _entry.Text;
        var result = InputValidation.Evaluate(BuildRequest(text));
        ApplyValidationResult(result);
        if (result.IsValid && ValidationKind is InputValidationKind.Date or InputValidationKind.None)
            TryApplyParsedDate(text, ValidationFormat ?? Format);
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

    private void CommitText()
    {
        if (_committing) return;
        _committing = true;
        try
        {
            var text = _entry.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(text))
            {
                if (IsValidationEnabled && !AllowEmpty)
                {
                    ApplyValidationResult(InputValidationResult.Fail(
                        InputValidation.FormatMessage(ValidationMessageTemplate, text, ValidationFormat ?? Format)));
                    return;
                }

                ClearValidationError();
                SelectedDate = null;
                return;
            }

            var format = ValidationFormat ?? Format;
            if (InputValidation.TryParseDate(text, format, out var date))
            {
                ClearValidationError();
                SelectedDate = date.Date;
                RefreshTextFromValue();
                return;
            }

            if (IsValidationEnabled)
            {
                ApplyValidationResult(InputValidation.Evaluate(BuildRequest(text)));
            }
        }
        finally
        {
            _committing = false;
        }
    }

    private void TryApplyParsedDate(string? text, string? format)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            SelectedDate = null;
            return;
        }

        if (InputValidation.TryParseDate(text, format, out var date))
            SelectedDate = date.Date;
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    private void OpenPicker()
    {
        IsCalendarOpen = true;
        _picker.Focus();
    }

    private static void OnSelectedDateChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var picker = (CalendarDatePicker)bindable;
        picker.SyncPickerDate(newValue as DateTime?);
        picker.RefreshTextFromValue();
    }

    private static void OnCalendarOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var picker = (CalendarDatePicker)bindable;
        if ((bool)newValue)
            picker._picker.Focus();
        else
            picker._picker.Unfocus();
        picker.ApplyTheme();
    }

    private void SyncPickerDate(DateTime? date)
    {
        _syncing = true;
        try
        {
            if (date is { } d)
                _picker.SetValue(DatePicker.DateProperty, d.Date);
        }
        finally
        {
            _syncing = false;
        }
    }

    private void RefreshTextFromValue()
    {
        _syncing = true;
        try
        {
            _entry.Text = SelectedDate is { } date
                ? date.ToString(Format, CultureInfo.CurrentCulture)
                : string.Empty;
            _entry.Placeholder = string.IsNullOrEmpty(PlaceholderText) ? " " : PlaceholderText;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void ApplyChrome(bool? hovered = null)
    {
        if (hovered is { } h) _hovered = h;
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        BackgroundColor = ThemeColors.Get("ControlFill", Colors.White);
        if (HasValidationError)
            Stroke = ThemeColors.Get("Danger", Colors.Red);
        else if (_hovered || IsCalendarOpen)
            Stroke = ThemeColors.Get("Accent", Colors.DodgerBlue);
        else
            Stroke = ThemeColors.Get("ControlStroke", Colors.LightGray);
        _calendarIcon.Foreground = ThemeColors.Get("TextSecondary", Colors.Gray);
        _entry.TextColor = ThemeColors.Get("TextPrimary", Colors.Black);
        _entry.PlaceholderColor = ThemeColors.Get("TextSecondary", Colors.Gray);
    }
}

/// <summary>
/// 时间选择：一体壳 + 可编辑文本 + 右侧时钟钮；可选输入错误反馈。
/// </summary>
public class TimePicker : Border, IValidatableInput
{
    public const string Clock12Hour = "12HourClock";
    public const string Clock24Hour = "24HourClock";

    public static readonly BindableProperty SelectedTimeProperty =
        BindableProperty.Create(nameof(SelectedTime), typeof(TimeSpan?), typeof(TimePicker), null,
            BindingMode.TwoWay, propertyChanged: OnSelectedTimeChanged);

    public static readonly BindableProperty ClockIdentifierProperty =
        BindableProperty.Create(nameof(ClockIdentifier), typeof(string), typeof(TimePicker), Clock24Hour,
            propertyChanged: (b, _, _) => ((TimePicker)b).UpdateDisplay());

    public static readonly BindableProperty IsDropDownOpenProperty =
        BindableProperty.Create(nameof(IsDropDownOpen), typeof(bool), typeof(TimePicker), false,
            BindingMode.TwoWay, propertyChanged: OnDropDownOpenChanged);

    public static readonly BindableProperty PlaceholderTextProperty =
        BindableProperty.Create(nameof(PlaceholderText), typeof(string), typeof(TimePicker), string.Empty,
            propertyChanged: (b, _, n) => ((TimePicker)b)._entry.Placeholder = n as string ?? "");

    public static readonly BindableProperty DisplayTextProperty =
        BindableProperty.Create(nameof(DisplayText), typeof(string), typeof(TimePicker), string.Empty);

    public static readonly BindableProperty CornerRadiusProperty =
        BindableProperty.Create(nameof(CornerRadius), typeof(CornerRadius), typeof(TimePicker),
            new CornerRadius(6), propertyChanged: (b, _, n) =>
                ((TimePicker)b).StrokeShape = new RoundRectangle { CornerRadius = (CornerRadius)n });

    public static readonly BindableProperty FormatProperty =
        BindableProperty.Create(nameof(Format), typeof(string), typeof(TimePicker), null,
            propertyChanged: (b, _, _) => ((TimePicker)b).UpdateDisplay());

    public static readonly BindableProperty IsValidationEnabledProperty =
        BindableProperty.Create(nameof(IsValidationEnabled), typeof(bool), typeof(TimePicker), false);

    public static readonly BindableProperty ValidationFormatProperty =
        BindableProperty.Create(nameof(ValidationFormat), typeof(string), typeof(TimePicker), null);

    public static readonly BindableProperty ValidationKindProperty =
        BindableProperty.Create(nameof(ValidationKind), typeof(InputValidationKind), typeof(TimePicker),
            InputValidationKind.Time);

    public static readonly BindableProperty ValidationPatternProperty =
        BindableProperty.Create(nameof(ValidationPattern), typeof(string), typeof(TimePicker), null);

    public static readonly BindableProperty ValidationMessageTemplateProperty =
        BindableProperty.Create(nameof(ValidationMessageTemplate), typeof(string), typeof(TimePicker),
            InputValidation.DefaultMessageTemplate);

    public static readonly BindableProperty AllowEmptyProperty =
        BindableProperty.Create(nameof(AllowEmpty), typeof(bool), typeof(TimePicker), true);

    public static readonly BindableProperty HasValidationErrorProperty =
        BindableProperty.Create(nameof(HasValidationError), typeof(bool), typeof(TimePicker), false,
            propertyChanged: (b, _, _) => ((TimePicker)b).ApplyTheme());

    public static readonly BindableProperty ValidationErrorMessageProperty =
        BindableProperty.Create(nameof(ValidationErrorMessage), typeof(string), typeof(TimePicker), null);

    private readonly Entry _entry;
    private readonly SymbolIcon _clockIcon = new(Symbol.Clock) { IconSize = 16 };
    private readonly Border _iconButton;
    private readonly Microsoft.Maui.Controls.TimePicker _picker = new()
    {
        Opacity = 0.01,
        HorizontalOptions = LayoutOptions.Fill,
        VerticalOptions = LayoutOptions.Fill
    };
    private bool _syncing;
    private bool _committing;
    private bool _hovered;

    public TimePicker()
    {
        HeightRequest = 32;
        MinimumHeightRequest = 32;
        Padding = new Thickness(10, 0, 4, 0);
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6) };

        _entry = FlyInput.Configure(new Entry { ReturnType = ReturnType.Done });
        _entry.StyleClass = ["FlyBare"];
        FlyInputChrome.StripNativeChrome(_entry);
        _entry.TextChanged += (_, _) =>
        {
            if (_syncing) return;
            if (HasValidationError)
                ClearValidationError();
        };
        _entry.Completed += (_, _) => CommitText();
        _entry.Unfocused += (_, _) =>
        {
            if (_committing) return;
            Dispatcher.Dispatch(() =>
            {
                if (!_committing)
                    CommitText();
            });
        };

        _iconButton = new Border
        {
            WidthRequest = 28,
            HeightRequest = 28,
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            VerticalOptions = LayoutOptions.Center,
            Content = _clockIcon
        };
        _clockIcon.HorizontalOptions = LayoutOptions.Center;
        _clockIcon.VerticalOptions = LayoutOptions.Center;

        var iconCell = new Grid { WidthRequest = 28, HeightRequest = 28 };
        iconCell.Add(_iconButton);
        iconCell.Add(_picker);

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        row.Add(_entry, 0);
        row.Add(iconCell, 1);
        Content = row;

        _picker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(Microsoft.Maui.Controls.TimePicker.Time) || _syncing)
                return;
            ClearValidationError();
            SelectedTime = ReadPickerTime();
            UpdateDisplay();
        };
        _picker.Focused += (_, _) => SetValue(IsDropDownOpenProperty, true);
        _picker.Unfocused += (_, _) => SetValue(IsDropDownOpenProperty, false);

        var iconTap = new TapGestureRecognizer();
        iconTap.Tapped += (_, _) => OpenPicker();
        _iconButton.GestureRecognizers.Add(iconTap);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => ApplyChrome(hovered: true);
        pointer.PointerExited += (_, _) => ApplyChrome(hovered: false);
        GestureRecognizers.Add(pointer);

        ThemeService.Changed += (_, _) => ApplyTheme();
        ApplyTheme();
        UpdateDisplay();
    }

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

    private bool Is12Hour =>
        string.Equals(ClockIdentifier, Clock12Hour, StringComparison.OrdinalIgnoreCase);

    private InputValidationRequest BuildRequest(string? text) => new(
        text, ValidationKind, ValidationFormat ?? Format, ValidationPattern,
        ValidationMessageTemplate, AllowEmpty);

    public bool Validate()
    {
        if (!IsValidationEnabled)
        {
            ClearValidationError();
            return true;
        }

        var text = _entry.Text;
        var result = InputValidation.Evaluate(BuildRequest(text));
        ApplyValidationResult(result);
        if (result.IsValid && ValidationKind is InputValidationKind.Time or InputValidationKind.None)
            TryApplyParsedTime(text, ValidationFormat ?? Format);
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

    private void CommitText()
    {
        if (_committing) return;
        _committing = true;
        try
        {
            var text = _entry.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(text))
            {
                if (IsValidationEnabled && !AllowEmpty)
                {
                    ApplyValidationResult(InputValidationResult.Fail(
                        InputValidation.FormatMessage(ValidationMessageTemplate, text, ValidationFormat ?? Format)));
                    return;
                }

                ClearValidationError();
                SelectedTime = null;
                UpdateDisplay();
                return;
            }

            var format = ValidationFormat ?? Format;
            if (InputValidation.TryParseTime(text, format, out var time))
            {
                ClearValidationError();
                SelectedTime = time;
                UpdateDisplay();
                return;
            }

            if (IsValidationEnabled)
            {
                ApplyValidationResult(InputValidation.Evaluate(BuildRequest(text)));
            }
        }
        finally
        {
            _committing = false;
        }
    }

    private void TryApplyParsedTime(string? text, string? format)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            SelectedTime = null;
            return;
        }

        if (InputValidation.TryParseTime(text, format, out var time))
            SelectedTime = time;
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    private void OpenPicker()
    {
        IsDropDownOpen = true;
        _picker.Focus();
    }

    private static void OnSelectedTimeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var picker = (TimePicker)bindable;
        picker.SyncPickerTime(newValue as TimeSpan?);
        picker.UpdateDisplay();
    }

    private static void OnDropDownOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var picker = (TimePicker)bindable;
        if ((bool)newValue)
            picker._picker.Focus();
        else
            picker._picker.Unfocus();
        picker.ApplyTheme();
    }

    private void SyncPickerTime(TimeSpan? time)
    {
        _syncing = true;
        try
        {
            if (time is { } t)
                _picker.SetValue(Microsoft.Maui.Controls.TimePicker.TimeProperty, t);
        }
        finally
        {
            _syncing = false;
        }
    }

    private TimeSpan? ReadPickerTime()
    {
        var value = _picker.GetValue(Microsoft.Maui.Controls.TimePicker.TimeProperty);
        return value as TimeSpan? ?? (value is TimeSpan ts ? ts : null);
    }

    private void UpdateDisplay()
    {
        var format = Format;
        _syncing = true;
        try
        {
            if (SelectedTime is { } time)
            {
                DisplayText = DateTime.Today.Add(time).ToString(format, CultureInfo.CurrentCulture);
                _entry.Text = DisplayText;
            }
            else
            {
                DisplayText = string.Empty;
                _entry.Text = string.Empty;
            }

            _entry.Placeholder = string.IsNullOrEmpty(PlaceholderText) ? " " : PlaceholderText;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void ApplyChrome(bool? hovered = null)
    {
        if (hovered is { } h) _hovered = h;
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        BackgroundColor = ThemeColors.Get("ControlFill", Colors.White);
        if (HasValidationError)
            Stroke = ThemeColors.Get("Danger", Colors.Red);
        else if (_hovered || IsDropDownOpen)
            Stroke = ThemeColors.Get("Accent", Colors.DodgerBlue);
        else
            Stroke = ThemeColors.Get("ControlStroke", Colors.LightGray);
        _clockIcon.Foreground = ThemeColors.Get("TextSecondary", Colors.Gray);
        _entry.TextColor = ThemeColors.Get("TextPrimary", Colors.Black);
        _entry.PlaceholderColor = ThemeColors.Get("TextSecondary", Colors.Gray);
    }
}
