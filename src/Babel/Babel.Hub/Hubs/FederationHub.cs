using Babel.Hub.Models;
using Faruq.Core.Models;
using Microsoft.AspNetCore.SignalR;

namespace Babel.Hub.Hubs;

public class FederationHub : Microsoft.AspNetCore.SignalR.Hub
{
    private static readonly Dictionary<string, HubInfo> _knownHubs = new();
    private static readonly object _hubLock = new();

    public async Task<FederationAccept> RegisterHub(HubInfo request)
    {
        lock (_hubLock)
        {
            _knownHubs[request.HubId] = request;
        }

        var accept = new FederationAccept
        {
            HubId = request.HubId,
            Accepted = true,
            Reason = "Welcome to the federation",
            KnownHubs = _knownHubs.Values.ToList(),
        };

        await Clients.Others.SendAsync("OnHubJoined", request);

        return accept;
    }

    public Task SyncClientRegistry(List<ClientInfo> clients)
    {
        return Task.CompletedTask;
    }

    public Task<RouteResponse> RequestClientRoute(string clientId)
    {
        lock (_hubLock)
        {
            foreach (var hub in _knownHubs.Values)
            {
                return Task.FromResult(new RouteResponse
                {
                    HubId = hub.HubId,
                    Endpoint = hub.Endpoint,
                    Found = true,
                });
            }
        }

        return Task.FromResult(new RouteResponse { Found = false });
    }

    public Task Heartbeat(string hubId, HubLoadInfo load)
    {
        lock (_hubLock)
        {
            if (_knownHubs.TryGetValue(hubId, out var info))
            {
                _knownHubs[hubId] = info;
            }
        }
        return Task.CompletedTask;
    }

    public Task<TopologyMap> RequestTopology()
    {
        lock (_hubLock)
        {
            return Task.FromResult(new TopologyMap
            {
                Hubs = _knownHubs.Values.ToList(),
                Links = _knownHubs.Keys
                    .SelectMany(from => _knownHubs.Keys
                        .Where(to => to != from)
                        .Select(to => (from, to)))
                    .ToList(),
            });
        }
    }

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        string? disconnectedHubId = null;
        lock (_hubLock)
        {
            var entry = _knownHubs.FirstOrDefault(kvp => kvp.Key == Context.ConnectionId);
            if (!string.IsNullOrEmpty(entry.Key))
            {
                disconnectedHubId = entry.Value.HubId;
                _knownHubs.Remove(entry.Key);
            }
        }

        if (disconnectedHubId is not null)
        {
            await Clients.Others.SendAsync("OnHubLeft", disconnectedHubId, "Disconnected");
        }

        await base.OnDisconnectedAsync(exception);
    }
}