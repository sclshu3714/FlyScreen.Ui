using System.Windows;
using System.Windows.Input;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Icons;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 自定义标题栏：支持靠左/靠右嵌入基础控件、标题左对齐或居中；
/// 具备拖动、双击最大化与系统按钮，接入主题色。
/// </summary>
public class TitleBar : System.Windows.Controls.Control
{
    private Button? _maximizeButton;
    private Window? _hostWindow;

    static TitleBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TitleBar),
            new FrameworkPropertyMetadata(typeof(TitleBar)));
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(TitleBar),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(object), typeof(TitleBar));

    /// <summary>标题栏左侧自定义内容（按钮、菜单等）。</summary>
    public static readonly DependencyProperty LeftContentProperty =
        DependencyProperty.Register(nameof(LeftContent), typeof(object), typeof(TitleBar));

    /// <summary>标题栏右侧自定义内容（系统按钮之前）。</summary>
    public static readonly DependencyProperty RightContentProperty =
        DependencyProperty.Register(nameof(RightContent), typeof(object), typeof(TitleBar));

    public static readonly DependencyProperty TitleAlignmentProperty =
        DependencyProperty.Register(nameof(TitleAlignment), typeof(TitleAlignment), typeof(TitleBar),
            new PropertyMetadata(TitleAlignment.Left));

    public static readonly DependencyProperty ShowMinimizeProperty =
        DependencyProperty.Register(nameof(ShowMinimize), typeof(bool), typeof(TitleBar),
            new PropertyMetadata(true));

    public static readonly DependencyProperty ShowMaximizeProperty =
        DependencyProperty.Register(nameof(ShowMaximize), typeof(bool), typeof(TitleBar),
            new PropertyMetadata(true));

    public static readonly DependencyProperty ShowCloseProperty =
        DependencyProperty.Register(nameof(ShowClose), typeof(bool), typeof(TitleBar),
            new PropertyMetadata(true));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public object? LeftContent
    {
        get => GetValue(LeftContentProperty);
        set => SetValue(LeftContentProperty, value);
    }

    public object? RightContent
    {
        get => GetValue(RightContentProperty);
        set => SetValue(RightContentProperty, value);
    }

    /// <summary>兼容旧名：等同 <see cref="LeftContent"/>。</summary>
    public object? Header
    {
        get => LeftContent;
        set => LeftContent = value;
    }

    /// <summary>兼容旧名：等同 <see cref="RightContent"/>。</summary>
    public object? TrailingContent
    {
        get => RightContent;
        set => RightContent = value;
    }

    public TitleAlignment TitleAlignment
    {
        get => (TitleAlignment)GetValue(TitleAlignmentProperty);
        set => SetValue(TitleAlignmentProperty, value);
    }

    public bool ShowMinimize
    {
        get => (bool)GetValue(ShowMinimizeProperty);
        set => SetValue(ShowMinimizeProperty, value);
    }

    public bool ShowMaximize
    {
        get => (bool)GetValue(ShowMaximizeProperty);
        set => SetValue(ShowMaximizeProperty, value);
    }

    public bool ShowClose
    {
        get => (bool)GetValue(ShowCloseProperty);
        set => SetValue(ShowCloseProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachHostWindow();

        if (GetTemplateChild("PART_Minimize") is Button min)
            min.Click += (_, _) =>
            {
                var w = Window.GetWindow(this);
                if (w is not null) SystemCommands.MinimizeWindow(w);
            };

        _maximizeButton = GetTemplateChild("PART_Maximize") as Button;
        if (_maximizeButton is not null)
            _maximizeButton.Click += (_, _) => ToggleMaximize();

        if (GetTemplateChild("PART_Close") is Button close)
            close.Click += (_, _) =>
            {
                var w = Window.GetWindow(this);
                if (w is not null) SystemCommands.CloseWindow(w);
            };

        MouseLeftButtonDown += OnDrag;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SyncMaximizeIcon();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => AttachHostWindow();

    private void OnUnloaded(object sender, RoutedEventArgs e) => DetachHostWindow();

    private void AttachHostWindow()
    {
        DetachHostWindow();
        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is null) return;
        _hostWindow.StateChanged += OnHostStateChanged;
        SyncMaximizeIcon();
    }

    private void DetachHostWindow()
    {
        if (_hostWindow is not null)
            _hostWindow.StateChanged -= OnHostStateChanged;
        _hostWindow = null;
    }

    private void OnHostStateChanged(object? sender, EventArgs e) => SyncMaximizeIcon();

    private void ToggleMaximize()
    {
        var w = Window.GetWindow(this);
        if (w is null) return;
        if (w.WindowState == WindowState.Maximized)
            SystemCommands.RestoreWindow(w);
        else
            SystemCommands.MaximizeWindow(w);
        SyncMaximizeIcon();
    }

    private void SyncMaximizeIcon()
    {
        if (_maximizeButton is null) return;
        var maximized = (_hostWindow ?? Window.GetWindow(this))?.WindowState == WindowState.Maximized;
        _maximizeButton.Icon = new SymbolIcon(maximized ? Symbol.WindowRestore : Symbol.WindowMaximize)
        {
            FontSize = 12
        };
        _maximizeButton.ToolTip = maximized ? "还原" : "最大化";
    }

    private void OnDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject src &&
            (FindAncestor<System.Windows.Controls.Primitives.ButtonBase>(src) is not null ||
             FindAncestor<System.Windows.Controls.Primitives.TextBoxBase>(src) is not null ||
             FindAncestor<System.Windows.Controls.Primitives.Selector>(src) is not null))
            return;

        if (e.ClickCount == 2 && ShowMaximize)
        {
            ToggleMaximize();
            return;
        }

        if (e.LeftButton == MouseButtonState.Pressed)
            Window.GetWindow(this)?.DragMove();
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : class
    {
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}
