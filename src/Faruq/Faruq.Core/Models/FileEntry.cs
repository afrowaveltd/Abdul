namespace Faruq.Core.Models;

public class FileEntry
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long Size { get; set; }
    public bool IsDirectory { get; set; }
    public DateTimeOffset Created { get; set; }
    public DateTimeOffset Modified { get; set; }
    public DateTimeOffset Accessed { get; set; }
    public FileAttributes Attributes { get; set; }
    public string Owner { get; set; } = string.Empty;
    public string OwningGroup { get; set; } = string.Empty;
    public string IconHint { get; set; } = string.Empty;
    public bool CanRead { get; set; } = true;
    public bool CanWrite { get; set; } = true;
    public bool CanExecute { get; set; }
    public PermissionsInfo PermissionsInfo { get; set; } = new();

    public static FileEntry FromFileInfo(FileSystemInfo fsi, string owner, string group)
    {
        var ext = fsi is FileInfo fi ? fi.Extension : string.Empty;
        return new FileEntry
        {
            Path = fsi.FullName,
            Name = fsi.Name,
            Extension = ext,
            Size = fsi is FileInfo f ? f.Length : 0,
            IsDirectory = fsi is DirectoryInfo,
            Created = fsi.CreationTimeUtc,
            Modified = fsi.LastWriteTimeUtc,
            Accessed = fsi.LastAccessTimeUtc,
            Attributes = fsi.Attributes,
            Owner = owner,
            OwningGroup = group,
        };
    }
}