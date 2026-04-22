using Faruq.Core.Protocol;

namespace Faruq.Core.Models;

public enum TransferStatus
{
    Pending,
    Preparing,
    Active,
    Paused,
    Completed,
    Failed,
    Cancelled,
}

public enum BufferMode
{
    MemoryPipe,
    DiskPipe,
    DiskOnly,
}

public class TransferInfo
{
    public Guid TransferId { get; set; } = Guid.NewGuid();
    public TransferDirection Direction { get; set; }
    public string SourceClientId { get; set; } = string.Empty;
    public string DestinationClientId { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int TotalChunks { get; set; }
    public int ChunkSize { get; set; }
    public string Hash { get; set; } = string.Empty;
    public TransferStatus Status { get; set; } = TransferStatus.Pending;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public long BytesTransferred { get; set; }
    public int CurrentSequence { get; set; }
    public BufferMode BufferMode { get; set; } = BufferMode.MemoryPipe;

    public double ProgressPercent => TotalChunks > 0
        ? Math.Min(100.0, Math.Round((double)CurrentSequence / TotalChunks * 100, 2))
        : 0;
}