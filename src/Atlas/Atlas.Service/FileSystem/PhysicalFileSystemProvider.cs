using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using Faruq.Core.Models;

namespace Atlas.Service.FileSystem;

public class PhysicalFileSystemProvider : IFileSystemProvider
{
    public async Task<List<FileEntry>> ListDirectoryAsync(string path)
    {
        var entries = new List<FileEntry>();
        await Task.Run(() =>
        {
            try
            {
                foreach (var entry in Directory.EnumerateFileSystemEntries(path))
                {
                    try
                    {
                        FileSystemInfo fsi = File.Exists(entry) ? new FileInfo(entry) : new DirectoryInfo(entry);
                        var (owner, group) = GetOwnerGroup(entry);
                        var fe = FileEntry.FromFileInfo(fsi, owner, group);

                        if ((fsi.Attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            fe.IconHint = "symlink";
                        }

                        fe.CanRead = HasReadAccess(fsi);
                        fe.CanWrite = HasWriteAccess(fsi);
                        fe.CanExecute = HasExecuteAccess(fsi);

                        entries.Add(fe);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        });
        return entries;
    }

    public async Task<FileEntry> GetFileInfoAsync(string path)
    {
        return await Task.Run(() =>
        {
            FileSystemInfo fsi = File.Exists(path) ? new FileInfo(path) : new DirectoryInfo(path);
            var (owner, group) = GetOwnerGroup(path);
            var fe = FileEntry.FromFileInfo(fsi, owner, group);

            if ((fsi.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                fe.IconHint = "symlink";
            }

            fe.CanRead = HasReadAccess(fsi);
            fe.CanWrite = HasWriteAccess(fsi);
            fe.CanExecute = HasExecuteAccess(fsi);

            return fe;
        });
    }

    public async Task<OperationResult> CreateDirectoryAsync(string path)
    {
        return await Task.Run(() =>
        {
            try
            {
                Directory.CreateDirectory(path);
                return OperationResult.Ok();
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        });
    }

    public async Task<OperationResult> DeleteAsync(string path, bool recursive)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
                else if (Directory.Exists(path))
                    Directory.Delete(path, recursive);
                else
                    return OperationResult.Fail("Path not found");

                return OperationResult.Ok();
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        });
    }

    public async Task<OperationResult> MoveAsync(string fromPath, string toPath)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (File.Exists(fromPath))
                    File.Move(fromPath, toPath);
                else if (Directory.Exists(fromPath))
                    Directory.Move(fromPath, toPath);
                else
                    return OperationResult.Fail("Source path not found");

                return OperationResult.Ok();
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        });
    }

    public async Task<OperationResult> CopyAsync(string fromPath, string toPath)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (File.Exists(fromPath))
                    File.Copy(fromPath, toPath, true);
                else if (Directory.Exists(fromPath))
                    CopyDirectory(fromPath, toPath);
                else
                    return OperationResult.Fail("Source path not found");

                return OperationResult.Ok();
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        });
    }

    public async Task<Stream> OpenReadAsync(string path, long offset = 0)
    {
        return await Task.Run(() =>
        {
            var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan);
            if (offset > 0)
                fs.Seek(offset, SeekOrigin.Begin);
            return (Stream)fs;
        });
    }

    public async Task<Stream> OpenWriteAsync(string path, bool append = false)
    {
        return await Task.Run(() =>
        {
            var mode = append ? FileMode.Append : FileMode.Create;
            return (Stream)new FileStream(path, mode, FileAccess.Write, FileShare.None, 81920, FileOptions.SequentialScan);
        });
    }

    public async Task<PermissionsInfo> GetPermissionsAsync(string path)
    {
        return await Task.Run(() =>
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                try
                {
                    return GetWindowsPermissions(path);
                }
                catch
                {
                    return new PermissionsInfo();
                }
            }

            return GetUnixPermissions(path);
        });
    }

    public IObservable<FileSystemChange> WatchChanges(string path)
    {
        return new FileSystemChangeObservable(path);
    }

    private static (string owner, string group) GetOwnerGroup(string path)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            try
            {
                return GetWindowsOwnerGroup(path);
            }
            catch
            {
                return (string.Empty, string.Empty);
            }
        }

        return (string.Empty, string.Empty);
    }

    private static (string owner, string group) GetWindowsOwnerGroup(string path)
    {
        try
        {
            var fileInfo = new FileInfo(path);
            var security = fileInfo.GetAccessControl();
            var owner = security.GetOwner(typeof(System.Security.Principal.NTAccount));
            var group = security.GetGroup(typeof(System.Security.Principal.NTAccount));
            return (owner?.Value ?? string.Empty, group?.Value ?? string.Empty);
        }
        catch
        {
            return (string.Empty, string.Empty);
        }
    }

    private static PermissionsInfo GetWindowsPermissions(string path)
    {
        try
        {
            var fileInfo = new FileInfo(path);
            var security = fileInfo.GetAccessControl();
            var rules = security.GetAccessRules(true, true, typeof(System.Security.Principal.NTAccount));
            var owner = security.GetOwner(typeof(System.Security.Principal.NTAccount));
            var ownerName = owner?.Value ?? string.Empty;

            var ownerMask = AccessMask.None;
            foreach (System.Security.AccessControl.FileSystemAccessRule rule in rules)
            {
                if (rule.IdentityReference.Value == ownerName)
                {
                    if ((rule.FileSystemRights & System.Security.AccessControl.FileSystemRights.Read) != 0)
                        ownerMask |= AccessMask.Read;
                    if ((rule.FileSystemRights & System.Security.AccessControl.FileSystemRights.Write) != 0)
                        ownerMask |= AccessMask.Write;
                    if ((rule.FileSystemRights & System.Security.AccessControl.FileSystemRights.ExecuteFile) != 0)
                        ownerMask |= AccessMask.Execute;
                }
            }

            return new PermissionsInfo
            {
                Owner = new SecurityPrincipal { Name = ownerName, AccessMask = ownerMask }
            };
        }
        catch
        {
            return new PermissionsInfo();
        }
    }

    private static PermissionsInfo GetUnixPermissions(string path)
    {
        return new PermissionsInfo();
    }

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var fileName = System.IO.Path.GetFileName(file);
            File.Copy(file, System.IO.Path.Combine(destDir, fileName), true);
        }
        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            var dirName = new DirectoryInfo(dir).Name;
            CopyDirectory(dir, System.IO.Path.Combine(destDir, dirName));
        }
    }

    private static bool HasReadAccess(FileSystemInfo fsi)
    {
        try
        {
            if (fsi is FileInfo fi)
            {
                using var fs = fi.OpenRead();
                return true;
            }
            if (fsi is DirectoryInfo di)
            {
                _ = di.EnumerateFileSystemInfos().FirstOrDefault();
                return true;
            }
        }
        catch { }
        return false;
    }

    private static bool HasWriteAccess(FileSystemInfo fsi)
    {
        try
        {
            if (fsi is FileInfo fi)
            {
                return !fi.IsReadOnly;
            }
            if (fsi is DirectoryInfo di)
            {
                var testPath = System.IO.Path.Combine(di.FullName, $"__write_test_{Guid.NewGuid():N}");
                File.WriteAllText(testPath, "");
                File.Delete(testPath);
                return true;
            }
        }
        catch { }
        return false;
    }

    private static bool HasExecuteAccess(FileSystemInfo fsi)
    {
        try
        {
            if (fsi is FileInfo fi)
            {
                return fi.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)
                    || fi.Extension.Equals(".bat", StringComparison.OrdinalIgnoreCase)
                    || fi.Extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase)
                    || fi.Extension.Equals(".ps1", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch { }
        return false;
    }

    private class FileSystemChangeObservable : IObservable<FileSystemChange>
    {
        private readonly string _path;
        private readonly int _debounceMs;

        public FileSystemChangeObservable(string path, int debounceMs = 500)
        {
            _path = path;
            _debounceMs = debounceMs;
        }

        public IDisposable Subscribe(IObserver<FileSystemChange> observer)
        {
            var watcher = new FileSystemWatcher(_path)
            {
                IncludeSubdirectories = true,
                EnableRaisingEvents = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName |
                               NotifyFilters.LastWrite | NotifyFilters.Size
            };

            var debounceTimers = new Dictionary<string, System.Timers.Timer>();
            var lockObj = new object();

            void OnChange(FileSystemChange change)
            {
                lock (lockObj)
                {
                    var key = change.ChangeType == ChangeType.Renamed ? change.OldPath ?? change.Path : change.Path;
                    if (debounceTimers.TryGetValue(key, out var existing))
                        existing.Dispose();

                    var timer = new System.Timers.Timer(_debounceMs) { AutoReset = false };
                    timer.Elapsed += (_, _) =>
                    {
                        lock (lockObj)
                        {
                            debounceTimers.Remove(key);
                        }
                        observer.OnNext(change);
                    };
                    debounceTimers[key] = timer;
                    timer.Start();
                }
            }

            watcher.Created += (_, e) => OnChange(new FileSystemChange
            {
                ChangeType = ChangeType.Created,
                Path = e.FullPath,
                Timestamp = DateTimeOffset.UtcNow
            });

            watcher.Changed += (_, e) => OnChange(new FileSystemChange
            {
                ChangeType = ChangeType.Modified,
                Path = e.FullPath,
                Timestamp = DateTimeOffset.UtcNow
            });

            watcher.Deleted += (_, e) => OnChange(new FileSystemChange
            {
                ChangeType = ChangeType.Deleted,
                Path = e.FullPath,
                Timestamp = DateTimeOffset.UtcNow
            });

            watcher.Renamed += (_, e) => OnChange(new FileSystemChange
            {
                ChangeType = ChangeType.Renamed,
                Path = e.FullPath,
                OldPath = e.OldFullPath,
                Timestamp = DateTimeOffset.UtcNow
            });

            watcher.Error += (_, e) => observer.OnError(e.GetException());

            return new FileSystemChangeUnsubscriber(watcher, debounceTimers, lockObj);
        }
    }

    private class FileSystemChangeUnsubscriber : IDisposable
    {
        private readonly FileSystemWatcher _watcher;
        private readonly Dictionary<string, System.Timers.Timer> _timers;
        private readonly object _lock;

        public FileSystemChangeUnsubscriber(FileSystemWatcher watcher, Dictionary<string, System.Timers.Timer> timers, object lockObj)
        {
            _watcher = watcher;
            _timers = timers;
            _lock = lockObj;
        }

        public void Dispose()
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            lock (_lock)
            {
                foreach (var timer in _timers.Values)
                    timer.Dispose();
                _timers.Clear();
            }
        }
    }
}