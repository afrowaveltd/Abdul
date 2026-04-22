using Microsoft.Extensions.Logging;

namespace Emin.Service.Providers;

public class FuseVfsProvider : IVfsProvider
{
    private readonly ILogger<FuseVfsProvider> _logger;

    public FuseVfsProvider(ILogger<FuseVfsProvider> logger)
    {
        _logger = logger;
    }

    public bool IsMounted { get; private set; }
    public string MountPoint { get; private set; } = string.Empty;

    public Task MountAsync(string mountPoint, CancellationToken ct)
    {
        MountPoint = mountPoint;
        _logger.LogWarning("FUSE mount not yet implemented. Mount point: {MountPoint}", mountPoint);
        return Task.CompletedTask;
    }

    public Task UnmountAsync(CancellationToken ct)
    {
        _logger.LogWarning("FUSE unmount not yet implemented. Mount point: {MountPoint}", MountPoint);
        IsMounted = false;
        MountPoint = string.Empty;
        return Task.CompletedTask;
    }
}