using Faruq.Core.Models;
using Faruq.ViewModels.Transfer;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dalu.App.Views;

public static class TransferBarView
{
    public static IRenderable Render(TransferItemViewModel transfer)
    {
        var arrow = transfer.BufferMode == BufferMode.MemoryPipe ? "\u2191" : "\u2193";
        var fileName = transfer.FileName;
        var percent = transfer.ProgressPercent;
        var speed = FormatSpeed(transfer.Speed);
        var eta = transfer.RemainingTime.HasValue
            ? $"{transfer.RemainingTime.Value:mm\\:ss}"
            : "--:--";

        var filled = (int)Math.Round(percent / 100 * 20);
        var bar = new string('\u2588', filled) + new string('\u2591', 20 - filled);
        var progressBar = new Markup($"[{bar}] [bold]{percent:F0}%[/]");

        var grid = new Grid();
        grid.AddColumn();
        grid.AddColumn();
        grid.AddRow(
            new Markup($"[bold]{arrow} {fileName}[/]"),
            new Markup($"[dim]{speed} | ETA: {eta}[/]"));

        return new Rows(grid, progressBar);
    }

    private static string FormatSpeed(double bytesPerSecond)
    {
        if (bytesPerSecond <= 0) return "0 B/s";
        string[] units = ["B/s", "KB/s", "MB/s", "GB/s"];
        double size = bytesPerSecond;
        int unitIndex = 0;
        while (size >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }
        return $"{size:0.##} {units[unitIndex]}";
    }
}