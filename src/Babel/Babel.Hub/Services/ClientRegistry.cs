using System.Collections.Concurrent;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Faruq.Core.Protocol;

namespace Babel.Hub.Services;

public class ClientRegistry : IClientRegistry
{
    private readonly ConcurrentDictionary<string, ClientInfo> _byConnectionId = new();
    private readonly ConcurrentDictionary<string, string> _clientIdToConnectionId = new();
    private readonly EventAggregator _eventAggregator;

    public ClientRegistry(EventAggregator eventAggregator)
    {
        _eventAggregator = eventAggregator;
    }

    public void Register(string connectionId, ClientInfo info)
    {
        _byConnectionId[connectionId] = info;
        _clientIdToConnectionId[info.ClientId] = connectionId;

        _eventAggregator.Publish(MonitorEvent.Create("ClientRegistry", "ClientConnected", Level.Info)
            .WithPayload("ClientId", info.ClientId)
            .WithPayload("ClientType", info.ClientType.ToString())
            .WithPayload("IpAddress", info.IpAddress));
    }

    public void Unregister(string connectionId)
    {
        if (_byConnectionId.TryRemove(connectionId, out var info))
        {
            _clientIdToConnectionId.TryRemove(info.ClientId, out _);

            _eventAggregator.Publish(MonitorEvent.Create("ClientRegistry", "ClientDisconnected", Level.Info)
                .WithPayload("ClientId", info.ClientId));
        }
    }

    public ClientInfo? GetByConnectionId(string connectionId)
    {
        _byConnectionId.TryGetValue(connectionId, out var info);
        return info;
    }

    public ClientInfo? GetByClientId(string clientId)
    {
        if (_clientIdToConnectionId.TryGetValue(clientId, out var connectionId))
            return GetByConnectionId(connectionId);
        return null;
    }

    public string? GetConnectionIdForClient(string clientId)
    {
        _clientIdToConnectionId.TryGetValue(clientId, out var connectionId);
        return connectionId;
    }

    public IEnumerable<ClientInfo> GetAll() => _byConnectionId.Values;

    public IEnumerable<ClientInfo> GetByType(ClientType type) =>
        _byConnectionId.Values.Where(c => c.ClientType == type);

    public int GetOnlineCount => _byConnectionId.Count;
}