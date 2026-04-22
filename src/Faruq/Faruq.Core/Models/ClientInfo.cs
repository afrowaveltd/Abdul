using Faruq.Core.Protocol;

namespace Faruq.Core.Models;

public class ClientInfo
{
    public string ClientId { get; set; } = string.Empty;
    public ClientType ClientType { get; set; }
    public Guid SessionId { get; set; }
    public DateTimeOffset ConnectedAt { get; set; } = DateTimeOffset.UtcNow;
    public Capabilities Capabilities { get; set; } = new();
    public bool IsOnline { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public List<string> AvailablePaths { get; set; } = [];
}