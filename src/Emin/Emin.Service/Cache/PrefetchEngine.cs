using Microsoft.Extensions.Logging;

namespace Emin.Service.Cache;

public class PrefetchEngine
{
    private readonly ILogger<PrefetchEngine> _logger;

    public PrefetchEngine(ILogger<PrefetchEngine> logger)
    {
        _logger = logger;
    }

    public Task PrefetchDirectoryAsync(string path)
    {
        _logger.LogInformation("Prefetch directory not yet implemented for: {Path}", path);
        return Task.CompletedTask;
    }

    public Task PrefetchFileAsync(string path)
    {
        _logger.LogInformation("Prefetch file not yet implemented for: {Path}", path);
        return Task.CompletedTask;
    }
}