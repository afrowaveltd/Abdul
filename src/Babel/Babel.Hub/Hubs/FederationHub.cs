using System.Collections.Concurrent;
using Babel.Hub.Models;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Microsoft.AspNetCore.SignalR;

namespace Babel.Hub.Hubs;

public class FederationHub : Microsoft.AspNetCore.SignalR.Hub
{
    private static readonly ConcurrentDictionary<string, HubInfo> _knownHubsByHubId = new();
    private static readonly ConcurrentDictionary<string, string> _connectionToHubId = new();
    private static readonly ConcurrentDictionary<string, List<ClientInfo>> _clientRegistryByHubId = new();
    private static readonly ConcurrentDictionary<string, HubLoadInfo> _hubLoadsByHubId = new();

    private readonly EventAggregator _eventAggregator;

    public FederationHub(EventAggregator eventAggregator)
    {
        _eventAggregator = eventAggregator;
    }

    public async Task<FederationAccept> RegisterHub(HubInfo request)
    {
        _knownHubsByHubId[request.HubId] = request;
        _connectionToHubId[Context.ConnectionId] = request.HubId;
        request.ConnectedAt = DateTimeOffset.UtcNow;

        var accept = new FederationAccept
        {
            HubId = request.HubId,
            Accepted = true,
            Reason = "Welcome to the federation",
            KnownHubs = _knownHubsByHubId.Values.ToList(),
        };

        _eventAggregator.Publish(MonitorEvent.Create("FederationHub", "HubRegistered", Level.Info)
            .WithPayload("HubId", request.HubId)
            .WithPayload("Endpoint", request.Endpoint)
            .WithPayload("Region", request.Region));

        await Clients.Others.SendAsync("OnHubJoined", request);

        return accept;
    }

    public Task SyncClientRegistry(List<ClientInfo> clients)
    {
        if (_connectionToHubId.TryGetValue(Context.ConnectionId, out var hubId))
        {
            _clientRegistryByHubId[hubId] = clients;

            _eventAggregator.Publish(MonitorEvent.Create("FederationHub", "ClientRegistrySynced", Level.Info)
                .WithPayload("HubId", hubId)
                .WithPayload("ClientCount", clients.Count.ToString()));
        }

        return Task.CompletedTask;
    }

    public Task<RouteResponse> RequestClientRoute(string clientId)
    {
        foreach (var (hubId, clients) in _clientRegistryByHubId)
        {
            if (clients.Any(c => c.ClientId == clientId) && _knownHubsByHubId.TryGetValue(hubId, out var hub))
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
        _hubLoadsByHubId[hubId] = load;

        _eventAggregator.Publish(MonitorEvent.Create("FederationHub", "HeartbeatReceived", Level.Debug)
            .WithPayload("HubId", hubId)
            .WithPayload("ActiveConnections", load.ActiveConnections.ToString())
            .WithPayload("CpuUsagePercent", load.CpuUsagePercent.ToString("F1"))
            .WithPayload("AvailableRamMb", load.AvailableRamMb.ToString()));

        return Task.CompletedTask;
    }

    public Task<TopologyMap> RequestTopology()
    {
        var hubs = _knownHubsByHubId.Values.ToList();
        var links = _knownHubsByHubId.Keys
            .SelectMany(from => _knownHubsByHubId.Keys
                .Where(to => to != from)
                .Select(to => (from, to)))
            .ToList();

        return Task.FromResult(new TopologyMap
        {
            Hubs = hubs,
            Links = links,
        });
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_connectionToHubId.TryRemove(Context.ConnectionId, out var hubId))
        {
            _knownHubsByHubId.TryRemove(hubId, out _);
            _clientRegistryByHubId.TryRemove(hubId, out _);
            _hubLoadsByHubId.TryRemove(hubId, out _);

            _eventAggregator.Publish(MonitorEvent.Create("FederationHub", "HubDisconnected", Level.Warning)
                .WithPayload("HubId", hubId));

            await Clients.Others.SendAsync("OnHubLeft", hubId, "Disconnected");
        }

        await base.OnDisconnectedAsync(exception);
    }
}