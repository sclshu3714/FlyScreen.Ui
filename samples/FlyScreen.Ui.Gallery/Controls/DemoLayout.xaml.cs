using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Appearance;
using FlyScreen.Ui.Docking;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Controls;

public partial class DemoLayout : UserControl
{
    private readonly ContentPresenter _propertiesHost = new();
    private string _xaml = string.Empty;
    private string _csharp = string.Empty;
    private bool _showXaml = true;

    private Fui.Button? _xamlTab;
    private Fui.Button? _csharpTab;
    private Fui.TextBox? _codeBox;

    private Fui.DockPane? _propertiesPane;
    private Fui.DockPane? _codePane;

    public DemoLayout()
    {
        InitializeComponent();
        BuildPanes();
    }

    public static readonly DependencyProperty PreviewProperty =
        DependencyProperty.Register(nameof(Preview), typeof(object), typeof(DemoLayout),
            new PropertyMetadata(null, (d, e) => ((DemoLayout)d).PreviewHost.Content = e.NewValue));

    public static readonly DependencyProperty PropertiesProperty =
        DependencyProperty.Register(nameof(Properties), typeof(object), typeof(DemoLayout),
            new PropertyMetadata(null, (d, e) => ((DemoLayout)d)._propertiesHost.Content = e.NewValue));

    public static readonly DependencyProperty SampleXamlProperty =
        DependencyProperty.Register(nameof(SampleXaml), typeof(string), typeof(DemoLayout),
            new PropertyMetadata(string.Empty, (d, e) =>
            {
                var layout = (DemoLayout)d;
                layout._xaml = e.NewValue as string ?? string.Empty;
                layout.RefreshCode();
            }));

    public static readonly DependencyProperty SampleCsharpProperty =
        DependencyProperty.Register(nameof(SampleCsharp), typeof(string), typeof(DemoLayout),
            new PropertyMetadata(string.Empty, (d, e) =>
            {
                var layout = (DemoLayout)d;
                layout._csharp = e.NewValue as string ?? string.Empty;
                layout.RefreshCode();
            }));

    public object? Preview
    {
        get => GetValue(PreviewProperty);
        set => SetValue(PreviewProperty, value);
    }

    public object? Properties
    {
        get => GetValue(PropertiesProperty);
        set => SetValue(PropertiesProperty, value);
    }

    public string SampleXaml
    {
        get => (string)GetValue(SampleXamlProperty);
        set => SetValue(SampleXamlProperty, value);
    }

    public string SampleCsharp
    {
        get => (string)GetValue(SampleCsharpProperty);
        set => SetValue(SampleCsharpProperty, value);
    }

    private void BuildPanes()
    {
        _propertiesPane = new Fui.DockPane
        {
            Title = "属性",
            Side = DockSide.Right,
            Size = 300,
            IsActive = true,
            CanClose = false,
            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(12, 4, 12, 12),
                Content = _propertiesHost
            }
        };
        Dock.AddPane(_propertiesPane);

        _codePane = new Fui.DockPane
        {
            Title = "示例代码",
            Side = DockSide.Bottom,
            Size = 190,
            IsActive = true,
            CanClose = false,
            Content = BuildCodePanel()
        };
        Dock.AddPane(_codePane);
    }

    private FrameworkElement BuildCodePanel()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var tabs = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(10, 4, 10, 6)
        };
        _xamlTab = new Fui.Button
        {
            Content = "XAML",
            Appearance = ControlAppearance.Secondary,
            Padding = new Thickness(12, 4, 12, 4),
            Margin = new Thickness(0, 0, 8, 0)
        };
        _xamlTab.Click += (_, _) => SelectTab(true);
        _csharpTab = new Fui.Button
        {
            Content = "C#",
            Appearance = ControlAppearance.Transparent,
            Padding = new Thickness(12, 4, 12, 4)
        };
        _csharpTab.Click += (_, _) => SelectTab(false);
        tabs.Children.Add(_xamlTab);
        tabs.Children.Add(_csharpTab);
        Grid.SetRow(tabs, 0);
        root.Children.Add(tabs);

        _codeBox = new Fui.TextBox
        {
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            FontFamily = new FontFamily("Consolas"),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            MinHeight = 100,
            Margin = new Thickness(10, 0, 10, 8)
        };
        Grid.SetRow(_codeBox, 1);
        root.Children.Add(_codeBox);
        return root;
    }

    private void SelectTab(bool showXaml)
    {
        _showXaml = showXaml;
        if (_xamlTab is not null)
            _xamlTab.Appearance = showXaml ? ControlAppearance.Secondary : ControlAppearance.Transparent;
        if (_csharpTab is not null)
            _csharpTab.Appearance = showXaml ? ControlAppearance.Transparent : ControlAppearance.Secondary;
        RefreshCode();
    }

    private void RefreshCode()
    {
        if (_codeBox is not null)
            _codeBox.Text = _showXaml ? _xaml : _csharp;
    }
}
