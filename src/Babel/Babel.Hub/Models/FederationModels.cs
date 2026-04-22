namespace Babel.Hub.Models;

public class HubInfo
{
    public string HubId { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public DateTimeOffset ConnectedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class FederationAccept
{
    public string HubId { get; set; } = string.Empty;
    public bool Accepted { get; set; }
    public string Reason { get; set; } = string.Empty;
    public List<HubInfo> KnownHubs { get; set; } = [];
}

public class RouteResponse
{
    public string HubId { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public bool Found { get; set; }
}

public class HubLoadInfo
{
    public int ActiveConnections { get; set; }
    public int ActiveTransfers { get; set; }
    public double CpuUsagePercent { get; set; }
    public long AvailableRamMb { get; set; }
}

public class TopologyMap
{
    public List<HubInfo> Hubs { get; set; } = [];
    public List<(string From, string To)> Links { get; set; } = [];
    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
}