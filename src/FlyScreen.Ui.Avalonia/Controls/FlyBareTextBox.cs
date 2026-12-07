using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace FlyScreen.Ui.Avalonia.Controls;

/// <summary>
/// 无铬 TextBox 主题：仅 TextPresenter，供 ButtonEdit / PathBreadcrumb 等一体壳内嵌，
/// 避免 Fluent 默认描边与外壳双重边框（堆叠感）。
/// </summary>
internal static class FlyBareTextBox
{
    public static ControlTheme CreateTheme() =>
        new(typeof(global::Avalonia.Controls.TextBox))
        {
            Setters =
            {
                new Setter(TemplatedControl.TemplateProperty,
                    new FuncControlTemplate<global::Avalonia.Controls.TextBox>((box, ns) =>
                    {
                        var presenter = new TextPresenter
                        {
                            Name = "PART_TextPresenter",
                            TextWrapping = TextWrapping.NoWrap
                        };
                        presenter[!TextPresenter.TextProperty] = box[!global::Avalonia.Controls.TextBox.TextProperty];
                        presenter[!TextPresenter.CaretIndexProperty] = box[!global::Avalonia.Controls.TextBox.CaretIndexProperty];
                        presenter[!TextPresenter.SelectionStartProperty] = box[!global::Avalonia.Controls.TextBox.SelectionStartProperty];
                        presenter[!TextPresenter.SelectionEndProperty] = box[!global::Avalonia.Controls.TextBox.SelectionEndProperty];
                        presenter[!TextPresenter.CaretBrushProperty] = box[!global::Avalonia.Controls.TextBox.CaretBrushProperty];
                        presenter[!TextPresenter.SelectionBrushProperty] = box[!global::Avalonia.Controls.TextBox.SelectionBrushProperty];
                        presenter[!TextPresenter.PasswordCharProperty] = box[!global::Avalonia.Controls.TextBox.PasswordCharProperty];
                        ns.Register(presenter.Name!, presenter);
                        return new ScrollViewer
                        {
                            Focusable = false,
                            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                            VerticalContentAlignment = VerticalAlignment.Center,
                            Content = presenter
                        };
                    }))
            }
        };

    /// <summary>配置为壳内无铬输入（透明底、无边、零内边距）。</summary>
    public static global::Avalonia.Controls.TextBox Configure(global::Avalonia.Controls.TextBox box)
    {
        box.BorderThickness = new Thickness(0);
        box.Background = Brushes.Transparent;
        box.Padding = new Thickness(0);
        box.MinHeight = 0;
        box.VerticalContentAlignment = VerticalAlignment.Center;
        box.VerticalAlignment = VerticalAlignment.Stretch;
        box.Theme = CreateTheme();
        return box;
    }
}
