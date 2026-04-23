namespace Babel.Admin.Services;

public class MonitorEventRecord
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string Source { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Level { get; set; } = "Info";
    public Dictionary<string, object> Payload { get; set; } = new();

    public string Summary
    {
        get
        {
            if (Payload.TryGetValue("Description", out var desc) && desc is string descStr)
            {
                return descStr.Length > 100 ? descStr[..100] + "..." : descStr;
            }

            if (Payload.TryGetValue("Message", out var msg) && msg is string msgStr)
            {
                return msgStr.Length > 100 ? msgStr[..100] + "..." : msgStr;
            }

            var first = Payload.Values.FirstOrDefault()?.ToString();
            if (first is not null)
            {
                return first.Length > 100 ? first[..100] + "..." : first;
            }

            return string.Empty;
        }
    }
}