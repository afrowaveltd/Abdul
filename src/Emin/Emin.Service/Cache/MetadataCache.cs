using Faruq.Core.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Emin.Service.Cache;

public class MetadataCache
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<MetadataCache> _logger;
    private readonly TimeSpan _defaultTtl;

    public MetadataCache(IMemoryCache cache, ILogger<MetadataCache> logger, TimeSpan? defaultTtl = null)
    {
        _cache = cache;
        _logger = logger;
        _defaultTtl = defaultTtl ?? TimeSpan.FromSeconds(30);
    }

    public FileEntry? GetFile(string path)
    {
        var key = $"file:{path}";
        return _cache.TryGetValue<FileEntry>(key, out var entry) ? entry : null;
    }

    public void SetFile(string path, FileEntry entry, TimeSpan? ttl = null)
    {
        var key = $"file:{path}";
        _cache.Set(key, entry, ttl ?? _defaultTtl);
    }

    public List<FileEntry>? ListDirectory(string path)
    {
        var key = $"dir:{path}";
        return _cache.TryGetValue<List<FileEntry>>(key, out var entries) ? entries : null;
    }

    public void SetDirectory(string path, List<FileEntry> entries, TimeSpan? ttl = null)
    {
        var key = $"dir:{path}";
        _cache.Set(key, entries, ttl ?? _defaultTtl);
    }

    public void Invalidate(string path)
    {
        _cache.Remove($"file:{path}");
        _cache.Remove($"dir:{path}");
    }
}