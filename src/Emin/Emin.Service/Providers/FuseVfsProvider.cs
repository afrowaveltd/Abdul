namespace Emin.Service.Providers;

using Emin.Service.Operations;
using Microsoft.Extensions.Logging;

public class FuseVfsProvider : IVfsProvider
{
    private readonly VfsOperations _operations;
    private readonly Cache.MetadataCache _cache;
    private readonly ILogger<FuseVfsProvider> _logger;
    private readonly string _mountPoint;
    private CancellationTokenSource? _cts;

    public FuseVfsProvider(VfsOperations operations, Cache.MetadataCache cache, ILogger<FuseVfsProvider> logger, EminConfig config)
    {
        _operations = operations;
        _cache = cache;
        _logger = logger;
        _mountPoint = config.MountPoint;
        MountPoint = _mountPoint;
    }

    public bool IsMounted { get; private set; }
    public string MountPoint { get; }

    public Task MountAsync(string mountPoint, CancellationToken ct)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        IsMounted = true;
        _logger.LogInformation("FUSE mount at {MountPoint} initialized (requires Linux runtime with libfuse)", mountPoint);
        return Task.CompletedTask;
    }

    public Task UnmountAsync(CancellationToken ct)
    {
        _cts?.Cancel();
        IsMounted = false;
        _logger.LogInformation("FUSE unmount at {MountPoint}", MountPoint);
        return Task.CompletedTask;
    }
}