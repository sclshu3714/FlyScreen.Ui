using FlyScreen.Ui.Icons;
using Microsoft.Maui.Controls.Shapes;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 带 Icon / Placeholder 的输入框，壳层对标 WPF TextBox（32 高、圆角、聚焦 Accent）。
/// <see cref="IsIconEnabled"/> 启停；<see cref="Icon"/> 支持 <see cref="Symbol"/> /
/// 图标码 string（含 <see cref="IconCatalog.Register"/> 注入）/ <see cref="SymbolIcon"/> 等；
/// <see cref="IconPlacement"/> 控制靠左或靠右。
/// </summary>
public partial class TextBox : ContentView
{
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(TextBox), string.Empty,
            BindingMode.TwoWay, propertyChanged: (b, _, n) => ((TextBox)b).SyncEntryText((string?)n));

    public static readonly BindableProperty PlaceholderTextProperty =
        BindableProperty.Create(nameof(PlaceholderText), typeof(string), typeof(TextBox), string.Empty,
            propertyChanged: (b, _, n) => ((TextBox)b)._entry.Placeholder = (string?)n ?? string.Empty);

    public static readonly BindableProperty IconProperty =
        BindableProperty.Create(nameof(Icon), typeof(object), typeof(TextBox),
            propertyChanged: (b, _, _) => ((TextBox)b).RebuildIcon());

    public static readonly BindableProperty IconPlacementProperty =
        BindableProperty.Create(nameof(IconPlacement), typeof(IconPlacement), typeof(TextBox),
            IconPlacement.Left, propertyChanged: (b, _, _) => ((TextBox)b).RebuildIcon());

    public static readonly BindableProperty IsIconEnabledProperty =
        BindableProperty.Create(nameof(IsIconEnabled), typeof(bool), typeof(TextBox), true,
            propertyChanged: (b, _, _) => ((TextBox)b).RebuildIcon());

    public static readonly BindableProperty CornerRadiusProperty =
        BindableProperty.Create(nameof(CornerRadius), typeof(CornerRadius), typeof(TextBox),
            new CornerRadius(6), propertyChanged: (b, _, n) =>
                ((TextBox)b)._border.StrokeShape = new RoundRectangle { CornerRadius = (CornerRadius)n });

    private readonly Border _border = new()
    {
        StrokeThickness = 1,
        Padding = new Thickness(8, 0),
        // Android EditText 字高+内边距更大：默认壳略抬高，避免圆点/中文下半截被裁
        HeightRequest = OperatingSystem.IsAndroid() ? 40 : 32,
        MinimumHeightRequest = OperatingSystem.IsAndroid() ? 40 : 32,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6) }
    };
    private readonly Grid _grid = new()
    {
        // Star 行：壳固定高度时 Entry 才能铺满，否则 Auto 行按文字高度收，Android 上文字贴顶
        RowDefinitions = { new RowDefinition(GridLength.Star) },
        ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(GridLength.Auto)
        }
    };
    private readonly ContentView _iconHost = new()
    {
        VerticalOptions = LayoutOptions.Center,
        IsVisible = false
    };
    protected readonly Entry _entry = FlyInput.Configure(new Entry());
    private bool _syncing;
    private bool _hovered;
    private bool _focused;

    public TextBox()
    {
        _grid.Add(_iconHost);
        _grid.Add(_entry, 1);
        _border.Content = _grid;
        Content = _border;
        // 壳内垂直居中：Entry 必须铺满 Star 行；Android 再由宿主 MauiAndroidEntryChrome 按字体度量写上下 padding
        _entry.VerticalOptions = LayoutOptions.Fill;
        _entry.HorizontalOptions = LayoutOptions.Fill;
        _entry.HeightRequest = -1;
        _entry.MinimumHeightRequest = 0;
        // 外部 HeightRequest（GalleryNav/PasswordBox）同步到壳，避免 ContentView 与 Border 高度不一致
        SizeChanged += (_, _) =>
        {
            if (Height <= 0) return;
            if (Math.Abs(_border.HeightRequest - Height) > 0.5)
                _border.HeightRequest = Height;
            if (Math.Abs(_border.MinimumHeightRequest - Height) > 0.5)
                _border.MinimumHeightRequest = Height;
        };

        _entry.TextChanged += (_, e) =>
        {
            if (_syncing) return;
            _syncing = true;
            Text = e.NewTextValue ?? string.Empty;
            _syncing = false;
            TextChanged?.Invoke(this, e);
        };
        _entry.Completed += (_, _) => Completed?.Invoke(this, EventArgs.Empty);
        _entry.Focused += (_, _) => ApplyChrome(focused: true);
        _entry.Unfocused += (_, _) => ApplyChrome(focused: false);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => ApplyChrome(hovered: true);
        pointer.PointerExited += (_, _) => ApplyChrome(hovered: false);
        _border.GestureRecognizers.Add(pointer);
        IconInteraction.SetTrack(_border, true);

        ThemeService.Changed += (_, _) => ApplyTheme();
        WireValidationInput();
        ApplyTheme();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>嵌入图标；可为 <see cref="Symbol"/>、SymbolIcon 或其它 View。</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>为 false 时不显示嵌入图标（即使已设置 <see cref="Icon"/>）。</summary>
    public bool IsIconEnabled
    {
        get => (bool)GetValue(IsIconEnabledProperty);
        set => SetValue(IsIconEnabledProperty, value);
    }

    public IconPlacement IconPlacement
    {
        get => (IconPlacement)GetValue(IconPlacementProperty);
        set => SetValue(IconPlacementProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public event EventHandler<TextChangedEventArgs>? TextChanged;

    /// <summary>软键盘完成 / Enter，对标 WPF TextBox.KeyDown Enter。</summary>
    public event EventHandler? Completed;

    private void SyncEntryText(string? text)
    {
        if (_syncing) return;
        _syncing = true;
        _entry.Text = text ?? string.Empty;
        _syncing = false;
    }

    private void RebuildIcon()
    {
        if (!IsIconEnabled || Icon is null || (Icon is Symbol s && s == Symbol.Empty))
        {
            _iconHost.Content = null;
            _iconHost.IsVisible = false;
            return;
        }

        // 不传颜色：SymbolIcon 跟随主题 Icon*；自定义 View 仍可自带颜色
        var view = FlyVisuals.ToView(Icon);
        if (view is SymbolIcon symbolIcon)
        {
            symbolIcon.IconSize = 16;
            symbolIcon.InputTransparent = true;
            symbolIcon.Foreground = null;
        }
        _iconHost.Content = view;
        _iconHost.IsVisible = view is not null;
        if (view is null) return;

        _iconHost.Margin = IconPlacement == IconPlacement.Right
            ? new Thickness(6, 0, 4, 0)
            : new Thickness(4, 0, 6, 0);
        Grid.SetColumn(_iconHost, IconPlacement == IconPlacement.Right ? 2 : 0);
    }

    private void ApplyChrome(bool? hovered = null, bool? focused = null)
    {
        if (hovered is { } h) _hovered = h;
        if (focused is { } f) _focused = f;
        ApplyTheme();
    }

    protected virtual void ApplyTheme()
    {
        if (HasValidationError)
            _border.Stroke = ThemeColors.Get("Danger", Colors.Red);
        else
        {
            var accent = ThemeColors.Get("Accent", Colors.DodgerBlue);
            var stroke = ThemeColors.Get("ControlStroke", Colors.Gray);
            _border.Stroke = _focused || _hovered ? accent : stroke;
        }
        _border.BackgroundColor = ThemeColors.Get("ControlFill", Colors.Transparent);
        _entry.TextColor = ThemeColors.Get("TextPrimary", Colors.Black);
        _entry.PlaceholderColor = ThemeColors.Get("TextDisabled", ThemeColors.Get("TextSecondary", Colors.Gray));
        Opacity = IsEnabled ? 1 : 0.45;
        RebuildIcon();
    }

    /// <summary>供 PasswordBox 等派生壳使用内部 Entry。</summary>
    protected Entry EntryControl => _entry;

    protected Border ShellBorder => _border;

    protected void AddTrailing(View view)
    {
        Grid.SetColumn(view, 2);
        if (!_grid.Children.Contains(view))
            _grid.Add(view, 2);
    }
}
