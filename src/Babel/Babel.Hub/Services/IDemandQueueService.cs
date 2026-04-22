using Faruq.Core.Models;

namespace Babel.Hub.Services;

public interface IDemandQueueService
{
    Task<DemandItem> RequestAsync(DemandRequest request);
    Task<DemandItem?> GetByIdAsync(Guid demandId);
    Task<IEnumerable<DemandItem>> GetByRequesterAsync(string requesterClientId);
    Task<IEnumerable<DemandItem>> GetByFileClientAsync(string fileClientId);
    Task<IEnumerable<DemandItem>> GetPendingForFileClientAsync(string fileClientId);
    Task CancelAsync(Guid demandId);
    Task MarkAvailableAsync(Guid demandId, string cachedPath, long fileSize, string fileHash);
    Task MarkDeliveredAsync(Guid demandId);
    Task MarkFailedAsync(Guid demandId, string errorMessage);
    Task<int> CleanupExpiredAsync();
    Task<long> GetCacheUsageBytesAsync();
}