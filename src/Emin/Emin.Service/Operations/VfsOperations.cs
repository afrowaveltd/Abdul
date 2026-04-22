using Faruq.Core.Models;

namespace Emin.Service.Operations;

public class VfsOperations
{
    public Task<List<FileEntry>> ListDirectoryAsync(string path) => Task.FromResult(new List<FileEntry>());
    public Task<FileEntry?> GetFileInfoAsync(string path) => Task.FromResult<FileEntry?>(null);
    public Task<Stream> ReadFileAsync(string path, long offset, int count) => Task.FromResult<Stream>(Stream.Null);
    public Task WriteFileAsync(string path, byte[] data, long offset) => Task.CompletedTask;
    public Task CreateDirectoryAsync(string path) => Task.CompletedTask;
    public Task DeleteAsync(string path) => Task.CompletedTask;
}