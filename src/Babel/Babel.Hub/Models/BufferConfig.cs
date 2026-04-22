namespace Babel.Hub.Models;

public class BufferConfig
{
    public double MemoryModeThreshold { get; set; } = 0.25;
    public long CriticalRamMb { get; set; } = 512;
    public int MinMemoryBufferChunks { get; set; } = 4;
    public int DefaultWindowChunks { get; set; } = 64;
    public int DiskOnlyWindowChunks { get; set; } = 4;
    public string TempPath { get; set; } = "./temp";
}