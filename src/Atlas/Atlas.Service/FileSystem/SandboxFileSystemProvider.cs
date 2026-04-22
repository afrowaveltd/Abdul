using Faruq.Core.Models;
using Faruq.Core.Security;

namespace Atlas.Service.FileSystem;

public class SandboxFileSystemProvider : IFileSystemProvider
{
    private readonly PathGuard _pathGuard;
    private readonly PhysicalFileSystemProvider _physical;

    public SandboxFileSystemProvider(PathGuard pathGuard, PhysicalFileSystemProvider physical)
    {
        _pathGuard = pathGuard;
        _physical = physical;
    }

    public async Task<List<FileEntry>> ListDirectoryAsync(string path)
    {
        Validate(path);
        return await _physical.ListDirectoryAsync(path);
    }

    public async Task<FileEntry> GetFileInfoAsync(string path)
    {
        Validate(path);
        return await _physical.GetFileInfoAsync(path);
    }

    public async Task<OperationResult> CreateDirectoryAsync(string path)
    {
        Validate(path);
        return await _physical.CreateDirectoryAsync(path);
    }

    public async Task<OperationResult> DeleteAsync(string path, bool recursive)
    {
        Validate(path);
        return await _physical.DeleteAsync(path, recursive);
    }

    public async Task<OperationResult> MoveAsync(string fromPath, string toPath)
    {
        Validate(fromPath);
        Validate(toPath);
        return await _physical.MoveAsync(fromPath, toPath);
    }

    public async Task<OperationResult> CopyAsync(string fromPath, string toPath)
    {
        Validate(fromPath);
        Validate(toPath);
        return await _physical.CopyAsync(fromPath, toPath);
    }

    public async Task<Stream> OpenReadAsync(string path, long offset = 0)
    {
        Validate(path);
        return await _physical.OpenReadAsync(path, offset);
    }

    public async Task<Stream> OpenWriteAsync(string path, bool append = false)
    {
        Validate(path);
        return await _physical.OpenWriteAsync(path, append);
    }

    public async Task<PermissionsInfo> GetPermissionsAsync(string path)
    {
        Validate(path);
        return await _physical.GetPermissionsAsync(path);
    }

    public IObservable<FileSystemChange> WatchChanges(string path)
    {
        Validate(path);
        return _physical.WatchChanges(path);
    }

    private void Validate(string path)
    {
        var result = _pathGuard.Validate(path);
        if (!result.IsValid)
            throw new UnauthorizedAccessException(result.DenialReason);
    }
}