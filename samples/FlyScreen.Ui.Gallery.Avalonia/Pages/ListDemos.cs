using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using FlyScreen.Ui.Gallery.Avalonia.Demo;
using FlyScreen.Ui.Icons;
using FlyScreen.Ui.Typography;
using Fui = FlyScreen.Ui.Avalonia.Controls;
using AvaApp = Avalonia.Application;

namespace FlyScreen.Ui.Gallery.Avalonia.Pages;

/// <summary>「列表」分类，内容与 WPF SimpleDemoPages 的 ListBox / ListView / GridView / DataGrid / TreeGrid / TreeView 一致。</summary>
internal static class ListDemos
{
    public static Control ListBox()
    {
        var names = Enumerable.Range(1, 12).Select(i => $"Item {i:00}").ToArray();
        var list = new Fui.ListBox
        {
            Width = 240,
            Height = 280,
            ItemsSource = names,
            SelectionMode = SelectionMode.Multiple
        };
        var small = new Fui.ListBox
        {
            Width = 240,
            Height = 280,
            Margin = new Thickness(16, 0, 0, 0),
            ItemsSource = names,
            Size = FlyScreen.Ui.Controls.ListBoxSize.Small,
            SelectionMode = SelectionMode.Multiple
        };

        return DemoUi.Build(
            DemoUi.Row(0, list, small),
            list,
            [("SelectionMode", "选择")],
            DemoUi.Stack(
                DemoUi.Hint("SelectionMode=Multiple 时自动显示项前复选框，并与行选中联动。"),
                DemoUi.Hint("右侧为 FlyListBox.Small。", 8)),
            () => $"""
                  <ui:ListBox SelectionMode="{list.SelectionMode}"
                              Width="240" Height="280"/>
                  """,
            () => """
                  var list = new ListBox { ItemsSource = names, SelectionMode = SelectionMode.Multiple };
                  """);
    }

    public static Control ListView()
    {
        var data = Enumerable.Range(1, 20).Select(i => new ListRow(
            i, $"Name{i:00}", i % 2 == 0 ? "HandyControl style" : "Card row")).ToArray();

        var list = new Fui.ListView
        {
            Width = 520,
            Height = 360,
            ItemsSource = data,
            SelectionMode = SelectionMode.Multiple
        };
        AddColumns(list, ("Index", 80, "Index"), ("Name", 140, "Name"), ("Remark", 220, "Remark"));

        var small = new Fui.ListView
        {
            Width = 520,
            Height = 180,
            Margin = new Thickness(0, 16, 0, 0),
            ItemsSource = data,
            SelectionMode = SelectionMode.Multiple
        };
        AddColumns(small, ("Index", 80, "Index"), ("Name", 140, "Name"), ("Remark", 220, "Remark"));
        if (AvaApp.Current?.TryGetResource("FlyListView.Small", out var theme) == true && theme is ControlTheme smallTheme)
            small.Theme = smallTheme;

        return DemoUi.Build(
            DemoUi.Stack(list, small),
            list,
            [("SelectionMode", "选择")],
            DemoUi.Hint("SelectionMode=Multiple 时行首自动显示选择复选框；下方 Small。"),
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

    public static Control GridView()
    {
        var items = Enumerable.Range(1, 24).Select(i => new PersonRow(
            $"Name{i:00}",
            $"Last{i:00}",
            i % 2 == 0 ? "Engineer" : "Designer",
            $"{1980 + (i % 40)}",
            i % 3 == 0 ? "UI" : "Data")).ToArray();

        var list = new Fui.ListView
        {
            Width = 560,
            Height = 360,
            ItemsSource = items,
            SelectionMode = SelectionMode.Multiple
        };
        AddColumns(list, ("First", 100, "First"), ("Last", 120, "Last"), ("Title", 160, "Title"),
            ("Year", 100, "Year"), ("Field", 120, "Field"));

        return DemoUi.Build(
            list,
            list,
            [("SelectionMode", "选择")],
            DemoUi.Hint("HandyControl：GridView 挂在 ListView 上；SelectionMode=Multiple 显示行首复选框。"),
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

    public static Control DataGrid()
    {
        var rows = Enumerable.Range(1, 24).Select(i => new DemoRow(
            $"控件{i:00}",
            i % 2 == 0 ? "列表" : "基础",
            i % 3 == 0 ? "Data" : "Input",
            i % 4 == 0 ? "Stable" : "Preview",
            (i * 13) % 100)).ToArray();

        var grid = new Fui.DataGrid
        {
            Width = 640,
            Height = 360,
            ItemsSource = rows,
            ShowRowNumber = true,
            SelectionMode = SelectionMode.Multiple
        };
        grid.Columns.Add(new Fui.DataGridColumnDef { Header = "控件", Binding = nameof(DemoRow.Name), Width = 110 });
        grid.Columns.Add(new Fui.DataGridColumnDef { Header = "分类", Binding = nameof(DemoRow.Category), Width = 90 });
        grid.Columns.Add(new Fui.DataGridColumnDef { Header = "分组", Binding = nameof(DemoRow.Group), Width = 100 });
        grid.Columns.Add(new Fui.DataGridColumnDef { Header = "阶段", Binding = nameof(DemoRow.Stage), Width = 90 });
        grid.Columns.Add(new Fui.DataGridColumnDef { Header = "进度", Binding = nameof(DemoRow.Score), Width = 70 });

        return DemoUi.Build(
            grid,
            grid,
            [("ShowRowNumber", "表格"), ("SelectionMode", "选择")],
            DemoUi.Hint("SelectionMode=Multiple 时行首自动显示选择复选框，与行选中联动。"),
            () => $"""
                  <ui:DataGrid ShowRowNumber="{grid.ShowRowNumber}"
                               SelectionMode="{grid.SelectionMode}"/>
                  """,
            () => """
                  grid.SelectionMode = SelectionMode.Multiple;
                  """);
    }

    public static Control TreeGrid()
    {
        var tree = new Fui.TreeGrid { Width = 680, Height = 360 };
        tree.Headers!.Add(new Fui.TreeGridHeader { Title = "类型", Group = "type", Width = 120 });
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
            DemoUi.Hint("HC 无 TreeGrid；视觉对标 HC 卡片行（圆角/项间距）。"),
            () => """
                  <ui:TreeGrid>
                    <ui:TreeGridItem Header="Root" IsExpanded="True"/>
                  </ui:TreeGrid>
                  """,
            () => """var tree = new TreeGrid();""");
    }

    public static Control TreeView()
    {
        var tree = new Fui.TreeView { Width = 280, Height = 280 };
        var root = new Fui.TreeViewItem { Header = "控件", Icon = DemoUi.Icon(Symbol.Home), IsExpanded = true };
        root.Items.Add(new Fui.TreeViewItem { Header = "Button", Icon = DemoUi.Icon(Symbol.Home) });
        root.Items.Add(new Fui.TreeViewItem { Header = "ProgressBar", Icon = DemoUi.Icon(Symbol.Settings) });
        var child = new Fui.TreeViewItem { Header = "列表", IsExpanded = true };
        child.Items.Add(new Fui.TreeViewItem { Header = "ListView" });
        child.Items.Add(new Fui.TreeViewItem { Header = "DataGrid" });
        root.Items.Add(child);
        tree.Items.Add(root);

        var small = new Fui.TreeView { Width = 280, Height = 160, Margin = new Thickness(0, 16, 0, 0) };
        if (AvaApp.Current?.TryGetResource("FlyTreeView.Small", out var theme) == true && theme is ControlTheme smallTheme)
            small.Theme = smallTheme;
        var sRoot = new Fui.TreeViewItem { Header = "Small", IsExpanded = true };
        sRoot.Items.Add(new Fui.TreeViewItem { Header = "Item A" });
        sRoot.Items.Add(new Fui.TreeViewItem { Header = "Item B" });
        small.Items.Add(sRoot);

        return DemoUi.Build(
            DemoUi.Stack(tree, small),
            DemoUi.Hint("严格 HandyControl TreeView：层级缩进、展开箭头、Accent 选中；下方 Small。Icon 为本地扩展。"),
            () => """
                  <ui:TreeView>
                    <ui:TreeViewItem Header="控件" IsExpanded="True"/>
                  </ui:TreeView>
                  """,
            () => """var tree = new TreeView();""");
    }

    public static Control VirtualizingWrapPanel()
    {
        var palette = new[]
        {
            ("#3B82F6", "Blue"), ("#10B981", "Green"), ("#F59E0B", "Amber"),
            ("#EF4444", "Red"), ("#8B5CF6", "Violet"), ("#06B6D4", "Cyan"),
            ("#EC4899", "Pink"), ("#84CC16", "Lime")
        };
        var items = Enumerable.Range(1, 80)
            .Select(i =>
            {
                var (hex, name) = palette[(i - 1) % palette.Length];
                return new WrapDemoItem($"#{i:00}", name, hex);
            })
            .ToArray();

        var list = new Fui.ListBox
        {
            Width = 360,
            Height = 260,
            ItemsSource = items,
            ItemsPanel = new FuncTemplate<Panel?>(() => new Fui.VirtualizingWrapPanel { ItemWidth = 84, ItemHeight = 56 }),
            ItemTemplate = new FuncDataTemplate<WrapDemoItem>((item, _) => new Border
            {
                Margin = new Thickness(4),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6),
                Background = SolidColorBrush.Parse(item?.ColorHex ?? "#4682B4"),
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new Fui.TextBlock { Text = item?.Id, FontTypography = FontTypography.BodyStrong, Foreground = Brushes.White },
                        new Fui.TextBlock
                        {
                            Text = item?.Label,
                            FontTypography = FontTypography.Caption,
                            Foreground = new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF))
                        }
                    }
                }
            })
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);

        return DemoUi.Build(
            list,
            DemoUi.Stack(
                DemoUi.Hint("作 ListBox/ItemsControl 的 ItemsPanel：固定单元换行，滚动只生成可视项。"),
                DemoUi.Hint("演示 80 个色块。", 8)),
            () => """
                  <ui:ListBox ItemsSource="{Binding}">
                    <ui:ListBox.ItemsPanel>
                      <ItemsPanelTemplate>
                        <ui:VirtualizingWrapPanel ItemWidth="84" ItemHeight="56"/>
                      </ItemsPanelTemplate>
                    </ui:ListBox.ItemsPanel>
                  </ui:ListBox>
                  """,
            () => """
                  var list = new ListBox { ItemsSource = items };
                  list.ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingWrapPanel { ItemWidth = 84, ItemHeight = 56 });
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

    private sealed record WrapDemoItem(string Id, string Label, string ColorHex);
}
