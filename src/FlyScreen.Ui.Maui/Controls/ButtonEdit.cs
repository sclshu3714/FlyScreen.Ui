using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Maui;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Storage;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>内嵌按钮（仿 DevExpress ButtonInfo）。</summary>
public sealed class ButtonEditItem : BindableObject
{
    public static readonly BindableProperty ContentProperty =
        BindableProperty.Create(nameof(Content), typeof(object), typeof(ButtonEditItem));

    public static readonly BindableProperty GlyphKindProperty =
        BindableProperty.Create(nameof(GlyphKind), typeof(ButtonEditGlyphKind), typeof(ButtonEditItem),
            ButtonEditGlyphKind.None);

    public static readonly BindableProperty IsLeftProperty =
        BindableProperty.Create(nameof(IsLeft), typeof(bool), typeof(ButtonEditItem), false);

    public static readonly BindableProperty ModeProperty =
        BindableProperty.Create(nameof(Mode), typeof(ButtonEditMode), typeof(ButtonEditItem), ButtonEditMode.None);

    public static readonly BindableProperty FileFilterProperty =
        BindableProperty.Create(nameof(FileFilter), typeof(string), typeof(ButtonEditItem), "所有文件|*.*");

    public static readonly BindableProperty TipProperty =
        BindableProperty.Create(nameof(Tip), typeof(string), typeof(ButtonEditItem), "");

    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(ButtonEditItem));

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(ButtonEditItem));

    public static readonly BindableProperty IsEnabledProperty =
        BindableProperty.Create(nameof(IsEnabled), typeof(bool), typeof(ButtonEditItem), true);

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public ButtonEditGlyphKind GlyphKind
    {
        get => (ButtonEditGlyphKind)GetValue(GlyphKindProperty);
        set => SetValue(GlyphKindProperty, value);
    }

    public bool IsLeft
    {
        get => (bool)GetValue(IsLeftProperty);
        set => SetValue(IsLeftProperty, value);
    }

    public ButtonEditMode Mode
    {
        get => (ButtonEditMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public string FileFilter
    {
        get => (string)GetValue(FileFilterProperty);
        set => SetValue(FileFilterProperty, value ?? "所有文件|*.*");
    }

    public string Tip
    {
        get => (string)GetValue(TipProperty);
        set => SetValue(TipProperty, value ?? "");
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public event EventHandler? Click;

    internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// 仿 DevExpress ButtonEdit：唯一外壳描边，按钮嵌入壳内（非 Entry+Button 并排堆叠）。
/// </summary>
public sealed partial class ButtonEdit : ContentView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(ButtonEdit), string.Empty,
        BindingMode.TwoWay, propertyChanged: OnTextChanged);

    public static readonly BindableProperty NullTextProperty = BindableProperty.Create(
        nameof(NullText), typeof(string), typeof(ButtonEdit), string.Empty,
        propertyChanged: OnNullTextChanged);

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder), typeof(string), typeof(ButtonEdit), string.Empty,
        propertyChanged: OnPlaceholderChanged);

    public static readonly BindableProperty ShowNullTextProperty = BindableProperty.Create(
        nameof(ShowNullText), typeof(bool), typeof(ButtonEdit), true,
        propertyChanged: (_, _, _) => { /* placeholder sync */ });

    public static readonly BindableProperty IsPasswordProperty = BindableProperty.Create(
        nameof(IsPassword), typeof(bool), typeof(ButtonEdit), false,
        propertyChanged: OnIsPasswordChanged);

    public static readonly BindableProperty IsTextEditableProperty = BindableProperty.Create(
        nameof(IsTextEditable), typeof(bool), typeof(ButtonEdit), true,
        propertyChanged: OnEditableChanged);

    public static readonly BindableProperty IsReadOnlyProperty = BindableProperty.Create(
        nameof(IsReadOnly), typeof(bool), typeof(ButtonEdit), false,
        propertyChanged: OnEditableChanged);

    public static readonly BindableProperty AllowDefaultButtonProperty = BindableProperty.Create(
        nameof(AllowDefaultButton), typeof(bool), typeof(ButtonEdit), false,
        propertyChanged: OnChromeChanged);

    public static readonly BindableProperty NullValueButtonPlacementProperty = BindableProperty.Create(
        nameof(NullValueButtonPlacement), typeof(ButtonEditNullValuePlacement), typeof(ButtonEdit),
        ButtonEditNullValuePlacement.None, propertyChanged: OnChromeChanged);

    public static readonly BindableProperty ButtonsProperty = BindableProperty.Create(
        nameof(Buttons), typeof(ObservableCollection<ButtonEditItem>), typeof(ButtonEdit),
        defaultValueCreator: _ => new ObservableCollection<ButtonEditItem>(),
        propertyChanged: OnButtonsChanged);

    private readonly Border _shell;
    private readonly Entry _entry;
    private readonly HorizontalStackLayout _leftHost;
    private readonly HorizontalStackLayout _rightHost;
    private bool _syncing;
    private bool _focused;
    private bool _aliasingNullText;
    private ObservableCollection<ButtonEditItem>? _hookedButtons;

    public ButtonEdit()
    {
        // 无铬内嵌输入：透明、无全局 Entry 样式底色，并剥平台边框
        _entry = new Entry
        {
            BackgroundColor = Colors.Transparent,
            VerticalOptions = LayoutOptions.Fill,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalTextAlignment = TextAlignment.Center,
            FontSize = 14,
            Margin = new Thickness(0),
            HeightRequest = -1,
            MinimumHeightRequest = 0
        };
        // 避开全局 Entry Style 的 ControlBg 填色
        _entry.SetValue(VisualElement.StyleProperty, null);
        _entry.StyleClass = ["FlyBare"];
        FlyInputChrome.StripNativeChrome(_entry);

        _entry.TextChanged += (_, e) =>
        {
            if (_syncing) return;
            _syncing = true;
            Text = e.NewTextValue ?? "";
            _syncing = false;
            TextChanged?.Invoke(this, EventArgs.Empty);
            RebuildButtons();
        };
        _entry.Focused += (_, _) =>
        {
            _focused = true;
            ApplyFocusChrome(true);
        };
        _entry.Unfocused += (_, _) =>
        {
            _focused = false;
            ApplyFocusChrome(false);
        };

        _leftHost = new HorizontalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center
        };
        _rightHost = new HorizontalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center
        };

        var row = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            ],
            Padding = new Thickness(4, 0),
            ColumnSpacing = 0
        };
        row.Add(_leftHost, 0);
        row.Add(_entry, 1);
        row.Add(_rightHost, 2);

        _shell = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            HeightRequest = 36,
            MinimumHeightRequest = 36,
            Padding = new Thickness(0),
            Content = row
        };

        Content = _shell;
        HeightRequest = 36;
        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Center;

        HookButtons(Buttons);
        RebuildButtons();
        ApplyEditableState();
        FlyVisuals.TrackTheme(this, ApplyTheme);
        InitializeValidation();
    }

    public event EventHandler? TextChanged;
    public event EventHandler<ButtonEditItem>? CustomButtonClick;
    public event EventHandler<ButtonEditItem>? ButtonClick;
    public event EventHandler? DefaultButtonClick;

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? "");
    }

    public string NullText
    {
        get => (string)GetValue(NullTextProperty);
        set => SetValue(NullTextProperty, value ?? "");
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value ?? "");
    }

    public bool ShowNullText
    {
        get => (bool)GetValue(ShowNullTextProperty);
        set => SetValue(ShowNullTextProperty, value);
    }

    public bool IsPassword
    {
        get => (bool)GetValue(IsPasswordProperty);
        set => SetValue(IsPasswordProperty, value);
    }

    public bool IsTextEditable
    {
        get => (bool)GetValue(IsTextEditableProperty);
        set => SetValue(IsTextEditableProperty, value);
    }

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public bool AllowDefaultButton
    {
        get => (bool)GetValue(AllowDefaultButtonProperty);
        set => SetValue(AllowDefaultButtonProperty, value);
    }

    public ButtonEditNullValuePlacement NullValueButtonPlacement
    {
        get => (ButtonEditNullValuePlacement)GetValue(NullValueButtonPlacementProperty);
        set => SetValue(NullValueButtonPlacementProperty, value);
    }

    public ObservableCollection<ButtonEditItem> Buttons
    {
        get => (ObservableCollection<ButtonEditItem>)GetValue(ButtonsProperty);
        set => SetValue(ButtonsProperty, value);
    }

    public Entry InnerEntry => _entry;

    public void AddButton(ButtonEditItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Buttons.Add(item);
    }

    public bool RemoveButton(ButtonEditItem item) => Buttons.Remove(item);

    public void FocusInput()
    {
        if (!IsTextEditable || IsReadOnly) return;
        _entry.Focus();
    }

    private void ApplyTheme()
    {
        _shell.BackgroundColor = ThemeColors.Get("ControlFill", Colors.White);
        _entry.BackgroundColor = Colors.Transparent;
        _entry.TextColor = ThemeColors.Get("TextPrimary", Colors.Black);
        SyncPlaceholder();
        ApplyFocusChrome(_focused);
        RebuildButtons();
    }

    private void SyncPlaceholder()
    {
        var tip = !string.IsNullOrEmpty(NullText) ? NullText : Placeholder;
        _entry.Placeholder = ShowNullText ? tip ?? "" : "";
        _entry.PlaceholderColor = ThemeColors.Get("TextSecondary", Color.FromArgb("#6B7280"));
    }

    private void ApplyEditableState()
    {
        var editable = IsTextEditable && !IsReadOnly;
        _entry.IsReadOnly = !editable;
        _entry.InputTransparent = !editable;
    }

    private void HookButtons(ObservableCollection<ButtonEditItem>? collection)
    {
        if (_hookedButtons != null)
            _hookedButtons.CollectionChanged -= OnButtonsCollectionChanged;
        _hookedButtons = collection;
        if (_hookedButtons != null)
            _hookedButtons.CollectionChanged += OnButtonsCollectionChanged;
    }

    private void OnButtonsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => RebuildButtons();

    private void RebuildButtons()
    {
        _leftHost.Children.Clear();
        _rightHost.Children.Clear();
        foreach (var item in Buttons)
        {
            var host = CreateActionHost(item);
            if (item.IsLeft) _leftHost.Children.Add(host);
            else _rightHost.Children.Add(host);
        }

        if (NullValueButtonPlacement == ButtonEditNullValuePlacement.EditBox &&
            !string.IsNullOrEmpty(Text))
        {
            _rightHost.Children.Add(CreateActionHost(new ButtonEditItem
            {
                GlyphKind = ButtonEditGlyphKind.Clear,
                Mode = ButtonEditMode.Clear,
                Tip = "清空"
            }));
        }

        if (AllowDefaultButton)
        {
            _rightHost.Children.Add(CreateActionHost(new ButtonEditItem
            {
                GlyphKind = ButtonEditGlyphKind.Ellipsis,
                Tip = "默认按钮"
            }, isDefault: true));
        }
    }

    private View CreateActionHost(ButtonEditItem item, bool isDefault = false)
    {
        var accent = ThemeColors.Get("Accent", Color.FromArgb("#2563EB"));
        View content = GlyphToSymbol(item.GlyphKind) is { } symbol
            ? new SymbolIcon(symbol) { IconSize = 14, Foreground = accent, Margin = new Thickness(4, 0) }
            : new Label
            {
                Text = string.IsNullOrEmpty(item.Content?.ToString())
                    ? (item.Mode == ButtonEditMode.Clear ? "×" : "…")
                    : item.Content!.ToString(),
                FontSize = 12,
                TextColor = accent,
                VerticalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(6, 0)
            };

        var host = new Border
        {
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            HeightRequest = 28,
            MinimumWidthRequest = 28,
            Padding = new Thickness(2, 0),
            Content = content,
            VerticalOptions = LayoutOptions.Center,
            Opacity = item.IsEnabled ? 1 : 0.4,
            InputTransparent = !item.IsEnabled
        };
        if (!string.IsNullOrWhiteSpace(item.Tip))
            ToolTipProperties.SetText(host, item.Tip);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (!item.IsEnabled) return;
            if (isDefault)
                DefaultButtonClick?.Invoke(this, EventArgs.Empty);
            else
                await ExecuteItemAsync(item).ConfigureAwait(true);
        };
        host.GestureRecognizers.Add(tap);
        return host;
    }

    private static Symbol? GlyphToSymbol(ButtonEditGlyphKind kind) => kind switch
    {
        ButtonEditGlyphKind.Ellipsis => Symbol.Ellipsis,
        ButtonEditGlyphKind.DropDown => Symbol.ChevronDown,
        ButtonEditGlyphKind.Search => Symbol.Search,
        ButtonEditGlyphKind.Plus => Symbol.Add,
        ButtonEditGlyphKind.Minus => Symbol.Minus,
        ButtonEditGlyphKind.Clear => Symbol.Close,
        ButtonEditGlyphKind.Edit => Symbol.Edit,
        _ => null
    };

    private async Task ExecuteItemAsync(ButtonEditItem item)
    {
        item.RaiseClick();
        ButtonClick?.Invoke(this, item);
        if (item.Command?.CanExecute(item.CommandParameter) == true)
            item.Command.Execute(item.CommandParameter);

        switch (item.Mode)
        {
            case ButtonEditMode.OpenFile:
            {
                try
                {
                    var result = await FilePicker.Default.PickAsync(new PickOptions
                    {
                        PickerTitle = item.Tip is { Length: > 0 } ? item.Tip : "选择文件",
                        FileTypes = ParseFileTypes(item.FileFilter)
                    }).ConfigureAwait(true);
                    if (result != null)
                        Text = result.FullPath;
                }
                catch { /* cancel */ }

                break;
            }
            case ButtonEditMode.OpenFolder:
                CustomButtonClick?.Invoke(this, item);
                break;
            case ButtonEditMode.Clear:
                Text = "";
                break;
            default:
                CustomButtonClick?.Invoke(this, item);
                break;
        }
    }

    private static FilePickerFileType ParseFileTypes(string? filter)
    {
        var exts = new List<string>();
        var parts = (filter ?? "所有文件|*.*").Split('|', StringSplitOptions.TrimEntries);
        for (var i = 0; i + 1 < parts.Length; i += 2)
        {
            foreach (var p in parts[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var ext = p.Trim().TrimStart('*');
                if (ext is "." or ".*" or "") continue;
                if (!ext.StartsWith(".", StringComparison.Ordinal))
                    ext = "." + ext.TrimStart('.');
                if (!exts.Contains(ext, StringComparer.OrdinalIgnoreCase))
                    exts.Add(ext);
            }
        }

        if (exts.Count == 0) exts.Add(".*");
        return new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            { DevicePlatform.WinUI, exts },
            { DevicePlatform.Android, exts },
            { DevicePlatform.iOS, exts },
            { DevicePlatform.MacCatalyst, exts }
        });
    }

    partial void InitializeValidation();

    private void ApplyFocusChrome(bool focused)
    {
        if (HasValidationError)
            _shell.Stroke = ThemeColors.Get("Danger", Colors.Red);
        else
            _shell.Stroke = focused
                ? ThemeColors.Get("Accent", Color.FromArgb("#2563EB"))
                : ThemeColors.Get("ControlStroke", Color.FromArgb("#D1D5DB"));
    }

    private static void OnTextChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var box = (ButtonEdit)bindable;
        if (box._syncing) return;
        var text = newValue as string ?? "";
        if (box._entry.Text == text) return;
        box._syncing = true;
        box._entry.Text = text;
        box._syncing = false;
        box.RebuildButtons();
    }

    private static void OnNullTextChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var box = (ButtonEdit)bindable;
        if (!box._aliasingNullText)
        {
            box._aliasingNullText = true;
            box.Placeholder = newValue as string ?? "";
            box._aliasingNullText = false;
        }

        box.SyncPlaceholder();
    }

    private static void OnPlaceholderChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var box = (ButtonEdit)bindable;
        if (!box._aliasingNullText)
        {
            box._aliasingNullText = true;
            box.NullText = newValue as string ?? "";
            box._aliasingNullText = false;
        }

        box.SyncPlaceholder();
    }

    private static void OnIsPasswordChanged(BindableObject bindable, object oldValue, object newValue)
        => ((ButtonEdit)bindable)._entry.IsPassword = newValue is true;

    private static void OnEditableChanged(BindableObject bindable, object oldValue, object newValue)
        => ((ButtonEdit)bindable).ApplyEditableState();

    private static void OnChromeChanged(BindableObject bindable, object oldValue, object newValue)
        => ((ButtonEdit)bindable).RebuildButtons();

    private static void OnButtonsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var box = (ButtonEdit)bindable;
        box.HookButtons(newValue as ObservableCollection<ButtonEditItem>);
        box.RebuildButtons();
    }
}
