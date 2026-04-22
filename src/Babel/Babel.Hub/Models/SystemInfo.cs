namespace Babel.Hub.Models;

public class SystemInfo
{
    public string HubId { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public int ConnectedClients { get; set; }
    public int ActiveTransfers { get; set; }
    public long TotalRamMb { get; set; }
    public long AvailableRamMb { get; set; }
}