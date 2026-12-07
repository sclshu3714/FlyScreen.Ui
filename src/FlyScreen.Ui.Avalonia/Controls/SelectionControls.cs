using Avalonia;
using FlyScreen.Ui.Contracts;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>开关，对标 WPF ToggleSwitch。</summary>
public class ToggleSwitch : global::Avalonia.Controls.ToggleSwitch
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.ToggleSwitch);
}

/// <summary>复选框，对标 WPF CheckBox。</summary>
public class CheckBox : global::Avalonia.Controls.CheckBox
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.CheckBox);

    public CheckBox()
    {
        MinHeight = 32;
    }
}

/// <summary>带圆角外观的下拉框。</summary>
public class ComboBox : global::Avalonia.Controls.ComboBox
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.ComboBox);

    public ComboBox()
    {
        MinHeight = 32;
        CornerRadius = new CornerRadius(6);
    }

    protected override global::Avalonia.Controls.Control CreateContainerForItemOverride(
        object? item,
        int index,
        object? recycleKey) => new ComboBoxItem();
}

/// <summary>带可选图标的下拉项。</summary>
public class ComboBoxItem : global::Avalonia.Controls.ComboBoxItem, IIconControl
{
    protected override Type StyleKeyOverride => typeof(global::Avalonia.Controls.ComboBoxItem);

    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<ComboBoxItem, object?>(nameof(Icon));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }
}

// CalendarDatePicker / TimePicker：见 DateTimePickers.cs（一体壳 + 校验，与 WPF/Maui 对齐）
