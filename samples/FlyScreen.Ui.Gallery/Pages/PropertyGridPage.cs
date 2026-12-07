using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FlyScreen.Ui.Gallery.Demo;
using FlyScreen.Ui.PropertyGrid;
using Fui = global::FlyScreen.Ui.Controls;

namespace FlyScreen.Ui.Gallery.Pages;

/// <summary>PropertyGrid 演示：对标 HandyControl PropertyGridDemo。</summary>
[DemoPage("PropertyGrid", "基础", 105)]
public sealed class PropertyGridPage : DemoPageBase
{
    private readonly PropertyGridDemoModel _sample = new();
    private readonly PropertyGridDemoOptions _options = new();

    public PropertyGridPage()
    {
        var grid = new Fui.PropertyGrid
        {
            SelectedObject = _sample,
            Width = 500,
            MinHeight = 420,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            MinTitleWidth = 120,
            MaxTitleWidth = 200,
            ShowSortButton = true
        };

        _options.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(PropertyGridDemoOptions.ShowSortButton):
                    grid.ShowSortButton = _options.ShowSortButton;
                    break;
                case nameof(PropertyGridDemoOptions.MinTitleWidth):
                    grid.MinTitleWidth = _options.MinTitleWidth;
                    break;
                case nameof(PropertyGridDemoOptions.MaxTitleWidth):
                    grid.MaxTitleWidth = _options.MaxTitleWidth;
                    break;
                case nameof(PropertyGridDemoOptions.ViewMode):
                    grid.ViewMode = _options.ViewMode;
                    break;
            }
        };

        var mirror = new StackPanel { Width = 500, Margin = new Thickness(0, 16, 0, 0) };
        mirror.Children.Add(Mirror("String", () => _sample.String ?? ""));
        mirror.Children.Add(Mirror("Enum", () => _sample.Enum.ToString()));
        mirror.Children.Add(Mirror("Integer", () => _sample.Integer.ToString()));
        mirror.Children.Add(Mirror("Boolean", () => _sample.Boolean.ToString()));
        mirror.Children.Add(Mirror("HorizontalAlignment", () => _sample.HorizontalAlignment.ToString()));
        mirror.Children.Add(Mirror("VerticalAlignment", () => _sample.VerticalAlignment.ToString()));

        Content = DemoUi.Build(
            new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    grid,
                    mirror
                }
            },
            DemoUi.Props(_options,
                new PropertyDefinition(nameof(PropertyGridDemoOptions.ShowSortButton), "工具栏", "显示排序"),
                new PropertyDefinition(nameof(PropertyGridDemoOptions.ViewMode), "工具栏", "视图模式"),
                new PropertyDefinition(nameof(PropertyGridDemoOptions.MinTitleWidth), "布局", "最小标题宽"),
                new PropertyDefinition(nameof(PropertyGridDemoOptions.MaxTitleWidth), "布局", "最大标题宽")),
            () => """
                  <ui:PropertyGrid SelectedObject="{Binding DemoModel}"
                                   MinTitleWidth="120" MaxTitleWidth="200"
                                   ShowSortButton="True"/>
                  """,
            () => $$"""
                  var model = new PropertyGridDemoModel
                  {
                      String = "{{_sample.String}}",
                      Integer = {{_sample.Integer}},
                      Boolean = {{_sample.Boolean.ToString().ToLowerInvariant()}},
                      Enum = Gender.{{_sample.Enum}},
                      HorizontalAlignment = HorizontalAlignment.{{_sample.HorizontalAlignment}},
                      VerticalAlignment = VerticalAlignment.{{_sample.VerticalAlignment}}
                  };
                  var grid = new PropertyGrid { SelectedObject = model };
                  """);
    }

    private static FrameworkElement Mirror(string title, Func<string> value)
    {
        var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var label = new Fui.TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center };
        var box = new Fui.TextBox { Text = value(), IsReadOnly = true, Height = 32 };
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        timer.Tick += (_, _) =>
        {
            var t = value();
            if (box.Text != t) box.Text = t;
        };
        timer.Start();
        Grid.SetColumn(label, 0);
        Grid.SetColumn(box, 1);
        row.Children.Add(label);
        row.Children.Add(box);
        return row;
    }

    public sealed class PropertyGridDemoOptions : INotifyPropertyChanged
    {
        private bool _showSortButton = true;
        private double _minTitleWidth = 120;
        private double _maxTitleWidth = 200;
        private PropertyGridViewMode _viewMode = PropertyGridViewMode.Categorized;

        public bool ShowSortButton
        {
            get => _showSortButton;
            set { _showSortButton = value; OnChanged(nameof(ShowSortButton)); }
        }

        public PropertyGridViewMode ViewMode
        {
            get => _viewMode;
            set { _viewMode = value; OnChanged(nameof(ViewMode)); }
        }

        public double MinTitleWidth
        {
            get => _minTitleWidth;
            set { _minTitleWidth = value; OnChanged(nameof(MinTitleWidth)); }
        }

        public double MaxTitleWidth
        {
            get => _maxTitleWidth;
            set { _maxTitleWidth = value; OnChanged(nameof(MaxTitleWidth)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>对标 HandyControlDemo.PropertyGridDemoModel。</summary>
    public sealed class PropertyGridDemoModel : INotifyPropertyChanged
    {
        private string _string = "TestString";
        private int _integer = 98;
        private bool _boolean = true;
        private Gender _enum = Gender.Female;
        private HorizontalAlignment _horizontalAlignment = HorizontalAlignment.Left;
        private VerticalAlignment _verticalAlignment = VerticalAlignment.Stretch;
        private ImageSource? _imageSource;

        [Category("Category1")]
        public string String
        {
            get => _string;
            set { _string = value; OnChanged(nameof(String)); }
        }

        [Category("Category1")]
        public Gender Enum
        {
            get => _enum;
            set { _enum = value; OnChanged(nameof(Enum)); }
        }

        [Category("杂项")]
        public int Integer
        {
            get => _integer;
            set { _integer = value; OnChanged(nameof(Integer)); }
        }

        [Category("杂项")]
        public bool Boolean
        {
            get => _boolean;
            set { _boolean = value; OnChanged(nameof(Boolean)); }
        }

        [Category("杂项")]
        public HorizontalAlignment HorizontalAlignment
        {
            get => _horizontalAlignment;
            set { _horizontalAlignment = value; OnChanged(nameof(HorizontalAlignment)); }
        }

        [Category("杂项")]
        public VerticalAlignment VerticalAlignment
        {
            get => _verticalAlignment;
            set { _verticalAlignment = value; OnChanged(nameof(VerticalAlignment)); }
        }

        [Category("杂项")]
        public ImageSource? ImageSource
        {
            get => _imageSource;
            set { _imageSource = value; OnChanged(nameof(ImageSource)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public enum Gender
    {
        Male,
        Female
    }
}
