using Babel.Hub.Models;
using Faruq.Core.Eventing;
using Faruq.Core.Models;

namespace Babel.Hub.Services;

public static class BufferManager
{
    public static BufferMode DetermineMode(long fileSize, long availableRamBytes, BufferConfig config)
    {
        var criticalBytes = config.CriticalRamMb * 1024 * 1024;

        if (availableRamBytes < criticalBytes)
            return BufferMode.DiskOnly;

        var threshold = availableRamBytes * config.MemoryModeThreshold;

        if (fileSize <= threshold)
            return BufferMode.MemoryPipe;

        return BufferMode.DiskPipe;
    }
}