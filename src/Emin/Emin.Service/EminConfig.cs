namespace Emin.Service;

public class EminConfig
{
    public string DriveLetter { get; set; } = "Z";
    public string MountPoint { get; set; } = "/mnt/abdul";
    public string Label { get; set; } = "Abdul Network Storage";
    public string HubUrl { get; set; } = "https://localhost:5100/hubs/control";
    public string TransferHubUrl { get; set; } = "https://localhost:5100/hubs/transfer";
    public EminCacheConfig Cache { get; set; } = new();
    public EminFileSystemConfig FileSystem { get; set; } = new();
}

public class EminCacheConfig
{
    public int MetadataTtlSec { get; set; } = 30;
    public int MaxContentCacheMb { get; set; } = 2048;
    public int SmallFileThresholdMb { get; set; } = 10;
    public int MediumFileThresholdMb { get; set; } = 500;
    public bool PrefetchEnabled { get; set; } = true;
    public bool PrefetchSmallFiles { get; set; } = true;
    public int PrefetchReadAheadKb { get; set; } = 64;
}

public class EminFileSystemConfig
{
    public bool ReadOnly { get; set; } = false;
    public int MaxFileSizeMb { get; set; } = 10240;
    public bool CaseSensitive { get; set; } = false;
}