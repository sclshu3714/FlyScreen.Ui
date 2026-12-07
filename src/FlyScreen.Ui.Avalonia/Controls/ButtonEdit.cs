using System.Collections.Specialized;
using System.Windows.Input;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.Platform.Storage;
using FlyScreen.Ui.Controls;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>内嵌按钮描述（仿 DevExpress ButtonInfo）。</summary>
public sealed class ButtonEditItem : AvaloniaObject
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<ButtonEditItem, object?>(nameof(Content));

    public static readonly StyledProperty<ButtonEditGlyphKind> GlyphKindProperty =
        AvaloniaProperty.Register<ButtonEditItem, ButtonEditGlyphKind>(nameof(GlyphKind));

    public static readonly StyledProperty<bool> IsLeftProperty =
        AvaloniaProperty.Register<ButtonEditItem, bool>(nameof(IsLeft));

    public static readonly StyledProperty<ButtonEditMode> ModeProperty =
        AvaloniaProperty.Register<ButtonEditItem, ButtonEditMode>(nameof(Mode), ButtonEditMode.None);

    public static readonly StyledProperty<string> FileFilterProperty =
        AvaloniaProperty.Register<ButtonEditItem, string>(nameof(FileFilter), "所有文件|*.*");

    public static readonly StyledProperty<string> TipProperty =
        AvaloniaProperty.Register<ButtonEditItem, string>(nameof(Tip), "");

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<ButtonEditItem, ICommand?>(nameof(Command));

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<ButtonEditItem, object?>(nameof(CommandParameter));

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<ButtonEditItem, bool>(nameof(IsEnabled), true);

    public event EventHandler? Click;

    internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);

    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public ButtonEditGlyphKind GlyphKind
    {
        get => GetValue(GlyphKindProperty);
        set => SetValue(GlyphKindProperty, value);
    }

    public bool IsLeft
    {
        get => GetValue(IsLeftProperty);
        set => SetValue(IsLeftProperty, value);
    }

    public ButtonEditMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public string FileFilter
    {
        get => GetValue(FileFilterProperty);
        set => SetValue(FileFilterProperty, value ?? "所有文件|*.*");
    }

    public string Tip
    {
        get => GetValue(TipProperty);
        set => SetValue(TipProperty, value ?? "");
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }
}

/// <summary>
/// 仿 DevExpress ButtonEdit：一体壳、左右钮、默认钮、IsTextEditable、NullText；不引入 DX。
/// </summary>
public sealed partial class ButtonEdit : Border
{
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<ButtonEdit, string>(nameof(Text), "", defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> NullTextProperty =
        AvaloniaProperty.Register<ButtonEdit, string>(nameof(NullText), "");

    public static readonly StyledProperty<string> PlaceholderProperty =
        AvaloniaProperty.Register<ButtonEdit, string>(nameof(Placeholder), "");

    public static readonly StyledProperty<bool> IsPasswordProperty =
        AvaloniaProperty.Register<ButtonEdit, bool>(nameof(IsPassword));

    public static readonly StyledProperty<bool> IsTextEditableProperty =
        AvaloniaProperty.Register<ButtonEdit, bool>(nameof(IsTextEditable), true);

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<ButtonEdit, bool>(nameof(IsReadOnly));

    public static readonly StyledProperty<bool> AllowDefaultButtonProperty =
        AvaloniaProperty.Register<ButtonEdit, bool>(nameof(AllowDefaultButton));

    public static readonly StyledProperty<ButtonEditNullValuePlacement> NullValueButtonPlacementProperty =
        AvaloniaProperty.Register<ButtonEdit, ButtonEditNullValuePlacement>(
            nameof(NullValueButtonPlacement), ButtonEditNullValuePlacement.None);

    public static readonly DirectProperty<ButtonEdit, AvaloniaList<ButtonEditItem>> ButtonsProperty =
        AvaloniaProperty.RegisterDirect<ButtonEdit, AvaloniaList<ButtonEditItem>>(
            nameof(Buttons), o => o.Buttons, (o, v) => o.Buttons = v);

    private readonly global::Avalonia.Controls.TextBox _box;
    private readonly TextBlock _nullText;
    private readonly StackPanel _leftHost;
    private readonly StackPanel _rightHost;
    private AvaloniaList<ButtonEditItem> _buttons = new();
    private bool _syncing;
    private bool _aliasingNullText;

    public ButtonEdit()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(1);
        MinHeight = 36;
        Height = 36;
        MinWidth = 0;
        Padding = new Thickness(4, 0, 4, 0);

        _box = FlyBareTextBox.Configure(new global::Avalonia.Controls.TextBox
        {
            Padding = new Thickness(6, 0)
        });
        _box.TextChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            Text = _box.Text ?? "";
            _syncing = false;
            UpdateNullTextVisibility();
            RebuildButtons();
            TextChanged?.Invoke(this, EventArgs.Empty);
        };
        _box.GotFocus += (_, _) => ApplyFocusChrome(true);
        _box.LostFocus += (_, _) => ApplyFocusChrome(false);

        _nullText = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0),
            IsHitTestVisible = false,
            IsVisible = false
        };

        var inputHost = new Grid { Children = { _nullText, _box } };

        _leftHost = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2,
            Margin = new Thickness(0, 0, 2, 0)
        };
        _rightHost = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2,
            Margin = new Thickness(2, 0, 0, 0)
        };

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(_leftHost);
        Grid.SetColumn(inputHost, 1);
        grid.Children.Add(inputHost);
        Grid.SetColumn(_rightHost, 2);
        grid.Children.Add(_rightHost);
        Child = grid;

        _buttons.CollectionChanged += OnButtonsCollectionChanged;

        PointerEntered += (_, _) =>
        {
            if (!_box.IsFocused)
                BorderBrush = Brush("AccentBrush", new SolidColorBrush(Color.Parse("#2563EB")));
        };
        PointerExited += (_, _) =>
        {
            if (!_box.IsFocused)
                BorderBrush = Brush("ControlStrokeBrush", new SolidColorBrush(Color.Parse("#D1D5DB")));
        };

        FlyTheme.Track(this, ApplyTheme);
        InitializeValidation();
        ApplyEditableState();
    }

    partial void InitializeValidation();

    public event EventHandler? TextChanged;
    public event EventHandler<ButtonEditItem>? CustomButtonClick;
    public event EventHandler<ButtonEditItem>? ButtonClick;
    public event EventHandler? DefaultButtonClick;

    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? "");
    }

    public string NullText
    {
        get => GetValue(NullTextProperty);
        set => SetValue(NullTextProperty, value ?? "");
    }

    public string Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value ?? "");
    }

    public bool IsPassword
    {
        get => GetValue(IsPasswordProperty);
        set => SetValue(IsPasswordProperty, value);
    }

    public bool IsTextEditable
    {
        get => GetValue(IsTextEditableProperty);
        set => SetValue(IsTextEditableProperty, value);
    }

    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public bool AllowDefaultButton
    {
        get => GetValue(AllowDefaultButtonProperty);
        set => SetValue(AllowDefaultButtonProperty, value);
    }

    public ButtonEditNullValuePlacement NullValueButtonPlacement
    {
        get => GetValue(NullValueButtonPlacementProperty);
        set => SetValue(NullValueButtonPlacementProperty, value);
    }

    [Content]
    public AvaloniaList<ButtonEditItem> Buttons
    {
        get => _buttons;
        set
        {
            if (ReferenceEquals(_buttons, value)) return;
            _buttons.CollectionChanged -= OnButtonsCollectionChanged;
            _buttons = value ?? new AvaloniaList<ButtonEditItem>();
            _buttons.CollectionChanged += OnButtonsCollectionChanged;
            RaisePropertyChanged(ButtonsProperty, _buttons, _buttons);
            RebuildButtons();
        }
    }

    public global::Avalonia.Controls.TextBox InnerBox => _box;

    public void AddButton(ButtonEditItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Buttons.Add(item);
    }

    public bool RemoveButton(ButtonEditItem item) => Buttons.Remove(item);

    public void FocusInput()
    {
        if (!IsTextEditable || IsReadOnly) return;
        _box.Focus();
        if (!IsPassword)
            _box.CaretIndex = _box.Text?.Length ?? 0;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty && !_syncing)
        {
            var value = change.GetNewValue<string>() ?? "";
            if (_box.Text != value)
            {
                _syncing = true;
                _box.Text = value;
                _syncing = false;
            }

            UpdateNullTextVisibility();
        }
        else if (change.Property == NullTextProperty)
        {
            if (!_aliasingNullText)
            {
                _aliasingNullText = true;
                Placeholder = change.GetNewValue<string>() ?? "";
                _aliasingNullText = false;
            }

            UpdateNullTextVisibility();
        }
        else if (change.Property == PlaceholderProperty)
        {
            if (!_aliasingNullText)
            {
                _aliasingNullText = true;
                NullText = change.GetNewValue<string>() ?? "";
                _aliasingNullText = false;
            }

            UpdateNullTextVisibility();
        }
        else if (change.Property == IsPasswordProperty)
        {
            _box.PasswordChar = IsPassword ? '•' : default;
            UpdateNullTextVisibility();
        }
        else if (change.Property == IsTextEditableProperty || change.Property == IsReadOnlyProperty)
        {
            ApplyEditableState();
        }
        else if (change.Property == AllowDefaultButtonProperty ||
                 change.Property == NullValueButtonPlacementProperty)
        {
            RebuildButtons();
        }
    }

    private void ApplyTheme()
    {
        Background = Brush("ControlFillBrush", Brushes.White);
        if (HasValidationError)
            BorderBrush = Brush("DangerBrush", Brushes.Red);
        else if (!_box.IsFocused)
            BorderBrush = Brush("ControlStrokeBrush", new SolidColorBrush(Color.Parse("#D1D5DB")));
        _box.Foreground = Brush("TextPrimaryBrush", Brushes.Black);
        _box.CaretBrush = Brush("TextPrimaryBrush", Brushes.Black);
        _nullText.Foreground = Brush("TextDisabledBrush", new SolidColorBrush(Color.Parse("#9CA3AF")));
        UpdateNullTextVisibility();
        RebuildButtons();
    }

    private void ApplyEditableState()
    {
        var editable = IsTextEditable && !IsReadOnly;
        _box.IsReadOnly = !editable;
        _box.IsHitTestVisible = editable;
        _box.Focusable = editable;
    }

    private void UpdateNullTextVisibility()
    {
        var tip = !string.IsNullOrEmpty(NullText) ? NullText : Placeholder;
        _nullText.Text = tip ?? "";
        _nullText.IsVisible = string.IsNullOrEmpty(Text) && !string.IsNullOrEmpty(_nullText.Text);
    }

    private void OnButtonsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => RebuildButtons();

    private void RebuildButtons()
    {
        _leftHost.Children.Clear();
        _rightHost.Children.Clear();
        foreach (var item in _buttons)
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
            _rightHost.Children.Add(CreateActionHost(new ButtonEditItem
            {
                GlyphKind = ButtonEditGlyphKind.Ellipsis,
                Tip = "默认按钮"
            }, isDefault: true));
    }

    private Border CreateActionHost(ButtonEditItem item, bool isDefault = false)
    {
        var fg = Brush("AccentBrush", new SolidColorBrush(Color.Parse("#2563EB")));
        var child = BuildButtonContent(item, fg);
        var host = new Border
        {
            Child = child,
            Height = 28,
            MinWidth = 28,
            Padding = new Thickness(4, 0),
            Margin = new Thickness(1, 0),
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Focusable = false,
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand),
            Opacity = item.IsEnabled ? 1 : 0.4,
            IsHitTestVisible = item.IsEnabled
        };
        if (!string.IsNullOrWhiteSpace(item.Tip))
            ToolTip.SetTip(host, item.Tip);

        var hover = new SolidColorBrush(Color.FromArgb(0x18, 0, 0, 0));
        host.PointerEntered += (_, _) =>
        {
            if (item.IsEnabled) host.Background = hover;
        };
        host.PointerExited += (_, _) => host.Background = Brushes.Transparent;
        host.PointerPressed += async (_, e) =>
        {
            if (!item.IsEnabled || !e.GetCurrentPoint(host).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            if (isDefault)
                DefaultButtonClick?.Invoke(this, EventArgs.Empty);
            else
                await ExecuteItemAsync(item).ConfigureAwait(true);
        };
        return host;
    }

    private static Control BuildButtonContent(ButtonEditItem item, IBrush fg)
    {
        var symbol = GlyphToSymbol(item.GlyphKind);
        if (symbol is { } s)
        {
            return new SymbolIcon
            {
                Symbol = s,
                IconSize = 14,
                Foreground = fg,
                Margin = new Thickness(4, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        if (item.Content is Control c)
            return c;

        var text = item.Content?.ToString();
        if (string.IsNullOrEmpty(text))
            text = item.Mode == ButtonEditMode.Clear ? "×" : "…";

        return new TextBlock
        {
            Text = text,
            FontSize = 12,
            Foreground = fg,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0)
        };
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
                var top = TopLevel.GetTopLevel(this);
                if (top?.StorageProvider is not { } sp) return;
                var files = await sp.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = item.Tip is { Length: > 0 } ? item.Tip : "选择文件",
                    AllowMultiple = false,
                    FileTypeFilter = ParseFileFilter(item.FileFilter)
                }).ConfigureAwait(true);
                if (files.Count > 0)
                    Text = files[0].TryGetLocalPath() ?? files[0].Path.LocalPath;
                break;
            }
            case ButtonEditMode.OpenFolder:
            {
                var top = TopLevel.GetTopLevel(this);
                if (top?.StorageProvider is not { } sp) return;
                var folders = await sp.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = item.Tip is { Length: > 0 } ? item.Tip : "选择文件夹",
                    AllowMultiple = false
                }).ConfigureAwait(true);
                if (folders.Count > 0)
                    Text = folders[0].TryGetLocalPath() ?? folders[0].Path.LocalPath;
                break;
            }
            case ButtonEditMode.Clear:
                Text = "";
                break;
            default:
                CustomButtonClick?.Invoke(this, item);
                break;
        }
    }

    private static List<FilePickerFileType> ParseFileFilter(string? filter)
    {
        var list = new List<FilePickerFileType>();
        var parts = (filter ?? "所有文件|*.*").Split('|', StringSplitOptions.TrimEntries);
        for (var i = 0; i + 1 < parts.Length; i += 2)
        {
            var patterns = parts[i + 1]
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(p => p.StartsWith("*.", StringComparison.Ordinal) ? p : "*." + p.TrimStart('*', '.'))
                .ToArray();
            list.Add(new FilePickerFileType(parts[i]) { Patterns = patterns });
        }

        if (list.Count == 0)
            list.Add(new FilePickerFileType("所有文件") { Patterns = ["*.*"] });
        return list;
    }

    private void ApplyFocusChrome(bool focused)
    {
        BorderBrush = focused
            ? Brush("AccentBrush", new SolidColorBrush(Color.Parse("#2563EB")))
            : Brush("ControlStrokeBrush", new SolidColorBrush(Color.Parse("#D1D5DB")));
    }

    private IBrush Brush(string key, IBrush fallback)
    {
        return this.TryGetResource(key, ActualThemeVariant, out var value) && value is IBrush brush
            ? brush
            : global::Avalonia.Application.Current?.TryGetResource(key, ActualThemeVariant, out var appValue) == true
              && appValue is IBrush appBrush
                ? appBrush
                : fallback;
    }
}
