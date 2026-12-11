using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using FlyScreen.Ui.Appearance;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 基础窗体：继承 <see cref="FluentWindow"/>，内置 <see cref="TitleBar"/>，
/// 支持标题左/中对齐与左右自定义控件区，接入主题。
/// </summary>
public class FlyWindow : FluentWindow
{
    public static readonly StyledProperty<object?> TitleIconProperty =
        AvaloniaProperty.Register<FlyWindow, object?>(nameof(TitleIcon));
    public static readonly StyledProperty<object?> LeftContentProperty =
        AvaloniaProperty.Register<FlyWindow, object?>(nameof(LeftContent));
    public static readonly StyledProperty<object?> RightContentProperty =
        AvaloniaProperty.Register<FlyWindow, object?>(nameof(RightContent));
    public static readonly StyledProperty<TitleAlignment> TitleAlignmentProperty =
        AvaloniaProperty.Register<FlyWindow, TitleAlignment>(nameof(TitleAlignment));
    public static readonly StyledProperty<bool> ShowMinimizeProperty =
        AvaloniaProperty.Register<FlyWindow, bool>(nameof(ShowMinimize), true);
    public static readonly StyledProperty<bool> ShowMaximizeProperty =
        AvaloniaProperty.Register<FlyWindow, bool>(nameof(ShowMaximize), true);
    public static readonly StyledProperty<bool> ShowCloseProperty =
        AvaloniaProperty.Register<FlyWindow, bool>(nameof(ShowClose), true);
    public static readonly StyledProperty<double> TitleBarHeightProperty =
        AvaloniaProperty.Register<FlyWindow, double>(nameof(TitleBarHeight), 40);

    private readonly TitleBar _titleBar = new();
    private readonly ClientAreaBorder _clientArea = new();
    private readonly ContentControl _body = new();
    private readonly DockPanel _shell = new();
    private bool _syncing;

    public FlyWindow()
    {
        _clientArea.Child = _body;
        DockPanel.SetDock(_titleBar, Dock.Top);
        _shell.LastChildFill = true;
        _shell.Children.Add(_titleBar);
        _shell.Children.Add(_clientArea);
        PropertyChanged += OnFlyPropertyChanged;
    }

    /// <summary>标题栏图标（与窗口 Icon 区分）。</summary>
    public object? TitleIcon { get => GetValue(TitleIconProperty); set => SetValue(TitleIconProperty, value); }
    public object? LeftContent { get => GetValue(LeftContentProperty); set => SetValue(LeftContentProperty, value); }
    public object? RightContent { get => GetValue(RightContentProperty); set => SetValue(RightContentProperty, value); }
    public TitleAlignment TitleAlignment { get => GetValue(TitleAlignmentProperty); set => SetValue(TitleAlignmentProperty, value); }
    public bool ShowMinimize { get => GetValue(ShowMinimizeProperty); set => SetValue(ShowMinimizeProperty, value); }
    public bool ShowMaximize { get => GetValue(ShowMaximizeProperty); set => SetValue(ShowMaximizeProperty, value); }
    public bool ShowClose { get => GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }
    public double TitleBarHeight { get => GetValue(TitleBarHeightProperty); set => SetValue(TitleBarHeightProperty, value); }
    public TitleBar TitleBar => _titleBar;
    public ClientAreaBorder ClientArea => _clientArea;

    private void OnFlyPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TitleProperty)
            _titleBar.Title = Title ?? string.Empty;
        else if (e.Property == TitleIconProperty) _titleBar.Icon = TitleIcon;
        else if (e.Property == LeftContentProperty) _titleBar.LeftContent = LeftContent;
        else if (e.Property == RightContentProperty) _titleBar.RightContent = RightContent;
        else if (e.Property == TitleAlignmentProperty) _titleBar.TitleAlignment = TitleAlignment;
        else if (e.Property == ShowMinimizeProperty) _titleBar.ShowMinimize = ShowMinimize;
        else if (e.Property == ShowMaximizeProperty) _titleBar.ShowMaximize = ShowMaximize;
        else if (e.Property == ShowCloseProperty) _titleBar.ShowClose = ShowClose;
        else if (e.Property == TitleBarHeightProperty) _titleBar.Height = TitleBarHeight;
        else if (e.Property == ContentProperty && !_syncing)
        {
            var value = e.NewValue;
            if (ReferenceEquals(value, _shell))
                return;
            _body.Content = value;
            _syncing = true;
            Content = _shell;
            _syncing = false;
        }
    }
}
