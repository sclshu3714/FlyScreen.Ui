using System.Windows;
using FlyScreen.Ui.PropertyGrid;

namespace FlyScreen.Ui.Controls;

/// <summary>
/// 可插拔属性编辑器基类（对标 HandyControl PropertyEditorBase）。
/// 通过 <see cref="EditorAttribute"/> 或继承 <see cref="PropertyResolver"/> 挂接。
/// </summary>
public abstract class PropertyEditorBase : DependencyObject
{
    public abstract FrameworkElement CreateElement(PropertyEntry entry);
}
