using Faruq.Core.Models;

namespace Faruq.Core.Protocol;

public enum ClientType
{
    FileClient,
    UserClient,
    HubNode,
}

public enum AssignedMode
{
    SignalR,
    HttpPost,
    WireguardDirect,
    HttpLongPoll,
}

public enum Compression
{
    None,
    Gzip,
    LZ4,
}

public enum TransferDirection
{
    Download,
    Upload,
}

public class Capabilities
{
    public List<TransportMode> TransportModes { get; set; } = [];
    public int MaxChunkSize { get; set; } = 262144;
    public int MaxBufferSize { get; set; } = 16777216;
    public bool SupportsResume { get; set; } = true;
    public List<Compression> Compression { get; set; } = [Protocol.Compression.None, Protocol.Compression.LZ4];
}

public class ConnectRequest
{
    public string ClientId { get; set; } = string.Empty;
    public ClientType ClientType { get; set; }
    public string Version { get; set; } = "1.0.0";
    public Capabilities Capabilities { get; set; } = new();
}

public class ConnectResponse
{
    public Guid SessionId { get; set; }
    public AssignedMode AssignedMode { get; set; }
    public int ChunkSize { get; set; }
    public int BufferCapacity { get; set; }
    public int HeartbeatIntervalSec { get; set; } = 15;
    public Compression Compression { get; set; }
}

public class ProbeRequest
{
    public Guid ProbeId { get; set; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}

public class ProbeResponse
{
    public Guid ProbeId { get; set; }
    public double RttMs { get; set; }
    public long ThroughputBytesPerSec { get; set; }
}

public class TransferInitRequest
{
    public Guid TransferId { get; set; } = Guid.NewGuid();
    public TransferDirection Direction { get; set; }
    public string FileClientId { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? DestinationPath { get; set; }
    public long? FileSize { get; set; }
}

public class TransferReady
{
    public Guid TransferId { get; set; }
    public long FileSize { get; set; }
    public int TotalChunks { get; set; }
    public string Hash { get; set; } = string.Empty;
    public (int Start, int End) AvailableChunks { get; set; }
}

public class TransferStart
{
    public Guid TransferId { get; set; }
    public long FileSize { get; set; }
    public int TotalChunks { get; set; }
    public string Hash { get; set; } = string.Empty;
    public int ChunkSize { get; set; }
}

public class BatchAcknowledgement
{
    public Guid TransferId { get; set; }
    public int AckSequenceStart { get; set; }
    public int AckSequenceEnd { get; set; }
    public int[] MissingSequences { get; set; } = [];
    public int FreeBufferSlots { get; set; }
}

public class TransferComplete
{
    public Guid TransferId { get; set; }
    public TimeSpan Duration { get; set; }
    public long TotalBytes { get; set; }
    public double AvgThroughput { get; set; }
}

public class TransferError
{
    public Guid TransferId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int LastChunk { get; set; }
    public bool IsRecoverable { get; set; }
}

public class TransferResumeRequest
{
    public Guid TransferId { get; set; }
    public int LastAckedChunk { get; set; }
    public int TotalChunks { get; set; }
    public string Hash { get; set; } = string.Empty;
}

public class DemandRequestMessage
{
    public Guid DemandId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileClientId { get; set; } = string.Empty;
    public int TtlMinutes { get; set; } = 60;
}

public class DemandStatusMessage
{
    public Guid DemandId { get; set; }
    public DemandStatus Status { get; set; }
    public string? CachedFilePath { get; set; }
    public long? FileSize { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? ErrorMessage { get; set; }
}

public class DemandCancelMessage
{
    public Guid DemandId { get; set; }
}

public class TransferPauseMessage
{
    public Guid TransferId { get; set; }
    public int LastAckedChunk { get; set; }
}

public class TransferResumeMessage
{
    public Guid TransferId { get; set; }
    public int ResumeFromChunk { get; set; }
}

public class FsRequest
{
    public Guid RequestId { get; set; } = Guid.NewGuid();
    public string Method { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? DestinationPath { get; set; }
    public string CallerConnectionId { get; set; } = string.Empty;
}

public class FsResponse
{
    public Guid RequestId { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<FileEntry>? Entries { get; set; }
    public FileEntry? FileInfo { get; set; }
}

public class FsOperationResult
{
    public bool Success { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? Error { get; set; }
}