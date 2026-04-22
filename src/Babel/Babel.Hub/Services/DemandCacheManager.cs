using Faruq.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Babel.Hub.Services;

public class DemandCacheManager
{
    private readonly DemandConfig _config;
    private readonly ILogger<DemandCacheManager> _logger;
    private long _currentCacheSize;
    private readonly object _sizeLock = new();

    public DemandCacheManager(IOptions<DemandConfig> config, ILogger<DemandCacheManager> logger)
    {
        _config = config.Value;
        _logger = logger;
        EnsureCacheDirectory();
    }

    public string GetCachePath(Guid demandId, string fileName)
    {
        var safeName = string.Concat(fileName.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_config.CacheDirectory, $"{demandId:N}_{safeName}");
    }

    public async Task DeleteCacheEntry(Guid demandId)
    {
        var pattern = $"{demandId:N}_*";
        var files = Directory.GetFiles(_config.CacheDirectory, pattern);

        foreach (var file in files)
        {
            try
            {
                var fi = new FileInfo(file);
                lock (_sizeLock)
                {
                    _currentCacheSize -= fi.Length;
                }
                await Task.Run(() => File.Delete(file));
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Failed to delete cache file {File}: {Message}", file, ex.Message);
            }
        }
    }

    public async Task<int> CleanCache()
    {
        var deleted = 0;
        var maxBytes = _config.MaxCacheSizeMb * 1024L * 1024L;

        var now = DateTimeOffset.UtcNow;
        var files = Directory.GetFiles(_config.CacheDirectory)
            .Select(f => new FileInfo(f))
            .Where(f => f.Exists)
            .OrderBy(f => f.LastAccessTimeUtc)
            .ToList();

        foreach (var file in files)
        {
            if (_currentCacheSize <= maxBytes) break;

            try
            {
                lock (_sizeLock)
                {
                    _currentCacheSize -= file.Length;
                }
                await Task.Run(() => file.Delete());
                deleted++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Failed to clean cache file {File}: {Message}", file.FullName, ex.Message);
            }
        }

        return deleted;
    }

    public async Task<long> GetCacheSize()
    {
        if (!Directory.Exists(_config.CacheDirectory)) return 0;

        var size = await Task.Run(() =>
            Directory.GetFiles(_config.CacheDirectory).Sum(f => new FileInfo(f).Length));

        lock (_sizeLock)
        {
            _currentCacheSize = size;
        }

        return size;
    }

    private void EnsureCacheDirectory()
    {
        if (!Directory.Exists(_config.CacheDirectory))
        {
            Directory.CreateDirectory(_config.CacheDirectory);
        }
    }
}