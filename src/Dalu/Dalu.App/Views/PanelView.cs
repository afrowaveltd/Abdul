using Faruq.ViewModels.FileSystem;
using Faruq.ViewModels.Panels;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dalu.App.Views;

public static class PanelView
{
    private const int ScrollMargin = 2;

    public static IRenderable Render(PanelViewModel panel, int visibleHeight)
    {
        var items = new List<IRenderable>();

        items.Add(RenderBreadcrumb(panel.Breadcrumb));

        var table = new Table()
            .Border(TableBorder.Square)
            .Expand();

        table.AddColumn("Name");
        table.AddColumn("Size");
        table.AddColumn("Date");
        table.AddColumn("Perm");

        var files = panel.Files.ToList();
        var scrollOffset = ComputeScrollOffset(panel, files, visibleHeight);
        var visibleFiles = files.Skip(scrollOffset).Take(visibleHeight).ToList();

        var selectedIndex = files.IndexOf(panel.Files.FirstOrDefault(f => f.IsSelected));

        for (var i = 0; i < visibleFiles.Count; i++)
        {
            var file = visibleFiles[i];
            var globalIndex = scrollOffset + i;
            var isSelected = globalIndex == selectedIndex;

            var icon = file.Icon;
            var name = file.IsDirectory
                ? $"{icon} [bold blue]{file.Name}/[/]"
                : $"{icon} {file.Name}";

            var size = file.IsDirectory ? "<DIR>" : file.DisplaySize;
            var date = file.Modified.LocalDateTime.ToString("yyyy-MM-dd HH:mm");
            var perm = FormatPermissions(file);

            if (isSelected)
            {
                name = $"[reverse]{name}[/]";
                size = $"[reverse]{size}[/]";
                date = $"[reverse]{date}[/]";
                perm = $"[reverse]{perm}[/]";
            }

            table.AddRow(name, size, date, perm);
        }

        items.Add(table);
        items.Add(RenderStatusBar(panel));

        return new Rows(items);
    }

    private static IRenderable RenderBreadcrumb(Faruq.ViewModels.Navigation.BreadcrumbViewModel? breadcrumb)
    {
        if (breadcrumb.Parts.Count == 0)
            return new Text("/");

        var parts = breadcrumb.Parts.Select(p => $"[blue]{p.Name}[/]").ToList();
        return new Markup(string.Join("[dim] / [/]", parts));
    }

    private static IRenderable RenderStatusBar(PanelViewModel panel)
    {
        var itemCount = panel.Files.Count;
        var totalSize = panel.Files.Where(f => !f.IsDirectory).Sum(f => f.Size);
        var sizeStr = FormatSize(totalSize);
        return new Markup($"[dim]{itemCount} items | {sizeStr}[/]");
    }

    private static string FormatPermissions(FileEntryViewModel file)
    {
        var r = file.CanRead ? "r" : "-";
        var w = file.CanWrite ? "w" : "-";
        var x = file.CanExecute ? "x" : "-";
        return $"{r}{w}{x}";
    }

    private static int ComputeScrollOffset(PanelViewModel panel, List<FileEntryViewModel> files, int visibleHeight)
    {
        var selectedIndex = files.IndexOf(panel.Files.FirstOrDefault(f => f.IsSelected));
        if (selectedIndex < 0) return 0;

        if (selectedIndex < ScrollMargin)
            return 0;

        if (selectedIndex >= files.Count - ScrollMargin)
            return Math.Max(0, files.Count - visibleHeight);

        return selectedIndex - ScrollMargin;
    }

    private static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "0 B";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        int unitIndex = 0;
        while (size >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }
        return $"{size:0.##} {units[unitIndex]}";
    }
}