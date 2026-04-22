using Babel.Hub.Models;
using Babel.Hub.Services;
using Faruq.Core.Eventing;
using Faruq.Core.Models;
using Microsoft.AspNetCore.SignalR;

namespace Babel.Hub.Hubs;

public class MonitorHub : Microsoft.AspNetCore.SignalR.Hub
{
    private static readonly Dictionary<string, EventFilter> _filters = new();
    private static readonly object _filterLock = new();
    private readonly EventAggregator _eventAggregator;

    public MonitorHub(EventAggregator eventAggregator)
    {
        _eventAggregator = eventAggregator;
    }

    public Task Subscribe(EventFilter filter)
    {
        lock (_filterLock)
        {
            _filters[Context.ConnectionId] = filter;
        }
        return Task.CompletedTask;
    }

    public Task Unsubscribe()
    {
        lock (_filterLock)
        {
            _filters.Remove(Context.ConnectionId);
        }
        return Task.CompletedTask;
    }

    public static async Task DispatchEvent(MonitorEvent evt, IHubContext<MonitorHub> hubContext)
    {
        List<string> targetConnections;
        lock (_filterLock)
        {
            targetConnections = _filters
                .Where(kvp => kvp.Value.Matches(evt))
                .Select(kvp => kvp.Key)
                .ToList();
        }

        foreach (var connId in targetConnections)
        {
            await hubContext.Clients.Client(connId).SendAsync($"On{evt.EventType}", evt);
        }
    }

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        lock (_filterLock)
        {
            _filters.Remove(Context.ConnectionId);
        }
        await base.OnDisconnectedAsync(exception);
    }
}