using Faruq.Core.Models;
using Faruq.Core.Protocol;

namespace Babel.Hub.Services;

public interface IFileSystemService
{
    Task<List<FileEntry>> ListDirectoryAsync(string path, string callerConnectionId);
    Task<FileEntry?> GetFileInfoAsync(string path, string callerConnectionId);
    Task<FsOperationResult> CreateDirectoryAsync(string path, string callerConnectionId);
    Task<FsOperationResult> DeleteAsync(string path, string callerConnectionId);
    Task<FsOperationResult> MoveAsync(string fromPath, string toPath, string callerConnectionId);
    Task CompleteFsResponseAsync(FsResponse response);
}