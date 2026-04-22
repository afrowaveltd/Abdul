using System.Collections.ObjectModel;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Babel.Hub.Services;

public class HubHealthCheck : IHealthCheck
{
    private readonly IClientRegistry _clientRegistry;
    private readonly IDemandQueueService _demandQueue;

    public HubHealthCheck(IClientRegistry clientRegistry, IDemandQueueService demandQueue)
    {
        _clientRegistry = clientRegistry;
        _demandQueue = demandQueue;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var connectedClients = _clientRegistry.GetOnlineCount;
        var cacheUsage = _demandQueue.GetCacheUsageBytesAsync().Result;
        var data = new Dictionary<string, object>
        {
            { "connectedClients", connectedClients },
            { "cacheUsageBytes", cacheUsage },
            { "timestamp", DateTimeOffset.UtcNow }
        };

        var readOnlyData = new ReadOnlyDictionary<string, object>(data);

        if (connectedClients > 0)
        {
            return Task.FromResult(HealthCheckResult.Healthy("Hub is running", readOnlyData));
        }

        return Task.FromResult(HealthCheckResult.Degraded("No clients connected", null, readOnlyData));
    }
}