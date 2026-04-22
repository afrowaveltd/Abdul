namespace Atlas.Config;

public class AtlasConfig
{
    public string Id { get; set; } = string.Empty;
    public string HubUrl { get; set; } = string.Empty;
    public FileSystemConfig FileSystem { get; set; } = new();
    public ImpersonationConfig Impersonation { get; set; } = new();
    public TransferConfig Transfer { get; set; } = new();
}

public class FileSystemConfig
{
    public List<string> AllowedPaths { get; set; } = [];
    public List<string> DeniedPaths { get; set; } = [];
    public bool AllowCrossMount { get; set; }
    public bool FollowSymlinks { get; set; }
    public long MaxFileSize { get; set; } = 107374182400;
    public bool WatchChanges { get; set; } = true;
    public int WatchDebounceMs { get; set; } = 500;
}

public class ImpersonationConfig
{
    public string Mode { get; set; } = string.Empty;
    public string DefaultPolicy { get; set; } = string.Empty;
}

public class TransferConfig
{
    public int DefaultChunkSize { get; set; } = 262144;
    public CompressionConfig Compression { get; set; } = new();
    public int MaxConcurrentTransfers { get; set; } = 10;
    public int ReadBufferSize { get; set; } = 4194304;
}

public class CompressionConfig
{
    public string Algorithm { get; set; } = "LZ4";
    public int MinSavingsPercent { get; set; } = 10;
}