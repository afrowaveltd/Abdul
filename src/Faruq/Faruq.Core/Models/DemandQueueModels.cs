namespace Faruq.Core.Models;

public enum DemandStatus
{
    Requested,
    PendingAvailability,
    DownloadingToHub,
    AvailableOnHub,
    Delivering,
    Delivered,
    Expired,
    Cancelled,
    Failed
}

public class DemandRequest
{
    public Guid DemandId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileClientId { get; set; } = string.Empty;
    public string RequesterClientId { get; set; } = string.Empty;
    public DateTimeOffset RequestedAt { get; set; }
    public TimeSpan? DesiredTtl { get; set; }
    public DemandStatus Status { get; set; }
    public string? Notes { get; set; }
}

public class DemandItem
{
    public Guid DemandId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileClientId { get; set; } = string.Empty;
    public string RequesterClientId { get; set; } = string.Empty;
    public DemandStatus Status { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? AvailableAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? CachedPath { get; set; }
    public long? FileSize { get; set; }
    public string? FileHash { get; set; }
    public int RetryCount { get; set; }
    public string? ErrorMessage { get; set; }
}

public class DemandConfig
{
    public string CacheDirectory { get; set; } = "./demand-cache";
    public long MaxCacheSizeMb { get; set; } = 51200;
    public int DefaultTtlMinutes { get; set; } = 60;
    public int MaxTtlMinutes { get; set; } = 1440;
    public int CleanupIntervalMinutes { get; set; } = 5;
    public bool DeleteAfterDelivery { get; set; } = true;
    public bool AutoRetryOnFailure { get; set; } = true;
    public int MaxRetries { get; set; } = 3;
    public int RetryDelayMinutes { get; set; } = 5;
}