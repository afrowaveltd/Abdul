namespace Faruq.Core.Eventing;

public class EventFilter
{
    public List<string>? Sources { get; set; }
    public List<string>? EventTypes { get; set; }
    public List<string>? TransferIds { get; set; }
    public Level? MinimumLevel { get; set; }
    public List<string>? ClientIds { get; set; }

    public bool Matches(MonitorEvent evt)
    {
        if (Sources is not null && Sources.Count > 0 && !Sources.Contains(evt.Source))
            return false;

        if (EventTypes is not null && EventTypes.Count > 0 && !EventTypes.Contains(evt.EventType))
            return false;

        if (MinimumLevel.HasValue && evt.Level < MinimumLevel.Value)
            return false;

        if (TransferIds is not null && TransferIds.Count > 0)
        {
            if (!evt.Payload.TryGetValue("TransferId", out var tid)) return false;
            if (!TransferIds.Contains(tid.ToString() ?? string.Empty)) return false;
        }

        if (ClientIds is not null && ClientIds.Count > 0)
        {
            if (!evt.Payload.TryGetValue("ClientId", out var cid)) return false;
            if (!ClientIds.Contains(cid.ToString() ?? string.Empty)) return false;
        }

        return true;
    }
}