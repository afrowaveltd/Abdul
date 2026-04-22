namespace Babel.Hub.Models;

public enum FileSystemChangeType
{
    Created,
    Modified,
    Deleted,
    Renamed,
}

public class FileSystemChange
{
    public FileSystemChangeType Type { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? OldPath { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}