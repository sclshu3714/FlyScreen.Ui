using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using FlyScreen.Ui.Icons;
using Microsoft.Win32;
using IoPath = System.IO.Path;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 内嵌按钮（仿 DevExpress ButtonInfo）：可 XAML 声明、Click 事件、Command 绑定、左右对齐。
/// </summary>
public sealed class ButtonEditItem : FrameworkContentElement
{
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(object), typeof(ButtonEditItem), new PropertyMetadata(null));

    public static readonly DependencyProperty GlyphKindProperty = DependencyProperty.Register(
        nameof(GlyphKind), typeof(ButtonEditGlyphKind), typeof(ButtonEditItem),
        new PropertyMetadata(ButtonEditGlyphKind.None));

    public static readonly DependencyProperty IsLeftProperty = DependencyProperty.Register(
        nameof(IsLeft), typeof(bool), typeof(ButtonEditItem), new PropertyMetadata(false));

    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode), typeof(ButtonEditMode), typeof(ButtonEditItem),
        new PropertyMetadata(ButtonEditMode.None));

    public static readonly DependencyProperty FileFilterProperty = DependencyProperty.Register(
        nameof(FileFilter), typeof(string), typeof(ButtonEditItem),
        new PropertyMetadata("所有文件|*.*"));

    public static readonly DependencyProperty TipProperty = DependencyProperty.Register(
        nameof(Tip), typeof(string), typeof(ButtonEditItem), new PropertyMetadata(""));

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command), typeof(ICommand), typeof(ButtonEditItem));

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter), typeof(object), typeof(ButtonEditItem));

    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
        nameof(Click), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ButtonEditItem));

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

    /// <summary>仿 DX ButtonInfo.Click，可在 XAML 上直接挂事件。</summary>
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    internal void RaiseClick() => RaiseEvent(new RoutedEventArgs(ClickEvent, this));
}

public sealed class ButtonEditItemCollection : FreezableCollection<ButtonEditItem>
{
}

/// <summary>
/// 仿 DevExpress ButtonEdit（不引入 DX）：一体壳、Buttons 增删、ButtonsSource+Template、Click/Command、NullValue 钮。
/// </summary>
[ContentProperty(nameof(Buttons))]
public sealed partial class ButtonEdit : Border
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(ButtonEdit),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextChanged));

    public static readonly DependencyProperty NullTextProperty = DependencyProperty.Register(
        nameof(NullText), typeof(string), typeof(ButtonEdit),
        new PropertyMetadata(string.Empty, OnNullTextChanged));

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(ButtonEdit),
        new PropertyMetadata(string.Empty, OnPlaceholderChanged));

    public static readonly DependencyProperty ShowNullTextProperty = DependencyProperty.Register(
        nameof(ShowNullText), typeof(bool), typeof(ButtonEdit),
        new PropertyMetadata(true, (d, _) => ((ButtonEdit)d).UpdateNullTextVisibility()));

    public static readonly DependencyProperty IsPasswordProperty = DependencyProperty.Register(
        nameof(IsPassword), typeof(bool), typeof(ButtonEdit),
        new PropertyMetadata(false, OnIsPasswordChanged));

    public static readonly DependencyProperty IsTextEditableProperty = DependencyProperty.Register(
        nameof(IsTextEditable), typeof(bool), typeof(ButtonEdit),
        new PropertyMetadata(true, OnEditableChanged));

    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly), typeof(bool), typeof(ButtonEdit),
        new PropertyMetadata(false, OnEditableChanged));

    public static readonly DependencyProperty AllowDefaultButtonProperty = DependencyProperty.Register(
        nameof(AllowDefaultButton), typeof(bool), typeof(ButtonEdit),
        new PropertyMetadata(false, OnChromeButtonsChanged));

    public static readonly DependencyProperty NullValueButtonPlacementProperty = DependencyProperty.Register(
        nameof(NullValueButtonPlacement), typeof(ButtonEditNullValuePlacement), typeof(ButtonEdit),
        new PropertyMetadata(ButtonEditNullValuePlacement.None, OnChromeButtonsChanged));

    public static readonly DependencyProperty ButtonsProperty = DependencyProperty.Register(
        nameof(Buttons), typeof(ButtonEditItemCollection), typeof(ButtonEdit),
        new PropertyMetadata(null, OnButtonsChanged));

    public static readonly DependencyProperty ButtonsSourceProperty = DependencyProperty.Register(
        nameof(ButtonsSource), typeof(IEnumerable), typeof(ButtonEdit),
        new PropertyMetadata(null, OnButtonsSourceChanged));

    public static readonly DependencyProperty ButtonTemplateProperty = DependencyProperty.Register(
        nameof(ButtonTemplate), typeof(DataTemplate), typeof(ButtonEdit),
        new PropertyMetadata(null, OnButtonsSourceChanged));

    public static readonly DependencyProperty ButtonTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ButtonTemplateSelector), typeof(DataTemplateSelector), typeof(ButtonEdit),
        new PropertyMetadata(null, OnButtonsSourceChanged));

    public static readonly RoutedEvent DefaultButtonClickEvent =
        EventManager.RegisterRoutedEvent(nameof(DefaultButtonClick), RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(ButtonEdit));

    private readonly System.Windows.Controls.TextBox _plain;
    private readonly System.Windows.Controls.PasswordBox _password;
    private readonly TextBlock _nullText;
    private readonly StackPanel _leftHost;
    private readonly StackPanel _rightHost;
    private readonly List<ButtonEditItem> _generated = new();
    private readonly List<ButtonEditItem> _logicalItems = new();
    private bool _syncing;
    private bool _aliasingNullText;
    private INotifyCollectionChanged? _sourceNotify;

    public ButtonEdit()
    {
        SnapsToDevicePixels = true;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(1);
        Height = 36;
        MinHeight = 36;
        MinWidth = 0;
        Padding = new Thickness(4, 0, 4, 0);
        Background = ResolveBrush("ControlFillBrush", Brushes.White);
        BorderBrush = ResolveBrush("ControlStrokeBrush", new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB)));

        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _leftHost = CreateButtonStrip(marginRight: 2);
        Grid.SetColumn(_leftHost, 0);
        grid.Children.Add(_leftHost);

        var textBrush = ResolveBrush("TextPrimaryBrush", Brushes.Black);
        _plain = new System.Windows.Controls.TextBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
            Foreground = textBrush,
            CaretBrush = textBrush,
            Template = CreateBorderlessTextTemplate()
        };
        _password = new System.Windows.Controls.PasswordBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
            PasswordChar = '•',
            Visibility = Visibility.Collapsed,
            Foreground = textBrush,
            CaretBrush = textBrush,
            Template = CreateBorderlessPasswordTemplate()
        };
        _nullText = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 6, 0),
            IsHitTestVisible = false,
            Foreground = ResolveBrush("TextDisabledBrush", new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF))),
            Visibility = Visibility.Collapsed
        };

        var inputHost = new Grid();
        inputHost.Children.Add(_nullText);
        inputHost.Children.Add(_plain);
        inputHost.Children.Add(_password);
        Grid.SetColumn(inputHost, 1);
        grid.Children.Add(inputHost);

        _rightHost = CreateButtonStrip(marginLeft: 2);
        Grid.SetColumn(_rightHost, 2);
        grid.Children.Add(_rightHost);
        Child = grid;

        SetCurrentValue(ButtonsProperty, new ButtonEditItemCollection());

        _plain.TextChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            Text = _plain.Text ?? "";
            _password.Password = Text;
            _syncing = false;
            UpdateNullTextVisibility();
            RebuildButtons();
            TextChanged?.Invoke(this, EventArgs.Empty);
        };
        _password.PasswordChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            Text = _password.Password;
            _plain.Text = Text;
            _syncing = false;
            UpdateNullTextVisibility();
            RebuildButtons();
            TextChanged?.Invoke(this, EventArgs.Empty);
        };

        WireValidationInput();

        GotKeyboardFocus += (_, _) => ApplyFocusChrome(true);
        LostKeyboardFocus += (_, _) =>
        {
            if (!IsKeyboardFocusWithin)
                ApplyFocusChrome(false);
        };
        MouseEnter += (_, _) =>
        {
            if (!IsKeyboardFocusWithin)
                BorderBrush = ResolveBrush("AccentBrush", new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)));
        };
        MouseLeave += (_, _) =>
        {
            if (!IsKeyboardFocusWithin)
                BorderBrush = ResolveBrush("ControlStrokeBrush", new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB)));
        };
        Loaded += (_, _) => RefreshThemeBrushes();
        ApplyEditableState();
    }

    public event EventHandler? TextChanged;
    public event EventHandler<ButtonEditItem>? CustomButtonClick;
    public event EventHandler<ButtonEditItem>? ButtonClick;

    public event RoutedEventHandler DefaultButtonClick
    {
        add => AddHandler(DefaultButtonClickEvent, value);
        remove => RemoveHandler(DefaultButtonClickEvent, value);
    }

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

    public ButtonEditItemCollection Buttons
    {
        get => (ButtonEditItemCollection)GetValue(ButtonsProperty);
        set => SetValue(ButtonsProperty, value);
    }

    /// <summary>MVVM 按钮源（仿 DX ButtonsSource）。</summary>
    public IEnumerable? ButtonsSource
    {
        get => (IEnumerable?)GetValue(ButtonsSourceProperty);
        set => SetValue(ButtonsSourceProperty, value);
    }

    public DataTemplate? ButtonTemplate
    {
        get => (DataTemplate?)GetValue(ButtonTemplateProperty);
        set => SetValue(ButtonTemplateProperty, value);
    }

    public DataTemplateSelector? ButtonTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ButtonTemplateSelectorProperty);
        set => SetValue(ButtonTemplateSelectorProperty, value);
    }

    public IEnumerable<ButtonEditItem> LeftButtons => EnumerateItems().Where(i => i.IsLeft);
    public IEnumerable<ButtonEditItem> RightButtons => EnumerateItems().Where(i => !i.IsLeft);

    /// <summary>运行时追加内嵌按钮（集合可增删）。</summary>
    public void AddButton(ButtonEditItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Buttons ??= new ButtonEditItemCollection();
        Buttons.Add(item);
    }

    /// <summary>运行时移除内嵌按钮。</summary>
    public bool RemoveButton(ButtonEditItem item)
    {
        if (Buttons is null || item is null) return false;
        return Buttons.Remove(item);
    }

    public void FocusInput()
    {
        if (!IsTextEditable || IsReadOnly) return;
        if (IsPassword) _password.Focus();
        else
        {
            _plain.Focus();
            _plain.CaretIndex = _plain.Text?.Length ?? 0;
        }
    }

    private static StackPanel CreateButtonStrip(double marginLeft = 0, double marginRight = 0) => new()
    {
        Orientation = Orientation.Horizontal,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(marginLeft, 0, marginRight, 0)
    };

    private void RefreshThemeBrushes()
    {
        Background = ResolveBrush("ControlFillBrush", Brushes.White);
        if (!IsKeyboardFocusWithin)
            BorderBrush = ResolveBrush("ControlStrokeBrush", new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB)));
        var textBrush = ResolveBrush("TextPrimaryBrush", Brushes.Black);
        _plain.Foreground = textBrush;
        _plain.CaretBrush = textBrush;
        _password.Foreground = textBrush;
        _password.CaretBrush = textBrush;
        _nullText.Foreground = ResolveBrush("TextDisabledBrush", new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF)));
        RebuildButtons();
    }

    private IEnumerable<ButtonEditItem> EnumerateItems()
    {
        if (Buttons != null)
        {
            foreach (ButtonEditItem item in Buttons)
                yield return item;
        }

        foreach (var g in _generated)
            yield return g;
    }

    private void RebuildGeneratedFromSource()
    {
        foreach (var g in _generated)
            DetachLogical(g);
        _generated.Clear();

        if (ButtonsSource is null) return;
        foreach (var data in ButtonsSource)
        {
            if (data is null) continue;
            var item = MaterializeButton(data);
            _generated.Add(item);
            AttachLogical(item);
        }
    }

    private ButtonEditItem MaterializeButton(object data)
    {
        if (data is ButtonEditItem existing)
            return existing;

        var template = ButtonTemplateSelector?.SelectTemplate(data, this) ?? ButtonTemplate;
        if (template?.LoadContent() is ButtonEditItem fromTemplate)
        {
            fromTemplate.DataContext = data;
            return fromTemplate;
        }

        if (template?.LoadContent() is ContentControl { Content: ButtonEditItem nested })
        {
            nested.DataContext = data;
            return nested;
        }

        return MapButtonFromData(data);
    }

    private static ButtonEditItem MapButtonFromData(object data)
    {
        var item = new ButtonEditItem { DataContext = data };
        var props = TypeDescriptor.GetProperties(data);
        CopyProp(props, data, "Content", v => item.Content = v);
        CopyProp(props, data, "Tip", v => item.Tip = v?.ToString() ?? "");
        CopyProp(props, data, "ToolTip", v => item.Tip = v?.ToString() ?? "");
        CopyProp(props, data, "FileFilter", v => item.FileFilter = v?.ToString() ?? item.FileFilter);
        if (props["IsLeft"]?.GetValue(data) is bool left) item.IsLeft = left;
        if (props["IsEnabled"]?.GetValue(data) is bool en) item.IsEnabled = en; // ContentElement.IsEnabled
        if (props["GlyphKind"]?.GetValue(data) is ButtonEditGlyphKind glyph) item.GlyphKind = glyph;
        if (props["Mode"]?.GetValue(data) is ButtonEditMode mode) item.Mode = mode;
        if (props["Command"]?.GetValue(data) is ICommand cmd) item.Command = cmd;
        if (props["CommandParameter"] is { } cp) item.CommandParameter = cp.GetValue(data);
        if (item.Content is null)
            item.Content = props["Content"]?.GetValue(data) ?? data.ToString();
        return item;
    }

    private static void CopyProp(PropertyDescriptorCollection props, object data, string name, Action<object?> set)
    {
        var p = props[name];
        if (p != null) set(p.GetValue(data));
    }

    private void AttachLogical(ButtonEditItem item)
    {
        if (_logicalItems.Contains(item)) return;
        AddLogicalChild(item);
        _logicalItems.Add(item);
        DependencyPropertyDescriptor.FromProperty(ButtonEditItem.IsLeftProperty, typeof(ButtonEditItem))
            ?.AddValueChanged(item, OnItemVisualChanged);
        DependencyPropertyDescriptor.FromProperty(ButtonEditItem.ContentProperty, typeof(ButtonEditItem))
            ?.AddValueChanged(item, OnItemVisualChanged);
        DependencyPropertyDescriptor.FromProperty(ButtonEditItem.GlyphKindProperty, typeof(ButtonEditItem))
            ?.AddValueChanged(item, OnItemVisualChanged);
        DependencyPropertyDescriptor.FromProperty(ContentElement.IsEnabledProperty, typeof(ContentElement))
            ?.AddValueChanged(item, OnItemVisualChanged);
    }

    private void DetachLogical(ButtonEditItem item)
    {
        if (!_logicalItems.Remove(item)) return;
        RemoveLogicalChild(item);
        DependencyPropertyDescriptor.FromProperty(ButtonEditItem.IsLeftProperty, typeof(ButtonEditItem))
            ?.RemoveValueChanged(item, OnItemVisualChanged);
        DependencyPropertyDescriptor.FromProperty(ButtonEditItem.ContentProperty, typeof(ButtonEditItem))
            ?.RemoveValueChanged(item, OnItemVisualChanged);
        DependencyPropertyDescriptor.FromProperty(ButtonEditItem.GlyphKindProperty, typeof(ButtonEditItem))
            ?.RemoveValueChanged(item, OnItemVisualChanged);
        DependencyPropertyDescriptor.FromProperty(ContentElement.IsEnabledProperty, typeof(ContentElement))
            ?.RemoveValueChanged(item, OnItemVisualChanged);
    }

    private void OnItemVisualChanged(object? sender, EventArgs e) => RebuildButtons();

    private void RebuildButtons()
    {
        _leftHost.Children.Clear();
        _rightHost.Children.Clear();

        if (Buttons != null)
        {
            foreach (ButtonEditItem item in Buttons)
                AttachLogical(item);
        }

        foreach (var item in EnumerateItems())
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

    private Border CreateActionHost(ButtonEditItem item, bool isDefault = false)
    {
        var fg = ResolveBrush("AccentBrush", new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)));
        var host = new Border
        {
            Child = BuildButtonContent(item, fg),
            Height = 28,
            MinWidth = 28,
            Padding = new Thickness(4, 0, 4, 0),
            Margin = new Thickness(1, 0, 1, 0),
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Focusable = false,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            Opacity = item.IsEnabled ? 1 : 0.4,
            IsHitTestVisible = item.IsEnabled,
            ToolTip = string.IsNullOrWhiteSpace(item.Tip) ? null : item.Tip,
            Tag = item
        };

        var hover = CreateFrozenBrush(Color.FromArgb(0x18, 0, 0, 0));
        host.MouseEnter += (_, _) =>
        {
            if (item.IsEnabled) host.Background = hover;
        };
        host.MouseLeave += (_, _) => host.Background = Brushes.Transparent;
        host.MouseLeftButtonUp += (_, e) =>
        {
            if (!item.IsEnabled) return;
            if (isDefault)
                RaiseEvent(new RoutedEventArgs(DefaultButtonClickEvent, this));
            else
                ExecuteItem(item);
            e.Handled = true;
        };
        return host;
    }

    private static UIElement BuildButtonContent(ButtonEditItem item, Brush fg)
    {
        var symbol = GlyphToSymbol(item.GlyphKind);
        if (symbol is { } s)
        {
            return new Viewbox
            {
                Width = 14,
                Height = 14,
                Margin = new Thickness(4, 0, 4, 0),
                Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse(SymbolGlyph.GetPath(s)),
                    Fill = fg,
                    Stretch = Stretch.Uniform
                }
            };
        }

        if (item.Content is UIElement ue)
            return ue;

        var text = item.Content?.ToString();
        if (string.IsNullOrEmpty(text))
            text = item.Mode == ButtonEditMode.Clear ? "×" : "…";

        return new TextBlock
        {
            Text = text,
            FontSize = 12,
            Foreground = fg,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 6, 0)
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

    private void ExecuteItem(ButtonEditItem item)
    {
        item.RaiseClick();
        ButtonClick?.Invoke(this, item);

        if (item.Command?.CanExecute(item.CommandParameter) == true)
            item.Command.Execute(item.CommandParameter);

        switch (item.Mode)
        {
            case ButtonEditMode.OpenFile:
            {
                var dlg = new OpenFileDialog
                {
                    Title = item.Tip is { Length: > 0 } ? item.Tip : "选择文件",
                    Filter = string.IsNullOrWhiteSpace(item.FileFilter) ? "所有文件|*.*" : item.FileFilter,
                    CheckFileExists = true
                };
                if (!string.IsNullOrWhiteSpace(Text) && File.Exists(Text))
                    dlg.InitialDirectory = IoPath.GetDirectoryName(Text);
                if (dlg.ShowDialog(Window.GetWindow(this)) == true)
                    Text = dlg.FileName;
                break;
            }
            case ButtonEditMode.OpenFolder:
            {
                var dlg = new OpenFolderDialog
                {
                    Title = item.Tip is { Length: > 0 } ? item.Tip : "选择文件夹"
                };
                if (!string.IsNullOrWhiteSpace(Text) && Directory.Exists(Text))
                    dlg.InitialDirectory = Text;
                if (dlg.ShowDialog(Window.GetWindow(this)) == true && !string.IsNullOrWhiteSpace(dlg.FolderName))
                    Text = dlg.FolderName;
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

    private void ApplyPasswordMode()
    {
        if (IsPassword)
        {
            _plain.Visibility = Visibility.Collapsed;
            _password.Visibility = Visibility.Visible;
            _syncing = true;
            _password.Password = Text ?? "";
            _syncing = false;
        }
        else
        {
            _password.Visibility = Visibility.Collapsed;
            _plain.Visibility = Visibility.Visible;
            _syncing = true;
            _plain.Text = Text ?? "";
            _syncing = false;
        }

        UpdateNullTextVisibility();
        ApplyEditableState();
    }

    private void ApplyEditableState()
    {
        var editable = IsTextEditable && !IsReadOnly;
        _plain.IsReadOnly = !editable;
        _plain.IsHitTestVisible = editable;
        _plain.Focusable = editable;
        _password.IsHitTestVisible = editable;
        _password.Focusable = editable;
    }

    private void ApplyFocusChrome(bool focused)
    {
        BorderBrush = focused
            ? ResolveBrush("AccentBrush", new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)))
            : ResolveBrush("ControlStrokeBrush", new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB)));
    }

    private void UpdateNullTextVisibility()
    {
        var tip = !string.IsNullOrEmpty(NullText) ? NullText : Placeholder;
        _nullText.Text = tip ?? "";
        _nullText.Visibility = ShowNullText && string.IsNullOrEmpty(Text) && !string.IsNullOrEmpty(_nullText.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private Brush ResolveBrush(string key, Brush fallback)
        => TryFindResource(key) as Brush ?? fallback;

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ButtonEdit)d;
        if (box._syncing) return;
        var value = e.NewValue as string ?? "";
        box._syncing = true;
        if (box._plain.Text != value) box._plain.Text = value;
        if (box._password.Password != value) box._password.Password = value;
        box._syncing = false;
        box.UpdateNullTextVisibility();
        box.RebuildButtons();
    }

    private static void OnNullTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ButtonEdit)d;
        if (!box._aliasingNullText)
        {
            box._aliasingNullText = true;
            box.SetCurrentValue(PlaceholderProperty, e.NewValue as string ?? "");
            box._aliasingNullText = false;
        }

        box.UpdateNullTextVisibility();
    }

    private static void OnPlaceholderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ButtonEdit)d;
        if (!box._aliasingNullText)
        {
            box._aliasingNullText = true;
            box.SetCurrentValue(NullTextProperty, e.NewValue as string ?? "");
            box._aliasingNullText = false;
        }

        box.UpdateNullTextVisibility();
    }

    private static void OnIsPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ButtonEdit)d).ApplyPasswordMode();

    private static void OnEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ButtonEdit)d).ApplyEditableState();

    private static void OnChromeButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ButtonEdit)d).RebuildButtons();

    private static void OnButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ButtonEdit)d;
        if (e.OldValue is INotifyCollectionChanged oldCol)
            oldCol.CollectionChanged -= box.OnButtonsCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newCol)
            newCol.CollectionChanged += box.OnButtonsCollectionChanged;
        box.RebuildButtons();
    }

    private static void OnButtonsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ButtonEdit)d;
        if (box._sourceNotify != null)
            box._sourceNotify.CollectionChanged -= box.OnSourceCollectionChanged;
        box._sourceNotify = e.NewValue as INotifyCollectionChanged;
        if (box._sourceNotify != null)
            box._sourceNotify.CollectionChanged += box.OnSourceCollectionChanged;
        box.RebuildGeneratedFromSource();
        box.RebuildButtons();
    }

    private void OnButtonsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => RebuildButtons();

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildGeneratedFromSource();
        RebuildButtons();
    }

    private static ControlTemplate CreateBorderlessTextTemplate()
    {
        var template = new ControlTemplate(typeof(System.Windows.Controls.TextBox));
        var factory = new FrameworkElementFactory(typeof(ScrollViewer));
        factory.Name = "PART_ContentHost";
        factory.SetValue(UIElement.FocusableProperty, false);
        factory.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        factory.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        factory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        template.VisualTree = factory;
        return template;
    }

    private static ControlTemplate CreateBorderlessPasswordTemplate()
    {
        var template = new ControlTemplate(typeof(System.Windows.Controls.PasswordBox));
        var factory = new FrameworkElementFactory(typeof(ScrollViewer));
        factory.Name = "PART_ContentHost";
        factory.SetValue(UIElement.FocusableProperty, false);
        factory.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        factory.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        factory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        template.VisualTree = factory;
        return template;
    }
}
