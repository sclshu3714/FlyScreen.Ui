using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Validation;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>日历日期：一体壳 + 可编辑文本 + 日历钮 + 完整输入校验（与 WPF/Maui 对齐）。</summary>
public class CalendarDatePicker : Border, IValidatableInput
{
    public static readonly StyledProperty<DateTime?> SelectedDateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTime?>(nameof(SelectedDate), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> PlaceholderTextProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string>(nameof(PlaceholderText), string.Empty);

    public static readonly StyledProperty<bool> IsCalendarOpenProperty =
        AvaloniaProperty.Register<CalendarDatePicker, bool>(nameof(IsCalendarOpen), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string>(nameof(Format),
            CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern);

    public static readonly StyledProperty<bool> IsValidationEnabledProperty =
        AvaloniaProperty.Register<CalendarDatePicker, bool>(nameof(IsValidationEnabled));

    public static readonly StyledProperty<InputValidationKind> ValidationKindProperty =
        AvaloniaProperty.Register<CalendarDatePicker, InputValidationKind>(nameof(ValidationKind), InputValidationKind.Date);

    public static readonly StyledProperty<string?> ValidationFormatProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string?>(nameof(ValidationFormat));

    public static readonly StyledProperty<string?> ValidationPatternProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string?>(nameof(ValidationPattern));

    public static readonly StyledProperty<string?> ValidationMessageTemplateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string?>(nameof(ValidationMessageTemplate),
            InputValidation.DefaultMessageTemplate);

    public static readonly StyledProperty<bool> AllowEmptyProperty =
        AvaloniaProperty.Register<CalendarDatePicker, bool>(nameof(AllowEmpty), true);

    public static readonly DirectProperty<CalendarDatePicker, bool> HasValidationErrorProperty =
        AvaloniaProperty.RegisterDirect<CalendarDatePicker, bool>(nameof(HasValidationError), o => o.HasValidationError);

    public static readonly DirectProperty<CalendarDatePicker, string?> ValidationErrorMessageProperty =
        AvaloniaProperty.RegisterDirect<CalendarDatePicker, string?>(nameof(ValidationErrorMessage), o => o.ValidationErrorMessage);

    private readonly global::Avalonia.Controls.TextBox _box;
    private readonly Popup _popup;
    private readonly global::Avalonia.Controls.Calendar _calendar;
    private bool _syncing;
    private bool _hasError;
    private string? _errorMessage;

    public CalendarDatePicker()
    {
        MinHeight = 32;
        Height = 32;
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(1);
        Padding = new Thickness(10, 0, 4, 0);

        _box = new global::Avalonia.Controls.TextBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            MinHeight = 0
        };
        try { _box.Theme = FlyBareTextBox.CreateTheme(); } catch { /* theme optional */ }
        _box.TextChanged += (_, _) =>
        {
            if (_syncing) return;
            if (HasValidationError) ClearValidationError();
        };
        _box.LostFocus += (_, _) => CommitText();
        _box.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            CommitText();
            e.Handled = true;
        };

        var iconBtn = new Button
        {
            Width = 28,
            Height = 28,
            Padding = new Thickness(4),
            Content = new SymbolIcon { Symbol = Symbol.Calendar, IconSize = 16 }
        };
        iconBtn.Click += (_, _) => IsCalendarOpen = !IsCalendarOpen;

        _calendar = new global::Avalonia.Controls.Calendar { MinWidth = 252 };
        _calendar.SelectedDatesChanged += (_, _) =>
        {
            if (_syncing || _calendar.SelectedDate is not DateTime d) return;
            ClearValidationError();
            SelectedDate = d.Date;
            IsCalendarOpen = false;
            RefreshText();
        };

        var flyout = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 10),
            Margin = new Thickness(0, 4, 0, 0),
            Child = _calendar
        };
        _popup = new Popup
        {
            Placement = PlacementMode.Bottom,
            PlacementTarget = this,
            IsLightDismissEnabled = true,
            Child = flyout
        };
        _popup.Bind(Popup.IsOpenProperty, this.GetObservable(IsCalendarOpenProperty));

        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        row.Children.Add(_box);
        Grid.SetColumn(iconBtn, 1);
        row.Children.Add(iconBtn);
        var root = new Panel();
        root.Children.Add(row);
        root.Children.Add(_popup);
        Child = root;

        FlyTheme.Track(this, ApplyTheme);
        ApplyTheme();
        RefreshText();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedDateProperty)
        {
            SyncCalendar();
            RefreshText();
        }
        else if (change.Property == PlaceholderTextProperty)
            _box.Watermark = PlaceholderText;
        else if (change.Property == FormatProperty)
            RefreshText();
        else if (change.Property == IsCalendarOpenProperty)
            ApplyTheme();
    }

    public event EventHandler? ValidationStateChanged;

    public DateTime? SelectedDate
    {
        get => GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public bool IsCalendarOpen
    {
        get => GetValue(IsCalendarOpenProperty);
        set => SetValue(IsCalendarOpenProperty, value);
    }

    public string Format
    {
        get => GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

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
        get => GetValue(ValidationFormatProperty) ?? Format;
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

    public bool Validate()
    {
        if (!IsValidationEnabled)
        {
            ClearValidationError();
            return true;
        }

        var result = InputValidation.Evaluate(BuildRequest(_box.Text));
        ApplyValidationResult(result);
        if (result.IsValid && ValidationKind is InputValidationKind.Date or InputValidationKind.None)
            TryApplyParsed(_box.Text);
        return result.IsValid;
    }

    public void ClearValidationError()
    {
        if (!HasValidationError && ValidationErrorMessage is null) return;
        HasValidationError = false;
        ValidationErrorMessage = null;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    private InputValidationRequest BuildRequest(string? text) => new(
        text, ValidationKind, ValidationFormat ?? Format, ValidationPattern,
        ValidationMessageTemplate, AllowEmpty);

    private void CommitText()
    {
        var text = _box.Text?.Trim() ?? "";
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

        if (ValidationKind is InputValidationKind.Date or InputValidationKind.None
            && InputValidation.TryParseDate(text, ValidationFormat ?? Format, out var date))
        {
            ClearValidationError();
            SelectedDate = date.Date;
            RefreshText();
            if (IsValidationEnabled && ValidationKind != InputValidationKind.Date)
            {
                var r = InputValidation.Evaluate(BuildRequest(text));
                if (!r.IsValid) ApplyValidationResult(r);
            }
            return;
        }

        if (IsValidationEnabled)
            ApplyValidationResult(InputValidation.Evaluate(BuildRequest(text)));
        else if (InputValidation.TryParseDate(text, ValidationFormat ?? Format, out date))
        {
            SelectedDate = date.Date;
            RefreshText();
        }
    }

    private void TryApplyParsed(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            SelectedDate = null;
            return;
        }

        if (InputValidation.TryParseDate(text, ValidationFormat ?? Format, out var date))
            SelectedDate = date.Date;
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    private void SyncCalendar()
    {
        _syncing = true;
        try
        {
            _calendar.SelectedDate = SelectedDate;
            if (SelectedDate is { } d)
                _calendar.DisplayDate = d;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void RefreshText()
    {
        _syncing = true;
        try
        {
            _box.Text = SelectedDate is { } d
                ? d.ToString(Format, CultureInfo.CurrentCulture)
                : string.Empty;
            _box.Watermark = PlaceholderText;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void ApplyTheme()
    {
        Background = Brush("ControlFillBrush", Brushes.White);
        BorderBrush = HasValidationError
            ? Brush("DangerBrush", Brushes.Red)
            : Brush("ControlStrokeBrush", new SolidColorBrush(Color.Parse("#D1D5DB")));
        if (_popup.Child is Border fly)
        {
            fly.Background = Brush("PopupBackgroundBrush", Brushes.White);
            fly.BorderBrush = Brush("ControlStrokeBrush", Brushes.LightGray);
        }
    }

    private IBrush Brush(string key, IBrush fallback) =>
        TryGetResource(key, ActualThemeVariant, out var value) && value is IBrush brush
            ? brush
            : global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var app) == true
              && app is IBrush appBrush
                ? appBrush
                : fallback;
}

/// <summary>时间：一体壳 + 可编辑文本 + 时钟钮 + 完整输入校验（与 WPF/Maui 对齐）。</summary>
public class TimePicker : Border, IValidatableInput
{
    public const string Clock12Hour = "12HourClock";
    public const string Clock24Hour = "24HourClock";

    public static readonly StyledProperty<TimeSpan?> SelectedTimeProperty =
        AvaloniaProperty.Register<TimePicker, TimeSpan?>(nameof(SelectedTime), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> ClockIdentifierProperty =
        AvaloniaProperty.Register<TimePicker, string>(nameof(ClockIdentifier), Clock24Hour);

    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<TimePicker, bool>(nameof(IsDropDownOpen), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> PlaceholderTextProperty =
        AvaloniaProperty.Register<TimePicker, string>(nameof(PlaceholderText), string.Empty);

    public static readonly DirectProperty<TimePicker, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<TimePicker, string>(nameof(DisplayText), o => o.DisplayText);

    public static readonly StyledProperty<string?> FormatProperty =
        AvaloniaProperty.Register<TimePicker, string?>(nameof(Format));

    public static readonly StyledProperty<bool> IsValidationEnabledProperty =
        AvaloniaProperty.Register<TimePicker, bool>(nameof(IsValidationEnabled));

    public static readonly StyledProperty<InputValidationKind> ValidationKindProperty =
        AvaloniaProperty.Register<TimePicker, InputValidationKind>(nameof(ValidationKind), InputValidationKind.Time);

    public static readonly StyledProperty<string?> ValidationFormatProperty =
        AvaloniaProperty.Register<TimePicker, string?>(nameof(ValidationFormat));

    public static readonly StyledProperty<string?> ValidationPatternProperty =
        AvaloniaProperty.Register<TimePicker, string?>(nameof(ValidationPattern));

    public static readonly StyledProperty<string?> ValidationMessageTemplateProperty =
        AvaloniaProperty.Register<TimePicker, string?>(nameof(ValidationMessageTemplate),
            InputValidation.DefaultMessageTemplate);

    public static readonly StyledProperty<bool> AllowEmptyProperty =
        AvaloniaProperty.Register<TimePicker, bool>(nameof(AllowEmpty), true);

    public static readonly DirectProperty<TimePicker, bool> HasValidationErrorProperty =
        AvaloniaProperty.RegisterDirect<TimePicker, bool>(nameof(HasValidationError), o => o.HasValidationError);

    public static readonly DirectProperty<TimePicker, string?> ValidationErrorMessageProperty =
        AvaloniaProperty.RegisterDirect<TimePicker, string?>(nameof(ValidationErrorMessage), o => o.ValidationErrorMessage);

    private readonly global::Avalonia.Controls.TextBox _box;
    private readonly Popup _popup;
    private readonly global::Avalonia.Controls.ComboBox _hour;
    private readonly global::Avalonia.Controls.ComboBox _minute;
    private readonly global::Avalonia.Controls.ComboBox _period;
    private bool _syncing;
    private bool _hasError;
    private string? _errorMessage;
    private string _displayText = string.Empty;

    public TimePicker()
    {
        MinHeight = 32;
        Height = 32;
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(1);
        Padding = new Thickness(10, 0, 4, 0);

        _box = new global::Avalonia.Controls.TextBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            MinHeight = 0
        };
        try { _box.Theme = FlyBareTextBox.CreateTheme(); } catch { /* optional */ }
        _box.TextChanged += (_, _) =>
        {
            if (_syncing) return;
            if (HasValidationError) ClearValidationError();
        };
        _box.LostFocus += (_, _) => CommitText();
        _box.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            CommitText();
            e.Handled = true;
        };

        var iconBtn = new Button
        {
            Width = 28,
            Height = 28,
            Padding = new Thickness(4),
            Content = new SymbolIcon { Symbol = Symbol.Clock, IconSize = 16 }
        };
        iconBtn.Click += (_, _) => IsDropDownOpen = !IsDropDownOpen;

        _hour = new global::Avalonia.Controls.ComboBox { MinWidth = 64 };
        _minute = new global::Avalonia.Controls.ComboBox { MinWidth = 64 };
        _period = new global::Avalonia.Controls.ComboBox { MinWidth = 64, IsVisible = false };
        _hour.SelectionChanged += OnComboChanged;
        _minute.SelectionChanged += OnComboChanged;
        _period.SelectionChanged += OnComboChanged;

        var popupRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { _hour, new TextBlock { Text = ":", VerticalAlignment = VerticalAlignment.Center }, _minute, _period }
        };
        var flyout = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 4, 0, 0),
            Child = popupRow
        };
        _popup = new Popup
        {
            Placement = PlacementMode.Bottom,
            PlacementTarget = this,
            IsLightDismissEnabled = true,
            Child = flyout
        };
        _popup.Bind(Popup.IsOpenProperty, this.GetObservable(IsDropDownOpenProperty));

        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        row.Children.Add(_box);
        Grid.SetColumn(iconBtn, 1);
        row.Children.Add(iconBtn);
        var root = new Panel();
        root.Children.Add(row);
        root.Children.Add(_popup);
        Child = root;

        FlyTheme.Track(this, ApplyTheme);
        PopulateCombos();
        ApplyTheme();
        RefreshText();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedTimeProperty)
        {
            SyncCombos();
            RefreshText();
        }
        else if (change.Property == ClockIdentifierProperty)
        {
            PopulateCombos();
            SyncCombos();
            RefreshText();
        }
        else if (change.Property == PlaceholderTextProperty)
            _box.Watermark = PlaceholderText;
        else if (change.Property == IsDropDownOpenProperty)
            ApplyTheme();
    }

    public event EventHandler? ValidationStateChanged;

    public TimeSpan? SelectedTime
    {
        get => GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    public string ClockIdentifier
    {
        get => GetValue(ClockIdentifierProperty);
        set => SetValue(ClockIdentifierProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public string DisplayText
    {
        get => _displayText;
        private set => SetAndRaise(DisplayTextProperty, ref _displayText, value);
    }

    public string Format
    {
        get => GetValue(FormatProperty) ?? (Is12Hour ? "h:mm tt" : "HH:mm");
        set => SetValue(FormatProperty, value);
    }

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
        get => GetValue(ValidationFormatProperty) ?? Format;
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

    private bool Is12Hour =>
        string.Equals(ClockIdentifier, Clock12Hour, StringComparison.OrdinalIgnoreCase);

    public bool Validate()
    {
        if (!IsValidationEnabled)
        {
            ClearValidationError();
            return true;
        }

        var result = InputValidation.Evaluate(BuildRequest(_box.Text));
        ApplyValidationResult(result);
        if (result.IsValid && ValidationKind is InputValidationKind.Time or InputValidationKind.None)
            TryApplyParsed(_box.Text);
        return result.IsValid;
    }

    public void ClearValidationError()
    {
        if (!HasValidationError && ValidationErrorMessage is null) return;
        HasValidationError = false;
        ValidationErrorMessage = null;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    private InputValidationRequest BuildRequest(string? text) => new(
        text, ValidationKind, ValidationFormat ?? Format, ValidationPattern,
        ValidationMessageTemplate, AllowEmpty);

    private void CommitText()
    {
        var text = _box.Text?.Trim() ?? "";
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
            RefreshText();
            return;
        }

        if (ValidationKind is InputValidationKind.Time or InputValidationKind.None
            && InputValidation.TryParseTime(text, ValidationFormat ?? Format, out var time))
        {
            ClearValidationError();
            SelectedTime = time;
            RefreshText();
            return;
        }

        if (IsValidationEnabled)
            ApplyValidationResult(InputValidation.Evaluate(BuildRequest(text)));
        else if (InputValidation.TryParseTime(text, ValidationFormat ?? Format, out time))
        {
            SelectedTime = time;
            RefreshText();
        }
    }

    private void TryApplyParsed(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            SelectedTime = null;
            return;
        }

        if (InputValidation.TryParseTime(text, ValidationFormat ?? Format, out var time))
            SelectedTime = time;
    }

    private void ApplyValidationResult(InputValidationResult result)
    {
        HasValidationError = !result.IsValid;
        ValidationErrorMessage = result.ErrorMessage;
        ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        ApplyTheme();
    }

    private void PopulateCombos()
    {
        _hour.Items.Clear();
        if (Is12Hour)
        {
            for (var h = 1; h <= 12; h++)
                _hour.Items.Add(h.ToString("00", CultureInfo.InvariantCulture));
            _period.IsVisible = true;
            _period.Items.Clear();
            _period.Items.Add("AM");
            _period.Items.Add("PM");
        }
        else
        {
            for (var h = 0; h < 24; h++)
                _hour.Items.Add(h.ToString("00", CultureInfo.InvariantCulture));
            _period.IsVisible = false;
        }

        _minute.Items.Clear();
        for (var m = 0; m < 60; m++)
            _minute.Items.Add(m.ToString("00", CultureInfo.InvariantCulture));
    }

    private void SyncCombos()
    {
        _syncing = true;
        var time = SelectedTime ?? TimeSpan.Zero;
        if (Is12Hour)
        {
            var hour24 = time.Hours;
            var period = hour24 >= 12 ? "PM" : "AM";
            var hour12 = hour24 % 12;
            if (hour12 == 0) hour12 = 12;
            _hour.SelectedItem = hour12.ToString("00", CultureInfo.InvariantCulture);
            _period.SelectedItem = period;
        }
        else
        {
            _hour.SelectedItem = time.Hours.ToString("00", CultureInfo.InvariantCulture);
        }

        _minute.SelectedItem = time.Minutes.ToString("00", CultureInfo.InvariantCulture);
        _syncing = false;
    }

    private void OnComboChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncing || _hour.SelectedItem is null || _minute.SelectedItem is null) return;
        if (!int.TryParse(_hour.SelectedItem.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var hour))
            return;
        if (!int.TryParse(_minute.SelectedItem.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var minute))
            return;
        var hour24 = hour;
        if (Is12Hour)
        {
            hour24 = hour % 12;
            if (string.Equals(_period.SelectedItem?.ToString(), "PM", StringComparison.OrdinalIgnoreCase))
                hour24 += 12;
        }

        ClearValidationError();
        SelectedTime = new TimeSpan(hour24, minute, 0);
        RefreshText();
    }

    private void RefreshText()
    {
        _syncing = true;
        try
        {
            DisplayText = SelectedTime is { } t
                ? DateTime.Today.Add(t).ToString(Format, CultureInfo.CurrentCulture)
                : string.Empty;
            _box.Text = DisplayText;
            _box.Watermark = PlaceholderText;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void ApplyTheme()
    {
        Background = Brush("ControlFillBrush", Brushes.White);
        BorderBrush = HasValidationError
            ? Brush("DangerBrush", Brushes.Red)
            : Brush("ControlStrokeBrush", new SolidColorBrush(Color.Parse("#D1D5DB")));
        if (_popup.Child is Border fly)
        {
            fly.Background = Brush("PopupBackgroundBrush", Brushes.White);
            fly.BorderBrush = Brush("ControlStrokeBrush", Brushes.LightGray);
        }
    }

    private IBrush Brush(string key, IBrush fallback) =>
        TryGetResource(key, ActualThemeVariant, out var value) && value is IBrush brush
            ? brush
            : global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var app) == true
              && app is IBrush appBrush
                ? appBrush
                : fallback;
}
