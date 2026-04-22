namespace Faruq.Core.Security;

public class PathGuardEvent
{
    public string Path { get; set; } = string.Empty;
    public int Step { get; set; }
    public bool Passed { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}