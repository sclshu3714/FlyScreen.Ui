using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using FlyScreen.Ui.Appearance;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 基础窗体：继承 <see cref="FluentWindow"/>（无边框、主题壁纸/材质、缩放等窗口能力），
/// 内置 <see cref="TitleBar"/>，支持标题左/中对齐与左右自定义控件区。
/// </summary>
public class FlyWindow : FluentWindow
{
    private readonly TitleBar _titleBar = new();
    private readonly ClientAreaBorder _clientArea = new();
    private readonly ContentPresenter _body = new();
    private readonly DockPanel _shell = new();

    static FlyWindow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(FlyWindow),
            new FrameworkPropertyMetadata(typeof(FlyWindow)));
    }

    public FlyWindow()
    {
        _titleBar.SetBinding(TitleBar.TitleProperty, new Binding(nameof(Title))
        {
            Source = this,
            Mode = BindingMode.OneWay
        });

        _clientArea.Child = _body;
        DockPanel.SetDock(_titleBar, Dock.Top);
        _shell.LastChildFill = true;
        _shell.Children.Add(_titleBar);
        _shell.Children.Add(_clientArea);
    }

    public static readonly DependencyProperty TitleIconProperty =
        DependencyProperty.Register(nameof(TitleIcon), typeof(object), typeof(FlyWindow),
            new PropertyMetadata(null, (d, e) => ((FlyWindow)d)._titleBar.Icon = e.NewValue));

    public static readonly DependencyProperty LeftContentProperty =
        DependencyProperty.Register(nameof(LeftContent), typeof(object), typeof(FlyWindow),
            new PropertyMetadata(null, (d, e) => ((FlyWindow)d)._titleBar.LeftContent = e.NewValue));

    public static readonly DependencyProperty RightContentProperty =
        DependencyProperty.Register(nameof(RightContent), typeof(object), typeof(FlyWindow),
            new PropertyMetadata(null, (d, e) => ((FlyWindow)d)._titleBar.RightContent = e.NewValue));

    public static readonly DependencyProperty TitleAlignmentProperty =
        DependencyProperty.Register(nameof(TitleAlignment), typeof(TitleAlignment), typeof(FlyWindow),
            new PropertyMetadata(TitleAlignment.Left, (d, e) =>
                ((FlyWindow)d)._titleBar.TitleAlignment = (TitleAlignment)e.NewValue));

    public static readonly DependencyProperty ShowMinimizeProperty =
        DependencyProperty.Register(nameof(ShowMinimize), typeof(bool), typeof(FlyWindow),
            new PropertyMetadata(true, (d, e) => ((FlyWindow)d)._titleBar.ShowMinimize = (bool)e.NewValue));

    public static readonly DependencyProperty ShowMaximizeProperty =
        DependencyProperty.Register(nameof(ShowMaximize), typeof(bool), typeof(FlyWindow),
            new PropertyMetadata(true, (d, e) => ((FlyWindow)d)._titleBar.ShowMaximize = (bool)e.NewValue));

    public static readonly DependencyProperty ShowCloseProperty =
        DependencyProperty.Register(nameof(ShowClose), typeof(bool), typeof(FlyWindow),
            new PropertyMetadata(true, (d, e) => ((FlyWindow)d)._titleBar.ShowClose = (bool)e.NewValue));

    public static readonly DependencyProperty TitleBarHeightProperty =
        DependencyProperty.Register(nameof(TitleBarHeight), typeof(double), typeof(FlyWindow),
            new PropertyMetadata(40d, (d, e) => ((FlyWindow)d)._titleBar.Height = (double)e.NewValue));

    /// <summary>标题栏图标（与 <see cref="Window.Icon"/> 任务栏图标区分）。</summary>
    public object? TitleIcon
    {
        get => GetValue(TitleIconProperty);
        set => SetValue(TitleIconProperty, value);
    }

    /// <summary>标题栏左侧自定义控件区。</summary>
    public object? LeftContent
    {
        get => GetValue(LeftContentProperty);
        set => SetValue(LeftContentProperty, value);
    }

    /// <summary>标题栏右侧自定义控件区（系统按钮前）。</summary>
    public object? RightContent
    {
        get => GetValue(RightContentProperty);
        set => SetValue(RightContentProperty, value);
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

    public double TitleBarHeight
    {
        get => (double)GetValue(TitleBarHeightProperty);
        set => SetValue(TitleBarHeightProperty, value);
    }

    /// <summary>内置标题栏，便于细调。</summary>
    public TitleBar TitleBar => _titleBar;

    /// <summary>客户区容器。</summary>
    public ClientAreaBorder ClientArea => _clientArea;

    protected override object? PrepareContent(object? content)
    {
        if (ReferenceEquals(content, _shell))
            return _shell;

        _body.Content = content;
        return _shell;
    }
}
