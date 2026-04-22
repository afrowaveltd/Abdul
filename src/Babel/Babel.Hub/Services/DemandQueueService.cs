using System.Collections.Concurrent;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Babel.Hub.Services;

public class DemandQueueService : IDemandQueueService
{
    private readonly ConcurrentDictionary<Guid, DemandItem> _items = new();
    private readonly DemandConfig _config;
    private readonly EventAggregator _eventAggregator;
    private readonly IClientRegistry _clientRegistry;
    private readonly DemandCacheManager _cacheManager;
    private readonly ILogger<DemandQueueService> _logger;

    public DemandQueueService(
        IOptions<DemandConfig> config,
        EventAggregator eventAggregator,
        IClientRegistry clientRegistry,
        DemandCacheManager cacheManager,
        ILogger<DemandQueueService> logger)
    {
        _config = config.Value;
        _eventAggregator = eventAggregator;
        _clientRegistry = clientRegistry;
        _cacheManager = cacheManager;
        _logger = logger;
    }

    public async Task<DemandItem> RequestAsync(DemandRequest request)
    {
        var item = new DemandItem
        {
            DemandId = request.DemandId == Guid.Empty ? Guid.NewGuid() : request.DemandId,
            FilePath = request.FilePath,
            FileClientId = request.FileClientId,
            RequesterClientId = request.RequesterClientId,
            Status = DemandStatus.Requested,
            RequestedAt = DateTimeOffset.UtcNow,
        };

        _items[item.DemandId] = item;

        var fileClient = _clientRegistry.GetByClientId(request.FileClientId);
        if (fileClient is not null)
        {
            item.Status = DemandStatus.PendingAvailability;
            PublishEvent("DemandRequested", item);
        }
        else
        {
            item.Status = DemandStatus.PendingAvailability;
            PublishEvent("DemandRequestedOffline", item);
        }

        return await Task.FromResult(item);
    }

    public async Task<DemandItem?> GetByIdAsync(Guid demandId)
    {
        _items.TryGetValue(demandId, out var item);
        return await Task.FromResult(item);
    }

    public async Task<IEnumerable<DemandItem>> GetByRequesterAsync(string requesterClientId)
    {
        return await Task.FromResult(_items.Values.Where(i => i.RequesterClientId == requesterClientId).ToList());
    }

    public async Task<IEnumerable<DemandItem>> GetByFileClientAsync(string fileClientId)
    {
        return await Task.FromResult(_items.Values.Where(i => i.FileClientId == fileClientId).ToList());
    }

    public async Task<IEnumerable<DemandItem>> GetPendingForFileClientAsync(string fileClientId)
    {
        return await Task.FromResult(_items.Values.Where(i =>
            i.FileClientId == fileClientId &&
            i.Status == DemandStatus.PendingAvailability).ToList());
    }

    public async Task CancelAsync(Guid demandId)
    {
        if (_items.TryGetValue(demandId, out var item))
        {
            item.Status = DemandStatus.Cancelled;
            PublishEvent("DemandCancelled", item);

            if (item.CachedPath is not null)
            {
                await _cacheManager.DeleteCacheEntry(demandId);
            }
        }
    }

    public async Task MarkAvailableAsync(Guid demandId, string cachedPath, long fileSize, string fileHash)
    {
        if (!_items.TryGetValue(demandId, out var item)) return;

        item.Status = DemandStatus.AvailableOnHub;
        item.AvailableAt = DateTimeOffset.UtcNow;
        item.CachedPath = cachedPath;
        item.FileSize = fileSize;
        item.FileHash = fileHash;

        var ttlMinutes = _config.DefaultTtlMinutes;
        item.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(ttlMinutes);

        PublishEvent("DemandAvailable", item);
        await Task.CompletedTask;
    }

    public async Task MarkDeliveredAsync(Guid demandId)
    {
        if (!_items.TryGetValue(demandId, out var item)) return;

        item.Status = DemandStatus.Delivered;
        item.DeliveredAt = DateTimeOffset.UtcNow;

        PublishEvent("DemandDelivered", item);

        if (_config.DeleteAfterDelivery && item.CachedPath is not null)
        {
            await _cacheManager.DeleteCacheEntry(demandId);
            item.CachedPath = null;
        }
    }

    public async Task MarkFailedAsync(Guid demandId, string errorMessage)
    {
        if (!_items.TryGetValue(demandId, out var item)) return;

        if (_config.AutoRetryOnFailure && item.RetryCount < _config.MaxRetries)
        {
            item.RetryCount++;
            item.Status = DemandStatus.PendingAvailability;
            item.ErrorMessage = errorMessage;
            PublishEvent("DemandRetrying", item);
        }
        else
        {
            item.Status = DemandStatus.Failed;
            item.ErrorMessage = errorMessage;
            PublishEvent("DemandFailed", item);
        }

        await Task.CompletedTask;
    }

    public async Task<int> CleanupExpiredAsync()
    {
        var now = DateTimeOffset.UtcNow;
        var expired = _items.Values.Where(i =>
            i.Status == DemandStatus.AvailableOnHub &&
            i.ExpiresAt.HasValue &&
            i.ExpiresAt.Value <= now).ToList();

        foreach (var item in expired)
        {
            item.Status = DemandStatus.Expired;
            PublishEvent("DemandExpired", item);

            if (item.CachedPath is not null)
            {
                await _cacheManager.DeleteCacheEntry(item.DemandId);
                item.CachedPath = null;
            }
        }

        var failed = _items.Values.Where(i =>
            i.Status == DemandStatus.Failed &&
            i.RetryCount >= _config.MaxRetries).ToList();

        foreach (var item in failed)
        {
            _items.TryRemove(item.DemandId, out _);
        }

        return expired.Count;
    }

    public async Task<long> GetCacheUsageBytesAsync()
    {
        return await _cacheManager.GetCacheSize();
    }

    private void PublishEvent(string eventType, DemandItem item)
    {
        _eventAggregator.Publish(MonitorEvent.Create("DemandQueue", eventType, Level.Info)
            .WithPayload("DemandId", item.DemandId)
            .WithPayload("FilePath", item.FilePath)
            .WithPayload("Status", item.Status.ToString())
            .WithPayload("FileClientId", item.FileClientId)
            .WithPayload("RequesterClientId", item.RequesterClientId));
    }
}