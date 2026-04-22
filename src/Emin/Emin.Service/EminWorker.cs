using Emin.Service.Cache;
using Emin.Service.Operations;
using Emin.Service.Providers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Runtime.InteropServices;

namespace Emin.Service;

public class EminWorker : BackgroundService
{
    private readonly EminConfig _config;
    private readonly IVfsProvider _vfsProvider;
    private readonly VfsOperations _vfsOperations;
    private readonly MetadataCache _metadataCache;
    private readonly PrefetchEngine _prefetchEngine;
    private readonly ILogger<EminWorker> _logger;

    public EminWorker(
        IOptions<EminConfig> config,
        IVfsProvider vfsProvider,
        VfsOperations vfsOperations,
        MetadataCache metadataCache,
        PrefetchEngine prefetchEngine,
        ILogger<EminWorker> logger)
    {
        _config = config.Value;
        _vfsProvider = vfsProvider;
        _vfsOperations = vfsOperations;
        _metadataCache = metadataCache;
        _prefetchEngine = prefetchEngine;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Emin worker starting. Hub: {HubUrl}", _config.HubUrl);

        var mountPoint = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? $"{_config.DriveLetter}:"
            : _config.MountPoint;

        try
        {
            await _vfsProvider.MountAsync(mountPoint, stoppingToken);
            _logger.LogInformation("Virtual filesystem mounted at {MountPoint}", mountPoint);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to mount virtual filesystem at {MountPoint}", mountPoint);
            return;
        }

        _logger.LogInformation("Connecting to hub at {HubUrl}", _config.HubUrl);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
        }

        _logger.LogInformation("Emin worker stopping, unmounting virtual filesystem");

        try
        {
            await _vfsProvider.UnmountAsync(stoppingToken);
            _logger.LogInformation("Virtual filesystem unmounted");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unmount virtual filesystem");
        }
    }
}