using FlyScreen.Ui.Appearance;

namespace FlyScreen.Ui.Maui.Controls;

/// <summary>
/// 基础窗体页：继承 <see cref="FluentWindow"/>（主题壁纸/材质状态），内置 <see cref="TitleBar"/>，
/// 支持标题左/中对齐与左右自定义控件区。系统 Min/Max/Close 经 TitleBar 事件交给宿主 Window。
/// </summary>
public class FlyWindow : FluentWindow
{
    public static readonly BindableProperty TitleIconProperty =
        BindableProperty.Create(nameof(TitleIcon), typeof(object), typeof(FlyWindow), propertyChanged: OnTitleBarChanged);
    public static readonly BindableProperty LeftContentProperty =
        BindableProperty.Create(nameof(LeftContent), typeof(object), typeof(FlyWindow), propertyChanged: OnTitleBarChanged);
    public static readonly BindableProperty RightContentProperty =
        BindableProperty.Create(nameof(RightContent), typeof(object), typeof(FlyWindow), propertyChanged: OnTitleBarChanged);
    public static readonly BindableProperty TitleAlignmentProperty =
        BindableProperty.Create(nameof(TitleAlignment), typeof(TitleAlignment), typeof(FlyWindow),
            TitleAlignment.Left, propertyChanged: OnTitleBarChanged);
    public static readonly BindableProperty ShowMinimizeProperty =
        BindableProperty.Create(nameof(ShowMinimize), typeof(bool), typeof(FlyWindow), true, propertyChanged: OnTitleBarChanged);
    public static readonly BindableProperty ShowMaximizeProperty =
        BindableProperty.Create(nameof(ShowMaximize), typeof(bool), typeof(FlyWindow), true, propertyChanged: OnTitleBarChanged);
    public static readonly BindableProperty ShowCloseProperty =
        BindableProperty.Create(nameof(ShowClose), typeof(bool), typeof(FlyWindow), true, propertyChanged: OnTitleBarChanged);
    public static readonly BindableProperty TitleBarHeightProperty =
        BindableProperty.Create(nameof(TitleBarHeight), typeof(double), typeof(FlyWindow), 40d, propertyChanged: OnTitleBarChanged);

    private readonly TitleBar _titleBar = new();
    private readonly ClientAreaBorder _clientArea = new();
    private readonly Grid _shell = new();
    private object? _pageBody;
    private bool _ready;

    public FlyWindow()
    {
        _shell.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        _shell.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        _shell.Add(_titleBar, 0, 0);
        _shell.Add(_clientArea, 0, 1);
        _ready = true;
        base.Content = _shell;
        SyncTitleBar();
    }

    /// <summary>标题栏图标。</summary>
    public object? TitleIcon { get => GetValue(TitleIconProperty); set => SetValue(TitleIconProperty, value); }
    public object? LeftContent { get => GetValue(LeftContentProperty); set => SetValue(LeftContentProperty, value); }
    public object? RightContent { get => GetValue(RightContentProperty); set => SetValue(RightContentProperty, value); }
    public TitleAlignment TitleAlignment
    {
        get => (TitleAlignment)GetValue(TitleAlignmentProperty);
        set => SetValue(TitleAlignmentProperty, value);
    }
    public bool ShowMinimize { get => (bool)GetValue(ShowMinimizeProperty); set => SetValue(ShowMinimizeProperty, value); }
    public bool ShowMaximize { get => (bool)GetValue(ShowMaximizeProperty); set => SetValue(ShowMaximizeProperty, value); }
    public bool ShowClose { get => (bool)GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }
    public double TitleBarHeight { get => (double)GetValue(TitleBarHeightProperty); set => SetValue(TitleBarHeightProperty, value); }
    public TitleBar TitleBar => _titleBar;
    public ClientAreaBorder ClientArea => _clientArea;

    public new object? Content
    {
        get => _pageBody;
        set
        {
            _pageBody = value;
            _clientArea.Content = FlyVisuals.ToView(value);
        }
    }

    private static void OnTitleBarChanged(BindableObject b, object o, object n) => ((FlyWindow)b).SyncTitleBar();

    private void SyncTitleBar()
    {
        if (!_ready) return;
        _titleBar.Title = Title ?? string.Empty;
        _titleBar.Icon = TitleIcon;
        _titleBar.LeftContent = LeftContent;
        _titleBar.RightContent = RightContent;
        _titleBar.TitleAlignment = TitleAlignment;
        _titleBar.ShowMinimize = ShowMinimize;
        _titleBar.ShowMaximize = ShowMaximize;
        _titleBar.ShowClose = ShowClose;
        _titleBar.HeightRequest = TitleBarHeight;
    }

    protected override void OnPropertyChanged(string propertyName)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(Title))
            _titleBar.Title = Title ?? string.Empty;
    }
}
