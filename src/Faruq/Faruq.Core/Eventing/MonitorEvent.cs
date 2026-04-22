namespace Faruq.Core.Eventing;

public enum Level
{
    Debug,
    Info,
    Warning,
    Error,
}

public class MonitorEvent
{
    public Guid EventId { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public string Source { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public Level Level { get; set; }
    public Dictionary<string, object> Payload { get; set; } = new();

    public static MonitorEvent Create(string source, string eventType, Level level)
    {
        return new MonitorEvent
        {
            EventId = Guid.NewGuid(),
            Timestamp = DateTimeOffset.UtcNow,
            Source = source,
            EventType = eventType,
            Level = level,
        };
    }

    public MonitorEvent WithPayload(string key, object value)
    {
        Payload[key] = value;
        return this;
    }
}