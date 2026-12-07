using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlyScreen.Ui.Controls;

/// <summary>TabView 页签项：圆角顶条 + 可选 Icon + Header + 关闭（位置/模式由父级 TabView 控制）。</summary>
[TemplatePart(Name = "PART_CloseButton", Type = typeof(System.Windows.Controls.Button))]
[TemplatePart(Name = "PART_ActiveIndicator", Type = typeof(Border))]
[TemplatePart(Name = "PART_TabContent", Type = typeof(FrameworkElement))]
public class TabViewItem : System.Windows.Controls.TabItem
{
    private System.Windows.Controls.Button? _closeButton;
    private Border? _activeIndicator;
    private FrameworkElement? _tabContent;

    static TabViewItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TabViewItem),
            new FrameworkPropertyMetadata(typeof(TabViewItem)));
    }

    public static readonly DependencyProperty IsClosableProperty =
        DependencyProperty.Register(nameof(IsClosable), typeof(bool), typeof(TabViewItem),
            new PropertyMetadata(true, OnCloseChromeChanged));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(object), typeof(TabViewItem));

    public bool IsClosable
    {
        get => (bool)GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public event RoutedEventHandler? CloseRequested;

    public override void OnApplyTemplate()
    {
        if (_closeButton is not null)
            _closeButton.Click -= OnCloseButtonClick;

        base.OnApplyTemplate();

        _closeButton = GetTemplateChild("PART_CloseButton") as System.Windows.Controls.Button;
        _activeIndicator = GetTemplateChild("PART_ActiveIndicator") as Border;
        _tabContent = GetTemplateChild("PART_TabContent") as FrameworkElement;
        if (_closeButton is not null)
            _closeButton.Click += OnCloseButtonClick;

        UpdateCloseChrome();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsSelectedProperty || e.Property == IsMouseOverProperty || e.Property == IsClosableProperty)
            UpdateCloseChrome();
    }

    internal void UpdateCloseChrome()
    {
        var owner = FindOwner();
        var mode = owner?.CloseButtonOverlayMode ?? TabViewCloseButtonOverlayMode.Auto;
        var position = owner?.CloseButtonPosition ?? TabViewCloseButtonPosition.Right;
        var indicator = owner?.ActiveIndicatorPlacement ?? TabViewActiveIndicatorPlacement.Top;

        if (_closeButton is not null)
        {
            var show = IsClosable && mode switch
            {
                TabViewCloseButtonOverlayMode.OnPointerOver => IsSelected || IsMouseOver,
                _ => true
            };
            _closeButton.Visibility = show ? Visibility.Visible : Visibility.Collapsed;

            if (position == TabViewCloseButtonPosition.Left)
            {
                DockPanel.SetDock(_closeButton, Dock.Left);
                _closeButton.Margin = new Thickness(0, 0, 8, 0);
            }
            else
            {
                DockPanel.SetDock(_closeButton, Dock.Right);
                _closeButton.Margin = new Thickness(8, 0, 0, 0);
            }
        }

        if (_activeIndicator is not null)
        {
            if (indicator == TabViewActiveIndicatorPlacement.Bottom)
            {
                _activeIndicator.VerticalAlignment = VerticalAlignment.Bottom;
                _activeIndicator.CornerRadius = new CornerRadius(0);
            }
            else
            {
                _activeIndicator.VerticalAlignment = VerticalAlignment.Top;
                _activeIndicator.CornerRadius = new CornerRadius(6, 6, 0, 0);
            }
        }

        if (_tabContent is not null)
        {
            // 左右保留页签内边距，上下为指示条留空
            _tabContent.Margin = indicator == TabViewActiveIndicatorPlacement.Bottom
                ? new Thickness(10, 0, 6, 2)
                : new Thickness(10, 2, 6, 0);
        }
    }

    private TabView? FindOwner()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is TabView tabView)
                return tabView;
            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }
        return ItemsControl.ItemsControlFromItemContainer(this) as TabView;
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (IsClosable)
            CloseRequested?.Invoke(this, new RoutedEventArgs());
    }

    private static void OnCloseChromeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((TabViewItem)d).UpdateCloseChrome();
}
