using Faruq.Core.Models;

namespace Atlas.Service.FileSystem;

public class OperationResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }

    public static OperationResult Ok() => new() { Success = true };
    public static OperationResult Fail(string message) => new() { Success = false, ErrorMessage = message };
}

public interface IFileSystemProvider
{
    Task<List<FileEntry>> ListDirectoryAsync(string path);
    Task<FileEntry> GetFileInfoAsync(string path);
    Task<OperationResult> CreateDirectoryAsync(string path);
    Task<OperationResult> DeleteAsync(string path, bool recursive);
    Task<OperationResult> MoveAsync(string fromPath, string toPath);
    Task<OperationResult> CopyAsync(string fromPath, string toPath);
    Task<Stream> OpenReadAsync(string path, long offset = 0);
    Task<Stream> OpenWriteAsync(string path, bool append = false);
    Task<PermissionsInfo> GetPermissionsAsync(string path);
    IObservable<FileSystemChange> WatchChanges(string path);
}