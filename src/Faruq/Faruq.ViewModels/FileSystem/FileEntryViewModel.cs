using CommunityToolkit.Mvvm.ComponentModel;
using Faruq.Core.Models;
using Faruq.ViewModels.Panels;

namespace Faruq.ViewModels.FileSystem;

public partial class FileEntryViewModel : ObservableObject
{
    private bool _isSelected;

    public FileEntry Model { get; }

    public FileEntryViewModel(FileEntry entry)
    {
        Model = entry;
    }

    public string Path => Model.Path;
    public string Name => Model.Name;
    public string Extension => Model.Extension;
    public long Size => Model.Size;
    public bool IsDirectory => Model.IsDirectory;
    public DateTimeOffset Modified => Model.Modified;
    public string Owner => Model.Owner;
    public string OwningGroup => Model.OwningGroup;
    public string IconHint => Model.IconHint;
    public bool CanRead => Model.CanRead;
    public bool CanWrite => Model.CanWrite;
    public bool CanExecute => Model.CanExecute;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string DisplaySize => FormatSize(Size);

    public string SortKey { get; set; } = string.Empty;

    public string Icon => IsDirectory ? "\U0001F4C1" : Extension.ToLowerInvariant() switch
    {
        ".rs" => "\U0001F980",
        ".txt" or ".md" or ".doc" or ".docx" => "\U0001F4DD",
        ".pdf" => "\U0001F4C4",
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".svg" or ".webp" => "\U0001F5BC\uFE0F",
        ".mp4" or ".avi" or ".mkv" or ".mov" or ".wmv" => "\U0001F3AC",
        ".zip" or ".tar" or ".gz" or ".7z" or ".rar" => "\U0001F4E6",
        ".iso" or ".img" => "\U0001F4BF",
        _ => "\U0001F4C4"
    };

    private static string FormatSize(long bytes)
    {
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