namespace Faruq.Core.Chunking;

public class SlidingWindowBuffer
{
    private readonly int _windowSize;
    private readonly int _chunkSize;
    private int _nextSequence;

    public int WindowSize => _windowSize;
    public int UsedSlots => SendBuffer.Count;
    public int FreeSlots => _windowSize - SendBuffer.Count;
    public long MemoryUsageBytes => (long)UsedSlots * _chunkSize;
    public SortedDictionary<int, ChunkPacket> SendBuffer { get; } = new();

    public event Action? BufferLow;

    public SlidingWindowBuffer(int windowSize = 64, int chunkSize = 262144)
    {
        _windowSize = windowSize;
        _chunkSize = chunkSize;
        _nextSequence = 1;
    }

    public void AddSent(int sequence, ChunkPacket chunk)
    {
        SendBuffer[sequence] = chunk;
        if (sequence >= _nextSequence)
            _nextSequence = sequence + 1;
        CheckBufferLow();
    }

    public List<ChunkPacket> Acknowledge(int startSeq, int endSeq, int[] missingSequences)
    {
        var retryChunks = new List<ChunkPacket>();
        var missingSet = new HashSet<int>(missingSequences);

        for (var seq = startSeq; seq <= endSeq; seq++)
        {
            if (missingSet.Contains(seq))
            {
                if (SendBuffer.TryGetValue(seq, out var chunk))
                {
                    retryChunks.Add(chunk);
                    chunk.Flags |= ChunkFlags.RetryMarker;
                }
            }
            else
            {
                SendBuffer.Remove(seq);
            }
        }

        CheckBufferLow();
        return retryChunks;
    }

    public (int Start, int Count) GetFreeWindow()
    {
        var free = FreeSlots;
        if (free <= 0)
            return (_nextSequence, 0);
        return (_nextSequence, free);
    }

    public void Clear()
    {
        SendBuffer.Clear();
        _nextSequence = 1;
    }

    private void CheckBufferLow()
    {
        if (FreeSlots < _windowSize * 0.25)
            BufferLow?.Invoke();
    }
}