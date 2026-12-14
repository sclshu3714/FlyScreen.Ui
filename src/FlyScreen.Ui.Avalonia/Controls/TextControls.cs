using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>图标相对内容的位置。</summary>
public enum IconPlacement
{
    Left,
    Right
}

/// <summary>主题化文本，对标 WPF TextBlock。</summary>
public class TextBlock : global::Avalonia.Controls.TextBlock
{
    public static readonly StyledProperty<FontTypography> FontTypographyProperty =
        AvaloniaProperty.Register<TextBlock, FontTypography>(nameof(FontTypography), FontTypography.Body);

    public TextBlock()
    {
        ApplyTypography(FontTypography);
        ThemeService.Changed += OnThemeChanged;
        DetachedFromLogicalTree += (_, _) => ThemeService.Changed -= OnThemeChanged;
    }

    public FontTypography FontTypography
    {
        get => GetValue(FontTypographyProperty);
        set => SetValue(FontTypographyProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == FontTypographyProperty)
            ApplyTypography(FontTypography);
    }

    private void OnThemeChanged(object? sender, Appearance.ApplicationTheme theme) =>
        ApplyTypography(FontTypography);

    private void ApplyTypography(FontTypography typography)
    {
        FontFamily = new FontFamily("Segoe UI Variable, Segoe UI, Microsoft YaHei UI, sans-serif");
        (FontSize, FontWeight) = typography switch
        {
            FontTypography.Caption => (12, FontWeight.Normal),
            FontTypography.BodyStrong => (14, FontWeight.SemiBold),
            FontTypography.Subtitle => (20, FontWeight.SemiBold),
            FontTypography.Title => (28, FontWeight.SemiBold),
            FontTypography.TitleLarge => (40, FontWeight.Bold),
            FontTypography.Display => (68, FontWeight.Bold),
            _ => (14, FontWeight.Normal)
        };

        // 壁纸高对比时 TextPrimary 会切换；跟随主题资源刷新前景
        var app = global::Avalonia.Application.Current;
        if (app?.TryGetResource(
                typography == FontTypography.Caption ? "TextSecondaryBrush" : "TextPrimaryBrush",
                app.ActualThemeVariant,
                out var brush) == true && brush is IBrush b)
            Foreground = b;
    }
}

/// <summary>
/// 带占位符与可选嵌入图标的文本框。
/// <see cref="IsIconEnabled"/> 启停；<see cref="Icon"/> 支持 <see cref="Symbol"/> /
/// 图标码 string（含 <see cref="IconCatalog.Register"/> 注入）/ <see cref="SymbolIcon"/> / Control；
/// <see cref="IconPlacement"/> 控制靠左或靠右。
/// </summary>
public partial class TextBox : global::Avalonia.Controls.TextBox
{
    private SymbolIcon? _symbolIcon;

    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.TextBox);

    public static readonly StyledProperty<string> PlaceholderTextProperty =
        AvaloniaProperty.Register<TextBox, string>(nameof(PlaceholderText), string.Empty);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<TextBox, object?>(nameof(Icon));

    public static readonly StyledProperty<IconPlacement> IconPlacementProperty =
        AvaloniaProperty.Register<TextBox, IconPlacement>(nameof(IconPlacement), IconPlacement.Left);

    public static readonly StyledProperty<bool> IsIconEnabledProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(IsIconEnabled), true);

    public TextBox()
    {
        MinHeight = 32;
        CornerRadius = new CornerRadius(6);
        FocusAdorner = null;
        IconInteraction.SetTrack(this, true);
        InitializeValidation();
    }

    partial void InitializeValidation();

    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>嵌入图标；可为 <see cref="Symbol"/>、已建好的 <see cref="SymbolIcon"/> 或其它 Control。</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>为 false 时不显示嵌入图标（即使已设置 <see cref="Icon"/>）。</summary>
    public bool IsIconEnabled
    {
        get => GetValue(IsIconEnabledProperty);
        set => SetValue(IsIconEnabledProperty, value);
    }

    public IconPlacement IconPlacement
    {
        get => GetValue(IconPlacementProperty);
        set => SetValue(IconPlacementProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PlaceholderTextProperty)
            Watermark = PlaceholderText;
        else if (change.Property == IconProperty ||
                 change.Property == IconPlacementProperty ||
                 change.Property == IsIconEnabledProperty)
            ApplyEmbeddedIcon();
    }

    private void ApplyEmbeddedIcon()
    {
        // 先卸下再挂载：同一 Visual 不能同时作为左右 ContentPresenter 的子节点
        InnerLeftContent = null;
        InnerRightContent = null;

        if (!IsIconEnabled)
            return;

        var visual = ResolveIconVisual();
        if (visual is null)
            return;

        if (IconPlacement == IconPlacement.Left)
            InnerLeftContent = visual;
        else
            InnerRightContent = visual;
    }

    private Control? ResolveIconVisual() => Icon switch
    {
        null => null,
        Symbol.Empty => null,
        Symbol symbol => EnsureSymbolIcon(symbol: symbol),
        string code when IconCatalog.TryGetPath(code, out _) => EnsureSymbolIcon(iconCode: code),
        SymbolIcon symbolIcon => symbolIcon,
        Control control => control,
        _ => null
    };

    private SymbolIcon EnsureSymbolIcon(Symbol? symbol = null, string? iconCode = null)
    {
        _symbolIcon ??= new SymbolIcon { IconSize = 16, IsHitTestVisible = false };
        if (!string.IsNullOrWhiteSpace(iconCode))
        {
            _symbolIcon.IconCode = iconCode;
            _symbolIcon.Symbol = Symbol.Empty;
        }
        else if (symbol is { } s)
        {
            _symbolIcon.IconCode = null;
            _symbolIcon.Symbol = s;
        }

        return _symbolIcon;
    }
}

/// <summary>支持占位符、掩码与明文切换的密码框：一体壳 + 右侧眼睛按钮（对齐 WPF/Maui）。</summary>
public class PasswordBox : Border
{
    public static readonly StyledProperty<string> PasswordProperty =
        AvaloniaProperty.Register<PasswordBox, string>(nameof(Password), string.Empty);

    public static readonly StyledProperty<bool> IsPasswordRevealedProperty =
        AvaloniaProperty.Register<PasswordBox, bool>(nameof(IsPasswordRevealed));

    public static readonly StyledProperty<bool> RevealButtonEnabledProperty =
        AvaloniaProperty.Register<PasswordBox, bool>(nameof(RevealButtonEnabled), true);

    public static readonly StyledProperty<TimeSpan> PeekDurationProperty =
        AvaloniaProperty.Register<PasswordBox, TimeSpan>(nameof(PeekDuration), TimeSpan.FromSeconds(1));

    public static readonly StyledProperty<string> PlaceholderTextProperty =
        AvaloniaProperty.Register<PasswordBox, string>(nameof(PlaceholderText), string.Empty);

    public static readonly StyledProperty<char> PasswordCharProperty =
        AvaloniaProperty.Register<PasswordBox, char>(nameof(PasswordChar), '*');

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<PasswordBox>();

    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner<PasswordBox>();

    public static readonly StyledProperty<double> FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner<PasswordBox>();

    public static readonly StyledProperty<VerticalAlignment> VerticalContentAlignmentProperty =
        AvaloniaProperty.Register<PasswordBox, VerticalAlignment>(
            nameof(VerticalContentAlignment), VerticalAlignment.Center);

    private readonly TextBox _entry;
    private readonly Button _reveal;
    private readonly SymbolIcon _eyeIcon;
    private bool _syncing;
    private char _mask = '*';

    public PasswordBox()
    {
        MinHeight = 32;
        CornerRadius = new CornerRadius(6);
        BorderThickness = new Thickness(1);
        ClipToBounds = true;
        Padding = new Thickness(10, 0, 4, 0);

        _entry = new TextBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(4, 0),
            VerticalAlignment = VerticalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            PasswordChar = _mask
        };
        _entry.TextChanged += (_, _) =>
        {
            if (_syncing)
                return;
            _syncing = true;
            SetCurrentValue(PasswordProperty, _entry.Text ?? string.Empty);
            _syncing = false;
            PasswordChanged?.Invoke(this, EventArgs.Empty);
        };

        _eyeIcon = new SymbolIcon { Symbol = Symbol.EyeOpen, IconSize = 14, IsHitTestVisible = false };
        _reveal = new Button
        {
            Appearance = ControlAppearance.Transparent,
            AutoChrome = false,
            Width = 28,
            Height = 28,
            Padding = new Thickness(4),
            VerticalAlignment = VerticalAlignment.Center,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Focusable = false,
            Cursor = new Cursor(StandardCursorType.Hand),
            Content = _eyeIcon
        };
        _reveal.Click += (_, _) =>
        {
            if (!RevealButtonEnabled)
                return;
            IsPasswordRevealed = !IsPasswordRevealed;
        };

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        grid.Children.Add(_entry);
        Grid.SetColumn(_reveal, 1);
        grid.Children.Add(_reveal);
        Child = grid;

        FlyTheme.Track(this, ApplyTheme);
        ApplyTheme();
        ApplyReveal();
    }

    public string Password
    {
        get => GetValue(PasswordProperty);
        set => SetValue(PasswordProperty, value);
    }

    public bool IsPasswordRevealed
    {
        get => GetValue(IsPasswordRevealedProperty);
        set => SetValue(IsPasswordRevealedProperty, value);
    }

    public bool RevealButtonEnabled
    {
        get => GetValue(RevealButtonEnabledProperty);
        set => SetValue(RevealButtonEnabledProperty, value);
    }

    public TimeSpan PeekDuration
    {
        get => GetValue(PeekDurationProperty);
        set => SetValue(PeekDurationProperty, value);
    }

    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public char PasswordChar
    {
        get => GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }

    /// <summary>明文代理文本（对齐 TextBox.Text）。</summary>
    public string Text
    {
        get => _entry.Text ?? string.Empty;
        set => _entry.Text = value ?? string.Empty;
    }

    /// <summary>与 <see cref="IsPasswordRevealed"/> 同义。</summary>
    public bool IsRevealed
    {
        get => IsPasswordRevealed;
        set => IsPasswordRevealed = value;
    }

    /// <summary>与 <see cref="PlaceholderText"/> 同义。</summary>
    public string Placeholder
    {
        get => PlaceholderText;
        set => PlaceholderText = value ?? string.Empty;
    }

    /// <summary>Avalonia TextBox.Watermark 兼容别名 → <see cref="PlaceholderText"/>。</summary>
    public string Watermark
    {
        get => PlaceholderText;
        set => PlaceholderText = value ?? string.Empty;
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public FontFamily FontFamily
    {
        get => GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public VerticalAlignment VerticalContentAlignment
    {
        get => GetValue(VerticalContentAlignmentProperty);
        set => SetValue(VerticalContentAlignmentProperty, value);
    }

    public event EventHandler? PasswordChanged;

    public void FocusInput() => _entry.Focus();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PasswordProperty && !_syncing)
        {
            _syncing = true;
            _entry.Text = Password;
            _syncing = false;
        }
        else if (change.Property == PlaceholderTextProperty)
        {
            _entry.Watermark = PlaceholderText;
        }
        else if (change.Property == PasswordCharProperty)
        {
            _mask = PasswordChar;
            if (!IsPasswordRevealed)
                _entry.PasswordChar = _mask;
        }
        else if (change.Property == IsPasswordRevealedProperty)
        {
            _entry.PasswordChar = IsPasswordRevealed ? '\0' : _mask;
            ApplyReveal();
        }
        else if (change.Property == RevealButtonEnabledProperty)
        {
            ApplyReveal();
        }
        else if (change.Property == ForegroundProperty
                 || change.Property == FontFamilyProperty
                 || change.Property == FontSizeProperty
                 || change.Property == VerticalContentAlignmentProperty)
        {
            SyncTextChrome();
        }
        else if (change.Property == IsPointerOverProperty || change.Property == IsKeyboardFocusWithinProperty)
        {
            ApplyTheme();
        }
    }

    private void SyncTextChrome()
    {
        if (IsSet(ForegroundProperty) && Foreground is not null)
            _entry.Foreground = Foreground;
        if (IsSet(FontFamilyProperty))
            _entry.FontFamily = FontFamily;
        if (IsSet(FontSizeProperty))
            _entry.FontSize = FontSize;
        _entry.VerticalContentAlignment = VerticalContentAlignment;
    }

    private void ApplyReveal()
    {
        _reveal.IsVisible = RevealButtonEnabled;
        _eyeIcon.Symbol = IsPasswordRevealed ? Symbol.EyeOff : Symbol.EyeOpen;
        ToolTip.SetTip(_reveal, IsPasswordRevealed ? "隐藏密码" : "显示密码");
    }

    private void ApplyTheme()
    {
        IBrush Brush(string key, IBrush fallback) =>
            Application.Current?.TryGetResource(key, ActualThemeVariant, out var v) == true && v is IBrush b
                ? b
                : fallback;

        // 未显式设底/边时跟控件主题；ControlTheme/XAML 已设则不覆盖
        if (!IsSet(BackgroundProperty))
            Background = Brush("ControlFillBrush", Brushes.Transparent);
        if (!IsSet(BorderBrushProperty))
        {
            BorderBrush = IsPointerOver || IsKeyboardFocusWithin
                ? Brush("AccentBrush", Brushes.DodgerBlue)
                : Brush("ControlStrokeBrush", new SolidColorBrush(Color.Parse("#D1D5DB")));
        }

        if (!IsSet(ForegroundProperty) || Foreground is null)
            _entry.Foreground = Brush("TextPrimaryBrush", Brushes.Black);
        else
            _entry.Foreground = Foreground;
        SyncTextChrome();
    }
}

/// <summary>Avalonia 多行文本实现，提供 WPF RichTextBox 的常用外观 API。</summary>
public class RichTextBox : TextBox
{
    public RichTextBox()
    {
        AcceptsReturn = true;
        TextWrapping = TextWrapping.Wrap;
        MinHeight = 96;
        VerticalContentAlignment = global::Avalonia.Layout.VerticalAlignment.Top;
    }
}
