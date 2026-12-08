using System.Collections;
using FlyScreen.Ui.Gallery.Maui.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Microsoft.Maui.Controls.Shapes;
using Fui = FlyScreen.Ui.Maui.Controls;

namespace FlyScreen.Ui.Gallery.Maui.Pages;

/// <summary>「列表」分类，内容与 WPF SimpleDemoPages 的 ListBox / ListView / GridView / DataGrid / TreeGrid / TreeView 一致。</summary>
internal static class ListDemos
{
    public static View ListBox()
    {
        var names = Enumerable.Range(1, 12).Select(i => $"Item {i:00}").ToArray();
        var list = new Fui.ListBox
        {
            WidthRequest = 240,
            HeightRequest = 280,
            ItemsSource = names,
            SelectionMode = SelectionMode.Multiple
        };
        var small = new Fui.ListBox
        {
            WidthRequest = 240,
            HeightRequest = 280,
            ItemsSource = names,
            Size = FlyScreen.Ui.Controls.ListBoxSize.Small,
            SelectionMode = SelectionMode.Multiple
        };

        return DemoUi.Build(
            DemoUi.Row(16, list, small),
            list,
            [("SelectionMode", "选择")],
            DemoUi.Stack(
                DemoUi.Hint("SelectionMode=Multiple 时显示行首选择复选框。"),
                DemoUi.Hint("右侧为 FlyListBox.Small。", 8)),
            () => $"""
                  <ui:ListBox SelectionMode="{list.SelectionMode}"
                              WidthRequest="240" HeightRequest="280"/>
                  """,
            () => """
                  var list = new ListBox { ItemsSource = names, SelectionMode = SelectionMode.Multiple };
                  """);
    }

    public static View ListView()
    {
        var data = Enumerable.Range(1, 20).Select(i => new ListRow(
            i, $"Name{i:00}", i % 2 == 0 ? "HandyControl style" : "Card row")).ToArray();

        var list = new Fui.ListView
        {
            WidthRequest = 520,
            HeightRequest = 360,
            ItemsSource = data,
            SelectionMode = SelectionMode.Multiple
        };
        AddColumns(list, ("Index", 80, "Index"), ("Name", 140, "Name"), ("Remark", 220, "Remark"));

        var small = new Fui.ListView
        {
            WidthRequest = 520,
            HeightRequest = 180,
            Margin = new Thickness(0, 16, 0, 0),
            ItemsSource = data,
            Size = FlyScreen.Ui.Controls.ListBoxSize.Small,
            SelectionMode = SelectionMode.Multiple
        };
        AddColumns(small, ("Index", 80, "Index"), ("Name", 140, "Name"), ("Remark", 220, "Remark"));

        return DemoUi.Build(
            DemoUi.Stack(list, small),
            list,
            [("SelectionMode", "选择")],
            DemoUi.Hint("SelectionMode=Multiple 时显示行首全选复选框；下方 Small。"),
            () => $"""
                  <ui:ListView SelectionMode="{list.SelectionMode}">
                    <ui:ListView.Columns>
                      <ui:GridViewColumn Header="Index" Width="80" DisplayMember="Index"/>
                    </ui:ListView.Columns>
                  </ui:ListView>
                  """,
            () => """
                  var list = new ListView { ItemsSource = data, SelectionMode = SelectionMode.Multiple };
                  """);
    }

    public static View GridView()
    {
        var items = Enumerable.Range(1, 24).Select(i => new PersonRow(
            $"Name{i:00}",
            $"Last{i:00}",
            i % 2 == 0 ? "Engineer" : "Designer",
            $"{1980 + (i % 40)}",
            i % 3 == 0 ? "UI" : "Data")).ToArray();

        var list = new Fui.ListView
        {
            WidthRequest = 560,
            HeightRequest = 360,
            ItemsSource = items,
            SelectionMode = SelectionMode.Multiple
        };
        AddColumns(list, ("First", 100, "First"), ("Last", 120, "Last"), ("Title", 160, "Title"),
            ("Year", 100, "Year"), ("Field", 120, "Field"));

        return DemoUi.Build(
            list,
            list,
            [("SelectionMode", "选择")],
            DemoUi.Hint("HandyControl：GridView 挂在 ListView 上；SelectionMode=Multiple 显示行首全选复选框。"),
            () => $"""
                  <ui:ListView SelectionMode="{list.SelectionMode}">
                    <ui:ListView.Columns>
                      <ui:GridViewColumn .../>
                    </ui:ListView.Columns>
                  </ui:ListView>
                  """,
            () => """
                  var list = new ListView { ItemsSource = items, SelectionMode = SelectionMode.Multiple };
                  """);
    }

    public static View DataGrid()
    {
        var rows = Enumerable.Range(1, 24).Select(i => new DemoRow(
            $"控件{i:00}",
            i % 2 == 0 ? "列表" : "基础",
            i % 3 == 0 ? "Data" : "Input",
            i % 4 == 0 ? "Stable" : "Preview",
            (i * 13) % 100)).ToArray();

        var grid = new Fui.DataGrid
        {
            WidthRequest = 640,
            HeightRequest = 360,
            ShowRowNumber = true,
            SelectionMode = SelectionMode.Multiple,
            ItemsSource = rows
        };
        grid.Columns.Add(new Fui.DataGridColumn { Header = "控件", Binding = nameof(DemoRow.Name), Width = 110 });
        grid.Columns.Add(new Fui.DataGridColumn { Header = "分类", Binding = nameof(DemoRow.Category), Width = 90 });
        grid.Columns.Add(new Fui.DataGridColumn { Header = "分组", Binding = nameof(DemoRow.Group), Width = 100 });
        grid.Columns.Add(new Fui.DataGridColumn { Header = "阶段", Binding = nameof(DemoRow.Stage), Width = 90 });
        grid.Columns.Add(new Fui.DataGridColumn { Header = "进度", Binding = nameof(DemoRow.Score), Width = 70 });

        return DemoUi.Build(
            grid,
            grid,
            [("ShowRowNumber", "表格"), ("SelectionMode", "选择")],
            DemoUi.Hint("SelectionMode=Multiple 时显示行首全选复选框。"),
            () => $"""
                  <ui:DataGrid ShowRowNumber="{grid.ShowRowNumber}"
                               SelectionMode="{grid.SelectionMode}"/>
                  """,
            () => """
                  grid.SelectionMode = SelectionMode.Multiple;
                  """);
    }

    public static View TreeGrid()
    {
        var tree = new Fui.TreeGrid { WidthRequest = 680, HeightRequest = 360 };
        tree.Headers.Add(new Fui.TreeGridHeader { Title = "类型", Group = "type", Width = 120 });
        tree.Headers.Add(new Fui.TreeGridHeader { Title = "负责人", Group = "owner", Width = 120 });
        tree.Headers.Add(new Fui.TreeGridHeader { Title = "进度", Group = "progress", Width = 100 });
        tree.Headers.Add(new Fui.TreeGridHeader { Title = "状态", Group = "status", Width = 100 });

        static Hashtable V(string type, string owner, string progress, string status) => new()
        {
            ["type"] = type,
            ["owner"] = owner,
            ["progress"] = progress,
            ["status"] = status
        };

        var root = new Fui.TreeGridItem { Header = "FlyScreen.Ui", IsExpanded = true, Values = V("Solution", "Team", "80%", "Active") };
        var controls = new Fui.TreeGridItem { Header = "Controls", IsExpanded = true, Values = V("Folder", "UI", "60%", "WIP") };
        controls.Items.Add(new Fui.TreeGridItem { Header = "ListView", Values = V("Control", "A", "100%", "Done") });
        controls.Items.Add(new Fui.TreeGridItem { Header = "DataGrid", Values = V("Control", "A", "100%", "Done") });
        root.Items.Add(controls);
        var themes = new Fui.TreeGridItem { Header = "Themes", Values = V("Folder", "UI", "90%", "Active") };
        themes.Items.Add(new Fui.TreeGridItem { Header = "Light", Values = V("Theme", "C", "100%", "Done") });
        themes.Items.Add(new Fui.TreeGridItem { Header = "Dark", Values = V("Theme", "C", "100%", "Done") });
        root.Items.Add(themes);
        tree.Items.Add(root);

        return DemoUi.Build(
            tree,
            "HC 无 TreeGrid；视觉对标表头区分 + 行分割线。",
            () => """
                  <ui:TreeGrid>
                    <ui:TreeGridItem Header="Root" IsExpanded="True"/>
                  </ui:TreeGrid>
                  """,
            () => """var tree = new TreeGrid();""");
    }

    public static View TreeView()
    {
        var tree = new Fui.TreeView { WidthRequest = 280, HeightRequest = 280 };
        var root = new Fui.TreeViewItem { Header = "控件", Icon = Symbol.Home, IsExpanded = true };
        root.Items.Add(new Fui.TreeViewItem { Header = "Button", Icon = Symbol.Home });
        root.Items.Add(new Fui.TreeViewItem { Header = "ProgressBar", Icon = Symbol.Settings });
        var child = new Fui.TreeViewItem { Header = "列表", IsExpanded = true };
        child.Items.Add(new Fui.TreeViewItem { Header = "ListView" });
        child.Items.Add(new Fui.TreeViewItem { Header = "DataGrid" });
        root.Items.Add(child);
        tree.Items.Add(root);

        var small = new Fui.TreeView { WidthRequest = 280, HeightRequest = 160, Margin = new Thickness(0, 16, 0, 0), IsSmall = true };
        var sRoot = new Fui.TreeViewItem { Header = "Small", IsExpanded = true };
        sRoot.Items.Add(new Fui.TreeViewItem { Header = "Item A" });
        sRoot.Items.Add(new Fui.TreeViewItem { Header = "Item B" });
        small.Items.Add(sRoot);

        return DemoUi.Build(
            DemoUi.Stack(tree, small),
            "严格 HandyControl TreeView：层级缩进、展开、Accent 选中；下方 Small。Icon 为本地扩展。",
            () => """
                  <ui:TreeView>
                    <ui:TreeViewItem Header="控件" IsExpanded="True"/>
                  </ui:TreeView>
                  """,
            () => """var tree = new TreeView();""");
    }

    public static View VirtualizingWrapPanel()
    {
        var palette = new[]
        {
            ("#3B82F6", "Blue"), ("#10B981", "Green"), ("#F59E0B", "Amber"),
            ("#EF4444", "Red"), ("#8B5CF6", "Violet"), ("#06B6D4", "Cyan"),
            ("#EC4899", "Pink"), ("#84CC16", "Lime")
        };
        var panel = new Fui.VirtualizingWrapPanel { ItemWidth = 84, ItemHeight = 56 };
        for (var i = 1; i <= 80; i++)
        {
            var (hex, name) = palette[(i - 1) % palette.Length];
            panel.Children.Add(new Border
            {
                Margin = 4,
                Padding = new Thickness(8, 6),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                BackgroundColor = Color.FromArgb(hex),
                Content = new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Fui.TextBlock { Text = $"#{i:00}", FontTypography = FontTypography.BodyStrong, TextColor = Colors.White },
                        new Fui.TextBlock { Text = name, FontTypography = FontTypography.Caption, TextColor = Color.FromArgb("#CCFFFFFF") }
                    }
                }
            });
        }

        var host = DemoUi.Surface(new ScrollView { Content = panel, Padding = 4 }, 8);
        host.WidthRequest = 360;
        host.HeightRequest = 260;

        return DemoUi.Build(
            host,
            DemoUi.Stack(
                DemoUi.Hint("作 ListBox/ItemsControl 的 ItemsPanel：固定单元换行，滚动只生成可视项。"),
                DemoUi.Hint("演示 80 个色块；MAUI 端基于 FlexLayout 换行。", 8)),
            () => """
                  <ScrollView>
                    <ui:VirtualizingWrapPanel ItemWidth="84" ItemHeight="56">
                      <!-- items -->
                    </ui:VirtualizingWrapPanel>
                  </ScrollView>
                  """,
            () => """
                  var panel = new VirtualizingWrapPanel { ItemWidth = 84, ItemHeight = 56 };
                  foreach (var item in items) panel.Children.Add(CreateTile(item));
                  """);
    }

    private static void AddColumns(Fui.ListView list, params (string Header, double Width, string Member)[] columns)
    {
        foreach (var (header, width, member) in columns)
            list.Columns.Add(new Fui.GridViewColumn { Header = header, Width = width, DisplayMember = member });
    }

    private sealed record ListRow(int Index, string Name, string Remark);

    private sealed record PersonRow(string First, string Last, string Title, string Year, string Field);

    private sealed record DemoRow(string Name, string Category, string Group, string Stage, int Score);
}
