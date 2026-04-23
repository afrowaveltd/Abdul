namespace Emin.Service.Operations;

using DokanNet;
using System.Security.AccessControl;

public class DokanVfsOperations : IDokanOperations
{
    private readonly VfsOperations _ops;
    private readonly Cache.MetadataCache _cache;

    public DokanVfsOperations(VfsOperations ops, Cache.MetadataCache cache)
    {
        _ops = ops;
        _cache = cache;
    }

    public NtStatus CreateFile(string fileName, FileAccess access, FileShare share, FileMode mode, FileOptions options, FileAttributes attributes, IDokanFileInfo info)
    {
        var entry = _cache.GetFile(NormalizePath(fileName));
        if (entry is not null && entry.IsDirectory)
        {
            info.IsDirectory = true;
            return NtStatus.Success;
        }

        if (mode is FileMode.Open or FileMode.OpenOrCreate)
        {
            entry ??= _ops.GetFileInfoAsync(NormalizePath(fileName)).GetAwaiter().GetResult();
            if (entry is null)
            {
                return NtStatus.ObjectNameNotFound;
            }

            _cache.SetFile(NormalizePath(fileName), entry);
            if (entry.IsDirectory)
            {
                info.IsDirectory = true;
            }
        }

        return NtStatus.Success;
    }

    public void CloseFile(string fileName, IDokanFileInfo info)
    {
    }

    public NtStatus ReadFile(string fileName, byte[] buffer, out int bytesRead, long offset, IDokanFileInfo info)
    {
        var stream = _ops.ReadFileAsync(NormalizePath(fileName), offset, buffer.Length).GetAwaiter().GetResult();
        bytesRead = stream.Read(buffer, 0, buffer.Length);
        return bytesRead > 0 ? NtStatus.Success : NtStatus.EndOfFile;
    }

    public NtStatus WriteFile(string fileName, byte[] buffer, out int bytesWritten, long offset, IDokanFileInfo info)
    {
        _ops.WriteFileAsync(NormalizePath(fileName), buffer, offset).GetAwaiter().GetResult();
        bytesWritten = buffer.Length;
        return NtStatus.Success;
    }

    public NtStatus FlushFileBuffers(string fileName, IDokanFileInfo info)
    {
        return NtStatus.Success;
    }

    public NtStatus GetFileInformation(string fileName, out FileInformation fileInfo, IDokanFileInfo info)
    {
        var entry = _cache.GetFile(NormalizePath(fileName))
            ?? _ops.GetFileInfoAsync(NormalizePath(fileName)).GetAwaiter().GetResult();

        if (entry is null)
        {
            fileInfo = default;
            return NtStatus.ObjectNameNotFound;
        }

        _cache.SetFile(NormalizePath(fileName), entry);
        fileInfo = new FileInformation
        {
            FileName = entry.Name,
            Attributes = entry.IsDirectory ? FileAttributes.Directory : FileAttributes.Normal,
            Length = entry.Size,
            CreationTime = entry.Created.DateTime,
            LastWriteTime = entry.Modified.DateTime,
            LastAccessTime = entry.Accessed.DateTime
        };
        return NtStatus.Success;
    }

    public NtStatus FindFiles(string fileName, out IList<FileInformation> files, IDokanFileInfo info)
    {
        var entries = _cache.ListDirectory(NormalizePath(fileName))
            ?? _ops.ListDirectoryAsync(NormalizePath(fileName)).GetAwaiter().GetResult();

        _cache.SetDirectory(NormalizePath(fileName), entries);
        files = entries.Select(e => new FileInformation
        {
            FileName = e.Name,
            Attributes = e.IsDirectory ? FileAttributes.Directory : FileAttributes.Normal,
            Length = e.Size,
            CreationTime = e.Created.DateTime,
            LastWriteTime = e.Modified.DateTime,
            LastAccessTime = e.Accessed.DateTime
        }).ToList();
        return NtStatus.Success;
    }

    public NtStatus FindFilesWithPattern(string fileName, string searchPattern, out IList<FileInformation> files, IDokanFileInfo info)
    {
        files = [];
        return NtStatus.NotImplemented;
    }

    public NtStatus SetFileAttributes(string fileName, FileAttributes attributes, IDokanFileInfo info)
    {
        return NtStatus.NotImplemented;
    }

    public NtStatus SetFileTime(string fileName, DateTime? creationTime, DateTime? lastAccessTime, DateTime? lastWriteTime, IDokanFileInfo info)
    {
        return NtStatus.NotImplemented;
    }

    public NtStatus DeleteFile(string fileName, IDokanFileInfo info)
    {
        return NtStatus.AccessDenied;
    }

    public NtStatus DeleteDirectory(string fileName, IDokanFileInfo info)
    {
        return NtStatus.AccessDenied;
    }

    public NtStatus MoveFile(string oldName, string newName, bool replace, IDokanFileInfo info)
    {
        return NtStatus.NotImplemented;
    }

    public NtStatus SetEndOfFile(string fileName, long byteLength, IDokanFileInfo info)
    {
        return NtStatus.NotImplemented;
    }

    public NtStatus SetAllocationSize(string fileName, long length, IDokanFileInfo info)
    {
        return NtStatus.NotImplemented;
    }

    public NtStatus LockFile(string fileName, long offset, long length, IDokanFileInfo info)
    {
        return NtStatus.Success;
    }

    public NtStatus UnlockFile(string fileName, long offset, long length, IDokanFileInfo info)
    {
        return NtStatus.Success;
    }

    public NtStatus GetDiskFreeSpace(out long freeBytesAvailable, out long totalNumberOfBytes, out long totalNumberOfFreeBytes, IDokanFileInfo info)
    {
        freeBytesAvailable = 53687091200L;
        totalNumberOfBytes = 107374182400L;
        totalNumberOfFreeBytes = 53687091200L;
        return NtStatus.Success;
    }

    public NtStatus GetVolumeInformation(out string volumeLabel, out FileSystemFeatures fileSystemFeatures, out string fileSystemName, out uint maximumComponentLength, IDokanFileInfo info)
    {
        volumeLabel = "Abdul Network Storage";
        fileSystemFeatures = FileSystemFeatures.CasePreservedNames | FileSystemFeatures.CaseSensitiveSearch | FileSystemFeatures.PersistentAcls;
        fileSystemName = "ABDUL";
        maximumComponentLength = 255;
        return NtStatus.Success;
    }

    public NtStatus GetFileSecurity(string fileName, out FileSystemSecurity security, AccessControlSections sections, IDokanFileInfo info)
    {
        security = null!;
        return NtStatus.NotImplemented;
    }

    public NtStatus SetFileSecurity(string fileName, FileSystemSecurity security, AccessControlSections sections, IDokanFileInfo info)
    {
        return NtStatus.NotImplemented;
    }

    public NtStatus Mounted(string mountPoint, IDokanFileInfo info)
    {
        return NtStatus.Success;
    }

    public NtStatus Unmounted(IDokanFileInfo info)
    {
        return NtStatus.Success;
    }

    public NtStatus FindStreams(string fileName, out IList<FileInformation> streams, IDokanFileInfo info)
    {
        streams = [];
        return NtStatus.NotImplemented;
    }

    public void Cleanup(string fileName, IDokanFileInfo info)
    {
    }

    private static string NormalizePath(string path)
    {
        return path.TrimStart('\\').Replace('\\', '/');
    }
}