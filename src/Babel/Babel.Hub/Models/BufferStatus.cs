namespace Babel.Hub.Models;

public class BufferStatus
{
    public Guid TransferId { get; set; }
    public int FreeSlots { get; set; }
    public int UsedSlots { get; set; }
    public long MemoryUsageBytes { get; set; }
}