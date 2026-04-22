namespace Atlas.Service.FileSystem;

public enum ChangeType
{
    Created,
    Modified,
    Deleted,
    Renamed,
}

public class FileSystemChange
{
    public ChangeType ChangeType { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? OldPath { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}